using UnityEngine;
using UnityEngine.InputSystem;

// Controles del juego en un solo lugar: teclado y gamepad (control de Xbox / PlayStation / genérico).
//   Moverse        A/D, ← →            · stick izquierdo o cruceta
//   Saltar         ESPACIO, W, ↑       · A (Xbox) / ✕ (PlayStation)
//   Látigo/gancho  X                   · X (Xbox) / □ (PlayStation)
//   Máscara        C                   · Y (Xbox) / △ (PlayStation) o RB / R1
//   Pausa          ESC                 · Start / Options
//   Aceptar        ENTER, ESPACIO      · A / ✕          Atrás: ESC · B / ○
public static class Controles
{
    static Keyboard K => Keyboard.current;
    static Gamepad G => Gamepad.current;

    public static bool HayGamepad => G != null;

    // --- Ejes (se mantienen) ---

    public static float Horizontal
    {
        get
        {
            float x = 0f;
            if (K != null)
            {
                if (K.aKey.isPressed || K.leftArrowKey.isPressed) x -= 1f;
                if (K.dKey.isPressed || K.rightArrowKey.isPressed) x += 1f;
            }
            if (G != null)
            {
                float s = G.leftStick.x.ReadValue();
                if (Mathf.Abs(s) > 0.35f) x += Mathf.Sign(s);
                if (G.dpad.left.isPressed) x -= 1f;
                if (G.dpad.right.isPressed) x += 1f;
            }
            return Mathf.Clamp(x, -1f, 1f);
        }
    }

    // Arriba = +1 (subir por la cuerda del gancho), abajo = -1
    public static float Vertical
    {
        get
        {
            float y = 0f;
            if (K != null)
            {
                if (K.wKey.isPressed || K.upArrowKey.isPressed) y += 1f;
                if (K.sKey.isPressed || K.downArrowKey.isPressed) y -= 1f;
            }
            if (G != null)
            {
                float s = G.leftStick.y.ReadValue();
                if (Mathf.Abs(s) > 0.35f) y += Mathf.Sign(s);
                if (G.dpad.up.isPressed) y += 1f;
                if (G.dpad.down.isPressed) y -= 1f;
            }
            return Mathf.Clamp(y, -1f, 1f);
        }
    }

    // --- Acciones del juego ---

    public static bool SaltoPulsado =>
        (K != null && (K.spaceKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame || K.upArrowKey.wasPressedThisFrame)) ||
        (G != null && G.buttonSouth.wasPressedThisFrame);

    public static bool SaltoSoltado =>
        (K != null && (K.spaceKey.wasReleasedThisFrame || K.wKey.wasReleasedThisFrame || K.upArrowKey.wasReleasedThisFrame)) ||
        (G != null && G.buttonSouth.wasReleasedThisFrame);

    // Solo ESPACIO / botón A: soltarse del gancho con un salto (W y ↑ suben por la cuerda)
    public static bool SaltoGanchoPulsado =>
        (K != null && K.spaceKey.wasPressedThisFrame) || (G != null && G.buttonSouth.wasPressedThisFrame);

    public static bool LatigoPulsado =>
        (K != null && K.xKey.wasPressedThisFrame) || (G != null && G.buttonWest.wasPressedThisFrame);

    public static bool LatigoSoltado =>
        (K != null && K.xKey.wasReleasedThisFrame) || (G != null && G.buttonWest.wasReleasedThisFrame);

    public static bool MascaraPulsada =>
        (K != null && K.cKey.wasPressedThisFrame) ||
        (G != null && (G.buttonNorth.wasPressedThisFrame || G.rightShoulder.wasPressedThisFrame));

    public static bool PausaPulsada =>
        (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.startButton.wasPressedThisFrame);

    // --- Menús ---

    public static bool Aceptar =>
        (K != null && (K.enterKey.wasPressedThisFrame || K.numpadEnterKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame)) ||
        (G != null && G.buttonSouth.wasPressedThisFrame);

    public static bool Atras =>
        (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && (G.buttonEast.wasPressedThisFrame || G.selectButton.wasPressedThisFrame));

    public static bool ArribaPulsado =>
        (K != null && (K.upArrowKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame)) ||
        (G != null && (G.dpad.up.wasPressedThisFrame || G.leftStick.up.wasPressedThisFrame));

    public static bool AbajoPulsado =>
        (K != null && (K.downArrowKey.wasPressedThisFrame || K.sKey.wasPressedThisFrame)) ||
        (G != null && (G.dpad.down.wasPressedThisFrame || G.leftStick.down.wasPressedThisFrame));

    public static bool IzquierdaPulsado =>
        (K != null && (K.leftArrowKey.wasPressedThisFrame || K.aKey.wasPressedThisFrame)) ||
        (G != null && (G.dpad.left.wasPressedThisFrame || G.leftStick.left.wasPressedThisFrame));

    public static bool DerechaPulsado =>
        (K != null && (K.rightArrowKey.wasPressedThisFrame || K.dKey.wasPressedThisFrame)) ||
        (G != null && (G.dpad.right.wasPressedThisFrame || G.leftStick.right.wasPressedThisFrame));
}
