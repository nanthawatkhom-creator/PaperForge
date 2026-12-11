using UnityEngine;

namespace PaperForge.Visual3D
{
    // 6-Directional facing sectors relative to the active 3D camera.
    // Base drawn sprite rows: 0 = S (Front), 1 = SE (Front-Right), 2 = NE (Back-Right), 3 = N (...
    // SW and NW automatically mirror SE and NE via SpriteRenderer.flipX = true.
    public enum FacingDir6
    {
        S  = 0, // Front (towards camera)
        SE = 1, // Front-Right
        NE = 2, // Back-Right
        N  = 3, // Back (away from camera)
        NW = 4, // Back-Left (mirrored NE)
        SW = 5 // Front-Left (mirrored SE)
    }

    // Keeps a 2D paper-cutout SpriteRenderer facing the 3D camera (SOULBOUND / HD-2D style)
    // and resolves which of the 6 directional facings to display based on character facing vector.
    [DisallowMultipleComponent]
    public class PaperForgeBillboard6Dir : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Camera targetCamera;

        [Header("Billboard Settings")]
        [Tooltip("Match full camera pitch (recommended for 45-55 deg tilted diorama cameras like SOULBOUND) or lock Y-axis only.")]
        [SerializeField] private bool matchCameraPitch = true;

        [Tooltip("Tilt slightly back toward the camera if matchCameraPitch is false (degrees).")]
        [SerializeField] private float verticalTiltDegrees = 20f;

        [Tooltip("Enable casting & receiving real 3D shadows on the sketchbook diorama floor.")]
        [SerializeField] private bool enable3DShadows = true;

        // <summary>Current resolved 6-way direction relative to camera.</summary>
        public FacingDir6 CurrentDirection { get; private set; } = FacingDir6.S;

        // <summary>Row index (0..3) in the 4-row sprite sheet (0=S, 1=SE, 2=NE, 3=N).</summary>
        public int BaseRowIndex { get; private set; } = 0;

        // <summary>Whether SpriteRenderer.flipX should be active (true for SW and NW).</summary>
        public bool IsFlippedX { get; private set; } = false;

        // <summary>World-space XZ facing vector of this character.</summary>
        public Vector3 WorldFacingXZ { get; private set; } = Vector3.back;

        private void Awake()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (targetCamera == null)
                targetCamera = Camera.main;

            if (enable3DShadows && spriteRenderer != null)
            {
                spriteRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                spriteRenderer.receiveShadows = true;
            }
        }

        // Call whenever character moves or aims (pass world-space velocity or aim vector).
        public void SetFacingDirection(Vector3 worldDirection)
        {
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude > 0.0001f)
            {
                WorldFacingXZ = worldDirection.normalized;
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            UpdateBillboardTransform();
            Resolve6Direction();
        }

        private void UpdateBillboardTransform()
        {
            if (spriteRenderer == null) return;
            Transform t = spriteRenderer.transform;

            if (matchCameraPitch)
            {
                t.rotation = targetCamera.transform.rotation;
            }
            else
            {
                Vector3 camForward = targetCamera.transform.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.0001f)
                {
                    Quaternion yawRot = Quaternion.LookRotation(camForward.normalized, Vector3.up);
                    t.rotation = yawRot * Quaternion.Euler(verticalTiltDegrees, 0f, 0f);
                }
            }
        }

        private void Resolve6Direction()
        {
            // Project camera forward & right onto ground plane XZ
            Vector3 camForward = targetCamera.transform.forward;
            camForward.y = 0f;
            camForward = camForward.sqrMagnitude > 0.0001f ? camForward.normalized : Vector3.forward;

            Vector3 camRight = targetCamera.transform.right;
            camRight.y = 0f;
            camRight = camRight.sqrMagnitude > 0.0001f ? camRight.normalized : Vector3.right;

            // Relative facing in camera-screen XZ space
            // dotForward > 0 means facing away from camera (North / Back)
            // dotForward < 0 means facing toward camera (South / Front)
            // dotRight > 0 means facing screen-right (East)
            float relZ = Vector3.Dot(WorldFacingXZ, camForward);
            float relX = Vector3.Dot(WorldFacingXZ, camRight);

            // Angle in degrees where 0 = South (toward camera), +90 = East (right), +-180 = North (away), -90 = West (left)
            float angleDeg = Mathf.Atan2(relX, -relZ) * Mathf.Rad2Deg;

            // Add +-5 deg sector hysteresis around current facing so walking pure East (+90) or West (-90) NEVER flickers
            float centerDeg = CurrentDirection switch
            {
                FacingDir6.S  =>    0f,
                FacingDir6.SE =>   60f,
                FacingDir6.NE =>  120f,
                FacingDir6.N  =>  180f,
                FacingDir6.NW => -120f,
                _             =>  -60f
            };
            if (Mathf.Abs(Mathf.DeltaAngle(angleDeg, centerDeg)) < 35f)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = IsFlippedX;
                return;
            }

            // Divide 360 deg cleanly into 6 equal 60-degree hex sectors
            // S: [-30, +30)
            // SE: [+30, +90)
            // NE: [+90, +150)
            // N: [+150, 180] or [-180, -150)
            // NW: [-150, -90)
            // SW: [-90, -30)
            if (angleDeg >= -30f && angleDeg < 30f)
            {
                CurrentDirection = FacingDir6.S;
                BaseRowIndex = 0;
                IsFlippedX = false;
            }
            else if (angleDeg >= 30f && angleDeg < 90f)
            {
                CurrentDirection = FacingDir6.SE;
                BaseRowIndex = 1;
                IsFlippedX = false;
            }
            else if (angleDeg >= 90f && angleDeg < 150f)
            {
                CurrentDirection = FacingDir6.NE;
                BaseRowIndex = 2;
                IsFlippedX = false;
            }
            else if (angleDeg >= 150f || angleDeg < -150f)
            {
                CurrentDirection = FacingDir6.N;
                BaseRowIndex = 3;
                IsFlippedX = false;
            }
            else if (angleDeg >= -150f && angleDeg < -90f)
            {
                CurrentDirection = FacingDir6.NW;
                BaseRowIndex = 2; // Mirror NE
                IsFlippedX = true;
            }
            else // [-90, -30)
            {
                CurrentDirection = FacingDir6.SW;
                BaseRowIndex = 1; // Mirror SE
                IsFlippedX = true;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = IsFlippedX;
            }
        }
    }
}
