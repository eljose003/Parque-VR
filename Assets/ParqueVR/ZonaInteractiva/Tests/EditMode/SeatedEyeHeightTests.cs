using NUnit.Framework;
using ParqueVR.Core;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>La vista del paciente sentado queda siempre a la misma altura sobre el suelo virtual.</summary>
    public class SeatedEyeHeightTests
    {
        [Test]
        public void LowViewIsRaisedToSeatedHeight() =>
            Assert.AreEqual(1.15f - 0.4f, SeatedEyeHeight.Offset(0.4f, 1.15f, 0.03f), 1e-5f, "Con el piso mal puesto la vista parte abajo.");

        [Test]
        public void HighViewIsLowered() =>
            Assert.AreEqual(-0.45f, SeatedEyeHeight.Offset(1.6f, 1.15f, 0.03f), 1e-5f);

        [Test]
        public void SmallDifferencesAreLeftAlone() =>
            Assert.AreEqual(0f, SeatedEyeHeight.Offset(1.17f, 1.15f, 0.03f));
    }
}
