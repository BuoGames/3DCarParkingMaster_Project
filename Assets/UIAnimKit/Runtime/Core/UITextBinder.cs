using System;
using TMPro;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Text ve TMP_Text'e yazmak için tek seferlik delegate üretir.
    /// Doğrudan tipli erişim kullanır (reflection yok): IL2CPP "Managed Stripping" özelliği silemez, mobil build'de güvenlidir.
    /// </summary>
    internal static class UITextBinder
    {
        public static Action<string> Bind(Graphic g)
        {
            if (g == null) return null;

            var tmp = g as TMP_Text;
            if (tmp != null) return s => tmp.text = s;

            var legacy = g as Text;
            if (legacy != null) return s => legacy.text = s;

            return null;
        }

        public static void Set(Action<string> setter, string value)
        {
            if (setter != null && value != null) setter(value);
        }
    }
}
