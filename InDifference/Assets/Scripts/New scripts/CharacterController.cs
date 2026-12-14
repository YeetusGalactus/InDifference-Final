using KinematicCharacterController;
using UnityEngine;

public struct PlayerInputs
{
    public float MoveAxisForward;
    public float MoveAxisRight;
    public Quaternion CameraRotation;
    public bool JumpPressed;

    public bool DashPressed;
}

public class CharacterController : MonoBehaviour, ICharacterController
{
    [SerializeField] private KinematicCharacterMotor _motor;
    [SerializeField] private PlayerCombat _playerCombat;
    [SerializeField] private Vector3 _gravity = new Vector3(0f, -30f, 0f);
    [SerializeField] private float _maxStableMoveSpeed = 10f;
    [SerializeField] private float _jumpSpeed = 10f;
    [SerializeField] private float _stableMovementSharpness = 15f;
    [SerializeField] private float _orientationSharpness = 10f;

    [Header("Dash")]
    [SerializeField] private float _dashSpeed = 20f;
    [SerializeField] private float _dashDuration = 0.2f;
    [SerializeField] private float _dashCD = 0.8f;

    [Header("Attack Magnetism")]
    private bool _isAttackMagnetismActive;
    private Vector3 _attackMagnetismDirection;
    private float _attackMagnetismSpeed;
    private float _attackMagnetismTimer;

    private bool _isDashing;
    private float _dashTimer;
    private float _dashCDTimer;
    private Vector3 _dashDirection;
    public bool IsDashing => _isDashing;
    public bool IsJumping => !_motor.GroundingStatus.IsStableOnGround;


    private Vector3 _moveInputVector,
        _lookInputVector;
    private bool _jumpRequested;



    [Header("Animations")]
    [SerializeField] private Animator _animator;


    private void Start() {
        _motor.CharacterController = this;
    }

    public void SetInputs(ref PlayerInputs inputs) {
        Vector3 moveInputVector = Vector3.ClampMagnitude(new Vector3(inputs.MoveAxisRight, 0f, inputs.MoveAxisForward), 1f);
        Vector3 cameraPlanarDirection = Vector3.ProjectOnPlane(inputs.CameraRotation * Vector3.forward, _motor.CharacterUp).normalized;

        if(cameraPlanarDirection.sqrMagnitude == 0f) {
            cameraPlanarDirection = Vector3.ProjectOnPlane(inputs.CameraRotation * Vector3.up, _motor.CharacterUp).normalized;
        }

        Quaternion cameraPlanarRotation = Quaternion.LookRotation(cameraPlanarDirection, _motor.CharacterUp);

        _moveInputVector = cameraPlanarRotation * moveInputVector;
        _lookInputVector = _moveInputVector.normalized;

        //update dash cooldown
        if(_dashCDTimer > 0f) {
            _dashCDTimer -= Time.deltaTime;
        }

        //start dash
        if (inputs.DashPressed && !_isDashing && !_playerCombat.IsAttacking && !IsJumping && _dashCDTimer <= 0f && _motor.GroundingStatus.IsStableOnGround) {
            StartDash();
        }

        if (inputs.JumpPressed &&
   !_isDashing &&
   !_playerCombat.IsAttacking &&
   _motor.GroundingStatus.IsStableOnGround) {
            _jumpRequested = true;
        }

    }

    private void StartDash() {
        _isDashing = true;
        _dashTimer = _dashDuration;
        _dashCDTimer = _dashCD;

        if(_moveInputVector.sqrMagnitude > 0.01f) {
            _dashDirection = _moveInputVector.normalized;
        } else {
            _dashDirection = _motor.CharacterForward;
        }
        
        if(_animator != null) {
            _animator.SetTrigger("dash");
        }
    }

