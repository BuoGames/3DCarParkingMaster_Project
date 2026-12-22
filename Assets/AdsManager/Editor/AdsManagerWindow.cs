using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// Ads Manager ana editör penceresi.
    /// Tools > Ads Manager menüsünden açılır.
    /// </summary>
    public class AdsManagerWindow : EditorWindow
    {
        // Sekme tanımları (id, ikon, etiket)
        private static readonly (string id, string icon, string label)[] Tabs =
        {
            ("dashboard",   "◆", "Dashboard"),
            ("networks",    "◈", "Ad Networks"),
            ("adunits",     "▣", "Ad Units"),
            ("mediation",   "⇄", "Mediation"),
            ("settings",    "⚙", "Settings"),
            ("tools",       "✚", "Tools"),
            ("logs",        "☰", "Logs"),
        };

        private AdsManagerContext _ctx;
        private VisualElement _contentScroll;
        private readonly Dictionary<string, VisualElement> _navItems = new Dictionary<string, VisualElement>();
        private string _currentTab = "dashboard";

        // Versiyon kontrolü Unity oturumunda bir kez otomatik çalışsın.
        private static bool _autoCheckedThisSession;

        [MenuItem("Tools/Ads Manager %#a")] // Ctrl/Cmd + Shift + A
        public static void Open()
        {
            var w = GetWindow<AdsManagerWindow>();
            w.titleContent = new GUIContent("Ads Manager");
            w.minSize = new Vector2(880, 560);
            w.Show();
        }

        private void OnEnable()
        {
            AdsManagerLogger.Changed += OnLogsChanged;
        }

        private void OnDisable()
        {
            AdsManagerLogger.Changed -= OnLogsChanged;
        }

        private void OnLogsChanged()
        {
            if (_currentTab == "logs" && _ctx != null)
                _ctx.RefreshCurrentTab?.Invoke();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            root.AddToClassList("ads-root");

            var style = LoadStyleSheet();
            if (style != null) root.styleSheets.Add(style);

            // Context
            _ctx = new AdsManagerContext
            {
                Settings = AdsManagerSettingsProvider.GetOrCreate()
            };
            _ctx.RefreshCurrentTab = () => SelectTab(_currentTab, rebuildNav: false);
            _ctx.Rescan = Rescan;
            _ctx.SwitchTab = id => SelectTab(id);

            // Header
            root.Add(BuildHeader());

            // Body: sidebar + content
            var body = new VisualElement();
            body.AddToClassList("body");

            body.Add(BuildSidebar());

            _contentScroll = new ScrollView(ScrollViewMode.Vertical);
            _contentScroll.AddToClassList("content-scroll");
            var content = new VisualElement();
            content.AddToClassList("content");
            content.Add(_contentScroll);
            body.Add(content);

            root.Add(body);

            // İlk tarama
            _ctx.Installed = SdkDetector.ScanAll();
            SelectTab(_currentTab);

            // Oturumda bir kez otomatik versiyon kontrolü
            if (_ctx.Settings.autoCheckUpdates && !_autoCheckedThisSession)
            {
                _autoCheckedThisSession = true;
                CheckAllVersions();
            }
        }

        // ---------- Header ----------
        private VisualElement BuildHeader()
        {
            var header = new VisualElement();
            header.AddToClassList("header");

            var logo = new VisualElement();
            logo.style.width = 40; logo.style.height = 40;
            logo.style.backgroundColor = AdsUI.Hex("#7c3aed");
            logo.style.borderTopLeftRadius = 11; logo.style.borderTopRightRadius = 11;
            logo.style.borderBottomLeftRadius = 11; logo.style.borderBottomRightRadius = 11;
            logo.style.alignItems = Align.Center;
            logo.style.justifyContent = Justify.Center;
            logo.style.marginRight = 12;
            var logoLbl = new Label("▶");
            logoLbl.style.color = Color.white;
            logoLbl.style.fontSize = 18;
            logo.Add(logoLbl);
            header.Add(logo);

            var col = new VisualElement();
            var title = new Label("Ads Manager");
            title.AddToClassList("header__title");
            var sub = new Label("Unity Ad Integration & Management");
            sub.AddToClassList("header__subtitle");
            col.Add(title); col.Add(sub);
            header.Add(col);

            return header;
        }

        // ---------- Sidebar ----------
        private VisualElement BuildSidebar()
        {
            var sidebar = new VisualElement();
            sidebar.AddToClassList("sidebar");
            _navItems.Clear();

            foreach (var t in Tabs)
            {
                var item = new VisualElement();
                item.AddToClassList("nav-item");
                var icon = new Label(t.icon);
                icon.AddToClassList("nav-item__icon");
                var label = new Label(t.label);
                label.AddToClassList("nav-item__label");
                item.Add(icon);
                item.Add(label);

                var id = t.id;
                item.RegisterCallback<ClickEvent>(_ => SelectTab(id));
                _navItems[id] = item;
                sidebar.Add(item);
            }

            return sidebar;
        }

        // ---------- Tab switching ----------
        private void SelectTab(string id, bool rebuildNav = true)
        {
            _currentTab = id;

            if (rebuildNav)
            {
                foreach (var kv in _navItems)
                    kv.Value.EnableInClassList("nav-item--active", kv.Key == id);
            }

            _contentScroll.Clear();
            var view = BuildTab(id);
            _contentScroll.Add(view);
        }

        private VisualElement BuildTab(string id)
        {
            switch (id)
            {
                case "dashboard": return DashboardTab.Build(_ctx, CheckAllVersions);
                case "networks":  return AdNetworksTab.Build(_ctx);
                case "adunits":   return AdUnitsTab.Build(_ctx);
                case "mediation": return MediationTab.Build(_ctx);
                case "settings":  return SettingsTab.Build(_ctx);
                case "tools":     return ToolsTab.Build(_ctx);
                case "logs":      return LogsTab.Build(_ctx);
                default:          return new Label("Bilinmeyen sekme");
            }
        }

        // ---------- Rescan ----------
        private void Rescan()
        {
            _ctx.Installed = SdkDetector.ScanAll();
            AdsManagerLogger.Info("Proje yeniden tarandı.");
            _ctx.RefreshCurrentTab?.Invoke();
        }

        // ---------- Versiyon kontrolü ----------
        private void CheckAllVersions()
        {
            AdsManagerLogger.Info("SDK güncellemeleri kontrol ediliyor...");
            foreach (var def in SdkRegistry.All)
            {
                if (string.IsNullOrEmpty(def.githubRepo) &&
                    !(def.installMethod == InstallMethod.UnityPackageManager))
                    continue;

                var captured = def;
                VersionChecker.GetLatest(captured, (ok, ver, _) =>
                {
                    if (ok && !string.IsNullOrEmpty(ver))
                        _ctx.LatestVersions[captured.id] = ver;
                    _ctx.RefreshCurrentTab?.Invoke();
                });
            }
        }

        // ---------- USS yükleme (klasör taşınsa bile bulur) ----------
        private static StyleSheet LoadStyleSheet()
        {
            var guids = AssetDatabase.FindAssets("AdsManagerWindow t:StyleSheet");
            foreach (var g in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var ss = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
                if (ss != null) return ss;
            }
            return null;
        }
    }
}
