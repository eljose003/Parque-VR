using Bridge = ParqueVR.ZonaInteractiva.SafeZoneBridge.SafeZoneBridge;
using ParqueVR.ZonaInteractiva.Session;
using NUnit.Framework;
using ParqueVR.ZonaInteractiva.SafeZoneBridge;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F8: pose del gesto para pedir la zona segura.</summary>
    public class SafeZoneGestureTests
    {
        static readonly Vector3 Head = new Vector3(0f, 1.15f, 0f);

        [Test]
        public void OpenHandInFrontOfTheFaceRequests() =>
            Assert.IsTrue(SafeZoneGesture.IsRequestPose(Head, Vector3.forward, Head + new Vector3(0.05f, -0.05f, 0.25f), 0f, 0.35f, 0.12f));

        [Test]
        public void HandFarOrPinchingOrBesideDoesNotRequest()
        {
            Assert.IsFalse(SafeZoneGesture.IsRequestPose(Head, Vector3.forward, Head + new Vector3(0f, -0.4f, 0.5f), 0f, 0.35f, 0.12f), "Lejos, por ejemplo sobre la jardinera.");
            Assert.IsFalse(SafeZoneGesture.IsRequestPose(Head, Vector3.forward, Head + new Vector3(0f, 0f, 0.25f), 0.9f, 0.35f, 0.12f), "Pellizcando.");
            Assert.IsFalse(SafeZoneGesture.IsRequestPose(Head, Vector3.forward, Head + new Vector3(0.25f, 0f, 0.02f), 0f, 0.35f, 0.12f), "Al costado de la cara.");
        }
    
        [Test]
        public void GestureOnlyWorksWithTheParkBuilt()
        {
            Assert.IsFalse(Bridge.GestureAllowed(new SessionStep(StepKind.Preparation), false), "En la calibración se extiende la mano: no debe abrir la zona segura.");
            Assert.IsFalse(Bridge.GestureAllowed(new SessionStep(StepKind.Entry), false));
            Assert.IsTrue(Bridge.GestureAllowed(new SessionStep(StepKind.ActivePhase, 1), false));
            Assert.IsTrue(Bridge.GestureAllowed(new SessionStep(StepKind.CalmPhase, 2), false));
            Assert.IsFalse(Bridge.GestureAllowed(new SessionStep(StepKind.ActivePhase, 1), true), "En pausa no.");
            Assert.IsFalse(Bridge.GestureAllowed(new SessionStep(StepKind.Closing), false));
        }
    }
}
