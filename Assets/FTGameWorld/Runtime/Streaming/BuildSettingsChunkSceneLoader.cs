using System;
using System.Collections;
using FTGameWorld.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FTGameWorld.Streaming
{
    /// <summary>
    /// 基于 Unity 原生 SceneManager 的区块叠加加载器。
    /// 作为未安装 Addressables 或未配置 AssetReference 时的可靠回退方案。
    /// </summary>
    public sealed class BuildSettingsChunkSceneLoader : IWorldChunkSceneLoader
    {
        public IEnumerator LoadChunkSceneAsync(
            WorldChunkEntry chunkEntry,
            Action<LoadedChunkHandle> onLoadSucceeded,
            Action<string> onLoadFailed)
        {
            if (chunkEntry == null || string.IsNullOrWhiteSpace(chunkEntry.SceneName))
            {
                onLoadFailed?.Invoke("区块条目为空或缺少有效场景名称。");
                yield break;
            }

            AsyncOperation loadOperation;
            try
            {
                loadOperation = SceneManager.LoadSceneAsync(chunkEntry.SceneName, LoadSceneMode.Additive);
            }
            catch (ArgumentException exception)
            {
                onLoadFailed?.Invoke($"原生加载场景 {chunkEntry.SceneName} 失败：{exception.Message}");
                yield break;
            }

            if (loadOperation == null)
            {
                onLoadFailed?.Invoke($"SceneManager.LoadSceneAsync 返回空句柄，请确认场景 {chunkEntry.SceneName} 已加入 BuildSettings。");
                yield break;
            }

            while (!loadOperation.isDone)
            {
                yield return null;
            }

            Scene loadedScene = SceneManager.GetSceneByName(chunkEntry.SceneName);
            if (!loadedScene.IsValid() || !loadedScene.isLoaded)
            {
                onLoadFailed?.Invoke($"场景 {chunkEntry.SceneName} 加载完成后未处于有效已加载状态。");
                yield break;
            }

            onLoadSucceeded?.Invoke(new LoadedChunkHandle(chunkEntry.Coordinate, loadedScene));
        }

        public IEnumerator UnloadChunkSceneAsync(
            LoadedChunkHandle chunkHandle,
            Action onUnloadCompleted,
            Action<string> onUnloadFailed)
        {
            if (chunkHandle == null || !chunkHandle.LoadedScene.IsValid() || !chunkHandle.LoadedScene.isLoaded)
            {
                onUnloadCompleted?.Invoke();
                yield break;
            }

            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(chunkHandle.LoadedScene);
            if (unloadOperation == null)
            {
                onUnloadFailed?.Invoke($"卸载场景 {chunkHandle.LoadedScene.name} 返回空句柄。");
                yield break;
            }

            while (!unloadOperation.isDone)
            {
                yield return null;
            }

            onUnloadCompleted?.Invoke();
        }
    }
}
