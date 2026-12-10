using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMouseControl : MonoBehaviour
{
    [SerializeField]
    private CinemachineInputAxisController inputController;

    private void Update()
    {
        bool looking = Mouse.current != null &&
                       Mouse.current.rightButton.isPressed;

        inputController.enabled = looking;

        Cursor.lockState = looking
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !looking;
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}