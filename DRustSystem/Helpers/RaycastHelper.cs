using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DRustSystem.Helpers
{
    public class RaycastHelper
    {
        public static StructureDrop FindStructureDropByPosition(Guid assetGuid, Vector3 point)
        {
            List<RegionCoordinate> regions = new List<RegionCoordinate>();
            Regions.getRegionsInRadius(point, 0.1f, regions);

            List<Transform> results = new List<Transform>();
            StructureManager.getStructuresInRadius(point, 0.1f, regions, results);

            foreach (Transform result in results)
            {
                StructureDrop structureDrop = StructureManager.FindStructureByRootTransform(result);
                StructureData structureData = structureDrop.GetServersideData();

                if (structureData.point == point && structureDrop.asset.GUID == assetGuid)
                {
                    return structureDrop;
                }
            }

            return null;
        }
        public static Transform GetBarricadeTransform(
          Player player,
          out BarricadeData barricadeData,
          out BarricadeDrop drop)
        {
            barricadeData = (BarricadeData)null;
            drop = (BarricadeDrop)null;
            try
            {
                RaycastHit hitInfo;
                if (Physics.Raycast(new Ray(player.look.aim.position, player.look.aim.forward), out hitInfo, 5f, RayMasks.BARRICADE_INTERACT))
                {
                    Transform transform = hitInfo.transform;
                    //InteractableDoor component = hitInfo.transform.GetComponent<InteractableDoor>();
                    //if ((Object)component != (Object)null)
                    //    transform = component.transform;
                    drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                    if (BarricadeManager.tryGetRegion(transform, out byte _, out byte _, out ushort _, out BarricadeRegion _))
                    {
                        barricadeData = drop.GetServersideData();
                        return drop.model;
                    }
                }
            }
            catch
            {
            }
            return (Transform)null;
        }

        public static Transform GetBarricadeTransformStorage(
          Player player,
          out BarricadeData barricadeData,
          out BarricadeDrop drop)
        {
            barricadeData = null;
            drop = null;
            RaycastHit hit;
            Ray ray = new Ray(player.look.aim.position, player.look.aim.forward);
            RaycastHit hitInfo;
            if (Physics.Raycast(new Ray(player.look.aim.position, player.look.aim.forward), out hitInfo, 5f, RayMasks.BARRICADE_INTERACT))
            {
                Transform transform = hitInfo.transform;
                InteractableStorage component = hitInfo.transform.GetComponent<InteractableStorage>();
                if (component != null)
                    transform = component.transform;
                drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                //if (BarricadeManager.tryGetRegion(transform, out byte _, out byte _, out ushort _, out BarricadeRegion _))
                if (drop != null)
                {
                    barricadeData = drop.GetServersideData();
                    return drop.model;
                }
            }
            return (Transform)null;
        }

        public static Transform GetBarricadeTransformDoor(
          Player player,
          out BarricadeData barricadeData,
          out BarricadeDrop drop)
        {
            barricadeData = (BarricadeData)null;
            drop = (BarricadeDrop)null;
            RaycastHit hitInfo;
            if (Physics.Raycast(new Ray(player.look.aim.position, player.look.aim.forward), out hitInfo, 5f, RayMasks.BARRICADE_INTERACT))
            {
                Transform transform = hitInfo.transform;
                InteractableDoor component = transform.GetComponentInParent<InteractableDoor>();
                if (component != null)
                    transform = component.transform;
                drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                //if (BarricadeManager.tryGetRegion(transform, out byte _, out byte _, out ushort _, out BarricadeRegion _))
                if (drop != null)
                {
                    barricadeData = drop.GetServersideData();
                    return drop.model;
                }
            }
            return null;
        }

        public static Transform GetStructureTransform(Player player, out StructureData structureData, out StructureDrop drop)
        {
            structureData = null;
            drop = null;
            RaycastHit hit;
            Ray ray = new Ray(player.look.aim.position, player.look.aim.forward);
            if (Physics.Raycast(ray, out hit, 3, RayMasks.STRUCTURE_INTERACT))
            {
                drop = StructureManager.FindStructureByRootTransform(hit.transform);
                if (drop != null)
                {
                    structureData = drop.GetServersideData();
                    return drop.model;
                }
            }

            return null;
        }

        public static Transform GetBarricadeTransform(Vector3 position)
        {
            List<Transform> list = new List<Transform>();
            List<RegionCoordinate> regions = new List<RegionCoordinate>();
            Regions.getRegionsInRadius(position, 0.1f, regions);
            BarricadeManager.getBarricadesInRadius(position, 1, regions, list);

            foreach (Transform transform in list)
            {
                if (transform.position == position)
                {
                    return BarricadeManager.FindBarricadeByRootTransform(transform)?.model ?? null;
                }
            }
            return null;
        }

        public static Transform GetStructureTransform(Vector3 position)
        {
            List<Transform> list = new List<Transform>();
            List<RegionCoordinate> regions = new List<RegionCoordinate>();
            Regions.getRegionsInRadius(position, 0.1f, regions);
            StructureManager.getStructuresInRadius(position, 0.1f, regions, list);

            foreach (Transform transform in list)
            {
                if (transform.position == position)
                {
                    return StructureManager.FindStructureByRootTransform(transform)?.model ?? null;
                }
            }

            return null;
        }
        public static bool GetPlayer2PlayerTransform(
          Vector3 PlayerHeadPosition,
          Vector3 line,
          float radius)
        {
            try
            {
                RaycastHit hitInfo;
                return Physics.Raycast(new Ray(PlayerHeadPosition, line), out hitInfo, radius, RayMasks.BLOCK_COLLISION);
            }
            catch
            {
            }
            return (Transform)null;
        }
    }
}
