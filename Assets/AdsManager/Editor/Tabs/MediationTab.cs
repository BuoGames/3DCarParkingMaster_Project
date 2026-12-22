using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Mediation ayarları: yönetici ağ seçimi ve adapter durumları.
    /// </summary>
    public static class MediationTab
    {
        public static VisualElement Build(AdsManagerContext ctx)
        {
            var s = ctx.Settings;
            var root = new VisualElement();
            root.Add(AdsUI.SectionTitle("⇄", "Mediation"));

            // --- Yapılandırma kartı ---
            var cfg = AdsUI.Card();
            cfg.Add(AdsUI.Text("Yapılandırma", "card__title"));
            cfg.Add(AdsUI.Divider());

            var enableRow = AdsUI.Row();
            enableRow.style.alignItems = Align.Center;
            enableRow.style.marginBottom = 10;
            enableRow.Add(AdsUI.Text("Enable Mediation"));
            enableRow.Add(AdsUI.Spacer());
            var en = new Toggle { value = s.mediationEnabled };
            en.RegisterValueChangedCallback(e => { s.mediationEnabled = e.newValue; ctx.Save(); ctx.RefreshCurrentTab?.Invoke(); });
            enableRow.Add(en);
            cfg.Add(enableRow);

            // Yönetici ağ dropdown (sadece mediation yöneticisi olabilenler)
            var managerChoices = new List<string>();
            var idByName = new Dictionary<string, string>();
            var nameById = new Dictionary<string, string>();
            foreach (var def in SdkRegistry.All)
            {
                if (!def.isMediationManager) continue;
                managerChoices.Add(def.displayName);
                idByName[def.displayName] = def.id;
                nameById[def.id] = def.displayName;
            }

            var mgrRow = AdsUI.Row();
            mgrRow.style.alignItems = Align.Center;
            mgrRow.Add(AdsUI.Text("Mediation Manager"));
            mgrRow.Add(AdsUI.Spacer());
            string currentName = nameById.TryGetValue(s.mediationManagerId, out var nm)
                ? nm : (managerChoices.Count > 0 ? managerChoices[0] : "");
            var dd = new DropdownField(managerChoices, currentName);
            dd.style.width = 200;
            dd.SetEnabled(s.mediationEnabled);
            dd.RegisterValueChangedCallback(e =>
            {
                if (idByName.TryGetValue(e.newValue, out var id)) { s.mediationManagerId = id; ctx.Save(); }
            });
            mgrRow.Add(dd);
            cfg.Add(mgrRow);
            root.Add(cfg);

            // --- Adapter / ağ durumları ---
            var listCard = AdsUI.Card();
            listCard.Add(AdsUI.Text("Mediation Networks", "card__title"));
            listCard.Add(AdsUI.Divider());

            string managerId = s.mediationManagerId;
            bool managerInstalled = ctx.IsInstalled(managerId);
            if (!managerInstalled)
            {
                string managerName = nameById.TryGetValue(managerId, out var mn) ? mn : managerId;
                var warn = AdsUI.Text($"⚠ Yönetici ağ ({managerName}) kurulu değil. " +
                                      "Mediation için önce onu kur.", "muted");
                warn.style.whiteSpace = WhiteSpace.Normal;
                warn.style.marginBottom = 8;
                listCard.Add(warn);
            }

            foreach (var def in SdkRegistry.All)
            {
                if (def.id == managerId) continue;
                listCard.Add(BuildAdapterRow(ctx, def));
            }

            root.Add(listCard);

            var note = AdsUI.Text(
                "Not: Mediation'da bir ağ 'yönetici' olur (örn. AdMob veya AppLovin MAX), " +
                "diğer ağlar onun adapter'ı olarak eklenir. Adapter kurulumu için ilgili ağın " +
                "'Open Page' linkini kullan; bazıları yöneticinin kendi arayüzünden (ör. MAX Integration Manager) eklenir.",
                "muted");
            note.style.whiteSpace = WhiteSpace.Normal;
            note.style.marginTop = 4;
            root.Add(note);

            return root;
        }

        private static VisualElement BuildAdapterRow(AdsManagerContext ctx, SdkDefinition def)
        {
            bool installed = ctx.IsInstalled(def.id);
            var row = AdsUI.Row("tbl__row");
            row.style.alignItems = Align.Center;

            row.Add(AdsUI.IconTile(def, 28));
            var name = AdsUI.Text("  " + def.displayName);
            name.style.flexGrow = 1;
            name.style.marginLeft = 8;
            row.Add(name);

            row.Add(AdsUI.Pill(installed ? "Installed" : "Not Installed", installed));

            if (!installed)
            {
                var btn = def.CanAutoInstall
                    ? AdsUI.Btn("⬇ Import", () => SdkCardFactory.Install(ctx, def), "btn--blue", "btn--small")
                    : AdsUI.Btn("↗ Open Page", () => SdkInstaller.OpenPage(def), "btn--ghost", "btn--small");
                btn.style.marginLeft = 8;
                row.Add(btn);
            }

            return row;
        }
    }
}
