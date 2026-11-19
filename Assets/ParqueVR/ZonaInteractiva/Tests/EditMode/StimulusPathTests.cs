using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Stimuli;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>Lo que va al brazo pasa antes frente al paciente, para que lo vea venir.</summary>
    public class StimulusPathTests
    {
        static readonly Vector3 Head = new Vector3(0f, 1.15f, 0f);

        [Test]
        public void LeafFallsInFrontBeforeLandingOnTheArm()
        {
            Vector3 view = Head + new Vector3(0.1f, -0.05f, 1f);
            Vector3 start = view + Vector3.up * 1.3f;
            Vector3 anchor = new Vector3(0.2f, 0.8f, 0.35f);

            Assert.AreEqual(start, FallingElement.ApproachPoint(start, view, anchor, 0f));
            Assert.Less(Vector3.Distance(anchor, FallingElement.ApproachPoint(start, view, anchor, 1f)), 1e-4f, "Termina sobre el brazo.");

            // A mitad de camino está frente al paciente, dentro de la vista (no sobre la cabeza ni detrás).
            Vector3 mid = FallingElement.ApproachPoint(start, view, anchor, 0.4f);
            Vector3 toMid = mid - Head;
            Assert.Greater(toMid.z, 0.5f, "Delante del paciente.");
            Assert.Less(Vector3.Angle(Vector3.forward, toMid), 45f, "Dentro del campo de visión.");
        }

        [Test]
        public void ButterflyHoversInFrontOfThePatient()
        {
            Vector3 front = Head + new Vector3(0f, -0.2f, 0.8f);
            for (float t = 0f; t <= 1f; t += 0.05f)
            {
                Vector3 p = Butterfly.Hover(front, Vector3.right, t);
                Vector3 toP = p - Head;
                Assert.Greater(toP.z, 0.5f, "Siempre delante.");
                Assert.Less(Vector3.Angle(Vector3.forward, toP), 40f, "Dentro de la vista sin girar la cabeza.");
            }
        }
    }
}
