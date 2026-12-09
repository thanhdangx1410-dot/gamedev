using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float forwardSpeed = 8f;
    public float horizontalSpeed = 8f;
    public float mapHalfLimit = 85f;
    public float turnSmooth = 12f;

    [Header("Jump")]
    public float jumpForce = 7.5f;
    public float groundCheckY = 1.15f;

    private Rigidbody rb;
    private Vector3 moveDirection;
    private bool jumpRequested;

    public bool IsMoving { get; private set; }
    public bool IsMovingBackward { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (GetComponent<CharacterVisual>() == null)
        {
            gameObject.AddComponent<CharacterVisual>();
        }

        if (GetComponent<PlayerExperience>() == null)
        {
            gameObject.AddComponent<PlayerExperience>();
        }

        if (GetComponent<PlayerStats>() == null)
        {
            gameObject.AddComponent<PlayerStats>();
        }

        if (PlayerFeedback.Instance == null)
        {
            GameObject fbObj = new GameObject("PlayerFeedback");
            fbObj.AddComponent<PlayerFeedback>();
        }

        if (ExperienceUI.Instance == null)
        {
            GameObject xpUiObj = new GameObject("ExperienceUI");
            xpUiObj.AddComponent<ExperienceUI>();
        }
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver)
        {
            IsMoving = false;
            IsMovingBackward = false;
            return;
        }

        float moveX = 0f;
        float moveZ = 0f;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveX -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveX += 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveZ += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveZ -= 1f;
            if (Keyboard.current.spaceKey.wasPressedThisFrame) jumpRequested = true;
        }
#endif

        if (moveX == 0f && moveZ == 0f)
        {
            try
            {
                moveX = Input.GetAxisRaw("Horizontal");
                moveZ = Input.GetAxisRaw("Vertical");
            }
            catch { }
        }

        if (!jumpRequested)
        {
            try
            {
                if (Input.GetButtonDown("Jump")) jumpRequested = true;
            }
            catch { }
        }

        IsMovingBackward = moveZ < -0.1f && Mathf.Abs(moveX) < 0.1f;

        Vector3 inputDir = new Vector3(moveX, 0f, moveZ);
        IsMoving = inputDir.sqrMagnitude > 0.01f;

        if (IsMoving)
        {
            Vector3 camForward = Vector3.forward;
            Vector3 camRight = Vector3.right;
            if (Camera.main != null)
            {
                camForward = Camera.main.transform.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.001f) camForward.Normalize();
                else camForward = Vector3.forward;

                camRight = Camera.main.transform.right;
                camRight.y = 0f;
                if (camRight.sqrMagnitude > 0.001f) camRight.Normalize();
                else camRight = Vector3.right;
            }

            moveDirection = (camForward * moveZ + camRight * moveX).normalized;
            Quaternion targetRot = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSmooth * Time.deltaTime);
        }
        else
        {
            moveDirection = Vector3.zero;
        }
    }

    void FixedUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameOver)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
            }
            return;
        }

        float moveSpeed = Mathf.Max(forwardSpeed, horizontalSpeed);

        if (rb != null)
        {
            float nextVelY = rb.linearVelocity.y;
            if (jumpRequested && transform.position.y <= groundCheckY)
            {
                nextVelY = jumpForce;
            }
            jumpRequested = false;

            Vector3 vel = new Vector3(moveDirection.x * moveSpeed, nextVelY, moveDirection.z * moveSpeed);
            rb.linearVelocity = vel;

            Vector3 clampedPos = rb.position;
            clampedPos.x = Mathf.Clamp(clampedPos.x, -mapHalfLimit, mapHalfLimit);
            clampedPos.z = Mathf.Clamp(clampedPos.z, -mapHalfLimit, mapHalfLimit);
            if (clampedPos != rb.position)
            {
                rb.position = clampedPos;
            }
        }
        else
        {
            jumpRequested = false;
            Vector3 nextPos = transform.position + moveDirection * moveSpeed * Time.fixedDeltaTime;
            nextPos.x = Mathf.Clamp(nextPos.x, -mapHalfLimit, mapHalfLimit);
            nextPos.z = Mathf.Clamp(nextPos.z, -mapHalfLimit, mapHalfLimit);
            transform.position = nextPos;
        }
    }
}
