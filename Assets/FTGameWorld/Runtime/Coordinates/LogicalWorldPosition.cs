using System;

namespace FTGameWorld.Coordinates
{
    /// <summary>
    /// 双精度逻辑世界坐标。
    /// 用于存档、任务点与大地图标记，即使世界扩展到数十公里也不会因单精度浮点产生精度丢失。
    /// </summary>
    [Serializable]
    public readonly struct LogicalWorldPosition : IEquatable<LogicalWorldPosition>
    {
        public double LogicalX { get; }
        public double LogicalY { get; }
        public double LogicalZ { get; }

        public LogicalWorldPosition(double logicalX, double logicalY, double logicalZ)
        {
            LogicalX = logicalX;
            LogicalY = logicalY;
            LogicalZ = logicalZ;
        }

        public bool Equals(LogicalWorldPosition other)
        {
            return LogicalX.Equals(other.LogicalX)
                && LogicalY.Equals(other.LogicalY)
                && LogicalZ.Equals(other.LogicalZ);
        }

        public override bool Equals(object otherObject)
        {
            return otherObject is LogicalWorldPosition otherPosition && Equals(otherPosition);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hashCode = LogicalX.GetHashCode();
                hashCode = (hashCode * 397) ^ LogicalY.GetHashCode();
                hashCode = (hashCode * 397) ^ LogicalZ.GetHashCode();
                return hashCode;
            }
        }

        public override string ToString()
        {
            return $"({LogicalX:F2}, {LogicalY:F2}, {LogicalZ:F2})";
        }
    }
}
