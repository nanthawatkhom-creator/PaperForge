using UnityEngine;
using PaperForge.Core;
using PaperForge.Visuals;

namespace PaperForge.Entities
{
    public enum EnemyKind
    {
        InkSpider,
        FountainSpitter,
        StaplerBrute,
        GreatEraserBoss
    }

    // base enemy class, subclasses override ExecuteBehavior() for their own AI
    public abstract class EnemyBase : EntityBase
    {
        public abstract EnemyKind Kind { get; }
        public abstract string EnemyDisplayName { get; }

        protected PaperForgeGameManager manager;
        protected SketcherPlayer playerTarget;
        protected int contactDamage = 10;
        protected int scoreValue = 25;
        protected int xpDropValue = 14;
        private float contactCooldown;

        public virtual void SpawnActivate(PaperForgeGameManager gameManager, SketcherPlayer player, Vector3 pos)
        {
            manager = gameManager;
            playerTarget = player;
            transform.position = pos;
            contactCooldown = 0.25f;
            ConfigureEnemyData();
        }

        protected abstract void ConfigureEnemyData();
        protected abstract void ExecuteBehavior(float dt);

        protected override void Update()
        {
            base.Update();
            if (IsDead || manager == null || !manager.IsPlaying || playerTarget == null || playerTarget.IsDead)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            if (contactCooldown > 0f) contactCooldown -= Time.deltaTime;
            ExecuteBehavior(Time.deltaTime);

            // Clamp inside arena
            Vector2 bounds = manager.ArenaHalfSize + new Vector2(0.8f, 0.8f);
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, -bounds.x, bounds.x);
            p.y = Mathf.Clamp(p.y, -bounds.y, bounds.y);
            transform.position = p;
        }

        private void TryDamagePlayer(Collider2D other)
        {
            if (IsDead || contactCooldown > 0f || manager == null || !manager.IsPlaying) return;
            var player = other.GetComponent<SketcherPlayer>();
            if (player != null)
            {
                player.TakeDamage(contactDamage);
                contactCooldown = 0.75f;
            }
        }

        private void OnTriggerStay2D(Collider2D other) => TryDamagePlayer(other);
        private void OnCollisionStay2D(Collision2D collision) => TryDamagePlayer(collision.collider);

        protected override void OnDamagedFeedback(int amount, bool isCrit)
        {
            string label = isCrit ? $"-{amount} CRIT!" : $"-{amount}";
            Color col = isCrit ? new Color(0.92f, 0.36f, 0.08f) : new Color(0.18f, 0.16f, 0.20f);
            manager?.SpawnFloatingText(transform.position + Vector3.up * 0.75f, label, col);
        }

        protected override void OnDeath()
        {
            rb.linearVelocity = Vector2.zero;
            manager?.OnEnemyDefeated(this, scoreValue, xpDropValue);
        }
    }
}
