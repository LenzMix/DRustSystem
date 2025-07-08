using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Helpers
{
    public static class IconHelper
    {
        public static string GetIcon(ushort id, string link)
        {
            return "http://" + string.Format("{1}/{0}.png", (object)id, link);
        }
    }
}
