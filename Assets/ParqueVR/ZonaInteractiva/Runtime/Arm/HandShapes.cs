using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    public enum HandShape { Unknown, Open, Fist, ThumbUp }

    /// <summary>Puntas de los dedos y muñeca de una mano, en el mundo.</summary>
    public struct HandPoints
    {
        public Vector3 wrist, thumb, index, middle, ring, little;
        public Vector3 Fingers => (index + middle + ring + little) * 0.25f;
    }

    /// <summary>
    /// Reconoce la forma de la mano a partir de las puntas de los dedos, sin dependencias de escena
    /// para probarla sin visor. Los umbrales son para una mano adulta y se pueden ajustar en el Quest.
    /// </summary>
    public static class HandShapes
    {
        /// <summary>Una punta más cerca que esto de la muñeca cuenta como dedo doblado (m).</summary>
        public const float CurledTip = 0.10f;
        /// <summary>En el pulgar arriba, la punta del pulgar queda al menos así de lejos del índice (m).</summary>
        public const float ThumbAway = 0.055f;
        /// <summary>En el puño, el pulgar queda sobre los dedos doblados, a menos de esto de ellos (m).</summary>
        public const float ThumbOnFingers = 0.06f;
        /// <summary>Qué tan vertical debe apuntar el pulgar (1 = hacia arriba).</summary>
        public const float ThumbUpDot = 0.6f;

        public static HandShape Classify(HandPoints p, Vector3 up)
        {
            bool curled = Vector3.Distance(p.index, p.wrist) < CurledTip && Vector3.Distance(p.middle, p.wrist) < CurledTip &&
                          Vector3.Distance(p.ring, p.wrist) < CurledTip && Vector3.Distance(p.little, p.wrist) < CurledTip;
            if (!curled) return HandShape.Open;

            Vector3 fingers = p.Fingers;
            Vector3 thumbDir = p.thumb - fingers;
            if (Vector3.Distance(p.thumb, p.index) >= ThumbAway && thumbDir.sqrMagnitude > 1e-6f &&
                Vector3.Dot(thumbDir.normalized, up.normalized) >= ThumbUpDot)
                return HandShape.ThumbUp;
            if (Vector3.Distance(p.thumb, fingers) < ThumbOnFingers) return HandShape.Fist;
            return HandShape.Unknown;
        }

        /// <summary>Lee las puntas desde el esqueleto de la mano (nombres de OpenXR o de OVR).</summary>
        public static bool TryRead(OVRSkeleton skeleton, out HandPoints p)
        {
            p = default;
            if (skeleton == null || !skeleton.IsInitialized || skeleton.Bones == null) return false;
            int found = 0;
            var type = skeleton.GetSkeletonType();
            foreach (var bone in skeleton.Bones)
            {
                if (bone?.Transform == null) continue;
                string id = BoneName(type, bone.Id);
                Vector3 pos = bone.Transform.position;
                if (id.EndsWith("Wrist") || id.EndsWith("WristRoot")) { p.wrist = pos; found |= 1; }
                else if (id.EndsWith("ThumbTip")) { p.thumb = pos; found |= 2; }
                else if (id.EndsWith("IndexTip")) { p.index = pos; found |= 4; }
                else if (id.EndsWith("MiddleTip")) { p.middle = pos; found |= 8; }
                else if (id.EndsWith("RingTip")) { p.ring = pos; found |= 16; }
                else if (id.EndsWith("LittleTip") || id.EndsWith("PinkyTip")) { p.little = pos; found |= 32; }
            }
            return found == 63;
        }

        /// <summary>
        /// Nombre del hueso según el tipo de esqueleto. No sirve <c>BoneId.ToString()</c>: en el SDK
        /// los huesos de mano y de cuerpo comparten números, y el nombre que devuelve es otro.
        /// </summary>
        public static string BoneName(OVRSkeleton.SkeletonType type, OVRSkeleton.BoneId id) =>
            OVRSkeleton.BoneLabelFromBoneId(type, id);

        /// <summary>La mano está frente al cuerpo, donde las cámaras del visor la ven bien.</summary>
        public static bool InFront(Vector3 head, Vector3 headForward, Vector3 point, float minForward, float maxDistance)
        {
            Vector3 d = point - head;
            return d.magnitude <= maxDistance && Vector3.Dot(d, headForward.normalized) >= minForward;
        }

        public static string Name(HandShape s) =>
            s == HandShape.Fist ? "puño" : s == HandShape.ThumbUp ? "pulgar arriba" : s == HandShape.Open ? "abierta" : "—";
    }
}
