using System;
using System.Collections.Generic;
using PowerUtilities.AICode.CsvBinaryTable.Serialization;
using PowerUtilities.AICode.CsvBinaryTable.Table;
using UnityEngine;

namespace FeiTuGameWorld.Combat.DataTables
{
    /// <summary>
    /// 敌人战斗数值表单行强类型数据（来源：EnemyCombatTable.csv → EnemyCombatTable.bytes）。
    /// </summary>
    public readonly struct EnemyCombatTableRow
    {
        public int EnemyId { get; }
        public string EnemyDisplayName { get; }
        public int MaxHealth { get; }
        public int AttackPower { get; }
        public int DefencePower { get; }
        public float DetectionRadiusMeters { get; }
        public float AttackWindupSeconds { get; }
        public bool IsBoss { get; }
        public int DropHighEntropyAlloy { get; }

        public EnemyCombatTableRow(
            int enemyId,
            string enemyDisplayName,
            int maxHealth,
            int attackPower,
            int defencePower,
            float detectionRadiusMeters,
            float attackWindupSeconds,
            bool isBoss,
            int dropHighEntropyAlloy)
        {
            EnemyId = enemyId;
            EnemyDisplayName = enemyDisplayName;
            MaxHealth = maxHealth;
            AttackPower = attackPower;
            DefencePower = defencePower;
            DetectionRadiusMeters = detectionRadiusMeters;
            AttackWindupSeconds = attackWindupSeconds;
            IsBoss = isBoss;
            DropHighEntropyAlloy = dropHighEntropyAlloy;
        }
    }

    /// <summary>
    /// 运行期敌人二进制数据表仓库。
    /// 启动时从 EnemyCombatTable.bytes 一次性解码并构建 O(1) 字典索引，运行期零字符串解析。
    /// </summary>
    public sealed class EnemyCombatTableRepository
    {
        private readonly Dictionary<int, EnemyCombatTableRow> rowsByEnemyId =
            new Dictionary<int, EnemyCombatTableRow>();

        public int LoadedRowCount => rowsByEnemyId.Count;

        public void LoadFromTextAsset(TextAsset binaryTableAsset)
        {
            if (binaryTableAsset == null)
            {
                throw new ArgumentNullException(nameof(binaryTableAsset));
            }

            LoadFromBinaryBytes(binaryTableAsset.bytes);
        }

        public void LoadFromBinaryBytes(byte[] binaryBytes)
        {
            BinaryDataTable decodedTable = BinaryTableDeserializer.Deserialize(binaryBytes);
            rowsByEnemyId.Clear();

            for (int rowIndex = 0; rowIndex < decodedTable.RowCount; rowIndex++)
            {
                BinaryDataRow row = decodedTable.Rows[rowIndex];
                EnemyCombatTableRow typedRow = new EnemyCombatTableRow(
                    enemyId: row.GetInt32("id"),
                    enemyDisplayName: row.GetString("enemyDisplayName"),
                    maxHealth: row.GetInt32("maxHealth"),
                    attackPower: row.GetInt32("attackPower"),
                    defencePower: row.GetInt32("defencePower"),
                    detectionRadiusMeters: row.GetFloat32("detectionRadiusMeters"),
                    attackWindupSeconds: row.GetFloat32("attackWindupSeconds"),
                    isBoss: row.GetBoolean("isBoss"),
                    dropHighEntropyAlloy: row.GetInt32("dropHighEntropyAlloy"));

                rowsByEnemyId[typedRow.EnemyId] = typedRow;
            }
        }

        public bool TryGetEnemyRow(int enemyId, out EnemyCombatTableRow enemyRow)
        {
            return rowsByEnemyId.TryGetValue(enemyId, out enemyRow);
        }
    }
}
