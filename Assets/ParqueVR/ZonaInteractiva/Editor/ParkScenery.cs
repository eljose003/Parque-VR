using System;
using System.IO;
using SafeZone.Procedural;
using UnityEditor;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.EditorTools
{
    /// <summary>
    /// Fondo del parque con la misma receta de la zona segura: árboles de copa redonda y coníferas
    /// low-poly, arbustos, casas del barrio, cerros en el horizonte y nubes. Reutiliza el generador
    /// de formas de la zona segura (sin modificarlo) y guarda las mallas como assets propios, con la
    /// paleta del parque. Un solo estilo de árbol para todo el parque.
    /// </summary>
    public static class ParkScenery
    {
        const string MeshFolder = "Assets/ParqueVR/ZonaInteractiva/Art/Meshes";

        static System.Random rng;
        static Func<string, Color, Material> matte;
        static Material[] canopies, bushes;
        static Material trunk, conifer;

        public static void Build(Transform root, Func<string, Color, Material> matteMaterial, int seed = 21)
        {
            rng = new System.Random(seed);
            matte = matteMaterial;
            Directory.CreateDirectory(MeshFolder);
            trunk = matte("ZI_Trunk", ParkPalette.Trunk);
            conifer = matte("ZI_Conifer", ParkPalette.Conifer);
            canopies = new[] { matte("ZI_Canopy_Sage", ParkPalette.Sage), matte("ZI_Canopy_Olive", ParkPalette.Olive),
                               matte("ZI_Canopy_Mint", ParkPalette.Mint), matte("ZI_Canopy_Deep", ParkPalette.GrassDeep) };
            bushes = new[] { matte("ZI_Bush_Sage", ParkPalette.Sage), matte("ZI_Bush_Mint", ParkPalette.Hex(0x99C7A3)),
                             matte("ZI_Bush_Deep", ParkPalette.GrassDeep), matte("ZI_Bush_Olive", ParkPalette.Hex(0x99AB80)) };
        }

        // ------------------------------------------------------------------ árboles

        /// <summary>Árbol de copa redonda: tronco cónico, dos ramas y 3 o 4 esferas irregulares de hojas.</summary>
        public static GameObject Broadleaf(string name, Transform parent, Vector3 pos, float height, float canopy)
        {
            var t = Node(name, parent, pos, R(0f, 360f));
            float tr = 0.12f + height * 0.035f;
            Part("Trunk", t, M("Trunk_Taper", () => LowPolyMeshFactory.Cylinder("Trunk_Taper", 6, 0.5f, 0.32f, 1f, false, true)),
                trunk, Vector3.zero, Quaternion.identity, new Vector3(tr * 2f, height + canopy * 0.3f, tr * 2f));
            Pole("Branch_A", t, new Vector3(0f, height * 0.6f, 0f), new Vector3(canopy * 0.45f, height + 0.3f, 0.2f), tr * 0.45f);
            Pole("Branch_B", t, new Vector3(0f, height * 0.7f, 0f), new Vector3(-canopy * 0.4f, height + 0.4f, -0.3f), tr * 0.4f);

            var crown = Node("Canopy", t, new Vector3(0f, height, 0f));
            int variant = rng.Next(5);
            Mesh blob = M("Canopy_v" + variant, () => LowPolyMeshFactory.Icosphere("Canopy_v" + variant, 1, 1f, 0.16f, 100 + variant, Vector3.one));
            Material main = Pick(canopies);
            Part("Leaves_Main", crown, blob, main, new Vector3(0f, canopy * 0.55f, 0f), Quaternion.Euler(0f, R(0f, 360f), 0f),
                new Vector3(canopy, canopy * 0.82f, canopy));
            int extras = 2 + rng.Next(2);
            for (int i = 0; i < extras; i++)
            {
                float a = i * Mathf.PI * 2f / extras + R(-0.4f, 0.4f);
                float s = canopy * R(0.55f, 0.72f);
                Part("Leaves_" + i, crown, blob, rng.NextDouble() < 0.6 ? main : Pick(canopies),
                    new Vector3(Mathf.Cos(a) * canopy * 0.62f, canopy * R(0.25f, 0.5f), Mathf.Sin(a) * canopy * 0.62f),
                    Quaternion.Euler(R(0f, 360f), R(0f, 360f), 0f), new Vector3(s, s * 0.85f, s));
            }
            return t.gameObject;
        }

        /// <summary>Conífera: tronco corto y tres conos.</summary>
        public static GameObject Conifer(string name, Transform parent, Vector3 pos, float height)
        {
            var t = Node(name, parent, pos, R(0f, 360f));
            Pole("Trunk", t, Vector3.zero, new Vector3(0f, height * 0.3f, 0f), 0.14f);
            Mesh cone = M("Cone_7", () => LowPolyMeshFactory.Cylinder("Cone_7", 7, 1f, 0f, 1f, true, false));
            float w = height * 0.32f;
            for (int i = 0; i < 3; i++)
                Part("Tier_" + i, t, cone, conifer, new Vector3(0f, height * (0.22f + i * 0.22f), 0f), Quaternion.Euler(0f, i * 25f, 0f),
                    new Vector3(w * (1f - i * 0.25f), height * 0.42f, w * (1f - i * 0.25f)));
            return t.gameObject;
        }

        /// <summary>Árboles en anillo de 10 a 36 m, dejando una ventana despejada al frente.</summary>
        public static void Trees(Transform parent, int count)
        {
            int placed = 0;
            for (int attempt = 0; attempt < 4000 && placed < count; attempt++)
            {
                Vector2 p = Ring(10f, 36f);
                float front = Mathf.Abs(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg);
                if (front < 26f && p.magnitude < 16f) continue; // ventana despejada al frente
                if (TooClose(parent, p, 2.6f)) continue;
                var pos = new Vector3(p.x, 0f, p.y);
                if (rng.NextDouble() < 0.22) Conifer("Tree_Conifer_" + placed, parent, pos, R(4f, 7f));
                else Broadleaf("Tree_" + placed, parent, pos, R(3.4f, 5.6f), R(2f, 3.1f));
                placed++;
            }
        }

        // ------------------------------------------------------------------ arbustos

        public static void Bushes(Transform parent, int count)
        {
            int placed = 0;
            for (int attempt = 0; attempt < 3000 && placed < count; attempt++)
            {
                Vector2 p = Ring(4f, 22f);
                if (Mathf.Abs(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg) < 20f && p.magnitude < 9f) continue;
                if (TooClose(parent, p, 1.6f)) continue;
                float size = R(0.6f, 1.3f);
                var b = Node("Bush_" + placed, parent, new Vector3(p.x, 0f, p.y), R(0f, 360f));
                int variant = rng.Next(4);
                Mesh m = M("Bush_v" + variant, () => LowPolyMeshFactory.Icosphere("Bush_v" + variant, 1, 1f, 0.2f, 200 + variant, new Vector3(1f, 0.75f, 1f)));
                Part("Bush_Main", b, m, Pick(bushes), new Vector3(0f, size * 0.55f, 0f), Quaternion.identity, Vector3.one * size);
                Part("Bush_Side", b, m, Pick(bushes), new Vector3(size * 0.7f, size * 0.38f, size * 0.2f),
                    Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * size * 0.7f);
                placed++;
            }
        }

        // ------------------------------------------------------------------ barrio, cerros y nubes

        /// <summary>
        /// Unas pocas casas bajas del barrio, lejos (58 a 66 m) y nunca al frente del paciente: se
        /// asoman entre los árboles sin quitarle protagonismo al parque. Sin edificios altos.
        /// </summary>
        public static void Neighborhood(Transform parent, int count = 5, float avoidFrontDegrees = 60f)
        {
            Material[] walls = { matte("ZI_Wall_Cream", ParkPalette.Cream), matte("ZI_Wall_Sand", ParkPalette.PlazaSand),
                                 matte("ZI_Wall_Sky", ParkPalette.WallSky), matte("ZI_Wall_Mint", ParkPalette.Hex(0xD1E6D6)),
                                 matte("ZI_Wall_Lilac", ParkPalette.Hex(0xE0D6E6)) };
            Material[] roofs = { matte("ZI_Roof_SageGray", ParkPalette.RoofSageGray), matte("ZI_Roof_LilacGray", ParkPalette.RoofLilacGray) };
            Material glass = matte("ZI_Window", ParkPalette.Window), door = matte("ZI_Door", ParkPalette.Hex(0xB49574));
            Mesh gable = M("GableRoof", () => LowPolyMeshFactory.GableRoof("GableRoof"));

            for (int i = 0; i < count; i++)
            {
                // Reparte las casas en el arco que queda fuera del frente (de ±avoidFrontDegrees hacia atrás).
                float span = 360f - 2f * avoidFrontDegrees;
                float a = (avoidFrontDegrees + (i + 0.5f + R(-0.2f, 0.2f)) * span / count) * Mathf.Deg2Rad;
                float r = R(58f, 66f);
                var pos = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                var h = Node("House_" + i, parent, pos, Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg);
                const bool block = false; // solo casas bajas: es un parque, no una ciudad
                float w = R(6f, 9f), d = R(6f, 8f), ht = block ? R(8f, 10f) : R(3.6f, 5.2f);
                Box("Walls", h, Pick(walls), new Vector3(0f, ht * 0.5f, 0f), new Vector3(w, ht, d));
                if (block) Box("FlatRoof", h, Pick(roofs), new Vector3(0f, ht + 0.15f, 0f), new Vector3(w + 0.3f, 0.3f, d + 0.3f));
                else Part("Roof", h, gable, Pick(roofs), new Vector3(0f, ht, 0f), Quaternion.identity, new Vector3(w + 0.6f, R(1.6f, 2.4f), d + 0.6f));
                int floors = block ? 3 : 1, cols = Mathf.Max(2, Mathf.FloorToInt(w / 2.4f));
                for (int f = 0; f < floors; f++)
                    for (int c = 0; c < cols; c++)
                    {
                        if (f == 0 && c == cols / 2) continue;
                        Box($"Window_{f}_{c}", h, glass, new Vector3(-w * 0.5f + (c + 0.5f) * w / cols, 1.6f + f * 2.8f, d * 0.5f + 0.02f), new Vector3(0.9f, 1f, 0.06f));
                    }
                Box("Door", h, door, new Vector3((cols / 2 + 0.5f) * w / cols - w * 0.5f, 1f, d * 0.5f + 0.02f), new Vector3(1f, 2f, 0.06f));
            }
        }

        /// <summary>Cerros suaves en el horizonte (92 a 110 m) y nubes altas que se desplazan muy lento.</summary>
        public static void Horizon(Transform parent)
        {
            Material[] hm = { matte("ZI_Hill_Sage", ParkPalette.Hex(0xA3BBA2)), matte("ZI_Hill_Olive", ParkPalette.Hex(0x99AB80)), matte("ZI_Hill_Mint", ParkPalette.Hex(0xA3C8A8)) };
            Mesh hill = M("Hill_Ico", () => LowPolyMeshFactory.Icosphere("Hill_Ico", 1, 1f, 0.1f, 77, Vector3.one));
            for (int i = 0; i < 14; i++)
            {
                float a = (i + R(-0.3f, 0.3f)) * Mathf.PI * 2f / 14;
                float r = R(92f, 110f);
                Part("Hill_" + i, parent, hill, Pick(hm), new Vector3(Mathf.Sin(a) * r, -2f, Mathf.Cos(a) * r),
                    Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(R(20f, 32f), R(7f, 13f), R(14f, 22f)));
            }

            Material cloud = matte("ZI_Cloud", ParkPalette.Hex(0xFCFAF2));
            Mesh cm = M("Cloud_Ico", () => LowPolyMeshFactory.Icosphere("Cloud_Ico", 1, 1f, 0.12f, 55, new Vector3(1f, 0.55f, 1f)));
            for (int i = 0; i < 8; i++)
            {
                float a = R(-100f, 100f) * Mathf.Deg2Rad;
                float r = R(75f, 115f);
                var c = Node("Cloud_" + i, parent, new Vector3(Mathf.Sin(a) * r, R(34f, 48f), Mathf.Cos(a) * r), 0f);
                c.gameObject.AddComponent<Scenery.SlowDrift>().speed = R(0.15f, 0.3f);
                int n = 3 + rng.Next(3);
                for (int k = 0; k < n; k++)
                {
                    float s = R(4f, 8f);
                    Part("Puff_" + k, c, cm, cloud, new Vector3(k * s * 0.9f - n * s * 0.4f, R(-0.5f, 1.5f), R(-2f, 2f)),
                        Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * s);
                }
            }
        }

        // ------------------------------------------------------------------ utilidades

        static Mesh M(string name, Func<Mesh> make)
        {
            string path = $"{MeshFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            mesh = make();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Transform Node(string name, Transform parent, Vector3 localPos, float yaw = 0f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        static void Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var t = Node(name, parent, pos, 0f);
            t.localRotation = rot;
            t.localScale = scale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void Box(string name, Transform parent, Material mat, Vector3 pos, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void Pole(string name, Transform parent, Vector3 from, Vector3 to, float radius)
        {
            Mesh m = M("Pole_6", () => LowPolyMeshFactory.Cylinder("Pole_6", 6, 1f, 1f, 1f, false, false));
            Vector3 d = to - from;
            Part(name, parent, m, trunk, from, Quaternion.FromToRotation(Vector3.up, d), new Vector3(radius * 2f, d.magnitude, radius * 2f));
        }

        static bool TooClose(Transform parent, Vector2 p, float spacing)
        {
            foreach (Transform c in parent)
                if (Vector2.Distance(new Vector2(c.position.x, c.position.z), p) < spacing) return true;
            return false;
        }

        static Vector2 Ring(float min, float max)
        {
            float a = R(0f, Mathf.PI * 2f), r = Mathf.Sqrt(R(min * min, max * max));
            return new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r);
        }

        static float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        static T Pick<T>(T[] items) => items[rng.Next(items.Length)];
    }
}
