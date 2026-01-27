using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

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
            barricadeData = null;
            drop = null;

            try
            {
                var origin = player.look.aim.position;
                var dir = player.look.aim.forward;

                // Иногда манекен не ловится чисто на INTERACT — добавим обычный слой баррикад.
                int mask = RayMasks.BARRICADE | RayMasks.BARRICADE_INTERACT;

                if (Physics.Raycast(new Ray(origin, dir), out RaycastHit hit, 5f, mask, QueryTriggerInteraction.Collide))
                {
                    Transform t = hit.transform;

                    // Если попали в дверь — нормализуем на её трансформ (но всё равно возьмём root)
                    var door = t.GetComponentInParent<InteractableDoor>();
                    if (door != null) t = door.transform;

                    // КЛЮЧ: ищем дроп по корню
                    Transform root = t.root;

                    // Пробуем от root; если вдруг объект вложен нестандартно — поднимемся по цепочке
                    drop = BarricadeManager.FindBarricadeByRootTransform(root);
                    if (drop == null)
                    {
                        // Fallback: поднимаемся родитель за родителем, пока не найдём
                        for (Transform p = t; drop == null && p != null; p = p.parent)
                            drop = BarricadeManager.FindBarricadeByRootTransform(p);
                    }

                    if (drop != null)
                    {
                        barricadeData = drop.GetServersideData();
                        return drop.model; // это и есть нужный корневой Transform (узел "1408" в твоём дампе)
                    }
                }
            }
            catch { /* ignore */ }

            return null;
        }

        /*public static Transform GetBarricadeTransform(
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
                    InteractableDoor door = transform.GetComponentInParent<InteractableDoor>();
                    if (door != null)
                    {
                        transform = door.transform;
                    }

                    drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                    if (drop != null)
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
        }*/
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

        public static BarricadeDrop GetBarricadeByInstanceID(uint instanceID)
        {
            foreach (var region in BarricadeManager.regions)
            {
                BarricadeDrop drop = region.drops.Find(x => x.instanceID == instanceID);
                if (drop != null) return drop;
            }
            return null;
        }

        public static BarricadeDrop GetBarricadeByInstanceID(uint instanceID, Vector3 nearPos, float radius = 50f)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> coords = new List<RegionCoordinate>();

            BarricadeManager.getBarricadesInRadius(nearPos, radius, coords, transforms);

            foreach (var t in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(t);
                if (drop != null && drop.instanceID == instanceID)
                {
                    return drop;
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
