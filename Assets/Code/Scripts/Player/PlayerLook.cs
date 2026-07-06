using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : MonoBehaviour
{
    [SerializeField] private Transform playerBody;
    [SerializeField] private float sensitivity = 2f;
    [SerializeField] private float pitchClamp = 89f;

    private float pitch;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    
    public void Look(InputAction.CallbackContext context)
    {
        UpdateLook(context.ReadValue<Vector2>());
    }

    private void UpdateLook(Vector2 lookDelta)
    {
        float mouseX = lookDelta.x * sensitivity;
        float mouseY = lookDelta.y * sensitivity;

        pitch = Mathf.Clamp(pitch - mouseY, -pitchClamp, pitchClamp);
        transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        playerBody.Rotate(Vector3.up * mouseX);
    }
}