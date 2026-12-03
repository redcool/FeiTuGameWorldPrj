using System;
using System.Collections.Generic;
using PowerUtilities.AICode.CsvBinaryTable.Serialization;
using PowerUtilities.AICode.CsvBinaryTable.Table;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Exploration
{
    /// <summary>
    /// 可搜刮物资点单行强类型数据（来源：ScavengeLootTable.csv → ScavengeLootTable.bytes）。
    /// </summary>
    public readonly struct ScavengeLootTableRow
    {
        public int LootId { get; }
        public string LootDisplayName { get; }
        public int HighEntropyAlloyReward { get; }
        public string FlavorNote { get; }

        public ScavengeLootTableRow(
            int lootId,
            string lootDisplayName,
            int highEntropyAlloyReward,
            string flavorNote)
        {
            LootId = lootId;
            LootDisplayName = lootDisplayName;
            HighEntropyAlloyReward = highEntropyAlloyReward;
            FlavorNote = flavorNote;
        }
    }

    /// <summary>
    /// 运行期搜刮物资二进制表仓库，提供 O(1) 编号查表。
    /// </summary>
    public sealed class ScavengeLootTableRepository
    {
        private readonly Dictionary<int, ScavengeLootTableRow> rowsByLootId =
            new Dictionary<int, ScavengeLootTableRow>();

        public int LoadedRowCount => rowsByLootId.Count;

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
            rowsByLootId.Clear();

            for (int rowIndex = 0; rowIndex < decodedTable.RowCount; rowIndex++)
            {
                BinaryDataRow row = decodedTable.Rows[rowIndex];
                ScavengeLootTableRow typedRow = new ScavengeLootTableRow(
                    lootId: row.GetInt32("id"),
                    lootDisplayName: row.GetString("lootDisplayName"),
                    highEntropyAlloyReward: row.GetInt32("highEntropyAlloyReward"),
                    flavorNote: row.GetString("flavorNote"));

                rowsByLootId[typedRow.LootId] = typedRow;
            }
        }

        public bool TryGetLootRow(int lootId, out ScavengeLootTableRow lootRow)
        {
            return rowsByLootId.TryGetValue(lootId, out lootRow);
        }
    }
}
