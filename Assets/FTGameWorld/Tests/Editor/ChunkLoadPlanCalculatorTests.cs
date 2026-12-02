using System.Collections.Generic;
using FTGameWorld.Coordinates;
using FTGameWorld.Streaming;
using NUnit.Framework;

namespace FTGameWorld.Tests
{
    public sealed class ChunkLoadPlanCalculatorTests
    {
        [Test]
        public void CalculatePlan_LoadsThreeByThreeGridSortedNearestFirst()
        {
            ChunkLoadPlanCalculator calculator = new ChunkLoadPlanCalculator();
            ChunkLoadPlan outputPlan = new ChunkLoadPlan();
            HashSet<WorldChunkCoordinate> loadedCoordinates = new HashSet<WorldChunkCoordinate>();
            HashSet<WorldChunkCoordinate> loadingCoordinates = new HashSet<WorldChunkCoordinate>();

            calculator.CalculatePlan(
                centerChunkCoordinate: WorldChunkCoordinate.Zero,
                loadRadiusInChunks: 1,
                unloadRadiusInChunks: 2,
                isChunkRegistered: coordinate => true,
                loadedCoordinates: loadedCoordinates,
                loadingCoordinates: loadingCoordinates,
                outputPlan: outputPlan);

            Assert.AreEqual(9, outputPlan.ChunksToLoad.Count);
            Assert.AreEqual(0, outputPlan.ChunksToUnload.Count);
            Assert.AreEqual(WorldChunkCoordinate.Zero, outputPlan.ChunksToLoad[0]);
        }

        [Test]
        public void CalculatePlan_HysteresisPreventsUnloadInsideBufferRing()
        {
            ChunkLoadPlanCalculator calculator = new ChunkLoadPlanCalculator();
            ChunkLoadPlan outputPlan = new ChunkLoadPlan();

            WorldChunkCoordinate borderChunk = new WorldChunkCoordinate(-1, 0);
            WorldChunkCoordinate farChunk = new WorldChunkCoordinate(-2, 0);

            HashSet<WorldChunkCoordinate> loadedCoordinates = new HashSet<WorldChunkCoordinate>
            {
                borderChunk,
                farChunk,
                WorldChunkCoordinate.Zero
            };
            HashSet<WorldChunkCoordinate> loadingCoordinates = new HashSet<WorldChunkCoordinate>();

            // 玩家移动到 (1, 0)：(-1, 0) 距离为 2（仍在卸载半径 2 内，保留）；(-2, 0) 距离为 3（超过卸载半径，卸载）。
            calculator.CalculatePlan(
                centerChunkCoordinate: new WorldChunkCoordinate(1, 0),
                loadRadiusInChunks: 1,
                unloadRadiusInChunks: 2,
                isChunkRegistered: coordinate => true,
                loadedCoordinates: loadedCoordinates,
                loadingCoordinates: loadingCoordinates,
                outputPlan: outputPlan);

            Assert.IsFalse(outputPlan.ChunksToUnload.Contains(borderChunk));
            Assert.IsTrue(outputPlan.ChunksToUnload.Contains(farChunk));
        }

        [Test]
        public void CalculatePlan_SkipsUnregisteredAndAlreadyLoadingChunks()
        {
            ChunkLoadPlanCalculator calculator = new ChunkLoadPlanCalculator();
            ChunkLoadPlan outputPlan = new ChunkLoadPlan();

            HashSet<WorldChunkCoordinate> registeredSet = new HashSet<WorldChunkCoordinate>
            {
                new WorldChunkCoordinate(0, 0),
                new WorldChunkCoordinate(1, 0)
            };

            HashSet<WorldChunkCoordinate> loadedCoordinates = new HashSet<WorldChunkCoordinate>();
            HashSet<WorldChunkCoordinate> loadingCoordinates = new HashSet<WorldChunkCoordinate>
            {
                new WorldChunkCoordinate(0, 0)
            };

            calculator.CalculatePlan(
                centerChunkCoordinate: WorldChunkCoordinate.Zero,
                loadRadiusInChunks: 1,
                unloadRadiusInChunks: 2,
                isChunkRegistered: registeredSet.Contains,
                loadedCoordinates: loadedCoordinates,
                loadingCoordinates: loadingCoordinates,
                outputPlan: outputPlan);

            Assert.AreEqual(1, outputPlan.ChunksToLoad.Count);
            Assert.AreEqual(new WorldChunkCoordinate(1, 0), outputPlan.ChunksToLoad[0]);
        }
    }
}
