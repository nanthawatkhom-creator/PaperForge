using UnityEngine;

namespace PaperForge.Entities
{
    // fast spider enemy that weaves toward the player
    public class InkSpiderEnemy : EnemyBase
    {
        public override EnemyKind Kind => EnemyKind.InkSpider;
        public override string EnemyDisplayName => "Ink Spider";

        private float weavePhase;

        protected override void ConfigureEnemyData()
        {
            InitializeStats(34, 3.25f);
            contactDamage = 10;
            scoreValue = 20;
            xpDropValue = 14;
            weavePhase = Random.Range(0f, Mathf.PI * 2f);
            if (animator != null && manager.Assets != null)
            {
                animator.Configure(manager.Assets.spiderAnimFrames, 10f, true, true);
            }
        }

        protected override void ExecuteBehavior(float dt)
        {
            weavePhase += dt * 4.5f;
            Vector2 toPlayer = (playerTarget.transform.position - transform.position).normalized;
            Vector2 perp = new Vector2(-toPlayer.y, toPlayer.x);
            Vector2 dir = (toPlayer + perp * Mathf.Sin(weavePhase) * 0.28f).normalized;

            float rushMult = playerTarget.IsOverclocked ? 1.22f : 1f;
            rb.linearVelocity = dir * (EffectiveMoveSpeed * rushMult);

            animator?.SetMoving(true);
            animator?.SetFacingX(toPlayer.x, false);
        }
    }
}
