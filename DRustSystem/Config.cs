
using Rocket.API;
using System.Collections.Generic;
using UnityEngine;

namespace DRustSystem
{
    public class Config : IDefaultable, IRocketPluginConfiguration
    {
        public void LoadDefaults()
        {
            this.DBIP = "185.24.55.228";
            this.DBDatabase = "2222";
            this.DBPassword = "1111";
            this.DBUser = "3333";
            this.DBPort = "3306";

            this.LinkImage = "Введи ссылку на картинку";
            this.LinkVK = "Введи ссылку на ВК";
            this.LinkDiscord = "Введи ссылку на Discord";
            this.LinkStore = "Введи ссылку на магазин";
            this.LinkImageLoader = "http://tvoya-mama.ru/images/";

            this.AnnouncerTimer = 120;
            this.AnnouncerMessages = new List<AnnounceMessage>
            {
                new AnnounceMessage
                {
                    text = "[СуперТест] МегаПердёж",
                    image = "Https://pornhub.com"
                }
            };

            this.DeadPackID = 1000;
            this.DeadPackLifeTime = 3600f;
            this.sleeperID = 1000;

            this.isVanilla = true;

            this.HUDID = 1001;
            this.HUDKey = 100;

            this.StackID = 1002;
            this.StackKey = 101;
        }

        public string DBIP;
        public string DBUser;
        public string DBPassword;
        public string DBDatabase;
        public string DBPort;

        public string LinkImage;
        public string LinkVK;
        public string LinkDiscord;
        public string LinkStore;

        public string LinkImageLoader;

        public ushort DeadPackID = 1000;
        public float DeadPackLifeTime = 3600f;

        public ushort HUDID;
        public short HUDKey;

        public ushort StackID;
        public short StackKey;

        public bool isVanilla;

        public float AnnouncerTimer;
        public List<AnnounceMessage> AnnouncerMessages;
        public ushort sleeperID;
    }

    public class AnnounceMessage
    {
        public string text;
        public string image;
    }
}