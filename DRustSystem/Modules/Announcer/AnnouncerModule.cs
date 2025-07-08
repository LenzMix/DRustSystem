using SDG.Unturned;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DRustSystem.Modules.Announcer
{
    public class AnnouncerModule
    {
        public Coroutine AnnounceTimer = null;
        public List<AnnounceMessage> Messages = null;

        public AnnouncerModule() 
        {
            Messages = Plugin.Instance.Configuration.Instance.AnnouncerMessages;
            AnnounceTimer = Plugin.Instance.StartCoroutine(AnnounceTime());
            Rocket.Core.Logging.Logger.Log("Announce Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            Plugin.Instance.StopCoroutine(AnnounceTimer);
            Messages = null;
            Rocket.Core.Logging.Logger.Log("Announce Subsystem unloaded", ConsoleColor.Blue);
        }

        public IEnumerator AnnounceTime()
        {
            float second = Plugin.Instance.Configuration.Instance.AnnouncerTimer;
            if (second <= 0 || Messages is null || Messages.Count <= 0) yield break;
            System.Random random = new System.Random();
            while (true)
            {
                int i = random.Next(0, Messages.Count);
                foreach (SteamPlayer sp in Provider.clients)
                {
                    ChatManager.serverSendMessage(Messages[i].text, Color.yellow, null, sp, EChatMode.SAY, Messages[i].image, true);
                }
                yield return new WaitForSeconds(second);
            }
        }
    }
}
