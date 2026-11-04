using SafeZone.Breathing;
using SafeZone.Rig;
using UnityEngine;

namespace SafeZone.Interaction
{
    /// <summary>
    /// Atajos de teclado para el terapeuta (en el PC que ejecuta la escena o en el editor):
    ///   Espacio = Comenzar / Pausar / Continuar     F = Finalizar     C = Reiniciar ciclo
    ///   1 = Esfera   2 = Parque   3 = Ambos          R = Recentrar la vista del paciente
    /// Funciona con el Input System nuevo y con el Input Manager clásico.
    /// </summary>
    public class TherapistShortcuts : MonoBehaviour
    {
        public BreathingController controller;
        public SeatedRigPlacer rigPlacer;
        public bool shortcutsEnabled = true;

        void Awake()
        {
            if (controller == null) controller = SafeZoneUtil.FindFirst<BreathingController>();
            if (rigPlacer == null) rigPlacer = SafeZoneUtil.FindFirst<SeatedRigPlacer>();
        }

        void Update()
        {
            if (!shortcutsEnabled || controller == null) return;

            if (Pressed(Key.Space)) controller.TogglePrimary();
            if (Pressed(Key.F)) controller.StopExercise();
            if (Pressed(Key.C)) controller.RestartCycle();
            if (Pressed(Key.One)) controller.SetMode(BreathingMode.VisualElement);
            if (Pressed(Key.Two)) controller.SetMode(BreathingMode.Environment);
            if (Pressed(Key.Three)) controller.SetMode(BreathingMode.Both);
            if (Pressed(Key.R) && rigPlacer != null) rigPlacer.RecenterSmooth();
        }

        enum Key { Space, F, C, One, Two, Three, R }

        static bool Pressed(Key key)
        {
#if SAFEZONE_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return false;
            switch (key)
            {
                case Key.Space: return kb.spaceKey.wasPressedThisFrame;
                case Key.F: return kb.fKey.wasPressedThisFrame;
                case Key.C: return kb.cKey.wasPressedThisFrame;
                case Key.One: return kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
                case Key.Two: return kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
                case Key.Three: return kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame;
                default: return kb.rKey.wasPressedThisFrame;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            switch (key)
            {
                case Key.Space: return Input.GetKeyDown(KeyCode.Space);
                case Key.F: return Input.GetKeyDown(KeyCode.F);
                case Key.C: return Input.GetKeyDown(KeyCode.C);
                case Key.One: return Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
                case Key.Two: return Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
                case Key.Three: return Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3);
                default: return Input.GetKeyDown(KeyCode.R);
            }
#else
            return false;
#endif
        }
    }
}
