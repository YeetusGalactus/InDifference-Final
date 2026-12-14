using Unity.VisualScripting;
using UnityEngine;

public class TargetEnemy : MonoBehaviour
{

    [Header("Health")]
    [SerializeField] private float _maxHealth = 100f;

    private float _currentHealth;

    public bool IsAlive => _currentHealth >= 0f;


    private void Awake() {
        _currentHealth = _maxHealth;
    }

    public void TakeDamage(float damage) {
        if (!IsAlive) {
            return;
        }

        _currentHealth -= damage;

        if(_currentHealth <= 0f) {
            _currentHealth = 0f;

            Die();

            return;
        }

    }

    public void Die() {
        Destroy(gameObject);
    }
    
}
