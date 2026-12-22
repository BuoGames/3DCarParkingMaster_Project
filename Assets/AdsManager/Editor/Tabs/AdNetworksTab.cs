using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Her reklam ağının detaylı kart görünümü: kurulum yöntemi, versiyonlar,
    /// import/update/remove ve doküman linkleri.
    /// </summary>
    public static class AdNetworksTab
    {
        public static VisualElement Build(AdsManagerContext ctx)
        {
            var root = new VisualElement();

            var header = AdsUI.Row("toolbar");
            header.Add(AdsUI.SectionTitle("◈", "Ad Networks"));
            header.Add(AdsUI.Spacer());
            header.Add(AdsUI.Btn("↻ Rescan Project", () => ctx.Rescan?.Invoke(), "btn--ghost"));
            root.Add(header);

            foreach (var def in SdkRegistry.All)
                root.Add(BuildNetworkCard(ctx, def));

            return root;
        }

        private static VisualElement BuildNetworkCard(AdsManagerContext ctx, SdkDefinition def)
        {
            bool installed = ctx.IsInstalled(def.id);
            string latest = ctx.GetLatest(def.id);
            string installedVer = VersionChecker.GetInstalledVersion(def, ctx.Settings);
            bool outdated = installed && VersionChecker.IsOutdated(installedVer, latest);
            bool busy = ctx.IsBusy(def.id);

            var card = AdsUI.Card();
            if (installed) card.AddToClassList(outdated ? "sdk-card--update" : "sdk-card--installed");

            // Üst satır
            var top = AdsUI.Row();
            top.style.alignItems = Align.Center;
            top.Add(AdsUI.IconTile(def, 44));

            var info = new VisualElement();
            info.AddToClassList("sdk-card__info");
            info.Add(AdsUI.Text(def.displayName, "sdk-card__name"));
            info.Add(AdsUI.Text(def.packageLabel, "sdk-card__pkg"));
            top.Add(info);

            top.Add(AdsUI.Spacer());
            top.Add(AdsUI.Pill(installed ? "Installed" : "Not Installed", installed));
            card.Add(top);

            card.Add(AdsUI.Divider());

            // Detay satırı
            var detail = AdsUI.Row();
            detail.style.alignItems = Align.Center;

            detail.Add(KeyVal("Kurulum", InstallMethodText(def)));
            detail.Add(KeyVal("Kurulu", installed ? (string.IsNullOrEmpty(installedVer) ? "✓" : "v" + installedVer) : "—"));
            detail.Add(KeyVal("Son Sürüm", string.IsNullOrEmpty(latest) ? "—" : "v" + latest));
            if (def.isMediationManager) detail.Add(AdsUI.Chip("Mediation Manager"));
            if (def.isAdapter) detail.Add(AdsUI.Chip("Adapter"));

            detail.Add(AdsUI.Spacer());

            // Aksiyonlar
            if (busy)
            {
                detail.Add(AdsUI.Chip(ctx.BusyText(def.id) ?? "...", "chip--version"));
            }
            else
            {
                if (!installed)
                {
                    if (def.CanAutoInstall)
                        detail.Add(Space(AdsUI.Btn("⬇ Import", () => SdkCardFactory.Install(ctx, def), "btn--blue")));
                    else
                        detail.Add(Space(AdsUI.Btn("↗ Open Page", () => SdkInstaller.OpenPage(def), "btn--ghost")));
                }
                else
                {
                    if (outdated)
                        detail.Add(Space(AdsUI.Btn("⬇ Update", () => SdkCardFactory.Install(ctx, def), "btn--purple")));

                    if (def.installMethod == InstallMethod.UnityPackageManager && !string.IsNullOrEmpty(def.upmPackageId))
                        detail.Add(Space(AdsUI.Btn("🗑 Remove", () => Remove(ctx, def), "btn--danger")));
                }

                if (!string.IsNullOrEmpty(def.docsUrl))
                    detail.Add(AdsUI.Btn("ⓘ Docs", () => Application.OpenURL(def.docsUrl), "btn--icon"));
            }

            card.Add(detail);
            return card;
        }

        private static VisualElement Space(VisualElement e)
        {
            e.style.marginRight = 6;
            return e;
        }

        private static VisualElement KeyVal(string key, string val)
        {
            var col = new VisualElement();
            col.style.marginRight = 22;
            col.Add(AdsUI.Text(key, "muted"));
            var v = AdsUI.Text(val);
            v.style.fontSize = 13;
            v.style.unityFontStyleAndWeight = FontStyle.Bold;
            col.Add(v);
            return col;
        }

        private static string InstallMethodText(SdkDefinition def)
        {
            switch (def.installMethod)
            {
                case InstallMethod.UnityPackageManager: return "Package Manager";
                case InstallMethod.DownloadUnityPackage: return ".unitypackage";
                default: return "Manuel";
            }
        }

        private static void Remove(AdsManagerContext ctx, SdkDefinition def)
        {
            if (!EditorUtility.DisplayDialog("Paketi Kaldır",
                    $"{def.displayName} ({def.upmPackageId}) kaldırılsın mı?", "Kaldır", "Vazgeç"))
                return;

            ctx.SetBusy(def.id, "Kaldırılıyor...");
            ctx.RefreshCurrentTab?.Invoke();
            SdkInstaller.RemoveUpm(def.upmPackageId, ok =>
            {
                ctx.SetBusy(def.id, null);
                EditorApplication.delayCall += () =>
                {
                    ctx.Installed = SdkDetector.ScanAll();
                    ctx.RefreshCurrentTab?.Invoke();
                };
            });
        }
    }
}
