using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;

namespace AutoUpgradeBuildings
{
    internal class Settings
    {
        private const int HighestLimit = 20;

        private readonly MelonPreferences_Category category;
        private readonly MelonPreferences_Entry<string> enabledEntry;
        private readonly MelonPreferences_Entry<int> buildingLimit;
        private readonly MelonPreferences_Entry<int> roadLimit;
        private readonly HashSet<string> enabled;

        public Settings()
        {
            category = MelonPreferences.CreateCategory("AutoUpgradeBuildings");
            category.SetFilePath(Path.Combine(MelonEnvironment.UserDataDirectory, "AutoUpgradeBuildings.cfg"));
            enabledEntry = category.CreateEntry("EnabledBuildings", "", description: "Comma-separated building identifiers. Set these in the in-game window.");
            buildingLimit = category.CreateEntry("MaxSimultaneousUpgrades", 2, description: "How many non-home buildings may be upgrading at once (1-20).");
            roadLimit = category.CreateEntry("MaxSimultaneousRoadUpgrades", 5, description: "How many road sections may be upgrading at once (1-20).");
            enabled = new HashSet<string>(enabledEntry.Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        }

        public int MaxBuildings
        {
            get => Limit(buildingLimit.Value);
            set => SaveLimit(buildingLimit, value);
        }

        public int MaxRoads
        {
            get => Limit(roadLimit.Value);
            set => SaveLimit(roadLimit, value);
        }

        public bool IsEnabled(string buildingId) => enabled.Contains(buildingId);

        public void SetEnabled(IEnumerable<string> buildingIds, bool on)
        {
            foreach (var id in buildingIds)
            {
                if (on)
                {
                    enabled.Add(id);
                }
                else
                {
                    enabled.Remove(id);
                }
            }

            enabledEntry.Value = string.Join(",", enabled.OrderBy(id => id, StringComparer.Ordinal));
            category.SaveToFile(false);
        }

        private static int Limit(int value) => Mathf.Clamp(value, 1, HighestLimit);

        private void SaveLimit(MelonPreferences_Entry<int> entry, int value)
        {
            entry.Value = Limit(value);
            category.SaveToFile(false);
        }
    }
}
