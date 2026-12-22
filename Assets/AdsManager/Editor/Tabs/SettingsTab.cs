using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Genel ayarlar: test modu, build, platformlar, test cihazları, gizlilik izinleri.
    /// </summary>
    public static class SettingsTab
    {
        public static VisualElement Build(AdsManagerContext ctx)
        {
            var s = ctx.Settings;
            var root = new VisualElement();
            root.Add(AdsUI.SectionTitle("⚙", "Settings"));

            // --- Genel ---
            var general = AdsUI.Card();
            general.Add(AdsUI.Text("Genel", "card__title"));
            general.Add(AdsUI.Divider());

            general.Add(AdsUI.LabeledToggle("Test Mode (tüm ağlar test reklamı gösterir)", s.testMode,
                v => { s.testMode = v; ctx.Save(); }));
            general.Add(AdsUI.LabeledEnum("Build Type", s.buildType, v => { s.buildType = v; ctx.Save(); }));
            general.Add(AdsUI.LabeledToggle("Pencere açılınca güncellemeleri kontrol et", s.autoCheckUpdates,
                v => { s.autoCheckUpdates = v; ctx.Save(); }));

            var platRow = AdsUI.Row();
            platRow.style.marginTop = 4;
            var and = new Toggle("Android") { value = s.targetAndroid };
            and.RegisterValueChangedCallback(e => { s.targetAndroid = e.newValue; ctx.Save(); });
            and.style.marginRight = 16;
            var ios = new Toggle("iOS") { value = s.targetIOS };
            ios.RegisterValueChangedCallback(e => { s.targetIOS = e.newValue; ctx.Save(); });
            platRow.Add(and); platRow.Add(ios);
            general.Add(platRow);
            root.Add(general);

            // --- Gizlilik / İzinler ---
            var privacy = AdsUI.Card();
            privacy.Add(AdsUI.Text("Gizlilik & İzinler", "card__title"));
            privacy.Add(AdsUI.Divider());
            privacy.Add(AdsUI.LabeledToggle("GDPR / UMP onayı iste (Avrupa)", s.requestConsentGDPR,
                v => { s.requestConsentGDPR = v; ctx.Save(); }));
            privacy.Add(AdsUI.LabeledToggle("App Tracking Transparency iste (iOS 14+)", s.requestATTiOS,
                v => { s.requestATTiOS = v; ctx.Save(); }));
            root.Add(privacy);

            // --- Test cihazları ---
            var devices = AdsUI.Card();
            var devHead = AdsUI.Row("card__header");
            devHead.Add(AdsUI.Text("Test Cihazları", "card__title"));
            devHead.Add(AdsUI.Spacer());
            devHead.Add(AdsUI.Btn("＋ Ekle", () =>
            {
                if (s.testDeviceIds == null) s.testDeviceIds = new List<string>();
                s.testDeviceIds.Add("");
                ctx.Save(); ctx.RefreshCurrentTab?.Invoke();
            }, "btn--ghost", "btn--small"));
            devices.Add(devHead);

            if (s.testDeviceIds == null) s.testDeviceIds = new List<string>();
            if (s.testDeviceIds.Count == 0)
            {
                devices.Add(AdsUI.Text("Logcat/konsolda görünen test cihazı ID'lerini buraya ekle.", "muted"));
            }
            else
            {
                for (int i = 0; i < s.testDeviceIds.Count; i++)
                {
                    int idx = i;
                    var row = AdsUI.Row();
                    row.style.alignItems = Align.Center;
                    row.style.marginBottom = 4;
                    var tf = new TextField { value = s.testDeviceIds[idx] };
                    tf.style.flexGrow = 1;
                    AdsUI.SetPlaceholder(tf, "örn. 2077ef9a63d2b398840261c8221a0c9b");
                    tf.RegisterValueChangedCallback(e => { s.testDeviceIds[idx] = e.newValue; ctx.Save(); });
                    row.Add(tf);
                    var del = AdsUI.Btn("🗑", () =>
                    {
                        s.testDeviceIds.RemoveAt(idx);
                        ctx.Save(); ctx.RefreshCurrentTab?.Invoke();
                    }, "btn--danger", "btn--small");
                    del.style.marginLeft = 4;
                    row.Add(del);
                    devices.Add(row);
                }
            }
            root.Add(devices);

            // --- Ayar dosyası ---
            var assetCard = AdsUI.Card();
            assetCard.Add(AdsUI.Text("Ayar Dosyası", "card__title"));
            assetCard.Add(AdsUI.Divider());
            var of = new ObjectField("AdsManagerSettings") { objectType = typeof(AdsManagerSettings), value = s };
            of.SetEnabled(false);
            assetCard.Add(of);
            var row2 = AdsUI.Row();
            row2.style.marginTop = 6;
            row2.Add(AdsUI.Btn("Ayar dosyasını seç", () =>
            {
                Selection.activeObject = s;
                EditorGUIUtility.PingObject(s);
            }, "btn--ghost"));
            assetCard.Add(row2);
            root.Add(assetCard);

            return root;
        }
    }
}
