using FTGameWorld.Coordinates;
using UnityEngine.SceneManagement;
#if FT_GAME_WORLD_ADDRESSABLES
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
#endif

namespace FTGameWorld.Streaming
{
    /// <summary>
    /// 已加载区块的运行时句柄封装。
    /// 屏蔽 Addressables 与原生 SceneManager 两种卸载句柄的差异，便于编排器统一管理生命周期。
    /// </summary>
    public sealed class LoadedChunkHandle
    {
        public WorldChunkCoordinate Coordinate { get; }
        public Scene LoadedScene { get; }
        public bool LoadedViaAddressables { get; }

#if FT_GAME_WORLD_ADDRESSABLES
        public AsyncOperationHandle<SceneInstance> AddressableOperationHandle { get; }

        public LoadedChunkHandle(
            WorldChunkCoordinate coordinate,
            AsyncOperationHandle<SceneInstance> addressableOperationHandle)
        {
            Coordinate = coordinate;
            AddressableOperationHandle = addressableOperationHandle;
            LoadedScene = addressableOperationHandle.Result.Scene;
            LoadedViaAddressables = true;
        }
#endif

        public LoadedChunkHandle(WorldChunkCoordinate coordinate, Scene loadedScene)
        {
            Coordinate = coordinate;
            LoadedScene = loadedScene;
            LoadedViaAddressables = false;
        }
    }
}
