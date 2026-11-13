using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>
    /// Coloured copies of three URP materials kept in Resources, so their shaders ship in builds.
    /// Shared materials are cached per colour; Own() gives a private copy that can be tinted.
    /// </summary>
    public static class Mats
    {
        static Material litBase, solidBase, fadeBase;
        static readonly Dictionary<(int, Color32), Material> Cache = new Dictionary<(int, Color32), Material>();

        static Material LitBase => litBase != null ? litBase : litBase = Load("Materials/Lit", "Universal Render Pipeline/Lit");
        static Material SolidBase => solidBase != null ? solidBase : solidBase = Load("Materials/UnlitSolid", "Universal Render Pipeline/Unlit");
        static Material FadeBase => fadeBase != null ? fadeBase : fadeBase = Load("Materials/UnlitFade", "Universal Render Pipeline/Unlit");

        static Material Load(string path, string fallbackShader)
        {
            var material = Resources.Load<Material>(path);
            if (material != null) return material;
            Debug.LogWarning($"Seat No.7: missing material {path}, using shader {fallbackShader}");
            return new Material(Shader.Find(fallbackShader));
        }

        /// <summary>Matte lit surface, shared.</summary>
        public static Material Lit(Color color) => Shared(0, color);

        /// <summary>Unlit (URP Unlit, which ignores vertex colours), so it glows the same in any light.</summary>
        public static Material Glow(Color color) => Shared(1, color);

        /// <summary>Unlit and see-through, for highlights and glass.</summary>
        public static Material Fade(Color color) => Shared(2, color);

        /// <summary>A private lit material this object can recolour.</summary>
        public static Material Own(Color color) => Make(0, color);

        public static Material OwnFade(Color color) => Make(2, color);

        public static Material OwnGlow(Color color) => Make(1, color);

        static Material Shared(int kind, Color color)
        {
            var key = (kind, (Color32)color);
            if (!Cache.TryGetValue(key, out var material) || material == null)
                Cache[key] = material = Make(kind, color);
            return material;
        }

        static Material Make(int kind, Color color)
        {
            var source = kind == 0 ? LitBase : kind == 1 ? SolidBase : FadeBase;
            var material = new Material(source);
            if (kind == 0)
            {
                material.SetFloat("_Smoothness", 0.18f);
                material.SetFloat("_Metallic", 0f);
            }
            SetColor(material, color);
            return material;
        }

        public static void SetColor(Material material, Color color)
        {
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
        }

        static Material toonBase;
        static bool toonChecked;

        /// <summary>
        /// The cel-shaded character material. Falls back to the lit material if the toon shader
        /// could not be built for this device, so characters never turn pink.
        /// </summary>
        static Material ToonBase
        {
            get
            {
                if (toonChecked) return toonBase;
                toonChecked = true;
                toonBase = Resources.Load<Material>("Materials/Toon");
                if (toonBase == null || toonBase.shader == null || !toonBase.shader.isSupported)
                {
                    var shader = Shader.Find("SeatSeven/Toon");
                    toonBase = shader != null && shader.isSupported ? new Material(shader) : null;
                }
                if (toonBase == null) Debug.LogWarning("Seat No.7: toon shader unavailable, using the lit material.");
                return toonBase;
            }
        }

        public static bool HasToon => ToonBase != null;

        /// <summary>A private toon material. Shade tints the dark side; the outline is a darker cousin of the colour.</summary>
        public static Material Toon(Color color, Color? shade = null, float outline = 0.0032f, float highlight = 0f)
        {
            if (ToonBase == null) return Own(color);
            var material = new Material(ToonBase);
            material.SetColor("_BaseColor", color);
            material.SetColor("_ShadeColor", shade ?? new Color(0.76f, 0.7f, 0.84f));
            material.SetColor("_OutlineColor", OutlineFor(color));
            material.SetFloat("_OutlineWidth", outline);
            material.SetColor("_HighlightColor", new Color(1f, 0.98f, 0.92f, highlight));
            material.SetFloat("_HighlightSize", 0.06f);
            return material;
        }

        /// <summary>Anime-style coloured line: the base colour, much darker and a little more saturated.</summary>
        public static Color OutlineFor(Color color)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            return Color.HSVToRGB(h, Mathf.Clamp01(s * 1.1f + 0.15f), v * 0.32f + 0.06f);
        }

        public static void SetTexture(Material material, Texture texture) => material.SetTexture("_BaseMap", texture);
    }
}