    public void StartAttackMagnetism(Vector3 direction, float distance, float duration) {
        if (distance <= 0f || duration <= 0f) {
            return;
        }

        direction = Vector3.ProjectOnPlane(direction, _motor.CharacterUp).normalized;

        if (direction.sqrMagnitude <= 0.001f) {
            return;
        }

        _isAttackMagnetismActive = true;
        _attackMagnetismDirection = direction;
        _attackMagnetismSpeed = distance / duration;
        _attackMagnetismTimer = duration;
    }

    public void AfterCharacterUpdate(float deltaTime) {
    }

    public void BeforeCharacterUpdate(float deltaTime) {
    }

    public bool IsColliderValidForCollisions(Collider coll) {
        return true;
    }

    public void OnDiscreteCollisionDetected(Collider hitCollider) {
    }

    public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) {
    }

    public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport) {
    }

    public void PostGroundingUpdate(float deltaTime) {
    }

    public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport) {
    }

    public void UpdateRotation(ref Quaternion currentRotation, float deltaTime) {
        Vector3 targetDirection = _lookInputVector;

        // Face the dash direction while dashing
        if (_isDashing) {
            targetDirection = _dashDirection;
        }

        // Face the enemy while using attack magnetism
        else if (_isAttackMagnetismActive) {
            targetDirection = _attackMagnetismDirection;
        }

        if (targetDirection.sqrMagnitude > 0f && _orientationSharpness > 0f) {
            Vector3 smoothedLookInputDirection = Vector3.Slerp(
                _motor.CharacterForward,
                targetDirection,
                1 - Mathf.Exp(-_orientationSharpness * deltaTime)
            ).normalized;

            currentRotation = Quaternion.LookRotation(
                smoothedLookInputDirection,
                _motor.CharacterUp
            );
        }
    }

    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime) {

        if(_isDashing) {
            _dashTimer -= deltaTime;

            Vector3 verticalVelocity = Vector3.Project(currentVelocity, _motor.CharacterUp);
            currentVelocity = (_dashDirection * _dashSpeed) + verticalVelocity;

            if(_dashTimer <= 0f) {
                _isDashing = false;
            }
            return;
        }

        if (_isAttackMagnetismActive) {
            _attackMagnetismTimer -= deltaTime;

            Vector3 verticalVelocity = Vector3.Project(currentVelocity, _motor.CharacterUp);

            currentVelocity = (_attackMagnetismDirection * _attackMagnetismSpeed) + verticalVelocity;

            if (_attackMagnetismTimer <= 0f) {
                _isAttackMagnetismActive = false;
            }

            return;
        }

        if (_motor.GroundingStatus.IsStableOnGround) {
            float currentVelocityMagnitude = currentVelocity.magnitude;
            Vector3 effectiveGroundNormal = _motor.GroundingStatus.GroundNormal;

            currentVelocity = _motor.GetDirectionTangentToSurface(currentVelocity, effectiveGroundNormal) * currentVelocityMagnitude;

            Vector3 inputRight = Vector3.Cross(_moveInputVector, _motor.CharacterUp);
            Vector3 reortientedInput = Vector3.Cross(effectiveGroundNormal, inputRight).normalized * _moveInputVector.magnitude;

            Vector3 targetMovementVelocity = reortientedInput * _maxStableMoveSpeed;

            currentVelocity = Vector3.Lerp(currentVelocity, targetMovementVelocity, 1f - Mathf.Exp(-_stableMovementSharpness * deltaTime));

            float forwardValue = Vector3.Dot(currentVelocity, _motor.CharacterForward);

            _animator.SetFloat("forward", forwardValue);
        }
        else {
            currentVelocity += _gravity * deltaTime;
        }

        if (_jumpRequested) {
            if (_motor.GroundingStatus.IsStableOnGround) {
                currentVelocity += (_motor.CharacterUp * _jumpSpeed) - Vector3.Project(currentVelocity, _motor.CharacterUp);
                _motor.ForceUnground();
            }

            _jumpRequested = false;
        }
    }
}
