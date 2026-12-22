using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// Panel Templates sekmesi: hazır paneller (Win, Fail, Event, Shop, Spin Wheel, Leaderboard...).
    /// Önizlemede panelin açılış animasyonu ve elemanların sıralı animasyonları oynar; panel animasyonu seçilebilir.
    /// "Panel Oluştur": Hierarchy'de bir panel seçiliyse içine, seçili değilse otomatik oluşturulan yeni bir Panel'e (gerekirse Canvas ile) kurar.
    /// </summary>
    sealed class TemplatesTab : TabView
    {
        sealed class Plan
        {
            public PresetInfo Info;
            public VisualElement El;
            public float Offset;
        }

        const float StartDelay = 0.25f;
        const float Stagger = 0.08f;
        const string AllGroups = "Tümü";

        PanelSpec _spec;
        int _themeIdx;
        int _device;   // 0: sadece panel, 1: telefon, 2: tablet
        string _group = AllGroups;
        readonly HashSet<EffectChoice> _effects = new HashSet<EffectChoice>();
        bool _applyBg = true, _feedback = true, _anims = true, _clear = false;
        bool _starRating = true, _shine = true, _controller = true;
        bool _playPreview = true, _reversePreview;

        PresetInfo _panelAnim;
        List<PresetInfo> _all = new List<PresetInfo>();
        List<string> _animChoices = new List<string>();

        VisualElement _chipsRow, _side;
        ScrollView _gridScroll;
        Label _resultLabel, _targetLabel;
        string _lastResult = "";
        bool _lastWarn;
        readonly Dictionary<PanelSpec, VisualElement> _cards = new Dictionary<PanelSpec, VisualElement>();

        readonly List<PreviewPlayer.Session> _sideSessions = new List<PreviewPlayer.Session>();
        readonly List<PreviewPlayer.Session> _hoverSessions = new List<PreviewPlayer.Session>();
        VisualElement _mockRoot;
        Dictionary<ElemSpec, VisualElement> _mockMap = new Dictionary<ElemSpec, VisualElement>();

        public TemplatesTab(IUIAnimKitHost host) : base(host) { }

        public override string Hint { get { return "Kartın üstüne gel: animasyon oynar. Seçim yoksa otomatik panel oluşturulur"; } }

        PanelTheme CurrentTheme { get { return PanelLibrary.Themes[_themeIdx]; } }

        // ------------------------------------------------------------------ Kurulum
        public override void Build()
        {
            Root = new VisualElement().Row().Grow();
            Root.style.minHeight = 0;

            var left = new VisualElement().Grow();
            left.style.minWidth = 0;

            _chipsRow = new VisualElement().Row().Pad(8, 10).BorderB(1, Theme.Border);
            _chipsRow.style.flexWrap = Wrap.Wrap;
            left.Add(_chipsRow);

            _gridScroll = new ScrollView(ScrollViewMode.Vertical);
            _gridScroll.style.flexGrow = 1;
            _gridScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            VisualElement gc = _gridScroll.contentContainer;
            gc.style.flexDirection = FlexDirection.Row;
            gc.style.flexWrap = Wrap.Wrap;
            gc.style.paddingLeft = 12; gc.style.paddingTop = 12; gc.style.paddingRight = 4; gc.style.paddingBottom = 4;
            left.Add(_gridScroll);
            Root.Add(left);

            _side = new VisualElement().Pad(12).Bg(Theme.Panel).BorderL(1, Theme.Border);
            _side.style.width = 360;
            _side.style.flexShrink = 0;
            Root.Add(_side);

            LoadPresets();
            SelectSpec(PanelLibrary.Templates[0]);
            RebuildChips();
            RebuildGrid();
            RebuildSide();
        }

        public override void OnShow()
        {
            LoadPresets();
            if (_spec != null && _panelAnim != null) _panelAnim = Builtin(_panelAnim.Type.Name) ?? _panelAnim;
            RebuildSide();
            UpdateTargetLabel();
        }

        public override void OnHide()
        {
            EndPlan(_sideSessions);
            EndPlan(_hoverSessions);
        }

        public override void OnSelectionChanged() { UpdateTargetLabel(); }

        void LoadPresets()
        {
            _all = PresetCatalog.All.ToList();
            _animChoices = new List<string> { "(Yok)" };
            _animChoices.AddRange(_all.Select(p => p.Category + " / " + p.Name));
        }

        PresetInfo Builtin(string typeName)
        {
            return string.IsNullOrEmpty(typeName) ? null : _all.FirstOrDefault(p => !p.IsUser && p.Type.Name == typeName);
        }

        void SelectSpec(PanelSpec spec)
        {
            _spec = spec;
            _effects.Clear();
            foreach (EffectChoice e in spec.DefaultEffects) _effects.Add(e);
            _panelAnim = Builtin(spec.DefaultAnim);
        }

        // ------------------------------------------------------------------ Grup filtresi + grid
        void RebuildChips()
        {
            _chipsRow.Clear();
            var groups = new List<string> { AllGroups };
            groups.AddRange(PanelLibrary.Templates.Select(t => t.Group).Distinct());
            foreach (string g in groups)
            {
                string captured = g;
                _chipsRow.Add(Widgets.Chip(g == AllGroups ? "Tümü (" + PanelLibrary.Templates.Count + ")" : g,
                    _group == g, () => { _group = captured; RebuildChips(); RebuildGrid(); }));
            }
        }

        void RebuildGrid()
        {
            EndPlan(_hoverSessions);
            _cards.Clear();
            VisualElement content = _gridScroll.contentContainer;
            content.Clear();
            foreach (PanelSpec spec in PanelLibrary.Templates)
            {
                if (_group != AllGroups && spec.Group != _group) continue;
                VisualElement card = BuildCard(spec);
                _cards[spec] = card;
                content.Add(card);
            }
            UpdateBorders();
        }

        VisualElement BuildCard(PanelSpec spec)
        {
            var card = new VisualElement().Size(180, 282).Bg(Theme.Card).Radius(8).Border(1, Theme.Border);
            card.style.marginRight = 8;
            card.style.marginBottom = 8;
            card.style.overflow = Overflow.Hidden;

            var stage = new VisualElement().Bg(Theme.Stage).Center();
            stage.style.height = 226;
            stage.style.overflow = Overflow.Hidden;
            float s = Mathf.Min(156f / spec.Size.x, 206f / spec.Size.y);
            var map = new Dictionary<ElemSpec, VisualElement>();
            VisualElement mock = PanelMock.Build(spec, CurrentTheme, s, null, map);
            stage.Add(mock);

            var meta = new VisualElement().Pad(7, 10);
            meta.Add(new Label(spec.Name).TextStyle(11.5f, Theme.Text, true).Ellipsis());
            string anim = string.IsNullOrEmpty(spec.DefaultAnim) ? "animasyon yok" : ObjectNames.NicifyVariableName(spec.DefaultAnim);
            meta.Add(new Label(spec.Elems.Count + " eleman · " + anim).TextStyle(10, Theme.Muted).Ellipsis());

            card.Add(stage);
            card.Add(meta);

            // Üstüne gelince şablonun kendi animasyonu oynar
            card.RegisterCallback<PointerEnterEvent>(e =>
            {
                card.BorderColor(Theme.Accent);
                EndPlan(_hoverSessions);
                StartPlan(spec, mock, map, Builtin(spec.DefaultAnim), false, _hoverSessions);
            });
            card.RegisterCallback<PointerLeaveEvent>(e =>
            {
                EndPlan(_hoverSessions);
                UpdateBorders();
            });
            card.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                SelectSpec(spec);
                UpdateBorders();
                RebuildSide();
            });
            return card;
        }

        void UpdateBorders()
        {
            foreach (var kv in _cards)
                kv.Value.BorderColor(kv.Key == _spec ? Theme.Accent : Theme.Border);
        }

        // ------------------------------------------------------------------ Animasyon planı (önizleme)
        static AutoSetupLogic.Role RoleOf(ElemSpec e)
        {
            switch (e.Kind)
            {
                case ElemKind.Button:
                case ElemKind.Close: return AutoSetupLogic.Role.Button;
                case ElemKind.Title: return AutoSetupLogic.Role.Title;
                case ElemKind.Label: return AutoSetupLogic.Role.Text;
                case ElemKind.Star: return AutoSetupLogic.Role.Star;
                default: return AutoSetupLogic.Role.Icon;
            }
        }

        // Auto Setup'ın atlayacağı dekoratif elemanlar (arka plan, rozet, sade çubuklar)
        static bool IsAnimated(ElemSpec e)
        {
            string n = e.Name.ToLowerInvariant();
            if (n.EndsWith("_bg") || n.StartsWith("badge") || n.Contains("background")) return false;
            if (e.Kind == ElemKind.Pill && string.IsNullOrEmpty(e.Text)) return false;
            return true;
        }

        void StartPlan(PanelSpec spec, VisualElement root, Dictionary<ElemSpec, VisualElement> map,
            PresetInfo panelPreset, bool reverse, List<PreviewPlayer.Session> sink)
        {
            if (Host.Player == null || root == null) return;

            var plans = new List<Plan>();
            float maxEnd = 0.5f;

            if (panelPreset != null)
            {
                UIAnimBase pi = Host.Player.GetInstance(panelPreset);
                plans.Add(new Plan { Info = panelPreset, El = root, Offset = 0f });
                maxEnd = Mathf.Max(maxEnd, pi.Delay + pi.Duration);
            }

            if (spec.AutoAnim)
            {
                PresetInfo starPop = Builtin("RewardPop");
                var normal = new List<KeyValuePair<PresetInfo, VisualElement>>();
                var stars = new List<VisualElement>();

                foreach (ElemSpec e in spec.Elems)
                {
                    if (!IsAnimated(e)) continue;
                    VisualElement el;
                    if (!map.TryGetValue(e, out el)) continue;

                    if (e.Kind == ElemKind.Star && spec.StarRating && _starRating) { stars.Add(el); continue; }
                    PresetInfo p = AutoSetupLogic.DefaultFor(RoleOf(e), _all);
                    if (p != null) normal.Add(new KeyValuePair<PresetInfo, VisualElement>(p, el));
                }

                for (int k = 0; k < normal.Count; k++)
                {
                    int idx = reverse ? normal.Count - 1 - k : k;
                    float offset = StartDelay + k * Stagger;
                    UIAnimBase inst = Host.Player.GetInstance(normal[idx].Key);
                    plans.Add(new Plan { Info = normal[idx].Key, El = normal[idx].Value, Offset = offset });
                    maxEnd = Mathf.Max(maxEnd, offset + inst.Delay + inst.Duration);
                }

                // UIStarRating: yıldızlar yavaşça, sırayla açılır
                if (starPop != null)
                    for (int i = 0; i < stars.Count; i++)
                    {
                        float offset = 0.6f + i * 0.35f;
                        UIAnimBase inst = Host.Player.GetInstance(starPop);
                        plans.Add(new Plan { Info = starPop, El = stars[i], Offset = offset });
                        maxEnd = Mathf.Max(maxEnd, offset + inst.Delay + inst.Duration);
                    }
            }

            float period = maxEnd + 1f;
            foreach (Plan p in plans)
            {
                PreviewPlayer.Session sess = Host.Player.Begin(p.Info, p.El, p.Offset, period);
                sess.Reverse = reverse;
                sink.Add(sess);
            }
        }

        void EndPlan(List<PreviewPlayer.Session> sink)
        {
            if (Host.Player != null)
                foreach (PreviewPlayer.Session s in sink) Host.Player.End(s);
            sink.Clear();
        }

        string PlanText()
        {
            var sb = new StringBuilder();
            sb.Append("Panel: ").Append(_panelAnim != null ? _panelAnim.Name : "(animasyon yok)");

            if (!_spec.AutoAnim) { sb.Append("\nElemanlara ayrı animasyon eklenmez."); return sb.ToString(); }

            var lines = new List<string>();
            var seen = new HashSet<AutoSetupLogic.Role>();
            foreach (ElemSpec e in _spec.Elems)
            {
                if (!IsAnimated(e)) continue;
                AutoSetupLogic.Role role = RoleOf(e);
                if (!seen.Add(role)) continue;

                string label;
                switch (role)
                {
                    case AutoSetupLogic.Role.Title: label = "Başlık"; break;
                    case AutoSetupLogic.Role.Text: label = "Yazılar"; break;
                    case AutoSetupLogic.Role.Button: label = "Butonlar"; break;
                    case AutoSetupLogic.Role.Star: label = "Yıldızlar"; break;
                    default: label = "İkonlar"; break;
                }

                if (role == AutoSetupLogic.Role.Star && _spec.StarRating && _starRating)
                {
                    lines.Add(label + ": Star Rating (sırayla, sesli)");
                    continue;
                }
                PresetInfo p = AutoSetupLogic.DefaultFor(role, _all);
                lines.Add(label + ": " + (p != null ? p.Name : "-"));
            }
            foreach (string l in lines) sb.Append("\n").Append(l);
            sb.Append("\nBaşlangıç ").Append(StartDelay.ToString("0.00")).Append(" sn, elemanlar arası ").Append(Stagger.ToString("0.00")).Append(" sn");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ Yan panel
        void RebuildSide()
        {
            EndPlan(_sideSessions);
            _side.Clear();

            _side.Add(new Label(_spec.Name).TextStyle(15, Theme.Text, true));
            var desc = new Label(_spec.Description).TextStyle(11, Theme.Muted);
            desc.style.whiteSpace = WhiteSpace.Normal;
            desc.style.marginBottom = 8;
            _side.Add(desc);

            var stage = new VisualElement().Bg(Theme.Stage).Radius(8).Center();
            stage.style.height = 340;
            stage.style.flexShrink = 0;
            stage.style.overflow = Overflow.Hidden;
            stage.Add(BuildStageContent());
            _side.Add(stage);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            scroll.style.marginTop = 6;
            VisualElement c = scroll.contentContainer;

            // --- Animasyon
            c.Add(SectionTitle("ANİMASYON"));
            c.Add(MakeToggle("Önizlemede oynat", _playPreview, v => { _playPreview = v; RebuildSide(); }));
            if (_playPreview)
                c.Add(MakeToggle("Ters oynat (kapanış)", _reversePreview, v => { _reversePreview = v; RebuildSide(); }));

            var animDd = new DropdownField(_animChoices, AnimIndex());
            animDd.label = "Panel animasyonu";
            animDd.RegisterValueChangedCallback(e =>
            {
                _panelAnim = animDd.index <= 0 ? null : _all[animDd.index - 1];
                RebuildSide();
            });
            c.Add(animDd);

            var plan = new Label(PlanText()).TextStyle(10.5f, Theme.Muted);
            plan.style.whiteSpace = WhiteSpace.Normal;
            plan.style.marginTop = 4;
            c.Add(plan);

            // --- Tema
            c.Add(SectionTitle("TEMA"));
            VisualElement themes = new VisualElement().Row();
            themes.style.flexWrap = Wrap.Wrap;
            for (int i = 0; i < PanelLibrary.Themes.Count; i++)
            {
                int idx = i;
                PanelTheme t = PanelLibrary.Themes[i];
                themes.Add(MakeChip(t.Name, t.Primary, _themeIdx == i, () =>
                {
                    _themeIdx = idx;
                    RebuildGrid();
                    RebuildSide();
                }));
            }
            c.Add(themes);

            // --- Efektler
            c.Add(SectionTitle("EFEKTLER (birden fazla seçilebilir)"));
            VisualElement fx = new VisualElement().Row();
            fx.style.flexWrap = Wrap.Wrap;
            fx.Add(MakeChip("Yok", null, _effects.Count == 0, () => { _effects.Clear(); RebuildSide(); }));
            AddEffectChip(fx, "Sunburst", EffectChoice.Sunburst);
            AddEffectChip(fx, "Confetti", EffectChoice.Confetti);
            AddEffectChip(fx, "Gold Sparkles", EffectChoice.GoldSparkles);
            AddEffectChip(fx, "Falling Stars", EffectChoice.FallingStars);
            AddEffectChip(fx, "Coin Rain", EffectChoice.CoinRain);
            AddEffectChip(fx, "Snow", EffectChoice.Snow);
            c.Add(fx);

            // --- Ekran oranı
            c.Add(SectionTitle("EKRAN ORANI ÖNİZLEMESİ"));
            VisualElement dev = new VisualElement().Row();
            dev.Add(MakeChip("Sadece panel", null, _device == 0, () => { _device = 0; RebuildSide(); }));
            dev.Add(MakeChip("Telefon 9:16", null, _device == 1, () => { _device = 1; RebuildSide(); }));
            dev.Add(MakeChip("Tablet 3:4", null, _device == 2, () => { _device = 2; RebuildSide(); }));
            c.Add(dev);

            // --- Skin
            c.Add(SectionTitle("SKIN (kendi sprite/fontların)"));
            var skinField = new ObjectField("Skin") { objectType = typeof(UIAnimKitSkin), allowSceneObjects = false, value = KitSettings.Skin };
            skinField.RegisterValueChangedCallback(e => KitSettings.Skin = e.newValue as UIAnimKitSkin);
            c.Add(skinField);
            var newSkin = new Button(CreateSkin) { text = "Yeni Skin Oluştur" };
            newSkin.style.marginTop = 2;
            c.Add(newSkin);

            // --- Seçenekler
            c.Add(SectionTitle("SEÇENEKLER"));
            c.Add(MakeToggle("Panel arka planını temaya göre ayarla", _applyBg, v => _applyBg = v));
            c.Add(MakeToggle("Butonlara basma efekti ekle", _feedback, v => _feedback = v));
            if (_spec.StarRating) c.Add(MakeToggle("Yıldızları sırayla göster (Star Rating)", _starRating, v => { _starRating = v; RebuildSide(); }));
            c.Add(MakeToggle("Primary butonlara parlama (Shine) ekle", _shine, v => _shine = v));
            if (_spec.IsPopup) c.Add(MakeToggle("Panel kontrolcüsü ekle (Open/Close + karartma)", _controller, v => _controller = v));
            c.Add(MakeToggle("Animasyonları da ekle (Auto Setup)", _anims, v => _anims = v));
            c.Add(MakeToggle("Önce panelin mevcut çocuklarını sil", _clear, v => _clear = v));
            _side.Add(scroll);

            // --- Oluştur
            _targetLabel = new Label().TextStyle(11, Theme.Muted, true);
            _targetLabel.style.whiteSpace = WhiteSpace.Normal;
            _targetLabel.style.marginTop = 8;
            _side.Add(_targetLabel);

            var build = Widgets.Primary("Panel Oluştur", BuildClicked);
            build.style.height = 34;
            build.style.marginTop = 4;
            _side.Add(build);

            _resultLabel = new Label(_lastResult).TextStyle(11, _lastWarn ? Theme.Amber : Theme.Accent, true);
            _resultLabel.style.whiteSpace = WhiteSpace.Normal;
            _resultLabel.style.marginTop = 4;
            _side.Add(_resultLabel);

            UpdateTargetLabel();
            if (_playPreview) StartPlan(_spec, _mockRoot, _mockMap, _panelAnim, _reversePreview, _sideSessions);
        }

        int AnimIndex()
        {
            if (_panelAnim == null) return 0;
            int i = _all.IndexOf(_panelAnim);
            return i < 0 ? 0 : i + 1;
        }

        // Büyük önizleme: panelin kendisi ya da telefon/tablet ekranı içinde gerçek oranıyla
        VisualElement BuildStageContent()
        {
            _mockMap = new Dictionary<ElemSpec, VisualElement>();

            if (_device == 0)
            {
                float s = Mathf.Min(320f / _spec.Size.x, 316f / _spec.Size.y);
                _mockRoot = PanelMock.Build(_spec, CurrentTheme, s, _effects, _mockMap);
                return _mockRoot;
            }

            Vector2 screen = _device == 1 ? new Vector2(1080f, 1920f) : new Vector2(1536f, 2048f);
            float fs = Mathf.Min(320f / screen.x, 322f / screen.y);
            var frame = new VisualElement().Size(screen.x * fs, screen.y * fs)
                .Bg(new Color(0f, 0f, 0f, 0.28f)).Radius(10).Border(1, Theme.Border).Center();
            frame.style.overflow = Overflow.Hidden;
            _mockRoot = PanelMock.Build(_spec, CurrentTheme, fs, _effects, _mockMap);
            frame.Add(_mockRoot);
            return frame;
        }

        void AddEffectChip(VisualElement host, string label, EffectChoice choice)
        {
            host.Add(MakeChip(label, null, _effects.Contains(choice), () =>
            {
                if (!_effects.Remove(choice)) _effects.Add(choice);
                RebuildSide();
            }));
        }

        static Label SectionTitle(string text)
        {
            var l = new Label(text).TextStyle(10, Theme.Muted, true);
            l.style.marginTop = 10;
            l.style.marginBottom = 4;
            return l;
        }

        static VisualElement MakeChip(string text, Color? swatch, bool selected, Action onClick)
        {
            var chip = new VisualElement().Row().Pad(4, 9).Radius(12).Border(1, selected ? Theme.Accent : Theme.Border);
            chip.style.alignItems = Align.Center;
            chip.style.marginRight = 6;
            chip.style.marginBottom = 6;
            chip.style.backgroundColor = selected ? Theme.Hover : Color.clear;

            if (swatch.HasValue)
            {
                var dot = new VisualElement().Size(12, 12).Radius(6).Bg(swatch.Value);
                dot.style.marginRight = 6;
                chip.Add(dot);
            }
            chip.Add(new Label(text).TextStyle(11, selected ? Theme.Text : Theme.Muted, selected));
            chip.RegisterCallback<PointerDownEvent>(e => onClick());
            return chip;
        }

        static Toggle MakeToggle(string label, bool value, Action<bool> onChange)
        {
            var t = new Toggle(label) { value = value };
            t.RegisterValueChangedCallback(e => onChange(e.newValue));
            return t;
        }

        // ------------------------------------------------------------------ Skin
        void CreateSkin()
        {
            if (!AssetDatabase.IsValidFolder("Assets/UIAnimKit")) AssetDatabase.CreateFolder("Assets", "UIAnimKit");
            var skin = ScriptableObject.CreateInstance<UIAnimKitSkin>();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/UIAnimKit/MySkin.asset");
            AssetDatabase.CreateAsset(skin, path);
            AssetDatabase.SaveAssets();
            KitSettings.Skin = skin;
            EditorGUIUtility.PingObject(skin);
            Report("Skin oluşturuldu: " + path + " (sprite/font alanlarını doldur)", false);
            RebuildSide();
        }

        // ------------------------------------------------------------------ Oluştur
        // Hedef: seçili UI objesi (Canvas olmayan, RectTransform'lu) varsa o; yoksa null -> otomatik oluşturulur
        static GameObject SelectedTarget()
        {
            GameObject sel = Selection.activeGameObject;
            if (sel == null || EditorUtility.IsPersistent(sel)) return null;
            if (sel.GetComponent<RectTransform>() == null || sel.GetComponent<Canvas>() != null) return null;
            return sel;
        }

        void UpdateTargetLabel()
        {
            if (_targetLabel == null) return;
            GameObject t = SelectedTarget();
            _targetLabel.text = t != null
                ? "Hedef: " + t.name + " (seçili panelin içine kurulur)"
                : "Hedef: otomatik yeni Panel (sahnedeki Canvas'ı kullanır, yoksa oluşturur)";
        }

        void Report(string msg, bool warn)
        {
            _lastResult = msg;
            _lastWarn = warn;
            if (_resultLabel != null)
            {
                _resultLabel.text = msg;
                _resultLabel.style.color = warn ? Theme.Amber : Theme.Accent;
            }
            Host.SetStatus(msg);
        }

        void BuildClicked()
        {
            GameObject target = SelectedTarget();
            bool auto = target == null;

            var o = new BuildOptions
            {
                ApplyBackground = _applyBg,
                AddFeedback = _feedback,
                AddAnimations = _anims,
                ClearChildren = _clear,
                AddStarRating = _starRating,
                AddShine = _shine,
                AddPanelController = _controller,
                PanelAnim = _panelAnim,
                NoPanelAnim = _panelAnim == null
            };
            // Sunburst en başa, diğerleri sonra eklensin
            if (_effects.Contains(EffectChoice.Sunburst)) o.Effects.Add(EffectChoice.Sunburst);
            foreach (EffectChoice e in _effects) if (e != EffectChoice.Sunburst) o.Effects.Add(e);

            string error;
            int n = PanelBuilder.Build(target, _spec, CurrentTheme, o, out error);
            if (error != null) { Report(error, true); return; }

            GameObject made = Selection.activeGameObject;
            Report(_spec.Name + (auto ? " otomatik oluşturulan panele kuruldu: " : " oluşturuldu: ")
                   + (made != null ? made.name + " · " : "") + n + " öğe (Ctrl+Z ile tek seferde geri alınır)", false);
            if (made != null) EditorGUIUtility.PingObject(made);
            UpdateTargetLabel();
        }
    }
}
