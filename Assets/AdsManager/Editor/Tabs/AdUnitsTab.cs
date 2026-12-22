using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Reklam birimlerini (ad unit) yönetir: ağ, format, platform ve ID'ler.
    /// </summary>
    public static class AdUnitsTab
    {
        public static VisualElement Build(AdsManagerContext ctx)
        {
            var s = ctx.Settings;
            var root = new VisualElement();

            var header = AdsUI.Row("toolbar");
            header.Add(AdsUI.SectionTitle("▣", "Ad Units"));
            header.Add(AdsUI.Spacer());
            header.Add(AdsUI.Btn("＋ Add Ad Unit", () =>
            {
                s.adUnits.Add(new AdUnit());
                ctx.Save();
                ctx.RefreshCurrentTab?.Invoke();
            }, "btn--purple"));
            root.Add(header);

            if (s.adUnits == null) s.adUnits = new List<AdUnit>();

            if (s.adUnits.Count == 0)
            {
                var empty = AdsUI.Card();
                empty.Add(AdsUI.Text("Henüz reklam birimi yok. 'Add Ad Unit' ile ekleyebilirsin.", "empty"));
                root.Add(empty);
                return root;
            }

            // Ağ seçenekleri (dropdown)
            var netChoices = new List<string>();
            var idByName = new Dictionary<string, string>();
            var nameById = new Dictionary<string, string>();
            foreach (var def in SdkRegistry.All)
            {
                netChoices.Add(def.displayName);
                idByName[def.displayName] = def.id;
                nameById[def.id] = def.displayName;
            }

            for (int i = 0; i < s.adUnits.Count; i++)
            {
                int index = i;
                var unit = s.adUnits[index];
                root.Add(BuildUnitCard(ctx, unit, index, netChoices, idByName, nameById));
            }

            return root;
        }

        private static VisualElement BuildUnitCard(AdsManagerContext ctx, AdUnit unit, int index,
            List<string> netChoices, Dictionary<string, string> idByName, Dictionary<string, string> nameById)
        {
            var s = ctx.Settings;
            var card = AdsUI.Card();
            if (!unit.enabled) card.style.opacity = 0.55f;

            // 1. satır
            var row1 = AdsUI.Row();
            row1.style.alignItems = Align.Center;
            row1.style.marginBottom = 8;

            var enabled = new Toggle { value = unit.enabled };
            enabled.RegisterValueChangedCallback(e => { unit.enabled = e.newValue; ctx.Save(); ctx.RefreshCurrentTab?.Invoke(); });
            enabled.style.marginRight = 6;
            row1.Add(enabled);

            var label = new TextField { value = unit.label };
            label.style.flexGrow = 1;
            label.style.marginRight = 8;
            label.RegisterValueChangedCallback(e => { unit.label = e.newValue; ctx.Save(); });
            row1.Add(label);

            string currentNetName = nameById.TryGetValue(unit.networkId, out var nm) ? nm : netChoices[0];
            var netDd = new DropdownField(netChoices, currentNetName);
            netDd.style.width = 160;
            netDd.style.marginRight = 8;
            netDd.RegisterValueChangedCallback(e =>
            {
                if (idByName.TryGetValue(e.newValue, out var id)) { unit.networkId = id; ctx.Save(); }
            });
            row1.Add(netDd);

            var remove = AdsUI.Btn("🗑", () =>
            {
                s.adUnits.RemoveAt(index);
                ctx.Save();
                ctx.RefreshCurrentTab?.Invoke();
            }, "btn--danger", "btn--small");
            row1.Add(remove);
            card.Add(row1);

            // 2. satır: format + platform
            var row2 = AdsUI.Row();
            row2.style.marginBottom = 8;

            var fmt = new EnumField("Format", unit.format);
            fmt.style.width = 240;
            fmt.style.marginRight = 12;
            fmt.RegisterValueChangedCallback(e => { unit.format = (AdFormat)e.newValue; ctx.Save(); });
            row2.Add(fmt);

            var plat = new EnumField("Platform", unit.platform);
            plat.style.width = 220;
            plat.RegisterValueChangedCallback(e => { unit.platform = (AdPlatform)e.newValue; ctx.Save(); });
            row2.Add(plat);
            card.Add(row2);

            // 3. satır: ID'ler
            card.Add(AdsUI.LabeledText("Live Ad Unit ID", unit.adUnitId, v => { unit.adUnitId = v; ctx.Save(); }, "ca-app-pub-..."));
            card.Add(AdsUI.LabeledText("Test Ad Unit ID", unit.testAdUnitId, v => { unit.testAdUnitId = v; ctx.Save(); }, "test id (opsiyonel)"));

            return card;
        }
    }
}
