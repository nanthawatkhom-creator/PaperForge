using UnityEngine;
using PaperForge.Visuals;

namespace PaperForge.Entities
{
    // final boss spawned after repairing all 3 seals (includes Phase 2 frenzy below 50% HP)
    public class GreatEraserBoss : EnemyBase
    {
        public override EnemyKind Kind => EnemyKind.GreatEraserBoss;
        public override string EnemyDisplayName => "THE GREAT ERASER";

        private enum BossState { IntroPause, Pursue, WindUpSlam, DashCharge }
        private BossState bossState = BossState.IntroPause;
        private float stateTimer;
        private Vector2 dashDir;
        private bool isPhaseTwo;

        protected override void ConfigureEnemyData()
        {
            InitializeStats(780, 2.55f);
            contactDamage = 18;
            scoreValue = 500;
            xpDropValue = 100;
            isPhaseTwo = false;
            bossState = BossState.IntroPause;
            stateTimer = 0.85f;

            if (animator != null && manager.Assets != null)
            {
                animator.SetBaseColor(Color.white);
                animator.Configure(manager.Assets.bossEraserAnimFrames, 6f, true, true);
            }
        }

        protected override void ExecuteBehavior(float dt)
        {
            // Trigger Phase 2 Frenzy when below 50% HP
            if (!isPhaseTwo && CurrentHP <= MaxHP / 2)
            {
                isPhaseTwo = true;
                baseMoveSpeed = 3.25f;
                animator?.SetBaseColor(new Color(1f, 0.78f, 0.78f));
                CameraController2D.Instance?.AddShake(0.35f, 0.25f);
                ProceduralSfx.Instance?.PlayBossSlam();
                PaperJuiceSpawner.SpawnShockwaveRing(transform.position, 0.6f, 5.2f, 0.45f, new Color(0.92f, 0.16f, 0.22f, 0.95f), 0.14f);
                manager.SpawnFloatingText(transform.position + Vector3.up * 1.5f, "PHASE 2: FRENZY ERASE!", new Color(0.90f, 0.12f, 0.18f));
            }

            Vector2 diff = playerTarget.transform.position - transform.position;
            float dist = diff.magnitude;
            Vector2 toPlayer = dist > 0.01f ? diff / dist : Vector2.right;

            switch (bossState)
            {
                case BossState.IntroPause:
                    rb.linearVelocity = Vector2.zero;
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        bossState = BossState.Pursue;
                        stateTimer = 1.8f;
                    }
                    break;

                case BossState.Pursue:
                    rb.linearVelocity = toPlayer * EffectiveMoveSpeed;
                    animator?.SetMoving(true);
                    animator?.SetFacingX(toPlayer.x, true);
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        bossState = BossState.WindUpSlam;
                        stateTimer = isPhaseTwo ? 0.58f : 0.72f;
                        dashDir = toPlayer;
                        rb.linearVelocity = Vector2.zero;
                        animator?.TriggerHitFlash(new Color(1f, 0.4f, 0.4f), stateTimer);
                        TriggerSquashPunch(0.82f, 1.28f, 0.45f);
                        PaperJuiceSpawner.SpawnShockwaveRing(transform.position, 0.5f, 4.0f, stateTimer, new Color(0.88f, 0.18f, 0.22f, 0.85f), 0.12f);
                        manager.SpawnFloatingText(transform.position + Vector3.up * 1.4f, isPhaseTwo ? "SUPER SLAM!" : "ERASE SLAM!", new Color(0.85f, 0.15f, 0.25f));
                    }
                    break;

                case BossState.WindUpSlam:
                    rb.linearVelocity = Vector2.zero;
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        int shots = isPhaseTwo ? 12 : 8;
                        float step = 360f / shots;
                        for (int i = 0; i < shots; i++)
                        {
                            float rad = (i * step) * Mathf.Deg2Rad;
                            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                            manager.SpawnEnemyProjectile(transform.position, dir, isPhaseTwo ? 7.0f : 6.2f, 14);
                        }
                        manager.SpawnInkExplosion(transform.position, 0, 0f, false);
                        CameraController2D.Instance?.AddShake(0.34f, 0.22f);
                        ProceduralSfx.Instance?.PlayBossSlam();

                        bossState = BossState.DashCharge;
                        stateTimer = isPhaseTwo ? 0.68f : 0.58f;
                    }
                    break;

                case BossState.DashCharge:
                    rb.linearVelocity = dashDir * (EffectiveMoveSpeed * (isPhaseTwo ? 3.35f : 3.0f));
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        bossState = BossState.Pursue;
                        stateTimer = isPhaseTwo ? 1.85f : 2.35f;
                    }
                    break;
            }
        }
    }
}
