using System.Collections.Generic;
using UnityEngine;
using PaperForge.Core;
using PaperForge.Entities;
using PaperForge.Obstacles;
using PaperForge.Visuals;

namespace PaperForge.Combat
{
    // pooled projectile handling homing, pierce, bounce, burn, and splash AoE
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class ProjectileBase : MonoBehaviour
    {
        private PaperForgeGameManager manager;
        private SpriteRenderer sr;
        private SpriteSheetAnimator animator;

        private Vector2 direction;
        private float speed;
        private int damage;
        private bool isEnemyShot;
        private int pierceRemaining;
        private int bounceRemaining;
        private bool isHoming;
        private float explodeRadius;
        private bool applyBurn;
        private float spinSpeed;
        private float lifeTimer;
        private readonly HashSet<EnemyBase> hitEnemies = new HashSet<EnemyBase>();

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            animator = GetComponent<SpriteSheetAnimator>();
            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
        }

        public void Launch(
            PaperForgeGameManager gameManager,
            Vector3 startPos,
            Vector2 dir,
            float projSpeed,
            int projDamage,
            bool enemyShot,
            Sprite staticSprite,
            Sprite[] animFrames,
            int pierceCount,
            int bounceCount,
            bool homing,
            float aoeRadius,
            bool burn,
            float scale,
            float spin = 0f)
        {
            manager = gameManager;
            transform.position = startPos;
            transform.localScale = Vector3.one * scale;
            direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            speed = projSpeed;
            damage = projDamage;
            isEnemyShot = enemyShot;
            pierceRemaining = pierceCount;
            bounceRemaining = bounceCount;
            isHoming = homing;
            explodeRadius = aoeRadius;
            applyBurn = burn;
            spinSpeed = spin;
            lifeTimer = enemyShot ? 3.2f : 2.8f;
            hitEnemies.Clear();

            if (animFrames != null && animFrames.Length > 1 && animator != null)
            {
                animator.enabled = true;
                animator.Configure(animFrames, 12f, true, false);
            }
            else
            {
                if (animator != null) animator.enabled = false;
                if (sr != null)
                {
                    sr.sprite = staticSprite;
                    sr.color = applyBurn ? new Color(1f, 0.82f, 0.62f) : Color.white;
                }
            }

            UpdateRotation();
        }

        private void Update()
        {
            if (manager == null || !manager.IsPlaying) return;

            float dt = Time.deltaTime;
            lifeTimer -= dt;
            if (lifeTimer <= 0f)
            {
                if (explodeRadius > 0f) TriggerExplosion();
                ReturnSelf();
                return;
            }

            if (isHoming && !isEnemyShot)
            {
                EnemyBase target = manager.FindNearestEnemy(transform.position, 11f, hitEnemies);
                if (target != null)
                {
                    Vector2 desired = ((Vector2)(target.transform.position - transform.position)).normalized;
                    direction = Vector2.Lerp(direction, desired, dt * 6.5f).normalized;
                }
            }

            transform.position += (Vector3)(direction * (speed * dt));

            if (Mathf.Abs(spinSpeed) > 1f)
            {
                transform.Rotate(0f, 0f, spinSpeed * dt);
            }
            else
            {
                UpdateRotation();
            }

            // Out of sketchbook bounds cleanup
            Vector2 maxB = manager.ArenaHalfSize + new Vector2(2f, 2f);
            if (Mathf.Abs(transform.position.x) > maxB.x || Mathf.Abs(transform.position.y) > maxB.y)
            {
                ReturnSelf();
            }
        }

        private void UpdateRotation()
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!gameObject.activeSelf || manager == null || !manager.IsPlaying) return;

            // Metal Ruler Barriers block enemy ink projectiles (tactical cover)
            if (other.GetComponent<RulerBarrierObstacle>() != null)
            {
                if (isEnemyShot)
                {
                    ReturnSelf();
                }
                else if (explodeRadius > 0f)
                {
                    TriggerExplosion();
                    ReturnSelf();
                }
                return;
            }

            if (isEnemyShot)
            {
                var player = other.GetComponent<SketcherPlayer>();
                if (player != null)
                {
                    player.TakeDamage(damage);
                    ReturnSelf();
                }
                return;
            }

            var enemy = other.GetComponent<EnemyBase>();
            if (enemy == null || enemy.IsDead) return;
            if (hitEnemies.Contains(enemy)) return;
            hitEnemies.Add(enemy);

            bool isCrit = damage >= 22 || applyBurn;
            if (explodeRadius > 0f)
            {
                TriggerExplosion();
                ReturnSelf();
                return;
            }

            enemy.TakeDamage(damage, isCrit);
            if (applyBurn) enemy.ApplyBurn(2.8f, 6);
            ProceduralSfx.Instance?.PlayHit();

            if (bounceRemaining > 0)
            {
                bounceRemaining--;
                EnemyBase nextTarget = manager.FindNearestEnemy(transform.position, 8f, hitEnemies);
                if (nextTarget != null)
                {
                    direction = ((Vector2)(nextTarget.transform.position - transform.position)).normalized;
                    lifeTimer = Mathf.Max(lifeTimer, 1.2f);
                    return;
                }
            }

            if (pierceRemaining > 0)
            {
                pierceRemaining--;
                return;
            }

            ReturnSelf();
        }

        private void TriggerExplosion()
        {
            manager.SpawnInkExplosion(transform.position, damage, explodeRadius, applyBurn);
            CameraController2D.Instance?.AddShake(0.18f, 0.14f);
            ProceduralSfx.Instance?.PlayInkBoom();
        }

        private void ReturnSelf()
        {
            manager?.ReturnProjectile(this);
        }
    }
}
