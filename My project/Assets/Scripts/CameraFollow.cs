using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CameraFollow : MonoBehaviour
{
    [Header("Target to Follow")]
    public Transform target;

    [Header("Third Person Camera")]
    public float distance = 5.5f;
    public float heightOffset = 1.6f;
    public float pitchAngle = 20f;
    public float followSmooth = 12f;
    public float orbitSensitivity = 0.25f;
    public float keyOrbitSpeed = 90f;
    public float autoAlignSpeed = 2.2f;

    private float currentYaw = 0f;
    private float currentPitch = 20f;

    void Start()
    {
        currentPitch = pitchAngle;
        if (target != null)
        {
            currentYaw = target.eulerAngles.y;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        bool isDraggingMouse = false;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            currentYaw += delta.x * orbitSensitivity;
            currentPitch = Mathf.Clamp(currentPitch - delta.y * orbitSensitivity, 5f, 55f);
            isDraggingMouse = true;
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.qKey.isPressed)
            {
                currentYaw -= keyOrbitSpeed * Time.deltaTime;
                isDraggingMouse = true;
            }
            if (Keyboard.current.eKey.isPressed)
            {
                currentYaw += keyOrbitSpeed * Time.deltaTime;
                isDraggingMouse = true;
            }
        }
#endif

        if (!isDraggingMouse)
        {
            PlayerMovement pm = target.GetComponent<PlayerMovement>();
            if (pm != null && pm.IsMoving && !pm.IsMovingBackward)
            {
                currentYaw = Mathf.LerpAngle(currentYaw, target.eulerAngles.y, autoAlignSpeed * Time.deltaTime);
            }
        }

        Quaternion camRot = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Vector3 pivotPos = target.position + Vector3.up * heightOffset;
        Vector3 desiredPos = pivotPos - (camRot * Vector3.forward) * distance;

        if (desiredPos.y < 1.2f)
        {
            desiredPos.y = 1.2f;
        }

        transform.position = Vector3.Lerp(transform.position, desiredPos, followSmooth * Time.deltaTime);
        transform.LookAt(pivotPos + (camRot * Vector3.forward) * 1.5f);
    }

    public float GetYaw()
    {
        return currentYaw;
    }
}
