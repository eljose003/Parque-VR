using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Flowers;
using ParqueVR.ZonaInteractiva.Stimuli;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>
    /// Las mallas de doble cara no deben tener normales nulas: en Windows (Direct3D) se ven negras.
    /// </summary>
    public class MeshNormalsTests
    {
        static void AssertUnitNormals(Mesh m)
        {
            var normals = m.normals;
            Assert.AreEqual(m.vertexCount, normals.Length, m.name);
            foreach (var n in normals)
                Assert.AreEqual(1f, n.magnitude, 1e-3f, $"{m.name}: normal nula o inválida");
        }

        [Test]
        public void FlowerAndBasketMeshesHaveValidNormals()
        {
            foreach (var m in new[] { FlowerMeshes.Petals, FlowerMeshes.Center, FlowerMeshes.Stem, FlowerMeshes.Basket,
                                      FlowerMeshes.Circle, FlowerMeshes.Triangle, FlowerMeshes.Square })
                AssertUnitNormals(m);
        }

        [Test]
        public void StimulusMeshesHaveValidNormals()
        {
            foreach (var p in typeof(StimulusMeshes).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                if (p.PropertyType == typeof(Mesh)) AssertUnitNormals((Mesh)p.GetValue(null));
        }

        [Test]
        public void BasketInsideFacesInward()
        {
            // Algún triángulo del canasto debe mirar hacia el eje (la cara interior), con normal propia.
            var m = FlowerMeshes.Basket;
            var v = m.vertices; var n = m.normals;
            bool inward = false;
            for (int i = 0; i < v.Length; i++)
            {
                var radial = new Vector3(v[i].x, 0f, v[i].z);
                if (radial.sqrMagnitude > 1e-4f && Vector3.Dot(n[i], radial) < -0.5f * radial.magnitude) { inward = true; break; }
            }
            Assert.IsTrue(inward, "El interior del canasto tiene normales hacia adentro.");
        }
    }
}
