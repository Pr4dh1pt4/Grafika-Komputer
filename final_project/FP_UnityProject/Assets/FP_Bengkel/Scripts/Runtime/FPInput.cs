using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FP
{
    /// <summary>Tombol tambahan Final Project (tombol P11 tetap lewat P11Input).</summary>
    public enum FPKey { ToggleOptimization, RunBenchmark, ToggleStats, ToggleFlashlight, DropScanner, DemoAllParts }

    /// <summary>Bekerja di Input System Package maupun Input Manager lama (sama seperti P11Input).</summary>
    public static class FPInput
    {
        public static bool Pressed(FPKey key)
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            switch (key)
            {
                case FPKey.ToggleOptimization: return k.oKey.wasPressedThisFrame;
                case FPKey.RunBenchmark: return k.bKey.wasPressedThisFrame;
                case FPKey.ToggleStats: return k.fKey.wasPressedThisFrame;
                case FPKey.ToggleFlashlight: return k.lKey.wasPressedThisFrame;
                case FPKey.DropScanner: return k.gKey.wasPressedThisFrame;
                case FPKey.DemoAllParts: return k.f7Key.wasPressedThisFrame;
            }
            return false;
#else
            switch (key)
            {
                case FPKey.ToggleOptimization: return Input.GetKeyDown(KeyCode.O);
                case FPKey.RunBenchmark: return Input.GetKeyDown(KeyCode.B);
                case FPKey.ToggleStats: return Input.GetKeyDown(KeyCode.F);
                case FPKey.ToggleFlashlight: return Input.GetKeyDown(KeyCode.L);
                case FPKey.DropScanner: return Input.GetKeyDown(KeyCode.G);
                case FPKey.DemoAllParts: return Input.GetKeyDown(KeyCode.F7);
            }
            return false;
#endif
        }
    }
}
