using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PaperForge.Visual3D
{
    public class PaperForgeSlotHoverTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Action<int, RectTransform> _onEnter;
        private Action _onExit;
        private int _index;
        private RectTransform _rt;

        public void Setup(int index, Action<int, RectTransform> onEnter, Action onExit)
        {
            _index = index;
            _onEnter = onEnter;
            _onExit = onExit;
            _rt = GetComponent<RectTransform>();
        }

        public void OnPointerEnter(PointerEventData eventData) => _onEnter?.Invoke(_index, _rt);
        public void OnPointerExit(PointerEventData eventData)  => _onExit?.Invoke();
    }
}
