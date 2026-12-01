using UnityEngine;
using UnityEngine.InputSystem;

namespace Dreamscape.Core
{
    /// <summary>
    /// Modo de teste (senha no menu): o jogador voa (Espaço sobe, Ctrl/C desce, Shift corre muito) e nada o mata —
    /// armadilhas, quedas, maré e a Moema não reiniciam a fase. Dura até desligar no menu ou fechar o jogo.
    /// </summary>
    public static class DevCheats
    {
        public const string Password = "6767";
        public const float FlySpeed = 7f;
        public const float FastSpeed = 20f;

        public static bool Active { get; private set; }

        public static bool TryEnable(string password)
        {
            if ((password ?? "").Trim() != Password) return false;
            Active = true;
            return true;
        }

        public static void Disable() => Active = false;

        /// <summary>-1 desce, 0 para no ar, 1 sobe.</summary>
        public static float VerticalInput()
        {
            var k = Keyboard.current;
            if (k == null) return 0f;
            float v = 0f;
            if (k.spaceKey.isPressed) v += 1f;
            if (k.leftShiftKey.isPressed) v *= 2.5f;
            if (k.leftCtrlKey.isPressed || k.cKey.isPressed) v -= k.leftShiftKey.isPressed ? 2.5f : 1f;
            return v;
        }
    }
}
