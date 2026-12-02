using System;
using FTGameWorld.Coordinates;
using UnityEngine;
#if FT_GAME_WORLD_ADDRESSABLES
using UnityEngine.AddressableAssets;
#endif

namespace FTGameWorld.Data
{
    /// <summary>
    /// 单个 100x100 世界区块的元数据条目。
    /// 同时兼容 Addressables 场景引用与原生场景名回退，保证模块在不同工程下均可运行。
    /// </summary>
    [Serializable]
    public sealed class WorldChunkEntry
    {
        [SerializeField]
        private WorldChunkCoordinate coordinate;

        [SerializeField]
        private string regionDisplayName = "未命名区域";

        [SerializeField]
        private string sceneName = string.Empty;

        [SerializeField]
        private string sceneAssetPath = string.Empty;

#if FT_GAME_WORLD_ADDRESSABLES
        [SerializeField]
        private AssetReference sceneReference;
#endif

        public WorldChunkCoordinate Coordinate => coordinate;
        public string RegionDisplayName => regionDisplayName;
        public string SceneName => sceneName;
        public string SceneAssetPath => sceneAssetPath;

#if FT_GAME_WORLD_ADDRESSABLES
        public AssetReference SceneReference => sceneReference;

        public bool HasValidAddressableReference =>
            sceneReference != null && sceneReference.RuntimeKeyIsValid();
#endif

        public WorldChunkEntry(
            WorldChunkCoordinate coordinate,
            string regionDisplayName,
            string sceneName,
            string sceneAssetPath)
        {
            this.coordinate = coordinate;
            this.regionDisplayName = regionDisplayName;
            this.sceneName = sceneName;
            this.sceneAssetPath = sceneAssetPath;
        }

        public void UpdateMetadata(
            string updatedRegionDisplayName,
            string updatedSceneName,
            string updatedSceneAssetPath)
        {
            regionDisplayName = updatedRegionDisplayName;
            sceneName = updatedSceneName;
            sceneAssetPath = updatedSceneAssetPath;
        }

#if FT_GAME_WORLD_ADDRESSABLES
        public void SetSceneReferenceByGuid(string sceneAssetGuid)
        {
            sceneReference = new AssetReference(sceneAssetGuid);
        }
#endif
    }
}
