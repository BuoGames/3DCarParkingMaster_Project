using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Bir SDK satırı/kartı üretir (Dashboard ve Ad Networks sekmelerinde kullanılır).
    /// Durum rozeti, versiyon, import/update butonlarını içerir.
    /// </summary>
    public static class SdkCardFactory
    {
        public static VisualElement Build(AdsManagerContext ctx, SdkDefinition def)
        {
            bool installed = ctx.IsInstalled(def.id);
            string latest = ctx.GetLatest(def.id);
            string installedVer = VersionChecker.GetInstalledVersion(def, ctx.Settings);
            bool outdated = installed && !string.IsNullOrEmpty(installedVer) &&
                            !string.IsNullOrEmpty(latest) && VersionChecker.IsOutdated(installedVer, latest);
            bool busy = ctx.IsBusy(def.id);

            var card = new VisualElement();
            card.AddToClassList("sdk-card");
            if (installed) card.AddToClassList(outdated ? "sdk-card--update" : "sdk-card--installed");

            // İkon
            card.Add(AdsUI.IconTile(def));

            // İsim + paket
            var info = new VisualElement();
            info.AddToClassList("sdk-card__info");
            info.Add(AdsUI.Text(def.displayName, "sdk-card__name"));
            info.Add(AdsUI.Text(def.packageLabel, "sdk-card__pkg"));
            card.Add(info);

            card.Add(AdsUI.Spacer());

            // Sağ taraf
            var right = AdsUI.Row();
            right.style.alignItems = Align.Center;

            // Durum rozeti
            var pill = AdsUI.Pill(installed ? "Installed" : "Not Installed", installed);
            pill.style.marginRight = 8;
            right.Add(pill);

            // Versiyon chip
            string chipText = installed
                ? (string.IsNullOrEmpty(installedVer) ? "installed" : "v" + installedVer)
                : (string.IsNullOrEmpty(latest) ? "—" : "Latest: v" + latest);
            var chip = AdsUI.Chip(chipText, "chip--version");
            chip.style.marginRight = 8;
            right.Add(chip);

            // Durum metni (kuruluysa)
            if (installed)
            {
                if (outdated)
                {
                    var up = AdsUI.Text("↑ Update Available");
                    up.style.color = AdsUI.Hex("#f59e0b");
                    up.style.fontSize = 11;
                    up.style.marginRight = 10;
                    right.Add(up);
                }
                else
                {
                    var ok = AdsUI.Text("✓ Up to date");
                    ok.style.color = AdsUI.Hex("#22c55e");
                    ok.style.fontSize = 11;
                    ok.style.marginRight = 10;
                    right.Add(ok);
                }
            }

            // Aksiyon
            if (busy)
            {
                var b = AdsUI.Chip(ctx.BusyText(def.id) ?? "...", "chip--version");
                b.style.marginRight = 6;
                right.Add(b);
            }
            else if (!installed)
            {
                if (def.CanAutoInstall)
                {
                    var import = AdsUI.Btn("⬇ Import", () => Install(ctx, def), "btn--blue");
                    import.style.marginRight = 6;
                    right.Add(import);
                }
                else
                {
                    var open = AdsUI.Btn("↗ Open Page", () => SdkInstaller.OpenPage(def), "btn--ghost");
                    open.style.marginRight = 6;
                    right.Add(open);
                }
            }
            else if (outdated)
            {
                var update = AdsUI.Btn("⬇ Update", () => Install(ctx, def), "btn--purple");
                update.style.marginRight = 6;
                right.Add(update);
            }

            // Bilgi / doküman butonu
            var infoBtn = AdsUI.Btn("ⓘ", () =>
            {
                if (!string.IsNullOrEmpty(def.docsUrl)) Application.OpenURL(def.docsUrl);
            }, "btn--icon");
            right.Add(infoBtn);

            card.Add(right);
            return card;
        }

        /// <summary>
        /// Bir SDK'yi kurar/günceller ve bittiğinde projeyi yeniden tarar.
        /// </summary>
        public static void Install(AdsManagerContext ctx, SdkDefinition def)
        {
            ctx.SetBusy(def.id, "Başlıyor...");
            ctx.RefreshCurrentTab?.Invoke();

            SdkInstaller.Install(def, ctx.Settings,
                status =>
                {
                    ctx.SetBusy(def.id, status);
                    ctx.RefreshCurrentTab?.Invoke();
                },
                success =>
                {
                    ctx.SetBusy(def.id, null);
                    // Kurulum sonrası yeniden tara (import birkaç saniye sürebilir)
                    EditorApplication.delayCall += () =>
                    {
                        ctx.Installed = SdkDetector.ScanAll();
                        ctx.RefreshCurrentTab?.Invoke();
                    };
                });
        }
    }
}
