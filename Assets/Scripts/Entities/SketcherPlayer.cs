using System;
using UnityEngine;
using UnityEngine.InputSystem;
using PaperForge.Core;
using PaperForge.DataStructures;
using PaperForge.Stickers;
using PaperForge.UI;
using PaperForge.Visuals;

namespace PaperForge.Entities
{
    // player movement (WASD + mobile joystick), dash, xp, and sticker reel loop
    public class SketcherPlayer : EntityBase
    {
        [Header("Origami Dash")]
        [SerializeField] private float dashSpeed = 14.5f;
        [SerializeField] private float dashDuration = 0.20f;
        [SerializeField] private float dashCooldown = 1.65f;

        [Header("Auto-Cycling Sticker Reel")]
        [SerializeField] private float baseReelInterval = 0.62f;

        public StickerReelQueue StickerReel { get; } = new StickerReelQueue();
        private readonly StickerCastContext castContext = new StickerCastContext();

        private PaperForgeGameManager manager;
        private Vector2 moveInput;
        private Vector2 lastFacingDir = Vector2.right;
        private float dashTimer;
        private float dashCooldownTimer;
        private float dashAfterimageTimer;
        private float overclockSparkTimer;
        private float invulnTimer;
        private float reelTimer;
        private bool isOverclocked;

        private static readonly Color[] DashConfettiPalette =
        {
            new Color(0.98f, 0.94f, 0.84f),
            new Color(0.18f, 0.62f, 0.66f),
            new Color(0.94f, 0.72f, 0.16f)
        };
        private static readonly Color[] OverclockPalette =
        {
            new Color(0.98f, 0.80f, 0.18f),
            new Color(0.95f, 0.55f, 0.12f)
        };

        // Progression
        public int Level { get; private set; } = 1;
        public int CurrentXP { get; private set; } = 0;
        public int XPToNextLevel { get; private set; } = 40;
        private int pendingLevelUps = 0;
        public bool IsDashing => dashTimer > 0f;
        public bool IsOverclocked => isOverclocked;
        public float DashReadyRatio => 1f - Mathf.Clamp01(dashCooldownTimer / Mathf.Max(0.01f, dashCooldown));
        public float ReelProgressRatio => 1f - Mathf.Clamp01(reelTimer / Mathf.Max(0.05f, CurrentReelInterval));
        public float CurrentReelInterval => isOverclocked ? baseReelInterval * 0.65f : baseReelInterval;
        public bool HasPrimedModifier => castContext.HasActiveModifiers;
        public string PrimedModifierLabel => castContext.LastModifierLabel;

        public event Action<int, int, int> OnXPChanged;
        public event Action OnPlayerDied;

        public void Setup(PaperForgeGameManager gameManager)
        {
            manager = gameManager;
            if (animator != null && manager.Assets != null)
            {
                animator.Configure(manager.Assets.heroAnimFrames, 9f, true, true);
            }
            AttachHeroFootVfx();
            ResetForNewRun();
        }

        private void AttachHeroFootVfx()
        {
            if (manager == null || manager.Assets == null) return;

            if (manager.Assets.heroFootRingSprite != null)
            {
                var ringObj = new GameObject("HeroFootRing");
                ringObj.transform.SetParent(transform, false);
                ringObj.transform.localPosition = new Vector3(0f, -0.58f, 0f);
                ringObj.transform.localScale = new Vector3(0.55f, 0.34f, 1f);
                var sr = ringObj.AddComponent<SpriteRenderer>();
                sr.sprite = manager.Assets.heroFootRingSprite;
                sr.sortingOrder = 6;
            }

            if (manager.Assets.groundShadowSprite != null)
            {
                var shObj = new GameObject("GroundShadow");
                shObj.transform.SetParent(transform, false);
                shObj.transform.localPosition = new Vector3(0f, -0.62f, 0f);
                shObj.transform.localScale = new Vector3(0.85f, 0.72f, 1f);
                var sr = shObj.AddComponent<SpriteRenderer>();
                sr.sprite = manager.Assets.groundShadowSprite;
                sr.sortingOrder = 5;
            }
        }

