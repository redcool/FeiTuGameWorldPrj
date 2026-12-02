using System;
using System.Collections;
using FTGameWorld.Data;

namespace FTGameWorld.Streaming
{
    /// <summary>
    /// 单区块场景异步加载/卸载接口。
    /// 隔离具体底层加载方式（Addressables 或 BuildSettings SceneManager），保持编排器职责纯粹。
    /// </summary>
    public interface IWorldChunkSceneLoader
    {
        IEnumerator LoadChunkSceneAsync(
            WorldChunkEntry chunkEntry,
            Action<LoadedChunkHandle> onLoadSucceeded,
            Action<string> onLoadFailed);

        IEnumerator UnloadChunkSceneAsync(
            LoadedChunkHandle chunkHandle,
            Action onUnloadCompleted,
            Action<string> onUnloadFailed);
    }
}
