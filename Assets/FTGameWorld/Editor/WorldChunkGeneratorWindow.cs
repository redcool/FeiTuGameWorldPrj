using System;
using System.Collections.Generic;
using System.IO;
using FTGameWorld.Coordinates;
using FTGameWorld.Data;
using FTGameWorld.Diagnostics;
using FTGameWorld.FloatingOrigin;
using FTGameWorld.Streaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
#if FT_GAME_WORLD_ADDRESSABLES
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
#endif

namespace FTGameWorld.Editor
{
    /// <summary>
    /// 100x100 大世界灰盒区块与常驻场景一键生成工具窗口。
    /// 集中完成：配置资产创建、N×N 灰盒场景生成、URP 材质着色、Addressables 分组注册与 WorldChunkCatalog 登记。
    /// </summary>
    public sealed class WorldChunkGeneratorWindow : EditorWindow
    {
        private const string MenuPath = "FTGameWorld/World Streaming/Chunk Generator Window";
        private const string AddressableGroupName = "WorldChunks";

        private string outputRootFolder = "Assets/FeiTuGameWorld";
        private string scenePrefix = "WorldChunk";
        private int minChunkX = -1;
        private int maxChunkX = 1;
        private int minChunkZ = -1;
        private int maxChunkZ = 1;
        private bool overwriteExistingScenes = false;

        private WorldStreamingSettings streamingSettings;
        private WorldChunkCatalog chunkCatalog;

        [MenuItem(MenuPath)]
        public static void OpenWindow()
        {
            WorldChunkGeneratorWindow window = GetWindow<WorldChunkGeneratorWindow>("FTGameWorld 区块生成器");
            window.minSize = new Vector2(460f, 360f);
            window.Show();
        }

