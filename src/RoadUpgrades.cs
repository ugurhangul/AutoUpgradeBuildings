using System.Linq;
using System.Reflection;

namespace AutoUpgradeBuildings
{
    internal static class RoadUpgrades
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo Prefab = typeof(SplineRoadContainer).GetField("splineRoadPrefab", Hidden);
        private static readonly FieldInfo Tiers = typeof(SplineRoadContainer).GetField("upgradeInfo", Hidden);

        private static readonly FieldInfo Container = typeof(PlaceableSplineRoad).GetField("roadContainerPrefab", Hidden);

        public static SplineRoadContainer ContainerOf(BuildingData data)
        {
            var placeable = data.placeablePrefab == null ? null : data.placeablePrefab.GetComponent<PlaceableSplineRoad>();
            return placeable == null ? null : (SplineRoadContainer)Container.GetValue(placeable);
        }

        public static bool IsUpgradeable(SplineRoadContainer road)
        {
            if (road == null || road.isBeingPlaced || road.splineRoad == null)
            {
                return false;
            }

            // The game makes a road selectable only once it is built. A cancelled preview lives on for a frame.
            var building = BuildingOf(road);
            return building != null && building.GetComponent<SelectableComponent>().enabled && HasUpgrade(building) && (building.isUpgrading || (!road.isUnderConstruction && NextTierId(road) != null));
        }

        public static SplineRoadBuilding BuildingOf(SplineRoadContainer road)
        {
            var spline = road.splineRoad != null ? road.splineRoad : (Spline)Prefab.GetValue(road);
            return spline == null ? null : spline.GetComponent<SplineRoadBuilding>();
        }

        // The game disables the upgrade component of a road once it has been upgraded, but leaves it attached.
        public static bool HasUpgrade(SplineRoadBuilding building)
        {
            var info = building == null ? null : building.GetComponent<BuildingUpgradeInfo>();
            return info != null && info.enabled;
        }

        public static string NextTierId(SplineRoadContainer road)
        {
            var nextTier = BuildingOf(road).tier + 1;
            var tiers = (SplineRoadContainer.UpgradeInfo[])Tiers.GetValue(road);
            return tiers?.Where(t => t.tier == nextTier && !string.IsNullOrEmpty(t.buildingDataRecordName))
                .Select(t => t.buildingDataRecordName)
                .FirstOrDefault();
        }
    }
}
