using System;
using UnityEngine;
using PaperForge.Interfaces;
using PaperForge.Visuals;

namespace PaperForge.Entities
{
    // base class for player and enemies (hp, burn dot, hit flash)
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EntityBase : MonoBehaviour, IDamageable
    {
        [SerializeField] protected int maxHP = 100;
        [SerializeField] protected float baseMoveSpeed = 4.5f;

        private int currentHP;
        private float speedMultiplier = 1f;
        private float burnTimer;
        private float burnTickTimer;
        private int burnDamagePerTick = 5;

        protected Rigidbody2D rb;
        protected SpriteSheetAnimator animator;
        private Vector3 restScale = Vector3.one;
        private bool capturedRestScale;
        private float punchTimer;

        public int CurrentHP => currentHP;
        public int MaxHP => maxHP;
        public bool IsDead => currentHP <= 0;
        public float EffectiveMoveSpeed => baseMoveSpeed * speedMultiplier;
        public bool IsBurning => burnTimer > 0f;

        public event Action<int, int> OnHPChanged;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            animator = GetComponent<SpriteSheetAnimator>();
            currentHP = maxHP;
            restScale = transform.localScale;
            capturedRestScale = true;
        }

        public void TriggerSquashPunch(float xMult = 1.24f, float yMult = 0.78f, float duration = 0.14f)
        {
            if (!capturedRestScale)
            {
                restScale = transform.localScale;
                capturedRestScale = true;
            }
            transform.localScale = new Vector3(restScale.x * xMult, restScale.y * yMult, restScale.z);
            punchTimer = duration;
        }

        public virtual void InitializeStats(int newMaxHP, float newMoveSpeed)
        {
            maxHP = Mathf.Max(1, newMaxHP);
            baseMoveSpeed = newMoveSpeed;
            currentHP = maxHP;
            speedMultiplier = 1f;
            burnTimer = 0f;
            burnTickTimer = 0f;
            OnHPChanged?.Invoke(currentHP, maxHP);
        }

        public void SetSpeedMultiplier(float multiplier)
        {
            speedMultiplier = Mathf.Clamp(multiplier, 0.25f, 2.5f);
        }

        public void ApplyBurn(float duration = 2.6f, int tickDamage = 5)
        {
            burnTimer = Mathf.Max(burnTimer, duration);
            burnDamagePerTick = tickDamage;
        }

        public virtual void TakeDamage(int amount, bool isCrit = false)
        {
            if (IsDead || amount <= 0) return;

            currentHP = Mathf.Max(0, currentHP - amount);
            OnHPChanged?.Invoke(currentHP, maxHP);

            if (animator != null)
            {
                animator.TriggerHitFlash(isCrit ? new Color(1f, 0.55f, 0.2f) : new Color(1f, 0.35f, 0.35f), 0.12f);
            }
            TriggerSquashPunch(isCrit ? 1.32f : 1.18f, isCrit ? 0.72f : 0.84f, 0.13f);

            OnDamagedFeedback(amount, isCrit);

            if (currentHP <= 0)
            {
                OnDeath();
            }
        }

        public virtual void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            currentHP = Mathf.Min(maxHP, currentHP + amount);
            OnHPChanged?.Invoke(currentHP, maxHP);
            if (animator != null)
            {
                animator.TriggerHitFlash(new Color(0.55f, 1f, 0.65f), 0.15f);
            }
        }

        protected virtual void Update()
        {
            if (punchTimer > 0f)
            {
                punchTimer -= Time.deltaTime;
                transform.localScale = Vector3.Lerp(transform.localScale, restScale, Time.deltaTime * 18f);
                if (punchTimer <= 0f) transform.localScale = restScale;
            }

            if (IsDead) return;

            if (burnTimer > 0f)
            {
                burnTimer -= Time.deltaTime;
                burnTickTimer -= Time.deltaTime;
                if (burnTickTimer <= 0f)
                {
                    burnTickTimer = 0.65f;
                    TakeDamage(burnDamagePerTick, false);
                }
            }
        }

        protected virtual void OnDamagedFeedback(int amount, bool isCrit) { }
        protected abstract void OnDeath();
    }
}
