using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMouseControl : MonoBehaviour
{
    [SerializeField]
    private CinemachineInputAxisController inputController;

    private void OnEnable()
    {
        if (inputController == null)
            inputController = GetComponent<CinemachineInputAxisController>();
        if (inputController != null)
            inputController.ReadControlValueOverride = ReadCameraInput;
    }

    private void Update()
    {
        bool looking = Mouse.current != null &&
                       Mouse.current.rightButton.isPressed;

        Cursor.lockState = looking
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !looking;
    }

    private void OnDisable()
    {
        if (inputController != null)
            inputController.ReadControlValueOverride = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private static float ReadCameraInput(
        InputAction action,
        IInputAxisOwner.AxisDescriptor.Hints hint,
        Object context,
        CinemachineInputAxisController.Reader.ControlValueReader defaultReader)
    {
        float value = defaultReader(action, hint, context, null);

        // Musdelta innehåller redan bildrutans förflyttning. Cinemachine ska därför
        // inte multiplicera den med deltaTime en gång till. Styrspaken lämnas orörd.
        if (action.activeControl != null && action.activeControl.device is Mouse && Time.deltaTime > 0f)
            return value / Time.deltaTime;
        return value;
    }
}
