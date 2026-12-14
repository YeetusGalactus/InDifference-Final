using UnityEngine;

public class AnimationEventRelay : MonoBehaviour
{
    private PlayerCombat _playerCombat;

    private void Awake() {
        _playerCombat = GetComponentInParent<PlayerCombat>();
    }

    public void AnimationComboPoint(int attackIndex) {
        if(_playerCombat != null) {
            _playerCombat.AnimationComboPoint(attackIndex);
        }
    }

    public void AnimationAttackFinished(int attackIndex) {
        if(_playerCombat != null) {
            _playerCombat.AnimationAttackFinished(attackIndex);
        }
    }

    public void AnimationEnableHitBox() {
        if(_playerCombat != null) {
            _playerCombat.AnimationEnableHitBox();
        }
    }

    public void AnimationDisableHitBox() {
        if(_playerCombat != null) {
            _playerCombat.AnimationDisableHitBox();
        }
    }
}
