using FTGameWorld.Coordinates;
using NUnit.Framework;
using UnityEngine;

namespace FTGameWorld.Tests
{
    public sealed class WorldCoordinateConverterTests
    {
        private const float DefaultChunkSizeMeters = 100f;
        private const float DefaultHysteresisMeters = 25f;

        [Test]
        public void LogicalPositionToChunkCoordinate_HandlesNegativeCoordinatesWithoutGap()
        {
            WorldChunkCoordinate positiveZeroChunk = WorldCoordinateConverter.LogicalPositionToChunkCoordinate(
                new LogicalWorldPosition(0.0, 0.0, 99.99),
                DefaultChunkSizeMeters);

            WorldChunkCoordinate negativeOneChunk = WorldCoordinateConverter.LogicalPositionToChunkCoordinate(
                new LogicalWorldPosition(-0.01, 0.0, -100.0),
                DefaultChunkSizeMeters);

            Assert.AreEqual(new WorldChunkCoordinate(0, 0), positiveZeroChunk);
            Assert.AreEqual(new WorldChunkCoordinate(-1, -1), negativeOneChunk);
        }

        [Test]
        public void FloatingOriginShift_PreservesLogicalPositionExactlyAcross1000Shifts()
        {
            WorldChunkCoordinate originChunk = WorldChunkCoordinate.Zero;
            Vector3 playerUnityPosition = new Vector3(30.5f, 3.25f, -32.75f);
            double expectedLogicalX = 30.5d;
            double expectedLogicalZ = -32.75d;

            for (int stepIndex = 0; stepIndex < 1000; stepIndex++)
            {
                playerUnityPosition += new Vector3(100f, 0f, -100f);
                expectedLogicalX += 100d;
                expectedLogicalZ -= 100d;

                bool shouldShift = WorldCoordinateConverter.TryCalculateOriginShiftInChunks(
                    playerUnityPosition,
                    DefaultChunkSizeMeters,
                    thresholdChunks: 1,
                    hysteresisMeters: DefaultHysteresisMeters,
                    out WorldChunkCoordinate originDeltaChunks);

                Assert.IsTrue(shouldShift);

                Vector3 worldShiftDelta = WorldCoordinateConverter.CalculateWorldShiftDelta(
                    originDeltaChunks,
                    DefaultChunkSizeMeters);

                originChunk += originDeltaChunks;
                playerUnityPosition += worldShiftDelta;
            }

            LogicalWorldPosition finalLogicalPosition = WorldCoordinateConverter.UnityToLogicalPosition(
                playerUnityPosition,
                originChunk,
                DefaultChunkSizeMeters);

            Assert.AreEqual(new WorldChunkCoordinate(1000, -1000), originChunk);
            Assert.AreEqual(expectedLogicalX, finalLogicalPosition.LogicalX, 1e-4);
            Assert.AreEqual(expectedLogicalZ, finalLogicalPosition.LogicalZ, 1e-4);
            Assert.Less(Mathf.Abs(playerUnityPosition.x), DefaultChunkSizeMeters + DefaultHysteresisMeters);
            Assert.Less(Mathf.Abs(playerUnityPosition.z), DefaultChunkSizeMeters + DefaultHysteresisMeters);
        }

        [Test]
        public void TryCalculateOriginShiftInChunks_HysteresisPreventsBoundaryPingPong()
        {
            // 玩家走到 +126m 触发正向整格平移 -100m，落点为 +26m。
            bool firstShift = WorldCoordinateConverter.TryCalculateOriginShiftInChunks(
                new Vector3(126f, 0f, 0f),
                DefaultChunkSizeMeters,
                thresholdChunks: 1,
                hysteresisMeters: DefaultHysteresisMeters,
                out WorldChunkCoordinate firstDelta);

            Assert.IsTrue(firstShift);
            Assert.AreEqual(new WorldChunkCoordinate(1, 0), firstDelta);

            Vector3 shiftedPosition = new Vector3(126f, 0f, 0f) +
                WorldCoordinateConverter.CalculateWorldShiftDelta(firstDelta, DefaultChunkSizeMeters);

            // 此时玩家回头走 30m（到 -4m）绝不应立刻反向触发平移。
            bool reverseBounce = WorldCoordinateConverter.TryCalculateOriginShiftInChunks(
                shiftedPosition + new Vector3(-30f, 0f, 0f),
                DefaultChunkSizeMeters,
                thresholdChunks: 1,
                hysteresisMeters: DefaultHysteresisMeters,
                out WorldChunkCoordinate bounceDelta);

            Assert.IsFalse(reverseBounce);
            Assert.AreEqual(WorldChunkCoordinate.Zero, bounceDelta);
        }
    }
}
