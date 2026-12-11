using UnityEngine;

namespace PaperForge.Visual3D
{
    // Explosive Kamikaze Origami Beetle Rushes player, locks on with a pulsing 3D Red Blast Ring,
    // and detonates for AoE damage (also damages nearby enemies if baited).
    public class KamikazeBeetleEnemy3D : EnemyBase3D
    {
        private bool _primed;
        private float _fuseTimer;
        private GameObject _ringGo;
        private const float BlastRadius = 3.25f;

        public override void SpawnActivate(PaperForgeGameManager3D mgr, SketcherPlayer3D player, Vector3 pos)
        {
            int wv = mgr != null && mgr.StageQueue.CurrentStage != null ? mgr.StageQueue.CurrentStage.StageNumber : 1;
            maxHP = 72 + (wv - 1) * 20;
            contactDamage = 18;
            scoreValue = 55;
            xpDrop = 12;
            hitRadius = 0.82f;
            animFps = 12f;
            IsArmored = false;
            _primed = false;
            _fuseTimer = 0.70f;
            EnsureRing();
            if (_ringGo != null) _ringGo.SetActive(false);
            base.SpawnActivate(mgr, player, pos);
        }

        private void EnsureRing()
        {
            if (_ringGo != null) return;
            _ringGo = new GameObject("Kamikaze_SketchBlastRing");
            _ringGo.transform.SetParent(transform, false);
            _ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _ringGo.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            var sr = _ringGo.AddComponent<SpriteRenderer>();
            Texture2D ringTex = manager != null && manager.Assets != null ? manager.Assets.vfxSketchDangerRingTex : null;
            if (ringTex != null)
            {
                sr.sprite = Sprite.Create(ringTex, new Rect(0, 0, ringTex.width, ringTex.height), new Vector2(0.5f, 0.5f), ringTex.width / (BlastRadius * 2f));
            }
            sr.sortingOrder = 5;
            _ringGo.SetActive(false);
        }

        protected override void ExecuteBehavior(float dt)
        {
            Vector3 toPlayer = playerTarget.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (!_primed)
            {
                if (dist > 0.01f) MoveToward(toPlayer / dist, 4.95f, dt);

                if (dist <= 2.95f)
                {
                    _primed = true;
                    _fuseTimer = 0.78f;
                    if (_ringGo != null) _ringGo.SetActive(true);
                    manager?.SpawnPopup(transform.position + Vector3.up * 1.9f, "BOMB!!", new Color(1f, 0.42f, 0.12f), 6.0f);
                }
            }
            else
            {
                _fuseTimer -= dt;
                float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * 38f);
                if (visualRenderer != null) visualRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.38f, 0.22f), flash);
                if (_ringGo != null)
                {
                    float sc = Mathf.Lerp(0.92f, 1.06f, flash);
                    _ringGo.transform.localScale = new Vector3(sc, sc, 1f);
                    _ringGo.transform.Rotate(0f, 0f, 95f * dt, Space.Self);
                }

                if (_fuseTimer <= 0f)
                {
                    if (_ringGo != null) _ringGo.SetActive(false);
                    manager.SpawnInkExplosion(transform.position + Vector3.up * 0.4f, 2.8f);
                    manager.ShakeCamera(0.32f, 0.20f);
                    manager.Sfx?.PlayBoom();

                    // Hurts player if inside blast ring, AND damages nearby enemies if baited
                    if (dist <= BlastRadius) playerTarget.TakeDamage(26, true);
                    manager.DealAreaDamage(transform.position, BlastRadius, 42, true, true);
                    TakeDamage(maxHP + 999, false);
                }
            }
        }

        protected override void OnDeath()
        {
            if (_ringGo != null) _ringGo.SetActive(false);
            base.OnDeath();
        }
    }
}
