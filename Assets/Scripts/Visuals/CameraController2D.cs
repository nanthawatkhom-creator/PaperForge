using UnityEngine;

namespace PaperForge.Visuals
{
    // smooth 2D follow camera clamped inside the sketchbook map + screen shake
    public class CameraController2D : MonoBehaviour
    {
        public static CameraController2D Instance { get; private set; }

        [SerializeField] private Transform target;
        [SerializeField] private float smoothSpeed = 7.5f;
        [SerializeField] private Vector2 clampLimit = new Vector2(6.5f, 3.8f);

        private float shakeTimer;
        private float shakeMagnitude;

        private void Awake()
        {
            Instance = this;
        }

        public void SetTarget(Transform newTarget, Vector2 arenaClamp)
        {
            target = newTarget;
            clampLimit = arenaClamp;
        }

        public void AddShake(float magnitude, float duration = 0.14f)
        {
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = new Vector3(
                Mathf.Clamp(target.position.x, -clampLimit.x, clampLimit.x),
                Mathf.Clamp(target.position.y, -clampLimit.y, clampLimit.y),
                -10f
            );

            Vector3 smoothPos = Vector3.Lerp(transform.position, desired, Time.deltaTime * smoothSpeed);

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                Vector2 offset = Random.insideUnitCircle * shakeMagnitude;
                smoothPos += new Vector3(offset.x, offset.y, 0f);
                if (shakeTimer <= 0f) shakeMagnitude = 0f;
            }

            transform.position = smoothPos;
        }
    }
}
