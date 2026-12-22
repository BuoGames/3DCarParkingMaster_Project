using System;
using System.Collections.Generic;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Sekmeler arasında paylaşılan durum ve geri çağrımlar.
    /// </summary>
    public class AdsManagerContext
    {
        public AdsManagerSettings Settings;

        /// <summary>id -> projede kurulu mu.</summary>
        public Dictionary<string, bool> Installed = new Dictionary<string, bool>();

        /// <summary>id -> en son yayınlanan sürüm (kontrol edildiyse).</summary>
        public Dictionary<string, string> LatestVersions = new Dictionary<string, string>();

        /// <summary>id -> o an bir işlem (import/update) sürüyor mu + durum metni.</summary>
        public Dictionary<string, string> Busy = new Dictionary<string, string>();

        /// <summary>Aktif sekmeyi yeniden çizer.</summary>
        public Action RefreshCurrentTab;

        /// <summary>Kurulu durumu yeniden tarar + tüm pencereyi tazeler.</summary>
        public Action Rescan;

        /// <summary>Belirtilen id'li sekmeye geçer.</summary>
        public Action<string> SwitchTab;

        public bool IsInstalled(string id) => Installed.TryGetValue(id, out var v) && v;

        public string GetLatest(string id) => LatestVersions.TryGetValue(id, out var v) ? v : null;

        public bool IsBusy(string id) => Busy.ContainsKey(id);

        public string BusyText(string id) => Busy.TryGetValue(id, out var v) ? v : null;

        public void SetBusy(string id, string text)
        {
            if (text == null) Busy.Remove(id);
            else Busy[id] = text;
        }

        public void Save() => AdsManagerSettingsProvider.Save(Settings);
    }
}
