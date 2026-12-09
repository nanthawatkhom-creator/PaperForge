using UnityEngine;
using PaperForge.Visuals;

namespace PaperForge.Entities
{
    // tanky stapler enemy that pauses to telegraph then dashes
    public class StaplerBruteEnemy : EnemyBase
    {
        public override EnemyKind Kind => EnemyKind.StaplerBrute;
        public override string EnemyDisplayName => "Stapler Brute";

        private enum State { Stalking, Telegraphing, Charging }
        private State state = State.Stalking;
        private float stateTimer;
        private Vector2 chargeDir;

        protected override void ConfigureEnemyData()
        {
            InitializeStats(105, 1.95f);
            contactDamage = 18;
            scoreValue = 60;
            xpDropValue = 30;
            state = State.Stalking;
            stateTimer = 2.0f;
            if (animator != null && manager.Assets != null)
            {
                animator.Configure(manager.Assets.staplerAnimFrames, 6f, true, true);
            }
        }

        protected override void ExecuteBehavior(float dt)
        {
            Vector2 diff = playerTarget.transform.position - transform.position;
            float dist = diff.magnitude;
            Vector2 toPlayer = dist > 0.01f ? diff / dist : Vector2.right;

            switch (state)
            {
                case State.Stalking:
                    rb.linearVelocity = toPlayer * EffectiveMoveSpeed;
                    animator?.SetMoving(true);
                    animator?.SetFacingX(toPlayer.x, false);
                    stateTimer -= dt;
                    if (stateTimer <= 0f && dist < 6.8f)
                    {
                        state = State.Telegraphing;
                        stateTimer = 0.50f;
                        chargeDir = toPlayer;
                        rb.linearVelocity = Vector2.zero;
                        animator?.TriggerHitFlash(new Color(1f, 0.55f, 0.35f), 0.45f);
                    }
                    break;

                case State.Telegraphing:
                    rb.linearVelocity = Vector2.zero;
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        state = State.Charging;
                        stateTimer = 0.48f;
                        ProceduralSfx.Instance?.PlayScissor();
                    }
                    break;

                case State.Charging:
                    rb.linearVelocity = chargeDir * (EffectiveMoveSpeed * 3.6f);
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        state = State.Stalking;
                        stateTimer = 2.4f;
                    }
                    break;
            }
        }
    }
}
