using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Session;
using ParqueVR.ZonaInteractiva.Transition;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F6: progreso de la apertura del parque, sin visor.</summary>
    public class RevealMathTests
    {
        [Test]
        public void ProgressFollowsTheSessionScript()
        {
            Assert.AreEqual(0f, RevealMath.Progress(new SessionStep(StepKind.Preparation), 10f, 0f));
            Assert.AreEqual(0.5f, RevealMath.Progress(new SessionStep(StepKind.Entry), 22.5f, 45f), 1e-4f);
            Assert.AreEqual(1f, RevealMath.Progress(new SessionStep(StepKind.CalmPhase, 2), 10f, 75f));
            Assert.AreEqual(0.25f, RevealMath.Progress(new SessionStep(StepKind.Closing), 33.75f, 45f), 1e-4f);
            Assert.AreEqual(0f, RevealMath.Progress(new SessionStep(StepKind.Finished), 0f, 0f));
        }

        [Test]
        public void RadiusGrowsFromThePatientToTheHorizon()
        {
            Assert.AreEqual(RevealMath.MinRadius, RevealMath.Radius(0f, 45f), 1e-4f);
            Assert.AreEqual(45f, RevealMath.Radius(RevealMath.GrowthEnd, 45f), 1e-4f);
            Assert.Less(RevealMath.Radius(0.2f, 45f), RevealMath.Radius(0.4f, 45f));
        }

        [Test]
        public void SkyAppearsOnlyAtTheEnd()
        {
            Assert.AreEqual(0f, RevealMath.SkyAlpha(0.5f));
            Assert.Greater(RevealMath.SkyAlpha(0.85f), 0f);
            Assert.AreEqual(1f, RevealMath.SkyAlpha(1f), 1e-4f);
        }
    }
}
