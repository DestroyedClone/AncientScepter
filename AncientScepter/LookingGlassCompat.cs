using LookingGlass.ItemStatsNameSpace;
using RoR2;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace AncientScepter
{
    //Only touched when LookingGlass is installed; NoInlining keeps its types from loading otherwise.
    internal static class LookingGlassCompat
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Init()
        {
            ItemCatalog.availability.CallWhenAvailable(RegisterItemStats);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterItemStats()
        {
            try
            {
                ItemDef itemDef = AncientScepterItem.instance?.ItemDef;
                //Extra stacks only stay (and reduce cooldown) when they aren't rerolled.
                if (!itemDef || itemDef.itemIndex == ItemIndex.None || AncientScepterItem.rerollMode != AncientScepterItem.RerollMode.Disabled) return;

                ItemStatsDef def = new ItemStatsDef();
                def.descriptions.Add("Scepter Skill Cooldown Reduction: ");
                def.valueTypes.Add(ItemStatsDef.ValueType.Utility);
                def.measurementUnits.Add(ItemStatsDef.MeasurementUnits.Percentage);
                //Same as the RecalculateStats hook: cooldownReductionMultAdd += 0.3 per extra stack, R2API divides cooldown by (1 + that).
                def.calculateValuesFlat = count => new List<float> { 1f - 1f / (1f + 0.3f * Math.Max(0, count - 1)) };
                ItemDefinitions.allItemDefinitions[(int)itemDef.itemIndex] = def;
            }
            catch (Exception e)
            {
                AncientScepterMain._logger.LogError("Failed to register LookingGlass item stats: " + e);
            }
        }
    }
}
