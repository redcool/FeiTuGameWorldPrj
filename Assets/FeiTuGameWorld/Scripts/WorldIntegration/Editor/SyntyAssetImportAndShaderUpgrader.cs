using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FTGameWorld.Diagnostics;
using UnityEditor;
using UnityEngine;

namespace FeiTuGameWorld.WorldIntegration.Editor
{
    /// <summary>
    /// 本地商业美术包（Synty Polygon）一键导入、安全归档至 ExternalArt（gitignore）与 PowerXXX 高性能 Shader 材质升级工具。
    /// 仅在本地开发机执行，商业资源目录被 .gitignore 严格隔离，绝不推送公开 GitHub。
    /// </summary>
    public static class SyntyAssetImportAndShaderUpgrader
    {
        private const string ModuleName = nameof(SyntyAssetImportAndShaderUpgrader);
        private const string ExternalArtRoot = "Assets/FeiTuGameWorld/ExternalArt";
        private const string FastLitShaderName = "URP/FastLit";
        private const string Pbr1ShaderName = "URP/pbr1";
        private const string FallbackUrpLitShaderName = "Universal Render Pipeline/Lit";

        private static readonly string[] DefaultSyntyPackagePaths =
        {
            @"F:\Assets\Assets\Synty Studios\Polygon\POLYGON - APOCALYPSE PACK.unitypackage",
            @"F:\Assets\Assets\Synty Studios\Polygon\POLYGON - Military Pack v1.01.unitypackage",
            @"F:\Assets\Assets\Synty Studios\ui\INTERFACE - Apocalypse HUD - UI v1.0.1.unitypackage"
        };

        [MenuItem("FeiTuGameWorld/Art Pipeline/1. Import Local Synty Packs & Upgrade to PowerXXX Shaders")]
        public static void ImportAndUpgradeMenu()
        {
            ExecuteImportRelocateUpgradeAndCatalog();
        }

        [MenuItem("FeiTuGameWorld/Art Pipeline/2. Upgrade ExternalArt Materials to PowerXXX Shaders")]
        public static void UpgradeMaterialsOnlyMenu()
        {
            UpgradeAllExternalArtMaterials();
            ExportExternalArtCatalog();
        }

        public static void RelocateUpgradeAndCatalogBatchMode()
        {
            try
            {
                EnsureFolderExists(ExternalArtRoot);
                RelocateKnownSyntyRootFolders();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                UpgradeAllExternalArtMaterials();
                ExportExternalArtCatalog();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                WorldStreamingLogger.LogError(ModuleName, $"批处理归档与升级 Synty 资源失败：{exception}");
                EditorApplication.Exit(1);
            }
        }

        private static void RelocateKnownSyntyRootFolders()
        {
            string[] currentTopLevelFolders = AssetDatabase.GetSubFolders("Assets");
            for (int index = 0; index < currentTopLevelFolders.Length; index++)
            {
                string folderPath = currentTopLevelFolders[index];
                string folderName = Path.GetFileName(folderPath);
                if (!ShouldRelocateToExternalArt(folderName))
                {
                    continue;
                }

                string targetPath = $"{ExternalArtRoot}/{folderName}";
                if (AssetDatabase.IsValidFolder(targetPath))
                {
                    continue;
                }

                string moveError = AssetDatabase.MoveAsset(folderPath, targetPath);
                if (string.IsNullOrEmpty(moveError))
                {
                    WorldStreamingLogger.LogInfo(ModuleName, $"已安全迁移商业资源目录：{folderPath} -> {targetPath}");
                }
                else
                {
                    WorldStreamingLogger.LogWarning(ModuleName, $"迁移目录失败（{folderPath}）：{moveError}");
                }
            }
        }

        public static void ImportAndUpgradeBatchMode()
        {
            try
            {
                ExecuteImportRelocateUpgradeAndCatalog();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                WorldStreamingLogger.LogError(ModuleName, $"批处理导入与升级 Synty 资源失败：{exception}");
                EditorApplication.Exit(1);
            }
        }

        private static void ExecuteImportRelocateUpgradeAndCatalog()
        {
            EnsureFolderExists(ExternalArtRoot);

            HashSet<string> topLevelFoldersBeforeImport = CaptureAssetsTopLevelFolders();

            for (int index = 0; index < DefaultSyntyPackagePaths.Length; index++)
            {
                string packagePath = DefaultSyntyPackagePaths[index];
                if (!File.Exists(packagePath))
                {
                    WorldStreamingLogger.LogWarning(ModuleName, $"本地未找到资源包，已跳过：{packagePath}");
                    continue;
                }

                WorldStreamingLogger.LogInfo(ModuleName, $"开始导入本地资源包：{packagePath}");
                AssetDatabase.ImportPackage(packagePath, interactive: false);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            RelocateNewlyImportedRootFolders(topLevelFoldersBeforeImport);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            UpgradeAllExternalArtMaterials();
            ExportExternalArtCatalog();
        }

        private static HashSet<string> CaptureAssetsTopLevelFolders()
        {
            HashSet<string> folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] subFolders = AssetDatabase.GetSubFolders("Assets");
            for (int index = 0; index < subFolders.Length; index++)
            {
                folders.Add(subFolders[index]);
            }

            return folders;
        }

