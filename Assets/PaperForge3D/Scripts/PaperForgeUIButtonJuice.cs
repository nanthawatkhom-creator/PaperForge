using UnityEngine;
using UnityEngine.EventSystems;

namespace PaperForge.Visual3D
{
    public class PaperForgeUIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.045f;
        [SerializeField] private float pressScale = 0.96f;
        [SerializeField] private float speed = 16f;

        private Vector3 _baseScale = Vector3.one;
        private Vector3 _targetScale = Vector3.one;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _targetScale = _baseScale;
        }

        private void OnEnable()
        {
            transform.localScale = _baseScale;
            _targetScale = _baseScale;
        }

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        }

        public void OnPointerEnter(PointerEventData eventData) => _targetScale = _baseScale * (PapercraftTheme.ReducedMotion ? 1.01f : hoverScale);
        public void OnPointerExit(PointerEventData eventData)  => _targetScale = _baseScale;
        public void OnPointerDown(PointerEventData eventData)  => _targetScale = _baseScale * (PapercraftTheme.ReducedMotion ? 0.99f : pressScale);
        public void OnPointerUp(PointerEventData eventData)    => _targetScale = _baseScale * (PapercraftTheme.ReducedMotion ? 1.01f : hoverScale);
    }
}
