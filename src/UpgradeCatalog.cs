using System.Collections.Generic;
using System.Linq;

namespace AutoUpgradeBuildings
{
    internal class UpgradeOption
    {
        public string Id;
        public string Name;
        public string UpgradedName;
        public int Tier;
        public int UpgradedTier;
        public string Category;
        public int CountInTown;
    }

    internal static class UpgradeCatalog
    {
        public static List<UpgradeOption> Load(ResourceManager resources)
        {
            var counts = resources.allBuildingsRO
                .Where(b => b != null && b.buildingDataRecordName != null)
                .GroupBy(b => b.buildingDataRecordName)
                .ToDictionary(g => g.Key, g => g.Count());

            var options = new List<UpgradeOption>();
            foreach (var data in GlobalAssets.buildingSetupData.buildingData)
            {
                var prefab = data.prefabEntries?.Select(e => e.PREFAB()).FirstOrDefault(p => p != null);
                var info = prefab == null ? null : prefab.GetComponent<BuildingUpgradeInfo>();
                var requirement = info == null ? null : info.upgradeRequirement;
                if (requirement == null || requirement.autoUpgrade || requirement.upgradedPrefab == null)
                {
                    continue;
                }

                var current = prefab.GetComponent<Building>();
                var upgraded = requirement.upgradedPrefab.GetComponent<Building>();
                // A bridge has no upgrade in the game: BridgeBuilding.UpgradeInternal only sets a flag that is never cleared.
                if (current == null || upgraded == null || current is SplineRoadBuilding || current is BridgeBuilding)
                {
                    continue;
                }

                counts.TryGetValue(data.identifier, out var count);
                options.Add(new UpgradeOption
                {
                    Id = data.identifier,
                    Name = NameOf(data.identifier),
                    UpgradedName = NameOf(upgraded.buildingDataRecordName),
                    Tier = current.tier,
                    UpgradedTier = upgraded.tier,
                    Category = CategoryOf(data),
                    CountInTown = count
                });
            }

            AddRoads(resources, options);
            return options.OrderBy(o => o.Category).ThenBy(o => o.Name).ThenBy(o => o.Tier).ToList();
        }

        private static void AddRoads(ResourceManager resources, List<UpgradeOption> options)
        {
            var inTown = resources.splineRoadsRO.Where(RoadUpgrades.IsUpgradeable).ToList();
            var buildable = GlobalAssets.buildingSetupData.buildingData
                .SelectMany(d => d.prefabEntries ?? new List<BuildingPrefabEntry>())
                .Select(e => e.PREFAB())
                .Where(p => p != null)
                .Select(p => p.GetComponent<SplineRoadContainer>())
                .Where(r => r != null && RoadUpgrades.HasUpgrade(RoadUpgrades.BuildingOf(r)));

            foreach (var road in inTown.Where(r => !r.IsUpgrading()).Concat(buildable))
            {
                var building = RoadUpgrades.BuildingOf(road);
                var id = building.buildingDataRecordName;
                var nextId = RoadUpgrades.NextTierId(road);
                if (nextId == null || options.Any(o => o.Id == id))
                {
                    continue;
                }

                options.Add(new UpgradeOption
                {
                    Id = id,
                    Name = NameOf(id),
                    UpgradedName = NameOf(nextId),
                    Tier = building.tier,
                    UpgradedTier = building.tier + 1,
                    Category = CategoryOf(GlobalAssets.buildingSetupData.GetBuildingData(id)),
                    CountInTown = inTown.Count(r => RoadUpgrades.BuildingOf(r).buildingDataRecordName == id)
                });
            }
        }

        private static string NameOf(string id) => Translate("BuildersData_DisplayName_" + id) ?? id;

        private static string CategoryOf(BuildingData data)
        {
            var tag = data.GetCategoryString();
            return (tag == null ? null : Translate(tag)) ?? "Other";
        }

        private static string Translate(string tag) =>
            I2.Loc.LocalizationManager.TryGetTranslation(tag, out var text) && !string.IsNullOrEmpty(text) ? text : null;
    }
}
