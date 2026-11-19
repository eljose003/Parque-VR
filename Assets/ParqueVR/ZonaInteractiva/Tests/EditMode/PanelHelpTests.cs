using NUnit.Framework;
using ParqueVR.ZonaInteractiva.DebugTools;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>El panel del PC recuerda los atajos y los gestos disponibles.</summary>
    public class PanelHelpTests
    {
        [Test]
        public void HelpListsShortcutsButtonsAndGestures()
        {
            foreach (var item in new[] { "N ", "Espacio", "Z ", "T ", "K ", "I / D", "+ / −", "B ", "V ", "H ",
                                         "A ", "X ", "Y ", "pulgar arriba 1 s", "puño 3 s" })
                StringAssert.Contains(item, SessionDebugPanel.Help, item);
        }
    }
}
