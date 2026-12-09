using UnityEngine;
using UnityEngine.EventSystems;

namespace PaperForge.UI
{
    // on-screen virtual joystick for mobile/touch movement with auto-dim on keyboard play
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public static VirtualJoystick Instance { get; private set; }

        private RectTransform bgRect;
        private RectTransform knobRect;
        private CanvasGroup canvasGroup;
        private float maxRadius = 56f;
        private float targetAlpha = 0.85f;

        public Vector2 Direction { get; private set; }

        private void Awake()
        {
            Instance = this;
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public void Setup(RectTransform background, RectTransform knob, float radius = 56f)
        {
            bgRect = background;
            knobRect = knob;
            maxRadius = radius;
            ResetStick();
        }

        public void ResetStick()
        {
            Direction = Vector2.zero;
            if (knobRect != null) knobRect.anchoredPosition = Vector2.zero;
        }

        public void SetKeyboardMode(bool usingKeyboard)
        {
            targetAlpha = usingKeyboard ? 0.32f : 0.92f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            targetAlpha = 0.95f;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (bgRect == null || knobRect == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(bgRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPoint, maxRadius);
                knobRect.anchoredPosition = clamped;
                Direction = clamped / maxRadius;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetStick();
        }

        private void OnDisable()
        {
            ResetStick();
        }

        private void Update()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 8f);
            }
        }
    }
}
