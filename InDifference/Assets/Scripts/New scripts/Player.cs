using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    [SerializeField] private PlayerCamera _playerCamera;

    [SerializeField] private Transform _cameraFollowPoint;
    [SerializeField] private CharacterController _characterController;

    [Header("Input Actions")]
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _lookAction;
    [SerializeField] private InputActionReference _zoomAction;
    [SerializeField] private InputActionReference _jumpAction;
    [SerializeField] private InputActionReference _dashAction;

    private Vector3 _lookInputVector;

    private void OnEnable() {
        _moveAction.action.Enable();
        _lookAction.action.Enable();
        _zoomAction.action.Enable();
        _jumpAction.action.Enable();
        _dashAction.action.Enable();

    }
    private void OnDisable() {
        _moveAction.action.Disable();
        _lookAction.action.Disable();
        _zoomAction.action.Disable();
        _jumpAction.action.Disable();
        _dashAction.action.Disable();
    }


    private void Start() {
        _playerCamera.SetFollowTransform(_cameraFollowPoint);
    }

    private void HandleCameraInput() {
        Vector2 lookInput = _lookAction.action.ReadValue<Vector2>();

        _lookInputVector = new Vector3(lookInput.x, lookInput.y, 0f);

        float scrollInput = -_zoomAction.action.ReadValue<Vector2>().y / 120f;

        _playerCamera.UpdateWithInput(Time.deltaTime, scrollInput, _lookInputVector);
    }

    private void HandleCharacterInputs() {
        Vector2 moveInput = _moveAction.action.ReadValue<Vector2>();

        PlayerInputs inputs = new PlayerInputs();

        inputs.MoveAxisForward = moveInput.y;
        inputs.MoveAxisRight = moveInput.x;
        
        inputs.CameraRotation = _playerCamera.transform.rotation;
        inputs.JumpPressed = _jumpAction.action.WasPressedThisFrame();
        inputs.DashPressed = _dashAction.action.WasPressedThisFrame();

        _characterController.SetInputs(ref inputs);
    }

    private void Update() {
        HandleCharacterInputs();
    }

    private void LateUpdate() {
        HandleCameraInput();
    }
}
