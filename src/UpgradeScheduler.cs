using System.Collections.Generic;
using MelonLoader;

namespace AutoUpgradeBuildings
{
    internal class UpgradeScheduler
    {
        private readonly Settings settings;
        private readonly MelonLogger.Instance log;
        private readonly List<Building> ready = new List<Building>();
        private readonly Dictionary<string, int> reserved = new Dictionary<string, int>();

        public UpgradeScheduler(Settings settings, MelonLogger.Instance log)
        {
            this.settings = settings;
            this.log = log;
        }

        public void Run(ResourceManager resources)
        {
            ready.Clear();
            reserved.Clear();
            var freeSlots = settings.MaxSimultaneousUpgrades;

            foreach (var building in resources.allBuildingsRO)
            {
                if (building == null || building.buildingUpgradeInfo == null)
                {
                    continue;
                }

                var info = building.buildingUpgradeInfo;
                var requirement = info.upgradeRequirement;
                if (requirement == null || requirement.upgradedPrefab == null)
                {
                    continue;
                }

                if (info.isUpgrading)
                {
                    // The game does not reserve materials for running upgrades. Counting their full cost
                    // stops several buildings from starting on the same stock.
                    Reserve(CostOf(building));
                    if (!requirement.autoUpgrade)
                    {
                        freeSlots--;
                    }
                }
                else if (!requirement.autoUpgrade && info.canUpgradeNow && settings.IsEnabled(building.buildingDataRecordName))
                {
                    ready.Add(building);
                }
            }

            foreach (var building in ready)
            {
                if (freeSlots <= 0)
                {
                    return;
                }

                var cost = CostOf(building);
                if (!SettingsManager.cstmEnableFreeBuildings && !CanAfford(resources, cost))
                {
                    continue;
                }

                building.UpgradeBuilding();
                if (building.isUpgrading)
                {
                    Reserve(cost);
                    freeSlots--;
                    log.Msg($"Upgrading {building.displayName}");
                }
            }
        }

        private static Dictionary<Item, int> CostOf(Building building) =>
            building is SplineRoadBuilding road
                ? road.GetUpgradeMaterialCosts()
                : building.buildingUpgradeInfo.upgradeRequirement.GetMaterialCosts();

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

        private void Reserve(Dictionary<Item, int> cost)
        {
            foreach (var material in cost)
            {
                reserved.TryGetValue(material.Key.name, out var current);
                reserved[material.Key.name] = current + material.Value;
            }
        }
    }
}
