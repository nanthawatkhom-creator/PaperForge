using System;
using UnityEngine;
using PaperForge.Core;
using PaperForge.Entities;
using PaperForge.Visuals;

namespace PaperForge.Obstacles
{
    // stand inside the golden aura to repair seal (gives +50% fire speed)
    public class GoldenWaxSealObjective : MonoBehaviour
    {
        [SerializeField] private float chargeRadius = 2.35f;
        [SerializeField] private float secondsToCharge = 8.5f;

        private PaperForgeGameManager manager;
        private SketcherPlayer player;
        private SpriteSheetAnimator animator;
        private SpriteRenderer auraRenderer;
        private SpriteRenderer badgeRenderer;
        private TextMesh progressLabel;
        private float pulseTimer;

        public float ChargeProgress { get; private set; }
        public bool IsRepaired { get; private set; }
        public bool IsPlayerInside { get; private set; }

        public event Action<GoldenWaxSealObjective> OnSealRepaired;

        public void Setup(PaperForgeGameManager gameManager, SketcherPlayer targetPlayer, Vector3 pos)
        {
            manager = gameManager;
            player = targetPlayer;
            transform.position = pos;

            animator = GetComponent<SpriteSheetAnimator>();
            if (animator != null && manager.Assets != null)
            {
                animator.Configure(manager.Assets.waxSealAnimFrames, 6f, true, false);
            }

            CreateGlowingAuraAndPillBadge();
            ResetSeal();
        }

        public void ResetSeal()
        {
            ChargeProgress = 0f;
            IsRepaired = false;
            IsPlayerInside = false;
            UpdateVisuals();
        }

        private void CreateGlowingAuraAndPillBadge()
        {
            // 1. Luminous Golden Aura Ring Sprite (matches reference glowing circle)
            if (auraRenderer == null)
            {
                var auraObj = new GameObject("GlowingSealAura");
                auraObj.transform.SetParent(transform, false);
                auraObj.transform.localPosition = Vector3.zero;
                auraRenderer = auraObj.AddComponent<SpriteRenderer>();
                auraRenderer.sprite = manager.Assets != null ? manager.Assets.sealAuraRingSprite : null;
                auraRenderer.sortingOrder = 2;

                if (auraRenderer.sprite != null)
                {
                    float targetDiameter = (chargeRadius * 2.15f) / Mathf.Max(0.1f, transform.localScale.x);
                    float spriteDiam = Mathf.Max(0.1f, auraRenderer.sprite.bounds.size.x);
                    auraObj.transform.localScale = Vector3.one * (targetDiameter / spriteDiam);
                }
            }

            // 2. Dark Charcoal Pill Badge ("SEAL" / "45%" / "SEALED") right underneath the wax emblem
            if (badgeRenderer == null)
            {
                var badgeObj = new GameObject("SealPillBadge");
                badgeObj.transform.SetParent(transform, false);
                badgeObj.transform.localPosition = new Vector3(0f, -1.08f, 0f);
                badgeRenderer = badgeObj.AddComponent<SpriteRenderer>();
                badgeRenderer.sprite = manager.Assets != null ? manager.Assets.darkPillBadgeSprite : null;
                badgeRenderer.sortingOrder = 14;
                badgeObj.transform.localScale = new Vector3(0.76f, 0.72f, 1f);
            }

            if (progressLabel == null)
            {
                var lblObj = new GameObject("ProgressLabel");
                lblObj.transform.SetParent(transform, false);
                lblObj.transform.localPosition = new Vector3(0f, -1.08f, 0f);
                progressLabel = lblObj.AddComponent<TextMesh>();
                progressLabel.anchor = TextAnchor.MiddleCenter;
                progressLabel.alignment = TextAlignment.Center;
                progressLabel.characterSize = 0.036f;
                progressLabel.fontSize = 84;
                progressLabel.fontStyle = FontStyle.Bold;
                progressLabel.color = Color.white;
                var mr = lblObj.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 16;
            }
        }

        private void Update()
        {
            if (manager == null || !manager.IsPlaying || player == null || player.IsDead)
            {
                IsPlayerInside = false;
                return;
            }

            pulseTimer += Time.deltaTime * (IsPlayerInside ? 5.2f : 2.2f);
            if (auraRenderer != null)
            {
                float targetDiameter = (chargeRadius * 2.15f) / Mathf.Max(0.1f, transform.localScale.x);
                float spriteDiam = auraRenderer.sprite != null ? Mathf.Max(0.1f, auraRenderer.sprite.bounds.size.x) : 5f;
                float baseScale = targetDiameter / spriteDiam;
                float pulse = 1f + Mathf.Sin(pulseTimer) * (IsPlayerInside ? 0.045f : 0.02f);
                auraRenderer.transform.localScale = Vector3.one * (baseScale * pulse);
            }

            if (IsRepaired)
            {
                IsPlayerInside = false;
                return;
            }

            float dist = Vector2.Distance(transform.position, player.transform.position);
            IsPlayerInside = dist <= chargeRadius;

            if (IsPlayerInside)
            {
                ChargeProgress = Mathf.Min(1f, ChargeProgress + Time.deltaTime / secondsToCharge);
                if (ChargeProgress >= 1f)
                {
                    IsRepaired = true;
                    IsPlayerInside = false;
                    ProceduralSfx.Instance?.PlaySealComplete();
                    CameraController2D.Instance?.AddShake(0.25f, 0.2f);
                    PaperJuiceSpawner.SpawnShockwaveRing(transform.position, 0.5f, 4.8f, 0.42f, new Color(0.95f, 0.74f, 0.16f, 0.95f), 0.14f);
                    PaperJuiceSpawner.SpawnConfettiBurst(transform.position, 18, new[]
                    {
                        new Color(0.98f, 0.78f, 0.16f),
                        new Color(0.98f, 0.94f, 0.82f),
                        new Color(0.82f, 0.24f, 0.20f)
                    }, 3.2f, 7.8f);
                    manager.TriggerDashShockwave(transform.position, 4.6f, 20);
                    manager.SpawnFloatingText(transform.position + Vector3.up * 1.1f, "SEAL REPAIRED!", new Color(0.88f, 0.62f, 0.08f));
                    OnSealRepaired?.Invoke(this);
                }
            }

            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            if (auraRenderer != null)
            {
                auraRenderer.color = IsRepaired
                    ? new Color(0.55f, 0.95f, 0.62f, 0.55f)
                    : (IsPlayerInside ? new Color(1.0f, 0.92f, 0.55f, 1.0f) : new Color(1.0f, 0.92f, 0.72f, 0.82f));
            }

            if (badgeRenderer != null)
            {
                badgeRenderer.color = IsRepaired
                    ? new Color(0.28f, 0.68f, 0.36f, 0.95f)
                    : (IsPlayerInside ? new Color(0.92f, 0.58f, 0.12f, 0.98f) : Color.white);
            }

            if (progressLabel != null)
            {
                if (IsRepaired)
                {
                    progressLabel.text = "SEALED";
                    progressLabel.color = Color.white;
                }
                else if (IsPlayerInside)
                {
                    progressLabel.text = $"{Mathf.RoundToInt(ChargeProgress * 100f)}%";
                    progressLabel.color = Color.white;
                }
                else
                {
                    progressLabel.text = ChargeProgress > 0.01f
                        ? $"{Mathf.RoundToInt(ChargeProgress * 100f)}%"
                        : "SEAL";
                    progressLabel.color = Color.white;
                }
            }
        }
    }
}
