using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;
using Bridge = ParqueVR.ZonaInteractiva.SafeZoneBridge.SafeZoneBridge;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>Gestos con la mano sana: puño (zona segura) y pulgar arriba (calibración lista).</summary>
    public class HandShapesTests
    {
        // Muñeca en el origen; los dedos doblados quedan a unos 7 cm, hacia adelante.
        static HandPoints Curled(Vector3 thumb) => new HandPoints
        {
            wrist = Vector3.zero, thumb = thumb,
            index = new Vector3(0.02f, 0.01f, 0.07f), middle = new Vector3(0f, 0f, 0.07f),
            ring = new Vector3(-0.015f, -0.005f, 0.065f), little = new Vector3(-0.03f, -0.01f, 0.06f),
        };

        [Test]
        public void OpenHandIsNotAGesture()
        {
            var open = new HandPoints
            {
                wrist = Vector3.zero, thumb = new Vector3(0.06f, 0f, 0.08f),
                index = new Vector3(0.03f, 0f, 0.18f), middle = new Vector3(0f, 0f, 0.19f),
                ring = new Vector3(-0.02f, 0f, 0.18f), little = new Vector3(-0.04f, 0f, 0.16f),
            };
            Assert.AreEqual(HandShape.Open, HandShapes.Classify(open, Vector3.up));
        }

        [Test]
        public void PinchingAFlowerIsNotAGesture()
        {
            var pinch = new HandPoints
            {
                wrist = Vector3.zero, thumb = new Vector3(0.03f, 0f, 0.11f),
                index = new Vector3(0.03f, 0f, 0.115f), middle = new Vector3(0f, 0f, 0.17f),
                ring = new Vector3(-0.02f, 0f, 0.16f), little = new Vector3(-0.04f, 0f, 0.14f),
            };
            Assert.AreEqual(HandShape.Open, HandShapes.Classify(pinch, Vector3.up), "Tomar una flor no debe contar como puño.");
        }

        [Test]
        public void FistHasTheThumbOverTheFingers() =>
            Assert.AreEqual(HandShape.Fist, HandShapes.Classify(Curled(new Vector3(0.03f, 0.03f, 0.05f)), Vector3.up));

        [Test]
        public void ThumbUpPointsUpAwayFromTheFist() =>
            Assert.AreEqual(HandShape.ThumbUp, HandShapes.Classify(Curled(new Vector3(0.03f, 0.08f, 0.04f)), Vector3.up));

        [Test]
        public void ThumbSidewaysIsNeither() =>
            Assert.AreEqual(HandShape.Unknown, HandShapes.Classify(Curled(new Vector3(0.11f, 0f, 0.05f)), Vector3.up));

        [Test]
        public void HandMustBeInFrontWhereTheCamerasSeeIt()
        {
            var head = new Vector3(0f, 1.2f, 0f);
            Assert.IsTrue(HandShapes.InFront(head, Vector3.forward, head + new Vector3(0f, -0.3f, 0.3f), 0.15f, 0.7f), "Frente al pecho.");
            Assert.IsFalse(HandShapes.InFront(head, Vector3.forward, head + new Vector3(0f, -0.35f, 0.05f), 0.15f, 0.7f), "Apoyada en el pecho, fuera de vista.");
            Assert.IsFalse(HandShapes.InFront(head, Vector3.forward, head + new Vector3(0f, -0.6f, 0.5f), 0.15f, 0.7f), "En la jardinera, lejos.");
        }

        [Test]
        public void FingertipBonesAreFoundByName()
        {
            // En el SDK varios huesos comparten número: el nombre debe salir según el tipo de esqueleto.
            var xr = OVRSkeleton.SkeletonType.XRHandRight;
            StringAssert.EndsWith("Wrist", HandShapes.BoneName(xr, OVRSkeleton.BoneId.XRHand_Wrist));
            StringAssert.EndsWith("ThumbTip", HandShapes.BoneName(xr, OVRSkeleton.BoneId.XRHand_ThumbTip));
            StringAssert.EndsWith("IndexTip", HandShapes.BoneName(xr, OVRSkeleton.BoneId.XRHand_IndexTip));
            StringAssert.EndsWith("MiddleTip", HandShapes.BoneName(xr, OVRSkeleton.BoneId.XRHand_MiddleTip));
            StringAssert.EndsWith("RingTip", HandShapes.BoneName(xr, OVRSkeleton.BoneId.XRHand_RingTip));
            StringAssert.EndsWith("LittleTip", HandShapes.BoneName(xr, OVRSkeleton.BoneId.XRHand_LittleTip));
            StringAssert.EndsWith("PinkyTip", HandShapes.BoneName(OVRSkeleton.SkeletonType.HandLeft, OVRSkeleton.BoneId.Hand_PinkyTip));
        }

        [Test]
        public void SafeZoneFistOnlyWorksWithTheParkBuilt()
        {
            Assert.IsFalse(Bridge.GestureAllowed(new SessionStep(StepKind.Preparation), false), "En la calibración no.");
            Assert.IsFalse(Bridge.GestureAllowed(new SessionStep(StepKind.Entry), false));
            Assert.IsTrue(Bridge.GestureAllowed(new SessionStep(StepKind.ActivePhase, 1), false));
            Assert.IsTrue(Bridge.GestureAllowed(new SessionStep(StepKind.CalmPhase, 2), false));
            Assert.IsFalse(Bridge.GestureAllowed(new SessionStep(StepKind.ActivePhase, 1), true), "En pausa no.");
            Assert.IsFalse(Bridge.GestureAllowed(new SessionStep(StepKind.Closing), false));
        }
    }
}
