using System.Collections.Generic;
using System.Reflection;
using MelonLoader;

namespace AutoUpgradeBuildings
{
    internal class UpgradeScheduler
    {
        private static readonly FieldInfo UpgradeSite =
            typeof(Building).GetField("upgradeBuildSite", BindingFlags.Instance | BindingFlags.NonPublic);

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
                    // The game does not reserve materials for running upgrades. Counting what they still need
                    // stops several buildings from starting on the same stock.
                    Reserve(requirement.GetMaterialCosts(), (BuildSite)UpgradeSite.GetValue(building));
                    if (!requirement.autoUpgrade)
                    {
                        freeSlots--;
                    }
                }
                else if (!requirement.autoUpgrade && !building.isSalvaging && info.canUpgradeNow && settings.IsEnabled(building.buildingDataRecordName))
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

                var cost = building.buildingUpgradeInfo.upgradeRequirement.GetMaterialCosts();
                if (!SettingsManager.cstmEnableFreeBuildings && !CanAfford(resources, cost))
                {
                    continue;
                }

                building.UpgradeBuilding();
                if (building.isUpgrading)
                {
                    Reserve(cost, null);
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

        private void Reserve(Dictionary<Item, int> cost, BuildSite site)
        {
            var delivered = site == null || site.buildSiteResource == null ? null : site.buildSiteResource.storage;
            foreach (var material in cost)
            {
                var missing = material.Value - (delivered == null ? 0 : (int)delivered.GetItemCount(material.Key));
                if (missing <= 0)
                {
                    continue;
                }

                reserved.TryGetValue(material.Key.name, out var current);
                reserved[material.Key.name] = current + missing;
            }
        }
    }
}
