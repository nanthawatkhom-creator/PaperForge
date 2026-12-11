using System;
using TMPro;
using UnityEngine;

namespace PaperForge.Visual3D
{
    public class GoldenWaxSealObjective3D : MonoBehaviour
    {
        [SerializeField] private float chargeRadius = 2.05f;
        [SerializeField] private float chargeSeconds = 2.5f;

        [Header("3D Pedestal VFX References")]
        [SerializeField] private SpriteRenderer emblemRenderer;
        [SerializeField] private Transform glowRingTransform;
        [SerializeField] private MeshRenderer glowRingRenderer;
        [SerializeField] private Transform beaconTransform;
        [SerializeField] private MeshRenderer beaconRenderer;
        [SerializeField] private Transform promptTransform;
        [SerializeField] private TextMeshPro promptLabel;
        [SerializeField] private Transform worldBarRoot;
        [SerializeField] private Transform worldBarFill;
        [SerializeField] private ParticleSystem sparkleParticles;

        public float ChargeProgress { get; private set; }
        public bool IsPlayerInside { get; private set; }
        public event Action<GoldenWaxSealObjective3D> OnSealRepaired;

        private PaperForgeGameManager3D _manager;
        private Sprite[] _frames;
        private float _animTimer;
        private Camera _cam;

        public void Setup(PaperForgeGameManager3D mgr, Sprite[] frames, Vector3 pos)
        {
            _manager = mgr;
            _frames = frames;
            _cam = Camera.main;
            if (emblemRenderer == null) emblemRenderer = GetComponentInChildren<SpriteRenderer>();
            if (promptLabel != null && promptLabel.fontMaterial != null)
            {
                promptLabel.fontMaterial.EnableKeyword("OUTLINE_ON");
                promptLabel.fontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
                promptLabel.fontMaterial.SetColor(ShaderUtilities.ID_OutlineColor, new Color(1f, 0.97f, 0.90f, 1f));
            }
            ResetSeal(pos);
        }

        public void ResetSeal(Vector3 newPos)
        {
            transform.position = new Vector3(newPos.x, 0f, newPos.z);
            ChargeProgress = 0f;
            IsPlayerInside = false;
            UpdateVisuals(0f);
        }

        public void SetDebugChargePreview(float pct)
        {
            ChargeProgress = Mathf.Clamp01(pct);
            IsPlayerInside = pct > 0.01f;
            UpdateVisuals(0f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_cam == null) _cam = Camera.main;

            if (_frames != null && _frames.Length > 0 && emblemRenderer != null)
            {
                _animTimer += dt * (IsPlayerInside ? 10f : 4.5f);
                emblemRenderer.sprite = _frames[Mathf.FloorToInt(_animTimer) % _frames.Length];
            }

            if (_manager != null && _manager.CurrentState == GameState.Playing && _manager.Player != null)
            {
                Vector3 d = _manager.Player.transform.position - transform.position;
                d.y = 0f;
                IsPlayerInside = d.magnitude <= chargeRadius;

                if (IsPlayerInside)
                {
                    ChargeProgress = Mathf.Clamp01(ChargeProgress + dt / chargeSeconds);
                    if (ChargeProgress >= 1f)
                    {
                        OnSealRepaired?.Invoke(this);
                        return;
                    }
                }
                else
                {
                    ChargeProgress = Mathf.Max(0f, ChargeProgress - dt * 0.25f);
                }
            }

            UpdateVisuals(dt);
        }

        private void UpdateVisuals(float dt)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (IsPlayerInside ? 8f : 3.2f));

            if (glowRingTransform != null)
            {
                glowRingTransform.Rotate(0f, (IsPlayerInside ? 120f : 36f) * dt, 0f, Space.Self);
                float ringScale = Mathf.Lerp(1.0f, 1.14f, pulse * 0.45f + ChargeProgress * 0.55f);
                glowRingTransform.localScale = new Vector3(ringScale, 1f, ringScale);
            }
            if (glowRingRenderer != null && glowRingRenderer.material != null)
            {
                Color c = Color.Lerp(new Color(1f, 0.80f, 0.22f, 0.58f + pulse * 0.22f), new Color(1f, 0.96f, 0.55f, 0.95f), ChargeProgress);
                glowRingRenderer.material.SetColor("_BaseColor", c);
            }

            if (beaconTransform != null)
            {
                float bw = Mathf.Lerp(1.55f, 0.95f, ChargeProgress) + pulse * 0.08f;
                float bh = Mathf.Lerp(3.2f, 4.4f, ChargeProgress);
                beaconTransform.localScale = new Vector3(bw, bh, bw);
                beaconTransform.localPosition = new Vector3(0f, bh * 0.5f + 0.12f, 0f);
            }
            if (beaconRenderer != null && beaconRenderer.material != null)
            {
                Color bc = Color.Lerp(new Color(1f, 0.84f, 0.28f, 0.15f + pulse * 0.07f), new Color(1f, 0.95f, 0.48f, 0.34f), ChargeProgress);
                beaconRenderer.material.SetColor("_BaseColor", bc);
            }

            if (promptTransform != null)
            {
                promptTransform.localPosition = new Vector3(0f, 2.25f + Mathf.Sin(Time.time * 3.5f) * 0.12f, 0f);
                if (_cam != null) promptTransform.rotation = _cam.transform.rotation;
            }

            bool showCharge = IsPlayerInside || ChargeProgress > 0.02f;
            if (promptLabel != null)
            {
                // Use ASCII characters to avoid missing font glyphs
                if (showCharge)
                {
                    int pct = Mathf.RoundToInt(ChargeProgress * 100f);
                    promptLabel.text = $"<color=#8A2414>REPAIRING {pct}%</color>";
                }
                else
                {
                    promptLabel.text = "<color=#8A2414>STAND HERE!</color>\n<size=76%><color=#4A2A10>OVERCLOCK +50%</color></size>";
                }
            }

            // Live 3D diegetic charge progress bar right beneath the world prompt
            if (worldBarRoot != null)
            {
                worldBarRoot.gameObject.SetActive(showCharge);
                if (showCharge && worldBarFill != null)
                {
                    float w = 1.92f * Mathf.Clamp01(ChargeProgress);
                    worldBarFill.localScale = new Vector3(Mathf.Max(0.02f, w), 0.18f, 1f);
                    worldBarFill.localPosition = new Vector3(-(1.92f - w) * 0.5f, 0f, -0.01f);
                }
            }
        }
    }
}
