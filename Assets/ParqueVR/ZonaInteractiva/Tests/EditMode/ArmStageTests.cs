using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Arm;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F5: espejo, atenuación y modo por etapa, sin visor.</summary>
    public class ArmStageTests
    {
        [Test]
        public void EachStageUsesItsMode()
        {
            Assert.AreEqual(ArmStageMode.Mirror, ArmStageMath.ModeForStage(1));
            Assert.AreEqual(ArmStageMode.Direct, ArmStageMath.ModeForStage(2));
            Assert.AreEqual(ArmStageMode.Attenuated, ArmStageMath.ModeForStage(3));
        }

        [Test]
        public void MirrorReflectsAcrossTheBodyMidPlane()
        {
            var head = new Vector3(0.1f, 1.15f, 0f);
            var m = ArmStageMath.MirrorMatrix(head, 0f);
            var rightHand = new Vector3(0.4f, 0.9f, 0.5f);
            var mirrored = m.MultiplyPoint3x4(rightHand);
            Assert.AreEqual(-0.2f, mirrored.x, 1e-4f, "0,3 m a la derecha del plano pasa a 0,3 m a la izquierda.");
            Assert.AreEqual(0.9f, mirrored.y, 1e-4f);
            Assert.AreEqual(0.5f, mirrored.z, 1e-4f);
            Assert.Less(m.determinant, 0f, "Una reflexión cambia mano derecha por izquierda.");

            var turned = ArmStageMath.MirrorMatrix(Vector3.zero, 90f).MultiplyPoint3x4(new Vector3(0f, 0f, 0.3f));
            Assert.AreEqual(-0.3f, turned.z, 1e-4f, "Con el cuerpo girado 90°, el plano medio también gira.");
        }

        [Test]
        public void AttenuationCoversAFractionOfTheMovement()
        {
            var rest = new Pose(new Vector3(0.2f, 0.8f, 0.3f), Quaternion.identity);
            var real = new Pose(new Vector3(0.2f, 0.8f, 0.6f), Quaternion.Euler(0f, 40f, 0f));
            var virt = ArmStageMath.Attenuate(rest, real, 0.7f);
            Assert.AreEqual(0.51f, virt.position.z, 1e-4f, "Avanza el 70 % de los 30 cm.");
            Assert.AreEqual(28f, virt.rotation.eulerAngles.y, 0.1f, "Gira el 70 % de los 40°.");
        }

        [Test]
        public void RigidDeltaMovesTheRealPoseOntoTheVirtualOne()
        {
            var real = new Pose(new Vector3(0.2f, 0.8f, 0.6f), Quaternion.Euler(0f, 40f, 0f));
            var virt = new Pose(new Vector3(0.2f, 0.8f, 0.5f), Quaternion.Euler(0f, 28f, 0f));
            var m = ArmStageMath.RigidDelta(real, virt);
            Vector3 p = m.MultiplyPoint3x4(real.position);
            Assert.Less(Vector3.Distance(virt.position, p), 1e-4f);
            Assert.AreEqual(1f, m.determinant, 1e-4f);
        }
    }
}
