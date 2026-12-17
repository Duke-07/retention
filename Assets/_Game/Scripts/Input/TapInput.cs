using System;
using JamOut.Vehicles;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JamOut.Input
{
    public sealed class TapInput : MonoBehaviour
    {
        public event Action<Vehicle> OnVehicleTapped;
        public event Action OnBackPressed;

        private Camera _cam;

        public void SetCamera(Camera cam)
        {
            _cam = cam;
        }

        private void Update()
        {
            if (CheckBackButton())
            {
                OnBackPressed?.Invoke();
                return;
            }

            if (TryGetTapPosition(out Vector2 screenPos, out int pointerId))
            {
                if (IsPointerOverUi(pointerId))
                {
                    return;
                }

                Camera targetCam = _cam != null ? _cam : Camera.main;
                if (targetCam == null) return;

                Ray ray = targetCam.ScreenPointToRay(screenPos);
                if (Physics.Raycast(ray, out RaycastHit hit, 120f))
                {
                    Vehicle v = hit.collider.GetComponentInParent<Vehicle>();
                    if (v != null && !v.IsBlocker)
                    {
                        OnVehicleTapped?.Invoke(v);
                    }
                }
            }
        }

        private static bool TryGetTapPosition(out Vector2 pos, out int pointerId)
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                pos = Touchscreen.current.primaryTouch.position.ReadValue();
                pointerId = Touchscreen.current.primaryTouch.touchId.ReadValue();
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                pos = Mouse.current.position.ReadValue();
                pointerId = -1;
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.touchCount > 0)
            {
                UnityEngine.Touch touch = UnityEngine.Input.GetTouch(0);
                if (touch.phase == UnityEngine.TouchPhase.Began)
                {
                    pos = touch.position;
                    pointerId = touch.fingerId;
                    return true;
                }
            }
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                pos = UnityEngine.Input.mousePosition;
                pointerId = -1;
                return true;
            }
#endif
            pos = default;
            pointerId = -1;
            return false;
        }

        private static bool CheckBackButton()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                return true;
            }
#endif
            return false;
        }

        private static bool IsPointerOverUi(int pointerId)
        {
            if (EventSystem.current == null) return false;
            return pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject();
        }
    }
}
