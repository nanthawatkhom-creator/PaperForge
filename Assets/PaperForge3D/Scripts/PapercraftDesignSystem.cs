using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PaperForge.Visual3D
{
    // Color palette and UI motion settings
    public static class PapercraftTheme
    {
        public static readonly Color PaperCream   = Hex(0xF1E6CF);
        public static readonly Color LightPaper   = Hex(0xFFF8E8);
        public static readonly Color InkBlack     = Hex(0x302A24);
        public static readonly Color InkRed       = Hex(0xB43B30);
        public static readonly Color Gold         = Hex(0xDBAC43);
        public static readonly Color ForestGreen  = Hex(0x387454);
        public static readonly Color TealBlue     = Hex(0x306B7B);
        public static readonly Color WarmBrown    = Hex(0x805821);
        public static readonly Color DisabledGray = Hex(0x8E857B);

        public static bool ReducedMotion
        {
            get => PlayerPrefs.GetInt("PF_ReducedMotion", 0) == 1;
            set => PlayerPrefs.SetInt("PF_ReducedMotion", value ? 1 : 0);
        }

        private static Color Hex(uint rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);
    }

    // Lightweight paper-unfold entrance animation for every modal window (respects Reduced Moti...
    [DisallowMultipleComponent]
    public class PapercraftModalUnfold : MonoBehaviour
    {
        [SerializeField] private RectTransform contentCard;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float duration = 0.18f;

        private float _t = 1f;

        public void Configure(RectTransform card, CanvasGroup cg)
        {
            contentCard = card;
            canvasGroup = cg;
        }

        private void OnEnable()
        {
            if (PapercraftTheme.ReducedMotion)
            {
                _t = 1f;
                Apply(1f);
                return;
            }
            _t = 0f;
            Apply(0f);
        }

        private void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / Mathf.Max(0.05f, duration));
            float ease = 1f - Mathf.Pow(1f - _t, 3f);
            Apply(ease);
        }

        private void Apply(float p)
        {
            if (contentCard != null)
            {
                float sx = Mathf.Lerp(0.92f, 1f, p);
                float sy = Mathf.Lerp(0.86f, 1f, p);
                contentCard.localScale = new Vector3(sx, sy, 1f);
            }
            if (canvasGroup != null)
                canvasGroup.alpha = Mathf.Lerp(0.15f, 1f, p);
        }
    }

    // Reusable Armory Skill Card microinteraction: smooth paper lift, gold border highlight,
    // subtle demo illustration motion, keyboard focus support, and purchase pop flash.
    [DisallowMultipleComponent]
    public class PapercraftArmoryCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private int cardIndex;
        [SerializeField] private Image cardBackground;
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite hoverSprite;
        [SerializeField] private Sprite maxedSprite;
        [SerializeField] private RectTransform demoVisualRect;
        [SerializeField] private Image purchaseFlashOverlay;

        private RectTransform _rt;
        private Vector2 _basePos;
        private bool _baseCaptured;
        private bool _hovered;
        private bool _isMaxed;
        private float _popTimer;
        private Action<int> _onHover;

        public void Configure(int index, Image bg, Sprite norm, Sprite hov, Sprite max, RectTransform demoRect, Image flashOverlay)
        {
            cardIndex = index;
            cardBackground = bg;
            normalSprite = norm;
            hoverSprite = hov;
            maxedSprite = max;
            demoVisualRect = demoRect;
            purchaseFlashOverlay = flashOverlay;
        }

        public void BindHoverCallback(Action<int> onHover) => _onHover = onHover;

        public void SetMaxedState(bool maxed)
        {
            _isMaxed = maxed;
            RefreshFrameSprite();
        }

        public void TriggerPurchasePop()
        {
            _popTimer = 0.34f;
        }

        private void OnEnable()
        {
            _rt = transform as RectTransform;
            if (!_baseCaptured && _rt != null)
            {
                _basePos = _rt.anchoredPosition;
                _baseCaptured = true;
            }
            _hovered = false;
            _popTimer = 0f;
            if (_rt != null)
            {
                _rt.anchoredPosition = _basePos;
                _rt.localScale = Vector3.one;
            }
            if (purchaseFlashOverlay != null) purchaseFlashOverlay.color = new Color(0.22f, 0.72f, 0.44f, 0f);
            RefreshFrameSprite();
        }

        private void Update()
        {
            if (_rt == null) return;
            float dt = Time.unscaledDeltaTime;
            bool rm = PapercraftTheme.ReducedMotion;

            float lift = (_hovered && !rm) ? 9f : 0f;
            float targetScale = _hovered ? (rm ? 1.01f : 1.032f) : 1f;

            if (_popTimer > 0f)
            {
                _popTimer = Mathf.Max(0f, _popTimer - dt);
                float p = _popTimer / 0.34f;
                if (!rm) targetScale += Mathf.Sin(p * Mathf.PI) * 0.065f;
                if (purchaseFlashOverlay != null)
                    purchaseFlashOverlay.color = new Color(0.24f, 0.72f, 0.45f, p * 0.38f);
            }
            else if (purchaseFlashOverlay != null && purchaseFlashOverlay.color.a > 0.001f)
            {
                purchaseFlashOverlay.color = new Color(0.24f, 0.72f, 0.45f, 0f);
            }

            float k = 1f - Mathf.Exp(-16f * dt);
            _rt.anchoredPosition = Vector2.Lerp(_rt.anchoredPosition, _basePos + new Vector2(0f, lift), k);
            _rt.localScale = Vector3.Lerp(_rt.localScale, Vector3.one * targetScale, k);

            // Subtle looping visual animation on the hovered skill illustration
            if (demoVisualRect != null)
            {
                if (_hovered && !rm)
                {
                    float pulse = 1f + 0.032f * Mathf.Sin(Time.unscaledTime * 5.2f);
                    float tilt  = Mathf.Sin(Time.unscaledTime * 3.8f) * 1.4f;
                    demoVisualRect.localScale = Vector3.Lerp(demoVisualRect.localScale, Vector3.one * pulse, k);
                    demoVisualRect.localRotation = Quaternion.Euler(0f, 0f, tilt);
                }
                else
                {
                    demoVisualRect.localScale = Vector3.Lerp(demoVisualRect.localScale, Vector3.one, k);
                    demoVisualRect.localRotation = Quaternion.identity;
                }
            }
        }

        private void RefreshFrameSprite()
        {
            if (cardBackground == null) return;
            if (_hovered && hoverSprite != null) cardBackground.sprite = hoverSprite;
            else if (_isMaxed && maxedSprite != null) cardBackground.sprite = maxedSprite;
            else if (normalSprite != null) cardBackground.sprite = normalSprite;
        }

        public void OnPointerEnter(PointerEventData eventData) { _hovered = true; RefreshFrameSprite(); _onHover?.Invoke(cardIndex); }
        public void OnPointerExit(PointerEventData eventData)  { _hovered = false; RefreshFrameSprite(); }
        public void OnSelect(BaseEventData eventData)          { _hovered = true; RefreshFrameSprite(); _onHover?.Invoke(cardIndex); }
        public void OnDeselect(BaseEventData eventData)        { _hovered = false; RefreshFrameSprite(); }
    }

    // Reusable Before-and-After comparison stat row with green preview gain bar.
    [Serializable]
    public class PapercraftStatDeltaRow
    {
        public TextMeshProUGUI labelText;
        public TextMeshProUGUI valueText;
        public Image currentFill;
        public Image previewFill;

        public void Set(string label, string curStr, string nextStr, float curRatio, float nextRatio, bool maxed)
        {
            if (labelText != null) labelText.text = label;
            if (valueText != null)
            {
                valueText.text = maxed
                    ? $"<b>{curStr}</b> <color=#805821>MAX</color>"
                    : $"<b>{curStr}</b> <color=#387454>→ <b>{nextStr}</b></color>";
            }
            if (currentFill != null) currentFill.fillAmount = Mathf.Clamp01(curRatio);
            if (previewFill != null) previewFill.fillAmount = Mathf.Clamp01(maxed ? curRatio : nextRatio);
        }
    }
}
