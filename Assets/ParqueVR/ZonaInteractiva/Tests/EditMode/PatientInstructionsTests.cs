using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Session;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>Frases simples para el paciente según el momento de la sesión.</summary>
    public class PatientInstructionsTests
    {
        [Test]
        public void EachMomentHasOneSimpleSentence()
        {
            StringAssert.Contains("Extiende tu mano", PatientInstructions.Message(new SessionStep(StepKind.Preparation), true, false, false));
            StringAssert.Contains("flores", PatientInstructions.Message(new SessionStep(StepKind.ActivePhase, 1), false, false, false));
            StringAssert.Contains("brazo apoyado", PatientInstructions.Message(new SessionStep(StepKind.CalmPhase, 2), false, false, false));
            Assert.AreEqual("En pausa", PatientInstructions.Message(new SessionStep(StepKind.CalmPhase, 2), false, true, false));
            StringAssert.Contains("quitarte el visor", PatientInstructions.Message(new SessionStep(StepKind.Finished), false, false, false));
        }

        [Test]
        public void NothingInsideTheSafeZone() =>
            Assert.AreEqual("", PatientInstructions.Message(new SessionStep(StepKind.ActivePhase, 1), false, false, true),
                "La zona segura tiene sus propias indicaciones.");
    }
}
