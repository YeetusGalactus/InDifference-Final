using System;
using UnityEngine;

[CreateAssetMenu(fileName ="New Combat Attack", menuName = "Combat/ Combat Attack Data")]

public class CombatAttackData : ScriptableObject
{
    [Header("Attack")]
    [SerializeField] private string _attackName = "Attack";

    [Header("Animation")]
    [SerializeField] private string _animationState = "Slash_1";
    [SerializeField] private float _crossFadeDuration = 0.05f;

    [Header("Damage")]
    [SerializeField] private float _damage = 20f;

    [Header("Targeting")]
    [SerializeField] private float _attackRange = 1.5f;

    [Header("Magnetism")]
    [SerializeField] private bool _useAttackMagnetism = true;
    [SerializeField] private float _magnetismDistance = 2f;
    [SerializeField] private float _magnetismDuration = 0.15f;

    [Header("Rotation")]
    [SerializeField] private float _rotationDuration = 0.1f;

    //getters
    public string AttackName => _attackName;
    public string AnimationState => _animationState;
    public float CrossFadeDuration => _crossFadeDuration;
    public float Damage => _damage;

    public float AttackRange => _attackRange;
    public bool UseAttackMagnetism => _useAttackMagnetism;
    public float MagnetismDistance => _magnetismDistance;
    public float MagnetismDuration => _magnetismDuration;
    public float RotationDuration => _rotationDuration;




}
