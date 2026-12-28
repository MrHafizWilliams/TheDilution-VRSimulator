using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TheDilution.Editor
{
    /// <summary>
    /// Creates and caches:
    /// 1. Crisp static TextMeshPro SDF font assets (Inter SemiBold & Roboto Mono Bold)
    ///    following optimize-text-mesh-pro best practices (90pt sampling, 9px padding = 10% ratio,
    ///    scale = 1.0, 1024x1024 atlas, pre-baked ASCII + clinical symbols, Static population).
    /// 2. Bounded worldspace TextMeshPro labels that ALWAYS stay cleanly inside their box/border.
    /// 3. Full URP Lit PBR materials wired with Albedo + Normal + Metallic/Smoothness + AO maps.
    /// 4. Procedural Medical Campus Daylight Skybox material.
    /// </summary>
    public static class TheDilutionFontAndMaterialFactory
    {
        private const string FontsFolder = "Assets/TheDilution/Fonts";
        private const string PbrFolder = "Assets/TheDilution/Textures/PBR";
        private const string MaterialsFolder = "Assets/TheDilution/Materials";

        private const string InterTtfPath = FontsFolder + "/Inter-SemiBold.ttf";
        private const string MonoTtfPath = FontsFolder + "/RobotoMono-Bold.ttf";
        private const string InterSdfAssetPath = FontsFolder + "/Inter_ClinicalUI_SDF.asset";
        private const string MonoSdfAssetPath = FontsFolder + "/RobotoMono_Clinical_SDF.asset";
        private const string SkyboxMatPath = MaterialsFolder + "/HospitalDaylight_Skybox.mat";

        // Full printable ASCII (32..126) + clinical/VR symbols used across every sign, readout, and console
        private const string PrebakeGlyphSet =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "\u2022\u00B0\u00B1\u00B5\u2013\u2014\u25C4\u2192\u2190\u2194\u00D7\u2713\u00B3\u00B2";

        private static TMP_FontAsset _cachedInterFont;
        private static TMP_FontAsset _cachedMonoFont;

        public static void EnsureTmpEssentialsAndFonts()
        {
            // Import TMP Essential Resources silently once if missing (prevents null TMP_Settings exceptions)
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                try
                {
                    TMP_PackageResourceImporter.ImportResources(importEssentials: true, importExamples: false, interactive: false);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[TheDilution TMP] Could not auto-import TMP Essentials: " + ex.Message);
                }
            }

            _cachedInterFont = GetOrCreateStaticSdfFont(InterTtfPath, InterSdfAssetPath);
            _cachedMonoFont = GetOrCreateStaticSdfFont(MonoTtfPath, MonoSdfAssetPath);
        }

        public static TMP_FontAsset GetClinicalUiFont()
        {
            if (_cachedInterFont == null) EnsureTmpEssentialsAndFonts();
            return _cachedInterFont ?? TMP_Settings.defaultFontAsset;
        }

        public static TMP_FontAsset GetClinicalMonoFont()
        {
            if (_cachedMonoFont == null) EnsureTmpEssentialsAndFonts();
            return _cachedMonoFont ?? GetClinicalUiFont();
        }

        private static TMP_FontAsset GetOrCreateStaticSdfFont(string ttfAssetPath, string sdfAssetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfAssetPath);
            if (existing != null && existing.atlasTexture != null && existing.material != null &&
                existing.characterTable != null && existing.characterTable.Count >= 80)
            {
                return existing;
            }

            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfAssetPath);
            if (sourceFont == null)
            {
                AssetDatabase.ImportAsset(ttfAssetPath, ImportAssetOptions.ForceSynchronousImport);
                sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfAssetPath);
            }
            if (sourceFont == null)
            {
                Debug.LogWarning($"[TheDilution TMP] Source TTF not found at {ttfAssetPath}; falling back to default TMP font.");
                return TMP_Settings.defaultFontAsset;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(sdfAssetPath);
            }

            // Per optimize-text-mesh-pro: Latin sampling 90, padding 9 (10% ratio), 1024x1024 SDFAA, Scale = 1.0
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 90,
                atlasPadding: 9,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 1024,
                atlasHeight: 1024,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: false);

            if (fontAsset == null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            fontAsset.name = Path.GetFileNameWithoutExtension(sdfAssetPath);
            var fi = fontAsset.faceInfo;
            fi.scale = 1.0f;
            fontAsset.faceInfo = fi;

            // Pre-bake every ASCII & clinical glyph cleanly into the static atlas
            fontAsset.TryAddCharacters(PrebakeGlyphSet, includeFontFeatures: false);

            // Switch to Static after pre-baking so Quest/VR incurs zero runtime dynamic atlas rebuilds
            if (fontAsset.characterTable != null && fontAsset.characterTable.Count >= 80)
            {
                fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
                var so = new SerializedObject(fontAsset);
                var prop = so.FindProperty("m_ClearDynamicDataOnBuild");
                if (prop != null)
                {
                    prop.boolValue = false;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            AssetDatabase.CreateAsset(fontAsset, sdfAssetPath);

            // Persist generated atlas texture and SDF material as sub-assets inside the .asset file
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        /// <summary>
        /// Creates a razor-sharp worldspace TextMeshPro label constrained strictly inside boxSizeMeters
        /// with explicit inner padding margins and overflow clamping so text NEVER spills outside a box/border.
        /// Note: enableAutoSize should ONLY be true on static fixed labels (buttons/headers), never on live-updating counters.
        /// </summary>
        public static TextMeshPro CreateBoundedWorldTMP(
            Transform parent,
            string name,
            string text,
            Vector3 localPos,
            Quaternion localRot,
            Vector2 boxSizeMeters,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            bool useMono = false,
            bool bold = false,
            bool wordWrap = true,
            bool enableAutoSize = false,
            float autoSizeMin = 0.08f,
            float padX = 0.012f,
            float padY = 0.006f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = Vector3.one;

            var tmp = go.AddComponent<TextMeshPro>();
            var rt = tmp.rectTransform;
            rt.sizeDelta = new Vector2(Mathf.Max(0.02f, boxSizeMeters.x), Mathf.Max(0.01f, boxSizeMeters.y));

            TMP_FontAsset fontAsset = useMono ? GetClinicalMonoFont() : GetClinicalUiFont();
            if (fontAsset != null)
            {
                tmp.font = fontAsset;
                if (fontAsset.material != null)
                {
                    tmp.fontSharedMaterial = fontAsset.material;
                }
            }

            tmp.text = text ?? string.Empty;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.textWrappingMode = wordWrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.margin = new Vector4(
                Mathf.Min(padX, boxSizeMeters.x * 0.16f),
                Mathf.Min(padY, boxSizeMeters.y * 0.16f),
                Mathf.Min(padX, boxSizeMeters.x * 0.16f),
                Mathf.Min(padY, boxSizeMeters.y * 0.16f));

            if (enableAutoSize)
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = Mathf.Min(autoSizeMin, fontSize * 0.85f);
                tmp.fontSizeMax = fontSize;
            }
            else
            {
                tmp.enableAutoSizing = false;
            }

            tmp.extraPadding = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        /// <summary>
        /// Creates or updates a full URP Lit PBR material wired with seamless Albedo, Tangent Normal,
        /// Metallic/Smoothness packed map (R=Metallic, A=Smoothness), and Ambient Occlusion map.
        /// </summary>
        public static Material GetOrCreateFullPbrMaterial(
            string matName,
            string pbrPrefix,
            Color tint,
            Vector2 tiling,
            float bumpScale = 1.0f,
            float smoothnessScale = 1.0f,
            float occlusionStrength = 0.75f,
            float fallbackMetallic = 0.04f,
            float fallbackSmoothness = 0.55f)
        {
            var mat = TheDilutionSceneBuilder.GetOrCreateMaterial(matName, tint, fallbackMetallic, fallbackSmoothness);

            string albPath = $"{PbrFolder}/{pbrPrefix}_albedo.png";
            string nrmPath = $"{PbrFolder}/{pbrPrefix}_normal.png";
            string mgPath  = $"{PbrFolder}/{pbrPrefix}_metallicgloss.png";
            string aoPath  = $"{PbrFolder}/{pbrPrefix}_ao.png";

            Texture2D alb = LoadTextureEnsureImported(albPath);
            Texture2D nrm = LoadTextureEnsureImported(nrmPath);
            Texture2D mg  = LoadTextureEnsureImported(mgPath);
            Texture2D ao  = LoadTextureEnsureImported(aoPath);

            if (alb != null)
            {
                mat.SetTexture("_BaseMap", alb);
                mat.SetTexture("_MainTex", alb);
                mat.SetTextureScale("_BaseMap", tiling);
                mat.SetTextureScale("_MainTex", tiling);
            }

            if (nrm != null)
            {
                mat.SetTexture("_BumpMap", nrm);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (mg != null)
            {
                mat.SetTexture("_MetallicGlossMap", mg);
                mat.SetFloat("_Metallic", 1.0f);
                mat.SetFloat("_Smoothness", Mathf.Clamp01(smoothnessScale));
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (ao != null)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", Mathf.Clamp01(occlusionStrength));
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material GetOrCreateMedicalDaylightSkybox()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null) return mat;

            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, SkyboxMatPath);
            }

            mat.shader = skyShader;
            mat.SetFloat("_SunDisk", 2f); // High-quality sun disk
            mat.SetFloat("_SunSize", 0.035f);
            mat.SetFloat("_SunSizeConvergence", 6f);
            mat.SetFloat("_AtmosphereThickness", 0.85f);
            mat.SetColor("_SkyTint", new Color(0.46f, 0.68f, 0.88f, 1f));
            mat.SetColor("_GroundColor", new Color(0.76f, 0.82f, 0.86f, 1f));
            mat.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D LoadTextureEnsureImported(string assetPath)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null && File.Exists(assetPath))
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            }
            return tex;
        }
    }
}
