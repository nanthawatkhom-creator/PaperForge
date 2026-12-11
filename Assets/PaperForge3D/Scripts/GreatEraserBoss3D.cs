using UnityEngine;

namespace PaperForge.Visual3D
{
    public class GreatEraserBoss3D : EnemyBase3D
    {
        public override bool IsBoss => true;
        public bool IsPhase2 => currentHP <= maxHP * 0.5f;

        private float _slamTimer;
        private float _slamWindup;
        private bool _isWindingSlam;
        private Vector3 _slamTargetPos;
        private float _burstTimer;
        private Transform _visT;
        private GameObject _dangerRingGo;
        private MeshRenderer _dangerRingMr;
        private const float SlamRadius = 3.85f;

        public override void SpawnActivate(PaperForgeGameManager3D mgr, SketcherPlayer3D player, Vector3 pos)
        {
            maxHP = 2600;
            contactDamage = 28;
            scoreValue = 800;
            xpDrop = 60;
            hitRadius = 1.48f;
            animFps = 7.5f;
            IsArmored = true;
            _slamTimer = 2.6f;
            _isWindingSlam = false;
            _slamWindup = 0f;
            _burstTimer = 1.55f;
            _visT = transform.Find("Visual_PaperCutout");
            EnsureDangerRing();
            base.SpawnActivate(mgr, player, pos);
        }

        private void EnsureDangerRing()
        {
            if (_dangerRingGo != null) return;
            _dangerRingGo = new GameObject("Boss_SketchSlamRing");
            _dangerRingGo.transform.SetParent(transform, false);
            _dangerRingGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _dangerRingGo.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            var sr = _dangerRingGo.AddComponent<SpriteRenderer>();
            Texture2D ringTex = manager != null && manager.Assets != null ? manager.Assets.vfxSketchDangerRingTex : null;
            if (ringTex != null)
            {
                sr.sprite = Sprite.Create(ringTex, new Rect(0, 0, ringTex.width, ringTex.height), new Vector2(0.5f, 0.5f), ringTex.width / (SlamRadius * 2f));
            }
            sr.sortingOrder = 5;
            _dangerRingGo.SetActive(false);
        }

        protected override void ExecuteBehavior(float dt)
        {
            Vector3 toPlayer = playerTarget.transform.position - transform.position;
            toPlayer.y = 0f;
            Vector3 fwd = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : Vector3.back;

            // Telegraphed Red-Ring Leap Slam
            if (_isWindingSlam)
            {
                _slamWindup -= dt;
                float prog = 1f - Mathf.Clamp01(_slamWindup / 0.85f);
                transform.position = Vector3.Lerp(transform.position, _slamTargetPos, dt * 3.4f);
                if (_visT != null)
                {
                    float lift = Mathf.Sin(prog * Mathf.PI) * 2.15f;
                    _visT.localPosition = new Vector3(0f, 0.02f + lift, 0f);
                }
                if (_dangerRingGo != null)
                {
                    _dangerRingGo.SetActive(true);
                    _dangerRingGo.transform.position = new Vector3(transform.position.x, 0.045f, transform.position.z);
                    float pulse = 0.92f + 0.08f * Mathf.Sin(Time.time * 24f);
                    _dangerRingGo.transform.localScale = new Vector3(pulse, pulse, 1f);
                    _dangerRingGo.transform.Rotate(0f, 0f, 65f * dt, Space.Self);
                }

                if (_slamWindup <= 0f)
                {
                    _isWindingSlam = false;
                    if (_visT != null) _visT.localPosition = new Vector3(0f, 0.02f, 0f);
                    if (_dangerRingGo != null) _dangerRingGo.SetActive(false);

                    // Shockwave Slam Damage if player didn't Dash out
                    manager.SpawnInkExplosion(transform.position + Vector3.up * 0.35f, 3.2f);
                    manager.ShakeCamera(0.42f, 0.25f);
                    manager?.Sfx?.PlayBoom();

                    Vector3 pd = playerTarget.transform.position - transform.position;
                    pd.y = 0f;
                    if (pd.magnitude <= SlamRadius)
                    {
                        playerTarget.TakeDamage(IsPhase2 ? 32 : 26, true);
                    }
                }
                return;
            }

            float moveSpeed = IsPhase2 ? 3.85f : 2.65f;
            MoveToward(fwd, moveSpeed, dt);

            // Spiral / Radial Ink Barrage
            _burstTimer -= dt;
            if (_burstTimer <= 0f)
            {
                _burstTimer = IsPhase2 ? 1.40f : 2.15f;
                int bolts = IsPhase2 ? 14 : 9;
                float baseAng = Time.time * 42f;
                for (int i = 0; i < bolts; i++)
                {
                    float ang = baseAng + i * (360f / bolts);
                    Vector3 d = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                    manager.SpawnEnemyProjectile(transform.position + Vector3.up * 0.9f, d, 16, IsPhase2 ? 9.4f : 7.8f);
                }
                manager?.Sfx?.PlaySlam();
            }

            // Trigger Telegraphed Leap Slam
            _slamTimer -= dt;
            if (_slamTimer <= 0f)
            {
                _slamTimer = IsPhase2 ? 2.6f : 3.9f;
                _isWindingSlam = true;
                _slamWindup = 0.85f;
                _slamTargetPos = PaperForgeArenaBounds.ClampInside(playerTarget.transform.position, 2.2f);
                manager?.SpawnPopup(transform.position + Vector3.up * 2.8f, "ERASER SLAM!", new Color(1f, 0.32f, 0.22f), 6.8f);
            }
        }
    }
}
