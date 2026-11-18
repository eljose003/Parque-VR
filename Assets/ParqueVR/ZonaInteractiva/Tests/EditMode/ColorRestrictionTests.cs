using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>
    /// F1: revisión automática de la restricción de color del diseño (#7): sin rojos ni naranjos
    /// intensos en los atlas y materiales propios de la zona interactiva.
    /// </summary>
    public class ColorRestrictionTests
    {
        const string ArtFolder = "Assets/ParqueVR/ZonaInteractiva/Art";

        static bool IsIntenseRedOrOrange(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            float deg = h * 360f;
            return (deg < 40f || deg > 335f) && s > 0.45f && v > 0.4f;
        }

        [Test]
        public void RecoloredAtlasesHaveNoIntenseRedOrOrange()
        {
            var files = Directory.GetFiles($"{ArtFolder}/Textures", "*.png");
            Assert.IsNotEmpty(files, "No hay atlas repintados: construye la escena primero.");
            foreach (var file in files)
            {
                var tex = new Texture2D(2, 2);
                tex.LoadImage(File.ReadAllBytes(file));
                var seen = new HashSet<Color32>();
                foreach (var p in tex.GetPixels32())
                {
                    if (p.a < 10 || !seen.Add(p)) continue;
                    Assert.IsFalse(IsIntenseRedOrOrange(p), $"{Path.GetFileName(file)} tiene un rojo o naranjo intenso: {p}");
                }
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void OwnMaterialsHaveNoIntenseRedOrOrange()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { $"{ArtFolder}/Materials" }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!mat.HasProperty("_BaseColor")) continue;
                Assert.IsFalse(IsIntenseRedOrOrange(mat.GetColor("_BaseColor")), $"{mat.name} es rojo o naranjo intenso.");
            }
        }
    }
}
