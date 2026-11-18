using System.Collections.Generic;
using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Flowers;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F4: reglas de la recolección, sin visor.</summary>
    public class FlowerRulesTests
    {
        [Test]
        public void OnlyTheSameColorIsCorrect()
        {
            Assert.IsTrue(FlowerRules.IsCorrect(FlowerColor.Azul, FlowerColor.Azul));
            Assert.IsFalse(FlowerRules.IsCorrect(FlowerColor.Azul, FlowerColor.Lila));
        }

        [Test]
        public void SpawnPointsStayInReachArcAndApart()
        {
            var center = new Vector3(0f, 0.68f, 0f);
            var occupied = new List<Vector3> { new Vector3(0f, 0.68f, 0.45f) };
            var points = FlowerRules.SpawnPoints(center, 0f, 0.32f, 0.6f, 70f, 0.12f, 5, occupied, new System.Random(3));

            Assert.AreEqual(5, points.Count);
            foreach (var p in points)
            {
                Vector2 flat = new Vector2(p.x, p.z);
                Assert.That(flat.magnitude, Is.InRange(0.32f - 1e-3f, 0.6f + 1e-3f), "Dentro del alcance.");
                Assert.LessOrEqual(Mathf.Abs(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg), 35f + 1e-2f, "Dentro del arco frente al paciente.");
                Assert.AreEqual(0.68f, p.y, 1e-4f);
                Assert.GreaterOrEqual(Vector2.Distance(flat, new Vector2(0f, 0.45f)), 0.12f, "No encima de una flor existente.");
                foreach (var q in points)
                    if (q != p) Assert.GreaterOrEqual(Vector2.Distance(flat, new Vector2(q.x, q.z)), 0.12f);
            }
        }

        [Test]
        public void EachColorHasItsOwnSymbol()
        {
            Assert.AreNotSame(FlowerMeshes.Symbol(FlowerColor.Amarillo), FlowerMeshes.Symbol(FlowerColor.Azul));
            Assert.AreNotSame(FlowerMeshes.Symbol(FlowerColor.Azul), FlowerMeshes.Symbol(FlowerColor.Lila));
        }
    }
}
