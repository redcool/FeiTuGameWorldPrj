using System.Collections.Generic;
using FTGameWorld.Coordinates;
using FTGameWorld.Diagnostics;
using UnityEngine;

namespace FTGameWorld.Data
{
    /// <summary>
    /// 世界区块注册清单。
    /// 编辑器下通过列表序列化保存，运行时构建字典索引以保证流式查询为 O(1) 复杂度。
    /// </summary>
    [CreateAssetMenu(
        fileName = "WorldChunkCatalog",
        menuName = "FTGameWorld/World Chunk Catalog")]
    public sealed class WorldChunkCatalog : ScriptableObject
    {
        private const string ModuleName = nameof(WorldChunkCatalog);

        [SerializeField]
        private List<WorldChunkEntry> entries = new List<WorldChunkEntry>();

        private Dictionary<WorldChunkCoordinate, WorldChunkEntry> coordinateLookup;

        public IReadOnlyList<WorldChunkEntry> Entries => entries;

        public void RebuildLookup()
        {
            coordinateLookup = new Dictionary<WorldChunkCoordinate, WorldChunkEntry>(entries.Count);

            for (int entryIndex = 0; entryIndex < entries.Count; entryIndex++)
            {
                WorldChunkEntry entry = entries[entryIndex];
                if (entry == null)
                {
                    continue;
                }

                if (coordinateLookup.ContainsKey(entry.Coordinate))
                {
                    WorldStreamingLogger.LogWarning(
                        ModuleName,
                        $"检测到重复区块坐标 {entry.Coordinate}，保留首次注册条目。");
                    continue;
                }

                coordinateLookup.Add(entry.Coordinate, entry);
            }
        }

        public bool TryGetEntry(WorldChunkCoordinate coordinate, out WorldChunkEntry entry)
        {
            if (coordinateLookup == null)
            {
                RebuildLookup();
            }

            return coordinateLookup.TryGetValue(coordinate, out entry);
        }

        public bool ContainsChunk(WorldChunkCoordinate coordinate)
        {
            if (coordinateLookup == null)
            {
                RebuildLookup();
            }

            return coordinateLookup.ContainsKey(coordinate);
        }

        /// <summary>
        /// 供编辑器生成工具写入或更新单个区块登记信息。
        /// </summary>
        public WorldChunkEntry UpsertEntry(
            WorldChunkCoordinate coordinate,
            string regionDisplayName,
            string sceneName,
            string sceneAssetPath)
        {
            for (int entryIndex = 0; entryIndex < entries.Count; entryIndex++)
            {
                WorldChunkEntry existingEntry = entries[entryIndex];
                if (existingEntry != null && existingEntry.Coordinate == coordinate)
                {
                    existingEntry.UpdateMetadata(regionDisplayName, sceneName, sceneAssetPath);
                    coordinateLookup = null;
                    return existingEntry;
                }
            }

            WorldChunkEntry createdEntry = new WorldChunkEntry(
                coordinate,
                regionDisplayName,
                sceneName,
                sceneAssetPath);
            entries.Add(createdEntry);
            coordinateLookup = null;
            return createdEntry;
        }
    }
}
