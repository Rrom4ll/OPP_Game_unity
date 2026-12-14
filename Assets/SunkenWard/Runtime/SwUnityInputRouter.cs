using System;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Menu;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SunkenWard.Runtime
{
    /// <summary>
    /// Single-pass Update() input router translating Unity Input System keyboard and mouse events
    /// into exact Sunken Ward logical key IDs, anti-repeat press/release edges, click/double-click,
    /// and scroll wheel rotations matching <c>GamePanel.installKeyBindings</c>.
    /// </summary>
    public sealed class SwUnityInputRouter
    {
        private const float DoubleClickWindowSeconds = 0.35f;
        private const float DoubleClickMaxDistSq = 36f;

        private SwPoint? _lastPointer;
        private float _lastClickTime = -10f;
        private SwPoint _lastClickPos;
        private bool _pointerDown;

#if ENABLE_INPUT_SYSTEM
        private readonly struct KeyMapping
        {
            public readonly Key Key;
            public readonly string KeyId;

            public KeyMapping(Key key, string keyId)
            {
                Key = key;
                KeyId = keyId;
            }
        }

        private static readonly KeyMapping[] Bindings =
        {
            new KeyMapping(Key.W, "W"),
            new KeyMapping(Key.S, "S"),
            new KeyMapping(Key.H, "H"),
            new KeyMapping(Key.B, "B"),
            new KeyMapping(Key.G, "G"),
            new KeyMapping(Key.Z, "Z"),
            new KeyMapping(Key.C, "C"),
            new KeyMapping(Key.A, "A"),
            new KeyMapping(Key.D, "D"),
            new KeyMapping(Key.E, "E"),
            new KeyMapping(Key.T, "T"),
            new KeyMapping(Key.F, "F"),
            new KeyMapping(Key.I, "I"),
            new KeyMapping(Key.P, "P"),
            new KeyMapping(Key.M, "M"),
            new KeyMapping(Key.R, "R"),
            new KeyMapping(Key.Y, "Y"),
            new KeyMapping(Key.N, "N"),
            new KeyMapping(Key.X, "X"),
            new KeyMapping(Key.Digit0, "0"), new KeyMapping(Key.Numpad0, "0"),
            new KeyMapping(Key.Digit1, "1"), new KeyMapping(Key.Numpad1, "1"),
            new KeyMapping(Key.Digit2, "2"), new KeyMapping(Key.Numpad2, "2"),
            new KeyMapping(Key.Digit3, "3"), new KeyMapping(Key.Numpad3, "3"),
            new KeyMapping(Key.Digit4, "4"), new KeyMapping(Key.Numpad4, "4"),
            new KeyMapping(Key.Digit5, "5"), new KeyMapping(Key.Numpad5, "5"),
            new KeyMapping(Key.Digit6, "6"), new KeyMapping(Key.Numpad6, "6"),
            new KeyMapping(Key.Digit7, "7"), new KeyMapping(Key.Numpad7, "7"),
            new KeyMapping(Key.Digit8, "8"), new KeyMapping(Key.Numpad8, "8"),
            new KeyMapping(Key.Digit9, "9"), new KeyMapping(Key.Numpad9, "9"),
            new KeyMapping(Key.F3, "F3"),
            new KeyMapping(Key.Escape, "ESCAPE"),
            new KeyMapping(Key.UpArrow, "UP"),
            new KeyMapping(Key.DownArrow, "DOWN"),
            new KeyMapping(Key.LeftArrow, "LEFT"),
            new KeyMapping(Key.RightArrow, "RIGHT"),
            new KeyMapping(Key.PageUp, "PAGE_UP"),
            new KeyMapping(Key.PageDown, "PAGE_DOWN"),
            new KeyMapping(Key.Enter, "ENTER"),
            new KeyMapping(Key.NumpadEnter, "ENTER"),
            new KeyMapping(Key.Space, "SPACE")
        };
#else
        private readonly struct KeyMapping
        {
            public readonly KeyCode Key;
            public readonly string KeyId;

            public KeyMapping(KeyCode key, string keyId)
            {
                Key = key;
                KeyId = keyId;
            }
        }

        private static readonly KeyMapping[] Bindings =
        {
            new KeyMapping(KeyCode.W, "W"),
            new KeyMapping(KeyCode.S, "S"),
            new KeyMapping(KeyCode.H, "H"),
            new KeyMapping(KeyCode.B, "B"),
            new KeyMapping(KeyCode.G, "G"),
            new KeyMapping(KeyCode.Z, "Z"),
            new KeyMapping(KeyCode.C, "C"),
            new KeyMapping(KeyCode.A, "A"),
            new KeyMapping(KeyCode.D, "D"),
            new KeyMapping(KeyCode.E, "E"),
            new KeyMapping(KeyCode.T, "T"),
            new KeyMapping(KeyCode.F, "F"),
            new KeyMapping(KeyCode.I, "I"),
            new KeyMapping(KeyCode.P, "P"),
            new KeyMapping(KeyCode.M, "M"),
            new KeyMapping(KeyCode.R, "R"),
            new KeyMapping(KeyCode.Y, "Y"),
            new KeyMapping(KeyCode.N, "N"),
            new KeyMapping(KeyCode.X, "X"),
            new KeyMapping(KeyCode.Alpha0, "0"), new KeyMapping(KeyCode.Keypad0, "0"),
            new KeyMapping(KeyCode.Alpha1, "1"), new KeyMapping(KeyCode.Keypad1, "1"),
            new KeyMapping(KeyCode.Alpha2, "2"), new KeyMapping(KeyCode.Keypad2, "2"),
            new KeyMapping(KeyCode.Alpha3, "3"), new KeyMapping(KeyCode.Keypad3, "3"),
            new KeyMapping(KeyCode.Alpha4, "4"), new KeyMapping(KeyCode.Keypad4, "4"),
            new KeyMapping(KeyCode.Alpha5, "5"), new KeyMapping(KeyCode.Keypad5, "5"),
            new KeyMapping(KeyCode.Alpha6, "6"), new KeyMapping(KeyCode.Keypad6, "6"),
            new KeyMapping(KeyCode.Alpha7, "7"), new KeyMapping(KeyCode.Keypad7, "7"),
            new KeyMapping(KeyCode.Alpha8, "8"), new KeyMapping(KeyCode.Keypad8, "8"),
            new KeyMapping(KeyCode.Alpha9, "9"), new KeyMapping(KeyCode.Keypad9, "9"),
            new KeyMapping(KeyCode.F3, "F3"),
            new KeyMapping(KeyCode.Escape, "ESCAPE"),
            new KeyMapping(KeyCode.UpArrow, "UP"),
            new KeyMapping(KeyCode.DownArrow, "DOWN"),
            new KeyMapping(KeyCode.LeftArrow, "LEFT"),
            new KeyMapping(KeyCode.RightArrow, "RIGHT"),
            new KeyMapping(KeyCode.PageUp, "PAGE_UP"),
            new KeyMapping(KeyCode.PageDown, "PAGE_DOWN"),
            new KeyMapping(KeyCode.Return, "ENTER"),
            new KeyMapping(KeyCode.KeypadEnter, "ENTER"),
            new KeyMapping(KeyCode.Space, "SPACE")
        };
#endif

        public void Poll(AppRouter router, int logicalWidth, int logicalHeight)
        {
            if (router == null) return;
            PollKeyboard(router);
            PollMouse(router, logicalWidth, logicalHeight);
        }

        private void PollKeyboard(AppRouter router)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            for (int i = 0; i < Bindings.Length; i++)
            {
                var b = Bindings[i];
                var control = kb[b.Key];
                if (control.wasReleasedThisFrame)
                {
                    router.onKeyReleased(b.KeyId);
                }
            }
            for (int i = 0; i < Bindings.Length; i++)
            {
                var b = Bindings[i];
                var control = kb[b.Key];
                if (control.wasPressedThisFrame)
                {
                    router.onKeyPressed(b.KeyId);
                }
            }
#else
            for (int i = 0; i < Bindings.Length; i++)
            {
                var b = Bindings[i];
                if (Input.GetKeyUp(b.Key)) router.onKeyReleased(b.KeyId);
            }
            for (int i = 0; i < Bindings.Length; i++)
            {
                var b = Bindings[i];
                if (Input.GetKeyDown(b.Key)) router.onKeyPressed(b.KeyId);
            }
#endif
        }

        private void PollMouse(AppRouter router, int logicalWidth, int logicalHeight)
        {
            int screenW = Math.Max(1, Screen.width);
            int screenH = Math.Max(1, Screen.height);

#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pos = mouse.position.ReadValue();
            bool inside = pos.x >= 0f && pos.x <= screenW && pos.y >= 0f && pos.y <= screenH;
            SwPoint? logical = inside
                ? new SwPoint(
                    Mathf.Clamp(Mathf.RoundToInt(pos.x * logicalWidth / screenW), 0, logicalWidth - 1),
                    Mathf.Clamp(Mathf.RoundToInt((screenH - pos.y) * logicalHeight / screenH), 0, logicalHeight - 1))
                : (SwPoint?)null;

            if (logical != _lastPointer)
            {
                _lastPointer = logical;
                router.onPointerMoved(logical);
            }

            if (mouse.leftButton.wasPressedThisFrame && logical.HasValue)
            {
                _pointerDown = true;
                float now = Time.unscaledTime;
                float dx = logical.Value.X - _lastClickPos.X;
                float dy = logical.Value.Y - _lastClickPos.Y;
                int clickCount = (now - _lastClickTime <= DoubleClickWindowSeconds && dx * dx + dy * dy <= DoubleClickMaxDistSq) ? 2 : 1;
                _lastClickTime = clickCount == 2 ? -10f : now;
                _lastClickPos = logical.Value;
                router.onMouseDown(logical.Value, clickCount);
            }
            else if (mouse.leftButton.wasReleasedThisFrame && _pointerDown)
            {
                _pointerDown = false;
                router.onMouseUp();
            }

            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                // Swing MouseWheelEvent: negative = scroll up (older/previous), positive = scroll down
                router.onMouseWheel(scrollY > 0f ? -1 : 1);
            }
#else
            Vector3 pos = Input.mousePosition;
            bool inside = pos.x >= 0f && pos.x <= screenW && pos.y >= 0f && pos.y <= screenH;
            SwPoint? logical = inside
                ? new SwPoint(
                    Mathf.Clamp(Mathf.RoundToInt(pos.x * logicalWidth / screenW), 0, logicalWidth - 1),
                    Mathf.Clamp(Mathf.RoundToInt((screenH - pos.y) * logicalHeight / screenH), 0, logicalHeight - 1))
                : (SwPoint?)null;

            if (logical != _lastPointer)
            {
                _lastPointer = logical;
                router.onPointerMoved(logical);
            }

            if (Input.GetMouseButtonDown(0) && logical.HasValue)
            {
                _pointerDown = true;
                float now = Time.unscaledTime;
                float dx = logical.Value.X - _lastClickPos.X;
                float dy = logical.Value.Y - _lastClickPos.Y;
                int clickCount = (now - _lastClickTime <= DoubleClickWindowSeconds && dx * dx + dy * dy <= DoubleClickMaxDistSq) ? 2 : 1;
                _lastClickTime = clickCount == 2 ? -10f : now;
                _lastClickPos = logical.Value;
                router.onMouseDown(logical.Value, clickCount);
            }
            else if (Input.GetMouseButtonUp(0) && _pointerDown)
            {
                _pointerDown = false;
                router.onMouseUp();
            }

            float scrollY = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                router.onMouseWheel(scrollY > 0f ? -1 : 1);
            }
#endif
        }
    }
}
