using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCombat : MonoBehaviour
{

    [Header("References")]
    [SerializeField] Animator _animator;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Combathitbox[] combatHitbox;
    [SerializeField] private CombatTargeting combatTargeting;
    [SerializeField] private InputActionReference _moveAction;

    [Header("Weapon")]
    [SerializeField] private GameObject _sword;

    [Header("Attack Input")]
    [SerializeField] private InputActionReference _attackAction;

    [Header("Attacks")]
    [SerializeField] private CombatAttackData[] _attacks;

    [Header("Player Control")]
    [SerializeField] private Behaviour[] _disableDuringAttack;

    private bool _isAttacking;
    public bool IsAttacking => _isAttacking;
    private bool _attackInputBuffered;
    private bool _comboPointReached;

    private int _currentAttackIndex;
    private Vector3 _bufferedAttackInput;
    private bool[] _behaviourEnabledStates;

    private TargetEnemy currentTarget;

    private void Awake() {
        if(_animator == null) {
            _animator = GetComponentInChildren<Animator>();
        }

        if (_sword != null) {
            _sword.SetActive(false);
        }

        _behaviourEnabledStates = new bool[_disableDuringAttack.Length];

        characterController = GetComponent<CharacterController>();
        combatTargeting = GetComponent<CombatTargeting>();
    }

    private void OnEnable() {
        _attackAction.action.Enable();
    }

    private void OnDisable() {
        _attackAction.action.Disable();
    }

    // Update is called once per frame
    void Update()
    {
        HandleAttackInput();
        ValidateCurrentTarget();
    }

    private void HandleAttackInput() {
        if (!_attackAction.action.WasPressedThisFrame()) {
            return;
        }

        Vector2 moveInput = _moveAction != null ? _moveAction.action.ReadValue<Vector2>() : Vector2.zero;

        // start new combo
        if (!_isAttacking &&
   !characterController.IsDashing &&
   !characterController.IsJumping) {
            StartAttack(_currentAttackIndex, moveInput);
            return;
        }

        // buffer next attack
        _attackInputBuffered = true;

        _bufferedAttackInput = moveInput;
       
        //combo point reached
        if(_comboPointReached) {
            //try start buffered attack
            TryStartBufferedAttack();
        }
    }

    private void StartAttack(int _attackIndex, Vector2 attackInput) {
        if(_attacks == null || _attacks.Length ==0) {
            return;
        }

        if(_attackIndex < 0 || _attackIndex >= _attacks.Length) {
            return;
        }

        CombatAttackData _attack = _attacks[_attackIndex];
        if(_attack == null) {
            return;
        }
        if (_sword != null) {
            _sword.SetActive(true);
        }

        bool _startingNewCombo = !_isAttacking;

        // current attack

        _isAttacking = true;
        _currentAttackIndex = _attackIndex;
        //_animator.applyRootMotion = true;

        //reset attack state
        _attackInputBuffered = false;
        _comboPointReached = false;

        //disable normal movement
        if(_startingNewCombo) {
            //disable movement
            DisablePlayerControls();
        }

        //target selection
        if(combatTargeting != null) {
            TargetEnemy selectedTarget = combatTargeting.FindTarget(attackInput, currentTarget);

            if(selectedTarget != null) {
                currentTarget = selectedTarget;
            }
        }

        // execute attack
        StartCoroutine(ExecuteAttack(_attack));

    }

    private IEnumerator ExecuteAttack(CombatAttackData _attack) {
        
        if (_attack == null) {
            yield break;
        }

        //rotate to target
        if(currentTarget != null && currentTarget.IsAlive) {
            StartCoroutine(RotateTowardsTarget(currentTarget, _attack.RotationDuration));
        }

        //play animation
        if (_animator == null) {
            yield break;
        }

        if (string.IsNullOrEmpty(_attack.AnimationState)) {
            yield break;
        }

        _animator.CrossFade(_attack.AnimationState, _attack.CrossFadeDuration, 0, 0f);

        //attack magnetism
        if(_attack.UseAttackMagnetism && currentTarget != null && currentTarget.IsAlive) {
            // attack magnetism
            AttackMagnetism(currentTarget, _attack);
        }
    }

    private IEnumerator RotateTowardsTarget(TargetEnemy target, float duration) {
        if(target == null) {
            yield break;
        }

        Vector3 direction = target.transform.position - transform.position;

        direction.y = 0f;

        if(direction.sqrMagnitude <= 0.001f) {
            yield break;
        }

        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);

        float timer = 0f;

        duration = Mathf.Max(0.01f, duration);

        while(timer < duration) {
            timer += Time.deltaTime;
            float progress = Mathf.Clamp01(timer / duration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            transform.rotation = Quaternion.Slerp(startRotation, targetRotation, smoothProgress);

            yield return null;
        }
        transform.rotation = targetRotation;
    }

    private void AttackMagnetism(TargetEnemy target, CombatAttackData attack) {
        if (target == null || characterController == null) {
            return;
        }

        Vector3 direction = target.transform.position - transform.position;

        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance <= attack.AttackRange) {
            return;
        }

        float moveDistance = Mathf.Min(attack.MagnetismDistance, distance - attack.AttackRange);

        if (moveDistance <= 0f) {
            return;
        }

        characterController.StartAttackMagnetism(
            direction,
            moveDistance,
            attack.MagnetismDuration
        );
    }

    private void TryStartBufferedAttack() {
        if(!_isAttacking) {
            return;
        }
        if(!_attackInputBuffered) {
            return;
        }
        if(!_comboPointReached) {
            return;
        }

        Vector2 _nextAttackInput = _bufferedAttackInput;

        //consume buffer
        _attackInputBuffered = false;
        _comboPointReached = false;

        //get next attack

        int _nextAttackIndex = _currentAttackIndex + 1;

        //loop combo
        if(_nextAttackIndex >= _attacks.Length) {
            _nextAttackIndex = 0;
        }

        StartAttack(_nextAttackIndex, _nextAttackInput);
    }

    #region Animation Events

    public void AnimationEnableHitBox() {
        if(combatHitbox == null || combatHitbox.Length <= 0) {
            return;
        }
        if(_currentAttackIndex < 0 || _currentAttackIndex >= _attacks.Length) {
            return;
        }

        CombatAttackData attack = _attacks[_currentAttackIndex];
        for(int i = 0; i < combatHitbox.Length; i++) {
            if (combatHitbox[i] == null) {
                continue;
            }
            combatHitbox[i].EnableHitBox(attack.Damage, transform);
        }
    }

    public void AnimationDisableHitBox() {
        for(int i = 0; i < combatHitbox.Length; i++) {
            combatHitbox[i].DisableHitBox();
        }
    }


    public void AnimationComboPoint(int _attackIndex) {
        // old attack event
        if(!_isAttacking) {
            return;
        }
        if(_attackIndex != _currentAttackIndex) {
            return;
        }
        _comboPointReached = true;

        //input already buffered
        if(_attackInputBuffered) {
            TryStartBufferedAttack();
        }
    }

    public void AnimationAttackFinished(int _attackIndex) {
        if(!_isAttacking) {
            return;
        }
        if(_attackIndex != _currentAttackIndex) {
            return;
        }

        // late buffered input
        if(_attackInputBuffered) {
            _comboPointReached = true;
            TryStartBufferedAttack();
            return;
        }

        // finish attack
        FinishCombat();

    }

    private void FinishCombat() {
        _isAttacking = false;
        _attackInputBuffered = false;
        _comboPointReached = false;

        if (_sword != null) {
            _sword.SetActive(false);
        }

        _currentAttackIndex = 0;

        _bufferedAttackInput = Vector2.zero;

        _animator.applyRootMotion = false;

        //enable normal controls
        EnablePlayerControls();
        AnimationDisableHitBox();

    }
    #endregion

    private void ValidateCurrentTarget() {
        if(currentTarget == null) {
            return;
        }

        if (!currentTarget.IsAlive) {
            currentTarget = null;

            return;
        }

        if(combatTargeting != null && !combatTargeting.IsTargetValid(currentTarget)) {
            currentTarget = null;
        }

    }

    private void DisablePlayerControls() {
        for(int i = 0; i < _disableDuringAttack.Length; i++) {
            Behaviour _behaviour = _disableDuringAttack[i];

            if(_behaviour == null) {
                continue;
            }

            _behaviourEnabledStates[i] = _behaviour.enabled;

            _behaviour.enabled = false;
        }
    }

    private void EnablePlayerControls() {
        for (int i = 0; i < _disableDuringAttack.Length; i++) {
            Behaviour _behaviour = _disableDuringAttack[i];

            if (_behaviour == null) {
                continue;
            }

            _behaviour.enabled = _behaviourEnabledStates[i];
        }
    }

}
