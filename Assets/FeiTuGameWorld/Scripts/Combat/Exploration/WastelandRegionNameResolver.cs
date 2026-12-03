using FTGameWorld.Coordinates;

namespace FeiTuGameWorld.Combat.Exploration
{
    /// <summary>
    /// 《废土中的正义》区块坐标到叙事地名的纯逻辑映射器。
    /// </summary>
    public static class WastelandRegionNameResolver
    {
        public static string ResolveRegionTitle(WorldChunkCoordinate chunkCoordinate)
        {
            if (chunkCoordinate == new WorldChunkCoordinate(0, 0))
            {
                return "03 号掩体 · 后勤宿舍外围";
            }

            if (chunkCoordinate == new WorldChunkCoordinate(1, 0))
            {
                return "废墟公路 · 废车阵";
            }

            if (chunkCoordinate == new WorldChunkCoordinate(2, 0))
            {
                return "青岩镇西入口废墟";
            }

            if (chunkCoordinate == new WorldChunkCoordinate(2, 1))
            {
                return "白河断桥前哨";
            }

            if (chunkCoordinate == new WorldChunkCoordinate(-1, 0))
            {
                return "旧军事禁区荒原外围";
            }

            if (chunkCoordinate == new WorldChunkCoordinate(0, 1))
            {
                return "干涸河道与弹坑区";
            }

            return $"灰白废土荒野 {chunkCoordinate}";
        }
    }
}