        /// <summary>
        /// 供外部业务模块或无头批处理直接调用的统一灰盒区块生成入口，避免重复拷贝生成逻辑。
        /// </summary>
        public static void GenerateGreyboxChunksBatch(
            string targetOutputRootFolder,
            string targetScenePrefix,
            int targetMinChunkX,
            int targetMaxChunkX,
            int targetMinChunkZ,
            int targetMaxChunkZ,
            bool allowOverwriteExistingScenes,
            out WorldStreamingSettings generatedSettings,
            out WorldChunkCatalog generatedCatalog)
        {
            WorldChunkGeneratorWindow temporaryGenerator = CreateInstance<WorldChunkGeneratorWindow>();
            try
            {
                temporaryGenerator.outputRootFolder = targetOutputRootFolder;
                temporaryGenerator.scenePrefix = targetScenePrefix;
                temporaryGenerator.minChunkX = targetMinChunkX;
                temporaryGenerator.maxChunkX = targetMaxChunkX;
                temporaryGenerator.minChunkZ = targetMinChunkZ;
                temporaryGenerator.maxChunkZ = targetMaxChunkZ;
                temporaryGenerator.overwriteExistingScenes = allowOverwriteExistingScenes;

                temporaryGenerator.GenerateGreyboxChunks();
                generatedSettings = temporaryGenerator.streamingSettings;
                generatedCatalog = temporaryGenerator.chunkCatalog;
            }
            finally
            {
                DestroyImmediate(temporaryGenerator);
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("FTGameWorld 100x100 灰盒大世界生成器", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "每个区块场景按本地坐标 [0, chunkSize) 生成，运行时由 WorldStreamingOrchestrator 与 FloatingOriginOrchestrator 统一摆放和整格平移。",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            outputRootFolder = EditorGUILayout.TextField("输出根目录（Assets/...）", outputRootFolder);
            scenePrefix = EditorGUILayout.TextField("区块场景前缀", scenePrefix);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("生成网格范围（闭区间）", EditorStyles.boldLabel);
            minChunkX = EditorGUILayout.IntField("最小 ChunkX", minChunkX);
            maxChunkX = EditorGUILayout.IntField("最大 ChunkX", maxChunkX);
            minChunkZ = EditorGUILayout.IntField("最小 ChunkZ", minChunkZ);
            maxChunkZ = EditorGUILayout.IntField("最大 ChunkZ", maxChunkZ);
            overwriteExistingScenes = EditorGUILayout.Toggle("允许覆盖已有区块场景", overwriteExistingScenes);

            EditorGUILayout.Space(6f);
            streamingSettings = (WorldStreamingSettings)EditorGUILayout.ObjectField(
                "Streaming Settings",
                streamingSettings,
                typeof(WorldStreamingSettings),
                false);

            chunkCatalog = (WorldChunkCatalog)EditorGUILayout.ObjectField(
                "Chunk Catalog",
                chunkCatalog,
                typeof(WorldChunkCatalog),
                false);

            EditorGUILayout.Space(12f);

            if (GUILayout.Button("1. 创建或加载默认配置资产（Settings + Catalog）", GUILayout.Height(30f)))
            {
                EnsureConfigAssetsExist();
            }

            if (GUILayout.Button("2. 生成灰盒区块场景并自动注册 Catalog / Addressables", GUILayout.Height(34f)))
            {
                GenerateGreyboxChunks();
            }

            if (GUILayout.Button("3. 生成常驻引导场景（PersistentWorld.unity）", GUILayout.Height(30f)))
            {
                GeneratePersistentBootstrapScene();
            }
        }

        public void EnsureConfigAssetsExist()
        {
            string dataFolder = CombineUnityPath(outputRootFolder, "Data");
            EnsureUnityFolderExists(dataFolder);

            string settingsPath = CombineUnityPath(dataFolder, "WorldStreamingSettings.asset");
            if (streamingSettings == null)
            {
                streamingSettings = AssetDatabase.LoadAssetAtPath<WorldStreamingSettings>(settingsPath);
                if (streamingSettings == null)
                {
                    streamingSettings = CreateInstance<WorldStreamingSettings>();
                    AssetDatabase.CreateAsset(streamingSettings, settingsPath);
                }
            }

            string catalogPath = CombineUnityPath(dataFolder, "WorldChunkCatalog.asset");
            if (chunkCatalog == null)
            {
                chunkCatalog = AssetDatabase.LoadAssetAtPath<WorldChunkCatalog>(catalogPath);
                if (chunkCatalog == null)
                {
                    chunkCatalog = CreateInstance<WorldChunkCatalog>();
                    AssetDatabase.CreateAsset(chunkCatalog, catalogPath);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            WorldStreamingLogger.LogInfo(nameof(WorldChunkGeneratorWindow), $"配置资产已就绪：{settingsPath} / {catalogPath}");
        }

        public void GenerateGreyboxChunks()
        {
            if (minChunkX > maxChunkX || minChunkZ > maxChunkZ)
            {
                EditorUtility.DisplayDialog("参数错误", "最小区块坐标不能大于最大区块坐标。", "确定");
                return;
            }

            EnsureConfigAssetsExist();

            string scenesFolder = CombineUnityPath(outputRootFolder, "Scenes/WorldChunks");
            string materialsFolder = CombineUnityPath(outputRootFolder, "Data/GreyboxMaterials");
            EnsureUnityFolderExists(scenesFolder);
            EnsureUnityFolderExists(materialsFolder);

            Material lightGroundMaterial = GetOrCreateUrpMaterial(
                CombineUnityPath(materialsFolder, "GreyboxGroundLight.mat"),
                new Color(0.68f, 0.67f, 0.63f, 1f));
            Material darkGroundMaterial = GetOrCreateUrpMaterial(
                CombineUnityPath(materialsFolder, "GreyboxGroundDark.mat"),
                new Color(0.54f, 0.52f, 0.48f, 1f));
            Material landmarkMaterial = GetOrCreateUrpMaterial(
                CombineUnityPath(materialsFolder, "GreyboxLandmarkAccent.mat"),
                new Color(0.75f, 0.28f, 0.22f, 1f));

            float chunkSizeMeters = streamingSettings.ChunkSizeMeters;
            int totalChunks = (maxChunkX - minChunkX + 1) * (maxChunkZ - minChunkZ + 1);
            int processedCount = 0;

            try
            {
                for (int chunkX = minChunkX; chunkX <= maxChunkX; chunkX++)
                {
                    for (int chunkZ = minChunkZ; chunkZ <= maxChunkZ; chunkZ++)
                    {
                        WorldChunkCoordinate coordinate = new WorldChunkCoordinate(chunkX, chunkZ);
                        string sceneName = coordinate.ToSceneName(scenePrefix);
                        string sceneAssetPath = CombineUnityPath(scenesFolder, $"{sceneName}.unity");

                        processedCount++;
                        EditorUtility.DisplayProgressBar(
                            "生成灰盒区块",
                            $"正在处理 {sceneName} ({processedCount}/{totalChunks})",
                            (float)processedCount / totalChunks);

                        bool sceneAlreadyExists = File.Exists(sceneAssetPath);
                        if (!sceneAlreadyExists || overwriteExistingScenes)
                        {
                            bool useLightMaterial = ((chunkX + chunkZ) & 1) == 0;
                            CreateSingleGreyboxChunkScene(
                                coordinate,
                                sceneAssetPath,
                                chunkSizeMeters,
                                useLightMaterial ? lightGroundMaterial : darkGroundMaterial,
                                landmarkMaterial);
                        }

                        RegisterChunkIntoCatalogAndAddressables(coordinate, sceneName, sceneAssetPath);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            EditorUtility.SetDirty(chunkCatalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            WorldStreamingLogger.LogInfo(
                nameof(WorldChunkGeneratorWindow),
                $"灰盒区块生成完毕，共处理 {processedCount} 块（范围 X:[{minChunkX},{maxChunkX}] Z:[{minChunkZ},{maxChunkZ}]）。");
        }

        public void GeneratePersistentBootstrapScene()
        {
            EnsureConfigAssetsExist();

            string scenesFolder = CombineUnityPath(outputRootFolder, "Scenes");
            EnsureUnityFolderExists(scenesFolder);

            string bootstrapScenePath = CombineUnityPath(scenesFolder, "PersistentWorld.unity");
            if (File.Exists(bootstrapScenePath) && !overwriteExistingScenes)
            {
                bool confirmedOverwrite = EditorUtility.DisplayDialog(
                    "场景已存在",
                    $"场景 {bootstrapScenePath} 已存在，是否覆盖？",
                    "覆盖",
                    "取消");
                if (!confirmedOverwrite)
                {
                    return;
                }
            }

            Scene bootstrapScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject orchestratorObject = new GameObject("WorldOrchestrators");
            FloatingOriginOrchestrator floatingOriginOrchestrator =
                orchestratorObject.AddComponent<FloatingOriginOrchestrator>();
            WorldStreamingOrchestrator worldStreamingOrchestrator =
                orchestratorObject.AddComponent<WorldStreamingOrchestrator>();
            WorldStreamingDebugOverlay debugOverlay =
                orchestratorObject.AddComponent<WorldStreamingDebugOverlay>();

            // 创建占位追踪体，方便在未拖入 Player1.prefab 前即可直接按 Play 验证流式加载与原点漂移。
            GameObject placeholderTracker = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            placeholderTracker.name = "TrackedPlayerPlaceholder";
            placeholderTracker.transform.position = new Vector3(50f, 1.5f, 50f);
            Rigidbody trackerRigidbody = placeholderTracker.AddComponent<Rigidbody>();
            trackerRigidbody.constraints = RigidbodyConstraints.FreezeRotation;
            RigidbodyFloatingOriginAdapter rigidbodyAdapter =
                placeholderTracker.AddComponent<RigidbodyFloatingOriginAdapter>();

            BindSerializedReference(floatingOriginOrchestrator, "streamingSettings", streamingSettings);
            BindSerializedReference(floatingOriginOrchestrator, "trackedTransform", placeholderTracker.transform);

            BindSerializedReference(worldStreamingOrchestrator, "streamingSettings", streamingSettings);
            BindSerializedReference(worldStreamingOrchestrator, "chunkCatalog", chunkCatalog);
            BindSerializedReference(worldStreamingOrchestrator, "floatingOriginOrchestrator", floatingOriginOrchestrator);
            BindSerializedReference(worldStreamingOrchestrator, "trackedTransform", placeholderTracker.transform);

            BindSerializedReference(debugOverlay, "streamingOrchestrator", worldStreamingOrchestrator);
            BindSerializedReference(rigidbodyAdapter, "floatingOriginOrchestrator", floatingOriginOrchestrator);

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.transform.SetParent(placeholderTracker.transform, false);
                mainCamera.transform.localPosition = new Vector3(0f, 6f, -10f);
                mainCamera.transform.LookAt(placeholderTracker.transform.position + Vector3.up);
            }

            EditorSceneManager.SaveScene(bootstrapScene, bootstrapScenePath);
            EnsureSceneInBuildSettings(bootstrapScenePath);
            AssetDatabase.SaveAssets();

            WorldStreamingLogger.LogInfo(
                nameof(WorldChunkGeneratorWindow),
                $"常驻引导场景已生成：{bootstrapScenePath}");
        }

        private static void CreateSingleGreyboxChunkScene(
            WorldChunkCoordinate coordinate,
            string sceneAssetPath,
            float chunkSizeMeters,
            Material groundMaterial,
            Material landmarkMaterial)
        {
            Scene chunkScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject chunkRoot = new GameObject($"ChunkRoot_{coordinate.ChunkX}_{coordinate.ChunkZ}");
            chunkRoot.transform.position = Vector3.zero;

            // 100x100 地板使用 BoxCollider 厚度为 1 米，顶面齐平 y = 0，避免角色跨块接缝时轻微穿模。
            GameObject groundCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            groundCube.name = "GroundSurface";
            groundCube.transform.SetParent(chunkRoot.transform, false);
            groundCube.transform.localPosition = new Vector3(chunkSizeMeters * 0.5f, -0.5f, chunkSizeMeters * 0.5f);
            groundCube.transform.localScale = new Vector3(chunkSizeMeters, 1f, chunkSizeMeters);
            groundCube.GetComponent<Renderer>().sharedMaterial = groundMaterial;

            CreateCornerBoundaryPillars(chunkRoot.transform, chunkSizeMeters, landmarkMaterial);
            CreateCenterCoordinateMarker(chunkRoot.transform, coordinate, chunkSizeMeters, landmarkMaterial);

            // 保存时先隐藏根节点，待运行时 ChunkRootPositionSynchronizer 摆放至正确相对偏移后再激活，
            // 彻底消除异步叠加加载时在 (0, 0, 0) 原点短暂闪烁一帧或地板 Z-Fighting 的问题。
            chunkRoot.SetActive(false);

            EditorSceneManager.SaveScene(chunkScene, sceneAssetPath);
        }

        private static void CreateCornerBoundaryPillars(
            Transform parentTransform,
            float chunkSizeMeters,
            Material pillarMaterial)
        {
            const float insetMeters = 1.5f;
            Vector3[] cornerPositions =
            {
                new Vector3(insetMeters, 2f, insetMeters),
                new Vector3(chunkSizeMeters - insetMeters, 2f, insetMeters),
                new Vector3(insetMeters, 2f, chunkSizeMeters - insetMeters),
                new Vector3(chunkSizeMeters - insetMeters, 2f, chunkSizeMeters - insetMeters)
            };

            for (int cornerIndex = 0; cornerIndex < cornerPositions.Length; cornerIndex++)
            {
                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = $"BoundaryPillar_{cornerIndex}";
                pillar.transform.SetParent(parentTransform, false);
                pillar.transform.localPosition = cornerPositions[cornerIndex];
                pillar.transform.localScale = new Vector3(1.2f, 4f, 1.2f);
                pillar.GetComponent<Renderer>().sharedMaterial = pillarMaterial;
            }
        }

        private static void CreateCenterCoordinateMarker(
            Transform parentTransform,
            WorldChunkCoordinate coordinate,
            float chunkSizeMeters,
            Material accentMaterial)
        {
            Vector3 centerPosition = new Vector3(chunkSizeMeters * 0.5f, 0f, chunkSizeMeters * 0.5f);

            GameObject landmarkPedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            landmarkPedestal.name = "CenterLandmark";
            landmarkPedestal.transform.SetParent(parentTransform, false);
            landmarkPedestal.transform.localPosition = centerPosition + new Vector3(0f, 1.5f, 0f);
            landmarkPedestal.transform.localScale = new Vector3(4f, 3f, 4f);
            landmarkPedestal.GetComponent<Renderer>().sharedMaterial = accentMaterial;

            GameObject labelObject = new GameObject("ChunkCoordinateLabel");
            labelObject.transform.SetParent(parentTransform, false);
            labelObject.transform.localPosition = centerPosition + new Vector3(0f, 5.5f, 0f);

            TextMesh textMesh = labelObject.AddComponent<TextMesh>();
            textMesh.text = $"Chunk ({coordinate.ChunkX}, {coordinate.ChunkZ})";
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.characterSize = 0.6f;
            textMesh.fontSize = 48;
            textMesh.color = Color.white;
        }

        private void RegisterChunkIntoCatalogAndAddressables(
            WorldChunkCoordinate coordinate,
            string sceneName,
            string sceneAssetPath)
        {
            string regionDisplayName = $"灰盒区块 {coordinate}";
            WorldChunkEntry chunkEntry = chunkCatalog.UpsertEntry(
                coordinate,
                regionDisplayName,
                sceneName,
                sceneAssetPath);

            string sceneGuid = AssetDatabase.AssetPathToGUID(sceneAssetPath);
            if (string.IsNullOrEmpty(sceneGuid))
            {
                WorldStreamingLogger.LogWarning(
                    nameof(WorldChunkGeneratorWindow),
                    $"无法获取场景 GUID：{sceneAssetPath}");
                return;
            }

#if FT_GAME_WORLD_ADDRESSABLES
            AddressableAssetSettings addressableSettings =
                AddressableAssetSettingsDefaultObject.GetSettings(create: true);

            if (addressableSettings != null)
            {
                AddressableAssetGroup targetGroup = addressableSettings.FindGroup(AddressableGroupName);
                if (targetGroup == null)
                {
                    targetGroup = addressableSettings.CreateGroup(
                        AddressableGroupName,
                        setAsDefaultGroup: false,
                        readOnly: false,
                        postEvent: true,
                        schemasToCopy: null,
                        typeof(BundledAssetGroupSchema),
                        typeof(ContentUpdateGroupSchema));
                }

                AddressableAssetEntry addressableEntry = addressableSettings.CreateOrMoveEntry(
                    sceneGuid,
                    targetGroup,
                    readOnly: false,
                    postEvent: false);

                if (addressableEntry != null)
                {
                    addressableEntry.address = sceneName;
                }

                chunkEntry.SetSceneReferenceByGuid(sceneGuid);
                EditorUtility.SetDirty(addressableSettings);
            }
#else
            EnsureSceneInBuildSettings(sceneAssetPath);
#endif
        }

        private static Material GetOrCreateUrpMaterial(string materialAssetPath, Color baseColor)
        {
            Material existingMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialAssetPath);
            if (existingMaterial != null)
            {
                return existingMaterial;
            }

            // 优先选用 URP Lit，防止在 URP 管线下生成粉红色丢失材质。
            Shader targetShader = Shader.Find("Universal Render Pipeline/Lit");
            if (targetShader == null)
            {
                targetShader = Shader.Find("Standard");
            }

            Material createdMaterial = new Material(targetShader);
            if (createdMaterial.HasProperty("_BaseColor"))
            {
                createdMaterial.SetColor("_BaseColor", baseColor);
            }
            else if (createdMaterial.HasProperty("_Color"))
            {
                createdMaterial.SetColor("_Color", baseColor);
            }

            AssetDatabase.CreateAsset(createdMaterial, materialAssetPath);
            return createdMaterial;
        }

        private static void EnsureSceneInBuildSettings(string sceneAssetPath)
        {
            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int index = 0; index < buildScenes.Count; index++)
            {
                if (string.Equals(buildScenes[index].path, sceneAssetPath, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            buildScenes.Add(new EditorBuildSettingsScene(sceneAssetPath, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }

        private static void BindSerializedReference(
            UnityEngine.Object targetObject,
            string fieldName,
            UnityEngine.Object referenceValue)
        {
            SerializedObject serializedObject = new SerializedObject(targetObject);
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property != null)
            {
                property.objectReferenceValue = referenceValue;
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void EnsureUnityFolderExists(string assetFolderPath)
        {
            string normalizedPath = assetFolderPath.Replace("\\", "/").TrimEnd('/');
            if (AssetDatabase.IsValidFolder(normalizedPath))
            {
                return;
            }

            string[] segments = normalizedPath.Split('/');
            string currentPath = segments[0];

            for (int segmentIndex = 1; segmentIndex < segments.Length; segmentIndex++)
            {
                string nextPath = $"{currentPath}/{segments[segmentIndex]}";
                if (!AssetDatabase.IsValidFolder(nextPath))
                {
                    AssetDatabase.CreateFolder(currentPath, segments[segmentIndex]);
                }

                currentPath = nextPath;
            }
        }

        private static string CombineUnityPath(string leftPath, string rightPath)
        {
            return $"{leftPath.Replace("\\", "/").TrimEnd('/')}/{rightPath.Replace("\\", "/").TrimStart('/')}";
        }
    }
}