        public void TryTriggerDash()
        {
            if (IsDead || manager == null || !manager.IsPlaying || dashCooldownTimer > 0f || IsDashing) return;

            dashTimer = dashDuration;
            dashCooldownTimer = dashCooldown;
            dashAfterimageTimer = 0f;

            TriggerSquashPunch(1.38f, 0.68f, dashDuration);
            PaperJuiceSpawner.SpawnConfettiBurst(transform.position, 10, DashConfettiPalette, 2.8f, 6.2f);
            PaperJuiceSpawner.SpawnShockwaveRing(transform.position, 0.3f, 2.2f, 0.24f, new Color(0.20f, 0.62f, 0.66f, 0.85f), 0.08f);
            manager.TriggerDashShockwave(transform.position, 2.2f, 14);
            CameraController2D.Instance?.AddShake(0.10f, 0.10f);

            ProceduralSfx.Instance?.PlayDash();
            manager.SpawnFloatingText(transform.position + Vector3.up * 0.75f, "ORIGAMI DASH!", new Color(0.16f, 0.52f, 0.58f));
        }

        public void ResetForNewRun()
        {
            transform.position = Vector3.zero;
            InitializeStats(100, 5.4f);
            Level = 1;
            CurrentXP = 0;
            XPToNextLevel = 40;
            pendingLevelUps = 0;
            dashTimer = 0f;
            dashCooldownTimer = 0f;
            invulnTimer = 0f;
            reelTimer = 0.35f;
            isOverclocked = false;
            lastFacingDir = Vector2.right;
            castContext.ConsumeModifiers();

            // Starting Tape Reel: shows Modifier -> Attack synergy immediately on Run Start
            StickerReel.ClearAndReset(new StickerBase[]
            {
                new PushpinDartSticker(),
                new DoubleStampModifier(),
                new OrigamiCraneSticker()
            });

            OnXPChanged?.Invoke(CurrentXP, XPToNextLevel, Level);
        }

        public void SetOverclocked(bool overclocked)
        {
            isOverclocked = overclocked;
        }

        public void AddXP(int amount)
        {
            if (IsDead || manager == null || !manager.IsPlaying) return;
            CurrentXP += amount;
            bool leveled = false;
            while (CurrentXP >= XPToNextLevel)
            {
                CurrentXP -= XPToNextLevel;
                Level++;
                pendingLevelUps++;
                XPToNextLevel = Mathf.RoundToInt(XPToNextLevel * 1.45f) + 15;
                leveled = true;
            }
            OnXPChanged?.Invoke(CurrentXP, XPToNextLevel, Level);

            if (leveled)
            {
                pendingLevelUps = Mathf.Max(0, pendingLevelUps - 1);
                ProceduralSfx.Instance?.PlayLevelUp();
                manager.TriggerLevelUpModal();
            }
        }

        public bool ConsumePendingLevelUp()
        {
            if (pendingLevelUps <= 0) return false;
            pendingLevelUps--;
            return true;
        }

        public void UpgradeMoveSpeed(float bonus) => baseMoveSpeed += bonus;
        public void UpgradeReelSpeed(float factor) => baseReelInterval = Mathf.Max(0.28f, baseReelInterval * factor);

        public override void TakeDamage(int amount, bool isCrit = false)
        {
            if (invulnTimer > 0f || IsDashing) return;
            invulnTimer = 0.55f;
            base.TakeDamage(amount, isCrit);
            CameraController2D.Instance?.AddShake(0.24f, 0.16f);
            ProceduralSfx.Instance?.PlayHit();
        }

        protected override void OnDamagedFeedback(int amount, bool isCrit)
        {
            manager?.SpawnFloatingText(transform.position + Vector3.up * 0.9f, $"-{amount}", new Color(0.85f, 0.14f, 0.14f));
        }

        protected override void OnDeath()
        {
            rb.linearVelocity = Vector2.zero;
            OnPlayerDied?.Invoke();
        }

