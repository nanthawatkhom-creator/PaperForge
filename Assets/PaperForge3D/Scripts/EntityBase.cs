using System;
using UnityEngine;

namespace PaperForge.Visual3D
{
    public abstract class EntityBase : MonoBehaviour, IDamageable
    {
        [Header("Entity Stats")]
        [SerializeField] protected int maxHP = 100;
        protected int currentHP;
        protected float speedMultiplier = 1f;

        protected SpriteRenderer visualRenderer;
        private float _hitFlashTimer;
        private float _burnTimer;
        private float _burnTickAccum;
        private int _burnTickDmg;

        public int CurrentHP => currentHP;
        public int MaxHP => maxHP;
        public bool IsDead => currentHP <= 0;
        public bool IsBurning => _burnTimer > 0f;
        public float SpeedMultiplier
        {
            get => speedMultiplier;
            set => speedMultiplier = Mathf.Clamp(value, 0.25f, 2.5f);
        }

        public event Action<int, int> OnHPChanged;

        protected virtual void ResetHealth(int newMaxHP)
        {
            maxHP = newMaxHP;
            currentHP = maxHP;
            speedMultiplier = 1f;
            _hitFlashTimer = 0f;
            _burnTimer = 0f;
            _burnTickAccum = 0f;
            if (visualRenderer != null) visualRenderer.color = Color.white;
            OnHPChanged?.Invoke(currentHP, maxHP);
        }

        public virtual void TakeDamage(int amount, bool isCrit = false)
        {
            if (IsDead || amount <= 0) return;
            currentHP = Mathf.Max(0, currentHP - amount);
            _hitFlashTimer = 0.12f;
            OnHPChanged?.Invoke(currentHP, maxHP);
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
        }

        public void ApplyBurn(float duration, int tickDmg)
        {
            _burnTimer = Mathf.Max(_burnTimer, duration);
            _burnTickDmg = Mathf.Max(_burnTickDmg, tickDmg);
        }

        protected void TickEntityStatus(float dt)
        {
            if (_burnTimer > 0f && !IsDead)
            {
                _burnTimer -= dt;
                _burnTickAccum += dt;
                if (_burnTickAccum >= 0.65f)
                {
                    _burnTickAccum -= 0.65f;
                    TakeDamage(_burnTickDmg, false);
                }
            }

            if (visualRenderer != null)
            {
                if (_hitFlashTimer > 0f)
                {
                    _hitFlashTimer -= dt;
                    visualRenderer.color = new Color(1.0f, 0.92f, 0.35f, 1f); // Crisp SOULBOUND hit-flash
                }
                else if (_burnTimer > 0f)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 16f);
                    visualRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.22f, 1f), pulse * 0.65f);
                }
                else
                {
                    visualRenderer.color = Color.white;
                }
            }
        }

        protected virtual void OnDamagedFeedback(int amount, bool isCrit) { }
        protected abstract void OnDeath();
    }
}
