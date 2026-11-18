using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Arm;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F2: cálculo del codo y calibración del brazo, sin visor.</summary>
    public class ArmTests
    {
        [Test]
        public void ElbowKeepsBothSegmentLengths()
        {
            Vector3 shoulder = new Vector3(0.18f, 0.9f, 0f);
            Vector3 wrist = new Vector3(0.25f, 0.8f, 0.4f);
            Vector3 elbow = ArmMath.SolveElbow(shoulder, wrist, 0.30f, 0.27f, ArmMath.ElbowPole(0f, ArmSide.Right));

            Assert.AreEqual(0.30f, Vector3.Distance(shoulder, elbow), 0.001f);
            Assert.AreEqual(0.27f, Vector3.Distance(elbow, wrist), 0.001f);
            Assert.Less(elbow.y, Mathf.Max(shoulder.y, wrist.y), "El codo dobla hacia abajo.");
            Assert.Greater(elbow.x, shoulder.x - 0.01f, "El brazo derecho dobla hacia afuera.");
        }

        [Test]
        public void OutOfReachStretchesTowardTheWrist()
        {
            Vector3 shoulder = Vector3.zero;
            Vector3 wrist = new Vector3(0f, 0f, 2f);
            Vector3 elbow = ArmMath.SolveElbow(shoulder, wrist, 0.3f, 0.27f, Vector3.down);
            Assert.AreEqual(0.3f, elbow.z, 0.01f);
            Assert.AreEqual(0f, elbow.y, 0.01f);
        }

        [Test]
        public void ShoulderIsBelowTheEyesOnTheChosenSide()
        {
            Vector3 head = new Vector3(0f, 1.15f, 0f);
            Vector3 right = ArmMath.EstimateShoulder(head, 0f, ArmSide.Right, 0.25f, 0.18f);
            Vector3 left = ArmMath.EstimateShoulder(head, 90f, ArmSide.Left, 0.25f, 0.18f);
            Assert.AreEqual(new Vector3(0.18f, 0.9f, 0f), right);
            Assert.AreEqual(0.9f, left.y, 1e-4f);
            Assert.AreEqual(0.18f, left.z, 1e-4f, "Con el cuerpo girado 90°, la izquierda es +Z.");
        }

        [Test]
        public void CalibrationNeedsTheHandStillAndExtended()
        {
            var cal = new ArmCalibration();
            var profile = new ArmProfile { side = ArmSide.Right };
            Vector3 head = new Vector3(0f, 1.15f, 0f);
            Vector3 wrist = new Vector3(0.18f, 0.9f, 0.55f);

            // Moviéndose: no calibra.
            for (int i = 0; i < 40; i++)
                Assert.IsFalse(cal.AddSample(0.1f, head, Vector3.forward, wrist + Vector3.right * (i * 0.02f), profile));

            // Quieta pero cerca del cuerpo: no calibra.
            cal.Reset();
            for (int i = 0; i < 40; i++)
                Assert.IsFalse(cal.AddSample(0.1f, head, Vector3.forward, new Vector3(0.18f, 0.9f, 0.2f), profile));

            // Quieta y extendida 2 s: calibra.
            cal.Reset();
            bool done = false;
            for (int i = 0; i < 25 && !done; i++) done = cal.AddSample(0.1f, head, Vector3.forward, wrist, profile);
            Assert.IsTrue(done);
            Assert.IsTrue(profile.calibrated);
            Assert.AreEqual(0.55f * 1.03f, profile.upperArmLength + profile.forearmLength, 0.01f);
            Assert.Greater(profile.upperArmLength, profile.forearmLength);
            Assert.AreEqual(0f, profile.bodyYaw, 0.01f);
        }

        [Test]
        public void ForearmMeshHasUnitLength()
        {
            var mesh = VirtualArm.TaperedCylinder(0.04f, 0.03f, 10);
            Assert.AreEqual(1f, mesh.bounds.size.z, 1e-4f);
            Assert.AreEqual(0.08f, mesh.bounds.size.x, 0.002f);
            Object.DestroyImmediate(mesh);
        }
    }
}
