/*using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using UnityEngine;

namespace DRustSystem.Helpers
{
    internal static class UIHelpers
    {
        public static void ReceiveUIEffectSetPosition(short key, string childNameOrPath, Vector3 position)
        {
            Type type = typeof(EffectManager);
            FieldInfo info = type.GetField("indexedUIEffects", BindingFlags.NonPublic | BindingFlags.Static);
            Dictionary<short, GameObject> indexedUIEffects = (Dictionary<short, GameObject>)info.GetValue(null);

            if (!indexedUIEffects.TryGetValue(key, out var value))
            {
                UnturnedLog.info("ReceiveUIEffectSetPosition: key {0} not found (childNameOrPath {1})", key, childNameOrPath);
                return;
            }

            if (value == null)
            {
                UnturnedLog.info("ReceiveUIEffectSetPosition: key {0} was destroyed (childNameOrPath {1} url {2})", key, childNameOrPath);
                return;
            }

            Transform transform = value.transform.Find(childNameOrPath);
            if (transform == null)
            {
                transform = value.transform.FindChildRecursive(childNameOrPath);
            }

            if (transform == null)
            {
                UnturnedLog.info("ReceiveUIEffectSetPosition: childNameOrPath \"{0}\" not found (key {1})", childNameOrPath, key);
                return;
            }

            RectTransform rectTransform = transform.GetComponent<RectTransform>();

            if (rectTransform == null)
            {
                UnturnedLog.info("ReceiveUIEffectSetPosition: \"{0}\" does not have an rectTransform component (key {1})", childNameOrPath, key);
            }
            else
            {
                rectTransform.anchoredPosition = position;
            }
        }
        public static void ReceiveUIEffectPlayAnimation(short key, string childNameOrPath, Vector3 position)
        {
            Type type = typeof(EffectManager);
            FieldInfo info = type.GetField("indexedUIEffects", BindingFlags.NonPublic | BindingFlags.Static);
            Dictionary<short, GameObject> indexedUIEffects = (Dictionary<short, GameObject>)info.GetValue(null);

            if (!indexedUIEffects.TryGetValue(key, out var value))
            {
                UnturnedLog.info("ReceiveUIEffectSetPosition: key {0} not found (childNameOrPath {1})", key, childNameOrPath);
                return;
            }

            if (value == null)
            {
                UnturnedLog.info("ReceiveUIEffectSetPosition: key {0} was destroyed (childNameOrPath {1} url {2})", key, childNameOrPath);
                return;
            }

            Transform transform = value.transform.Find(childNameOrPath);
            if (transform == null)
            {
                transform = value.transform.FindChildRecursive(childNameOrPath);
            }

            if (transform == null)
            {
                UnturnedLog.info("ReceiveUIEffectSetPosition: childNameOrPath \"{0}\" not found (key {1})", childNameOrPath, key);
                return;
            }

            RectTransform rectTransform = transform.GetComponent<RectTransform>();

            if (rectTransform == null)
            {
                UnturnedLog.info("ReceiveUIEffectSetPosition: \"{0}\" does not have an rectTransform component (key {1})", childNameOrPath, key);
            }
            else
            {
                rectTransform.anchoredPosition = position;
            }
        }
    }
}
*/