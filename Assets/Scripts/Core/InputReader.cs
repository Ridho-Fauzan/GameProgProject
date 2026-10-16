using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Pembungkus input sederhana. Bekerja dengan Input System baru (default Unity 6)
/// maupun Input Manager lama, tergantung setting "Active Input Handling".
/// </summary>
public static class InputReader
{
    /// <summary>Nilai horizontal -1 (kiri) sampai 1 (kanan).</summary>
    public static float Horizontal
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            float value = 0f;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) value -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) value += 1f;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                float stick = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(stick) > 0.2f) value = stick;
                if (pad.dpad.left.isPressed) value = -1f;
                if (pad.dpad.right.isPressed) value = 1f;
            }
            return Mathf.Clamp(value, -1f, 1f);
#else
            return Input.GetAxisRaw("Horizontal");
#endif
        }
    }

    /// <summary>True di frame tombol lompat ditekan.</summary>
    public static bool JumpPressed
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
#else
            return Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
#endif
        }
    }

    /// <summary>True selama tombol lompat ditahan (untuk tinggi lompatan variabel).</summary>
    public static bool JumpHeld
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed))
                || (pad != null && pad.buttonSouth.isPressed);
#else
            return Input.GetButton("Jump") || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
#endif
        }
    }

    /// <summary>True di frame tombol restart (R) ditekan.</summary>
    public static bool RestartPressed
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.rKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }
    }
}
