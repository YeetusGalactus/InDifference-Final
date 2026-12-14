using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Analytics;

public class CombatTargeting : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private Transform _detectionOrigin;
    [SerializeField] private float _detectionRadius = 8f;
    [SerializeField] private LayerMask _enemyLayer;

    [Header("Directinal Targeting")]
    [SerializeField] private float _maximumTargetAngle = 70f;
    [SerializeField] private float _minimumInputMagnitude = 0.2f;


    [Header("Target Scoring")]
    [Range(0f, 1f)]
    [SerializeField] private float _directionWeight = 0.8f;

    [Range(0f, 1f)]
    [SerializeField] private float _distanceWeight = 0.2f;

    [Header("Debug")]
    [SerializeField] private bool _showDebug = true;

    private Vector3 _debugInputDirection;

    private TargetEnemy _debugSelectedTarget;


    private void Awake() {
        if(_detectionOrigin == null) {
            _detectionOrigin = transform;
        }
    }


    private TargetEnemy FindClosestTarget(Collider[] _nearbyColliders) {
        TargetEnemy _closestTarget = null;
        float _closestDistance = Mathf.Infinity;

        foreach(Collider _nearbyCollider in _nearbyColliders) {
            TargetEnemy target = _nearbyCollider.GetComponentInParent<TargetEnemy>();

            if(target == null) {
                continue;
            }
            if(!target.IsAlive) {
                continue;
            }

            float _distance = Vector3.Distance(_detectionOrigin.position, target.transform.position);

            if(_distance < _closestDistance) {
                _closestDistance = _distance;
                _closestTarget = target;
            }
        }

        return _closestTarget;
    }

    public bool IsTargetValid(TargetEnemy target) {
        if(target == null) {
            return false;
        }
        if(!target.IsAlive) {
            return false;
        }

        float _distance = Vector3.Distance(_detectionOrigin.position, target.transform.position);

        return _distance <= _detectionRadius;
    }

    public TargetEnemy FindTarget(Vector2 _moveInput, TargetEnemy _currentTarget) {
        Collider[] nearbyColliders = Physics.OverlapSphere(_detectionOrigin.position, _detectionRadius, _enemyLayer);

        if(nearbyColliders.Length == 0) {
            _debugSelectedTarget = null;
            return null;
        }

        // no directional input
        if(_moveInput.magnitude < _minimumInputMagnitude) {
            _debugInputDirection = Vector3.zero;

            if(IsTargetValid(_currentTarget)) {
                _debugSelectedTarget = _currentTarget;

                return _currentTarget;
            }

            TargetEnemy closestTarget = FindClosestTarget(nearbyColliders);
            _debugSelectedTarget = closestTarget;
            return closestTarget;
        }

        // player relative input direction
        Vector3 inputDirection = transform.forward * _moveInput.y + transform.right * _moveInput.x;

        inputDirection.y = 0f;

        if(inputDirection.sqrMagnitude <= 0.001f) {
            return null;
        }

        inputDirection.Normalize();

        _debugInputDirection = inputDirection;

        //find best target
        TargetEnemy bestTarget = null;

        float bestScore = Mathf.NegativeInfinity;

        foreach (Collider nearbyCollider in nearbyColliders) {
            TargetEnemy target = nearbyCollider.GetComponentInParent<TargetEnemy>();

            if(target == null) {
                continue;
            }

            if(!target.IsAlive) {
                continue;
            }

            Vector3 directionToTarget = target.transform.position - _detectionOrigin.position;
            directionToTarget.y = 0f;

            float distance = directionToTarget.magnitude;

            if(distance <= 0.001f) {
                continue;
            }

            directionToTarget.Normalize();

            float angle = Vector3.Angle(inputDirection, directionToTarget);

            if(angle > _maximumTargetAngle) {
                continue;
            }

            float directionScore = 1f - Mathf.Clamp01(angle / _maximumTargetAngle);
            float distanceScore = 1f - Mathf.Clamp01(distance / _detectionRadius);
            float score = directionScore * _directionWeight + distanceScore * _distanceWeight;

            if(score > bestScore) {
                bestScore = score;
                bestTarget = target;
            }
        }
        _debugSelectedTarget = bestTarget;
        return bestTarget;
    }

    private void OnDrawGizmosSelected() {
        if(!_showDebug) {
            return;
        }
        Transform origin = _detectionOrigin != null ? _detectionOrigin : transform;

        Gizmos.DrawWireSphere(origin.position, _detectionRadius);

        //input direction
        if(_debugInputDirection.sqrMagnitude > 0.001f) {
            Gizmos.DrawLine(origin.position, origin.position + _debugInputDirection * _detectionRadius);
        }

        //selected target
        if(_debugSelectedTarget != null) {
            Gizmos.DrawLine(origin.position, _debugSelectedTarget.transform.position);
            Gizmos.DrawWireSphere(_debugSelectedTarget.transform.position, 0.3f);
        }

    }



}
