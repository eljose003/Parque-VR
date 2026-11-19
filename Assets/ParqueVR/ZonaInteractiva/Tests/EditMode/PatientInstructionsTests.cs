using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Arm;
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
            StringAssert.Contains("flores", PatientInstructions.Message(new SessionStep(StepKind.ActivePhase, 2), false, false, false));
            StringAssert.Contains("brazo apoyado", PatientInstructions.Message(new SessionStep(StepKind.CalmPhase, 2), false, false, false));
            Assert.AreEqual("En pausa", PatientInstructions.Message(new SessionStep(StepKind.CalmPhase, 2), false, true, false));
            StringAssert.Contains("quitarte el visor", PatientInstructions.Message(new SessionStep(StepKind.Finished), false, false, false));
        }

        [Test]
        public void NothingInsideTheSafeZone() =>
            Assert.AreEqual("", PatientInstructions.Message(new SessionStep(StepKind.ActivePhase, 1), false, false, true),
                "La zona segura tiene sus propias indicaciones.");
    
        [Test]
        public void CollectingFlowersIsExplainedStepByStep()
        {
            var steps = PatientInstructions.Steps(new SessionStep(StepKind.ActivePhase, 2), false, false, false, ArmSide.Left);
            Assert.AreEqual(3, steps.Length);
            StringAssert.Contains("mano izquierda", steps[0]);
            Assert.AreEqual(PatientInstructions.Pinch, steps[1]);
            Assert.AreEqual(PatientInstructions.Drop, steps[2]);
        }

        [Test]
        public void CalibrationNamesTheAffectedHand()
        {
            var prep = new SessionStep(StepKind.Preparation);
            StringAssert.StartsWith("Extiende tu mano izquierda", PatientInstructions.Message(prep, true, false, false, ArmSide.Left));
            StringAssert.StartsWith("Extiende tu mano derecha", PatientInstructions.Message(prep, true, false, false, ArmSide.Right));
            foreach (var line in (PatientInstructions.Calibration(ArmSide.Left) + "\n" + PatientInstructions.ThumbUp(ArmSide.Left)).Split('\n'))
                Assert.LessOrEqual(line.Length, 36, line);
            var steps = PatientInstructions.Steps(prep, true, false, false, ArmSide.Left);
            StringAssert.Contains("pulgar de la mano derecha", steps[1], "El pulgar arriba se hace con la mano sana.");
        }

        [Test]
        public void MirrorStageAsksToMoveTheHealthyHand()
        {
            string text = PatientInstructions.WhichHand(1, ArmSide.Left);
            StringAssert.Contains("Mueve tu mano derecha", text);
            StringAssert.Contains("izquierda del parque", text);
        }

        [Test]
        public void EveryPhraseFitsInTwoShortLines()
        {
            foreach (var side in new[] { ArmSide.Left, ArmSide.Right })
                for (int stage = 1; stage <= 3; stage++)
                    foreach (var s in PatientInstructions.Steps(new SessionStep(StepKind.ActivePhase, stage), false, false, false, side))
                        foreach (var line in s.Split('\n'))
                            Assert.LessOrEqual(line.Length, 36, line);
        }
    }
}
