using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SafeZone.Procedural
{
    /// <summary>
    /// Mallas low poly con sombreado plano (cada cara con su propia normal).
    /// Las usa el constructor de escena del editor; también sirven en tiempo de ejecución.
    /// </summary>
    public static class LowPolyMeshFactory
    {
        public delegate Vector3 OutwardFunc(Vector3 centroid, Vector3 faceNormal);

        /// <summary>
        /// Duplica vértices por triángulo (sombreado plano) y, si se indica, corrige el sentido de las
        /// caras para que miren hacia fuera.
        /// </summary>
        public static Mesh BuildFlat(string name, IList<Vector3> verts, IList<int> tris, OutwardFunc outward)
        {
            int n = tris.Count;
            var v = new Vector3[n];
            var t = new int[n];
            for (int i = 0; i < n; i += 3)
            {
                Vector3 a = verts[tris[i]], b = verts[tris[i + 1]], c = verts[tris[i + 2]];
                if (outward != null)
                {
                    Vector3 normal = Vector3.Cross(b - a, c - a);
                    Vector3 dir = outward((a + b + c) / 3f, normal.normalized);
                    if (Vector3.Dot(normal, dir) < 0f) { Vector3 tmp = b; b = c; c = tmp; }
                }
                v[i] = a; v[i + 1] = b; v[i + 2] = c;
                t[i] = i; t[i + 1] = i + 1; t[i + 2] = i + 2;
            }

            var mesh = new Mesh { name = name };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = v;
            mesh.triangles = t;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 FromCenter(Vector3 c, Vector3 n) { return c; }
        static Vector3 Up(Vector3 c, Vector3 n) { return Vector3.up; }

        // ------------------------------------------------------------------ Icoesfera

        /// <summary>Esfera facetada. jitter deforma el radio (0.1 = ±10 %) para copas y arbustos orgánicos.</summary>
        public static Mesh Icosphere(string name, int subdivisions, float radius, float jitter, int seed, Vector3 squash)
        {
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
                new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
                new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;

            var tris = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };

            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                var next = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Midpoint(a, b, verts, cache);
                    int bc = Midpoint(b, c, verts, cache);
                    int ca = Midpoint(c, a, verts, cache);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }

            var rng = new System.Random(seed);
            for (int i = 0; i < verts.Count; i++)
            {
                float r = radius * (1f + (float)(rng.NextDouble() * 2.0 - 1.0) * jitter);
                Vector3 p = verts[i] * r;
                verts[i] = new Vector3(p.x * squash.x, p.y * squash.y, p.z * squash.z);
            }

            return BuildFlat(name, verts, tris, FromCenter);
        }

        static int Midpoint(int a, int b, List<Vector3> verts, Dictionary<long, int> cache)
        {
            long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
            int index;
            if (cache.TryGetValue(key, out index)) return index;
            verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
            index = verts.Count - 1;
            cache[key] = index;
            return index;
        }

        // ------------------------------------------------------------------ Cilindro / cono

        /// <summary>Cilindro (o cono si radiusTop = 0) con base en y = 0 y tapa en y = height.</summary>
        public static Mesh Cylinder(string name, int segments, float radiusBottom, float radiusTop, float height,
                                    bool capBottom, bool capTop)
        {
            segments = Mathf.Max(3, segments);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            bool cone = radiusTop <= 0.0001f;

            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                verts.Add(new Vector3(Mathf.Cos(a) * radiusBottom, 0f, Mathf.Sin(a) * radiusBottom));
            }
            int topStart = verts.Count;
            if (cone)
            {
                verts.Add(new Vector3(0f, height, 0f));
            }
            else
            {
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    verts.Add(new Vector3(Mathf.Cos(a) * radiusTop, height, Mathf.Sin(a) * radiusTop));
                }
            }

            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % segments;
                if (cone)
                {
                    tris.AddRange(new[] { i, j, topStart });
                }
                else
                {
                    tris.AddRange(new[] { i, j, topStart + i });
                    tris.AddRange(new[] { j, topStart + j, topStart + i });
                }
            }

            if (capBottom)
            {
                int c = verts.Count;
                verts.Add(Vector3.zero);
                for (int i = 0; i < segments; i++) tris.AddRange(new[] { c, i, (i + 1) % segments });
            }
            if (capTop && !cone)
            {
                int c = verts.Count;
                verts.Add(new Vector3(0f, height, 0f));
                for (int i = 0; i < segments; i++)
                    tris.AddRange(new[] { c, topStart + i, topStart + (i + 1) % segments });
            }

            float mid = height * 0.5f;
            return BuildFlat(name, verts, tris, (centroid, normal) =>
            {
                if (Mathf.Abs(normal.y) > 0.95f) return centroid.y > mid ? Vector3.up : Vector3.down;
                return new Vector3(centroid.x, 0f, centroid.z);
            });
        }

        // ------------------------------------------------------------------ Disco y terreno

        public static Mesh Disc(string name, int segments, float radius)
        {
            var verts = new List<Vector3> { Vector3.zero };
            var tris = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            for (int i = 0; i < segments; i++) tris.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % segments });
            return BuildFlat(name, verts, tris, Up);
        }

        /// <summary>Suelo circular: plano en el centro y colinas suaves a partir de flatRadius.</summary>
        public static Mesh Terrain(string name, float radius, int rings, int segments, float flatRadius,
                                   float hillHeight, float facetJitter, int seed)
        {
            var rng = new System.Random(seed);
            float ox = (float)rng.NextDouble() * 100f, oz = (float)rng.NextDouble() * 100f;
            var verts = new List<Vector3> { Vector3.zero };
            var tris = new List<int>();

            for (int r = 1; r <= rings; r++)
            {
                float t = (float)r / rings;
                float ringRadius = radius * t * t; // anillos más densos cerca del paciente
                float angleOffset = (r % 2) * Mathf.PI / segments;
                for (int s = 0; s < segments; s++)
                {
                    float a = s * Mathf.PI * 2f / segments + angleOffset;
                    float x = Mathf.Cos(a) * ringRadius, z = Mathf.Sin(a) * ringRadius;
                    float h = 0f;
                    if (ringRadius > flatRadius)
                    {
                        float k = Mathf.SmoothStep(0f, 1f, (ringRadius - flatRadius) / (radius - flatRadius));
                        h = Mathf.PerlinNoise(ox + x * 0.035f, oz + z * 0.035f) * hillHeight * k;
                        h += ((float)rng.NextDouble() - 0.5f) * facetJitter * k;
                    }
                    verts.Add(new Vector3(x, h, z));
                }
            }

            for (int s = 0; s < segments; s++) tris.AddRange(new[] { 0, 1 + s, 1 + (s + 1) % segments });
            for (int r = 1; r < rings; r++)
            {
                int a0 = 1 + (r - 1) * segments, b0 = 1 + r * segments;
                for (int s = 0; s < segments; s++)
                {
                    int s1 = (s + 1) % segments;
                    tris.AddRange(new[] { a0 + s, b0 + s, a0 + s1 });
                    tris.AddRange(new[] { a0 + s1, b0 + s, b0 + s1 });
                }
            }
            return BuildFlat(name, verts, tris, Up);
        }

        // ------------------------------------------------------------------ Senderos

        /// <summary>Cinta plana que sigue una curva Catmull-Rom por los puntos de control (en XZ).</summary>
        public static Mesh Ribbon(string name, IList<Vector3> controlPoints, float width, int samplesPerSegment)
        {
            List<Vector3> pts = SampleCatmullRom(controlPoints, samplesPerSegment);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 prev = pts[Mathf.Max(0, i - 1)], next = pts[Mathf.Min(pts.Count - 1, i + 1)];
                Vector3 tangent = (next - prev); tangent.y = 0f; tangent.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, tangent) * (width * 0.5f);
                verts.Add(pts[i] - side);
                verts.Add(pts[i] + side);
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int a = i * 2;
                tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }
            return BuildFlat(name, verts, tris, Up);
        }

        public static List<Vector3> SampleCatmullRom(IList<Vector3> p, int samplesPerSegment)
        {
            var result = new List<Vector3>();
            if (p.Count < 2) { result.AddRange(p); return result; }
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector3 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(p.Count - 1, i + 2)];
                for (int s = 0; s < samplesPerSegment; s++)
                {
                    float t = (float)s / samplesPerSegment;
                    float t2 = t * t, t3 = t2 * t;
                    result.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                                       + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            result.Add(p[p.Count - 1]);
            return result;
        }

        // ------------------------------------------------------------------ Toro (aro guía)

        /// <summary>Aro en el plano XY (mira hacia el paciente si el objeto mira en +Z).</summary>
        public static Mesh Torus(string name, int majorSegments, int minorSegments, float majorRadius, float minorRadius)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < majorSegments; i++)
            {
                float a = i * Mathf.PI * 2f / majorSegments;
                Vector3 center = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * majorRadius;
                Vector3 radial = center.normalized;
                for (int j = 0; j < minorSegments; j++)
                {
                    float b = j * Mathf.PI * 2f / minorSegments;
                    verts.Add(center + (radial * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b)) * minorRadius);
                }
            }
            for (int i = 0; i < majorSegments; i++)
            {
                int i1 = (i + 1) % majorSegments;
                for (int j = 0; j < minorSegments; j++)
                {
                    int j1 = (j + 1) % minorSegments;
                    int a = i * minorSegments + j, b = i1 * minorSegments + j;
                    int c = i1 * minorSegments + j1, d = i * minorSegments + j1;
                    tris.AddRange(new[] { a, b, c, a, c, d });
                }
            }
            return BuildFlat(name, verts, tris, (centroid, n) =>
            {
                Vector3 flat = new Vector3(centroid.x, centroid.y, 0f);
                Vector3 ring = flat.sqrMagnitude > 1e-6f ? flat.normalized * majorRadius : Vector3.right * majorRadius;
                return centroid - ring;
            });
        }

        // ------------------------------------------------------------------ Pétalo y tejado

        /// <summary>Pétalo en forma de cometa, doble cara, que crece en +Y con una leve curvatura en +Z.</summary>
        public static Mesh Petal(string name, float length, float width, float cup)
        {
            var verts = new List<Vector3>
            {
                new Vector3(0f, 0f, 0f),                         // 0 base
                new Vector3(-width * 0.5f, length * 0.42f, cup), // 1 izquierda
                new Vector3(0f, length * 0.48f, cup * 1.6f),     // 2 centro
                new Vector3(width * 0.5f, length * 0.42f, cup),  // 3 derecha
                new Vector3(0f, length, cup * 0.6f)              // 4 punta
            };
            var front = new[] { 0, 1, 2, 0, 2, 3, 1, 4, 2, 2, 4, 3 };
            var tris = new List<int>(front);
            for (int i = 0; i < front.Length; i += 3) tris.AddRange(new[] { front[i], front[i + 2], front[i + 1] });
            return BuildFlat(name, verts, tris, null);
        }

        /// <summary>Prisma triangular para tejados a dos aguas: base 1×1 en XZ, cumbrera a lo largo de X.</summary>
        public static Mesh GableRoof(string name)
        {
            var verts = new List<Vector3>
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f)
            };
            var tris = new List<int>
            {
                0, 1, 5, 0, 5, 4,   // vertiente -Z
                3, 4, 5, 3, 5, 2,   // vertiente +Z
                0, 4, 3,            // hastial -X
                1, 2, 5,            // hastial +X
                0, 3, 2, 0, 2, 1    // base
            };
            var center = new Vector3(0f, 0.33f, 0f);
            return BuildFlat(name, verts, tris, (c, n) => c - center);
        }
    }
}
