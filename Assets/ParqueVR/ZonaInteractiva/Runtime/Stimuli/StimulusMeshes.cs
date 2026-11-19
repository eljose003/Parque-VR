using System.Collections.Generic;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Stimuli
{
    /// <summary>Mallas low-poly de doble cara para hojas, semillas, pájaro y mariposa.</summary>
    public static class StimulusMeshes
    {
        static Mesh leaf, seed, birdBody, wing, butterflyWing;

        /// <summary>Hoja en rombo de 6 cm, con una leve curva.</summary>
        public static Mesh Leaf => leaf != null ? leaf : leaf = Build("Leaf",
            new[] { new Vector3(0, 0, -0.03f), new Vector3(-0.015f, 0.004f, 0), new Vector3(0, 0, 0.03f), new Vector3(0.015f, 0.004f, 0) },
            new[] { 0, 1, 2, 0, 2, 3 });

        /// <summary>Semilla de diente de león: estrella de 6 puntas de 2 cm.</summary>
        public static Mesh Seed
        {
            get
            {
                if (seed != null) return seed;
                var v = new List<Vector3> { Vector3.zero };
                var t = new List<int>();
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad, b = (i * 60f + 8f) * Mathf.Deg2Rad;
                    v.Add(new Vector3(Mathf.Sin(a), 0.3f, Mathf.Cos(a)) * 0.01f);
                    v.Add(new Vector3(Mathf.Sin(b), 0.3f, Mathf.Cos(b)) * 0.01f);
                    t.AddRange(new[] { 0, v.Count - 2, v.Count - 1 });
                }
                return seed = Build("Seed", v.ToArray(), t.ToArray());
            }
        }

        /// <summary>Cuerpo de pájaro de 12 cm (octaedro alargado).</summary>
        public static Mesh BirdBody => birdBody != null ? birdBody : birdBody = Build("BirdBody",
            new[] { new Vector3(0, 0, 0.07f), new Vector3(0.025f, 0, 0), new Vector3(0, 0.03f, 0), new Vector3(-0.025f, 0, 0), new Vector3(0, -0.02f, 0), new Vector3(0, 0.01f, -0.06f) },
            new[] { 0, 2, 1, 0, 3, 2, 0, 1, 4, 0, 4, 3, 5, 1, 2, 5, 2, 3, 5, 4, 1, 5, 3, 4 });

        /// <summary>Ala triangular de 8 cm que sale hacia +X desde el eje del cuerpo.</summary>
        public static Mesh Wing => wing != null ? wing : wing = Build("Wing",
            new[] { new Vector3(0, 0, 0.03f), new Vector3(0.08f, 0, -0.01f), new Vector3(0, 0, -0.03f) }, new[] { 0, 1, 2 });

        /// <summary>Ala de mariposa redondeada de 4 cm, hacia +X.</summary>
        public static Mesh ButterflyWing => butterflyWing != null ? butterflyWing : butterflyWing = Build("ButterflyWing",
            new[] { Vector3.zero, new Vector3(0.025f, 0, 0.03f), new Vector3(0.04f, 0, 0.005f), new Vector3(0.03f, 0, -0.02f), new Vector3(0.01f, 0, -0.025f) },
            new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4 });

        /// <summary>
        /// Agrega las caras traseras para que se vea desde ambos lados. Cada lado tiene sus propios
        /// vértices: si los compartieran, sus normales opuestas se anularían y en algunas tarjetas
        /// gráficas (Windows) la malla se vería negra.
        /// </summary>
        static Mesh Build(string name, Vector3[] v, int[] t)
        {
            // Normales del lado frontal: suma de las caras que tocan cada vértice.
            var n = new Vector3[v.Length];
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 face = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                n[t[i]] += face; n[t[i + 1]] += face; n[t[i + 2]] += face;
            }
            for (int i = 0; i < n.Length; i++) n[i] = n[i].sqrMagnitude > 0f ? n[i].normalized : Vector3.up;

            var verts = new List<Vector3>(v);
            var normals = new List<Vector3>(n);
            var tris = new List<int>(t);
            int offset = v.Length;
            verts.AddRange(v);
            foreach (var x in n) normals.Add(-x);
            for (int i = 0; i < t.Length; i += 3)
                tris.AddRange(new[] { offset + t[i], offset + t[i + 2], offset + t[i + 1] });

            var m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        public static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
