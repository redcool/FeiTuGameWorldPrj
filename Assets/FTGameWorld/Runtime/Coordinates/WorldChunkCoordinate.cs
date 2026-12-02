using System;
using UnityEngine;

namespace FTGameWorld.Coordinates
{
    /// <summary>
    /// 不可变的二维整数区块坐标。
    /// 使用整数网格而非浮点世界坐标作为主键，防止大世界长距离移动后产生哈希漂移。
    /// </summary>
    [Serializable]
    public struct WorldChunkCoordinate : IEquatable<WorldChunkCoordinate>
    {
        [SerializeField]
        private int chunkX;

        [SerializeField]
        private int chunkZ;

        public int ChunkX => chunkX;
        public int ChunkZ => chunkZ;

        public static WorldChunkCoordinate Zero => new WorldChunkCoordinate(0, 0);

        public WorldChunkCoordinate(int chunkX, int chunkZ)
        {
            this.chunkX = chunkX;
            this.chunkZ = chunkZ;
        }

        /// <summary>
        /// 计算两个区块之间的切比雪夫距离（九宫格加载半径判断依据）。
        /// </summary>
        public int ChebyshevDistanceTo(WorldChunkCoordinate otherCoordinate)
        {
            int deltaX = Mathf.Abs(chunkX - otherCoordinate.chunkX);
            int deltaZ = Mathf.Abs(chunkZ - otherCoordinate.chunkZ);
            return Mathf.Max(deltaX, deltaZ);
        }

        /// <summary>
        /// 计算平方欧氏距离，用于在不触发开方开销的前提下按由近及远排序加载队列。
        /// </summary>
        public int SquaredDistanceTo(WorldChunkCoordinate otherCoordinate)
        {
            int deltaX = chunkX - otherCoordinate.chunkX;
            int deltaZ = chunkZ - otherCoordinate.chunkZ;
            return (deltaX * deltaX) + (deltaZ * deltaZ);
        }

        public string ToSceneName(string scenePrefix = "WorldChunk")
        {
            return $"{scenePrefix}_{chunkX}_{chunkZ}";
        }

        public static WorldChunkCoordinate operator +(WorldChunkCoordinate left, WorldChunkCoordinate right)
        {
            return new WorldChunkCoordinate(left.chunkX + right.chunkX, left.chunkZ + right.chunkZ);
        }

        public static WorldChunkCoordinate operator -(WorldChunkCoordinate left, WorldChunkCoordinate right)
        {
            return new WorldChunkCoordinate(left.chunkX - right.chunkX, left.chunkZ - right.chunkZ);
        }

        public static bool operator ==(WorldChunkCoordinate left, WorldChunkCoordinate right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(WorldChunkCoordinate left, WorldChunkCoordinate right)
        {
            return !left.Equals(right);
        }

        public bool Equals(WorldChunkCoordinate other)
        {
            return chunkX == other.chunkX && chunkZ == other.chunkZ;
        }

        public override bool Equals(object otherObject)
        {
            return otherObject is WorldChunkCoordinate otherCoordinate && Equals(otherCoordinate);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (chunkX * 397) ^ chunkZ;
            }
        }

        public override string ToString()
        {
            return $"({chunkX}, {chunkZ})";
        }
    }
}