        private static void RelocateNewlyImportedRootFolders(HashSet<string> existingTopLevelFolders)
        {
            string[] currentTopLevelFolders = AssetDatabase.GetSubFolders("Assets");
            for (int index = 0; index < currentTopLevelFolders.Length; index++)
            {
                string folderPath = currentTopLevelFolders[index];
                if (existingTopLevelFolders.Contains(folderPath))
                {
                    continue;
                }

                string folderName = Path.GetFileName(folderPath);
                if (!ShouldRelocateToExternalArt(folderName))
                {
                    continue;
                }

                string targetPath = $"{ExternalArtRoot}/{folderName}";
                if (AssetDatabase.IsValidFolder(targetPath))
                {
                    WorldStreamingLogger.LogInfo(ModuleName, $"目标目录已存在，保留现有归档：{targetPath}");
                    continue;
                }

                string moveError = AssetDatabase.MoveAsset(folderPath, targetPath);
                if (string.IsNullOrEmpty(moveError))
                {
                    WorldStreamingLogger.LogInfo(ModuleName, $"已安全迁移商业资源目录：{folderPath} -> {targetPath}");
                }
                else
                {
                    WorldStreamingLogger.LogWarning(ModuleName, $"迁移目录失败（{folderPath}）：{moveError}");
                }
            }
        }

        private static bool ShouldRelocateToExternalArt(string folderName)
        {
            return folderName.StartsWith("Polygon", StringComparison.OrdinalIgnoreCase) ||
                   folderName.StartsWith("Synty", StringComparison.OrdinalIgnoreCase);
        }

        public static int UpgradeAllExternalArtMaterials()
        {
            if (!AssetDatabase.IsValidFolder(ExternalArtRoot))
            {
                WorldStreamingLogger.LogWarning(ModuleName, $"未找到 ExternalArt 目录：{ExternalArtRoot}");
                return 0;
            }

            Shader fastLitShader = Shader.Find(FastLitShaderName);
            Shader pbr1Shader = Shader.Find(Pbr1ShaderName);
            Shader fallbackUrpLitShader = Shader.Find(FallbackUrpLitShaderName);

            if (fastLitShader == null)
            {
                WorldStreamingLogger.LogWarning(ModuleName, $"未找到 {FastLitShaderName}，将回退至 {FallbackUrpLitShaderName}。");
                fastLitShader = fallbackUrpLitShader;
            }

            if (pbr1Shader == null)
            {
                pbr1Shader = fastLitShader;
            }

            string[] materialGuids = AssetDatabase.FindAssets("t:Material", new[] { ExternalArtRoot });
            int upgradedCount = 0;

            for (int index = 0; index < materialGuids.Length; index++)
            {
                string materialPath = AssetDatabase.GUIDToAssetPath(materialGuids[index]);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    continue;
                }

                if (TryUpgradeSingleMaterial(material, materialPath, fastLitShader, pbr1Shader, fallbackUrpLitShader))
                {
                    EditorUtility.SetDirty(material);
                    upgradedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"ExternalArt 材质升级完成：共扫描 {materialGuids.Length} 个材质，成功升级 {upgradedCount} 个至 PowerXXX / URP Shader。");
            return upgradedCount;
        }

