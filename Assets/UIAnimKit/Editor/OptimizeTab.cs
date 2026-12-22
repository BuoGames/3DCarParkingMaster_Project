using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// UI Optimize sekmesi: mobilde gereksiz maliyet yaratan UI ayarlarını bulur ve düzeltir
    /// (gereksiz Raycast Target, Pixel Perfect, fazla Outline/Shadow, Mask, çok Canvas).
    /// </summary>
    sealed class OptimizeTab : TabView
    {
        sealed class Finding
        {
            public string Title, Detail;
            public bool Warn;
            public List<UnityEngine.Object> Objects = new List<UnityEngine.Object>();
            public Action Fix;
        }

        int _scope;   // 0: seçili obje, 1: tüm sahne
        readonly List<Finding> _findings = new List<Finding>();
        VisualElement _scopeBar;
        ScrollView _list;
        Label _summary;
        Button _fixAll;

        public OptimizeTab(IUIAnimKitHost host) : base(host) { }

        public override string Hint { get { return "Mobil için gereksiz UI maliyetlerini bul ve düzelt"; } }

        public override void Build()
        {
            Root = new VisualElement().Grow();
            Root.style.minHeight = 0;

            VisualElement top = new VisualElement().Row().Pad(8, 12).BorderB(1, Theme.Border);
            top.style.alignItems = Align.Center;
            _scopeBar = new VisualElement().Row();
            top.Add(_scopeBar);
            top.Add(new VisualElement().Grow());

            var scan = new Button(Scan) { text = "Tara" };
            scan.style.marginRight = 6;
            top.Add(scan);
            _fixAll = new Button(FixAll) { text = "Hepsini Düzelt" };
            _fixAll.Bg(Theme.Accent).Radius(6).Border(0, Color.clear);
            _fixAll.style.color = Color.white;
            _fixAll.style.unityFontStyleAndWeight = FontStyle.Bold;
            top.Add(_fixAll);
            Root.Add(top);

            _summary = new Label().TextStyle(12, Theme.Muted);
            _summary.style.marginLeft = 12; _summary.style.marginTop = 10; _summary.style.marginBottom = 4;
            Root.Add(_summary);

            _list = new ScrollView(ScrollViewMode.Vertical);
            _list.style.flexGrow = 1;
            _list.contentContainer.style.paddingLeft = 12;
            _list.contentContainer.style.paddingRight = 12;
            Root.Add(_list);

            RebuildScope();
        }

        public override void OnShow() { Scan(); }

        public override void OnSelectionChanged() { if (_scope == 0 && Root != null && Root.parent != null) Scan(); }

        void RebuildScope()
        {
            _scopeBar.Clear();
            _scopeBar.Add(Chip("Seçili obje", _scope == 0, () => { _scope = 0; RebuildScope(); Scan(); }));
            _scopeBar.Add(Chip("Tüm sahne", _scope == 1, () => { _scope = 1; RebuildScope(); Scan(); }));
        }

        static VisualElement Chip(string text, bool selected, Action onClick)
        {
            var chip = new Label(text).TextStyle(11.5f, selected ? Color.white : Theme.Muted, selected);
            chip.Pad(4, 11).Radius(12);
            chip.style.marginRight = 6;
            chip.style.backgroundColor = selected ? Theme.Accent : Color.clear;
            chip.RegisterCallback<PointerDownEvent>(e => onClick());
            return chip;
        }

        // ------------------------------------------------------------------ Tarama
        List<GameObject> Roots()
        {
            if (_scope == 1)
                return UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(c => c.isRootCanvas).Select(c => c.gameObject).ToList();

            GameObject sel = Selection.activeGameObject;
            var l = new List<GameObject>();
            if (sel != null && !EditorUtility.IsPersistent(sel)) l.Add(sel);
            return l;
        }

        void Scan()
        {
            _findings.Clear();
            List<GameObject> roots = Roots();

            if (roots.Count == 0)
            {
                _summary.text = _scope == 0 ? "Hierarchy'den bir panel seç veya \"Tüm sahne\"yi dene." : "Sahnede Canvas bulunamadı.";
                Render();
                return;
            }

            var graphics = roots.SelectMany(r => r.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)).Distinct().ToList();
            var canvases = roots.SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).Distinct().ToList();

            // 1) Gereksiz Raycast Target
            var rayBad = graphics.Where(g => g.raycastTarget && !IsInteractive(g)).ToList();
            if (rayBad.Count > 0)
            {
                var f = new Finding
                {
                    Warn = true,
                    Title = rayBad.Count + " grafikte gereksiz Raycast Target",
                    Detail = "Tıklanmayan Image/Text'lerde raycast açık kalınca her dokunuşta boşuna test edilir. Kapatmak güvenlidir."
                };
                f.Objects.AddRange(rayBad.Select(g => (UnityEngine.Object)g.gameObject));
                f.Fix = () =>
                {
                    foreach (var g in rayBad)
                    {
                        if (g == null) continue;
                        Undo.RecordObject(g, "UIAnimKit Optimize");
                        g.raycastTarget = false;
                        EditorUtility.SetDirty(g);
                    }
                };
                _findings.Add(f);
            }

            // 2) Pixel Perfect
            var pp = canvases.Where(c => c.pixelPerfect).ToList();
            if (pp.Count > 0)
            {
                var f = new Finding
                {
                    Warn = true,
                    Title = pp.Count + " Canvas'ta Pixel Perfect açık",
                    Detail = "Pixel Perfect, hareketli UI'da her frame ek hesap yapar ve animasyonlarda titremeye yol açabilir."
                };
                f.Objects.AddRange(pp.Select(c => (UnityEngine.Object)c.gameObject));
                f.Fix = () =>
                {
                    foreach (var c in pp)
                    {
                        if (c == null) continue;
                        Undo.RecordObject(c, "UIAnimKit Optimize");
                        c.pixelPerfect = false;
                        EditorUtility.SetDirty(c);
                    }
                };
                _findings.Add(f);
            }

            // 3) Outline / Shadow
            var fx = roots.SelectMany(r => r.GetComponentsInChildren<UnityEngine.UI.Shadow>(true)).Distinct().ToList();
            if (fx.Count > 3)
            {
                var f = new Finding
                {
                    Warn = false,
                    Title = fx.Count + " Outline/Shadow bileşeni",
                    Detail = "Her biri grafiğin mesh'ini 4-5 kat çoğaltır. Çerçeve ve gölgeleri sprite ile yapmak mobilde daha hafiftir. (Otomatik düzeltme yok.)"
                };
                f.Objects.AddRange(fx.Select(s => (UnityEngine.Object)s.gameObject));
                _findings.Add(f);
            }

            // 4) Mask
            var masks = roots.SelectMany(r => r.GetComponentsInChildren<UnityEngine.UI.Mask>(true)).Distinct().ToList();
            if (masks.Count > 0)
            {
                var f = new Finding
                {
                    Warn = false,
                    Title = masks.Count + " Mask (stencil) bileşeni",
                    Detail = "Dikdörtgen kırpma için RectMask2D çok daha ucuzdur. Yuvarlak/şekilli kırpma gerekmiyorsa değiştir. (Otomatik düzeltme yok.)"
                };
                f.Objects.AddRange(masks.Select(m => (UnityEngine.Object)m.gameObject));
                _findings.Add(f);
            }

            // 5) Çok sayıda iç içe Canvas
            var nested = canvases.Where(c => !c.isRootCanvas).ToList();
            if (nested.Count > 6)
            {
                var f = new Finding
                {
                    Warn = false,
                    Title = nested.Count + " iç içe (nested) Canvas",
                    Detail = "Sık değişen UI'ı ayrı Canvas'a almak iyi, ama gereğinden fazlası batching'i bozar."
                };
                f.Objects.AddRange(nested.Select(c => (UnityEngine.Object)c.gameObject));
                _findings.Add(f);
            }

            int fixable = _findings.Count(f => f.Fix != null);
            _summary.text = _findings.Count == 0
                ? "Sorun bulunamadı ✓   (" + graphics.Count + " grafik, " + canvases.Count + " canvas tarandı)"
                : _findings.Count + " bulgu, " + fixable + " tanesi otomatik düzeltilebilir   (" + graphics.Count + " grafik tarandı)";
            Render();
        }

        // Tıklanabilir/etkileşimli mi? (Selectable veya herhangi bir EventSystem handler'ı olan bir ata var mı)
        static bool IsInteractive(UnityEngine.UI.Graphic g)
        {
            if (g.GetComponentInParent<UnityEngine.UI.Selectable>(true) != null) return true;
            foreach (MonoBehaviour mb in g.GetComponentsInParent<MonoBehaviour>(true))
                if (mb is IEventSystemHandler) return true;
            return false;
        }

        // ------------------------------------------------------------------ Liste
        void Render()
        {
            _fixAll.SetEnabled(_findings.Any(f => f.Fix != null));
            VisualElement c = _list.contentContainer;
            c.Clear();

            foreach (Finding f in _findings)
            {
                var card = new VisualElement().Bg(Theme.Card).Radius(6).Pad(8, 10);
                card.style.marginBottom = 6;

                var head = new VisualElement().Row();
                head.style.alignItems = Align.Center;
                var dot = new VisualElement().Size(10, 10).Radius(5).Bg(f.Warn ? Theme.Amber : Theme.Muted);
                dot.style.marginRight = 8;
                head.Add(dot);
                var title = new Label(f.Title).TextStyle(12.5f, Theme.Text, true);
                title.style.flexGrow = 1;
                head.Add(title);

                Finding captured = f;
                var select = new Button(() => Selection.objects = captured.Objects.Where(o => o != null).ToArray()) { text = "Seç" };
                head.Add(select);
                if (f.Fix != null)
                {
                    var fix = new Button(() =>
                    {
                        Undo.IncrementCurrentGroup();
                        Undo.SetCurrentGroupName("UIAnimKit Optimize");
                        int g = Undo.GetCurrentGroup();
                        captured.Fix();
                        Undo.CollapseUndoOperations(g);
                        Host.SetStatus("Düzeltildi: " + captured.Title);
                        Scan();
                    }) { text = "Düzelt" };
                    fix.style.marginLeft = 4;
                    head.Add(fix);
                }
                card.Add(head);

                var detail = new Label(f.Detail).TextStyle(11, Theme.Muted);
                detail.style.whiteSpace = WhiteSpace.Normal;
                detail.style.marginTop = 4;
                card.Add(detail);
                c.Add(card);
            }
        }

        void FixAll()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("UIAnimKit Optimize");
            int g = Undo.GetCurrentGroup();
            int n = 0;
            foreach (Finding f in _findings)
                if (f.Fix != null) { f.Fix(); n++; }
            Undo.CollapseUndoOperations(g);
            Host.SetStatus(n + " bulgu düzeltildi (Ctrl+Z ile geri al)");
            Scan();
        }
    }
}
