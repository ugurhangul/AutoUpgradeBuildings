using System.Collections.Generic;
using System.Linq;
using MelonLoader;

namespace AutoUpgradeBuildings
{
    internal class UpgradeScheduler
    {
        private readonly Settings settings;
        private readonly MelonLogger.Instance log;
        private readonly Dictionary<string, int> reserved = new Dictionary<string, int>();

        public UpgradeScheduler(Settings settings, MelonLogger.Instance log)
        {
            this.settings = settings;
            this.log = log;
        }

        public void Run(ResourceManager resources)
        {
            ReserveForOpenSites(resources);

            // The game does not list roads in allBuildingsRO.
            var roads = resources.splineRoadsRO.Where(RoadUpgrades.IsUpgradeable).Select(RoadUpgrades.BuildingOf);
            Start(resources, roads.ToList<Building>(), settings.MaxRoads);
            Start(resources, resources.allBuildingsRO.Where(IsUpgradeable).ToList(), settings.MaxBuildings);
        }

        private static bool IsUpgradeable(Building building)
        {
            if (building == null || building.buildingUpgradeInfo == null)
            {
                return false;
            }

            var requirement = building.buildingUpgradeInfo.upgradeRequirement;
            return requirement != null && !requirement.autoUpgrade && requirement.upgradedPrefab != null;
        }

        private void Start(ResourceManager resources, List<Building> buildings, int limit)
        {
            var freeSlots = limit - buildings.Count(b => b.isUpgrading);
            foreach (var building in buildings)
            {
                if (freeSlots <= 0)
                {
                    return;
                }

                if (building.isUpgrading || building.isSalvaging || !building.buildingUpgradeInfo.canUpgradeNow
                    || !settings.IsEnabled(building.buildingDataRecordName))
                {
                    continue;
                }

                var cost = building is SplineRoadBuilding road
                    ? road.GetUpgradeMaterialCosts()
                    : building.buildingUpgradeInfo.upgradeRequirement.GetMaterialCosts();
                if (!SettingsManager.cstmEnableFreeBuildings && !CanAfford(resources, cost))
                {
                    continue;
                }

                building.UpgradeBuilding();
                if (building.isUpgrading)
                {
                    foreach (var material in cost)
                    {
                        Reserve(material.Key, material.Value);
                    }

                    freeSlots--;
                    log.Msg($"Upgrading {building.displayName}");
                }
            }
        }

        private bool CanAfford(ResourceManager resources, Dictionary<Item, int> cost)
        {
            foreach (var material in cost)
            {
                reserved.TryGetValue(material.Key.name, out var alreadyReserved);
                var stock = resources.GetItemInfo(material.Key);
                if (stock == null || stock.unusedCount < (long)material.Value + alreadyReserved)
                {
                    return false;
                }
            }

            return true;
        }

        // The game does not reserve materials for open build sites. Counting what they still need
        // stops several upgrades from starting on the same stock.
        private void ReserveForOpenSites(ResourceManager resources)
        {
            reserved.Clear();
            foreach (var site in resources.buildSiteResourcesRO)
            {
                if (site == null || site.buildSite == null || site.storage == null)
                {
                    continue;
                }

                var data = site.buildSite.constructionData;
                if (data.materialsRequired == null || data.constructionType == ConstructionType.SALVAGE)
                {
                    continue;
                }

                // A build site stores what is still missing as "needed" items and removes them on delivery.
                foreach (var material in data.materialsRequired.Keys)
                {
                    Reserve(material, (int)site.storage.GetItemCount(new Item(material, true)));
                }
            }
        }

        private void Reserve(Item item, int quantity)
        {
            if (quantity <= 0)
            {
                return;
            }

            reserved.TryGetValue(item.name, out var current);
            reserved[item.name] = current + quantity;
        }
    }
}