        private static bool TryUpgradeSingleMaterial(
            Material material,
            string materialPath,
            Shader fastLitShader,
            Shader pbr1Shader,
            Shader fallbackUrpLitShader)
        {
            string currentShaderName = material.shader != null ? material.shader.name : string.Empty;

            // 跳过 UI、粒子、天空盒以及已经是 PowerXXX / URP 的有效材质。
            if (currentShaderName.StartsWith("UI/", StringComparison.OrdinalIgnoreCase) ||
                currentShaderName.StartsWith("TextMeshPro/", StringComparison.OrdinalIgnoreCase) ||
                currentShaderName.StartsWith("Particles/", StringComparison.OrdinalIgnoreCase) ||
                currentShaderName.StartsWith("URP/FastLit", StringComparison.OrdinalIgnoreCase) ||
                currentShaderName.StartsWith("URP/pbr1", StringComparison.OrdinalIgnoreCase) ||
                currentShaderName.StartsWith("Character/PowerMatcap", StringComparison.OrdinalIgnoreCase) ||
                currentShaderName.StartsWith("Universal Render Pipeline/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // 先完整提取原材质的主贴图、颜色、法线与透明标记，避免切换 Shader 后属性丢失。
            Texture mainTexture = ExtractFirstAvailableTexture(material, "_BaseMap", "_MainTex", "_Texture");
            Color mainColor = ExtractFirstAvailableColor(material, "_Color", "_BaseColor", Color.white);
            Texture normalTexture = ExtractFirstAvailableTexture(material, "_BumpMap", "_NormalMap", null);
            bool isTransparentOrGlass =
                materialPath.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0 ||
                materialPath.IndexOf("Window", StringComparison.OrdinalIgnoreCase) >= 0 ||
                materialPath.IndexOf("FX", StringComparison.OrdinalIgnoreCase) >= 0 ||
                material.renderQueue >= 3000;

            if (isTransparentOrGlass && fallbackUrpLitShader != null)
            {
                material.shader = fallbackUrpLitShader;
                if (mainTexture != null && material.HasProperty("_BaseMap"))
                {
                    material.SetTexture("_BaseMap", mainTexture);
                }

                if (material.HasProperty("_BaseColor"))
                {
                    Color glassColor = mainColor;
                    if (glassColor.a > 0.65f)
                    {
                        glassColor.a = 0.35f;
                    }
                    material.SetColor("_BaseColor", glassColor);
                }

                material.SetFloat("_Surface", 1f);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = 3000;
                return true;
            }

            bool isCharacterMaterial =
                materialPath.IndexOf("Character", StringComparison.OrdinalIgnoreCase) >= 0 ||
                materialPath.IndexOf("Chr_", StringComparison.OrdinalIgnoreCase) >= 0;

            Shader targetShader = isCharacterMaterial ? pbr1Shader : fastLitShader;
            if (targetShader == null)
            {
                return false;
            }

            material.shader = targetShader;

            if (mainTexture != null && material.HasProperty("_BaseMap"))
            {
                material.SetTexture("_BaseMap", mainTexture);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", mainColor);
            }

            if (normalTexture != null && material.HasProperty("_NormalMap"))
            {
                material.SetTexture("_NormalMap", normalTexture);
            }

            // 废土低模默认采用克制低光泽 PBR，避免强塑胶反光。
            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", isCharacterMaterial ? 0.10f : 0.06f);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", isCharacterMaterial ? 0.25f : 0.18f);
            }

            if (material.HasProperty("_SpecularOn"))
            {
                material.SetInt("_SpecularOn", 1);
            }

            return true;
        }

        private static Texture ExtractFirstAvailableTexture(
            Material material,
            string primaryProperty,
            string secondaryProperty,
            string tertiaryProperty)
        {
            if (!string.IsNullOrEmpty(primaryProperty) && material.HasProperty(primaryProperty))
            {
                Texture texture = material.GetTexture(primaryProperty);
                if (texture != null)
                {
                    return texture;
                }
            }

            if (!string.IsNullOrEmpty(secondaryProperty) && material.HasProperty(secondaryProperty))
            {
                Texture texture = material.GetTexture(secondaryProperty);
                if (texture != null)
                {
                    return texture;
                }
            }

            if (!string.IsNullOrEmpty(tertiaryProperty) && material.HasProperty(tertiaryProperty))
            {
                return material.GetTexture(tertiaryProperty);
            }

            return null;
        }

        private static Color ExtractFirstAvailableColor(
            Material material,
            string primaryProperty,
            string secondaryProperty,
            Color defaultColor)
        {
            if (material.HasProperty(primaryProperty))
            {
                return material.GetColor(primaryProperty);
            }

            if (material.HasProperty(secondaryProperty))
            {
                return material.GetColor(secondaryProperty);
            }

            return defaultColor;
        }

        public static void ExportExternalArtCatalog()
        {
            string catalogFilePath = Path.Combine(Directory.GetCurrentDirectory(), "tmp", "synty_asset_catalog.txt");
            StringBuilder reportBuilder = new StringBuilder(4096);

            reportBuilder.AppendLine("=== ExternalArt Top Subfolders ===");
            if (AssetDatabase.IsValidFolder(ExternalArtRoot))
            {
                string[] topFolders = AssetDatabase.GetSubFolders(ExternalArtRoot);
                for (int index = 0; index < topFolders.Length; index++)
                {
                    reportBuilder.AppendLine(topFolders[index]);
                }

                string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { ExternalArtRoot });
                reportBuilder.AppendLine($"=== Prefabs ({prefabGuids.Length}) ===");
                for (int index = 0; index < prefabGuids.Length; index++)
                {
                    reportBuilder.AppendLine(AssetDatabase.GUIDToAssetPath(prefabGuids[index]));
                }
            }

            File.WriteAllText(catalogFilePath, reportBuilder.ToString(), Encoding.UTF8);
            WorldStreamingLogger.LogInfo(ModuleName, $"已导出 Synty 资产清单：{catalogFilePath}");
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
            {
                return;
            }

            string[] segments = assetFolderPath.Split('/');
            string currentPath = segments[0];
            for (int index = 1; index < segments.Length; index++)
            {
                string nextPath = $"{currentPath}/{segments[index]}";
                if (!AssetDatabase.IsValidFolder(nextPath))
                {
                    AssetDatabase.CreateFolder(currentPath, segments[index]);
                }

                currentPath = nextPath;
            }
        }
    }
}
