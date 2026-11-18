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
    }
}
