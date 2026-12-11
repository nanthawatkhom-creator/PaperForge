using UnityEngine;

namespace PaperForge.Visual3D
{
    public class PaperForgeFloatBob3D : MonoBehaviour
    {
        [SerializeField] private float bobHeight = 0.12f;
        [SerializeField] private float bobSpeed = 3.2f;
        [SerializeField] private bool billboardToCamera = true;

        private Vector3 _startPos;
        private float _phase;
        private Camera _cam;

        private void Start()
        {
            _startPos = transform.position;
            _phase = (transform.position.x + transform.position.z) * 0.7f;
            _cam = Camera.main;
        }

        private void LateUpdate()
        {
            Vector3 p = _startPos;
            p.y += Mathf.Sin(Time.time * bobSpeed + _phase) * bobHeight;
            transform.position = p;

            if (billboardToCamera)
            {
                if (_cam == null) _cam = Camera.main;
                if (_cam != null) transform.rotation = _cam.transform.rotation;
            }
        }
    }
}
