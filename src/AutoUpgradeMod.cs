using AutoUpgradeBuildings;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(AutoUpgradeMod), "Auto Upgrade Buildings", "1.0.0", "ugurhangul", "https://github.com/ugurhangul/AutoUpgradeBuildings")]
[assembly: MelonGame("Crate Entertainment", "Farthest Frontier")]

namespace AutoUpgradeBuildings
{
    public class AutoUpgradeMod : MelonMod
    {
        private const float SecondsBetweenChecks = 1f;

        private Settings settings;
        private UpgradeScheduler scheduler;
        private SettingsWindow window;
        private float sinceLastCheck;

        public override void OnInitializeMelon()
        {
            settings = new Settings();
            scheduler = new UpgradeScheduler(settings, LoggerInstance);
            window = new SettingsWindow(settings);
        }

        public override void OnLateUpdate()
        {
            var game = UnitySingleton<GameManager>.Instance;
            if (game == null || !GameManager.gameReadyToPlay || game.buildManager == null || game.buildManager.uiTopBar == null)
            {
                return;
            }

            var gameLock = new GameUpgradeLock(game.buildManager.uiTopBar);
            window.Update(game, gameLock);

            sinceLastCheck += Time.deltaTime;
            if (sinceLastCheck < SecondsBetweenChecks)
            {
                return;
            }

            sinceLastCheck = 0f;
            // An upgrade would take defences out of a raid, and a town centre upgrade cancels the town bell.
            if (!gameLock.IsLocked && !game.combatManager.villageAttackAwareness.isVillageAttackAware)
            {
                scheduler.Run(game.resourceManager);
            }
        }
    }
}
