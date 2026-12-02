#if FT_GAME_WORLD_ADDRESSABLES
using System;
using System.Collections;
using FTGameWorld.Data;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace FTGameWorld.Streaming
{
    /// <summary>
    /// 基于 Unity Addressables 的大世界区块异步加载器。
    /// 支持按引用计数自动释放卸载区块的网格与贴图内存，且无需将上百个区块场景塞入 BuildSettings。
    /// </summary>
    public sealed class AddressableChunkSceneLoader : IWorldChunkSceneLoader
    {
        public IEnumerator LoadChunkSceneAsync(
            WorldChunkEntry chunkEntry,
            Action<LoadedChunkHandle> onLoadSucceeded,
            Action<string> onLoadFailed)
        {
            if (chunkEntry == null || !chunkEntry.HasValidAddressableReference)
            {
                onLoadFailed?.Invoke("区块条目缺少有效的 Addressables 场景引用。");
                yield break;
            }

            AsyncOperationHandle<SceneInstance> loadHandle;
            try
            {
                loadHandle = Addressables.LoadSceneAsync(
                    chunkEntry.SceneReference,
                    LoadSceneMode.Additive,
                    activateOnLoad: true);
            }
            catch (InvalidKeyException exception)
            {
                onLoadFailed?.Invoke($"Addressables 键值无效（区块 {chunkEntry.Coordinate}）：{exception.Message}");
                yield break;
            }

            yield return loadHandle;

            if (loadHandle.Status != AsyncOperationStatus.Succeeded)
            {
                string errorMessage = loadHandle.OperationException != null
                    ? loadHandle.OperationException.Message
                    : "未知 Addressables 加载失败";

                if (loadHandle.IsValid())
                {
                    Addressables.Release(loadHandle);
                }

                onLoadFailed?.Invoke($"Addressables 加载区块 {chunkEntry.Coordinate} 失败：{errorMessage}");
                yield break;
            }

            onLoadSucceeded?.Invoke(new LoadedChunkHandle(chunkEntry.Coordinate, loadHandle));
        }

        public IEnumerator UnloadChunkSceneAsync(
            LoadedChunkHandle chunkHandle,
            Action onUnloadCompleted,
            Action<string> onUnloadFailed)
        {
            if (chunkHandle == null || !chunkHandle.LoadedViaAddressables)
            {
                onUnloadFailed?.Invoke("句柄为空或并非由 Addressables 加载。");
                yield break;
            }

            if (!chunkHandle.AddressableOperationHandle.IsValid())
            {
                onUnloadCompleted?.Invoke();
                yield break;
            }

            // 必须使用 autoReleaseHandle: false，否则 yield return 完成瞬间句柄即失效，无法安全读取 Status。
            AsyncOperationHandle<SceneInstance> unloadHandle = Addressables.UnloadSceneAsync(
                chunkHandle.AddressableOperationHandle,
                autoReleaseHandle: false);

            yield return unloadHandle;

            bool unloadSucceeded = unloadHandle.IsValid() && unloadHandle.Status == AsyncOperationStatus.Succeeded;
            string errorMessage = null;
            if (!unloadSucceeded)
            {
                errorMessage = unloadHandle.IsValid() && unloadHandle.OperationException != null
                    ? unloadHandle.OperationException.Message
                    : "未知 Addressables 卸载失败";
            }

            if (unloadHandle.IsValid())
            {
                Addressables.Release(unloadHandle);
            }

            if (!unloadSucceeded)
            {
                onUnloadFailed?.Invoke($"Addressables 卸载区块 {chunkHandle.Coordinate} 失败：{errorMessage}");
                yield break;
            }

            onUnloadCompleted?.Invoke();
        }
    }
}
#endif
