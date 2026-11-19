using System.Collections.Generic;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Flowers
{
    /// <summary>
    /// Mallas low-poly propias de flor, canasto y símbolos, con caras planas como el resto del parque.
    /// Se generan una vez y se comparten.
    /// </summary>
    public static class FlowerMeshes
    {
        static Mesh petals, center, stem, basket, circle, triangle, square;

        /// <summary>Corola de 5 pétalos, de unos 7 cm de diámetro, mirando hacia +Y.</summary>
        public static Mesh Petals => petals != null ? petals : petals = BuildPetals(5, 0.035f, 0.016f);
        public static Mesh Center => center != null ? center : center = Disc(0.011f, 6, 0.006f, "FlowerCenter");
        public static Mesh Stem => stem != null ? stem : stem = Prism(0.0035f, 0.0035f, 0.10f, 5, false, "Stem");
        /// <summary>Canasto abierto de 28 cm de diámetro y 16 cm de alto, más ancho arriba.</summary>
        public static Mesh Basket => basket != null ? basket : basket = Prism(0.11f, 0.14f, 0.16f, 10, true, "Basket");
        public static Mesh Circle => circle != null ? circle : circle = Disc(0.025f, 12, 0f, "SymbolCircle");
        public static Mesh Triangle => triangle != null ? triangle : triangle = Disc(0.03f, 3, 0f, "SymbolTriangle");
        public static Mesh Square => square != null ? square : square = Disc(0.03f, 4, 0f, "SymbolSquare", 45f);

        public static Mesh Symbol(FlowerColor c) => c == FlowerColor.Amarillo ? Circle : c == FlowerColor.Azul ? Triangle : Square;

        static Mesh BuildPetals(int count, float length, float width)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < count; i++)
            {
                Quaternion r = Quaternion.Euler(0f, i * 360f / count, 0f);
                int b = v.Count;
                v.Add(r * new Vector3(0f, 0.002f, 0f));
                v.Add(r * new Vector3(-width * 0.5f, 0.006f, length * 0.45f));
                v.Add(r * new Vector3(0f, 0.008f, length));
                v.Add(r * new Vector3(width * 0.5f, 0.006f, length * 0.45f));
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3, b, b + 2, b + 1, b, b + 3, b + 2 }); // dos caras
            }
            return Finish("Petals", v, t);
        }

        static Mesh Disc(float radius, int sides, float height, string name, float rotation = 0f)
        {
            var v = new List<Vector3> { new Vector3(0f, height, 0f) };
            var t = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a = (rotation + i * 360f / sides) * Mathf.Deg2Rad;
                v.Add(new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % sides;
                t.AddRange(new[] { 0, a, b, 0, b, a });
            }
            return Finish(name, v, t);
        }

        /// <summary>Prisma de base r0 y tapa r1 a lo largo de +Y. Abierto arriba si es canasto.</summary>
        static Mesh Prism(float r0, float r1, float height, int sides, bool openTop, string name)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Sin(a0), 0f, Mathf.Cos(a0)), d1 = new Vector3(Mathf.Sin(a1), 0f, Mathf.Cos(a1));
                int b = v.Count;
                v.Add(d0 * r0); v.Add(d1 * r0); v.Add(d0 * r1 + Vector3.up * height); v.Add(d1 * r1 + Vector3.up * height);
                t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
                if (openTop) t.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 }); // interior visible
                int c = v.Count; // fondo
                v.Add(Vector3.zero); v.Add(d0 * r0); v.Add(d1 * r0);
                t.AddRange(new[] { c, c + 1, c + 2, c, c + 2, c + 1 });
            }
            return Finish(name, v, t);
        }

        /// <summary>
        /// Cada triángulo recibe sus propios vértices y la normal de su cara. Así las caras dobles
        /// (interior del canasto, pétalos, símbolos) no comparten vértices con normales opuestas, que
        /// al promediarse daban cero y en algunas tarjetas gráficas (Windows) se veían negras.
        /// </summary>
        static Mesh Finish(string name, List<Vector3> v, List<int> t)
        {
            var verts = new List<Vector3>(t.Count);
            var normals = new List<Vector3>(t.Count);
            var tris = new List<int>(t.Count);
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-14f) continue; // triángulo degenerado
                n.Normalize();
                foreach (var p in new[] { a, b, c })
                {
                    tris.Add(verts.Count);
                    verts.Add(p);
                    normals.Add(n);
                }
            }
            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
