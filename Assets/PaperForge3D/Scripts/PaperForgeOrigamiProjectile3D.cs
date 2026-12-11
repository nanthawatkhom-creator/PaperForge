using UnityEngine;

namespace PaperForge.Visual3D
{
    public class PaperForgeOrigamiProjectile3D : MonoBehaviour
    {
        [SerializeField] private float speed = 11f;
        [SerializeField] private float lifetime = 1.8f;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobFrequency = 10f;

        private Vector3 _dir;
        private float _age;
        private float _baseY;
        private Camera _cam;

        public void Launch(Vector3 direction)
        {
            direction.y = 0f;
            _dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            _baseY = transform.position.y;
            _cam = Camera.main;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 pos = transform.position + _dir * (speed * Time.deltaTime);
            pos.y = _baseY + Mathf.Sin(_age * bobFrequency) * bobAmplitude;
            transform.position = pos;

            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                transform.rotation = _cam.transform.rotation;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) return;
            if (!other.isTrigger)
            {
                Destroy(gameObject);
            }
        }
    }
}
