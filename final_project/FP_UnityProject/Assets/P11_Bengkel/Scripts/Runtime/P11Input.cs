using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace P11
{
    /// <summary>Tombol yang dipakai di scene (satu tempat, mudah diganti).</summary>
    public enum P11Key { Interact, NextCamera, TogglePostProcess, SwitchLighting, ToggleHelp, ReleaseCursor, ToggleView }

    /// <summary>
    /// Pembungkus input agar script bekerja di kedua sistem input Unity:
    ///  - Input System Package (default project URP Unity 6)
    ///  - Input Manager lama (Old)
    /// Pilihan otomatis lewat define ENABLE_INPUT_SYSTEM.
    /// </summary>
    public static class P11Input
    {
        // Input Manager lama: sumbu "Mouse X" = delta piksel x 0.1. Disamakan agar
        // sensitivitas mouse terasa sama di kedua sistem.
        const float NewSystemMouseScale = 0.1f;

        public static Vector2 Move()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
#else
            return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
#endif
        }

        public static Vector2 LookDelta()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.delta.ReadValue() * NewSystemMouseScale : Vector2.zero;
#else
            return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif
        }

        public static bool JumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        public static bool SprintHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
            return Input.GetKey(KeyCode.LeftShift);
#endif
        }

        public static bool MouseLeftPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        public static bool Pressed(P11Key key)
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            switch (key)
            {
                case P11Key.Interact: return k.eKey.wasPressedThisFrame;
                case P11Key.NextCamera: return k.cKey.wasPressedThisFrame;
                case P11Key.TogglePostProcess: return k.pKey.wasPressedThisFrame;
                case P11Key.SwitchLighting: return k.nKey.wasPressedThisFrame;
                case P11Key.ToggleHelp: return k.hKey.wasPressedThisFrame;
                case P11Key.ReleaseCursor: return k.escapeKey.wasPressedThisFrame;
                case P11Key.ToggleView: return k.vKey.wasPressedThisFrame;
            }
            return false;
#else
            switch (key)
            {
                case P11Key.Interact: return Input.GetKeyDown(KeyCode.E);
                case P11Key.NextCamera: return Input.GetKeyDown(KeyCode.C);
                case P11Key.TogglePostProcess: return Input.GetKeyDown(KeyCode.P);
                case P11Key.SwitchLighting: return Input.GetKeyDown(KeyCode.N);
                case P11Key.ToggleHelp: return Input.GetKeyDown(KeyCode.H);
                case P11Key.ReleaseCursor: return Input.GetKeyDown(KeyCode.Escape);
                case P11Key.ToggleView: return Input.GetKeyDown(KeyCode.V);
            }
            return false;
#endif
        }
    }
}
