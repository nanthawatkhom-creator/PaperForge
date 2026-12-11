using UnityEngine;

namespace PaperForge.Visual3D
{
    public class OrigamiStarPickup3D : MonoBehaviour, ICollectible
    {
        private PaperForgeGameManager3D _manager;
        private SpriteRenderer _sr;
        private int _starAmount = 12;
        private bool _isHeartMode = false;
        private float _phase;
        private Camera _cam;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _cam = Camera.main;
        }

        public void Activate(PaperForgeGameManager3D mgr, Sprite sprite, Material mat, Vector3 pos, int starAmount, bool heartMode)
        {
            _manager = mgr;
            _starAmount = starAmount;
            _isHeartMode = heartMode;
            _sr.sprite = sprite;
            if (mat != null) _sr.sharedMaterial = mat;
            _sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            _sr.color = heartMode ? new Color(1f, 0.55f, 0.58f, 1f) : new Color(1f, 0.96f, 0.72f, 1f);
            transform.position = new Vector3(pos.x, 0.58f, pos.z);
            transform.localScale = Vector3.one * (heartMode ? 0.65f : 0.58f);
            _phase = Random.Range(0f, 6.28f);
            _cam = Camera.main;
        }

        private void Update()
        {
            if (_manager == null || _manager.CurrentState != GameState.Playing || _manager.Player == null) return;

            Vector3 p = transform.position;
            p.y = 0.58f + Mathf.Sin(Time.time * 4.5f + _phase) * 0.12f;

            Vector3 toPlayer = _manager.Player.transform.position + Vector3.up * 0.6f - p;
            float dist = toPlayer.magnitude;
            // magnetic pull so collecting Paper Stars feels snappy & rewarding
            if (dist < 6.8f)
            {
                float pullSpeed = Mathf.Lerp(15.5f, 8.5f, dist / 6.8f);
                p += toPlayer.normalized * (pullSpeed * Time.deltaTime);
            }
            transform.position = p;

            if (_cam == null) _cam = Camera.main;
            if (_cam != null) transform.rotation = _cam.transform.rotation;

            if (dist < 0.95f)
            {
                Collect(_manager.Player);
            }
        }

        public void Collect(SketcherPlayer3D player)
        {
            if (player == null) return;
            if (_isHeartMode) player.Heal(28);
            else player.AddStars(_starAmount);

            _manager?.Sfx?.PlayPickup();
            _manager?.ReturnPickup(this);
        }
    }
}
