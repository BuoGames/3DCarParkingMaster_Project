using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>Sekmelerin pencereyle konuştuğu arayüz.</summary>
    public interface IUIAnimKitHost
    {
        PreviewPlayer Player { get; }
        void SetStatus(string message);
    }

    /// <summary>Tüm sekmelerin ortak tabanı.</summary>
    abstract class TabView
    {
        protected readonly IUIAnimKitHost Host;
        public VisualElement Root { get; protected set; }
        public virtual string Hint { get { return ""; } }

        protected TabView(IUIAnimKitHost host) { Host = host; }

        public abstract void Build();
        public virtual void OnShow() { }
        public virtual void OnHide() { }
        public virtual void OnSelectionChanged() { }
    }

    /// <summary>
    /// UIAnimKit ana penceresi: Animation Presets, Auto Setup ve Panel Templates sekmeleri tek yerde.
    /// </summary>
    public sealed class UIAnimKitWindow : EditorWindow, IUIAnimKitHost
    {
        public enum Tab { Presets = 0, AutoSetup = 1, Templates = 2, Selected = 3, Optimize = 4, Sprites = 5 }

        [MenuItem("Tools/UIAnimKit/Open UIAnimKit")]
        public static void Open() { Open(Tab.Presets); }

        [MenuItem("Tools/UIAnimKit/Animation Presets")]
        static void OpenPresets() { Open(Tab.Presets); }

        [MenuItem("Tools/UIAnimKit/Auto Setup")]
        static void OpenAutoSetup() { Open(Tab.AutoSetup); }

        [MenuItem("Tools/UIAnimKit/Panel Templates")]
        static void OpenTemplates() { Open(Tab.Templates); }

        [MenuItem("Tools/UIAnimKit/Selected Object")]
        static void OpenSelected() { Open(Tab.Selected); }

        [MenuItem("Tools/UIAnimKit/UI Optimize")]
        static void OpenOptimize() { Open(Tab.Optimize); }

        [MenuItem("Tools/UIAnimKit/Sprite Tools")]
        static void OpenSprites() { Open(Tab.Sprites); }

        public static void Open(Tab tab)
        {
            var w = GetWindow<UIAnimKitWindow>("UIAnimKit");
            w.minSize = new Vector2(1000, 620);
            w.Show();
            w.SwitchTab(tab);
        }

        static readonly string[] TabNames = { "Animation Presets", "Auto Setup", "Panel Templates", "Selected Object", "UI Optimize", "Sprite Tools" };

        [SerializeField] Tab _tab = Tab.Presets;
        PreviewPlayer _player;
        readonly TabView[] _views = new TabView[6];
        readonly Label[] _tabLabels = new Label[6];
        VisualElement _content;
        Label _selectionLabel, _status, _hint;
        IVisualElementScheduledItem _statusClear;
        bool _built;

        public PreviewPlayer Player { get { return _player; } }

        // ------------------------------------------------------------------ Kurulum
        void CreateGUI()
        {
            if (_player != null) _player.Dispose();
            _player = new PreviewPlayer();
            for (int i = 0; i < _views.Length; i++) _views[i] = null;
            PresetCatalog.Refresh();

            VisualElement root = rootVisualElement;
            root.Clear();
            root.Bg(Theme.Bg);

            root.Add(BuildHeader());
            _content = new VisualElement().Grow();
            _content.style.minHeight = 0;
            root.Add(_content);
            root.Add(BuildFooter());

            _built = true;
            ApplyTab(_tab);

            root.schedule.Execute(() => { if (_player != null) _player.Tick(); }).Every(16);

            Selection.selectionChanged -= OnSelectionChanged;
            Selection.selectionChanged += OnSelectionChanged;
        }

        void OnDisable()
        {
            Selection.selectionChanged -= OnSelectionChanged;
            _built = false;
            if (_player != null) { _player.Dispose(); _player = null; }
        }

        VisualElement BuildHeader()
        {
            VisualElement h = new VisualElement().Row().Bg(Theme.Panel).BorderB(1, Theme.Border);
            h.style.alignItems = Align.Center;
            h.style.paddingLeft = 14;

            var title = new Label("UIAnimKit").TextStyle(15, Theme.Text, true);
            title.style.marginRight = 22;
            h.Add(title);

            for (int i = 0; i < TabNames.Length; i++)
            {
                int idx = i;
                var l = new Label(TabNames[i]).TextStyle(12, Theme.Muted, false, TextAnchor.MiddleCenter);
                l.Pad(11, 12);
                l.style.borderBottomWidth = 2;
                l.style.borderBottomColor = Color.clear;
                l.RegisterCallback<PointerDownEvent>(e => SwitchTab((Tab)idx));
                _tabLabels[i] = l;
                h.Add(l);
            }
            return h;
        }

        VisualElement BuildFooter()
        {
            VisualElement f = new VisualElement().Row().Pad(5, 12).Bg(Theme.Panel).BorderT(1, Theme.Border);
            f.style.alignItems = Align.Center;

            _selectionLabel = new Label().TextStyle(11, Theme.Muted);
            _status = new Label().TextStyle(11, Theme.Accent, true);
            _status.style.marginRight = 12;
            _hint = new Label().TextStyle(11, Theme.Muted);

            f.Add(_selectionLabel);
            f.Add(new VisualElement().Grow());
            f.Add(_status);
            f.Add(_hint);
            return f;
        }

        // ------------------------------------------------------------------ Sekme yönetimi
        void SwitchTab(Tab tab)
        {
            _tab = tab;
            if (_built) ApplyTab(tab);
        }

        TabView CreateView(Tab tab)
        {
            switch (tab)
            {
                case Tab.AutoSetup: return new AutoSetupTab(this);
                case Tab.Templates: return new TemplatesTab(this);
                case Tab.Selected: return new ManagerTab(this);
                case Tab.Optimize: return new OptimizeTab(this);
                case Tab.Sprites: return new SpriteToolsTab(this);
                default: return new PresetsTab(this);
            }
        }

        void ApplyTab(Tab tab)
        {
            TabView prev = _views[(int)_tab];
            if (prev != null && prev.Root != null && prev.Root.parent == _content) prev.OnHide();

            _tab = tab;
            TabView v = _views[(int)tab];
            if (v == null)
            {
                v = CreateView(tab);
                _views[(int)tab] = v;
                v.Build();
            }

            _content.Clear();
            _content.Add(v.Root);
            v.OnShow();

            for (int i = 0; i < _tabLabels.Length; i++)
            {
                bool sel = i == (int)tab;
                _tabLabels[i].style.color = sel ? Theme.Text : Theme.Muted;
                _tabLabels[i].style.unityFontStyleAndWeight = sel ? FontStyle.Bold : FontStyle.Normal;
                _tabLabels[i].style.borderBottomColor = sel ? Theme.Accent : Color.clear;
            }
            _hint.text = v.Hint;
            UpdateSelectionLabel();
        }

        void OnSelectionChanged()
        {
            UpdateSelectionLabel();
            TabView v = _views[(int)_tab];
            if (v != null) v.OnSelectionChanged();
        }

        void UpdateSelectionLabel()
        {
            if (_selectionLabel == null) return;
            GameObject[] gos = Selection.gameObjects;
            if (gos.Length == 0) _selectionLabel.text = "Hedef: seçili obje yok (Hierarchy'den seç)";
            else if (gos.Length == 1) _selectionLabel.text = "Hedef: " + gos[0].name;
            else _selectionLabel.text = "Hedef: " + gos.Length + " obje";
        }

        public void SetStatus(string msg)
        {
            if (_status == null) return;
            _status.text = msg;
            if (_statusClear != null) _statusClear.Pause();
            _statusClear = _status.schedule.Execute(() => _status.text = "");
            _statusClear.StartingIn(6000);
        }
    }
}
