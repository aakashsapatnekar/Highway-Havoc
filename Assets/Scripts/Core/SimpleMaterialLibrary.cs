using System.Collections.Generic;
using UnityEngine;

namespace HighwayHavoc.Core
{
    /// <summary>
    /// Shared cache of simple flat-colored materials for all procedural
    /// placeholder geometry (road, decorations, and eventually vehicles).
    ///
    /// One material instance per color means Unity can batch every object of
    /// that color — important since the highway is built from many primitives.
    /// Handles both render pipelines (URP Lit / Built-in Standard).
    /// As of Feature 007, ALL procedural visuals (road, hazards, collectibles,
    /// and every vehicle silhouette) share this one cache.
    /// </summary>
    public static class SimpleMaterialLibrary
    {
        private static readonly Dictionary<Color, Material> Cache = new Dictionary<Color, Material>();
        private static Material _template;
        private static bool _templateSearched;

        public static Material Get(Color color)
        {
            if (Cache.TryGetValue(color, out var cached) && cached != null)
                return cached;

            // BUILD-SAFETY (v1.0 fix): Shader.Find only works in the editor —
            // builds STRIP shaders no saved asset references, which turned every
            // runtime material magenta in the shipped .exe. The scene builder
            // authors Assets/Resources/BaseLit.mat; Resources assets are always
            // included in builds together with their shader, so cloning it is
            // guaranteed to render everywhere.
            Material mat;
            var template = LoadTemplate();
            if (template != null)
            {
                mat = new Material(template);
            }
            else
            {
                // Editor-only fallback (e.g. before the builder has run once).
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color); // URP

            Cache[color] = mat;
            return mat;
        }

        private static Material LoadTemplate()
        {
            if (!_templateSearched)
            {
                _templateSearched = true;
                _template = Resources.Load<Material>("BaseLit");
                if (_template == null)
                    Debug.LogWarning("[SimpleMaterialLibrary] Assets/Resources/BaseLit.mat missing — " +
                                     "run Tools > Highway Havoc > Create Project Scenes, or builds render magenta.");
            }
            return _template;
        }
    }
}
