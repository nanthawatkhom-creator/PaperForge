using UnityEngine;

namespace PaperForge.Visual3D
{
    public class InkExplosionVfx3D : MonoBehaviour
    {
        private PaperForgeGameManager3D _manager;
        private SpriteRenderer _sr;
        private Sprite[] _frames;
        private float _timer;
        private Camera _cam;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _cam = Camera.main;
        }

        public void Play(PaperForgeGameManager3D mgr, Sprite[] frames, Material mat, Vector3 pos, float scale)
        {
            _manager = mgr;
            _frames = frames;
            _timer = 0f;
            transform.position = pos;
            transform.localScale = Vector3.one * scale;
            if (mat != null) _sr.sharedMaterial = mat;
            _sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (frames != null && frames.Length > 0) _sr.sprite = frames[0];
            _cam = Camera.main;
            if (_cam != null) transform.rotation = _cam.transform.rotation;
        }

        private void Update()
        {
            if (_frames == null || _frames.Length == 0) { _manager?.ReturnExplosion(this); return; }
            _timer += Time.deltaTime * 13f;
            int idx = Mathf.FloorToInt(_timer);
            if (idx >= _frames.Length)
            {
                _manager?.ReturnExplosion(this);
                return;
            }
            _sr.sprite = _frames[idx];
            if (_cam != null) transform.rotation = _cam.transform.rotation;
        }
    }
}
