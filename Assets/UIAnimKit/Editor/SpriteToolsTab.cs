using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// Sprite Tools sekmesi:
    ///  - Slicer: sprite sheet'i otomatik (alfa) veya grid ile kesip adlandırır, önizlemede kesikleri tek tıkla çıkarırsın.
    ///  - 9-Slice: border değerlerini görselden tahmin eder, düzenleyip uygular.
    ///  - Sprite → UI: seçili sprite'ları hedef panele Image olarak dizer.
    ///  - Frame Anim: sprite'lardan kare kare animasyon (UIFrameAnim) oluşturur.
    /// Project'te sprite/texture seç, Hierarchy'de hedef paneli seç: sekme ikisini de hatırlar.
    /// </summary>
    sealed class SpriteToolsTab : TabView
    {
        enum Mode { Slice, NineSlice, ToUI, Frame }

        sealed class BorderRow
        {
            public Sprite Sprite;
            public string Path;
            public RectInt Rect;
            public Vector4 Border;   // sol, alt, sağ, üst
        }

        static readonly string[] PivotNames = { "Center", "Bottom Center", "Top Center", "Left Center", "Right Center", "Bottom Left", "Bottom Right", "Top Left", "Top Right" };
        static readonly SpriteAlignment[] PivotAlign =
        {
            SpriteAlignment.Center, SpriteAlignment.BottomCenter, SpriteAlignment.TopCenter, SpriteAlignment.LeftCenter,
            SpriteAlignment.RightCenter, SpriteAlignment.BottomLeft, SpriteAlignment.BottomRight, SpriteAlignment.TopLeft, SpriteAlignment.TopRight
        };
        static readonly Vector2[] PivotVec =
        {
            new Vector2(.5f, .5f), new Vector2(.5f, 0f), new Vector2(.5f, 1f), new Vector2(0f, .5f),
            new Vector2(1f, .5f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f)
        };

        Mode _mode = Mode.Slice;
        bool _visible;
        List<string> _paths = new List<string>();
        List<Sprite> _sprites = new List<Sprite>();
        GameObject _target;

        VisualElement _top, _body;
        Label _info, _resultLabel;

        // Slicer
        int _method, _minSize = 4, _merge = 2, _alpha = 10;
        int _cellW = 64, _cellH = 64, _padX, _padY, _offX, _offY;
        bool _skipEmpty = true, _trim;
        string _prefix = "";
        int _digits = 2, _pivotIdx;
        bool _mobile = true, _keepNames = true;
        int _previewIdx;
        SpriteSlicing.Pixels _px;
        string _pxPath;
        List<RectInt> _prevRects = new List<RectInt>();
        readonly HashSet<RectInt> _excluded = new HashSet<RectInt>();

        // 9-Slice
        readonly List<BorderRow> _rows = new List<BorderRow>();
        int _tol = 6, _rowSel;
        bool _sym = true;

        // Sprite -> UI
        int _layout = 1, _cols = 3, _space = 24, _scale = 100, _maxSize;
        bool _preserve = true, _asButton;

        // Frame Anim
        int _fps = 12, _loopIdx = 1;
        bool _native;
        IVisualElementScheduledItem _frameTimer;

        public SpriteToolsTab(IUIAnimKitHost host) : base(host) { }

        public override string Hint { get { return "Project'te sprite seç, Hierarchy'de hedef paneli seç"; } }

        public override void Build()
        {
            Root = new VisualElement().Grow();
            Root.style.minHeight = 0;

            _top = new VisualElement().Row().Pad(8, 12).BorderB(1, Theme.Border);
            _top.style.alignItems = Align.Center;
            Root.Add(_top);

            _resultLabel = new Label().TextStyle(11.5f, Theme.Accent, true);
            _resultLabel.style.whiteSpace = WhiteSpace.Normal;
            _resultLabel.style.marginLeft = 14;
            _resultLabel.style.marginRight = 14;
            _resultLabel.style.marginTop = 6;
            Root.Add(_resultLabel);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            scroll.contentContainer.style.paddingLeft = 14;
            scroll.contentContainer.style.paddingRight = 14;
            scroll.contentContainer.style.paddingTop = 10;
            _body = scroll.contentContainer;
            Root.Add(scroll);
        }

        public override void OnShow()
        {
            _visible = true;
            ReadSelection();
            RebuildAll();
        }

        public override void OnHide()
        {
            _visible = false;
            StopFrameTimer();
        }

        public override void OnSelectionChanged()
        {
            if (!_visible) return;
            ReadSelection();
            RebuildAll();
        }

        // ------------------------------------------------------------------ Seçim
        void ReadSelection()
        {
            var paths = new List<string>();
            var sprites = new List<Sprite>();
            foreach (UnityEngine.Object o in Selection.objects)
            {
                string p = AssetDatabase.GetAssetPath(o);
                if (string.IsNullOrEmpty(p) || !(AssetImporter.GetAtPath(p) is TextureImporter)) continue;
                if (!paths.Contains(p)) paths.Add(p);

                var sp = o as Sprite;
                if (sp != null) sprites.Add(sp);
                else if (o is Texture2D) sprites.AddRange(AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>());
            }

            // Sadece sprite/texture seçildiyse güncelle: Hierarchy'ye geçince önceki seçim hatırlanır
            if (paths.Count > 0)
            {
                bool changed = !paths.SequenceEqual(_paths);
                _paths = paths;
                _sprites = sprites.Distinct().ToList();
                if (changed) { _previewIdx = 0; _px = null; _prevRects.Clear(); _excluded.Clear(); _rows.Clear(); }
            }

            GameObject go = Selection.activeGameObject;
            if (go != null && !EditorUtility.IsPersistent(go)) _target = go;
        }

        void ReloadSprites()
        {
            _sprites = _paths.SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>()).ToList();
        }

        // ------------------------------------------------------------------ Arayüz iskeleti
        void RebuildAll()
        {
            StopFrameTimer();

            _top.Clear();
            string[] names = { "Slicer", "Auto 9-Slice", "Sprite → UI", "Frame Anim" };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                _top.Add(Widgets.Chip(names[i], (int)_mode == i, () => { _mode = (Mode)idx; RebuildAll(); }));
            }
            _top.Add(new VisualElement().Grow());
            _info = new Label().TextStyle(11, Theme.Muted);
            _top.Add(_info);
            var diag = new Button(ShowDiagnostics) { text = "Tanı" };
            diag.style.marginLeft = 8;
            _top.Add(diag);
            UpdateInfo();

            _body.Clear();
            AddBanners();
            switch (_mode)
            {
                case Mode.Slice: _body.Add(SliceUI()); break;
                case Mode.NineSlice: _body.Add(NineSliceUI()); break;
                case Mode.ToUI: _body.Add(ToUIUI()); break;
                default: _body.Add(FrameUI()); break;
            }
        }

        void UpdateInfo()
        {
            string target = _target != null ? _target.name : "yok";
            _info.text = "Seçili: " + _paths.Count + " texture, " + _sprites.Count + " sprite   ·   Hedef panel: " + target;
        }

        static VisualElement Labeled(string label, VisualElement field)
        {
            var row = new VisualElement().Row();
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 2;
            var l = new Label(label).TextStyle(11.5f, Theme.Text);
            l.style.width = 150;
            row.Add(l);
            field.style.flexGrow = 1;
            row.Add(field);
            return row;
        }

        VisualElement NeedTexture()
        {
            return Widgets.Hint("Project penceresinde bir veya birden fazla PNG / texture (ya da sprite) seç. Seçim burada görünür.");
        }

        // ==================================================================== SLICER
        VisualElement SliceUI()
        {
            var root = new VisualElement();
            if (_paths.Count == 0) { root.Add(NeedTexture()); return root; }

            var split = new VisualElement().Row();
            var left = new VisualElement();
            left.style.width = 330;
            left.style.flexShrink = 0;
            left.style.marginRight = 16;

            left.Add(Widgets.Section("YÖNTEM"));
            var methods = new VisualElement().Row();
            methods.Add(Widgets.Chip("Otomatik (alfa)", _method == 0, () => { _method = 0; RebuildAll(); }));
            methods.Add(Widgets.Chip("Grid", _method == 1, () => { _method = 1; RebuildAll(); }));
            left.Add(methods);

            left.Add(Widgets.Hint(_method == 0
                ? "Birbirinden ayrı duran görselleri (şeffaf boşluklarla ayrılmış) bulur."
                : "Düzenli ızgara: hücre boyutuna göre keser."));

            if (_method == 0)
            {
                left.Add(Int("Alfa eşiği (0-254)", _alpha, v => _alpha = Mathf.Clamp(v, 0, 254)));
                left.Add(Int("Birleştirme mesafesi (px)", _merge, v => _merge = Mathf.Max(0, v)));
                left.Add(Int("Min boyut (px)", _minSize, v => _minSize = Mathf.Max(1, v)));
            }
            else
            {
                left.Add(Int("Hücre genişliği", _cellW, v => _cellW = Mathf.Max(1, v)));
                left.Add(Int("Hücre yüksekliği", _cellH, v => _cellH = Mathf.Max(1, v)));
                left.Add(Int("Boşluk X", _padX, v => _padX = Mathf.Max(0, v)));
                left.Add(Int("Boşluk Y", _padY, v => _padY = Mathf.Max(0, v)));
                left.Add(Int("Ofset X", _offX, v => _offX = Mathf.Max(0, v)));
                left.Add(Int("Ofset Y", _offY, v => _offY = Mathf.Max(0, v)));
                left.Add(Tg("Boş hücreleri atla", _skipEmpty, v => _skipEmpty = v));
                left.Add(Tg("Hücreyi alfaya göre kırp", _trim, v => _trim = v));
            }

            left.Add(Widgets.Section("ADLANDIRMA VE PIVOT"));
            var prefix = new TextField { value = _prefix };
            prefix.RegisterValueChangedCallback(e => _prefix = e.newValue);
            left.Add(Labeled("Ön ek (boş = dosya adı)", prefix));
            left.Add(Int("Hane sayısı", _digits, v => _digits = Mathf.Clamp(v, 1, 6)));
            var pivot = new DropdownField(new List<string>(PivotNames), _pivotIdx);
            pivot.RegisterValueChangedCallback(e => _pivotIdx = Mathf.Max(0, pivot.index));
            left.Add(Labeled("Pivot", pivot));

            left.Add(Widgets.Section("İMPORT"));
            left.Add(Tg("Mobil ayarlar (mip kapalı, Read/Write kapalı)", _mobile, v => _mobile = v));
            left.Add(Tg("Mevcut sprite adlarını koru (referanslar bozulmaz)", _keepNames, v => _keepNames = v));

            var buttons = new VisualElement().Row();
            buttons.style.marginTop = 10;
            var preview = new Button(() => { ComputePreview(); RebuildAll(); }) { text = "Önizle / Yenile" };
            preview.style.marginRight = 6;
            buttons.Add(preview);
            buttons.Add(Widgets.Primary("Dilimle ve Uygula", ApplySlice));
            left.Add(buttons);

            // sağ: önizleme
            var right = new VisualElement().Grow();
            if (_paths.Count > 1)
            {
                var files = new DropdownField(_paths.Select(x => Path.GetFileName(x)).ToList(), Mathf.Clamp(_previewIdx, 0, _paths.Count - 1));
                files.RegisterValueChangedCallback(e => { _previewIdx = Mathf.Max(0, files.index); _px = null; _prevRects.Clear(); _excluded.Clear(); RebuildAll(); });
                right.Add(Labeled("Önizleme dosyası", files));
            }
            right.Add(BuildSlicePreview());

            split.Add(left);
            split.Add(right);
            root.Add(split);
            return root;
        }

        VisualElement BuildSlicePreview()
        {
            var box = new VisualElement();
            if (_px == null || _prevRects.Count == 0)
            {
                box.Add(Widgets.Hint("Kesim önizlemesi için \"Önizle / Yenile\"ye bas. Yanlış kesilen bir alana tıklayarak onu hariç tutabilirsin."));
                return box;
            }

            string path = _paths[Mathf.Clamp(_previewIdx, 0, _paths.Count - 1)];
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            int kept = _prevRects.Count(r => !_excluded.Contains(r));
            var title = new Label(kept + " sprite  (" + _excluded.Count + " hariç)").TextStyle(11.5f, Theme.Accent, true);
            title.style.marginBottom = 4;
            box.Add(title);

            const float areaW = 520f, areaH = 420f;
            float s = Mathf.Min(Mathf.Min(areaW / _px.W, areaH / _px.H), 6f);

            var stage = new VisualElement().Bg(Theme.Stage).Radius(6).Center();
            stage.style.height = areaH + 12;
            stage.style.overflow = Overflow.Hidden;

            var host = new VisualElement().Size(_px.W * s, _px.H * s);
            var img = new Image { image = tex, scaleMode = ScaleMode.StretchToFill };
            img.style.position = Position.Absolute;
            img.style.left = 0; img.style.top = 0;
            img.style.width = Length.Percent(100); img.style.height = Length.Percent(100);
            host.Add(img);

            foreach (RectInt rc in _prevRects)
            {
                RectInt r = rc;
                bool ex = _excluded.Contains(r);
                var b = new VisualElement();
                b.style.position = Position.Absolute;
                b.style.left = r.x * s; b.style.top = (_px.H - r.yMax) * s;
                b.style.width = r.width * s; b.style.height = r.height * s;
                Color c = ex ? new Color(0.95f, 0.3f, 0.3f) : Theme.Accent;
                b.Border(1, c);
                b.style.backgroundColor = new Color(c.r, c.g, c.b, ex ? 0.25f : 0.07f);
                b.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (!_excluded.Remove(r)) _excluded.Add(r);
                    RebuildAll();
                });
                host.Add(b);
            }
            stage.Add(host);
            box.Add(stage);
            return box;
        }

        List<RectInt> ComputeRects(SpriteSlicing.Pixels px)
        {
            if (_method == 0) return SpriteSlicing.DetectIslands(px, _alpha, _merge, _minSize);
            return SpriteSlicing.Grid(px, new Vector2Int(_cellW, _cellH), new Vector2Int(_offX, _offY),
                new Vector2Int(_padX, _padY), _skipEmpty, _trim, _alpha);
        }

        void ComputePreview()
        {
            _prevRects.Clear();
            _excluded.Clear();
            string path = _paths[Mathf.Clamp(_previewIdx, 0, _paths.Count - 1)];
            _px = SpriteSlicing.Load(path);
            _pxPath = path;
            if (_px == null) { Report("Texture okunamadı: " + path); return; }
            _prevRects = ComputeRects(_px);
            if (_prevRects.Count == 0) Report("Hiç sprite bulunamadı. Alfa eşiğini/hücre boyutunu değiştirip tekrar dene.");
        }

        void ApplySlice()
        {
            if (!SpriteApi.Available) { Report(SpriteApi.MissingMessage, true); return; }

            int total = 0, done = 0;
            var notes = new List<string>();
            try
            {
                foreach (string path in _paths)
                {
                    string file = Path.GetFileName(path);
                    EditorUtility.DisplayProgressBar("UIAnimKit Slicer", file, done / (float)_paths.Count);
                    SpriteSlicing.Pixels px = (path == _pxPath && _px != null) ? _px : SpriteSlicing.Load(path);
                    done++;
                    if (px == null) { notes.Add(file + ": okunamadı"); continue; }

                    List<RectInt> rects = ComputeRects(px);
                    if (path == _pxPath) rects = rects.Where(r => !_excluded.Contains(r)).ToList();
                    if (rects.Count == 0) { notes.Add(file + ": kesilecek alan bulunamadı (alfa eşiği / hücre boyutu?)"); continue; }

                    var o = new SpriteSlicing.SliceOptions
                    {
                        Prefix = string.IsNullOrEmpty(_prefix) ? Path.GetFileNameWithoutExtension(path) : _prefix,
                        Digits = _digits,
                        Alignment = PivotAlign[Mathf.Clamp(_pivotIdx, 0, PivotAlign.Length - 1)],
                        Pivot = PivotVec[Mathf.Clamp(_pivotIdx, 0, PivotVec.Length - 1)],
                        Mobile = _mobile,
                        KeepNames = _keepNames
                    };
                    int made = SpriteSlicing.ApplySlices(path, rects, o);
                    if (made <= 0) { notes.Add(file + ": yazılamadı (Console'a bak)"); continue; }
                    total += made;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ReloadSprites();
            _rows.Clear();

            string msg = total + " sprite oluşturuldu (" + _paths.Count + " texture, yöntem: " + SpriteApi.Mode + ")";
            if (notes.Count > 0) msg += "\n" + string.Join("\n", notes);
            Report(msg, total == 0);
            RebuildAll();
        }

        // ------------------------------------------------------------------ Uyarılar / tanı
        void AddBanners()
        {
            // 1) Sprite verisine erişim yok
            if (!SpriteApi.Available && (_mode == Mode.Slice || _mode == Mode.NineSlice))
            {
                var box = new VisualElement().Bg(Theme.Card).Radius(6).Pad(8, 10);
                box.style.marginBottom = 8;
                var warn = new Label(SpriteApi.MissingMessage).TextStyle(11.5f, Theme.Amber, true);
                warn.style.whiteSpace = WhiteSpace.Normal;
                box.Add(warn);

                var row = new VisualElement().Row();
                row.style.marginTop = 6;
                var install = new Button(() =>
                {
                    SpriteApi.InstallPackage();
                    Report("2D Sprite paketi kuruluyor... Bitince Unity yeniden derler; sonra bu sekmeye dön.");
                }) { text = "2D Sprite Paketini Kur" };
                install.style.marginRight = 6;
                row.Add(install);
                row.Add(new Button(ShowDiagnostics) { text = "Tanı" });
                box.Add(row);
                _body.Add(box);
            }

            // 2) Seçili texture henüz Sprite değil: 9-Slice / Sprite → UI / Frame için çevir
            if (_paths.Count > 0 && _sprites.Count == 0 && _mode != Mode.Slice)
            {
                var box = new VisualElement().Bg(Theme.Card).Radius(6).Pad(8, 10);
                box.style.marginBottom = 8;
                var info = new Label("Seçili texture henüz bir Sprite değil (Texture Type: Default). Bu araçlar Sprite ister.")
                    .TextStyle(11.5f, Theme.Amber, true);
                info.style.whiteSpace = WhiteSpace.Normal;
                box.Add(info);
                var convert = new Button(ConvertToSprite) { text = "Sprite (Single) Yap" };
                convert.style.marginTop = 6;
                convert.style.alignSelf = Align.FlexStart;
                box.Add(convert);
                box.Add(Widgets.Hint("Sheet ise Slicer sekmesinden kes: Sprite Mode otomatik Multiple olur."));
                _body.Add(box);
            }
        }

        void ConvertToSprite()
        {
            int n = 0;
            foreach (string path in _paths)
            {
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Sprite;
                if (imp.spriteImportMode == SpriteImportMode.None) imp.spriteImportMode = SpriteImportMode.Single;
                if (_mobile) { imp.mipmapEnabled = false; imp.alphaIsTransparency = true; }
                imp.SaveAndReimport();
                n++;
            }
            AssetDatabase.Refresh();
            ReloadSprites();
            Report(n + " texture Sprite'a çevrildi, " + _sprites.Count + " sprite hazır.");
            RebuildAll();
        }

        void ShowDiagnostics()
        {
            string text = SpriteApi.Describe();
            text += "Seçili texture: " + _paths.Count + ", sprite: " + _sprites.Count + "\n";
            Debug.Log("[UIAnimKit] Sprite Tools tanı:\n" + text);
            EditorUtility.DisplayDialog("UIAnimKit Sprite Tools Tanı", text, "Tamam");
        }

        void Report(string msg, bool warn = false)
        {
            if (_resultLabel != null)
            {
                _resultLabel.text = msg;
                _resultLabel.style.color = warn ? Theme.Amber : Theme.Accent;
            }
            Host.SetStatus(msg.Split('\n')[0]);
            Debug.Log("[UIAnimKit] " + msg);
        }

        // ==================================================================== AUTO 9-SLICE
        VisualElement NineSliceUI()
        {
            var root = new VisualElement();
            if (_sprites.Count == 0) { root.Add(NeedTexture()); return root; }

            if (_rows.Count == 0) Estimate();

            var opts = new VisualElement().Row();
            opts.style.alignItems = Align.Center;
            opts.Add(Int("Renk toleransı", _tol, v => _tol = Mathf.Clamp(v, 0, 40)));
            opts.Children().First().style.width = 220;
            opts.Add(Tg("Simetrik (sol=sağ, alt=üst)", _sym, v => _sym = v));
            var re = new Button(() => { Estimate(); RebuildAll(); }) { text = "Yeniden Tahmin Et" };
            re.style.marginLeft = 10;
            opts.Add(re);
            root.Add(opts);
            root.Add(Widgets.Hint("Tahmin: birbirinin aynı olan orta sütun/satırlar gerilebilir bölgedir; bulunamazsa köşe yuvarlaklığı kullanılır. Değerleri elle düzeltebilirsin."));

            var split = new VisualElement().Row();
            split.style.marginTop = 6;

            // liste
            var list = new VisualElement().Grow();
            list.style.marginRight = 14;
            for (int i = 0; i < _rows.Count; i++) list.Add(BorderRowUI(i));
            split.Add(list);

            // önizleme
            var prev = new VisualElement();
            prev.style.width = 330;
            prev.style.flexShrink = 0;
            prev.Add(BuildBorderPreview());
            split.Add(prev);
            root.Add(split);

            var apply = Widgets.Primary("Border'ları Uygula", ApplyBorders);
            apply.style.marginTop = 10;
            apply.style.alignSelf = Align.FlexStart;
            root.Add(apply);
            return root;
        }

        void Estimate()
        {
            _rows.Clear();
            var cache = new Dictionary<string, SpriteSlicing.Pixels>();
            foreach (Sprite s in _sprites.Take(300))
            {
                string path = AssetDatabase.GetAssetPath(s);
                SpriteSlicing.Pixels px;
                if (!cache.TryGetValue(path, out px)) { px = SpriteSlicing.Load(path); cache[path] = px; }
                if (px == null) continue;

                var rect = new RectInt(Mathf.RoundToInt(s.rect.x), Mathf.RoundToInt(s.rect.y),
                                       Mathf.RoundToInt(s.rect.width), Mathf.RoundToInt(s.rect.height));
                _rows.Add(new BorderRow { Sprite = s, Path = path, Rect = rect, Border = SpriteSlicing.EstimateBorder(px, rect, _tol, _sym) });
            }
            _rowSel = 0;
        }

        VisualElement BorderRowUI(int i)
        {
            BorderRow r = _rows[i];
            var row = new VisualElement().Row().Bg(Theme.Card).Radius(6).Pad(5, 8).Border(1, i == _rowSel ? Theme.Accent : Color.clear);
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 3;

            var name = new Label(r.Sprite.name).TextStyle(11.5f, Theme.Text, true).Ellipsis();
            name.style.flexGrow = 1;
            name.style.flexShrink = 1;
            row.Add(name);

            Vector4 cur = r.Sprite.border;
            var existing = new Label(cur == Vector4.zero ? "mevcut: yok" : "mevcut: " + cur.x + "," + cur.y + "," + cur.z + "," + cur.w).TextStyle(10, Theme.Muted);
            existing.style.width = 110;
            existing.style.flexShrink = 0;
            row.Add(existing);

            row.Add(BorderField("L", (int)r.Border.x, v => { r.Border.x = v; RefreshPreview(); }));
            row.Add(BorderField("B", (int)r.Border.y, v => { r.Border.y = v; RefreshPreview(); }));
            row.Add(BorderField("R", (int)r.Border.z, v => { r.Border.z = v; RefreshPreview(); }));
            row.Add(BorderField("T", (int)r.Border.w, v => { r.Border.w = v; RefreshPreview(); }));

            row.RegisterCallback<PointerDownEvent>(e => { _rowSel = i; RebuildAll(); });
            return row;
        }

        static VisualElement BorderField(string label, int value, Action<int> onChange)
        {
            var f = new IntegerField(label) { value = value };
            f.labelElement.style.minWidth = 12;
            f.labelElement.style.width = 12;
            f.style.width = 62;
            f.style.marginLeft = 4;
            f.RegisterValueChangedCallback(e => onChange(Mathf.Max(0, e.newValue)));
            return f;
        }

        VisualElement _borderPreviewHost;

        VisualElement BuildBorderPreview()
        {
            _borderPreviewHost = new VisualElement();
            RefreshPreview();
            return _borderPreviewHost;
        }

        void RefreshPreview()
        {
            if (_borderPreviewHost == null) return;
            _borderPreviewHost.Clear();
            if (_rows.Count == 0) return;

            BorderRow r = _rows[Mathf.Clamp(_rowSel, 0, _rows.Count - 1)];
            const float areaW = 320f, areaH = 300f;
            float s = Mathf.Min(Mathf.Min(areaW / r.Rect.width, areaH / r.Rect.height), 8f);

            var stage = new VisualElement().Bg(Theme.Stage).Radius(6).Center();
            stage.style.height = areaH + 12;
            var host = new VisualElement().Size(r.Rect.width * s, r.Rect.height * s);
            var img = new Image { sprite = r.Sprite, scaleMode = ScaleMode.StretchToFill };
            img.style.position = Position.Absolute;
            img.style.left = 0; img.style.top = 0;
            img.style.width = Length.Percent(100); img.style.height = Length.Percent(100);
            host.Add(img);

            float w = r.Rect.width, h = r.Rect.height;
            host.Add(Guide(true, r.Border.x / w));          // sol
            host.Add(Guide(true, (w - r.Border.z) / w));    // sağ
            host.Add(Guide(false, r.Border.w / h));         // üst
            host.Add(Guide(false, (h - r.Border.y) / h));   // alt
            stage.Add(host);
            _borderPreviewHost.Add(stage);
            _borderPreviewHost.Add(new Label(r.Sprite.name + "   " + (int)w + "×" + (int)h).TextStyle(10.5f, Theme.Muted));
        }

        static VisualElement Guide(bool vertical, float fraction)
        {
            var g = new VisualElement().Bg(new Color(1f, 0.35f, 0.35f, 0.95f));
            g.style.position = Position.Absolute;
            if (vertical)
            {
                g.style.left = Length.Percent(fraction * 100f);
                g.style.top = 0; g.style.bottom = 0; g.style.width = 1;
            }
            else
            {
                g.style.top = Length.Percent(fraction * 100f);
                g.style.left = 0; g.style.right = 0; g.style.height = 1;
            }
            return g;
        }

        void ApplyBorders()
        {
            int count = 0;
            foreach (var group in _rows.GroupBy(r => r.Path))
            {
                var byName = new Dictionary<string, Vector4>();
                foreach (BorderRow r in group) byName[r.Sprite.name] = r.Border;
                Vector4? single = group.Count() == 1 ? (Vector4?)group.First().Border : null;
                if (SpriteSlicing.ApplyBorders(group.Key, byName, single)) count += byName.Count;
                else Report(SpriteApi.Available ? "Border yazılamadı: " + group.Key : SpriteApi.MissingMessage);
            }
            AssetDatabase.SaveAssets();
            ReloadSprites();
            Report(count + " sprite'a 9-slice border yazıldı");
            _rows.Clear();
            RebuildAll();
        }

        // ==================================================================== SPRITE -> UI
        VisualElement ToUIUI()
        {
            var root = new VisualElement();
            if (_sprites.Count == 0) { root.Add(NeedTexture()); return root; }

            root.Add(Widgets.Hint("Project'ten sprite'ları seç, sonra Hierarchy'de hedef paneli seç (ikisi de hatırlanır). Sprite'lar panelin içine Image olarak dizilir."));

            var layouts = new VisualElement().Row();
            string[] names = { "Üst üste (merkez)", "Yatay sıra", "Dikey sıra", "Grid" };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                layouts.Add(Widgets.Chip(names[i], _layout == i, () => { _layout = idx; RebuildAll(); }));
            }
            layouts.style.marginTop = 6;
            root.Add(layouts);

            var opts = new VisualElement();
            opts.style.width = 380;
            if (_layout == 3) opts.Add(Int("Sütun sayısı", _cols, v => _cols = Mathf.Max(1, v)));
            if (_layout != 0) opts.Add(Int("Boşluk (px)", _space, v => _space = Mathf.Max(0, v)));
            opts.Add(Int("Ölçek (%)", _scale, v => _scale = Mathf.Max(5, v)));
            opts.Add(Int("En büyük kenar sınırı (0 = yok)", _maxSize, v => _maxSize = Mathf.Max(0, v)));
            opts.Add(Tg("En-boy oranını koru", _preserve, v => _preserve = v));
            opts.Add(Tg("Buton olarak oluştur (Button + Button Feedback)", _asButton, v => _asButton = v));
            root.Add(opts);

            var list = new VisualElement().Row();
            list.style.flexWrap = Wrap.Wrap;
            list.style.marginTop = 8;
            foreach (Sprite s in _sprites.Take(60))
            {
                var chip = new VisualElement().Size(64, 64).Bg(Theme.Stage).Radius(6).Center();
                chip.style.marginRight = 6; chip.style.marginBottom = 6;
                chip.tooltip = s.name;
                chip.Add(new Image { sprite = s, scaleMode = ScaleMode.ScaleToFit });
                ((Image)chip.Children().First()).style.width = 56;
                ((Image)chip.Children().First()).style.height = 56;
                list.Add(chip);
            }
            root.Add(list);

            string target = _target != null ? _target.name : "yok (Hierarchy'den bir panel seç)";
            var tl = new Label("Hedef: " + target).TextStyle(12, _target != null ? Theme.Accent : Theme.Amber, true);
            tl.style.marginTop = 6;
            root.Add(tl);

            var go = Widgets.Primary("Hedef Panele UI Olarak Ekle", CreateUI);
            go.style.marginTop = 8;
            go.style.alignSelf = Align.FlexStart;
            root.Add(go);
            return root;
        }

        Vector2 FitSize(Sprite s)
        {
            Vector2 size = s.rect.size * (_scale / 100f);
            if (_maxSize > 0)
            {
                float m = Mathf.Max(size.x, size.y);
                if (m > _maxSize) size *= _maxSize / m;
            }
            return size;
        }

        void CreateUI()
        {
            if (_target == null || _target.GetComponent<RectTransform>() == null)
            {
                Report("Hedef bir UI objesi (RectTransform) olmalı. Hierarchy'den paneli seç.");
                return;
            }
            if (_sprites.Count == 0) return;

            List<Sprite> list = _sprites;
            var sizes = list.Select(FitSize).ToList();
            Vector2[] pos = Layout(sizes);

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("UIAnimKit Sprite → UI");
            int group = Undo.GetCurrentGroup();

            var created = new List<UnityEngine.Object>();
            for (int i = 0; i < list.Count; i++)
            {
                var go = new GameObject(list[i].name, typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(go, "Create " + list[i].name);
                var rt = (RectTransform)go.transform;
                rt.SetParent(_target.transform, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = sizes[i];
                rt.anchoredPosition = pos[i];

                var img = go.AddComponent<UnityEngine.UI.Image>();
                img.sprite = list[i];
                img.preserveAspect = _preserve;
                img.raycastTarget = _asButton;
                if (list[i].border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;

                if (_asButton)
                {
                    var btn = go.AddComponent<UnityEngine.UI.Button>();
                    btn.targetGraphic = img;
                    go.AddComponent<ButtonFeedback>();
                }
                created.Add(go);
            }

            Undo.CollapseUndoOperations(group);
            Selection.objects = created.ToArray();
            Report(list.Count + " Image oluşturuldu: " + _target.name + " (Ctrl+Z ile geri al)");
        }

        Vector2[] Layout(List<Vector2> sizes)
        {
            int n = sizes.Count;
            var pos = new Vector2[n];
            float sp = _space;

            if (_layout == 1)
            {
                float total = sizes.Sum(s => s.x) + sp * (n - 1);
                float x = -total * 0.5f;
                for (int i = 0; i < n; i++) { pos[i] = new Vector2(x + sizes[i].x * 0.5f, 0f); x += sizes[i].x + sp; }
            }
            else if (_layout == 2)
            {
                float total = sizes.Sum(s => s.y) + sp * (n - 1);
                float y = total * 0.5f;
                for (int i = 0; i < n; i++) { pos[i] = new Vector2(0f, y - sizes[i].y * 0.5f); y -= sizes[i].y + sp; }
            }
            else if (_layout == 3)
            {
                int cols = Mathf.Max(1, _cols);
                int rows = Mathf.CeilToInt(n / (float)cols);
                var colW = new float[cols];
                var rowH = new float[rows];
                for (int i = 0; i < n; i++)
                {
                    colW[i % cols] = Mathf.Max(colW[i % cols], sizes[i].x);
                    rowH[i / cols] = Mathf.Max(rowH[i / cols], sizes[i].y);
                }
                float totalW = colW.Sum() + sp * (cols - 1);
                float totalH = rowH.Sum() + sp * (rows - 1);
                for (int i = 0; i < n; i++)
                {
                    int c = i % cols, r = i / cols;
                    float x = -totalW * 0.5f + sp * c;
                    for (int k = 0; k < c; k++) x += colW[k];
                    float y = totalH * 0.5f - sp * r;
                    for (int k = 0; k < r; k++) y -= rowH[k];
                    pos[i] = new Vector2(x + colW[c] * 0.5f, y - rowH[r] * 0.5f);
                }
            }
            return pos;   // 0: hepsi merkezde
        }

        // ==================================================================== FRAME ANIM
        List<Sprite> Frames()
        {
            var list = new List<Sprite>(_sprites);
            list.Sort((a, b) => SpriteSlicing.NaturalCompare(a.name, b.name));
            return list;
        }

        VisualElement FrameUI()
        {
            var root = new VisualElement();
            List<Sprite> frames = Frames();
            if (frames.Count == 0) { root.Add(NeedTexture()); return root; }

            root.Add(Widgets.Hint("Seçili sprite'lar doğal sırayla (Frame_2 < Frame_10) kare olarak kullanılır."));

            var split = new VisualElement().Row();
            split.style.marginTop = 6;

            var left = new VisualElement();
            left.style.width = 360;
            left.style.marginRight = 16;
            left.Add(Int("FPS", _fps, v => { _fps = Mathf.Clamp(v, 1, 60); RebuildAll(); }));
            var loop = new DropdownField(new List<string> { "Once", "Loop", "PingPong" }, _loopIdx);
            loop.RegisterValueChangedCallback(e => _loopIdx = Mathf.Max(0, loop.index));
            left.Add(Labeled("Döngü", loop));
            left.Add(Tg("Her karede Native Size", _native, v => _native = v));

            string target = _target != null ? _target.name : "yok (Hierarchy'den seç)";
            var tl = new Label("Hedef: " + target).TextStyle(12, _target != null ? Theme.Accent : Theme.Amber, true);
            tl.style.marginTop = 8;
            left.Add(tl);

            var b1 = Widgets.Primary("Yeni Image Oluştur (hedefin altında)", () => CreateFrameObject(frames));
            b1.style.marginTop = 8;
            b1.style.alignSelf = Align.FlexStart;
            left.Add(b1);
            var b2 = new Button(() => AddFrameToTarget(frames)) { text = "Seçili Objeye UIFrameAnim Ekle" };
            b2.style.marginTop = 6;
            b2.style.alignSelf = Align.FlexStart;
            left.Add(b2);
            split.Add(left);

            // önizleme
            var right = new VisualElement();
            var stage = new VisualElement().Size(200, 200).Bg(Theme.Stage).Radius(8).Center();
            var img = new Image { sprite = frames[0], scaleMode = ScaleMode.ScaleToFit };
            img.style.width = 180; img.style.height = 180;
            stage.Add(img);
            right.Add(stage);
            right.Add(new Label(frames.Count + " kare · " + _fps + " fps").TextStyle(11, Theme.Muted));
            split.Add(right);
            root.Add(split);

            StartFramePreview(img, frames);
            return root;
        }

        void StartFramePreview(Image img, List<Sprite> frames)
        {
            StopFrameTimer();
            if (frames.Count < 2) return;
            int idx = 0, dir = 1;
            long ms = (long)(1000f / Mathf.Max(1, _fps));
            _frameTimer = img.schedule.Execute(() =>
            {
                if (_loopIdx == 2)
                {
                    if (idx + dir >= frames.Count || idx + dir < 0) dir = -dir;
                    idx += dir;
                }
                else idx = (idx + 1) % frames.Count;
                img.sprite = frames[idx];
            }).Every(ms);
        }

        void StopFrameTimer()
        {
            if (_frameTimer != null) _frameTimer.Pause();
            _frameTimer = null;
        }

        void ConfigureFrameComponent(UIFrameAnim comp, List<Sprite> frames)
        {
            var so = new SerializedObject(comp);
            SerializedProperty fp = so.FindProperty("_frames");
            fp.arraySize = frames.Count;
            for (int i = 0; i < frames.Count; i++) fp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            so.FindProperty("_fps").floatValue = _fps;
            so.FindProperty("_loop").enumValueIndex = _loopIdx;
            so.FindProperty("_setNativeSize").boolValue = _native;
            so.ApplyModifiedProperties();
        }

        void CreateFrameObject(List<Sprite> frames)
        {
            if (_target == null || _target.GetComponent<RectTransform>() == null)
            {
                Report("Hedef bir UI objesi (RectTransform) olmalı. Hierarchy'den paneli seç.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();

            var go = new GameObject("FrameAnim_" + frames[0].name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create Frame Anim");
            var rt = (RectTransform)go.transform;
            rt.SetParent(_target.transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = frames[0].rect.size;
            rt.anchoredPosition = Vector2.zero;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = frames[0];
            img.preserveAspect = true;
            img.raycastTarget = false;

            var comp = go.AddComponent<UIFrameAnim>();
            ConfigureFrameComponent(comp, frames);

            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = go;
            Report("Frame animasyonu oluşturuldu: " + go.name + " (" + frames.Count + " kare)");
        }

        void AddFrameToTarget(List<Sprite> frames)
        {
            if (_target == null) { Report("Önce Hierarchy'den bir obje seç."); return; }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();

            bool hasRenderer = _target.GetComponent<UnityEngine.UI.Image>() != null || _target.GetComponent<SpriteRenderer>() != null;
            if (!hasRenderer && _target.GetComponent<RectTransform>() != null)
            {
                var img = Undo.AddComponent<UnityEngine.UI.Image>(_target);
                img.sprite = frames[0];
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            var comp = _target.GetComponent<UIFrameAnim>();
            if (comp == null) comp = Undo.AddComponent<UIFrameAnim>(_target);
            ConfigureFrameComponent(comp, frames);

            Undo.CollapseUndoOperations(group);
            Report("UIFrameAnim eklendi: " + _target.name + " (" + frames.Count + " kare)");
        }

        // ==================================================================== küçük alan yardımcıları
        static VisualElement Int(string label, int value, Action<int> onChange)
        {
            var f = new IntegerField { value = value };
            f.RegisterValueChangedCallback(e => onChange(e.newValue));
            return Labeled(label, f);
        }

        static VisualElement Tg(string label, bool value, Action<bool> onChange)
        {
            var t = new Toggle(label) { value = value };
            t.RegisterValueChangedCallback(e => onChange(e.newValue));
            return t;
        }
    }
}
