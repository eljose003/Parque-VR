using UnityEngine;

namespace ParqueVR.ZonaInteractiva.EditorTools
{
    /// <summary>
    /// Paleta de la zona segura (plan, sección 1), copiada para que la zona interactiva tenga la
    /// misma línea visual sin depender de sus archivos. Una sola fuente para materiales y atlas.
    /// </summary>
    public static class ParkPalette
    {
        public static readonly Color Grass = Hex(0x99BA85), GrassMint = Hex(0xA0C99E), GrassDeep = Hex(0x7DA173);
        public static readonly Color Sage = Hex(0x9EB594), Mint = Hex(0xA4CAAA), Olive = Hex(0x97A777), Conifer = Hex(0x759980);
        public static readonly Color Trunk = Hex(0x8F7863), Soil = Hex(0x8C7A66), Wood = Hex(0xCCA880), DeckSand = Hex(0xDBC299);
        public static readonly Color PathDirt = Hex(0xCCB894), PlazaSand = Hex(0xDECCA8), PlaySand = Hex(0xE8D9B8);
        public static readonly Color Lavender = Hex(0xBDB0E0), Lilac = Hex(0xD1B5DE), RoofLilacGray = Hex(0x9E96AD), RoofLavender = Hex(0xB8ADDB);
        public static readonly Color Turquoise = Hex(0xA6DFDF), Slide = Hex(0x8CCCCC), Swing = Hex(0x80BDBD), WallSky = Hex(0xCCE0E6), Window = Hex(0xA3BFCC);
        public static readonly Color Cream = Hex(0xF5EDD9), FlowerCenter = Hex(0xF5E09E), Stone = Hex(0xD4CCB8), MetalSage = Hex(0x617870), RoofSageGray = Hex(0x8C9C99);

        public static readonly Color[] Greens = { GrassDeep, Conifer, Olive, Grass, Sage, GrassMint, Mint };
        public static readonly Color[] Browns = { Soil, Trunk, Wood, PathDirt, DeckSand };
        public static readonly Color[] Yellows = { PlaySand, FlowerCenter, Cream };
        public static readonly Color[] Reds = { RoofLilacGray, Lavender, RoofLavender, Lilac };
        public static readonly Color[] Blues = { MetalSage, Swing, Slide, Window, Turquoise, WallSky };
        public static readonly Color[] Neutrals = { MetalSage, RoofSageGray, PathDirt, Stone, PlazaSand, Cream };

        /// <summary>
        /// Lleva un color cualquiera al tono más cercano de la paleta, dentro de su familia
        /// (verdes, cafés, amarillos, azules, neutros). Los rojos y naranjos intensos pasan a
        /// lilas y arenas, porque el diseño los prohíbe.
        /// </summary>
        public static Color Remap(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            float deg = h * 360f;
            Color[] family;
            if (s < 0.15f || v < 0.12f) family = Neutrals;
            else if (deg < 18f || deg >= 300f) family = Reds;                 // rojos y magentas → lilas
            else if (deg < 45f) family = v > 0.75f && s > 0.45f ? Yellows : Browns; // naranjos intensos → arenas
            else if (deg < 55f) family = Yellows;
            else if (deg < 170f) family = Greens;                              // verde-amarillos → verdes
            else if (deg < 260f) family = Blues;
            else family = Reds;                                                // violetas → lavandas
            return NearestByLuminance(family, Luminance(c));
        }

        static Color NearestByLuminance(Color[] family, float lum)
        {
            Color best = family[0];
            float bestDiff = float.MaxValue;
            foreach (var f in family)
            {
                float d = Mathf.Abs(Luminance(f) - lum);
                if (d < bestDiff) { bestDiff = d; best = f; }
            }
            return best;
        }

        static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        public static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
