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
        private Vehicle _pressedVehicle;
        private Vector2 _pressStartPos;
        private bool _pointerActive;
        private int _activePointerId = -1;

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

            // Support BOTH clean tap AND drag/swipe release without double-firing
            if (TryGetPointerDown(out Vector2 downPos, out int downId))
            {
                if (IsPointerOverUi(downId))
                {
                    _pointerActive = false;
                    _pressedVehicle = null;
                    return;
                }

                _pointerActive = true;
                _activePointerId = downId;
                _pressStartPos = downPos;
                _pressedVehicle = RaycastVehicle(downPos);
                return;
            }

            if (_pointerActive && TryGetPointerUp(_activePointerId, out Vector2 upPos))
            {
                Vehicle target = _pressedVehicle ?? RaycastVehicle(upPos);
                _pointerActive = false;
                _pressedVehicle = null;
                _activePointerId = -1;

                if (target != null && !target.IsBlocker && !target.IsAnimating)
                {
                    OnVehicleTapped?.Invoke(target);
                }
            }
        }

        private Vehicle RaycastVehicle(Vector2 screenPos)
        {
            Camera targetCam = _cam != null ? _cam : Camera.main;
            if (targetCam == null) return null;

            Ray ray = targetCam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 140f))
            {
                Vehicle v = hit.collider.GetComponentInParent<Vehicle>();
                if (v != null && !v.IsBlocker) return v;
            }
            return null;
        }

        private static bool TryGetPointerDown(out Vector2 pos, out int pointerId)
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

        private static bool TryGetPointerUp(int expectedId, out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && expectedId >= 0 && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
            {
                pos = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
            if (Mouse.current != null && expectedId == -1 && Mouse.current.leftButton.wasReleasedThisFrame)
            {
                pos = Mouse.current.position.ReadValue();
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.touchCount > 0 && expectedId >= 0)
            {
                UnityEngine.Touch touch = UnityEngine.Input.GetTouch(0);
                if (touch.phase == UnityEngine.TouchPhase.Ended || touch.phase == UnityEngine.TouchPhase.Canceled)
                {
                    pos = touch.position;
                    return true;
                }
            }
            if (UnityEngine.Input.GetMouseButtonUp(0) && expectedId == -1)
            {
                pos = UnityEngine.Input.mousePosition;
                return true;
            }
#endif
            pos = default;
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
