using System.Collections.Generic;
using UnityEngine;

public class Combathitbox : MonoBehaviour
{
    [Header("Hit Detection")]
    [SerializeField] private Transform _hitOrigin;
    [SerializeField] private float _hitRadius = 0.8f;
    [SerializeField] private LayerMask _enemyLayer;

    [Header("Debug")]
    [SerializeField] private bool _showDebug = true;

    private bool _hitboxActive;
    private float _currentDamage;
    private Transform _attacker;
    private readonly HashSet<TargetEnemy> _hitTargets = new HashSet<TargetEnemy>();

    private void Awake() {
        if (_hitOrigin == null) {
            _hitOrigin = transform;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if(!_hitboxActive) {
            return;
        }
        DetectHits();
    }

    public void EnableHitBox(float _damage, Transform _attackerTransform) {
        _currentDamage = _damage;
        _attacker = _attackerTransform;
        _hitTargets.Clear();
        _hitboxActive = true;
    }

    public void DisableHitBox() {
        _hitboxActive = false;
        _hitTargets.Clear();
    }

    private void DetectHits() {
        Collider[] hits = Physics.OverlapSphere(_hitOrigin.position, _hitRadius, _enemyLayer);

        foreach (Collider hit in hits) {
            TargetEnemy target = hit.GetComponent<TargetEnemy>();

            if(target == null) {
                continue;
            }
            if(!target.IsAlive) {
                continue;
            }
            if(_hitTargets.Contains(target)) {
                continue;
            }

            _hitTargets.Add(target);

            target.TakeDamage(_currentDamage);

        }
    }


    private void OnDrawGizmosSelected() {
        if(!_showDebug) {
            return;
        }
        Transform origin = _hitOrigin != null ? _hitOrigin : transform;

        Gizmos.DrawWireSphere(origin.position, _hitRadius);
    }

}
