using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>Animation Presets sekmesi: kart galerisi, hover önizleme, çift tıkla ekle, yan panel ayarları, My Presets.</summary>
    sealed class PresetsTab : TabView
    {
        const string TabAll = "All";
        const string TabFav = "Favorites";

        // Yan panelde gösterilmeyen teknik alanlar
        static readonly HashSet<string> HiddenFields = new HashSet<string>
        {
            "m_Script", "_playOnEnable", "_resetOnDisable", "_ignoreTimeScale",
            "_targetMode", "_document", "_elementName", "onStart", "onComplete",
            "_startSound", "_endSound", "_soundVolume", "_startHaptic", "_endHaptic"
        };

        string _search = "";
        string _cat = TabAll;
        PresetInfo _selected;

        VisualElement _tabBar, _side;
        ScrollView _gridScroll;
        Button _applyButton;

        PreviewPlayer.Session _hover, _sideSession;
        VisualElement _hoverCard;
        readonly Dictionary<PresetInfo, VisualElement> _cards = new Dictionary<PresetInfo, VisualElement>();

        public PresetsTab(IUIAnimKitHost host) : base(host) { }

        public override string Hint { get { return "Çift tıkla: seçili objeye ekle"; } }

        public override void Build()
        {
            Root = new VisualElement().Grow();

            VisualElement top = new VisualElement().Row().Pad(8, 10).BorderB(1, Theme.Border);
            top.style.alignItems = Align.Center;

            _tabBar = new VisualElement().Row().Grow();
            _tabBar.style.flexWrap = Wrap.Wrap;

            var search = new ToolbarSearchField();
            search.style.width = 210;
            search.RegisterValueChangedCallback(e => { _search = e.newValue ?? ""; RebuildGrid(); });

            top.Add(_tabBar);
            top.Add(search);
            Root.Add(top);

            VisualElement body = new VisualElement().Row().Grow();
            body.style.minHeight = 0;

            _gridScroll = new ScrollView(ScrollViewMode.Vertical);
            _gridScroll.style.flexGrow = 1;
            _gridScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            VisualElement gc = _gridScroll.contentContainer;
            gc.style.flexDirection = FlexDirection.Row;
            gc.style.flexWrap = Wrap.Wrap;
            gc.style.paddingLeft = 12; gc.style.paddingTop = 12; gc.style.paddingRight = 4; gc.style.paddingBottom = 4;
            body.Add(_gridScroll);

            _side = new VisualElement().Pad(12).Bg(Theme.Panel).BorderL(1, Theme.Border);
            _side.style.width = 310;
            _side.style.flexShrink = 0;
            body.Add(_side);
            Root.Add(body);

            RebuildTabs();
            RebuildGrid();
            RebuildSide();
        }

        public override void OnShow() { RebuildSide(); }

        public override void OnHide()
        {
            EndHover();
            EndSide();
        }

        public override void OnSelectionChanged() { UpdateApplyButton(); }

        // ------------------------------------------------------------------ Kategori sekmeleri
        void RebuildTabs()
        {
            _tabBar.Clear();
            _tabBar.Add(MakeTab(TabAll, "Tümü"));
            _tabBar.Add(MakeTab(TabFav, "Favoriler"));
            foreach (string c in PresetCatalog.Categories())
                _tabBar.Add(MakeTab(c, c));
        }

        VisualElement MakeTab(string id, string text)
        {
            bool sel = id == _cat;
            var l = new Label(text).TextStyle(11.5f, sel ? Color.white : Theme.Muted, sel);
            l.Pad(4, 11).Radius(12);
            l.style.marginRight = 6;
            l.style.backgroundColor = sel ? Theme.Accent : Color.clear;
            l.RegisterCallback<PointerEnterEvent>(e => { if (id != _cat) l.style.backgroundColor = Theme.Hover; });
            l.RegisterCallback<PointerLeaveEvent>(e => { if (id != _cat) l.style.backgroundColor = Color.clear; });
            l.RegisterCallback<PointerDownEvent>(e => { _cat = id; RebuildTabs(); RebuildGrid(); });
            return l;
        }

        // ------------------------------------------------------------------ Grid
        List<PresetInfo> Filtered()
        {
            string q = _search.Trim().ToLowerInvariant();
            return PresetCatalog.All.Where(p =>
            {
                if (_cat == TabFav) { if (!PresetCatalog.IsFavorite(p)) return false; }
                else if (_cat != TabAll && p.Category != _cat) return false;
                if (q.Length == 0) return true;
                return p.Name.ToLowerInvariant().Contains(q)
                    || p.Category.ToLowerInvariant().Contains(q)
                    || p.Description.ToLowerInvariant().Contains(q);
            }).ToList();
        }

        void RebuildGrid()
        {
            EndHover();
            _cards.Clear();
            VisualElement content = _gridScroll.contentContainer;
            content.Clear();

            List<PresetInfo> items = Filtered();
            if (items.Count == 0)
            {
                string msg = _cat == TabFav ? "Henüz favori yok. Kartın köşesindeki yıldıza tıkla."
                           : _cat == PresetCatalog.UserCategory ? "Henüz kendi preset'in yok. Bir preset'in ayarlarını değiştirip \"Preset Olarak Kaydet\"e bas."
                           : "Sonuç bulunamadı.";
                var empty = new Label(msg).TextStyle(12, Theme.Muted);
                empty.style.marginTop = 20; empty.style.marginLeft = 6;
                content.Add(empty);
                return;
            }

            foreach (PresetInfo info in items)
            {
                VisualElement card = BuildCard(info);
                _cards[info] = card;
                content.Add(card);
            }
            UpdateCardBorders();
        }

        VisualElement BuildCard(PresetInfo info)
        {
            var card = new VisualElement().Size(150, 148).Bg(Theme.Card).Radius(8).Border(1, Theme.Border);
            card.style.marginRight = 8;
            card.style.marginBottom = 8;
            card.style.overflow = Overflow.Hidden;

            var stage = new VisualElement().Bg(Theme.Stage).Center();
            stage.style.height = 96;
            stage.style.overflow = Overflow.Hidden;
            VisualElement dummy = DummyFactory.Build(info.Shape, 1f);
            stage.Add(dummy);
            stage.Add(MakeStar(info));

            var meta = new VisualElement().Pad(7, 10);
            meta.Add(new Label(info.Name).TextStyle(11.5f, Theme.Text, true).Ellipsis());
            meta.Add(new Label(info.Category).TextStyle(10, Theme.Muted));

            card.Add(stage);
            card.Add(meta);

            card.RegisterCallback<PointerEnterEvent>(e => BeginHover(info, dummy, card));
            card.RegisterCallback<PointerLeaveEvent>(e => EndHover());
            card.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                Select(info);
                if (e.clickCount >= 2) Apply(info);
            });
            return card;
        }

        VisualElement MakeStar(PresetInfo info)
        {
            var host = new VisualElement().Size(20, 20);
            host.style.position = Position.Absolute;
            host.style.top = 4;
            host.style.right = 4;
            for (int i = 0; i < 2; i++)
            {
                var sq = new VisualElement().Size(9, 9);
                sq.style.position = Position.Absolute;
                sq.style.left = 5.5f; sq.style.top = 5.5f;
                if (i == 1) sq.style.rotate = new Rotate(new Angle(45f, AngleUnit.Degree));
                host.Add(sq);
            }
            PaintStar(host, PresetCatalog.IsFavorite(info));
            host.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                PresetCatalog.ToggleFavorite(info);
                PaintStar(host, PresetCatalog.IsFavorite(info));
                if (_cat == TabFav) RebuildGrid();
            });
            return host;
        }

        static void PaintStar(VisualElement host, bool active)
        {
            foreach (VisualElement sq in host.Children())
            {
                if (active) { sq.style.backgroundColor = Theme.Amber; sq.Border(0, Color.clear); }
                else { sq.style.backgroundColor = Color.clear; sq.Border(1, Theme.Muted); }
            }
        }

        // ------------------------------------------------------------------ Hover önizleme
        void BeginHover(PresetInfo info, VisualElement dummy, VisualElement card)
        {
            EndHover();
            _hoverCard = card;
            _hover = Host.Player.Begin(info, dummy);
            card.BorderColor(Theme.Accent);
        }

        void EndHover()
        {
            if (_hover != null && Host.Player != null) Host.Player.End(_hover);
            _hover = null;
            _hoverCard = null;
            UpdateCardBorders();
        }

        void UpdateCardBorders()
        {
            foreach (var kv in _cards)
            {
                bool sel = _selected != null && _selected == kv.Key;
                bool hov = kv.Value == _hoverCard;
                kv.Value.BorderColor(sel || hov ? Theme.Accent : Theme.Border);
            }
        }

        // ------------------------------------------------------------------ Seçim + yan panel
        void Select(PresetInfo info)
        {
            if (_selected == info) return;
            _selected = info;
            UpdateCardBorders();
            RebuildSide();
        }

        void EndSide()
        {
            if (_sideSession != null && Host.Player != null) Host.Player.End(_sideSession);
            _sideSession = null;
        }

        void RebuildSide()
        {
            EndSide();
            _side.Clear();

            if (_selected == null)
            {
                var hint = new Label("Bir animasyon seç.\n\nKartın üzerine gelince önizleme oynar, çift tıklayınca seçili objeye eklenir.")
                    .TextStyle(12, Theme.Muted);
                hint.style.whiteSpace = WhiteSpace.Normal;
                _side.Add(hint);
                return;
            }

            UIAnimBase inst = Host.Player.GetInstance(_selected);

            // Üst kısım kaydırılabilir; Apply butonu altta sabit
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            VisualElement c = scroll.contentContainer;

            c.Add(new Label(_selected.Name).TextStyle(15, Theme.Text, true).Ellipsis());
            var cat = new Label(_selected.Category).TextStyle(11, Theme.Accent, true);
            cat.style.marginBottom = 4;
            c.Add(cat);
            if (!string.IsNullOrEmpty(_selected.Description))
            {
                var desc = new Label(_selected.Description).TextStyle(11, Theme.Muted);
                desc.style.whiteSpace = WhiteSpace.Normal;
                desc.style.marginBottom = 8;
                c.Add(desc);
            }

            // Büyük önizleme
            var stage = new VisualElement().Bg(Theme.Stage).Radius(8).Center();
            stage.style.height = 150;
            stage.style.flexShrink = 0;
            stage.style.overflow = Overflow.Hidden;
            VisualElement dummy = DummyFactory.Build(_selected.Shape, 1.35f);
            stage.Add(dummy);
            c.Add(stage);
            _sideSession = Host.Player.Begin(_selected, dummy);

            // Oynatma kontrolleri: ters, hız, zaman çubuğu
            var rev = new Toggle("Ters oynat (kapanış)");
            rev.style.marginTop = 6;
            rev.RegisterValueChangedCallback(e => { if (_sideSession != null) _sideSession.Reverse = e.newValue; });
            c.Add(rev);

            var speed = new Slider("Hız", 0.1f, 2f) { value = Host.Player.Speed };
            speed.RegisterValueChangedCallback(e => Host.Player.Speed = e.newValue);
            c.Add(speed);

            float total = inst.Delay + inst.Duration + 0.3f;
            var pause = new Toggle("Duraklat (zaman çubuğu)");
            var scrub = new Slider(0f, total);
            scrub.SetEnabled(false);
            pause.RegisterValueChangedCallback(e =>
            {
                if (_sideSession == null) return;
                scrub.SetEnabled(e.newValue);
                if (e.newValue)
                {
                    float cur = Mathf.Min(_sideSession.Time, total);
                    scrub.SetValueWithoutNotify(cur);
                    _sideSession.ManualTime = cur;
                    _sideSession.Paused = true;
                }
                else
                {
                    _sideSession.Time = scrub.value;
                    _sideSession.Paused = false;
                }
            });
            scrub.RegisterValueChangedCallback(e => { if (_sideSession != null) _sideSession.ManualTime = e.newValue; });
            c.Add(pause);
            c.Add(scrub);

            // Ease eğrisi
            c.Add(SectionTitle("EASE EĞRİSİ"));
            c.Add(new EaseGraph(inst));

            // Ayarlar
            c.Add(SectionTitle("AYARLAR"));
            AddFields(c, new SerializedObject(inst));

            // My Presets
            c.Add(SectionTitle("PRESET'İM"));
            c.Add(BuildSaveArea(inst));

            _side.Add(scroll);

            var replaceToggle = new Toggle("Mevcut animasyonun yerine geçir") { value = KitSettings.ReplaceExisting };
            replaceToggle.style.marginTop = 6;
            replaceToggle.RegisterValueChangedCallback(e => KitSettings.ReplaceExisting = e.newValue);
            _side.Add(replaceToggle);

            _applyButton = new Button(() => Apply(_selected));
            _applyButton.text = "Seçili Objeye Ekle";
            _applyButton.Bg(Theme.Accent).Radius(6).Border(0, Color.clear);
            _applyButton.style.height = 32;
            _applyButton.style.marginTop = 4;
            _applyButton.style.color = Color.white;
            _applyButton.style.unityFontStyleAndWeight = FontStyle.Bold;
            _side.Add(_applyButton);
            UpdateApplyButton();
        }

        static Label SectionTitle(string text)
        {
            var l = new Label(text).TextStyle(10, Theme.Muted, true);
            l.style.marginTop = 10;
            l.style.marginBottom = 4;
            return l;
        }

        static void AddFields(VisualElement container, SerializedObject so)
        {
            var host = new VisualElement();
            SerializedProperty it = so.GetIterator();
            bool enter = true;
            while (it.NextVisible(enter))
            {
                enter = false;
                if (HiddenFields.Contains(it.name)) continue;
                var pf = new PropertyField(it.Copy());
                pf.style.marginBottom = 2;
                host.Add(pf);
            }
            host.Bind(so);
            container.Add(host);
        }

        // ------------------------------------------------------------------ Kendi preset'ini kaydet / sil
        VisualElement BuildSaveArea(UIAnimBase inst)
        {
            var area = new VisualElement();
            var hint = new Label("Yukarıdaki ayarları kendi preset'in olarak kaydet; \"My Presets\" sekmesinde ve Auto Setup'ta görünür.")
                .TextStyle(10.5f, Theme.Muted);
            hint.style.whiteSpace = WhiteSpace.Normal;
            hint.style.marginBottom = 4;
            area.Add(hint);

            var nameField = new TextField("Ad") { value = _selected.IsUser ? _selected.Name : _selected.Name + " (özel)" };
            area.Add(nameField);

            var row = new VisualElement().Row();
            var save = new Button(() =>
            {
                string nm = string.IsNullOrWhiteSpace(nameField.value) ? _selected.Name : nameField.value.Trim();
                PresetInfo saved = PresetCatalog.SaveUserPreset(nm, inst, _selected.Shape);
                Host.SetStatus("Kaydedildi: " + nm + " (My Presets)");
                _cat = PresetCatalog.UserCategory;
                RebuildTabs();
                RebuildGrid();
                _selected = null;
                if (saved != null) { _selected = saved; }
                UpdateCardBorders();
                RebuildSide();
            }) { text = "Preset Olarak Kaydet" };
            row.Add(save);

            if (_selected.IsUser)
            {
                var del = new Button(() =>
                {
                    PresetInfo victim = _selected;
                    if (!EditorUtility.DisplayDialog("Preset'i sil", "\"" + victim.Name + "\" silinsin mi?", "Sil", "Vazgeç")) return;
                    PresetCatalog.DeleteUserPreset(victim);
                    _selected = null;
                    RebuildTabs();
                    RebuildGrid();
                    RebuildSide();
                    Host.SetStatus("Silindi: " + victim.Name);
                }) { text = "Sil" };
                del.style.marginLeft = 6;
                row.Add(del);
            }
            area.Add(row);
            return area;
        }

        void UpdateApplyButton()
        {
            if (_applyButton == null) return;
            _applyButton.SetEnabled(Selection.gameObjects.Length > 0);
        }

        // ------------------------------------------------------------------ Ekleme
        void Apply(PresetInfo info)
        {
            GameObject[] targets = Selection.gameObjects
                .Where(g => g != null && !EditorUtility.IsPersistent(g)).ToArray();
            if (targets.Length == 0)
            {
                Host.SetStatus("Önce Hierarchy'den bir GameObject seç (prefab için prefab modunu aç).");
                return;
            }

            UIAnimBase inst = Host.Player.GetInstance(info);
            bool copied = UnityEditorInternal.ComponentUtility.CopyComponent(inst);
            bool replace = KitSettings.ReplaceExisting;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("UIAnimKit: " + info.Name);
            int group = Undo.GetCurrentGroup();

            int ok = 0, replaced = 0;
            foreach (GameObject go in targets)
            {
                int removed;
                UIAnimBase nu = AnimReplace.Replace(go, g => AnimReplace.AddFromTemplate(g, inst, copied), replace, out removed);
                if (nu == null) continue;
                ok++;
                replaced += removed;
            }

            Undo.CollapseUndoOperations(group);

            string msg = ok + " objeye eklendi: " + info.Name;
            if (replaced > 0) msg += " (" + replaced + " eski animasyon değiştirildi)";
            msg += Application.isPlaying ? " (Play modunda eklenenler Play bitince kaybolur)" : " (Ctrl+Z ile geri al)";
            Host.SetStatus(msg);
        }
    }
}
