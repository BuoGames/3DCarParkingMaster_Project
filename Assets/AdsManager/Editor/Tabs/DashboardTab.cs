using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    public static class DashboardTab
    {
        public static VisualElement Build(AdsManagerContext ctx, Action onCheckUpdates)
        {
            var settings = ctx.Settings;

            // Sayımlar
            int total = SdkRegistry.All.Count;
            int installedCount = 0, updates = 0;
            foreach (var def in SdkRegistry.All)
            {
                bool inst = ctx.IsInstalled(def.id);
                if (inst) installedCount++;
                var iv = VersionChecker.GetInstalledVersion(def, settings);
                var lv = ctx.GetLatest(def.id);
                if (inst && VersionChecker.IsOutdated(iv, lv)) updates++;
            }
            int missing = total - installedCount;

            var rootRow = AdsUI.Row();

            // ================= SOL KOLON =================
            var main = new VisualElement();
            main.AddToClassList("main-col");

            // Stat kartları
            var statRow = AdsUI.Row("stat-row");
            statRow.Add(StatCard("✓", "Installed SDKs", $"{installedCount} / {total}", "stat-card--green"));
            statRow.Add(StatCard("⬆", "Updates Available", updates.ToString(), "stat-card--amber"));
            statRow.Add(StatCard("◼", "Missing SDKs", missing.ToString(), "stat-card--red"));
            statRow.Add(StatCard("●", "Project Status", installedCount > 0 ? "Ready" : "Setup",
                installedCount > 0 ? "stat-card--green" : "stat-card--amber"));
            main.Add(statRow);

            // SDK listesi kartı
            var listCard = AdsUI.Card();
            var head = AdsUI.Row("card__header");
            head.Add(AdsUI.Text("⬢", "card__title"));
            var hTitle = AdsUI.Text("  Ad Networks (SDKs)", "card__title");
            head.Add(hTitle);
            head.Add(AdsUI.Spacer());

            var checkBtn = AdsUI.Btn("↻ Check Updates", () => onCheckUpdates?.Invoke(), "btn--ghost");
            checkBtn.style.marginRight = 8;
            head.Add(checkBtn);

            var importAll = AdsUI.Btn("⬇ Import All Missing", () => InstallAllMissing(ctx), "btn--purple");
            head.Add(importAll);
            listCard.Add(head);

            foreach (var def in SdkRegistry.All)
                listCard.Add(SdkCardFactory.Build(ctx, def));

            main.Add(listCard);
            rootRow.Add(main);

            // ================= SAĞ KOLON =================
            var right = new VisualElement();
            right.AddToClassList("right-col");
            right.Add(BuildProjectStatus(ctx));
            right.Add(BuildGlobalSettings(ctx));
            right.Add(BuildAdIds(ctx));
            rootRow.Add(right);

            return rootRow;
        }

        // ---------- Stat kartı ----------
        private static VisualElement StatCard(string icon, string label, string value, string modifier)
        {
            var card = AdsUI.Card();
            card.AddToClassList("stat-card");
            card.AddToClassList(modifier);

            var ic = new Label(icon);
            ic.AddToClassList("stat-card__icon");
            card.Add(ic);

            var col = new VisualElement();
            col.Add(AdsUI.Text(label, "stat-card__label"));
            col.Add(AdsUI.Text(value, "stat-card__value"));
            card.Add(col);
            return card;
        }

        // ---------- Project Status paneli ----------
        private static VisualElement BuildProjectStatus(AdsManagerContext ctx)
        {
            var panel = new VisualElement();
            panel.AddToClassList("panel");
            panel.Add(AdsUI.Text("🗒  Project Status", "panel__title"));

            panel.Add(StatusRow("Unity Project", true));
            panel.Add(StatusRow("Ads Manager (This Tool)", true));

            foreach (var def in SdkRegistry.All)
                panel.Add(StatusRow(def.displayName, ctx.IsInstalled(def.id)));

            return panel;
        }

        private static VisualElement StatusRow(string label, bool found)
        {
            var r = AdsUI.Row("status-row");
            r.Add(AdsUI.Text(label, "status-row__label"));
            r.Add(AdsUI.Spacer());
            r.Add(AdsUI.Text(found ? "● Found" : "○ Not Found", found ? "found" : "notfound"));
            return r;
        }

        // ---------- Global Settings paneli ----------
        private static VisualElement BuildGlobalSettings(AdsManagerContext ctx)
        {
            var s = ctx.Settings;
            var panel = new VisualElement();
            panel.AddToClassList("panel");
            panel.Add(AdsUI.Text("⚙  Global Settings", "panel__title"));

            // Test Mode
            var tmRow = AdsUI.Row();
            tmRow.style.alignItems = Align.Center;
            tmRow.style.marginBottom = 8;
            tmRow.Add(AdsUI.Text("Test Mode (All Networks)"));
            tmRow.Add(AdsUI.Spacer());
            var tm = new Toggle { value = s.testMode };
            tm.RegisterValueChangedCallback(e =>
            {
                s.testMode = e.newValue;
                ctx.Save();
                AdsManagerLogger.Info("Test Mode: " + (e.newValue ? "AÇIK" : "KAPALI"));
            });
            tmRow.Add(tm);
            panel.Add(tmRow);

            // Current Build
            var buildRow = AdsUI.Row();
            buildRow.style.alignItems = Align.Center;
            buildRow.style.marginBottom = 8;
            buildRow.Add(AdsUI.Text("Current Build"));
            buildRow.Add(AdsUI.Spacer());
            var buildEnum = new EnumField(s.buildType);
            buildEnum.style.minWidth = 130;
            buildEnum.RegisterValueChangedCallback(e => { s.buildType = (BuildType)e.newValue; ctx.Save(); });
            buildRow.Add(buildEnum);
            panel.Add(buildRow);

            // Platform
            var platRow = AdsUI.Row();
            platRow.style.alignItems = Align.Center;
            platRow.Add(AdsUI.Text("Platform"));
            platRow.Add(AdsUI.Spacer());
            var and = new Toggle("Android") { value = s.targetAndroid };
            and.RegisterValueChangedCallback(e => { s.targetAndroid = e.newValue; ctx.Save(); });
            and.style.marginRight = 10;
            var ios = new Toggle("iOS") { value = s.targetIOS };
            ios.RegisterValueChangedCallback(e => { s.targetIOS = e.newValue; ctx.Save(); });
            platRow.Add(and);
            platRow.Add(ios);
            panel.Add(platRow);

            return panel;
        }

        // ---------- Ad IDs paneli ----------
        private static VisualElement BuildAdIds(AdsManagerContext ctx)
        {
            var s = ctx.Settings;
            var panel = new VisualElement();
            panel.AddToClassList("panel");
            panel.Add(AdsUI.Text("🏷  Ad IDs", "panel__title"));

            panel.Add(AdIdRow(ctx, "AdMob App ID", () => s.admobAppId, v => s.admobAppId = v));
            panel.Add(AdIdRow(ctx, "AdMob Banner ID", () => s.bannerId, v => s.bannerId = v));
            panel.Add(AdIdRow(ctx, "AdMob Interstitial ID", () => s.interstitialId, v => s.interstitialId = v));
            panel.Add(AdIdRow(ctx, "AdMob Rewarded ID", () => s.rewardedId, v => s.rewardedId = v));

            var manage = AdsUI.Btn("⚑ Manage Ad Units", () => ctx.SwitchTab?.Invoke("adunits"), "btn--ghost");
            manage.style.marginTop = 6;
            panel.Add(manage);

            return panel;
        }

        private static VisualElement AdIdRow(AdsManagerContext ctx, string label, Func<string> getter, Action<string> setter)
        {
            var wrap = new VisualElement();
            wrap.style.marginBottom = 8;
            wrap.Add(AdsUI.Text(label, "muted"));

            var row = AdsUI.Row();
            row.style.alignItems = Align.Center;
            row.style.marginTop = 3;

            var tf = new TextField { value = getter() ?? "" };
            tf.style.flexGrow = 1;
            AdsUI.SetPlaceholder(tf, "ca-app-pub-xxxxxxxxxx");
            tf.RegisterValueChangedCallback(e => { setter(e.newValue); ctx.Save(); });
            row.Add(tf);

            var copy = AdsUI.Btn("⧉", () =>
            {
                EditorGUIUtility.systemCopyBuffer = tf.value ?? "";
                AdsManagerLogger.Info(label + " panoya kopyalandı.");
            }, "btn--icon");
            copy.style.marginLeft = 4;
            row.Add(copy);

            wrap.Add(row);
            return wrap;
        }

        // ---------- Eksik olanların hepsini kur ----------
        private static void InstallAllMissing(AdsManagerContext ctx)
        {
            var queue = new List<SdkDefinition>();
            foreach (var def in SdkRegistry.All)
                if (!ctx.IsInstalled(def.id) && def.CanAutoInstall)
                    queue.Add(def);

            if (queue.Count == 0)
            {
                AdsManagerLogger.Info("Kurulacak eksik (otomatik) SDK yok.");
                // Adapter'lar manuel kurulacaksa sayfalarını açmayalım, kullanıcı tek tek yapsın.
                return;
            }

            AdsManagerLogger.Info($"{queue.Count} eksik SDK sırayla kuruluyor...");
            InstallNext(ctx, queue, 0);
        }

        private static void InstallNext(AdsManagerContext ctx, List<SdkDefinition> list, int i)
        {
            if (i >= list.Count)
            {
                EditorApplication.delayCall += () =>
                {
                    ctx.Installed = SdkDetector.ScanAll();
                    ctx.RefreshCurrentTab?.Invoke();
                    AdsManagerLogger.Success("Toplu kurulum tamamlandı.");
                };
                return;
            }

            var def = list[i];
            ctx.SetBusy(def.id, "Sırada...");
            ctx.RefreshCurrentTab?.Invoke();

            SdkInstaller.Install(def, ctx.Settings,
                status => { ctx.SetBusy(def.id, status); ctx.RefreshCurrentTab?.Invoke(); },
                ok =>
                {
                    ctx.SetBusy(def.id, null);
                    EditorApplication.delayCall += () =>
                    {
                        ctx.Installed = SdkDetector.ScanAll();
                        ctx.RefreshCurrentTab?.Invoke();
                        InstallNext(ctx, list, i + 1);
                    };
                });
        }
    }
}
