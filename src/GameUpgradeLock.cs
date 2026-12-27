using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace AutoUpgradeBuildings
{
    internal readonly struct GameUpgradeLock
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo LockIcon = typeof(UITopBar).GetField("lockAutoUpgradesIcon", Hidden);
        private static readonly FieldInfo UnlockIcon = typeof(UITopBar).GetField("unlockAutoUpgradesIcon", Hidden);

        private readonly Image locked;
        private readonly Image unlocked;

        public GameUpgradeLock(UITopBar topBar)
        {
            TopBar = topBar;
            locked = (Image)LockIcon.GetValue(topBar);
            unlocked = (Image)UnlockIcon.GetValue(topBar);
        }

        public UITopBar TopBar { get; }

        // UITopBar.autoUpgradesLocked reads false whenever the HUD is hidden, so read the icon's own state.
        public bool IsLocked => locked.gameObject.activeSelf;

        public RectTransform VisibleIcon => (IsLocked ? locked : unlocked).rectTransform;
    }
}