        protected override void Update()
        {
            base.Update();
            if (IsDead || manager == null || !manager.IsPlaying)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            float dt = Time.deltaTime;
            if (invulnTimer > 0f) invulnTimer -= dt;
            if (dashCooldownTimer > 0f) dashCooldownTimer -= dt;

            // Origami Dash animation: stretched paper-dart silhouette + translucent ink afterimage trail
            if (IsDashing)
            {
                dashAfterimageTimer -= dt;
                if (dashAfterimageTimer <= 0f)
                {
                    dashAfterimageTimer = 0.036f;
                    var sr = animator != null ? animator.Renderer : null;
                    if (sr != null)
                    {
                        PaperJuiceSpawner.SpawnDashAfterimage(
                            sr.sprite, transform.position, transform.localScale, sr.flipX,
                            new Color(0.28f, 0.72f, 0.76f, 0.58f));
                    }
                }
            }

            // Golden Seal Overclock aura sparkles
            if (isOverclocked)
            {
                overclockSparkTimer -= dt;
                if (overclockSparkTimer <= 0f)
                {
                    overclockSparkTimer = 0.18f;
                    PaperJuiceSpawner.SpawnConfettiBurst(transform.position, 2, OverclockPalette, 1.0f, 2.4f);
                }
            }

            ReadInput();
            UpdateAutoStickerReel(dt);
        }

        private void ReadInput()
        {
            float x = 0f;
            float y = 0f;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

                if (kb.spaceKey.wasPressedThisFrame)
                {
                    TryTriggerDash();
                }
            }

            // Combine keyboard input with mobile on-screen virtual joystick
            if (VirtualJoystick.Instance != null && VirtualJoystick.Instance.Direction.sqrMagnitude > 0.02f)
            {
                moveInput = VirtualJoystick.Instance.Direction;
            }
            else
            {
                moveInput = new Vector2(x, y).normalized;
                if (moveInput.sqrMagnitude > 0.01f)
                {
                    VirtualJoystick.Instance?.SetKeyboardMode(true);
                }
            }

            if (moveInput.sqrMagnitude > 0.01f)
            {
                lastFacingDir = moveInput.normalized;
                animator?.SetFacingX(moveInput.x, true);
            }
            animator?.SetMoving(moveInput.sqrMagnitude > 0.01f || IsDashing);
        }

        private void FixedUpdate()
        {
            if (IsDead || manager == null || !manager.IsPlaying)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            if (dashTimer > 0f)
            {
                dashTimer -= Time.fixedDeltaTime;
                rb.linearVelocity = lastFacingDir * dashSpeed;
            }
            else
            {
                rb.linearVelocity = moveInput * EffectiveMoveSpeed;
            }

            // Clamp inside Sketchbook Arena bounds
            Vector2 bounds = manager.ArenaHalfSize;
            Vector3 clamped = transform.position;
            clamped.x = Mathf.Clamp(clamped.x, -bounds.x, bounds.x);
            clamped.y = Mathf.Clamp(clamped.y, -bounds.y, bounds.y);
            transform.position = clamped;
        }

        private void UpdateAutoStickerReel(float dt)
        {
            if (StickerReel.Count == 0) return;

            reelTimer -= dt;
            if (reelTimer > 0f) return;

            EnemyBase nearest = manager.FindNearestEnemy(transform.position, 14f);
            if (nearest == null)
            {
                // Keep ready to fire instantly when an enemy enters range
                reelTimer = 0.12f;
                return;
            }

            Vector2 aimDir = ((Vector2)(nearest.transform.position - transform.position)).normalized;
            if (aimDir.sqrMagnitude < 0.001f) aimDir = lastFacingDir;

            castContext.Caster = this;
            castContext.Manager = manager;
            castContext.Origin = transform.position;
            castContext.AimDirection = aimDir;
            castContext.NearestEnemy = nearest;

            StickerBase stepped = StickerReel.StepNext(castContext);
            // Modifiers step rapidly into the next Attack sticker so combos feel snappy
            reelTimer = (stepped != null && stepped.IsModifier)
                ? CurrentReelInterval * 0.42f
                : CurrentReelInterval;
        }
    }
}
