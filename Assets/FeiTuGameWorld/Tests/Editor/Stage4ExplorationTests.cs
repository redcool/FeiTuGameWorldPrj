using System.IO;
using System.Text;
using FeiTuGameWorld.Combat.Exploration;
using FTGameWorld.Coordinates;
using NUnit.Framework;
using PowerUtilities.AICode.CsvBinaryTable;
using PowerUtilities.AICode.CsvBinaryTable.Serialization;

namespace FeiTuGameWorld.EditorTests
{
    public sealed class Stage4ExplorationTests
    {
        [Test]
        public void ScavengeLootTableRepository_RoundTripsActualCsvIntoBinaryAndReadsAllFourCaches()
        {
            string csvPath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "Assets",
                "FeiTuGameWorld",
                "DataTables",
                "Csv",
                "ScavengeLootTable.csv");
            Assert.IsTrue(File.Exists(csvPath), $"找不到搜刮物资 CSV 表：{csvPath}");

            string csvContent = File.ReadAllText(csvPath, Encoding.UTF8);
            byte[] binaryBytes = CsvToBinaryConversionOrchestrator.ConvertCsvTextToBinaryBytes(
                csvContent,
                verifyRoundTrip: true);

            ScavengeLootTableRepository repository = new ScavengeLootTableRepository();
            repository.LoadFromBinaryBytes(binaryBytes);

            Assert.AreEqual(4, repository.LoadedRowCount);

            Assert.IsTrue(repository.TryGetLootRow(3001, out ScavengeLootTableRow shelterCache));
            Assert.AreEqual("03号掩体应急补给箱", shelterCache.LootDisplayName);
            Assert.AreEqual(25, shelterCache.HighEntropyAlloyReward);

            Assert.IsTrue(repository.TryGetLootRow(3002, out ScavengeLootTableRow highwayAmmo));
            Assert.AreEqual("废车阵军用弹药箱", highwayAmmo.LootDisplayName);
            Assert.AreEqual(35, highwayAmmo.HighEntropyAlloyReward);

            Assert.IsTrue(repository.TryGetLootRow(3003, out ScavengeLootTableRow hardwareToolbox));
            Assert.AreEqual("青岩镇五金店工具箱", hardwareToolbox.LootDisplayName);
            Assert.AreEqual(45, hardwareToolbox.HighEntropyAlloyReward);

            Assert.IsTrue(repository.TryGetLootRow(3004, out ScavengeLootTableRow outpostSupply));
            Assert.AreEqual("白河前哨补给箱", outpostSupply.LootDisplayName);
            Assert.AreEqual(60, outpostSupply.HighEntropyAlloyReward);
        }

        [Test]
        public void WastelandRegionNameResolver_MapsStorySliceAndFallbackCoordinatesAccurately()
        {
            Assert.AreEqual("03 号掩体 · 后勤宿舍外围", WastelandRegionNameResolver.ResolveRegionTitle(new WorldChunkCoordinate(0, 0)));
            Assert.AreEqual("废墟公路 · 废车阵", WastelandRegionNameResolver.ResolveRegionTitle(new WorldChunkCoordinate(1, 0)));
            Assert.AreEqual("青岩镇西入口废墟", WastelandRegionNameResolver.ResolveRegionTitle(new WorldChunkCoordinate(2, 0)));
            Assert.AreEqual("白河断桥前哨", WastelandRegionNameResolver.ResolveRegionTitle(new WorldChunkCoordinate(2, 1)));
            Assert.AreEqual("旧军事禁区荒原外围", WastelandRegionNameResolver.ResolveRegionTitle(new WorldChunkCoordinate(-1, 0)));
            Assert.AreEqual("干涸河道与弹坑区", WastelandRegionNameResolver.ResolveRegionTitle(new WorldChunkCoordinate(0, 1)));
            StringAssert.Contains("灰白废土荒野", WastelandRegionNameResolver.ResolveRegionTitle(new WorldChunkCoordinate(-2, -2)));
        }
    }
}
