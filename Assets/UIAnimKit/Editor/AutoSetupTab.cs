using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// Auto Setup sekmesi: seçili paneli tarar, çocuklara preset önerir.
    /// Satırın üstüne gelince tek animasyon, sağda panelin gerçek yerleşimiyle sıralı açılış önizlenir.
    /// </summary>
    sealed class AutoSetupTab : TabView
    {
        sealed class Plan { public PresetInfo Info; public VisualElement El; public float Offset; }

        GameObject _root;
        List<AutoSetupLogic.Row> _rows = new List<AutoSetupLogic.Row>();
        List<PresetInfo> _all, _panelPresets;
        List<string> _allChoices, _panelChoices;
        PresetInfo _panelPreset;
        float _startDelay = 0.25f;
        float _stagger = 0.08f;
        bool _addFeedback = true;
        bool _reverse;
        bool _visible;

        VisualElement _previewHost;
        PreviewPlayer.Session _rowSession;
        readonly List<PreviewPlayer.Session> _seq = new List<PreviewPlayer.Session>();
        readonly Dictionary<AutoSetupLogic.Row, VisualElement> _mockEls = new Dictionary<AutoSetupLogic.Row, VisualElement>();

        public AutoSetupTab(IUIAnimKitHost host) : base(host) { }

        public override string Hint { get { return "Satırın üstüne gel: önizleme oynar"; } }

        static readonly string[] PanelCategories = { "Win/Fail", "Event", "Popup", "Basic" };

        public override void Build()
        {
            Root = new VisualElement().Grow();
            Root.style.minHeight = 0;
            LoadLists();
        }

        void LoadLists()
        {
            _all = PresetCatalog.All.ToList();
            _allChoices = new List<string> { "(Yok)" };
            _allChoices.AddRange(_all.Select(p => p.Category + " / " + p.Name));

            _panelPresets = _all.Where(p => PanelCategories.Contains(p.Category)).ToList();
            _panelChoices = new List<string> { "(Yok)" };
            _panelChoices.AddRange(_panelPresets.Select(p => p.Category + " / " + p.Name));
        }

        public override void OnShow() { _visible = true; LoadLists(); Refresh(true); }

        public override void OnHide()
        {
            _visible = false;
            EndPreview();
        }

        public override void OnSelectionChanged() { if (_visible) Refresh(true); }

        // ------------------------------------------------------------------ Yenileme
        void Refresh(bool rescan)
        {
            EndPreview();
            if (rescan)
            {
                GameObject sel = Selection.activeGameObject;
                _root = (sel != null && !EditorUtility.IsPersistent(sel)) ? sel : null;
                _rows = AutoSetupLogic.Scan(_root, _all, KitSettings.ReplaceExisting);
                _panelPreset = AutoSetupLogic.DefaultPanel(_root, _all);
            }

            Root.Clear();
            if (_root == null)
            {
                var hint = new Label("Hedef yok. Hierarchy'de bir panel (örn. WinPanel) seç.\nYoksa Panel Templates sekmesinden hazır bir panel oluşturabilirsin.")
                    .TextStyle(12, Theme.Muted);
                hint.style.marginTop = 24; hint.style.marginLeft = 16;
                hint.style.whiteSpace = WhiteSpace.Normal;
                Root.Add(hint);
                return;
            }

            VisualElement main = new VisualElement().Row().Grow();
            main.style.minHeight = 0;
            main.Add(BuildLeft());
            main.Add(BuildRight());
            Root.Add(main);

            RebuildPreview();
        }

        // ------------------------------------------------------------------ Sol: ayarlar + liste
        VisualElement BuildLeft()
        {
            VisualElement left = new VisualElement().Grow();
            left.style.minWidth = 0;

            VisualElement settings = new VisualElement().Pad(12);
            settings.Add(new Label("Panel: " + _root.name).TextStyle(13, Theme.Accent, true));
            UIAnimBase rootAnim = _root.GetComponent<UIAnimBase>();
            if (rootAnim != null)
            {
                var cur = new Label("Panelde şu an: " + AutoSetupLogic.ExistingName(rootAnim)).TextStyle(11, Theme.Amber, true);
                cur.style.marginTop = 2;
                settings.Add(cur);
            }
            var sub = new Label("Çocuk elemanlara animasyon ve sıralı açılış eklenir. Bir satırın üstüne gelerek o animasyonu görebilirsin.")
                .TextStyle(11, Theme.Muted);
            sub.style.whiteSpace = WhiteSpace.Normal;
            settings.Add(sub);

            var panelDd = new DropdownField("Panel animasyonu", _panelChoices, IndexOf(_panelPresets, _panelPreset));
            panelDd.style.marginTop = 8;
            panelDd.RegisterValueChangedCallback(e =>
            {
                _panelPreset = panelDd.index <= 0 ? null : _panelPresets[panelDd.index - 1];
                RebuildPreview();
            });
            settings.Add(panelDd);

            var delay = new Slider("Başlangıç gecikmesi (sn)", 0f, 1f) { value = _startDelay, showInputField = true };
            delay.RegisterValueChangedCallback(e => { _startDelay = e.newValue; RebuildPreview(); });
            settings.Add(delay);

            var stagger = new Slider("Elemanlar arası gecikme (sn)", 0f, 0.3f) { value = _stagger, showInputField = true };
            stagger.RegisterValueChangedCallback(e => { _stagger = e.newValue; RebuildPreview(); });
            settings.Add(stagger);

            var fb = new Toggle("Butonlara basma efekti ekle (Button Feedback)") { value = _addFeedback };
            fb.RegisterValueChangedCallback(e => _addFeedback = e.newValue);
            settings.Add(fb);

            var rep = new Toggle("Mevcut animasyonun yerine geçir") { value = KitSettings.ReplaceExisting };
            rep.RegisterValueChangedCallback(e => { KitSettings.ReplaceExisting = e.newValue; Refresh(true); });
            settings.Add(rep);
            left.Add(settings);

            var listTitle = new Label("ALGILANAN ELEMANLAR (" + _rows.Count + ")").TextStyle(10, Theme.Muted, true);
            listTitle.style.marginLeft = 12; listTitle.style.marginBottom = 4;
            left.Add(listTitle);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            scroll.contentContainer.style.paddingLeft = 12;
            scroll.contentContainer.style.paddingRight = 12;
            if (_rows.Count == 0)
                scroll.Add(new Label("Animasyonlanacak çocuk eleman bulunamadı (zaten animasyonlu olabilirler).").TextStyle(12, Theme.Muted));
            foreach (AutoSetupLogic.Row r in _rows) scroll.Add(BuildRow(r));
            left.Add(scroll);

            VisualElement bar = new VisualElement().Row().Pad(8, 12).Bg(Theme.Panel).BorderT(1, Theme.Border);
            bar.style.alignItems = Align.Center;
            bar.Add(new VisualElement().Grow());

            var playBtn = new Button(() => ScenePlay(false)) { text = "▶ Sahnede Oynat" };
            playBtn.style.marginRight = 6;
            bar.Add(playBtn);
            var stopBtn = new Button(() => ScenePreview.Stop()) { text = "■" };
            stopBtn.style.marginRight = 12;
            bar.Add(stopBtn);

            var rescanBtn = new Button(() => Refresh(true)) { text = "Yeniden Tara" };
            rescanBtn.style.marginRight = 8;
            bar.Add(rescanBtn);

            var apply = new Button(ApplyClicked) { text = "Uygula" };
            apply.Bg(Theme.Accent).Radius(6).Border(0, Color.clear);
            apply.style.color = Color.white;
            apply.style.unityFontStyleAndWeight = FontStyle.Bold;
            apply.style.height = 28;
            apply.style.paddingLeft = 18; apply.style.paddingRight = 18;
            bar.Add(apply);
            left.Add(bar);
            return left;
        }

        VisualElement BuildRow(AutoSetupLogic.Row r)
        {
            VisualElement row = new VisualElement().Row().Pad(5, 8).Bg(Theme.Card).Radius(6).Border(1, Color.clear);
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 4;

            var tg = new Toggle { value = r.Include };
            tg.RegisterValueChangedCallback(e => { r.Include = e.newValue; RebuildPreview(); });

            // Hover'da bu satırın animasyonunu oynatan mini önizleme
            var stage = new VisualElement().Size(64, 40).Bg(Theme.Stage).Radius(6).Center();
            stage.style.overflow = Overflow.Hidden;
            stage.style.marginLeft = 4;
            stage.style.marginRight = 8;
            VisualElement dummy = DummyFactory.Build(AutoSetupLogic.ShapeFor(r.Role), 0.5f);
            stage.Add(dummy);

            var pill = new Label(r.Role.ToString()).TextStyle(10, Color.white, true, TextAnchor.MiddleCenter)
                .Bg(RoleColor(r.Role)).Radius(8).Pad(1, 7);
            pill.style.minWidth = 48;
            pill.style.marginRight = 8;

            var name = new Label(r.Path).TextStyle(11.5f, Theme.Text).Ellipsis();
            name.style.flexGrow = 1;
            name.style.flexShrink = 1;

            var dd = new DropdownField(_allChoices, IndexOf(_all, r.Preset));
            dd.style.width = 190;
            dd.RegisterValueChangedCallback(e =>
            {
                r.Preset = dd.index <= 0 ? null : _all[dd.index - 1];
                // Animasyonlu bir satırda farklı preset seçilince değiştirme otomatik işaretlenir
                if (r.Existing != null && r.Preset != null && (r.Preset.Type != r.Existing.GetType() || r.Preset.IsUser) && !r.Include)
                {
                    r.Include = true;
                    tg.SetValueWithoutNotify(true);
                }
                RebuildPreview();
            });

            row.Add(tg); row.Add(stage); row.Add(pill); row.Add(name);
            if (r.Existing != null)
            {
                var cur = new Label("Mevcut: " + AutoSetupLogic.ExistingName(r.Existing)).TextStyle(10, Theme.Amber, true).Ellipsis();
                cur.style.width = 110;
                cur.style.flexShrink = 0;
                cur.style.marginRight = 6;
                row.Add(cur);
            }
            row.Add(dd);

            row.RegisterCallback<PointerEnterEvent>(e =>
            {
                EndRowPreview();
                if (r.Preset != null) _rowSession = Host.Player.Begin(r.Preset, dummy);
                Highlight(r, true);
                row.BorderColor(Theme.Accent);
            });
            row.RegisterCallback<PointerLeaveEvent>(e =>
            {
                EndRowPreview();
                Highlight(r, false);
                row.BorderColor(Color.clear);
            });
            return row;
        }

        void Highlight(AutoSetupLogic.Row r, bool on)
        {
            VisualElement el;
            if (_mockEls.TryGetValue(r, out el) && el != null) el.Border(on ? 2f : 0f, Theme.Accent);
        }

        // ------------------------------------------------------------------ Sağ: sıralı önizleme
        VisualElement BuildRight()
        {
            VisualElement right = new VisualElement().Pad(12).Bg(Theme.Panel).BorderL(1, Theme.Border);
            right.style.width = 352;
            right.style.flexShrink = 0;

            right.Add(new Label("ÖNİZLEME").TextStyle(10, Theme.Muted, true));
            var cap = new Label("Panelinin gerçek yerleşimiyle sıralı açılış").TextStyle(11, Theme.Muted);
            cap.style.marginBottom = 8;
            right.Add(cap);

            _previewHost = new VisualElement();
            right.Add(_previewHost);

            var rev = new Toggle("Ters oynat (kapanış)") { value = _reverse };
            rev.style.marginTop = 8;
            rev.RegisterValueChangedCallback(e => { _reverse = e.newValue; RebuildPreview(); });
            right.Add(rev);
            return right;
        }

        void RebuildPreview()
        {
            EndPreview();
            _mockEls.Clear();
            if (_previewHost == null) return;
            _previewHost.Clear();
            if (_root == null) return;

            var rrt = _root.GetComponent<RectTransform>();
            if (rrt == null || rrt.rect.width < 1f || rrt.rect.height < 1f)
            {
                _previewHost.Add(new Label("Önizleme için bir UI paneli (RectTransform) seç.").TextStyle(11, Theme.Muted));
                return;
            }

            Rect rr = rrt.rect;
            const float maxW = 326f, maxH = 400f;
            float s = Mathf.Min(maxW / rr.width, maxH / rr.height);

            var stageBox = new VisualElement().Bg(Theme.Stage).Radius(8).Center();
            stageBox.style.height = maxH + 16;
            stageBox.style.overflow = Overflow.Hidden;

            Color pc = Theme.DummyFill;
            var g = _root.GetComponent<UnityEngine.UI.Graphic>();
            if (g != null) { pc = g.color; pc.a = Mathf.Max(pc.a, 0.6f); }
            var mock = new VisualElement().Size(rr.width * s, rr.height * s).Bg(pc).Radius(Mathf.Max(4f, 22f * s));

            var animated = new List<KeyValuePair<AutoSetupLogic.Row, VisualElement>>();
            foreach (AutoSetupLogic.Row r in _rows)
            {
                VisualElement el = MakeMockEl(r, rrt, rr, s);
                if (el == null) continue;
                mock.Add(el);
                _mockEls[r] = el;
                if (r.Include && r.Preset != null)
                    animated.Add(new KeyValuePair<AutoSetupLogic.Row, VisualElement>(r, el));
            }
            stageBox.Add(mock);
            _previewHost.Add(stageBox);

            // Zamanlama planı (AnimSequence ile aynı mantık: ters oynatırken sıra da tersine döner)
            var plans = new List<Plan>();
            float maxEnd = 0.5f;
            if (_panelPreset != null)
            {
                UIAnimBase pi = Host.Player.GetInstance(_panelPreset);
                plans.Add(new Plan { Info = _panelPreset, El = mock, Offset = 0f });
                maxEnd = Mathf.Max(maxEnd, pi.Delay + pi.Duration);
            }
            for (int k = 0; k < animated.Count; k++)
            {
                int idx = _reverse ? animated.Count - 1 - k : k;
                AutoSetupLogic.Row row = animated[idx].Key;
                float offset = _startDelay + k * _stagger;
                UIAnimBase inst = Host.Player.GetInstance(row.Preset);
                plans.Add(new Plan { Info = row.Preset, El = animated[idx].Value, Offset = offset });
                maxEnd = Mathf.Max(maxEnd, offset + inst.Delay + inst.Duration);
            }

            float period = maxEnd + 1f;
            foreach (Plan p in plans)
            {
                PreviewPlayer.Session sess = Host.Player.Begin(p.Info, p.El, p.Offset, period);
                sess.Reverse = _reverse;
                _seq.Add(sess);
            }
        }

        VisualElement MakeMockEl(AutoSetupLogic.Row r, RectTransform rrt, Rect rr, float s)
        {
            var ert = r.Go.transform as RectTransform;
            if (ert == null) return null;

            Vector3 c = rrt.InverseTransformPoint(ert.TransformPoint(ert.rect.center));
            Vector3 ls = ert.lossyScale, rs = rrt.lossyScale;
            float fx = Mathf.Abs(rs.x) > 1e-5f ? ls.x / rs.x : 1f;
            float fy = Mathf.Abs(rs.y) > 1e-5f ? ls.y / rs.y : 1f;
            float w = Mathf.Max(2f, ert.rect.width * fx);
            float h = Mathf.Max(2f, ert.rect.height * fy);
            float left = (c.x - rr.xMin - w * 0.5f) * s;
            float top = (rr.yMax - c.y - h * 0.5f) * s;

            Color col = RoleColor(r.Role);
            var gr = r.Go.GetComponent<UnityEngine.UI.Graphic>();
            if (gr != null) { col = gr.color; col.a = 1f; }

            VisualElement el;
            switch (r.Role)
            {
                case AutoSetupLogic.Role.Star:
                    el = DummyFactory.StarShape(col, Mathf.Min(w, h) * s);
                    break;

                case AutoSetupLogic.Role.Title:
                case AutoSetupLogic.Role.Text:
                    el = new VisualElement().Center();
                    var bar = new VisualElement().Bg(col).Radius(3f);
                    bar.style.width = w * s * 0.8f;
                    bar.style.height = Mathf.Max(3f, h * s * 0.35f);
                    el.Add(bar);
                    break;

                case AutoSetupLogic.Role.Button:
                    el = new VisualElement().Bg(col).Radius(h * s * 0.3f);
                    break;

                default:
                    el = new VisualElement().Bg(col).Radius(Mathf.Min(w, h) * s * 0.25f);
                    break;
            }

            el.style.position = Position.Absolute;
            el.style.left = left; el.style.top = top;
            el.style.width = Mathf.Max(2f, w * s); el.style.height = Mathf.Max(2f, h * s);
            el.tooltip = r.Path;
            return el;
        }

        // ------------------------------------------------------------------ Uygula
        void ApplyClicked()
        {
            if (_root == null) return;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("UIAnimKit Auto Setup");
            int group = Undo.GetCurrentGroup();

            int replaced;
            int added = AutoSetupLogic.Apply(_root, _rows, _panelPreset, _startDelay, _stagger,
                _addFeedback, KitSettings.ReplaceExisting, out replaced);

            Undo.CollapseUndoOperations(group);
            string msg = added + " component eklendi";
            if (replaced > 0) msg += ", " + replaced + " eski animasyon değiştirildi";
            Host.SetStatus(msg + " (Ctrl+Z ile tek seferde geri alınır)");
            Refresh(true);
        }

        void ScenePlay(bool reverse)
        {
            if (_root == null) return;
            string error;
            if (!ScenePreview.Play(_root, reverse, out error)) Host.SetStatus(error);
        }

        // ------------------------------------------------------------------ Yardımcılar
        void EndRowPreview()
        {
            if (_rowSession != null && Host.Player != null) Host.Player.End(_rowSession);
            _rowSession = null;
        }

        void EndPreview()
        {
            EndRowPreview();
            if (Host.Player != null)
                foreach (PreviewPlayer.Session s in _seq) Host.Player.End(s);
            _seq.Clear();
        }

        static int IndexOf(List<PresetInfo> list, PresetInfo p)
        {
            int i = p == null ? -1 : list.IndexOf(p);
            return i + 1; // 0 = (Yok)
        }

        static Color RoleColor(AutoSetupLogic.Role r)
        {
            switch (r)
            {
                case AutoSetupLogic.Role.Button: return Theme.Accent;
                case AutoSetupLogic.Role.Title: return Theme.Amber;
                case AutoSetupLogic.Role.Star: return Theme.Amber;
                case AutoSetupLogic.Role.Text: return Theme.Muted;
                default: return Theme.DummyFill;
            }
        }
    }
}
