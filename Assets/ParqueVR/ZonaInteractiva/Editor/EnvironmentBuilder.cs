using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.EditorTools
{
    /// <summary>
    /// F1: arma el parque alrededor del paciente con la línea visual de la zona segura.
    /// Usa los modelos de «Trees, Flowers» y «Playground Low Poly» sin modificar sus prefabs:
    /// copia sus atlas de color, los repinta con la paleta y les asigna materiales propios.
    /// </summary>
    public static class EnvironmentBuilder
    {
        const string ArtFolder = "Assets/ParqueVR/ZonaInteractiva/Art";
        const string TreesAtlas = "Assets/Trees,Flowers/Textures/colour pallette PNG.png";
        const string PlaygroundAtlas = "Assets/Playground Low Poly/Textures/T_Generic_colors.psd";
        const string Trees = "Assets/Trees,Flowers/Prefabs/";
        const string Playground = "Assets/Playground Low Poly/Prefabs/";

        static Material treesMaterial, playgroundMaterial;
        static string treesAtlasGuid, playgroundAtlasGuid;

        public static void Build(Transform root, Func<string, Color, Material> matte)
        {
            treesMaterial = AtlasMaterial("ZI_TreesFlowers", TreesAtlas, "ZI_TreesFlowers_Atlas.png");
            playgroundMaterial = AtlasMaterial("ZI_Playground", PlaygroundAtlas, "ZI_Playground_Atlas.png");
            treesAtlasGuid = AssetDatabase.AssetPathToGUID(TreesAtlas);
            playgroundAtlasGuid = AssetDatabase.AssetPathToGUID(PlaygroundAtlas);

            var rng = new System.Random(7); // semilla fija: la escena se regenera igual
            var nearby = Group(root, "Nearby");
            var midground = Group(root, "Playground");
            var background = Group(root, "Trees");

            // Zona cercana despejada (1,5 m): ahí van flores, canastos y estímulos (F4, F7).
            // Árbol cercano, a la izquierda y un poco atrás, con la copa sobre el paciente: ahí se posa el pájaro (F7).
            Place(Trees + "Tree_1.prefab", nearby, new Vector3(-3.4f, 0f, 0.6f), 200f, 6f).name = "Tree_Near";

            // Flores decorativas en arco a los lados, fuera de la zona de trabajo.
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Lerp(-150f, 150f, i / 11f) * Mathf.Deg2Rad;
                if (Mathf.Abs(a) < 35f * Mathf.Deg2Rad) continue; // deja libre el frente
                float r = 2.8f + (float)rng.NextDouble() * 1.2f;
                Place(Trees + $"Flower_{1 + rng.Next(11)}.prefab", nearby,
                    new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r), rng.Next(360), 0.45f);
            }

            // Mata de pasto alrededor.
            for (int i = 0; i < 40; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 2f + (float)rng.NextDouble() * 9f;
                Place(Playground + $"SM_Grass_0{1 + rng.Next(3)}.prefab", nearby,
                    new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r), rng.Next(360), 0.35f);
            }

            // Juegos y bancas a media distancia (8 a 20 m), sobre todo al frente y a la derecha.
            Place(Playground + "SM_Bench_01.prefab", midground, new Vector3(-6f, 0f, 9f), 160f, 0f);
            Place(Playground + "SM_Bench_02.prefab", midground, new Vector3(7f, 0f, 8.5f), 200f, 0f);
            Place(Playground + "SM_Swings_01.prefab", midground, new Vector3(10f, 0f, 15f), 215f, 0f);
            Place(Playground + "SM_Playground_02.prefab", midground, new Vector3(-3f, 0f, 17f), 180f, 0f);
            Place(Playground + "SM_Sandbox_01.prefab", midground, new Vector3(4f, 0f, 13f), 190f, 0f);
            Place(Playground + "SM_Lamp_01.prefab", midground, new Vector3(-8.5f, 0f, 6f), 0f, 0f);
            Place(Playground + "SM_Lamp_01.prefab", midground, new Vector3(9f, 0f, 5.5f), 0f, 0f);
            Place(Playground + "SM_Trash_01.prefab", midground, new Vector3(-7f, 0f, 8f), 30f, 0f);

            // Árboles de fondo (18 a 38 m), en anillo, con más densidad a los lados.
            for (int i = 0; i < 46; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 18f + (float)rng.NextDouble() * 20f;
                Place(Trees + $"Tree_{1 + rng.Next(34)}.prefab", background,
                    new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r), rng.Next(360), 5f + (float)rng.NextDouble() * 4f);
            }
        }

        static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <param name="height">Altura final en metros; 0 deja la escala original del modelo.</param>
        static GameObject Place(string prefabPath, Transform parent, Vector3 position, float yaw, float height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) throw new Exception($"No se encontró {prefabPath}");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            if (height > 0f)
            {
                Bounds b = WorldBounds(go);
                if (b.size.y > 1e-3f) go.transform.localScale *= height / b.size.y;
            }
            // Apoya el modelo en el suelo.
            Bounds grounded = WorldBounds(go);
            go.transform.position += Vector3.up * (position.y - grounded.min.y);

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Replace(mats[i]);
                r.sharedMaterials = mats;
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static Material Replace(Material m)
        {
            if (m == null) return m;
            string guid = m.mainTexture != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m.mainTexture)) : "";
            if (guid == treesAtlasGuid) return treesMaterial;
            if (guid == playgroundAtlasGuid) return playgroundMaterial;
            // Materiales de color plano de los paquetes: se recolorea su color base.
            string path = $"{ArtFolder}/Materials/ZI_{Sanitize(m.name)}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var copy = MatteLit($"ZI_{Sanitize(m.name)}");
            copy.SetColor("_BaseColor", ParkPalette.Remap(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color));
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        static string Sanitize(string name) => string.Join("_", name.Split(Path.GetInvalidFileNameChars())).Replace(' ', '_');

        static Bounds WorldBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static Material AtlasMaterial(string name, string atlasPath, string outName)
        {
            string texPath = $"{ArtFolder}/Textures/{outName}";
            RecolorAtlas(atlasPath, texPath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            string matPath = $"{ArtFolder}/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = MatteLit(name);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material MatteLit(string name)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            return m;
        }

        /// <summary>
        /// Copia el atlas del paquete (sin tocar el original ni su importación) y lleva cada color a
        /// la paleta del parque. Los rojos y naranjos intensos desaparecen en el proceso.
        /// </summary>
        public static void RecolorAtlas(string sourcePath, string outPath)
        {
            var source = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
            if (source == null) throw new Exception($"No se encontró el atlas {sourcePath}");

            // Lectura vía RenderTexture: no exige marcar el original como legible.
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            var pixels = tex.GetPixels32();
            var cache = new Dictionary<int, Color32>();
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                int key = (p.r << 16) | (p.g << 8) | p.b;
                if (!cache.TryGetValue(key, out var mapped))
                {
                    mapped = (Color32)ParkPalette.Remap(p);
                    cache[key] = mapped;
                }
                pixels[i] = new Color32(mapped.r, mapped.g, mapped.b, p.a);
            }
            tex.SetPixels32(pixels);
            tex.Apply();

            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);

            // Colores planos por zona: sin mipmaps ni compresión que mezclen cuadros vecinos.
            var importer = (TextureImporter)AssetImporter.GetAtPath(outPath);
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
    }
}
