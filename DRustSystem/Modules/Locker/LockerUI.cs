using DRustSystem.Component;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Modules.Locker
{
    public class LockerUI
    {
        internal void OnUI(Player player, string buttonName)
        {
            if (!player.GetComponent<LockerComponent>().isUI) return;
            if (buttonName == "cirlce_close_button" || buttonName == "codelock_close_button")
            {
                Plugin.Instance.lockerModule.CloseUI(player);
                return;
            }
            if (player.GetComponent<LockerComponent>().instanceID == uint.MaxValue) return;
            if (player.GetComponent<LockerComponent>().isCodeLock)
            {
                if (buttonName.Contains("codelock_number_button_"))
                {
                    int i = Convert.ToInt32(buttonName.Replace("codelock_number_button_", ""));
                    Plugin.Instance.lockerModule.AddNumber(player, i);
                    return;
                }
                if (buttonName == "codelock_clear_button")
                {
                    int i = Convert.ToInt32(buttonName.Replace("codelock_number_button_", ""));
                    Plugin.Instance.lockerModule.ClearNumber(player);
                    return;
                }
            }
            else
            {
                StorageItem item = Plugin.Instance.lockerModule.storages.Find(x => x.instanceID == player.GetComponent<LockerComponent>().instanceID);
                if (item == null)
                {
                    Plugin.Instance.lockerModule.CloseUI(player);
                    return;
                }
                if (buttonName == "cirlce_horn_button" && item.lockItemType == ELockItemType.door)
                {
                    EffectManager.sendEffect(Plugin.Instance.lockerModule.config.HornEffectID, 5, item.pos);
                    Plugin.Instance.lockerModule.CloseUI(player);
                    return;
                }
                if (buttonName == "cirlce_lockdrop_button" && item.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))
                {
                    Plugin.Instance.lockerModule.DropLock(player, item.instanceID);
                    Plugin.Instance.lockerModule.CloseUI(player);
                    return;
                }
                if (buttonName == "cirlce_codelock_button" && item.lockType == ELockType.codelock)
                {
                    Plugin.Instance.lockerModule.TryCode(player);
                    return;
                }
                if (buttonName == "cirlce_codelockunlog_button" && item.lockType == ELockType.codelock && item.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))
                {
                    Plugin.Instance.lockerModule.storages.Find(x => x.instanceID == player.GetComponent<LockerComponent>().instanceID).players.RemoveAll(x => x == player.channel.owner.playerID.steamID.m_SteamID);
                    Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLocker(Plugin.Instance.lockerModule.storages.Find(x => x.instanceID == player.GetComponent<LockerComponent>().instanceID)));
                    Plugin.Instance.lockerModule.CloseUI(player);
                    return;
                }
            }
        }
    }
}
