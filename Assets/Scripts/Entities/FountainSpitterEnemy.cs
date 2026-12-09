using UnityEngine;
using PaperForge.Visuals;

namespace PaperForge.Entities
{
    // ranged enemy that keeps distance and shoots ink drops
    public class FountainSpitterEnemy : EnemyBase
    {
        public override EnemyKind Kind => EnemyKind.FountainSpitter;
        public override string EnemyDisplayName => "Fountain Spitter";

        private float preferredRange = 5.4f;
        private float shootTimer;

        protected override void ConfigureEnemyData()
        {
            InitializeStats(48, 2.35f);
            contactDamage = 12;
            scoreValue = 35;
            xpDropValue = 20;
            shootTimer = Random.Range(1.2f, 2.2f);
            if (animator != null && manager.Assets != null)
            {
                animator.Configure(manager.Assets.spitterAnimFrames, 7f, true, true);
            }
        }

        protected override void ExecuteBehavior(float dt)
        {
            Vector2 diff = playerTarget.transform.position - transform.position;
            float dist = diff.magnitude;
            Vector2 toPlayer = dist > 0.01f ? diff / dist : Vector2.right;

            if (dist > preferredRange + 0.8f)
            {
                rb.linearVelocity = toPlayer * EffectiveMoveSpeed;
            }
            else if (dist < preferredRange - 1.2f)
            {
                rb.linearVelocity = -toPlayer * (EffectiveMoveSpeed * 0.75f);
            }
            else
            {
                // Strafe orbit
                Vector2 strafe = new Vector2(-toPlayer.y, toPlayer.x);
                rb.linearVelocity = strafe * (EffectiveMoveSpeed * 0.55f);
            }

            animator?.SetMoving(rb.linearVelocity.sqrMagnitude > 0.1f);
            animator?.SetFacingX(toPlayer.x, false);

            shootTimer -= dt;
            if (shootTimer <= 0f)
            {
                shootTimer = playerTarget.IsOverclocked ? 1.85f : 2.35f;
                manager.SpawnEnemyProjectile(transform.position, toPlayer, 6.8f, 12);
                ProceduralSfx.Instance?.PlayDart();
            }
        }
    }
}
