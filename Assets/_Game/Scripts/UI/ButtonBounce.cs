using UnityEngine;
using UnityEngine.EventSystems;

namespace JamOut.UI
{
    public sealed class ButtonBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Vector3 _baseScale = Vector3.one;
        private float _targetScale = 1f;
        private float _currentScale = 1f;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            _targetScale = 1f;
            _currentScale = 1f;
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            if (Mathf.Abs(_currentScale - _targetScale) > 0.002f)
            {
                _currentScale = Mathf.Lerp(_currentScale, _targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));
                transform.localScale = _baseScale * _currentScale;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _targetScale = 0.91f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _targetScale = 1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetScale = 1f;
        }
    }
}
