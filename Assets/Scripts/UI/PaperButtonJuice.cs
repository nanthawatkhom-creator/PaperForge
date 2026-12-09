using UnityEngine;
using UnityEngine.EventSystems;
using PaperForge.Visuals;

namespace PaperForge.UI
{
    // hover scale/tilt feel for buttons + modal pop-in + sticker hover tooltip
    public class PaperButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 targetScale = Vector3.one;
        private float targetTilt = 0f;
        private float hoverTiltAngle = 1.6f;

        private void Awake()
        {
            hoverTiltAngle = (Random.value > 0.5f ? 1f : -1f) * 1.4f;
        }

        private void OnEnable()
        {
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
            targetScale = Vector3.one;
            targetTilt = 0f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            targetScale = Vector3.one * 1.06f;
            targetTilt = hoverTiltAngle;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            targetScale = Vector3.one;
            targetTilt = 0f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            targetScale = Vector3.one * 0.94f;
            targetTilt = 0f;
            ProceduralSfx.Instance?.PlayStampMod();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            targetScale = Vector3.one * 1.04f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime * 16f;
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, dt);
            transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.Euler(0f, 0f, targetTilt), dt);
        }
    }

    public class PaperModalPop : MonoBehaviour
    {
        private float progress;

        private void OnEnable()
        {
            progress = 0f;
            transform.localScale = Vector3.one * 0.86f;
        }

        private void Update()
        {
            if (progress >= 1f) return;
            progress = Mathf.Min(1f, progress + Time.unscaledDeltaTime * 5.5f);
            // Smooth ease-out-back overshoot for tactile paper bounce
            float t = progress - 1f;
            float s = 1.70158f;
            float eased = 1f + t * t * ((s + 1f) * t + s);
            float scale = Mathf.Lerp(0.86f, 1.0f, eased);
            transform.localScale = Vector3.one * scale;
        }
    }

    public class StickerTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private System.Action onEnter;
        private System.Action onExit;

        public void Bind(System.Action enterCallback, System.Action exitCallback)
        {
            onEnter = enterCallback;
            onExit = exitCallback;
        }

        public void OnPointerEnter(PointerEventData eventData) => onEnter?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => onExit?.Invoke();
    }
}
