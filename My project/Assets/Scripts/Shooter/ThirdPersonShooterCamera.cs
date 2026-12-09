using UnityEngine;
using UnityEngine.InputSystem;

namespace ShooterGame
{
    public class ThirdPersonShooterCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.55f, 0f);
        [SerializeField] private float rightShoulderOffset = 0.72f;
        [SerializeField] private float distance = 3.8f;
        [SerializeField] private float mouseSensitivity = 0.18f;
        [SerializeField] private float minPitch = -35f;
        [SerializeField] private float maxPitch = 60f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private float yaw;
        private float pitch = 14f;
        private float recoilOffset;
        private float targetPivotY = 1.55f;

        public float Yaw => yaw;
        public float Pitch => pitch;

        public void SetStanceHeight(float height)
        {
            targetPivotY = height;
        }

        public void AddRecoil(float kick)
        {
            recoilOffset = Mathf.Clamp(recoilOffset + kick, 0f, 6f);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
            }
        }

        private void Start()
        {
            if (target == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) target = p.transform;
            }
            if (target != null) yaw = target.eulerAngles.y;
            LockCursor(true);
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            bool canRotate = ShooterGameManager.Instance == null || (!ShooterGameManager.Instance.IsPaused && !ShooterGameManager.Instance.IsGameOver);
            if (canRotate)
            {
                float sens = GameSettingsManager.Instance != null
                    ? GameSettingsManager.Instance.MouseSensitivity * 0.12f
                    : mouseSensitivity;
                Vector2 delta = ReadLookDelta();
                yaw += delta.x * sens;
                pitch -= delta.y * sens;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            pivotOffset.y = Mathf.Lerp(pivotOffset.y, targetPivotY, Time.deltaTime * 10f);
            recoilOffset = Mathf.Lerp(recoilOffset, 0f, Time.deltaTime * 14f);
            Quaternion rot = Quaternion.Euler(pitch - recoilOffset, yaw, 0f);
            Vector3 pivot = target.position + pivotOffset + rot * (Vector3.right * rightShoulderOffset);
            Vector3 desiredPos = pivot - (rot * Vector3.forward) * distance;

            if (Physics.SphereCast(pivot, 0.22f, (desiredPos - pivot).normalized, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.CompareTag("Player"))
                {
                    desiredPos = pivot + (desiredPos - pivot).normalized * Mathf.Max(0.8f, hit.distance - 0.1f);
                }
            }

            if (Terrain.activeTerrain != null)
            {
                float groundY = Terrain.activeTerrain.SampleHeight(desiredPos) + Terrain.activeTerrain.transform.position.y;
                if (desiredPos.y < groundY + 0.45f)
                {
                    desiredPos.y = groundY + 0.45f;
                }
            }

            transform.position = desiredPos;
            transform.rotation = rot;
        }

        private Vector2 ReadLookDelta()
        {
            if (Mouse.current != null)
            {
                return Mouse.current.delta.ReadValue();
            }
            return new Vector2(Input.GetAxis("Mouse X") * 12f, Input.GetAxis("Mouse Y") * 12f);
        }
    }
}
