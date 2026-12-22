#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AracPark
{
    /// <summary>
    /// Araç Park Level Editor (mockup düzeni).
    /// - Orta viewport: editörün kendi gizli önizleme dünyası, tepeden 3D render (açık sahneye dokunmaz).
    /// - Sol: Prefab klasöründen otomatik liste. Kategori: LevelTag > Layer > Klasör (Settings'ten seçilir).
    /// - Viewport içi kendi gizmo'su: Taşı (X/Z/serbest), Döndür (çember, Shift=15°), Ölçek (X/Z/eşit).
    /// - Sağ: Level ayarları + seçili obje ayarları. Kayıt: JSON.
    /// Menü: Araç Park > Level Editor
    /// </summary>
    public class LevelEditorWindow : EditorWindow
    {
        // ------------------------------------------------------------------ tema
        static readonly Color CWindow   = Hex("0E131B");
        static readonly Color CPanel    = Hex("161E29");
        static readonly Color CBar      = Hex("121922");
        static readonly Color CCard     = Hex("222C3A");
        static readonly Color CCardHov  = Hex("2C3848");
        static readonly Color CInput    = Hex("0F151E");
        static readonly Color CSection  = Hex("1C2532");
        static readonly Color CAccent   = Hex("2F7BF6");
        static readonly Color CGreen    = Hex("22C55E");
        static readonly Color CGreenBg  = Hex("17532F");
        static readonly Color CYellow   = Hex("E7B93C");
        static readonly Color CYellowBg = Hex("BC9530");
        static readonly Color CRed      = Hex("D0453E");
        static readonly Color CText     = Hex("E9EDF4");
        static readonly Color CDim      = Hex("8D97A8");
        static readonly Color CLine     = Hex("283241");
        static readonly Color CAxisX    = Hex("EF4444");
        static readonly Color CAxisZ    = Hex("3B82F6");
        static readonly Color CHot      = Hex("FFD84D");
        static readonly Color Clear     = new Color(0, 0, 0, 0);

        enum ETool { Select, Move, Rotate, Scale, Delete }
        enum ECatMode { Auto, Layer, Folder }

        const string DragKey = "AracPark.PrefabGuid";
        const string FolderPrefKey = "AracPark.LE.PrefabFolder";
        const string GameSceneKey = "AracPark.LE.GameScene";
        const float TopH = 64f, LeftW = 292f, RightW = 420f, ToolH = 56f, BotH = 54f, BaseOrtho = 12f, Rad = 8f;
        const float GL = 78f, GR = 66f, GBox = 8f; // gizmo ölçüleri (piksel)

        static readonly string[] TrafficOpts = { "Slow", "Normal", "Fast" };
        static readonly string[] CatModeOpts = { "Otomatik (LevelTag → Layer → Klasör)", "Sadece Layer", "Sadece Klasör" };
        static readonly string[] SuggestedLayers = { "Vehicle", "Road", "Environment", "Parking", "Decor", "Sign", "Obstacles" };

        // ------------------------------------------------------------------ kalıcı durum
        [SerializeField] int topTab = 1;
        [SerializeField] int leftTab;
        [SerializeField] int rightTab;
        [SerializeField] ETool tool = ETool.Select;
        [SerializeField] ECatMode catMode = ECatMode.Auto;
        [SerializeField] string search = "";
        [SerializeField] Vector2 camPos;
        [SerializeField] float orthoSize = BaseOrtho;
        [SerializeField] bool showGround = true;
        [SerializeField] bool showOverlays = true;
        [SerializeField] bool showFront = true;
        [SerializeField] bool _arrAxisX = true;   // dizi kopyala ekseni (X/Z)
        [SerializeField] int _arrCount = 3;        // kopya sayısı
        [SerializeField] float _arrSpacing = 2f;   // kopyalar arası mesafe (merkez-merkez)
        [SerializeField] string currentPath = "";
        string _renamePath; string _renameBuf = "";
        [SerializeField] Color groundColor = new Color(0.17f, 0.18f, 0.21f);
        [SerializeField] Color backgroundColor = new Color(0.04f, 0.06f, 0.09f);

        [SerializeField] int levelNumber = 1;
        [SerializeField] string levelName = "Level 1";
        [SerializeField] string description = "";
        [SerializeField] bool timeLimitOn = true;
        [SerializeField] float timeLimit = 150f;
        [SerializeField] int movingVehicles;
        [SerializeField] int trafficSpeed = 1;
        [SerializeField] bool showParkingTask;
        [SerializeField] int parkingTask;
        [SerializeField] bool fuelEnabled = true;
        [SerializeField] float fuelDurationMinutes = 4f;
        [SerializeField] float refuelDurationSeconds = 12f;
        [SerializeField] float fuelWarningSeconds = 30f;
        [SerializeField] Vector3 fuelStationPosition;
        [SerializeField] float fuelStationRadius = 4f;
        [SerializeField] float threeStarMaxTime = 25f;
        [SerializeField] float twoStarMaxTime = 50f;
        [SerializeField] int threeStarMaxCollisions;
        [SerializeField] int twoStarMaxCollisions = 2;
        [SerializeField] List<DailyChallengeData> dailyChallenges = new List<DailyChallengeData>();
        // ---- Traffic Route editing ----
        [SerializeField] int _activeRouteIdx = -1;
        bool _placingWaypoint;
        int _dragWPRouteIdx = -1;
        // ---- Roam Area editing ----
        [SerializeField] int _activeRoamIdx = -1;
        int _dragWPIndex = -1;

        [SerializeField] int width = 20;
        [SerializeField] int height = 14;

        // ------------------------------------------------------------------ çalışma zamanı
        class PRef { public string guid, name, path, category; }
        readonly SortedDictionary<string, List<PRef>> _cats = new SortedDictionary<string, List<PRef>>();
        readonly Dictionary<string, PRef> _byGuid = new Dictionary<string, PRef>();
        readonly Dictionary<string, bool> _catOpen = new Dictionary<string, bool>();
        readonly bool[] _secOpen = { true, true, true, true, false, true, true, true };
        string _lastFolder = "\0";
        ECatMode _lastMode;
        bool _catalogLoaded;

        PreviewRenderUtility _pru;
        PreviewRenderUtility _thumbPru;
        readonly System.Collections.Generic.Dictionary<GameObject, Texture2D> _thumbs = new System.Collections.Generic.Dictionary<GameObject, Texture2D>();
        Camera _hcam;
        GameObject _root, _ground;
        Material _groundMat;
        Transform _sel;
        readonly List<Transform> _selection = new List<Transform>();
        readonly List<Vector3> _selStart = new List<Vector3>();
        bool _marquee, _marqueeAdd;
        Vector2 _marqueeStart, _marqueeCur;
        Vector3 _dragStartWorld;
        bool _ready;

        Rect _view;
        bool _panning, _bodyDrag, _gDrag;
        int _gAxis, _gHover, _undoGroup;
        Vector2 _gStartMouse, _pressPos, _lscroll, _rscroll, _levelsScroll;
        Vector3 _gStartPos, _gStartScale, _gStartSize, _dragOffset;
        Quaternion _gStartRot;
        float _gStartAngle, _gStartPointRotation;
        int _scrubId; float _scrubVal;   // orta-tus surukle-scrub durumu
        string _pressGuid;
        bool _needRepaint;

        /// <summary>Dosya adlarini dogal sirada karsilastirir: "Level 2" &lt; "Level 10".</summary>
        static int NaturalFileCompare(string a, string b)
        {
            string x = Path.GetFileNameWithoutExtension(a) ?? string.Empty;
            string y = Path.GetFileNameWithoutExtension(b) ?? string.Empty;
            int i = 0, j = 0;
            while (i < x.Length && j < y.Length)
            {
                if (char.IsDigit(x[i]) && char.IsDigit(y[j]))
                {
                    int si = i, sj = j;
                    while (i < x.Length && char.IsDigit(x[i])) i++;
                    while (j < y.Length && char.IsDigit(y[j])) j++;
                    string nx = x.Substring(si, i - si).TrimStart('0');
                    string ny = y.Substring(sj, j - sj).TrimStart('0');
                    if (nx.Length != ny.Length) return nx.Length - ny.Length;   // daha uzun sayi daha buyuk
                    int cmpNum = string.CompareOrdinal(nx, ny);
                    if (cmpNum != 0) return cmpNum;
                }
                else
                {
                    int cmp = char.ToLowerInvariant(x[i]).CompareTo(char.ToLowerInvariant(y[j]));
                    if (cmp != 0) return cmp;
                    i++; j++;
                }
            }
            int rest = (x.Length - i) - (y.Length - j);
            if (rest != 0) return rest;
            return string.CompareOrdinal(x, y);
        }

        static string AutosavePath => Path.Combine(Directory.GetCurrentDirectory(), "Library", "AracPark_LevelEditor_Autosave.json");
        static string LevelsDir => Path.Combine(Application.dataPath, "_Project/Levels");
        static string PrefabFolder
        {
            get => EditorPrefs.GetString(FolderPrefKey, "");
            set => EditorPrefs.SetString(FolderPrefKey, value);
        }

        [MenuItem("Araç Park/Level Editor")]
        public static void Open()
        {
            var w = GetWindow<LevelEditorWindow>();
            w.titleContent = new GUIContent("Level Editor");
            w.minSize = new Vector2(1140, 660);
        }

        // =====================================================================
        // YAŞAM DÖNGÜSÜ
        // =====================================================================
        void OnEnable()
        {
            wantsMouseMove = true;
            Undo.undoRedoEvent += OnUndoRedo;
            AssetPreview.SetPreviewTextureCacheSize(400);
            Undo.undoRedoPerformed += Repaint;
            UnlockSceneViewsOnce();
            InitPreview();
            if (File.Exists(AutosavePath))
            {
                try { ApplyData(JsonUtility.FromJson<LevelData>(File.ReadAllText(AutosavePath)), false); }
                catch (System.Exception ex) { Debug.LogWarning("Level Editor: otomatik kayıt okunamadı: " + ex.Message); }
            }
        }

        void OnUndoRedo(in UndoRedoInfo info)
        {
            Repaint();
        }

        void OnDisable()
        {
            Undo.undoRedoEvent -= OnUndoRedo;
            Undo.undoRedoPerformed -= Repaint;
            if (_ready)
            {
                try { File.WriteAllText(AutosavePath, JsonUtility.ToJson(BuildData(), true)); } catch { }
            }
            Cleanup();
        }

        void OnProjectChange() { _lastFolder = "\0"; _catalogLoaded = false; Repaint(); }

        static void UnlockSceneViewsOnce()
        {
            const string key = "AracPark.LE.SceneViewUnlocked";
            if (EditorPrefs.GetBool(key, false)) return;
            EditorPrefs.SetBool(key, true);
            foreach (var o in SceneView.sceneViews)
            {
                if (!(o is SceneView sv)) continue;
                sv.isRotationLocked = false; sv.showGrid = true; sv.orthographic = false; sv.Repaint();
            }
        }

        void InitPreview()
        {
            if (_ready) return;
            _pru = new PreviewRenderUtility();
            var c = _pru.camera;
            c.orthographic = true;
            c.nearClipPlane = 0.1f;
            c.farClipPlane = 1000f;
            c.clearFlags = CameraClearFlags.SolidColor;

            _pru.lights[0].intensity = 1.15f;
            _pru.lights[0].transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            _pru.lights[1].intensity = 0.5f;
            _pru.lights[1].transform.rotation = Quaternion.Euler(65f, 150f, 0f);
            _pru.ambientColor = new Color(0.45f, 0.47f, 0.5f);

            _ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _ground.name = "LE_Ground";
            DestroyImmediate(_ground.GetComponent<Collider>());
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            _groundMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            _ground.GetComponent<Renderer>().sharedMaterial = _groundMat;
            _pru.AddSingleGO(_ground);

            _root = new GameObject("LevelRoot");
            _pru.AddSingleGO(_root);

            var hc = new GameObject("LE_HandlesCam") { hideFlags = HideFlags.HideAndDontSave };
            _hcam = hc.AddComponent<Camera>();
            _hcam.enabled = false;
            _hcam.orthographic = true;
            _hcam.nearClipPlane = 0.1f;
            _hcam.farClipPlane = 1000f;

            _ready = true;
        }

        // Prefab için 3/4 PERSPEKTİF önizleme üretir ve cache'ler (Unity'nin sabit açılı preview'ı yerine).
        Texture2D Preview(GameObject prefab)
        {
            if (prefab == null) return null;
            if (_thumbs.TryGetValue(prefab, out var cached) && cached != null) return cached;
            // Sadece Repaint'te render et (Layout'ta değil); hazır değilse eldekini dön
            if (!_ready || Event.current == null || Event.current.type != EventType.Repaint) return cached;

            if (_thumbPru == null)
            {
                _thumbPru = new PreviewRenderUtility();
                _thumbPru.lights[0].intensity = 1.25f;
                _thumbPru.lights[0].transform.rotation = Quaternion.Euler(32f, 135f, 0f);
                _thumbPru.lights[1].intensity = 0.55f;
                _thumbPru.lights[1].transform.rotation = Quaternion.Euler(18f, -35f, 0f);
                _thumbPru.ambientColor = new Color(0.42f, 0.44f, 0.48f);
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (inst == null) inst = Object.Instantiate(prefab);
            inst.hideFlags = HideFlags.HideAndDontSave;

            Bounds b = new Bounds(inst.transform.position, Vector3.one);
            bool has = false;
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            float radius = has ? Mathf.Max(0.1f, b.extents.magnitude) : 1f;
            Vector3 center = has ? b.center : inst.transform.position;

            _thumbPru.AddSingleGO(inst);

            var cam = _thumbPru.camera;
            cam.orthographic = false;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 1000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.20f, 0.26f, 1f);

            Vector3 dir = Quaternion.Euler(22f, 135f, 0f) * Vector3.back;   // 3/4 perspektif: biraz yukarıdan, yandan
            float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.25f;
            cam.transform.position = center + dir * dist;
            cam.transform.LookAt(center);

            Texture2D tex = cached; // destroyed ise aşağıda yeniden oluşturulur, değilse içine okunur
            bool renderFailed = false;
            RenderTexture prevActive = RenderTexture.active;
            try
            {
                _thumbPru.BeginPreview(new Rect(0, 0, 128, 128), GUIStyle.none);
                cam.aspect = 1f;
                _thumbPru.Render(true);
                var rt = _thumbPru.EndPreview() as RenderTexture;
                if (rt != null)
                {
                    int w = rt.width, h = rt.height;   // DPI'ye göre 128'den büyük olabilir -> TAMAMINI oku
                    RenderTexture.active = rt;
                    if (tex == null || tex.width != w || tex.height != h)
                    {
                        if (tex != null) Object.DestroyImmediate(tex);
                        tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                    }
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);  // GPU -> CPU: içerik kalıcı
                    tex.Apply(false);
                }
                else renderFailed = true;
            }
            catch { renderFailed = true; }
            finally { RenderTexture.active = prevActive; }

            Object.DestroyImmediate(inst);
            if (renderFailed)
            {
                // BeginPreview/Render hatası PreviewRenderUtility'yi bozuk durumda bırakabilir.
                // Utility'yi sıfırla ve Unity'nin asset preview'ına düş; kartlar boş kalmasın.
                try { _thumbPru?.Cleanup(); } catch { }
                _thumbPru = null;
                var fallback = AssetPreview.GetAssetPreview(prefab) ?? AssetPreview.GetMiniThumbnail(prefab);
                _needRepaint = true;
                return fallback != null ? fallback : cached;
            }
            if (tex != null) _thumbs[prefab] = tex;
            if (tex != null) return tex;

            var assetPreview = AssetPreview.GetAssetPreview(prefab) ?? AssetPreview.GetMiniThumbnail(prefab);
            _needRepaint = true;
            return assetPreview;
        }

        void Cleanup()
        {
            _ready = false;
            if (_pru != null) { _pru.Cleanup(); _pru = null; }
            if (_thumbPru != null) { _thumbPru.Cleanup(); _thumbPru = null; }
            foreach (var t in _thumbs.Values) if (t != null) DestroyImmediate(t);
            _thumbs.Clear();
            if (_hcam != null) DestroyImmediate(_hcam.gameObject);
            if (_groundMat != null) DestroyImmediate(_groundMat);
            _hcam = null; _root = null; _ground = null; _sel = null;
        }

        // =====================================================================
        // OnGUI
        // =====================================================================
        void OnGUI()
        {
            if (!_ready) InitPreview();
            _needRepaint = Event.current.type == EventType.MouseMove;
            SyncFolder();

            float W = position.width, H = position.height;
            EditorGUI.DrawRect(new Rect(0, 0, W, H), CWindow);

            if (topTab == 1)
            {
                HandleShortcuts();
                DrawCenter(new Rect(LeftW, TopH, W - LeftW - RightW, H - TopH));
                DrawLeft(new Rect(0, TopH, LeftW, H - TopH));
                DrawRight(new Rect(W - RightW, TopH, RightW, H - TopH));
            }
            else if (topTab == 0) DrawLevelsTab(new Rect(0, TopH, W, H - TopH));
            else DrawSettingsTab(new Rect(0, TopH, W, H - TopH));

            DrawTopBar(new Rect(0, 0, W, TopH));
            if (topTab == 1) DrawViewportLevelName(_view);

            if (_needRepaint || AssetPreview.IsLoadingAssetPreviews()) Repaint();
        }

        // =====================================================================
        // ÜST BAR
        // =====================================================================
        void DrawTopBar(Rect r)
        {
            EditorGUI.DrawRect(r, CBar);
            EditorGUI.DrawRect(new Rect(r.x, r.yMax - 1, r.width, 1), CLine);

            Rect logo = new Rect(r.x + 18, r.y + 13, 38, 38);
            RRect(logo, new Color(CAccent.r, CAccent.g, CAccent.b, 0.16f), 10);
            Icon(Inset(logo, 6), "car", CAccent);
            GUI.Label(new Rect(logo.xMax + 12, r.y + 12, 170, 22), "Car Parking", Txt(16, true, CText));
            GUI.Label(new Rect(logo.xMax + 12, r.y + 33, 170, 20), "Level Editor", Txt(13, false, CDim));

            float x = 252, y = r.y + 12, h = 40;
            if (Button(new Rect(x, y, 120, h), "Levels", "levels", topTab == 0 ? CAccent : Clear, topTab == 0 ? Color.white : CDim, 14, topTab == 0)) topTab = 0;
            x += 126;
            if (Button(new Rect(x, y, 120, h), "Editor", "edit", topTab == 1 ? CAccent : Clear, topTab == 1 ? Color.white : CDim, 14, topTab == 1)) topTab = 1;
            x += 126;
            if (Button(new Rect(x, y, 128, h), "Settings", "settings", topTab == 2 ? CAccent : Clear, topTab == 2 ? Color.white : CDim, 14, topTab == 2)) topTab = 2;

            float rx = r.xMax - 16;
            Rect save = new Rect(rx - 156, y, 156, h); rx = save.x - 10;
            Rect play = new Rect(rx - 140, y, 140, h); rx = play.x - 14;
            Rect redo = new Rect(rx - 44, y, 44, h); rx = redo.x - 8;
            Rect undo = new Rect(rx - 44, y, 44, h);

            if (Button(undo, "", "undo", CCard, CText, 14, false, "Geri al (Ctrl+Z)")) Undo.PerformUndo();
            if (Button(redo, "", "redo", CCard, CText, 14, false, "Yinele (Ctrl+Y)")) Undo.PerformRedo();
            if (Button(play, EditorApplication.isPlaying ? "Stop" : "Play Test", "play", CCard, CText, 14, true)) PlayTest();
            if (Button(save, "Save Level", "save", CAccent, Color.white, 14, true)) SaveLevel(false);
        }

        // =====================================================================
        // SOL PANEL
        // =====================================================================
        void DrawLeft(Rect r)
        {
            EditorGUI.DrawRect(r, CPanel);
            EditorGUI.DrawRect(new Rect(r.xMax - 1, r.y, 1, r.height), CLine);
            Rect inner = Inset(r, 14);
            leftTab = Segmented(new Rect(inner.x, inner.y, inner.width, 42), leftTab, new[] { "Prefabs", "Hierarchy" });

            Rect content = new Rect(inner.x, inner.y + 54, inner.width, inner.height - 54);
            GUILayout.BeginArea(content);
            if (leftTab == 0) DrawPrefabList(content.width); else DrawHierarchyList();
            GUILayout.EndArea();
        }

        void DrawPrefabList(float areaW)
        {
            search = SearchBox(GUILayoutUtility.GetRect(10, 40, GUILayout.ExpandWidth(true)), search, "Search prefabs...");
            GUILayout.Space(12);

            if (string.IsNullOrEmpty(ValidFolder()))
            {
                GUILayout.Label("Prefab klasörü seçilmedi.", Txt(12, false, CDim));
                GUILayout.Space(8);
                if (LButton("Settings'te klasör seç", "settings", CAccent, Color.white, 38)) topTab = 2;
                return;
            }

            if (_cats.Count == 0)
            {
                GUILayout.Label("Bu klasörde prefab bulunamadı.", Txt(12, false, CDim));
                GUILayout.Space(6);
                if (LButton("Prefab listesini yenile", "refresh", CCard, CText, 34))
                    RefreshPrefabCatalog();
                return;
            }

            float cardW = Mathf.Floor((areaW - 14 - 16) / 3f);
            _lscroll = GUILayout.BeginScrollView(_lscroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            string q = search.ToLower();
            bool anyVisible = false;
            foreach (var kv in _cats)
            {
                var list = kv.Value.FindAll(p => q.Length == 0 || p.name.ToLower().Contains(q));
                if (list.Count == 0) continue;
                anyVisible = true;
                if (!_catOpen.ContainsKey(kv.Key)) _catOpen[kv.Key] = true;
                bool open = _catOpen[kv.Key];

                Rect h = GUILayoutUtility.GetRect(10, 40, GUILayout.ExpandWidth(true));
                if (h.Contains(Event.current.mousePosition)) RRect(h, CCard, Rad);
                Icon(new Rect(h.x + 6, h.y + 12, 16, 16), open ? "chevdown" : "chevright", CDim);
                Icon(new Rect(h.x + 28, h.y + 9, 24, 22), "folder", CatColor(kv.Key));
                GUI.Label(new Rect(h.x + 60, h.y, h.width - 90, h.height), kv.Key + "  (" + list.Count + ")", Txt(14, true, CText));
                Icon(new Rect(h.xMax - 26, h.y + 12, 16, 16), open ? "chevup" : "chevdown", CDim);
                if (GUI.Button(h, GUIContent.none, GUIStyle.none)) _catOpen[kv.Key] = !open;

                if (open)
                {
                    GUILayout.Space(6);
                    for (int i = 0; i < list.Count; i += 3)
                    {
                        GUILayout.BeginHorizontal();
                        for (int c = 0; c < 3; c++)
                        {
                            if (i + c < list.Count) DrawCard(list[i + c], cardW);
                            else GUILayout.Space(cardW);
                            if (c < 2) GUILayout.Space(8);
                        }
                        GUILayout.EndHorizontal();
                        GUILayout.Space(8);
                    }
                }
                GUILayout.Space(4);
                EditorGUI.DrawRect(GUILayoutUtility.GetRect(10, 1, GUILayout.ExpandWidth(true)), CLine);
                GUILayout.Space(4);
            }
            if (!anyVisible)
                GUILayout.Label("Aramayla eşleşen prefab yok.", Txt(12, false, CDim));
            GUILayout.EndScrollView();
        }

        void DrawCard(PRef p, float w)
        {
            Rect r = GUILayoutUtility.GetRect(w, w + 20, GUILayout.Width(w), GUILayout.Height(w + 20));
            Event e = Event.current;
            bool hover = r.Contains(e.mousePosition);

            RRect(r, hover ? CCardHov : CCard, 10);
            if (hover) RFrame(r, new Color(CAccent.r, CAccent.g, CAccent.b, 0.7f), 10, 1.5f);
            Rect ic = new Rect(r.x + 8, r.y + 6, r.width - 16, r.width - 16);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.path);
            var tex = prefab != null ? Preview(prefab) : null;
            if (tex != null) GUI.DrawTexture(ic, tex, ScaleMode.ScaleToFit);
            else { RRect(Inset(ic, 6), Hex("2E3846"), 6); _needRepaint = true; }
            var ls = Txt(11, false, CText); ls.alignment = TextAnchor.MiddleCenter; ls.clipping = TextClipping.Clip;
            GUI.Label(new Rect(r.x + 3, r.yMax - 22, r.width - 6, 18), p.name, ls);

            if (e.type == EventType.MouseDown && e.button == 0 && hover)
            {
                if (e.clickCount == 2) { Place(p.guid, new Vector3(camPos.x, 0, camPos.y)); _pressGuid = null; }
                else { _pressGuid = p.guid; _pressPos = e.mousePosition; }
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && _pressGuid == p.guid && (e.mousePosition - _pressPos).magnitude > 4f)
            {
                DragAndDrop.PrepareStartDrag();
                DragAndDrop.SetGenericData(DragKey, p.guid);
                DragAndDrop.objectReferences = new Object[0];
                DragAndDrop.StartDrag(p.name);
                _pressGuid = null;
                e.Use();
            }
            else if (e.type == EventType.MouseUp && _pressGuid == p.guid) { _pressGuid = null; e.Use(); }
        }

        void DrawHierarchyList()
        {
            if (_root == null || _root.transform.childCount == 0)
            {
                GUILayout.Label("Level boş. Prefabs sekmesinden viewport'a sürükle.", Txt(12, false, CDim));
                return;
            }
            _lscroll = GUILayout.BeginScrollView(_lscroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            foreach (Transform c in _root.transform)
            {
                bool sel = _selection.Contains(c);
                var lp = c.GetComponent<LevelPoint>();
                var li = c.GetComponent<LevelItem>();
                Rect row = GUILayoutUtility.GetRect(10, 36, GUILayout.ExpandWidth(true));
                bool hov = row.Contains(Event.current.mousePosition);
                RRect(row, sel ? CAccent : (hov ? CCard : Clear), Rad);

                if (lp != null) Icon(new Rect(row.x + 10, row.y + 9, 18, 18), lp.type == LevelPoint.PointType.Start ? "flag" : "checker", lp.type == LevelPoint.PointType.Start ? CGreen : CYellow);
                else Icon(new Rect(row.x + 10, row.y + 9, 18, 18), "cube", sel ? Color.white : CDim);
                GUI.Label(new Rect(row.x + 36, row.y, row.width - 130, row.height), c.name, Txt(13, sel, sel ? Color.white : CText));

                string cat = lp != null ? "Point" : (li != null ? li.category : "");
                if (!string.IsNullOrEmpty(cat)) Badge(new Rect(row.xMax - 94, row.y + 8, 86, 20), cat, lp != null ? (lp.type == LevelPoint.PointType.Start ? CGreen : CYellow) : CatColor(cat));

                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { if (Event.current.shift) ToggleSel(c); else { SetSel(c); FrameSelected(); } rightTab = 1; }
                GUILayout.Space(3);
            }
            GUILayout.EndScrollView();
        }

        // =====================================================================
        // ORTA
        // =====================================================================
        void DrawCenter(Rect r)
        {
            Rect bar = new Rect(r.x, r.y, r.width, ToolH);
            Rect bot = new Rect(r.x, r.yMax - BotH, r.width, BotH);
            _view = new Rect(r.x + 12, bar.yMax + 2, r.width - 24, bot.y - bar.yMax - 6);

            DrawViewport(_view);
            RFrame(_view, CLine, Rad, 1.5f);
            DrawToolbar(bar);
            DrawBottomBar(bot);
        }

        void DrawToolbar(Rect r)
        {
            EditorGUI.DrawRect(r, CWindow);
            float x = r.x + 12, y = r.y + 9, s = 40;
            x = ToolBtn(new Rect(x, y, s, s), ETool.Select, "cursor", "Seç (Q)") + 8;
            x = ToolBtn(new Rect(x, y, s, s), ETool.Move, "move", "Taşı (W)") + 8;
            x = ToolBtn(new Rect(x, y, s, s), ETool.Rotate, "rotate", "Döndür (E)  —  Shift: 15° adım") + 8;
            x = ToolBtn(new Rect(x, y, s, s), ETool.Scale, "scale", "Ölçek (R)") + 8;
            x = ToolBtn(new Rect(x, y, s, s), ETool.Delete, "trash", "Sil (tıkla)");

            EditorGUI.DrawRect(new Rect(x + 14, y + 6, 1, s - 12), CLine);

            Rect focus = new Rect(r.xMax - 12 - 120, y, 120, s);
            if (Button(focus, "Odakla", "focus", CCard, CText, 13, false, "Seçili objeye odaklan (F)")) FrameSelected();

            string hint = _sel != null ? "Seçili:  " + _sel.name : "Prefab'ı viewport'a sürükle-bırak";
            GUI.Label(new Rect(x + 30, y, focus.x - x - 40, s), hint, Txt(13, false, CDim));
        }

        float ToolBtn(Rect r, ETool t, string icon, string tip)
        {
            bool on = tool == t;
            if (Button(r, "", icon, on ? CAccent : CCard, Color.white, 14, false, tip))
            {
                GUI.FocusControl(null);
                GUIUtility.keyboardControl = 0;
                tool = t;
            }
            return r.xMax;
        }

        void DrawBottomBar(Rect r)
        {
            EditorGUI.DrawRect(r, CWindow);
            float y = r.y + 8, s = 38;
            if (Button(new Rect(r.x + 12, y, s, s), "", "layers", showGround ? CAccent : CCard, Color.white, 14, false, "Zemini göster/gizle")) showGround = !showGround;
            if (Button(new Rect(r.x + 12 + s + 8, y, s, s), "", "eye", showOverlays ? CAccent : CCard, Color.white, 14, false, "Sınır ve S/F noktalarını göster/gizle")) showOverlays = !showOverlays;
            if (Button(new Rect(r.x + 12 + (s + 8) * 2, y, s, s), "", "chevright", showFront ? CAccent : CCard, Color.white, 14, false, "Objelerin ön yönünü göster/gizle (açık: tüm objeler, kapalı: sadece seçili)")) showFront = !showFront;

            Rect fit = new Rect(r.xMax - 12 - s, y, s, s);
            Rect pill = new Rect(fit.x - 12 - 170, y, 170, s);
            RRect(pill, CCard, Rad);
            if (Button(new Rect(pill.x + 2, pill.y + 2, s - 4, s - 4), "", "minus", Clear, CText, 14, false, "Uzaklaş")) ZoomBy(1.2f);
            var ps = Txt(14, true, CText); ps.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(pill.x + s, pill.y, pill.width - 2 * s, s), Mathf.RoundToInt(BaseOrtho / orthoSize * 100f) + "%", ps);
            if (Button(new Rect(pill.xMax - s + 2, pill.y + 2, s - 4, s - 4), "", "plus", Clear, CText, 14, false, "Yakınlaş")) ZoomBy(1f / 1.2f);
            if (Button(fit, "", "fit", CCard, CText, 14, false, "Level'ı sığdır")) FitLevel();
        }

        // =====================================================================
        // VIEWPORT
        // =====================================================================
        void DrawViewport(Rect view)
        {
            if (!_ready || _pru == null) return;
            Event e = Event.current;

            _ground.SetActive(showGround);
            _ground.transform.position = new Vector3(0f, -0.02f, 0f);
            _ground.transform.localScale = new Vector3(width / 10f, 1f, height / 10f);
            SetMatColor(_groundMat, groundColor);

            Vector3 camP = new Vector3(camPos.x, 300f, camPos.y);
            Quaternion camR = Quaternion.Euler(90f, 0f, 0f);
            float aspect = view.width / Mathf.Max(1f, view.height);
            foreach (var c in new[] { _pru.camera, _hcam })
            {
                c.transform.SetPositionAndRotation(camP, camR);
                c.orthographicSize = orthoSize;
                c.aspect = aspect;
            }
            _pru.camera.backgroundColor = backgroundColor;

            if (e.type == EventType.Repaint)
            {
                _pru.BeginPreview(view, GUIStyle.none);
                _pru.camera.aspect = aspect;
                _pru.Render(true);
                GUI.DrawTexture(view, _pru.EndPreview(), ScaleMode.StretchToFill, false);
            }
            Handles.SetCamera(view, _hcam);

            bool mouseIn = view.Contains(e.mousePosition);
            if (e.type == EventType.Repaint)
            {
                if (showOverlays) { DrawLevelBounds(); DrawPoints(); }
                DrawFrontArrows();
                DrawTrafficRoutes();
                DrawRoamAreas();
                DrawFuelStation();
                foreach (var st in _selection) if (st != null) DrawSelection(st);
                DrawGizmo();
                if (_marquee) DrawMarquee();
            }
            HandleViewportInput(view, e, mouseIn);
        }

        void DrawViewportLevelName(Rect view)
        {
            string title = string.IsNullOrWhiteSpace(levelName) ? "Level " + levelNumber : levelName.Trim();
            float width = Mathf.Min(view.width - 24f, Mathf.Max(140f, title.Length * 8f + 24f));
            if (width <= 0f) return;

            Rect badge = new Rect(view.x + 12f, view.y + 12f, width, 30f);
            EditorGUI.DrawRect(badge, new Color(CBar.r, CBar.g, CBar.b, 0.96f));
            var style = Txt(13, true, CText);
            style.padding = new RectOffset(10, 10, 0, 0);
            style.clipping = TextClipping.Clip;
            Color previousGuiColor = GUI.color;
            GUI.color = Color.white;
            GUI.Label(badge, title, style);
            GUI.color = previousGuiColor;
        }

        void HandleViewportInput(Rect view, Event e, bool mouseIn)
        {
            PruneSel();
            // sürükle-bırak (kendi kartlarımız veya Project penceresinden prefab)
            if ((e.type == EventType.DragUpdated || e.type == EventType.DragPerform) && mouseIn)
            {
                string guid = DragAndDrop.GetGenericData(DragKey) as string;
                if (string.IsNullOrEmpty(guid) && DragAndDrop.objectReferences.Length > 0 && DragAndDrop.objectReferences[0] is GameObject go)
                {
                    string path = AssetDatabase.GetAssetPath(go);
                    if (!string.IsNullOrEmpty(path) && path.EndsWith(".prefab")) guid = AssetDatabase.AssetPathToGUID(path);
                }
                if (string.IsNullOrEmpty(guid)) return;

                // Drop pozisyonunu world'e çevir ve roam alanlarını kontrol et
                Vector3 worldPos = ViewToWorld(e.mousePosition);
                RoamAreaMarker hitRoam = null;
                foreach (Transform rc in _root.transform)
                {
                    var rm = rc.GetComponent<RoamAreaMarker>();
                    if (rm == null) continue;
                    Vector3 half = rm.areaSize * 0.5f;
                    Vector3 c = rm.transform.position;
                    bool xOK = worldPos.x >= c.x - half.x && worldPos.x <= c.x + half.x;
                    bool zOK = worldPos.z >= c.z - half.z && worldPos.z <= c.z + half.z;
                    if (e.type == EventType.DragPerform)
                    if (xOK && zOK)
                    {
                        hitRoam = rm;
                        break;
                    }
                }
                if (e.type == EventType.DragPerform)

                if (hitRoam != null)
                {
                    // Roam alanının içine bırakıldı → araç olarak ekle
                    DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                    if (e.type == EventType.DragPerform)
                    {
                        DragAndDrop.AcceptDrag();
                        if (hitRoam.carIds == null) hitRoam.carIds = new System.Collections.Generic.List<string>();
                        hitRoam.carIds.Add(guid);
                        DragAndDrop.SetGenericData(DragKey, null);
                        Repaint();
                    }
                    e.Use();
                    return;
                }

                // Roam alanı dışı → normal obje yerleştir
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                if (e.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    Place(guid, worldPos);
                    DragAndDrop.SetGenericData(DragKey, null);
                }
                e.Use();
                return;
            }

            if (!mouseIn && !_panning && !_bodyDrag && !_gDrag) { if (_gHover != 0) { _gHover = 0; Repaint(); } return; }

            if (!_gDrag)
            {
                int hv = GizmoHit(e.mousePosition);
                if (hv != _gHover) { _gHover = hv; Repaint(); }
            }

            switch (e.type)
            {
                case EventType.ScrollWheel:
                    {
                        Vector3 before = ViewToWorld(e.mousePosition);
                        orthoSize = Mathf.Clamp(orthoSize * (1f + e.delta.y * 0.05f), 2f, 250f);
                        Vector3 after = ViewToWorld(e.mousePosition);
                        camPos += new Vector2(before.x - after.x, before.z - after.z);
                        e.Use(); Repaint();
                        break;
                    }

                case EventType.MouseDown:
                    {
                        if (e.button == 1 || e.button == 2) { _panning = true; e.Use(); break; }
                        if (e.button != 0) break;
                        GUI.FocusControl(null);

                        int g = GizmoHit(e.mousePosition);
                        if (g != 0)
                        {
                            _gDrag = true; _gAxis = g;
                            _gStartMouse = e.mousePosition;
                            _gStartPos = _sel.position; _gStartRot = _sel.rotation; _gStartScale = _sel.localScale;
                            var lpSz = _sel.GetComponent<LevelPoint>();
                            _gStartPointRotation = lpSz != null ? lpSz.PointRotation.eulerAngles.y : _sel.eulerAngles.y;
                            _gStartSize = lpSz != null && _sel.GetComponent<LevelItem>() == null ? lpSz.size : _sel.localScale;
                            _gStartAngle = ScreenAngle(e.mousePosition - WorldToView(_sel.position));
                            RecordSelStart();
                            BeginTransformUndo("Viewport transform");
                            e.Use(); Repaint();
                            break;
                        }

                        Transform hit = Pick(e.mousePosition);
                        if (tool == ETool.Delete)
                        {
                            if (hit != null)
                            {
                                _selection.Remove(hit);
                                if (_sel == hit) _sel = _selection.Count > 0 ? _selection[_selection.Count - 1] : null;
                                Undo.DestroyObjectImmediate(hit.gameObject);
                            }
                        }
                        else if (hit != null)
                        {
                            rightTab = 1;
                            if (e.shift) ToggleSel(hit);
                            else
                            {
                                if (!_selection.Contains(hit)) SetSel(hit); else _sel = hit;
                                if (tool == ETool.Select || tool == ETool.Move)
                                {
                                    _bodyDrag = true;
                                    _dragStartWorld = ViewToWorld(e.mousePosition);
                                    RecordSelStart();
                                    BeginTransformUndo("Move viewport object");
                                }
                            }
                        }
                        else if (_activeRouteIdx >= 0)
                        {
                            var markers = new System.Collections.Generic.List<TrafficRouteMarker>();
                            if (_root != null)
                                foreach (Transform c in _root.transform)
                                {
                                    var m = c.GetComponent<TrafficRouteMarker>();
                                    if (m != null) markers.Add(m);
                                }
                            var (rIdx, wIdx) = PickWaypoint(e.mousePosition);
                            if (rIdx >= 0 && wIdx >= 0)
                            {
                                _dragWPRouteIdx = rIdx;
                                _dragWPIndex = wIdx;
                                Undo.IncrementCurrentGroup();
                                _undoGroup = Undo.GetCurrentGroup();
                                Undo.SetCurrentGroupName("Move traffic waypoint");
                                Undo.RegisterCompleteObjectUndo(markers[rIdx].transform.GetChild(wIdx), "Move traffic waypoint");
                            }
                            else if (_placingWaypoint)
                            {
                                if (_activeRouteIdx < markers.Count)
                                {
                                    Vector3 wp = ViewToWorld(e.mousePosition);
                                    markers[_activeRouteIdx].AddWaypoint(wp);
                                    _sel = markers[_activeRouteIdx].transform.GetChild(markers[_activeRouteIdx].transform.childCount - 1);
                                }
                            }
                        }
                        else
                        {
                            _marquee = true; _marqueeStart = _marqueeCur = e.mousePosition; _marqueeAdd = e.shift;  // boş alan -> marquee
                        }
                        e.Use(); Repaint();
                        break;
                    }

                case EventType.MouseDrag:
                    if (_gDrag && _sel != null) { ApplyGizmo(e); e.Use(); Repaint(); }
                    else if (_dragWPRouteIdx >= 0 && _dragWPIndex >= 0)
                    {
                        var markers = new System.Collections.Generic.List<TrafficRouteMarker>();
                        if (_root != null) foreach (Transform c in _root.transform) { var m = c.GetComponent<TrafficRouteMarker>(); if (m != null) markers.Add(m); }
                        if (_dragWPRouteIdx < markers.Count && _dragWPIndex < markers[_dragWPRouteIdx].transform.childCount)
                        {
                            Vector3 nw = ViewToWorld(e.mousePosition);
                            var wpT = markers[_dragWPRouteIdx].transform.GetChild(_dragWPIndex);
                            wpT.position = new Vector3(nw.x, wpT.position.y, nw.z);
                        }
                        e.Use(); Repaint();
                    }
                    else if (_panning)
                    {
                        float upp = 2f * orthoSize / Mathf.Max(1f, view.height);
                        camPos += new Vector2(-e.delta.x * upp, e.delta.y * upp);
                        e.Use(); Repaint();
                    }
                    else if (_bodyDrag && _selection.Count > 0)
                    {
                        Vector3 delta = ViewToWorld(e.mousePosition) - _dragStartWorld;
                        MoveSelectionBy(delta);
                        e.Use(); Repaint();
                    }
                    else if (_marquee) { _marqueeCur = e.mousePosition; e.Use(); Repaint(); }
                    break;

                case EventType.MouseUp:
                    bool hadWaypointDrag = _dragWPRouteIdx >= 0;
                    if (_dragWPRouteIdx >= 0) { _dragWPRouteIdx = -1; _dragWPIndex = -1; }
                    if (_gDrag || _bodyDrag || hadWaypointDrag) Undo.CollapseUndoOperations(_undoGroup);
                    if (_marquee) { ApplyMarquee(e.mousePosition); _marquee = false; }
                    _gDrag = false; _panning = false; _bodyDrag = false;
                    Repaint();
                    break;
            }
        }

        // ---------------------------------------------------------------- gizmo
        bool GizmoTool => tool == ETool.Move || tool == ETool.Rotate || tool == ETool.Scale;

        void AxisDirs(out Vector2 ax, out Vector2 az)
        {
            if (tool == ETool.Scale && _sel != null)
            {
                Vector3 rg = _sel.right, fw = _sel.forward;
                ax = new Vector2(rg.x, -rg.z); az = new Vector2(fw.x, -fw.z);
                if (ax.sqrMagnitude < 1e-4f) ax = Vector2.right;
                if (az.sqrMagnitude < 1e-4f) az = Vector2.down;
                ax.Normalize(); az.Normalize();
            }
            else { ax = Vector2.right; az = Vector2.down; }
        }

        int GizmoHit(Vector2 m)
        {
            if (_sel == null || !GizmoTool) return 0;
            Vector2 c = WorldToView(_sel.position);
            if (tool == ETool.Rotate) return Mathf.Abs((m - c).magnitude - GR) <= 9f ? 4 : 0;
            if (Mathf.Abs(m.x - c.x) <= GBox + 3 && Mathf.Abs(m.y - c.y) <= GBox + 3) return 3;
            AxisDirs(out var ax, out var az);
            if (SegDist(m, c + ax * (GBox + 2), c + ax * (GL + 14)) <= 8f) return 1;
            if (SegDist(m, c + az * (GBox + 2), c + az * (GL + 14)) <= 8f) return 2;
            return 0;
        }

        void ApplyGizmo(Event e)
        {
            Vector2 m = e.mousePosition;
            if (tool == ETool.Move)
            {
                Vector3 d = ViewToWorld(m) - ViewToWorld(_gStartMouse);
                d.y = 0f;
                if (_gAxis == 1) d.z = 0f; else if (_gAxis == 2) d.x = 0f;
                if (_selection.Count > 1) MoveSelectionBy(d); else _sel.position = _gStartPos + d;
            }
            else if (tool == ETool.Rotate)
            {
                float a = ScreenAngle(m - WorldToView(_sel.position));
                float delta = Mathf.DeltaAngle(_gStartAngle, a);
                if (e.shift) delta = Mathf.Round(delta / 15f) * 15f;
                var point = _sel.GetComponent<LevelPoint>();
                if (point != null && point.type == LevelPoint.PointType.Finish && point.independentRotation && _sel.GetComponent<LevelItem>() == null)
                    point.rotationY = _gStartPointRotation + delta;
                else
                    _sel.rotation = Quaternion.Euler(0f, delta, 0f) * _gStartRot;
            }
            else if (tool == ETool.Scale)
            {
                AxisDirs(out var ax, out var az);
                Vector2 dm = m - _gStartMouse;
                var lpS = _sel.GetComponent<LevelPoint>();
                bool pointOnly = lpS != null && _sel.GetComponent<LevelItem>() == null;
                if (pointOnly)
                {
                    if (_gAxis == 1) { float f = Mathf.Max(0.1f, 1f + Vector2.Dot(dm, ax) / GL); lpS.size = new Vector3(_gStartSize.x * f, lpS.size.y, _gStartSize.z); }
                    else if (_gAxis == 2) { float f = Mathf.Max(0.1f, 1f + Vector2.Dot(dm, az) / GL); lpS.size = new Vector3(_gStartSize.x, lpS.size.y, _gStartSize.z * f); }
                    else { float f = Mathf.Max(0.1f, 1f + (dm.x - dm.y) / (2f * GL)); lpS.size = new Vector3(_gStartSize.x * f, lpS.size.y, _gStartSize.z * f); }
                }
                else if (_gAxis == 1)
                {
                    float f = Mathf.Max(0.05f, 1f + Vector2.Dot(dm, ax) / GL);
                    _sel.localScale = new Vector3(_gStartScale.x * f, _gStartScale.y, _gStartScale.z);
                }
                else if (_gAxis == 2)
                {
                    float f = Mathf.Max(0.05f, 1f + Vector2.Dot(dm, az) / GL);
                    _sel.localScale = new Vector3(_gStartScale.x, _gStartScale.y, _gStartScale.z * f);
                }
                else
                {
                    float f = Mathf.Max(0.05f, 1f + (dm.x - dm.y) / (2f * GL));
                    _sel.localScale = _gStartScale * f;
                }
            }
        }

        void DrawGizmo()
        {
            if (_sel == null || !GizmoTool) return;
            bool isPoint = _sel.GetComponent<LevelPoint>() != null && _sel.GetComponent<LevelItem>() == null;

            float upp = 2f * orthoSize / Mathf.Max(1f, _view.height);
            Vector3 c = _sel.position; c.y = 60f;
            int hot = _gDrag ? _gAxis : _gHover;

            if (tool == ETool.Rotate)
            {
                Handles.color = hot == 4 ? CHot : CAccent;
                Handles.DrawWireDisc(c, Vector3.up, GR * upp, 4f);
                Vector3 f = _sel.forward; f.y = 0f;
                if (f.sqrMagnitude > 1e-4f) { f.Normalize(); Handles.DrawAAPolyLine(3.5f, c, c + f * GR * upp); }
                Handles.color = Color.white;
                Handles.DrawSolidDisc(c, Vector3.up, 4f * upp);
                return;
            }

            AxisDirs(out var ax, out var az);
            bool arrow = tool == ETool.Move;
            DrawAxis(c, ax, hot == 1 ? CHot : CAxisX, upp, arrow);
            DrawAxis(c, az, hot == 2 ? CHot : CAxisZ, upp, arrow);
            Handles.color = hot == 3 ? CHot : new Color(1f, 1f, 1f, 0.92f);
            Handles.DrawAAConvexPolygon(
                c + P(new Vector2(-GBox, -GBox), upp), c + P(new Vector2(GBox, -GBox), upp),
                c + P(new Vector2(GBox, GBox), upp), c + P(new Vector2(-GBox, GBox), upp));
        }

        void DrawAxis(Vector3 c, Vector2 d, Color col, float upp, bool arrow)
        {
            Handles.color = col;
            Vector3 end = c + P(d * GL, upp);
            Handles.DrawAAPolyLine(5f, c + P(d * (GBox + 3), upp), end);
            Vector2 pp = new Vector2(-d.y, d.x);
            if (arrow)
                Handles.DrawAAConvexPolygon(end + P(d * 16f, upp), end + P(pp * 8f, upp), end - P(pp * 8f, upp));
            else
                Handles.DrawAAConvexPolygon(end + P((d + pp) * 7f, upp), end + P((d - pp) * 7f, upp),
                                            end + P((-d - pp) * 7f, upp), end + P((-d + pp) * 7f, upp));
        }

        static Vector3 P(Vector2 px, float upp) => new Vector3(px.x, 0f, -px.y) * upp;
        static float ScreenAngle(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        // ---------------------------------------------------------------- koordinat
        Vector3 ViewToWorld(Vector2 m)
        {
            float nx = (m.x - _view.x) / Mathf.Max(1f, _view.width);
            float ny = (m.y - _view.y) / Mathf.Max(1f, _view.height);
            float hh = orthoSize, hw = orthoSize * _view.width / Mathf.Max(1f, _view.height);
            return new Vector3(camPos.x + (nx - 0.5f) * 2f * hw, 0f, camPos.y + (0.5f - ny) * 2f * hh);
        }

        Vector2 WorldToView(Vector3 w)
        {
            float hh = orthoSize, hw = orthoSize * _view.width / Mathf.Max(1f, _view.height);
            float nx = (w.x - camPos.x) / (2f * hw) + 0.5f;
            float ny = 0.5f - (w.z - camPos.y) / (2f * hh);
            return new Vector2(_view.x + nx * _view.width, _view.y + ny * _view.height);
        }

        Transform Pick(Vector2 m)
        {
            if (_root == null) return null;
            Vector3 w = ViewToWorld(m);
            Transform best = null; float bestY = float.MinValue;
            foreach (Transform c in _root.transform)
            {
                var lp = c.GetComponent<LevelPoint>();
                if (lp != null)
                {
                    // Point size is a world-space footprint. Ignore prefab scale so
                    // Park_Yeri's authored scale does not inflate the Finish hit area.
                    Vector3 l = Quaternion.Inverse(lp.PointRotation) * (new Vector3(w.x, c.position.y, w.z) - c.position);
                    if (Mathf.Abs(l.x) <= lp.size.x * 0.5f && Mathf.Abs(l.z) <= lp.size.z * 0.5f)
                    { best = c; bestY = 1e6f; continue; }
                    if (c.GetComponent<LevelItem>() == null) continue;
                }
                TryBounds(c, out Bounds b);
                if (w.x >= b.min.x && w.x <= b.max.x && w.z >= b.min.z && w.z <= b.max.z && b.max.y > bestY) { best = c; bestY = b.max.y; }
            }
            return best;
        }

        static void TryBounds(Transform t, out Bounds b)
        {
            b = new Bounds(t.position, Vector3.one);
            bool has = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
        }

        // ---------------------------------------------------------------- overlay
        void DrawLevelBounds()
        {
            float hw = width * 0.5f, hh = height * 0.5f;
            var v = new[] { new Vector3(-hw, 0.05f, -hh), new Vector3(-hw, 0.05f, hh), new Vector3(hw, 0.05f, hh), new Vector3(hw, 0.05f, -hh) };
            Handles.DrawSolidRectangleWithOutline(v, Clear, new Color(CYellow.r, CYellow.g, CYellow.b, 0.8f));
        }

        void DrawPoints()
        {
            if (_root == null) return;
            foreach (var lp in _root.GetComponentsInChildren<LevelPoint>())
            {
                var t = lp.transform;
                bool start = lp.type == LevelPoint.PointType.Start;
                Color c = start ? CGreen : CYellow;
                float hx = lp.size.x * 0.5f, hz = lp.size.z * 0.5f;
                var v = new[]
                {
                    PointWorld(lp, new Vector3(-hx, 0.1f, -hz)), PointWorld(lp, new Vector3(-hx, 0.1f, hz)),
                    PointWorld(lp, new Vector3(hx, 0.1f, hz)), PointWorld(lp, new Vector3(hx, 0.1f, -hz))
                };
                Handles.DrawSolidRectangleWithOutline(v, new Color(c.r, c.g, c.b, 0.22f), c);
                Handles.color = c;
                Vector3 tip = PointWorld(lp, new Vector3(0, 0.1f, hz * 0.85f));
                Handles.DrawAAPolyLine(3f, t.position, tip);
                Handles.DrawAAConvexPolygon(tip, PointWorld(lp, new Vector3(-0.45f, 0.1f, hz * 0.5f)), PointWorld(lp, new Vector3(0.45f, 0.1f, hz * 0.5f)));
                var st = Txt(20, true, c); st.alignment = TextAnchor.MiddleCenter;
                Vector2 sp = WorldToView(t.position);
                GUI.Label(new Rect(sp.x - 14, sp.y - 14, 28, 28), start ? "S" : "F", st);
            }
        }

        static Vector3 PointWorld(LevelPoint point, Vector3 localOffset)
        {
            return point.transform.position + point.PointRotation * localOffset;
        }

        // Objelerin ön yönünü (+Z) gösteren ok. Toggle açıkken tüm objeler, kapalıyken sadece seçili.
        void DrawFrontArrows()
        {
            if (_root == null) return;
            var col = new Color(0.20f, 0.82f, 1f, 0.95f); // camgöbeği = ön yön (yeşil/sarı'dan ayrışsın)
            foreach (var li in _root.GetComponentsInChildren<LevelItem>())
            {
                var t = li.transform;
                if (!showFront && t != _sel) continue;
                DrawFrontArrow(t, col);
            }
        }

        void DrawFrontArrow(Transform t, Color col)
        {
            Vector3 fwd = t.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) return;
            fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            TryBounds(t, out Bounds b);
            Vector3 ext = b.extents;
            float reach = Mathf.Abs(ext.x * fwd.x) + Mathf.Abs(ext.z * fwd.z); // AABB'nin ön yöndeki yarı uzunluğu
            Vector3 center = b.center; center.y = b.max.y + 0.06f;
            float head = Mathf.Clamp(Mathf.Min(ext.x, ext.z) * 0.6f, 0.25f, 1.1f);
            Vector3 edge = center + fwd * reach;   // ön kenar
            Vector3 tip  = edge + fwd * head;      // ok ucu
            Handles.color = col;
            Handles.DrawAAPolyLine(4f, center, edge);
            Handles.DrawAAConvexPolygon(tip, edge + right * head * 0.7f, edge - right * head * 0.7f);
        }

        void DrawSelection(Transform t)
        {
            var lp = t.GetComponent<LevelPoint>();
            Vector3[] v;
            if (lp != null)
            {
                float hx = lp.size.x * 0.5f + 0.2f, hz = lp.size.z * 0.5f + 0.2f;
                v = new[]
                {
                    PointWorld(lp, new Vector3(-hx, 0.12f, -hz)), PointWorld(lp, new Vector3(-hx, 0.12f, hz)),
                    PointWorld(lp, new Vector3(hx, 0.12f, hz)), PointWorld(lp, new Vector3(hx, 0.12f, -hz))
                };
            }
            else
            {
                TryBounds(t, out Bounds b);
                float y = b.max.y + 0.05f;
                v = new[] { new Vector3(b.min.x, y, b.min.z), new Vector3(b.min.x, y, b.max.z), new Vector3(b.max.x, y, b.max.z), new Vector3(b.max.x, y, b.min.z) };
            }
            Handles.DrawSolidRectangleWithOutline(v, new Color(CGreen.r, CGreen.g, CGreen.b, 0.06f), CGreen);
        }

        void ZoomBy(float f) { orthoSize = Mathf.Clamp(orthoSize * f, 2f, 250f); Repaint(); }

        void FitLevel()
        {
            camPos = Vector2.zero;
            float aspect = _view.width / Mathf.Max(1f, _view.height);
            if (aspect <= 0.01f) aspect = 1.6f;
            orthoSize = Mathf.Max(height * 0.5f, width * 0.5f / aspect) * 1.12f;
            Repaint();
        }

        void FrameSelected()
        {
            if (_sel == null) { FitLevel(); return; }
            Bounds b;
            if (_sel.GetComponent<LevelPoint>() != null) b = new Bounds(_sel.position, new Vector3(3, 1, 5));
            else TryBounds(_sel, out b);
            camPos = new Vector2(b.center.x, b.center.z);
            orthoSize = Mathf.Max(Mathf.Max(b.extents.x, b.extents.z) * 2.4f, 4f);
            Repaint();
        }

        void HandleShortcuts()
        {
            Event e = Event.current;
            bool keyboardControlFocused = EditorGUIUtility.editingTextField || GUIUtility.keyboardControl != 0;

            // Unity komut sistemi ile Undo/Redo (menü + sistem kısayolları)
            if (!keyboardControlFocused && e.type == EventType.ValidateCommand &&
                (e.commandName == "UndoRedoPerformed" || e.commandName == "Undo" || e.commandName == "Redo"))
            { e.Use(); return; }
            if (!keyboardControlFocused && e.type == EventType.ExecuteCommand)
            {
                if (e.commandName == "Undo" || e.commandName == "UndoRedoPerformed")
                { Undo.PerformUndo(); e.Use(); Repaint(); return; }
                if (e.commandName == "Redo")
                { Undo.PerformRedo(); e.Use(); Repaint(); return; }
            }

            // Klavye odağı herhangi bir IMGUI alanındayken editör kısayollarını
            // çalıştırma. Bu, özellikle sayısal alanlarda rakamların ve seçim/
            // düzenleme kısayollarının (Ctrl+A, Backspace vb.) alan tarafından
            // alınmasını sağlar.
            if (e.type != EventType.KeyDown || keyboardControlFocused) return;
            bool used = true;
            switch (e.keyCode)
            {
                case KeyCode.Q: tool = ETool.Select; break;
                case KeyCode.W: tool = ETool.Move; break;
                case KeyCode.E: tool = ETool.Rotate; break;
                case KeyCode.R: tool = ETool.Scale; break;
                case KeyCode.F: FrameSelected(); break;
                case KeyCode.Escape: ClearSel(); break;
                case KeyCode.Delete:
                case KeyCode.Backspace: DeleteSelected(); break;
                case KeyCode.D: if (e.control || e.command) Duplicate(); else used = false; break;
                case KeyCode.Z: if (e.control || e.command) { Undo.PerformUndo(); } else used = false; break;
                case KeyCode.Y: if (e.control || e.command) { Undo.PerformRedo(); } else used = false; break;
                default: used = false; break;
            }
            if (used) { e.Use(); Repaint(); }
        }

        // =====================================================================
        // SAĞ PANEL
        // =====================================================================
        void DrawRight(Rect r)
        {
            EditorGUI.DrawRect(r, CPanel);
            EditorGUI.DrawRect(new Rect(r.x, r.y, 1, r.height), CLine);
            Rect inner = Inset(r, 14);
            rightTab = Segmented(new Rect(inner.x, inner.y, inner.width, 42), rightTab, new[] { "Level Settings", "Object Settings", "Fuel" });
            Rect scrollArea = new Rect(inner.x, inner.y + 56, inner.width, Mathf.Max(1f, inner.height - 56));
            GUILayout.BeginArea(scrollArea);
            _rscroll = GUILayout.BeginScrollView(_rscroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            // Scrollbar bazı Unity skin'lerinde içeriğin üstüne biner; genişlik payını her zaman ayır.
            float scrollbarWidth = Mathf.Max(18f, GUI.skin.verticalScrollbar.fixedWidth);
            float contentWidth = Mathf.Max(120f, scrollArea.width - scrollbarWidth - 8f);
            GUILayout.BeginVertical(GUILayout.Width(contentWidth));
            if (rightTab == 0) LevelSettings(); else if (rightTab == 1) ObjectSettings(); else FuelSettings();
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void LevelSettings()
        {
            if (SectionHeader(0, "Level Info"))
            {
                levelNumber = IntBox(FieldRow("Level Number"), levelNumber);
                levelName = TextBox(FieldRow("Level Name"), levelName);
                description = TextBox(FieldRow("Description"), description);
                GUILayout.Space(10);
            }
            if (SectionHeader(1, "Gameplay"))
            {
                Rect f = FieldRow("Time Limit", "clock");
                timeLimitOn = Switch(new Rect(f.x, f.y + 6, 44, f.height - 12), timeLimitOn);
                GUI.enabled = timeLimitOn;
                timeLimit = ParseTime(TextBox(new Rect(f.x + 54, f.y, f.width - 54, f.height), FormatTime(timeLimit)));
                GUI.enabled = true;
                var trafficHelp = Txt(11, false, CDim);
                trafficHelp.wordWrap = true;
                GUILayout.Label("Hareketli araçları Traffic Routes ve Roam Areas bölümlerinden ekleyin.", trafficHelp);
                trafficSpeed = PopupBox(FieldRow("Traffic Speed", "gauge"), trafficSpeed, TrafficOpts);
                string[] parkingTasks = { "Normal park (ileri veya geri)", "İleri park", "Geri park", "Hassas park", "Çarpışmadan park et" };
                Rect taskToggle = FieldRow("Park Görevini Göster");
                showParkingTask = Switch(new Rect(taskToggle.x, taskToggle.y + 6, 44, taskToggle.height - 12), showParkingTask);
                GUI.enabled = showParkingTask;
                parkingTask = PopupBox(FieldRow("Park Görevi", "flag"), parkingTask, parkingTasks);
                GUI.enabled = true;
                GUILayout.Space(10);
            }
            if (SectionHeader(5, "Traffic Routes"))
            {
                TrafficRoutesUI();
                GUILayout.Space(10);
            }
            if (SectionHeader(6, "Roam Areas"))
            {
                RoamAreasUI();
                GUILayout.Space(10);
            }
            if (SectionHeader(7, "Daily Tasks & Medals"))
            {
                MissionsMedalsUI();
                GUILayout.Space(10);
            }
            if (SectionHeader(2, "Points & Goals"))
            {
                PointRow("Start Point", LevelPoint.PointType.Start);
                PointRow("Finish Point", LevelPoint.PointType.Finish);
                GUILayout.Space(10);
            }
            if (SectionHeader(3, "Level Size"))
            {
                Rect f = FieldRow("Viewport Size (W x H)", "grid9");
                float hw = (f.width - 22) / 2f;
                width = Mathf.Max(1, IntBox(new Rect(f.x, f.y, hw, f.height), width));
                var xs = Txt(13, true, CDim); xs.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(f.x + hw, f.y, 22, f.height), "×", xs);
                height = Mathf.Max(1, IntBox(new Rect(f.x + hw + 22, f.y, hw, f.height), height));
                GUILayout.Label("Bu ölçü editör önizlemesini ayarlar; oyun sahnesindeki zemini değiştirmez.", Txt(11, false, CDim));
                GUILayout.Space(10);
            }
            if (SectionHeader(4, "Advanced"))
            {
                groundColor = ColorRow("Zemin Rengi", groundColor);
                backgroundColor = ColorRow("Arka Plan", backgroundColor);
                GUILayout.Space(6);
                if (LButton("Level'ı Temizle", "trash", CRed, Color.white, 36) &&
                    EditorUtility.DisplayDialog("Level'ı Temizle", "Viewport'taki tüm objeler silinecek. Emin misin?", "Evet", "Vazgeç"))
                    ClearRoot(true);
                GUILayout.Space(10);
            }
        }

        void MissionsMedalsUI()
        {
            GUILayout.Label("Madalya hedefleri — süre ve çarpışma birlikte değerlendirilir.", Txt(11, false, CDim));
            threeStarMaxTime = Mathf.Max(1f, FloatBox(FieldRow("3 madalya süresi (sn)"), threeStarMaxTime));
            twoStarMaxTime = Mathf.Max(threeStarMaxTime, FloatBox(FieldRow("2 madalya süresi (sn)"), twoStarMaxTime));
            threeStarMaxCollisions = Mathf.Max(0, IntBox(FieldRow("3 madalya max. çarpışma"), threeStarMaxCollisions));
            twoStarMaxCollisions = Mathf.Max(threeStarMaxCollisions, IntBox(FieldRow("2 madalya max. çarpışma"), twoStarMaxCollisions));
            GUILayout.Space(8);
            GUILayout.Label("Görev şablonları arasından her gün biri seçilir.", Txt(11, false, CDim));

            string[] challengeNames = { "Level'ı tamamla", "Çarpışmadan tamamla", "Süre içinde bitir" };
            if (dailyChallenges == null) dailyChallenges = new List<DailyChallengeData>();
            if (dailyChallenges.Count == 0)
                GUILayout.Label("Henüz görev şablonu yok.", Txt(11, false, CDim));
            for (int i = 0; i < dailyChallenges.Count; i++)
            {
                var challenge = dailyChallenges[i];
                if (challenge == null) { dailyChallenges[i] = challenge = new DailyChallengeData(); }
                Rect row = GUILayoutUtility.GetRect(10, 34, GUILayout.ExpandWidth(true));
                int type = PopupBox(new Rect(row.x, row.y + 2, row.width - 42, row.height - 4), (int)challenge.type, challengeNames);
                challenge.type = (DailyChallengeType)Mathf.Clamp(type, 0, challengeNames.Length - 1);
                if (GUI.Button(new Rect(row.xMax - 34, row.y + 2, 34, row.height - 4), "×", Txt(15, true, CRed)))
                {
                    dailyChallenges.RemoveAt(i--);
                    continue;
                }
                if (challenge.type == DailyChallengeType.FinishUnderTime)
                    challenge.targetSeconds = Mathf.Max(1f, FloatBox(FieldRow("Hedef süre (sn)"), challenge.targetSeconds));
                challenge.medalReward = Mathf.Max(0, IntBox(FieldRow("Görev madalyası"), challenge.medalReward));
                GUILayout.Space(4);
            }

            if (LButton("+ Günlük Görev Ekle", null, CAccent, Color.white, 32))
                dailyChallenges.Add(new DailyChallengeData());
        }

        // =====================================================================
        // TRAFFIC ROUTES VIEWPORT DRAWING
        // =====================================================================
        (int, int) PickWaypoint(Vector2 mousePos)
        {
            if (_root == null || _activeRouteIdx < 0) return (-1, -1);
            float upp = 2f * orthoSize / Mathf.Max(1f, _view.height);
            float pickRadius = 1.5f * upp * 4f;
            int routeIdx = 0;
            foreach (Transform c in _root.transform)
            {
                var marker = c.GetComponent<TrafficRouteMarker>();
                if (marker == null) continue;
                if (routeIdx == _activeRouteIdx)
                {
                    Vector3 mWorld = ViewToWorld(mousePos);
                    for (int i = 0; i < marker.transform.childCount; i++)
                    {
                        Vector3 wp = marker.transform.GetChild(i).position;
                        float dist = Vector2.Distance(new Vector2(mWorld.x, mWorld.z), new Vector2(wp.x, wp.z));
                        if (dist <= pickRadius) return (routeIdx, i);
                    }
                    return (-1, -1);
                }
                routeIdx++;
            }
            return (-1, -1);
        }

        void DrawTrafficRoutes()
        {
            if (_root == null) return;
            int routeIdx = 0;
            foreach (Transform c in _root.transform)
            {
                var marker = c.GetComponent<TrafficRouteMarker>();
                if (marker == null) continue;
                bool active = (_activeRouteIdx == routeIdx);
                int count = marker.transform.childCount;
                if (count == 0) { routeIdx++; continue; }

                // Waypoint pozisyonları topla
                var pts = new Vector3[count];
                for (int i = 0; i < count; i++)
                    pts[i] = marker.transform.GetChild(i).position;

                // Çizgiler
                Handles.color = active ? new Color(1f, 0.85f, 0f, 0.9f) : new Color(1f, 0.6f, 0f, 0.5f);
                for (int i = 0; i < count - 1; i++)
                    Handles.DrawAAPolyLine(active ? 4f : 2.5f, pts[i], pts[i + 1]);

                // Dönüş çizgisi (kesikli efekt — düz mavi)
                if (count > 1)
                {
                    Handles.color = active ? new Color(0.3f, 0.6f, 1f, 0.5f) : new Color(0.3f, 0.6f, 1f, 0.25f);
                    Handles.DrawDottedLine(pts[count - 1], pts[0], 6f);
                }

                // Waypoint noktaları
                float upp = 2f * orthoSize / Mathf.Max(1f, _view.height);
                for (int i = 0; i < count; i++)
                {
                    Color col;
                    if (i == 0) col = new Color(0.1f, 0.9f, 0.3f, 0.9f);        // Yeşil — başlangıç
                    else if (i == count - 1) col = new Color(0.9f, 0.2f, 0.2f, 0.9f); // Kırmızı — son
                    else col = active ? new Color(1f, 0.7f, 0f, 0.85f) : new Color(1f, 0.6f, 0f, 0.5f); // Turuncu
                    Handles.color = col;
                    float radius = (active ? 1.2f : 0.8f) * upp * 4f;
                    Handles.DrawSolidDisc(pts[i] + Vector3.up * 0.1f, Vector3.up, radius);

                    // Numara etiketi
                    if (active)
                    {
                        var st = new GUIStyle(EditorStyles.boldLabel);
                        st.normal.textColor = Color.white;
                        st.fontSize = 11;
                        st.alignment = TextAnchor.MiddleCenter;
                        Vector2 lp = WorldToView(pts[i]);
                        GUI.Label(new Rect(lp.x + 10, lp.y - 8, 30, 16), (i + 1).ToString(), st);
                    }
                }

                // Araç ismi
                if (active && !string.IsNullOrEmpty(marker.carId))
                {
                    var labelStyle = new GUIStyle(EditorStyles.label);
                    labelStyle.normal.textColor = new Color(1f, 0.85f, 0f, 0.9f);
                    labelStyle.fontSize = 10;
                    string carName = marker.carId;
                    string path = AssetDatabase.GUIDToAssetPath(marker.carId);
                    if (!string.IsNullOrEmpty(path))
                    {
                        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                        if (pf != null) carName = pf.name;
                    }
                    Vector2 cp = WorldToView(pts[0]);
                    GUI.Label(new Rect(cp.x + 8, cp.y - 20, 200, 20), "\U0001f697 " + carName, labelStyle);
                }

                routeIdx++;
            }
        }

        // =====================================================================
        // TRAFFIC ROUTES UI
        // =====================================================================
        void TrafficRoutesUI()
        {
            // Mevcut rotaları listele
            var markers = new System.Collections.Generic.List<TrafficRouteMarker>();
            if (_root != null)
                foreach (Transform c in _root.transform)
                {
                    var m = c.GetComponent<TrafficRouteMarker>();
                    if (m != null) markers.Add(m);
                }

            if (markers.Count == 0)
            {
                GUILayout.Label("Henüz rota yok. Yeni bir rota ekle.", Txt(11, false, CDim));
                GUILayout.Space(4);
            }

            for (int i = 0; i < markers.Count; i++)
            {
                var m = markers[i];
                bool active = (_activeRouteIdx == i);
                Rect row = GUILayoutUtility.GetRect(10, 36, GUILayout.ExpandWidth(true));

                // Arka plan
                if (active) EditorGUI.DrawRect(row, new Color(0.2f, 0.4f, 0.7f, 0.3f));

                // Rota bilgisi
                string carLabel = string.IsNullOrEmpty(m.carId) ? "(araç seç)" : m.carId;
                string info = $"Rota {i + 1} — {m.transform.childCount} WP — {carLabel}";
                GUI.Label(new Rect(row.x + 8, row.y, row.width - 90, row.height), info, Txt(12, active, CText));

                // Seç butonu
                if (GUI.Button(new Rect(row.xMax - 80, row.y + 4, 36, row.height - 8), active ? "●" : "○", Txt(14, false, CText)))
                {
                    _activeRouteIdx = active ? -1 : i;
                    _placingWaypoint = false;
                    if (!active && m.transform.childCount > 0)
                    {
                        _sel = m.transform.GetChild(m.transform.childCount - 1);
                        FrameSelected();
                    }
                    Repaint();
                }

                // Sil butonu
                if (GUI.Button(new Rect(row.xMax - 38, row.y + 4, 32, row.height - 8), "✕", Txt(14, false, CRed)))
                {
                    if (EditorUtility.DisplayDialog("Rota Sil", $"Rota {i + 1} silinecek. Emin misin?", "Evet", "Vazgeç"))
                    {
                        Undo.DestroyObjectImmediate(m.gameObject);
                        if (_activeRouteIdx == i) _activeRouteIdx = -1;
                        else if (_activeRouteIdx > i) _activeRouteIdx--;
                        Repaint();
                        return;
                    }
                }

                GUILayout.Space(2);
            }

            GUILayout.Space(6);

            // Yeni rota ekle butonu
            if (LButton("+ Yeni Rota Ekle", null, CAccent, Color.white, 32))
            {
                var go = new GameObject("TrafficRoute_" + markers.Count);
                go.transform.SetParent(_root.transform);
                go.transform.position = Vector3.zero;
                var marker = go.AddComponent<TrafficRouteMarker>();
                Undo.RegisterCreatedObjectUndo(go, "Yeni Rota");
                _activeRouteIdx = markers.Count;
                _placingWaypoint = true;
                Repaint();
            }

            // Aktif rota seçiliyse waypoint kontrolleri
            if (_activeRouteIdx >= 0 && _activeRouteIdx < markers.Count)
            {
                var active = markers[_activeRouteIdx];
                GUILayout.Space(8);
                EditorGUI.DrawRect(GUILayoutUtility.GetRect(10, 1, GUILayout.ExpandWidth(true)), CLine);
                GUILayout.Space(6);
                GUILayout.Label($"Rota {_activeRouteIdx + 1} Ayarları", Txt(13, true, CText));
                GUILayout.Space(4);

                // Araç seçimi — GUID olarak
                GUILayout.Label("Araç Prefab (sürükle):", Txt(11, false, CDim));
                Rect dropArea = GUILayoutUtility.GetRect(10, 36, GUILayout.ExpandWidth(true));
                EditorGUI.DrawRect(dropArea, CCard);

                string carDisplay = string.IsNullOrEmpty(active.carId) ? "Buraya araç prefab sürükle" : active.carId;
                GUI.Label(dropArea, carDisplay, Txt(12, false, CText));

                // Drag & drop prefab
                if (dropArea.Contains(Event.current.mousePosition))
                {
                    if (Event.current.type == EventType.DragUpdated)
                    {
                        DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                        Event.current.Use();
                    }
                    else if (Event.current.type == EventType.DragPerform)
                    {
                        DragAndDrop.AcceptDrag();
                        foreach (var obj in DragAndDrop.objectReferences)
                        {
                            if (obj is GameObject go)
                            {
                                string path = AssetDatabase.GetAssetPath(go);
                                if (!string.IsNullOrEmpty(path) && path.EndsWith(".prefab"))
                                {
                                    active.carId = AssetDatabase.AssetPathToGUID(path);
                                    Repaint();
                                    break;
                                }
                            }
                        }
                        Event.current.Use();
                    }
                }

                GUILayout.Space(6);

                // Waypoint yerleştirme toggle
                Color wpBtnCol = _placingWaypoint ? CGreen : CCard;
                if (LButton(_placingWaypoint ? "■ Waypoint Yerleştiriliyor..." : "+ Waypoint Yerleştir (Viewport tıkla)", null, wpBtnCol, _placingWaypoint ? Hex("0A1700") : CText, 32))
                {
                    _placingWaypoint = !_placingWaypoint;
                    Repaint();
                }

                GUILayout.Space(4);

                // Son waypoint'i sil
                if (active.transform.childCount > 0)
                {
                    if (LButton("Son Waypoint'i Sil", null, CRed, Color.white, 28))
                    {
                        active.RemoveLastWaypoint();
                        Repaint();
                    }
                }

                // Waypoint listesi
                if (active.transform.childCount > 0)
                {
                    GUILayout.Space(6);
                    GUILayout.Label("Waypoint'ler:", Txt(11, false, CDim));
                    for (int w = 0; w < active.transform.childCount; w++)
                    {
                        var wp = active.transform.GetChild(w);
                        Rect wr = GUILayoutUtility.GetRect(10, 24, GUILayout.ExpandWidth(true));
                        string winfo = $"  {w + 1}. ({wp.position.x:F1}, {wp.position.z:F1})";
                        GUI.Label(wr, winfo, Txt(11, false, CText));
                        if (GUI.Button(new Rect(wr.xMax - 40, wr.y + 2, 36, wr.height - 4), "→", Txt(12, false, CAccent)))
                        {
                            _sel = wp;
                            tool = ETool.Move;
                            FrameSelected();
                        }
                    }
                }
            }
        }

                void PointRow(string label, LevelPoint.PointType type)
        {
            bool start = type == LevelPoint.PointType.Start;
            var pt = FindPoint(type);
            Rect r = GUILayoutUtility.GetRect(10, 44, GUILayout.ExpandWidth(true));
            Icon(new Rect(r.x + 4, r.y + 12, 20, 20), start ? "flag" : "checker", CText);
            GUI.Label(new Rect(r.x + 34, r.y, r.width - 170, r.height), label + (pt != null ? " (1)" : " (0)"), Txt(13, false, CText));
            Rect b = new Rect(r.xMax - 128, r.y + 5, 128, r.height - 10);
            bool clicked = start
                ? Button(b, pt != null ? "Seç" : "Set", null, CGreenBg, Color.white, 13, true, null, CGreen)
                : Button(b, pt != null ? "Seç" : "Set", null, CYellowBg, Hex("17130A"), 13, true, null, CYellow);
            if (clicked)
            {
                if (pt == null)
                {
                    pt = CreatePoint(type, new Vector3(camPos.x, 0f, camPos.y), 0f, false, true);
                }
                _sel = pt.transform;
                tool = ETool.Move;
                rightTab = 1;
                FrameSelected();
            }
            if (!start && pt != null)
                FinishRotationUI(pt);
            GUILayout.Space(2);
        }

        void FinishRotationUI(LevelPoint finish)
        {
            Rect row = GUILayoutUtility.GetRect(10, 34, GUILayout.ExpandWidth(true));
            GUI.Label(new Rect(row.x + 4, row.y, 92, row.height), "Yön (°)", Txt(12, false, CDim));
            Rect angleRect = new Rect(row.x + 96, row.y + 3, row.width - 184, row.height - 6);
            EditorGUI.BeginChangeCheck();
            float currentAngle = finish.independentRotation ? finish.rotationY : finish.transform.eulerAngles.y;
            float angle = FloatBox(angleRect, currentAngle);
            if (EditorGUI.EndChangeCheck())
            {
                if (finish.independentRotation)
                {
                    Undo.RecordObject(finish, "Finish yönünü döndür");
                    finish.rotationY = angle;
                }
                else
                {
                    Undo.RecordObject(finish.transform, "Finish yönünü döndür");
                    finish.transform.rotation = Quaternion.Euler(0f, angle, 0f);
                }
                Repaint();
            }

            Rect left = new Rect(row.xMax - 82, row.y + 3, 38, row.height - 6);
            Rect right = new Rect(row.xMax - 40, row.y + 3, 38, row.height - 6);
            if (Button(left, "−90°", null, CCard, CText, 11, false))
            {
                if (finish.independentRotation)
                {
                    Undo.RecordObject(finish, "Finish'i sola döndür");
                    finish.rotationY -= 90f;
                }
                else
                {
                    Undo.RecordObject(finish.transform, "Finish'i sola döndür");
                    finish.transform.Rotate(0f, -90f, 0f, Space.World);
                }
                Repaint();
            }
            if (Button(right, "+90°", null, CCard, CText, 11, false))
            {
                if (finish.independentRotation)
                {
                    Undo.RecordObject(finish, "Finish'i sağa döndür");
                    finish.rotationY += 90f;
                }
                else
                {
                    Undo.RecordObject(finish.transform, "Finish'i sağa döndür");
                    finish.transform.Rotate(0f, 90f, 0f, Space.World);
                }
                Repaint();
            }
        }

        // =====================================================================
        // ROAM AREAS UI
        // =====================================================================
        void RoamAreasUI()
        {
            if (_root == null) return;

            var markers = new System.Collections.Generic.List<RoamAreaMarker>();
            foreach (Transform c in _root.transform)
            {
                var m = c.GetComponent<RoamAreaMarker>();
                if (m != null) markers.Add(m);
            }

            for (int i = 0; i < markers.Count; i++)
            {
                var m = markers[i];
                bool active = (_activeRoamIdx == i);
                Rect row = GUILayoutUtility.GetRect(10, 36, GUILayout.ExpandWidth(true));

                if (active) EditorGUI.DrawRect(row, new Color(0.2f, 0.5f, 0.8f, 0.3f));

                int carCount = m.carIds != null ? m.carIds.Count : 0;
                string info = $"Alan {i + 1} — {m.areaSize.x:F0}×{m.areaSize.z:F0} — {carCount} araç";
                GUI.Label(new Rect(row.x + 8, row.y, row.width - 90, row.height), info, Txt(12, active, CText));

                // Seç butonu
                if (GUI.Button(new Rect(row.xMax - 80, row.y + 4, 36, row.height - 8), active ? "●" : "○", Txt(14, false, CText)))
                {
                    _activeRoamIdx = active ? -1 : i;
                    if (!active)
                    {
                        _sel = m.transform;
                        tool = ETool.Move;
                        FrameSelected();
                    }
                    Repaint();
                }

                // Sil butonu
                if (GUI.Button(new Rect(row.xMax - 38, row.y + 4, 32, row.height - 8), "✕", Txt(14, false, CRed)))
                {
                    if (EditorUtility.DisplayDialog("Roam Alanı Sil", $"Alan {i + 1} silinecek. Emin misin?", "Evet", "Vazgeç"))
                    {
                        Undo.DestroyObjectImmediate(m.gameObject);
                        if (_activeRoamIdx == i) _activeRoamIdx = -1;
                        else if (_activeRoamIdx > i) _activeRoamIdx--;
                        Repaint();
                        return;
                    }
                }

                GUILayout.Space(2);
            }

            GUILayout.Space(6);

            // Yeni roam alanı ekle
            if (LButton("+ Yeni Roam Alanı", null, CAccent, Color.white, 32))
            {
                var go = new GameObject("RoamArea_" + markers.Count);
                go.transform.SetParent(_root.transform);
                go.transform.position = Vector3.zero;
                var marker = go.AddComponent<RoamAreaMarker>();
                marker.areaSize = new Vector3(20f, 0f, 20f);
                Undo.RegisterCreatedObjectUndo(go, "Yeni Roam Alanı");
                _activeRoamIdx = markers.Count;
                _sel = go.transform;
                tool = ETool.Move;
                FrameSelected();
                Repaint();
            }

            // Aktif alan ayarları
            if (_activeRoamIdx >= 0 && _activeRoamIdx < markers.Count)
            {
                var active = markers[_activeRoamIdx];
                GUILayout.Space(8);
                EditorGUI.DrawRect(GUILayoutUtility.GetRect(10, 1, GUILayout.ExpandWidth(true)), CLine);
                GUILayout.Space(6);
                GUILayout.Label($"Alan {_activeRoamIdx + 1} Ayarları", Txt(13, true, CText));
                GUILayout.Space(4);

                // Alan boyutu
                Rect sRow = FieldRow("Alan Boyutu (X × Z)", "grid9");
                float shw = (sRow.width - 22) / 2f;
                float newX = Mathf.Max(2f, FloatBox(new Rect(sRow.x, sRow.y, shw, sRow.height), active.areaSize.x));
                var xs = Txt(13, true, CDim); xs.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(sRow.x + shw, sRow.y, 22, sRow.height), "×", xs);
                float newZ = Mathf.Max(2f, FloatBox(new Rect(sRow.x + shw + 22, sRow.y, shw, sRow.height), active.areaSize.z));
                if (newX != active.areaSize.x || newZ != active.areaSize.z)
                {
                    Undo.RecordObject(active, "Roam Boyut");
                    active.areaSize = new Vector3(newX, 0f, newZ);
                }

                GUILayout.Space(6);

                // Araç listesi
                GUILayout.Label("Araçlar:", Txt(12, false, CDim));
                if (active.carIds == null) active.carIds = new System.Collections.Generic.List<string>();

                for (int ci = 0; ci < active.carIds.Count; ci++)
                {
                    Rect cr = GUILayoutUtility.GetRect(10, 28, GUILayout.ExpandWidth(true));
                    string guid = active.carIds[ci];
                    string cLabel = "(boş)";
                    if (!string.IsNullOrEmpty(guid))
                    {
                        string ap = AssetDatabase.GUIDToAssetPath(guid);
                        if (!string.IsNullOrEmpty(ap))
                        {
                            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(ap);
                            cLabel = pf != null ? pf.name : guid;
                        }
                        else cLabel = guid;
                    }
                    GUI.Label(new Rect(cr.x + 8, cr.y, cr.width - 50, cr.height), $"{ci + 1}. {cLabel}", Txt(11, false, CText));

                    // Araç sil
                    if (GUI.Button(new Rect(cr.xMax - 38, cr.y + 2, 32, cr.height - 4), "✕", Txt(12, false, CRed)))
                    {
                        Undo.RecordObject(active, "Araç Sil");
                        active.carIds.RemoveAt(ci);
                        Repaint();
                        return;
                    }
                }

                GUILayout.Space(4);

                // Araç ekle (drag & drop)
                GUILayout.Label("Araç prefab sürükle:", Txt(11, false, CDim));
                Rect dropArea = GUILayoutUtility.GetRect(10, 36, GUILayout.ExpandWidth(true));
                EditorGUI.DrawRect(dropArea, CCard);
                GUI.Label(dropArea, "Buraya araç prefab sürükle", Txt(12, false, CDim));

                if (dropArea.Contains(Event.current.mousePosition))
                {
                    if (Event.current.type == EventType.DragUpdated)
                    {
                        DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                        Event.current.Use();
                    }
                    else if (Event.current.type == EventType.DragPerform)
                    {
                        DragAndDrop.AcceptDrag();
                        bool added = false;
                        // Sol panelden sürükleme (GenericData)
                        string dragGuid = DragAndDrop.GetGenericData(DragKey) as string;
                        if (!string.IsNullOrEmpty(dragGuid))
                        {
                            string dp = AssetDatabase.GUIDToAssetPath(dragGuid);
                                if (!string.IsNullOrEmpty(dp) && dp.EndsWith(".prefab"))
                            {
                                if (active.carIds == null) active.carIds = new System.Collections.Generic.List<string>();
                                active.carIds.Add(dragGuid);
                                added = true;
                                    }
                            DragAndDrop.SetGenericData(DragKey, null);
                        }
                        // Project panelden sürükleme (objectReferences)
                        if (!added)
                        {
                            foreach (var obj in DragAndDrop.objectReferences)
                            {
                                if (obj is GameObject go)
                                {
                                    string gPath = AssetDatabase.GetAssetPath(go);
                                    if (!string.IsNullOrEmpty(gPath) && gPath.EndsWith(".prefab"))
                                    {
                                        if (active.carIds == null) active.carIds = new System.Collections.Generic.List<string>();
                                        active.carIds.Add(AssetDatabase.AssetPathToGUID(gPath));
                                        added = true;
                                        break;
                                    }
                                }
                            }
                        }
                        if (added) Repaint();
                        Event.current.Use();
                    }
                }

                GUILayout.Space(6);
            }
        }

        // =====================================================================
        // ROAM AREAS VIEWPORT DRAWING
        // =====================================================================
        void DrawRoamAreas()
        {
            if (_root == null) return;
            int roamIdx = 0;
            foreach (Transform c in _root.transform)
            {
                var marker = c.GetComponent<RoamAreaMarker>();
                if (marker == null) continue;

                bool active = (roamIdx == _activeRoamIdx);

                // Alan kutusu — belirgin renkler
                Color fillCol = active ? new Color(0f, 0.8f, 0.4f, 0.25f) : new Color(0f, 0.6f, 1f, 0.15f);
                Color wireCol = active ? new Color(0f, 1f, 0.5f, 1f) : new Color(0.2f, 0.7f, 1f, 0.7f);

                float hx = marker.areaSize.x * 0.5f, hz = marker.areaSize.z * 0.5f;
                Vector3 p = marker.transform.position;
                float y = p.y + 0.08f;

                Vector3[] verts = new Vector3[]
                {
                    new Vector3(p.x - hx, y, p.z - hz),
                    new Vector3(p.x + hx, y, p.z - hz),
                    new Vector3(p.x + hx, y, p.z + hz),
                    new Vector3(p.x - hx, y, p.z + hz),
                };
                Handles.DrawSolidRectangleWithOutline(verts, fillCol, wireCol);

                // Kenar çizgileri (daha kalın)
                Handles.color = wireCol;
                Handles.DrawLine(verts[0], verts[1], 2f);
                Handles.DrawLine(verts[1], verts[2], 2f);
                Handles.DrawLine(verts[2], verts[3], 2f);
                Handles.DrawLine(verts[3], verts[0], 2f);

                // Çapraz çizgiler (alanı belli etmek için)
                Color crossCol = new Color(wireCol.r, wireCol.g, wireCol.b, wireCol.a * 0.3f);
                Handles.color = crossCol;
                Handles.DrawDottedLine(verts[0], verts[2], 4f);
                Handles.DrawDottedLine(verts[1], verts[3], 4f);

                // Merkez nokta
                Handles.color = wireCol;
                float dotSize = 0.3f;
                Handles.DrawSolidDisc(new Vector3(p.x, y + 0.01f, p.z), Vector3.up, dotSize);

                // Etiket
                var labelStyle = new GUIStyle(GUI.skin.label);
                labelStyle.normal.textColor = wireCol;
                labelStyle.fontStyle = FontStyle.Bold;
                labelStyle.fontSize = 14;
                Handles.Label(new Vector3(p.x - hx + 0.3f, y + 0.5f, p.z + hz - 0.3f), $"Roam {roamIdx + 1}  ({marker.areaSize.x:F0}×{marker.areaSize.z:F0})", labelStyle);

                roamIdx++;
            }
        }

        void DrawFuelStation()
        {
            if (!fuelEnabled) return;
            bool foundStation = false;
            Vector3 stationPosition = Vector3.zero;
            if (_root != null)
                foreach (Transform child in _root.transform)
                {
                    var tag = child.GetComponent<LevelTag>();
                    if (tag != null && tag.category == LevelTag.Category.Station)
                    { stationPosition = child.position; foundStation = true; break; }
                }
            if (!foundStation) return;
            Vector3 p = stationPosition + Vector3.up * 0.12f;
            Handles.color = new Color(1f, 0.65f, 0.05f, 0.22f);
            Handles.DrawSolidDisc(p, Vector3.up, Mathf.Max(1f, fuelStationRadius));
            Handles.color = new Color(1f, 0.72f, 0.1f, 0.95f);
            Handles.DrawWireDisc(p, Vector3.up, Mathf.Max(1f, fuelStationRadius));
            Handles.DrawSolidDisc(p, Vector3.up, 0.45f);
            var style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 13, normal = { textColor = new Color(1f, 0.75f, 0.2f) } };
            Handles.Label(p + Vector3.up * 0.5f, "FUEL STATION", style);
        }

        void FuelSettings()
        {
            GUILayout.Space(8);
            fuelEnabled = EditorGUILayout.Toggle("Fuel System", fuelEnabled);
            GUI.enabled = fuelEnabled;
            fuelDurationMinutes = Mathf.Max(0.1f, EditorGUILayout.FloatField("Tank Duration (min)", fuelDurationMinutes));
            refuelDurationSeconds = Mathf.Clamp(EditorGUILayout.FloatField("Refuel Time (sec)", refuelDurationSeconds), 10f, 15f);
            fuelWarningSeconds = Mathf.Max(0f, EditorGUILayout.FloatField("Low Fuel Warning (sec)", fuelWarningSeconds));
            fuelStationRadius = Mathf.Max(1f, EditorGUILayout.FloatField("Station Radius (m)", fuelStationRadius));
            EditorGUILayout.HelpBox("Add your gas station prefab to the level and set its LevelTag category to Station. Stop within the shown radius to refuel.", MessageType.Info);
            GUI.enabled = true;
        }

        void ObjectSettings()
        {
            if (_sel == null)
            {
                GUILayout.Space(8);
                GUILayout.Label("Viewport'ta bir obje seç.", Txt(13, false, CDim));
                return;
            }
            if (_selection.Count > 1)
            {
                GUILayout.Space(8);
                GUILayout.Label(_selection.Count + " obje seçili", Txt(15, true, CText));
                GUILayout.Space(4);
                GUILayout.Label("Taşımak için sürükle. Shift+tık ekle/çıkar.", Txt(11, false, CDim));
                GUILayout.Space(10);
                Rect mrow = GUILayoutUtility.GetRect(10, 38, GUILayout.ExpandWidth(true));
                float mbw = (mrow.width - 8) / 2f;
                if (Button(new Rect(mrow.x, mrow.y, mbw, mrow.height), "Kopyala", "copy", CCard, CText, 13, true, "Ctrl+D")) Duplicate();
                if (Button(new Rect(mrow.x + mbw + 8, mrow.y, mbw, mrow.height), "Sil", "trash", CRed, Color.white, 13, true)) DeleteSelected();
                return;
            }
            var t = _sel;
            var it = t.GetComponent<LevelItem>();
            var lp = t.GetComponent<LevelPoint>();
            bool isPoint = lp != null && it == null;
            // Park_Yeri aynı GameObject üzerinde Finish marker'ı taşır. Bu panel
            // prefabı düzenlerken Transform rotasyonunu, Finish yönü ise Level
            // Settings'teki ayrı kontrolleri kullanmalı.
            bool independentFinishRotation = isPoint && lp.type == LevelPoint.PointType.Finish && lp.independentRotation;
            GameObject prefab = it != null ? AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(it.id)) : null;

            Rect card = GUILayoutUtility.GetRect(10, 100, GUILayout.ExpandWidth(true));
            RRect(card, CSection, Rad);
            Rect pv = new Rect(card.x + 10, card.y + 10, 80, 80);
            RRect(pv, CCard, Rad);
            var tex = prefab != null ? Preview(prefab) : null;
            if (tex != null) GUI.DrawTexture(Inset(pv, 4), tex, ScaleMode.ScaleToFit);
            else if (isPoint) Icon(Inset(pv, 20), lp.type == LevelPoint.PointType.Start ? "flag" : "checker", lp.type == LevelPoint.PointType.Start ? CGreen : CYellow);
            GUI.Label(new Rect(pv.xMax + 12, card.y + 12, card.width - 112, 22), t.name, Txt(14, true, CText));
            var ps = Txt(11, false, CDim); ps.wordWrap = true;
            GUI.Label(new Rect(pv.xMax + 12, card.y + 36, card.width - 112, 30), prefab != null ? AssetDatabase.GetAssetPath(prefab) : "Level noktası", ps);
            string cat = isPoint ? "Point" : (it != null ? it.category : "");
            if (!string.IsNullOrEmpty(cat)) Badge(new Rect(pv.xMax + 12, card.yMax - 30, 100, 20), cat, isPoint ? (lp.type == LevelPoint.PointType.Start ? CGreen : CYellow) : CatColor(cat));
            GUILayout.Space(12);

            EditorGUI.BeginChangeCheck();
            Vector3 pos = Vec3Row("Position", t.position);
            Vector3 rot = Vec3Row("Rotation", independentFinishRotation ? new Vector3(0f, lp.rotationY, 0f) : t.eulerAngles);
            Vector3 scl = isPoint ? t.localScale : Vec3Row("Scale", t.localScale);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(t, "Transform");
                t.position = pos;
                if (independentFinishRotation) { Undo.RecordObject(lp, "Finish rotation"); lp.rotationY = rot.y; }
                else t.eulerAngles = rot;
                t.localScale = scl;
            }

            if (lp != null)
            {
                Rect sf = FieldRow(it != null ? "Finish alanı (En x Boy)" : "Boyut (En x Boy)", "grid9");
                float hw = (sf.width - 22) / 2f;
                EditorGUI.BeginChangeCheck();
                float sx = FloatBox(new Rect(sf.x, sf.y, hw, sf.height), lp.size.x);
                var xs = Txt(13, true, CDim); xs.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(sf.x + hw, sf.y, 22, sf.height), "x", xs);
                float sz = FloatBox(new Rect(sf.x + hw + 22, sf.y, hw, sf.height), lp.size.z);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(lp, "Boyut");
                    lp.size = new Vector3(Mathf.Max(0.3f, sx), lp.size.y, Mathf.Max(0.3f, sz));
                }
            }

            GUILayout.Space(10);
            Rect row = GUILayoutUtility.GetRect(10, 38, GUILayout.ExpandWidth(true));
            int n = isPoint ? 1 : 3;
            float bw = (row.width - (n - 1) * 8) / n;
            if (Button(new Rect(row.x, row.y, bw, row.height), "Y +90°", "rotate", CCard, CText, 12, false))
            {
                if (independentFinishRotation) { Undo.RecordObject(lp, "Finish rotation"); lp.rotationY += 90f; }
                else { Undo.RecordObject(t, "Döndür"); t.Rotate(0f, 90f, 0f, Space.World); }
            }
            if (!isPoint)
            {
                if (Button(new Rect(row.x + bw + 8, row.y, bw, row.height), "Scale 1", "scale", CCard, CText, 12, false))
                { Undo.RecordObject(t, "Ölçek"); t.localScale = Vector3.one; }
                if (Button(new Rect(row.x + 2 * (bw + 8), row.y, bw, row.height), "Kopyala", "copy", CCard, CText, 12, false, "Ctrl+D")) Duplicate();
            }
            if (!isPoint)
            {
                GUILayout.Space(12);
                GUILayout.Label("DİZİ KOPYALA", Txt(12, true, CDim));
                GUILayout.Space(2);

                // Eksen (X / Z)
                Rect axr = GUILayoutUtility.GetRect(10, 34, GUILayout.ExpandWidth(true));
                float axw = (axr.width - 8) / 2f;
                if (Button(new Rect(axr.x, axr.y, axw, axr.height), "X ekseni", null, _arrAxisX ? CAccent : CCard, _arrAxisX ? Color.white : CText, 12, _arrAxisX)) _arrAxisX = true;
                if (Button(new Rect(axr.x + axw + 8, axr.y, axw, axr.height), "Z ekseni", null, !_arrAxisX ? CAccent : CCard, !_arrAxisX ? Color.white : CText, 12, !_arrAxisX)) _arrAxisX = false;

                // Adet + Aralık
                Rect cr = FieldRow("Adet (kaç kopya)", "copy");
                _arrCount = Mathf.Max(1, IntBox(cr, _arrCount));
                Rect dr = FieldRow("Aralık (m, merkez-merkez)", "move");
                _arrSpacing = FloatBox(dr, _arrSpacing);

                Rect gbr = GUILayoutUtility.GetRect(10, 38, GUILayout.ExpandWidth(true));
                if (Button(gbr, "Çoğalt  (" + _arrCount + "x " + (_arrAxisX ? "X" : "Z") + ")", "copy", CGreen, Color.white, 13, true))
                    ArrayDuplicate(t, _arrAxisX, _arrCount, _arrSpacing);
            }

            GUILayout.Space(8);
            if (LButton("Sil", "trash", CRed, Color.white, 38)) DeleteSelected();
        }

        // =====================================================================
        // LEVELS & SETTINGS SEKMELERİ
        // =====================================================================
        void DrawLevelsTab(Rect r)
        {
            EditorGUI.DrawRect(r, CPanel);
            Rect inner = new Rect(r.x + 32, r.y + 28, Mathf.Min(900, r.width - 64), r.height - 56);
            GUILayout.BeginArea(inner);
            GUILayout.Label("Levels", Txt(20, true, CText));
            GUILayout.Space(14);
            Rect br = GUILayoutUtility.GetRect(10, 42, GUILayout.ExpandWidth(true));
            if (Button(new Rect(br.x, br.y, 170, br.height), "Yeni Level", "plus", CAccent, Color.white, 14, true)) NewLevel();
            if (Button(new Rect(br.x + 180, br.y, 170, br.height), "Farklı Kaydet", "save", CCard, CText, 14, true)) SaveLevel(true);
            GUILayout.Space(18);

            string[] files = Directory.Exists(LevelsDir) ? Directory.GetFiles(LevelsDir, "*.json") : new string[0];
            System.Array.Sort(files, NaturalFileCompare);
            if (files.Length == 0) GUILayout.Label("Henüz kayıtlı level yok.", Txt(13, false, CDim));

            _levelsScroll = GUILayout.BeginScrollView(_levelsScroll, GUIStyle.none, GUI.skin.verticalScrollbar);
            string cur = string.IsNullOrEmpty(currentPath) ? "" : Path.GetFullPath(currentPath);
            foreach (var f in files)
            {
                bool isCur = Path.GetFullPath(f) == cur;
                Rect row = GUILayoutUtility.GetRect(10, 58, GUILayout.ExpandWidth(true));
                RRect(row, CCard, 10);
                if (isCur) RFrame(row, CAccent, 10, 2f);
                Icon(new Rect(row.x + 16, row.y + 17, 24, 24), "levels", isCur ? CAccent : CDim);

                if (_renamePath == f)
                {
                    Rect rf = new Rect(row.x + 54, row.y + 14, row.width - 54 - 196, 30);
                    RRect(rf, CInput, 6); RFrame(rf, CLine, 6, 1f);
                    GUI.SetNextControlName("renameField");
                    _renameBuf = EditorGUI.TextField(Inset(rf, 6), _renameBuf, FieldStyle());
                    if (Button(new Rect(row.xMax - 184, row.y + 11, 92, 36), "Kaydet", null, CAccent, Color.white, 13, true)) DoRename(f);
                    if (Button(new Rect(row.xMax - 86, row.y + 11, 74, 36), "Vazgeç", null, CCard, CText, 13, true)) _renamePath = null;
                }
                else
                {
                    GUI.Label(new Rect(row.x + 54, row.y + 9, row.width - 420, 22), Path.GetFileNameWithoutExtension(f), Txt(15, true, CText));
                    GUI.Label(new Rect(row.x + 54, row.y + 31, row.width - 420, 18), isCur ? "Şu an açık" : File.GetLastWriteTime(f).ToString("dd.MM.yyyy  HH:mm"), Txt(11, false, isCur ? CAccent : CDim));

                    float bx = row.xMax - 12;
                    Rect bSil = new Rect(bx - 70, row.y + 11, 70, 36); bx = bSil.x - 6;
                    Rect bAd  = new Rect(bx - 104, row.y + 11, 104, 36); bx = bAd.x - 6;
                    Rect bKop = new Rect(bx - 96, row.y + 11, 96, 36); bx = bKop.x - 6;
                    Rect bAc  = new Rect(bx - 76, row.y + 11, 76, 36);
                    if (Button(bAc, "Aç", "edit", CAccent, Color.white, 12, true)) OpenLevel(f);
                    if (Button(bKop, "Kopyala", "copy", CCard, CText, 12, true)) DuplicateLevel(f);
                    if (Button(bAd, "Ad Değiştir", null, CCard, CText, 12, true)) { _renamePath = f; _renameBuf = Path.GetFileNameWithoutExtension(f); GUI.FocusControl("renameField"); }
                    if (Button(bSil, "Sil", "trash", CRed, Color.white, 12, true)) DeleteLevel(f);
                }
                GUILayout.Space(8);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static string ToAssetPath(string abs)
        {
            abs = abs.Replace("\\", "/");
            string dp = Application.dataPath.Replace("\\", "/");
            return abs.StartsWith(dp) ? "Assets" + abs.Substring(dp.Length) : abs;
        }

        int NextAvailableLevelNumber()
        {
            int max = 0;
            if (Directory.Exists(LevelsDir))
                foreach (var file in Directory.GetFiles(LevelsDir, "*.json"))
                    try
                    {
                        var data = JsonUtility.FromJson<LevelData>(File.ReadAllText(file));
                        if (data != null) max = Mathf.Max(max, data.levelNumber);
                    }
                    catch { }
            return max + 1;
        }

        void DuplicateLevel(string f)
        {
            string ap = ToAssetPath(f);
            string dst = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(Path.GetDirectoryName(ap), Path.GetFileNameWithoutExtension(ap) + " Copy.json").Replace("\\", "/"));
            try
            {
                var data = JsonUtility.FromJson<LevelData>(File.ReadAllText(f));
                if (data == null) throw new System.Exception("Level verisi okunamadı.");
                data.levelNumber = NextAvailableLevelNumber();
                data.levelName = (string.IsNullOrWhiteSpace(data.levelName) ? Path.GetFileNameWithoutExtension(f) : data.levelName) + " Copy";
                File.WriteAllText(Path.GetFullPath(dst), JsonUtility.ToJson(data, true));
                AssetDatabase.Refresh();
                LevelDatabaseBuilder.Rebuild();
                ShowNotification(new GUIContent("Kopyalandı: " + Path.GetFileNameWithoutExtension(dst)));
            }
            catch (System.Exception ex) { EditorUtility.DisplayDialog("Level kopyalanamadı", ex.Message, "Tamam"); }
        }

        void DeleteLevel(string f)
        {
            if (!EditorUtility.DisplayDialog("Seviyeyi Sil", Path.GetFileNameWithoutExtension(f) + " kalıcı olarak silinecek. Emin misin?", "Sil", "Vazgeç")) return;
            if (AssetDatabase.DeleteAsset(ToAssetPath(f)))
            {
                if (!string.IsNullOrEmpty(currentPath) && Path.GetFullPath(currentPath) == Path.GetFullPath(f)) currentPath = "";
                AssetDatabase.Refresh();
                LevelDatabaseBuilder.Rebuild();
            }
        }

        void DoRename(string f)
        {
            string newName = _renameBuf.Trim();
            _renamePath = null;
            if (string.IsNullOrEmpty(newName)) return;
            string ap = ToAssetPath(f);
            string err = AssetDatabase.RenameAsset(ap, newName);
            if (!string.IsNullOrEmpty(err)) { EditorUtility.DisplayDialog("Ad değiştirilemedi", err, "Tamam"); return; }
            string newPath = Path.Combine(Path.GetDirectoryName(f), newName + ".json");
            try
            {
                var data = JsonUtility.FromJson<LevelData>(File.ReadAllText(newPath));
                if (data != null) { data.levelName = newName; File.WriteAllText(newPath, JsonUtility.ToJson(data, true)); }
            }
            catch (System.Exception ex) { Debug.LogWarning("Level adı dosya adına eşitlenemedi: " + ex.Message); }
            if (!string.IsNullOrEmpty(currentPath) && Path.GetFullPath(currentPath) == Path.GetFullPath(f))
            { currentPath = newPath; levelName = newName; }
            AssetDatabase.Refresh();
            LevelDatabaseBuilder.Rebuild();
        }

        void DrawSettingsTab(Rect r)
        {
            EditorGUI.DrawRect(r, CPanel);
            Rect inner = new Rect(r.x + 32, r.y + 24, r.width - 64, r.height - 48);
            GUILayout.BeginArea(inner);
            GUILayout.Label("Settings", Txt(20, true, CText));
            GUILayout.Space(16);

            // Prefab klasörü
            SettingsCardTitle("Prefab Klasörü", "folder");
            GUILayout.Label("Bu klasördeki tüm prefablar otomatik listelenir ve önizlemeleri gösterilir.", Txt(12, false, CDim));
            GUILayout.Space(6);
            var curFolder = string.IsNullOrEmpty(PrefabFolder) ? null : AssetDatabase.LoadAssetAtPath<DefaultAsset>(PrefabFolder);
            Rect of = GUILayoutUtility.GetRect(10, 24, GUILayout.ExpandWidth(true));
            of.width -= 6;
            var picked = (DefaultAsset)EditorGUI.ObjectField(of, curFolder, typeof(DefaultAsset), false);
            if (picked != curFolder)
            {
                string p = picked != null ? AssetDatabase.GetAssetPath(picked) : "";
                if (p == "" || AssetDatabase.IsValidFolder(p)) { PrefabFolder = p; _lastFolder = "\0"; }
                else EditorUtility.DisplayDialog("Klasör değil", "Lütfen bir klasör seç.", "Tamam");
            }
            GUILayout.Space(22);

            // Oyun (Play Test)
            SettingsCardTitle("Oyun (Play Test)", "car");
            GUILayout.Label("Play Test'te S noktasında doğacak oyuncu aracı ve çarpınca Fail olacak engel layer'ı.", Txt(12, false, CDim));
            GUILayout.Space(6);
            var gs = GetOrCreateGameSettings();
            var car = (GameObject)EditorGUI.ObjectField(FieldRow("Oyuncu Aracı", "car"), gs.playerCar, typeof(GameObject), false);
            string layer = TextBox(FieldRow("Engel Layer"), gs.obstacleLayer);
            if (car != gs.playerCar || layer != gs.obstacleLayer)
            {
                gs.playerCar = car; gs.obstacleLayer = layer;
                EditorUtility.SetDirty(gs); AssetDatabase.SaveAssets();
            }
            GUILayout.Space(6);
            var scenePath = EditorPrefs.GetString(GameSceneKey, "");
            var curScene = string.IsNullOrEmpty(scenePath) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
            var pickedScene = (SceneAsset)EditorGUI.ObjectField(FieldRow("Game Sahnesi", "layers"), curScene, typeof(SceneAsset), false);
            if (pickedScene != curScene) EditorPrefs.SetString(GameSceneKey, pickedScene != null ? AssetDatabase.GetAssetPath(pickedScene) : "");
            GUILayout.Label("Play Test bu sahneyi açar (sabit zemin burada durur). Boş bırakırsan boş sahnede oynar.", Txt(11, false, CDim));
            GUILayout.Space(22);

            // Kategori
            SettingsCardTitle("Kategori Sistemi", "layers");
            GUILayout.Label("Prefablar sol panelde bu kurala göre gruplanır; kategori JSON'a da yazılır (oyun hangi objenin araç, yol, çevre olduğunu bilir).", Txt(12, false, CDim));
            GUILayout.Space(8);
            catMode = (ECatMode)PopupBox(GUILayoutUtility.GetRect(10, 36, GUILayout.ExpandWidth(true)), (int)catMode, CatModeOpts);
            GUILayout.Space(8);
            var info = Txt(12, false, CText); info.wordWrap = true; info.richText = true;
            GUILayout.Label(
                "<b>1. LevelTag</b> — Prefabın köküne <b>LevelTag</b> bileşeni ekle, kategoriyi seç (Vehicle, Road, Environment, Parking, Decor, Sign, Obstacle, Custom).\n" +
                "<b>2. Layer</b> — LevelTag yoksa prefabın <b>Layer adı</b> kullanılır (Default hariç).\n" +
                "<b>3. Klasör</b> — İkisi de yoksa alt klasör adı kullanılır.", info);
            GUILayout.Space(10);
            Rect lb = GUILayoutUtility.GetRect(10, 38, GUILayout.Width(300));
            if (Button(lb, "Önerilen Layer'ları Oluştur", "plus", CCard, CText, 13, true,
                "Vehicle, Road, Environment, Parking, Decor, Sign, Obstacles layer'larını ekler (varsa atlar)"))
                CreateSuggestedLayers();
            GUILayout.Space(22);

            // Görünüm
            SettingsCardTitle("Görünüm", "eye");
            groundColor = ColorRow("Zemin Rengi", groundColor);
            backgroundColor = ColorRow("Arka Plan", backgroundColor);
            GUILayout.Space(16);
            GUILayout.Label("Viewport'taki level otomatik saklanır (pencere kapanınca / derlemede kaybolmaz). Kalıcı kayıt için Save Level.", Txt(12, false, CDim));
            GUILayout.EndArea();
        }

        void SettingsCardTitle(string title, string icon)
        {
            Rect r = GUILayoutUtility.GetRect(10, 30, GUILayout.ExpandWidth(true));
            Icon(new Rect(r.x, r.y + 5, 20, 20), icon, CAccent);
            GUI.Label(new Rect(r.x + 30, r.y, r.width - 30, r.height), title, Txt(15, true, CText));
        }

        void CreateSuggestedLayers()
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (asset.Length == 0) return;
            var tm = new SerializedObject(asset[0]);
            var layers = tm.FindProperty("layers");
            var added = new List<string>();
            foreach (var name in SuggestedLayers)
            {
                bool exists = false;
                for (int i = 0; i < layers.arraySize; i++) if (layers.GetArrayElementAtIndex(i).stringValue == name) { exists = true; break; }
                if (exists) continue;
                for (int i = 8; i < layers.arraySize; i++)
                {
                    var sp = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(sp.stringValue)) { sp.stringValue = name; added.Add(name); break; }
                }
            }
            tm.ApplyModifiedProperties();
            _lastFolder = "\0";
            ShowNotification(new GUIContent(added.Count > 0 ? "Eklendi: " + string.Join(", ", added) : "Tüm layer'lar zaten var"));
        }

        // =====================================================================
        // OBJE İŞLEMLERİ
        // =====================================================================
        string ResolveCategory(GameObject pf, string folderCat)
        {
            if (pf == null) return folderCat;
            if (catMode == ECatMode.Auto)
            {
                var tag = pf.GetComponent<LevelTag>();
                if (tag != null) return tag.CategoryName;
            }
            if (catMode != ECatMode.Folder)
            {
                string ln = LayerMask.LayerToName(pf.layer);
                if (!string.IsNullOrEmpty(ln) && ln != "Default") return ln;
                if (catMode == ECatMode.Layer) return "Diğer";
            }
            return folderCat;
        }

        void Place(string guid, Vector3 pos)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (prefab == null || !_ready) return;

            var go = PrefabUtility.InstantiatePrefab(prefab, _root.transform) as GameObject;
            if (go == null) go = Instantiate(prefab, _root.transform);
            go.name = prefab.name;
            go.transform.SetPositionAndRotation(new Vector3(pos.x, prefab.transform.position.y, pos.z), prefab.transform.rotation);
            go.transform.localScale = prefab.transform.localScale;

            var item = go.GetComponent<LevelItem>();
            if (item == null) item = go.AddComponent<LevelItem>();
            item.id = guid;
            item.category = _byGuid.TryGetValue(guid, out var pr) ? pr.category : ResolveCategory(prefab, "Genel");
            Undo.RegisterCreatedObjectUndo(go, "Yerleştir");

            if (IsParkingPrefab(go.transform))
            {
                var finish = FindPoint(LevelPoint.PointType.Finish);
                if (finish != null && finish.transform != go.transform && !IsParkingPrefab(finish.transform))
                {
                    Vector3 snappedPosition = new Vector3(finish.transform.position.x, go.transform.position.y, finish.transform.position.z);
                    go.transform.position = snappedPosition;
                    Vector3 finishSize = finish.size;
                    float finishRotation = finish.independentRotation ? finish.rotationY : finish.transform.eulerAngles.y;

                    if (finish.GetComponent<LevelItem>() == null) Undo.DestroyObjectImmediate(finish.gameObject);
                    else Undo.DestroyObjectImmediate(finish);
                    AttachFinishToParking(go.transform, finishSize, finishRotation, true);
                }
            }

            SetSel(go.transform);
            rightTab = 1;
            if (tool == ETool.Delete) tool = ETool.Select;
            Repaint();
        }

        // ---- çoklu seçim yardımcıları ----
        void ClearSel() { _selection.Clear(); _sel = null; }
        void SetSel(Transform t) { _selection.Clear(); if (t != null) _selection.Add(t); _sel = t; }
        void ToggleSel(Transform t)
        {
            if (t == null) return;
            if (_selection.Remove(t)) _sel = _selection.Count > 0 ? _selection[_selection.Count - 1] : null;
            else { _selection.Add(t); _sel = t; }
        }
        void PruneSel()
        {
            _selection.RemoveAll(x => x == null);
            if (_sel == null || !_selection.Contains(_sel)) _sel = _selection.Count > 0 ? _selection[_selection.Count - 1] : null;
        }
        void RecordSelStart()
        {
            _selStart.Clear();
            for (int i = 0; i < _selection.Count; i++) _selStart.Add(_selection[i] != null ? _selection[i].position : Vector3.zero);
        }

        void BeginTransformUndo(string label)
        {
            Undo.IncrementCurrentGroup();
            _undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            foreach (var t in _selection)
            {
                if (t == null) continue;
                Undo.RegisterCompleteObjectUndo(t, label);
                var point = t.GetComponent<LevelPoint>();
                if (point != null) Undo.RegisterCompleteObjectUndo(point, label);
            }
        }

        void MoveSelectionBy(Vector3 delta)
        {
            for (int i = 0; i < _selection.Count && i < _selStart.Count; i++)
            {
                var t = _selection[i];
                if (t == null) continue;
                Vector3 sp = _selStart[i];
                t.position = new Vector3(sp.x + delta.x, sp.y, sp.z + delta.z);
            }
        }
        void ApplyMarquee(Vector2 end)
        {
            if (_root == null) return;
            Rect box = Rect.MinMaxRect(Mathf.Min(_marqueeStart.x, end.x), Mathf.Min(_marqueeStart.y, end.y),
                                       Mathf.Max(_marqueeStart.x, end.x), Mathf.Max(_marqueeStart.y, end.y));
            if (box.width < 4f && box.height < 4f) { if (!_marqueeAdd) ClearSel(); return; }  // minik = tık
            if (!_marqueeAdd) { _selection.Clear(); _sel = null; }
            foreach (Transform c in _root.transform)
            {
                if (c.GetComponent<LevelItem>() == null) continue;   // sadece objeler
                Vector2 sp = WorldToView(c.position);
                if (box.Contains(sp) && !_selection.Contains(c)) { _selection.Add(c); _sel = c; }
            }
            rightTab = 1;
        }
        void DrawMarquee()
        {
            Vector2 a = _marqueeStart, b = _marqueeCur;
            Rect r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            Handles.BeginGUI();
            EditorGUI.DrawRect(r, new Color(CAccent.r, CAccent.g, CAccent.b, 0.15f));
            RFrame(r, CAccent, 0, 1.6f);
            Handles.EndGUI();
        }

        void DeleteSelected()
        {
            PruneSel();
            if (_selection.Count == 0) return;
            var toDel = new List<Transform>(_selection);
            ClearSel();
            Undo.IncrementCurrentGroup();
            int grp = Undo.GetCurrentGroup();
            foreach (var d in toDel) if (d != null) Undo.DestroyObjectImmediate(d.gameObject);
            Undo.CollapseUndoOperations(grp);
            Repaint();
        }

        Transform CreateItem(string id, Vector3 pos, Quaternion rot, Vector3 scale, string category)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
            if (prefab == null || !_ready) return null;
            var go = PrefabUtility.InstantiatePrefab(prefab, _root.transform) as GameObject;
            if (go == null) go = Instantiate(prefab, _root.transform);
            go.name = prefab.name;
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            var item = go.GetComponent<LevelItem>();
            if (item == null) item = go.AddComponent<LevelItem>();
            item.id = id; item.category = category;
            Undo.RegisterCreatedObjectUndo(go, "Oluştur");
            return go.transform;
        }

        void Duplicate()
        {
            PruneSel();
            if (_selection.Count == 0) return;
            var src = new List<Transform>(_selection);
            var copies = new List<Transform>();
            Vector3 off = new Vector3(1f, 0f, -1f);
            Undo.IncrementCurrentGroup();
            int grp = Undo.GetCurrentGroup();
            foreach (var s in src)
            {
                if (s == null) continue;
                var it = s.GetComponent<LevelItem>();
                if (it == null) continue;
                var c = CreateItem(it.id, s.position + off, s.rotation, s.localScale, it.category);
                if (c != null) copies.Add(c);
            }
            Undo.CollapseUndoOperations(grp);
            if (copies.Count > 0) { _selection.Clear(); _selection.AddRange(copies); _sel = copies[copies.Count - 1]; rightTab = 1; }
            Repaint();
        }

        // Seçili objeyi X veya Z ekseninde, verilen adet ve aralıkla çoğaltır (dizi).
        void ArrayDuplicate(Transform src, bool axisX, int count, float spacing)
        {
            if (src == null || count < 1 || !_ready) return;
            var it = src.GetComponent<LevelItem>();
            if (it == null) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(it.id));
            if (prefab == null) return;

            Vector3 basePos = src.position;
            Quaternion rot = src.rotation;
            Vector3 scl = src.localScale;
            Transform last = src;

            for (int i = 1; i <= count; i++)
            {
                var go = PrefabUtility.InstantiatePrefab(prefab, _root.transform) as GameObject;
                if (go == null) go = Instantiate(prefab, _root.transform);
                go.name = prefab.name;
                Vector3 off = axisX ? new Vector3(spacing * i, 0f, 0f) : new Vector3(0f, 0f, spacing * i);
                go.transform.SetPositionAndRotation(basePos + off, rot);
                go.transform.localScale = scl;
                var item = go.GetComponent<LevelItem>();
                if (item == null) item = go.AddComponent<LevelItem>();
                item.id = it.id;
                item.category = it.category;
                Undo.RegisterCreatedObjectUndo(go, "Dizi Kopyala");
                last = go.transform;
            }
            _sel = last;
            Repaint();
        }

        LevelPoint FindPoint(LevelPoint.PointType type)
        {
            if (_root == null) return null;
            foreach (var p in _root.GetComponentsInChildren<LevelPoint>(true)) if (p.type == type) return p;
            return null;
        }

        bool IsParkingPrefab(Transform t)
        {
            if (t == null) return false;
            var item = t.GetComponent<LevelItem>();
            if (item == null || string.IsNullOrEmpty(item.id)) return false;
            string path = AssetDatabase.GUIDToAssetPath(item.id);
            return string.Equals(Path.GetFileNameWithoutExtension(path), "Park_Yeri", System.StringComparison.OrdinalIgnoreCase);
        }

        Transform FindParkingPrefab(Vector3 nearPosition)
        {
            if (_sel != null && IsParkingPrefab(_sel)) return _sel;
            if (_root == null) return null;

            Transform best = null;
            float bestDistance = float.MaxValue;
            foreach (Transform child in _root.transform)
            {
                if (!IsParkingPrefab(child)) continue;
                Vector3 delta = child.position - nearPosition;
                delta.y = 0f;
                float distance = delta.sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; best = child; }
            }
            return best;
        }

        LevelPoint AttachFinishToParking(Transform parking, Vector3 size, float rotationY, bool withUndo)
        {
            if (parking == null) return null;
            var point = parking.GetComponent<LevelPoint>();
            if (point == null)
                point = withUndo ? Undo.AddComponent<LevelPoint>(parking.gameObject) : parking.gameObject.AddComponent<LevelPoint>();
            point.type = LevelPoint.PointType.Finish;
            point.size = size;
            point.independentRotation = true;
            point.rotationY = rotationY;
            return point;
        }

        LevelPoint CreatePoint(LevelPoint.PointType type, Vector3 pos, float rotY, bool alignParkingToPoint = false, bool withUndo = false)
        {
            if (type == LevelPoint.PointType.Finish)
            {
                Transform parking = FindParkingPrefab(pos);
                if (parking != null)
                {
                    // Finish konumunu Park_Yeri ile paylaş, dönüşünü bağımsız tut.
                    if (alignParkingToPoint)
                        parking.position = new Vector3(pos.x, parking.position.y, pos.z);
                    return AttachFinishToParking(parking, new Vector3(1.35f, 0.1f, 2f), rotY, withUndo);
                }
            }

            var go = new GameObject(type == LevelPoint.PointType.Start ? "StartPoint" : "FinishPoint");
            SceneManager.MoveGameObjectToScene(go, _root.scene);
            go.transform.SetParent(_root.transform, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rotY, 0f));
            var lp = go.AddComponent<LevelPoint>();
            lp.type = type;
            if (withUndo) Undo.RegisterCreatedObjectUndo(go, type == LevelPoint.PointType.Start ? "Start Point ekle" : "Finish Point ekle");
            return lp;
        }

        void ClearRoot(bool withUndo)
        {
            if (_root == null) return;
            _sel = null;
            for (int i = _root.transform.childCount - 1; i >= 0; i--)
            {
                var g = _root.transform.GetChild(i).gameObject;
                if (withUndo) Undo.DestroyObjectImmediate(g); else DestroyImmediate(g);
            }
            Repaint();
        }

        // =====================================================================
        // VERİ / KAYIT
        // =====================================================================
        LevelData BuildData()
        {
            var d = new LevelData
            {
                levelName = levelName, levelNumber = levelNumber, description = description,
                width = width, height = height,
                timeLimitOn = timeLimitOn, timeLimit = timeLimit,
                movingVehicles = movingVehicles, trafficSpeed = TrafficOpts[Mathf.Clamp(trafficSpeed, 0, 2)],
                showParkingTask = showParkingTask,
                parkingTask = (ParkingTaskType)Mathf.Clamp(parkingTask, 0, (int)ParkingTaskType.NoCollision),
                fuelEnabled = fuelEnabled, fuelDurationMinutes = fuelDurationMinutes,
                refuelDurationSeconds = refuelDurationSeconds, fuelWarningSeconds = fuelWarningSeconds,
                fuelStationPosition = fuelStationPosition, fuelStationRadius = fuelStationRadius,
                threeStarMaxTime = threeStarMaxTime, twoStarMaxTime = twoStarMaxTime,
                threeStarMaxCollisions = threeStarMaxCollisions, twoStarMaxCollisions = twoStarMaxCollisions,
                dailyChallenges = dailyChallenges != null ? new List<DailyChallengeData>(dailyChallenges) : new List<DailyChallengeData>()
            };
            if (_root == null) return d;
            foreach (Transform c in _root.transform)
            {
                var it = c.GetComponent<LevelItem>();
                var lp = c.GetComponent<LevelPoint>();
                if (it != null)
                {
                    string cat = it.category;
                    if (string.IsNullOrEmpty(cat))
                        cat = ResolveCategory(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(it.id)), "Genel");
                    d.items.Add(new LevelItemData { id = it.id, position = c.position, euler = c.eulerAngles, scale = c.localScale, category = cat });
                }
                if (lp != null)
                {
                    if (lp.type == LevelPoint.PointType.Start) { d.hasStart = true; d.startPos = c.position; d.startRot = c.eulerAngles.y; d.startSize = lp.size; }
                    else { d.hasFinish = true; d.finishPos = c.position; d.finishRot = lp.PointRotation.eulerAngles.y; d.finishSize = lp.size; }
                }
            }
            // Traffic Routes serialize
            d.trafficRoutes = new System.Collections.Generic.List<TrafficRouteData>();
            foreach (Transform c in _root.transform)
            {
                var marker = c.GetComponent<TrafficRouteMarker>();
                if (marker == null) continue;
                var rd = new TrafficRouteData { carId = marker.carId, waypoints = new System.Collections.Generic.List<Vector3>() };
                for (int w = 0; w < marker.transform.childCount; w++)
                    rd.waypoints.Add(marker.transform.GetChild(w).position);
                d.trafficRoutes.Add(rd);
            }
            // Roam Areas serialize
            d.roamAreas = new System.Collections.Generic.List<RoamAreaData>();
            foreach (Transform c in _root.transform)
            {
                var marker = c.GetComponent<RoamAreaMarker>();
                if (marker == null) continue;
                var ra = new RoamAreaData
                {
                    center = marker.transform.position,
                    size = marker.areaSize,
                    carIds = marker.carIds != null ? new System.Collections.Generic.List<string>(marker.carIds) : new System.Collections.Generic.List<string>()
                };
                d.roamAreas.Add(ra);
            }
            return d;
        }

        void ApplyData(LevelData d, bool applySettings)
        {
            if (d == null || !_ready) return;
            if (d.items == null) d.items = new List<LevelItemData>();
            if (d.trafficRoutes == null) d.trafficRoutes = new List<TrafficRouteData>();
            if (d.roamAreas == null) d.roamAreas = new List<RoamAreaData>();
            if (applySettings)
            {
                levelName = string.IsNullOrWhiteSpace(d.levelName) ? "Level " + Mathf.Max(1, d.levelNumber) : d.levelName;
                levelNumber = Mathf.Max(1, d.levelNumber); description = d.description ?? "";
                width = Mathf.Max(1, d.width); height = Mathf.Max(1, d.height);
                timeLimitOn = d.timeLimitOn; timeLimit = Mathf.Max(1f, d.timeLimit); movingVehicles = d.movingVehicles;
                int speedIndex = System.Array.IndexOf(TrafficOpts, d.trafficSpeed);
                trafficSpeed = speedIndex >= 0 ? speedIndex : 1;
            }
            showParkingTask = d.showParkingTask;
            bool hasFuelSettings = d.fuelDurationMinutes > 0f || d.refuelDurationSeconds > 0f || d.fuelWarningSeconds > 0f || d.fuelStationRadius > 0f;
            fuelEnabled = hasFuelSettings ? d.fuelEnabled : true;
            fuelDurationMinutes = Mathf.Max(0.1f, d.fuelDurationMinutes <= 0f ? 4f : d.fuelDurationMinutes);
            refuelDurationSeconds = Mathf.Clamp(d.refuelDurationSeconds <= 0f ? 12f : d.refuelDurationSeconds, 10f, 15f);
            fuelWarningSeconds = Mathf.Max(0f, d.fuelWarningSeconds);
            fuelStationPosition = d.fuelStationPosition;
            fuelStationRadius = Mathf.Max(1f, d.fuelStationRadius <= 0f ? 4f : d.fuelStationRadius);
            parkingTask = Mathf.Clamp((int)d.parkingTask, 0, (int)ParkingTaskType.NoCollision);
            bool hasMedalTargets = d.threeStarMaxTime > 0f;
            threeStarMaxTime = hasMedalTargets ? d.threeStarMaxTime : 25f;
            twoStarMaxTime = hasMedalTargets && d.twoStarMaxTime > 0f ? d.twoStarMaxTime : 50f;
            threeStarMaxCollisions = hasMedalTargets ? Mathf.Max(0, d.threeStarMaxCollisions) : 0;
            twoStarMaxCollisions = hasMedalTargets ? Mathf.Max(threeStarMaxCollisions, d.twoStarMaxCollisions) : 2;
            dailyChallenges = d.dailyChallenges != null ? new List<DailyChallengeData>(d.dailyChallenges) : new List<DailyChallengeData>();
            ClearRoot(false);
            foreach (var it in d.items)
            {
                if (it == null || string.IsNullOrEmpty(it.id)) continue;
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(it.id));
                if (pf == null) { Debug.LogWarning("Level Editor: prefab bulunamadı (" + it.id + ")"); continue; }
                var go = PrefabUtility.InstantiatePrefab(pf, _root.transform) as GameObject;
                if (go == null) go = Instantiate(pf, _root.transform);
                go.name = pf.name;
                go.transform.SetPositionAndRotation(it.position, Quaternion.Euler(it.euler));
                go.transform.localScale = it.scale == Vector3.zero ? Vector3.one : it.scale;
                var li = go.GetComponent<LevelItem>();
                if (li == null) li = go.AddComponent<LevelItem>();
                li.id = it.id;
                li.category = string.IsNullOrEmpty(it.category) ? ResolveCategory(pf, "Genel") : it.category;
            }
            if (d.hasStart) { var sp = CreatePoint(LevelPoint.PointType.Start, d.startPos, d.startRot); if (d.startSize != Vector3.zero) sp.size = d.startSize; }
            if (d.hasFinish) { var fp = CreatePoint(LevelPoint.PointType.Finish, d.finishPos, d.finishRot, true); if (d.finishSize != Vector3.zero) fp.size = d.finishSize; }
            // Traffic Routes deserialize
            if (d.trafficRoutes != null)
            {
                foreach (var rd in d.trafficRoutes)
                {
                    if (rd == null) continue;
                    var go = new GameObject("TrafficRoute");
                    go.transform.SetParent(_root.transform);
                    go.transform.position = Vector3.zero;
                    var marker = go.AddComponent<TrafficRouteMarker>();
                    marker.carId = rd.carId;
                    if (rd.waypoints != null)
                        foreach (var wp in rd.waypoints)
                            marker.AddWaypoint(wp);
                }
            }
            // Roam Areas deserialize
            if (d.roamAreas != null)
            {
                foreach (var ra in d.roamAreas)
                {
                    if (ra == null) continue;
                    var go = new GameObject("RoamArea");
                    go.transform.SetParent(_root.transform);
                    go.transform.position = ra.center;
                    var marker = go.AddComponent<RoamAreaMarker>();
                    marker.areaSize = ra.size;
                    marker.carIds = ra.carIds != null ? new System.Collections.Generic.List<string>(ra.carIds) : new System.Collections.Generic.List<string>();
                }
            }
            _activeRouteIdx = -1;
            _activeRoamIdx = -1;
            _placingWaypoint = false;
            _dragWPRouteIdx = -1; _dragWPIndex = -1;
            _sel = null;
            Repaint();
        }

        void SaveLevel(bool saveAs)
        {
            string path = currentPath;
            string levelsRoot = Path.GetFullPath(LevelsDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            bool pathIsInLevels = !string.IsNullOrEmpty(path) && Path.GetFullPath(path).StartsWith(levelsRoot, System.StringComparison.OrdinalIgnoreCase);
            if (saveAs || !pathIsInLevels || !File.Exists(path))
            {
                if (!Directory.Exists(LevelsDir)) Directory.CreateDirectory(LevelsDir);
                string assetPath = EditorUtility.SaveFilePanelInProject("Level Kaydet", levelName, "json", "Level dosyası Assets/_Project/Levels içine kaydedilecek.", "Assets/_Project/Levels");
                if (string.IsNullOrEmpty(assetPath)) return;
                assetPath = assetPath.Replace('\\', '/');
                if (!assetPath.StartsWith("Assets/_Project/Levels/", System.StringComparison.OrdinalIgnoreCase))
                {
                    EditorUtility.DisplayDialog("Geçersiz kayıt konumu", "Level dosyaları veritabanına otomatik eklenebilmesi için Assets/_Project/Levels klasörüne kaydedilmelidir.", "Tamam");
                    return;
                }
                path = Path.GetFullPath(assetPath);
            }
            var d = BuildData();
            if (string.IsNullOrWhiteSpace(d.levelName))
            {
                EditorUtility.DisplayDialog("Geçersiz Level Adı", "Level Name boş bırakılamaz.", "Tamam");
                return;
            }
            if (d.levelNumber < 1)
            {
                EditorUtility.DisplayDialog("Geçersiz Level Numarası", "Level Number en az 1 olmalı.", "Tamam");
                return;
            }
            foreach (var other in Directory.GetFiles(LevelsDir, "*.json"))
            {
                if (Path.GetFullPath(other) == Path.GetFullPath(path)) continue;
                try
                {
                    var existing = JsonUtility.FromJson<LevelData>(File.ReadAllText(other));
                    if (existing != null && existing.levelNumber == d.levelNumber)
                    {
                        EditorUtility.DisplayDialog("Level numarası kullanımda", $"Level {d.levelNumber} zaten '{Path.GetFileNameWithoutExtension(other)}' dosyasında kullanılıyor. Her level için farklı numara seç.", "Tamam");
                        return;
                    }
                }
                catch { /* bozuk diğer JSON dosyasını kaydetme kontrolünün dışında tut */ }
            }
            try { File.WriteAllText(path, JsonUtility.ToJson(d, true)); }
            catch (System.Exception ex) { EditorUtility.DisplayDialog("Level kaydedilemedi", ex.Message, "Tamam"); return; }
            string savedRelativePath = path.Substring(levelsRoot.Length).Replace('\\', '/');
            string savedAssetPath = "Assets/_Project/Levels/" + savedRelativePath;
            try
            {
                // Refresh yerine ilgili JSON'u eşzamanlı içe aktar; veritabanı taraması
                // yeni TextAsset'i aynı Save işlemi içinde kesin olarak görsün.
                AssetDatabase.ImportAsset(savedAssetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                RegisterAll(d);
                LevelDatabaseBuilder.Rebuild();

                var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>("Assets/_Project/Resources/LevelDatabase.asset");
                bool included = database != null && database.levels != null &&
                    database.levels.Exists(asset => asset != null && AssetDatabase.GetAssetPath(asset) == savedAssetPath);
                if (!included)
                {
                    Debug.LogError("Level kaydedildi fakat LevelDatabase'e eklenemedi: " + savedAssetPath);
                    EditorUtility.DisplayDialog("Veritabanı güncellenemedi", "Level dosyası kaydedildi ancak LevelDatabase listesinde bulunamadı. Araç Park > Level Veritabanını Güncelle komutunu çalıştır.", "Tamam");
                    return;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Veritabanı güncellenemedi", "Level dosyası kaydedildi ancak LevelDatabase güncellenirken hata oluştu:\n" + ex.Message, "Tamam");
                return;
            }

            currentPath = path;
            ShowNotification(new GUIContent("Kaydedildi: " + Path.GetFileName(path)));
        }

        void OpenLevel(string path)
        {
            LevelData d;
            try { d = JsonUtility.FromJson<LevelData>(File.ReadAllText(path)); }
            catch (System.Exception ex) { EditorUtility.DisplayDialog("Level açılamadı", ex.Message, "Tamam"); return; }
            if (d == null) { EditorUtility.DisplayDialog("Level açılamadı", "Dosyanın içeriği geçerli bir level değil.", "Tamam"); return; }
            if (d.levelNumber < 1 || string.IsNullOrWhiteSpace(d.levelName))
            { EditorUtility.DisplayDialog("Level açılamadı", "Level Name ve pozitif Level Number zorunludur.", "Tamam"); return; }
            if (d.items == null) d.items = new List<LevelItemData>();
            if (d.trafficRoutes == null) d.trafficRoutes = new List<TrafficRouteData>();
            if (d.roamAreas == null) d.roamAreas = new List<RoamAreaData>();
            ApplyData(d, true);
            currentPath = path;
            topTab = 1;
            FitLevel();
        }

        void NewLevel()
        {
            if (_root != null && _root.transform.childCount > 0 &&
                !EditorUtility.DisplayDialog("Yeni Level", "Viewport'taki kaydedilmemiş değişiklikler silinecek. Devam?", "Evet", "Vazgeç")) return;
            ClearRoot(false);
            levelNumber = NextAvailableLevelNumber(); levelName = "Level " + levelNumber; description = "";
            timeLimitOn = true; timeLimit = 150f; movingVehicles = 0; trafficSpeed = 1;
            showParkingTask = false;
            fuelEnabled = true; fuelDurationMinutes = 4f; refuelDurationSeconds = 12f;
            fuelWarningSeconds = 30f; fuelStationPosition = Vector3.zero; fuelStationRadius = 4f;
            parkingTask = (int)ParkingTaskType.AnyDirection;
            _activeRouteIdx = -1;
            _placingWaypoint = false;
            _dragWPRouteIdx = -1; _dragWPIndex = -1;
            currentPath = "";
            topTab = 1;
            FitLevel();
        }

        void PlayTest()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            var d = BuildData();
            RegisterAll(d);
            // Temiz bir sahnede oyna: açık sahneni kaydettirip boş sahne aç, Play'den sonra geri yükle
            var cur = EditorSceneManager.GetActiveScene();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(PlayTestBootstrap.Key, JsonUtility.ToJson(d));
            SessionState.SetString(PlayTestBootstrap.ReturnKey, cur.path);
            string gamePath = EditorPrefs.GetString(GameSceneKey, "");
            if (!string.IsNullOrEmpty(gamePath) && System.IO.File.Exists(gamePath))
                EditorSceneManager.OpenScene(gamePath, OpenSceneMode.Single);
            else
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        GameSettings GetOrCreateGameSettings()
        {
            const string dir = "Assets/_Project/Resources";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            const string path = dir + "/GameSettings.asset";
            var gs = AssetDatabase.LoadAssetAtPath<GameSettings>(path);
            if (gs == null) { gs = CreateInstance<GameSettings>(); AssetDatabase.CreateAsset(gs, path); AssetDatabase.SaveAssets(); }
            return gs;
        }

        void RegisterAll(LevelData d)
        {
            const string dir = "Assets/_Project/Resources";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            const string path = dir + "/LevelPrefabIndex.asset";
            var idx = AssetDatabase.LoadAssetAtPath<LevelPrefabIndex>(path);
            if (idx == null) { idx = CreateInstance<LevelPrefabIndex>(); AssetDatabase.CreateAsset(idx, path); }
            foreach (var it in d.items)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(it.id));
                if (pf != null) idx.Set(it.id, pf);
            }
            // Traffic Route araçlarını da kaydet
            if (d.trafficRoutes != null)
            {
                foreach (var rt in d.trafficRoutes)
                {
                    if (rt == null) continue;
                    if (string.IsNullOrEmpty(rt.carId)) continue;
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(rt.carId));
                    if (pf != null) idx.Set(rt.carId, pf);
                }
            }
            // Roam alanı araçlarını da kaydet
            if (d.roamAreas != null)
            {
                foreach (var ra in d.roamAreas)
                {
                    if (ra == null || ra.carIds == null) continue;
                    foreach (var cid in ra.carIds)
                    {
                        if (string.IsNullOrEmpty(cid)) continue;
                        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(cid));
                        if (pf != null) idx.Set(cid, pf);
                    }
                }
            }
            EditorUtility.SetDirty(idx);
            AssetDatabase.SaveAssets();
        }

        // =====================================================================
        // KLASÖR TARAMA
        // =====================================================================
        static string ValidFolder()
        {
            string f = PrefabFolder;
            return !string.IsNullOrEmpty(f) && AssetDatabase.IsValidFolder(f) ? f : "";
        }

        void SyncFolder()
        {
            string f = ValidFolder();
            if (_catalogLoaded && f == _lastFolder && catMode == _lastMode) return;
            _lastFolder = f; _lastMode = catMode;
            _cats.Clear(); _byGuid.Clear();
            if (string.IsNullOrEmpty(f)) { _catalogLoaded = true; return; }
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { f }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                string rel = path.Substring(f.Length).TrimStart('/');
                int slash = rel.IndexOf('/');
                string folderCat = slash > 0 ? rel.Substring(0, slash) : "Genel";
                string cat = ResolveCategory(AssetDatabase.LoadAssetAtPath<GameObject>(path), folderCat);
                var pr = new PRef { guid = g, name = Path.GetFileNameWithoutExtension(path), path = path, category = cat };
                if (!_cats.ContainsKey(cat)) _cats[cat] = new List<PRef>();
                _cats[cat].Add(pr);
                _byGuid[g] = pr;
            }
            _catalogLoaded = true;
        }

        void RefreshPrefabCatalog()
        {
            _catalogLoaded = false;
            SyncFolder();
            Repaint();
        }

        // =====================================================================
        // UI BİLEŞENLERİ
        // =====================================================================
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static Rect Inset(Rect r, float p) => new Rect(r.x + p, r.y + p, r.width - 2 * p, r.height - 2 * p);
        static Texture2D Ic(string n) => LevelEditorIcons.Get(n);

        static void RRect(Rect r, Color c, float rad)
        {
            if (Event.current.type != EventType.Repaint || c.a <= 0f) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, rad);
        }

        static void RFrame(Rect r, Color c, float rad, float w)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, w, rad);
        }

        static void Icon(Rect r, string name, Color c)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(r, Ic(name), ScaleMode.ScaleToFit, true, 0, c, 0, 0);
        }

        static GUIStyle Txt(int size, bool bold, Color c)
        {
            var s = new GUIStyle(EditorStyles.label)
            {
                fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0)
            };
            s.normal.textColor = s.hover.textColor = s.focused.textColor = c;
            return s;
        }

        /// <summary>Yuvarlak köşeli, ikon + yazılı buton. Tıklanınca true.</summary>
        bool Button(Rect r, string text, string icon, Color bg, Color fg, int fs = 13, bool bold = true, string tip = null, Color? outline = null)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive, r);
            bool hover = r.Contains(e.mousePosition);
            bool clicked = false;
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (hover && e.button == 0) { GUIUtility.hotControl = id; e.Use(); }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id) e.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); clicked = hover; }
                    break;
                case EventType.Repaint:
                    {
                        bool down = GUIUtility.hotControl == id && hover;
                        Color c = bg;
                        if (bg.a <= 0.01f) c = down ? new Color(1, 1, 1, 0.12f) : hover ? new Color(1, 1, 1, 0.06f) : Clear;
                        else if (down) c = Color.Lerp(bg, Color.black, 0.18f);
                        else if (hover) c = Color.Lerp(bg, Color.white, 0.08f);
                        RRect(r, c, Rad);
                        if (outline.HasValue) RFrame(r, outline.Value, Rad, 1.5f);

                        var st = Txt(fs, bold, fg);
                        float iconS = icon != null ? Mathf.Min(fs + 6f, r.height - 12f) : 0f;
                        float tw = string.IsNullOrEmpty(text) ? 0f : st.CalcSize(new GUIContent(text)).x;
                        float gap = icon != null && tw > 0 ? 8f : 0f;
                        float x = r.center.x - (iconS + gap + tw) / 2f;
                        if (icon != null)
                        {
                            GUI.DrawTexture(new Rect(x, r.center.y - iconS / 2f, iconS, iconS), Ic(icon), ScaleMode.ScaleToFit, true, 0, fg, 0, 0);
                            x += iconS + gap;
                        }
                        if (tw > 0) GUI.Label(new Rect(x, r.y, tw + 2f, r.height), text, st);
                        break;
                    }
            }
            if (!string.IsNullOrEmpty(tip)) GUI.Label(r, new GUIContent("", tip), GUIStyle.none);
            return clicked;
        }

        bool LButton(string text, string icon, Color bg, Color fg, float h)
            => Button(GUILayoutUtility.GetRect(10, h, GUILayout.ExpandWidth(true), GUILayout.Height(h)), text, icon, bg, fg, 13, true);

        int Segmented(Rect r, int cur, string[] labels)
        {
            RRect(r, CInput, Rad + 2);
            float w = (r.width - 8) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                Rect s = new Rect(r.x + 4 + i * w, r.y + 4, w, r.height - 8);
                bool on = cur == i;
                if (Button(s, labels[i], null, on ? CAccent : Clear, on ? Color.white : CDim, 13, on)) cur = i;
            }
            return cur;
        }

        bool Switch(Rect r, bool v)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive, r);
            if (e.GetTypeForControl(id) == EventType.MouseDown && r.Contains(e.mousePosition) && e.button == 0) { v = !v; GUI.changed = true; e.Use(); }
            RRect(r, v ? CAccent : CLine, r.height / 2f);
            float k = r.height - 6f;
            RRect(new Rect(v ? r.xMax - k - 3f : r.x + 3f, r.y + 3f, k, k), Color.white, k / 2f);
            return v;
        }

        string SearchBox(Rect r, string v, string placeholder)
        {
            RRect(r, CInput, Rad); RFrame(r, CLine, Rad, 1f);
            Icon(new Rect(r.x + 12, r.center.y - 8, 16, 16), "search", CDim);
            Rect fr = new Rect(r.x + 38, r.y + 6, r.width - 48, r.height - 12);
            v = EditorGUI.TextField(fr, v, FieldStyle(13));
            if (string.IsNullOrEmpty(v) && Event.current.type == EventType.Repaint)
                GUI.Label(new Rect(fr.x + 2, fr.y, fr.width, fr.height), placeholder, Txt(13, false, CDim));
            return v;
        }

        static GUIStyle FieldStyle(int fs = 12)
        {
            var s = new GUIStyle(EditorStyles.textField)
            {
                fontSize = fs, alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(2, 2, 0, 0), margin = new RectOffset(0, 0, 0, 0), border = new RectOffset(0, 0, 0, 0)
            };
            s.normal.background = s.focused.background = s.hover.background = s.active.background = null;
            s.onNormal.background = s.onFocused.background = null;
            s.normal.textColor = s.focused.textColor = s.hover.textColor = s.active.textColor = CText;
            return s;
        }

        Rect FieldRow(string label, string icon = null)
        {
            Rect r = GUILayoutUtility.GetRect(10, 36, GUILayout.ExpandWidth(true));
            float lx = r.x + 4;
            if (icon != null) { Icon(new Rect(r.x + 4, r.y + 9, 18, 18), icon, CDim); lx += 28; }
            GUI.Label(new Rect(lx, r.y, r.width * 0.45f - (lx - r.x), r.height), label, Txt(13, false, CText));
            GUILayout.Space(6);
            return new Rect(r.x + r.width * 0.45f, r.y + 2, r.width * 0.55f, r.height - 4);
        }

        string TextBox(Rect r, string v) { RRect(r, CInput, 6); RFrame(r, CLine, 6, 1f); return EditorGUI.TextField(Inset(r, 6), v, FieldStyle()); }
        int IntBox(Rect r, int v) { RRect(r, CInput, 6); RFrame(r, CLine, 6, 1f); return EditorGUI.IntField(Inset(r, 6), v, FieldStyle()); }
        float FloatBox(Rect r, float v) { RRect(r, CInput, 6); RFrame(r, CLine, 6, 1f); return EditorGUI.FloatField(Inset(r, 6), v, FieldStyle()); }

        int PopupBox(Rect r, int idx, string[] opts)
        {
            RRect(r, CInput, 6); RFrame(r, CLine, 6, 1f);
            idx = EditorGUI.Popup(r, idx, opts, GUIStyle.none);
            idx = Mathf.Clamp(idx, 0, opts.Length - 1);
            GUI.Label(new Rect(r.x + 10, r.y, r.width - 36, r.height), opts[idx], Txt(13, false, CText));
            Icon(new Rect(r.xMax - 24, r.center.y - 7, 14, 14), "chevdown", CDim);
            return idx;
        }

        Color ColorRow(string label, Color c)
        {
            Rect f = FieldRow(label);
            return EditorGUI.ColorField(f, GUIContent.none, c, true, false, false);
        }

        Vector3 Vec3Row(string label, Vector3 v)
        {
            Rect r = GUILayoutUtility.GetRect(10, 34, GUILayout.ExpandWidth(true));
            GUI.Label(new Rect(r.x + 2, r.y, 72, r.height), label, Txt(13, false, CText));
            float x = r.x + 76, w = (r.width - 76) / 3f;
            v.x = AxisBox(new Rect(x, r.y + 2, w - 6, r.height - 4), "X", CAxisX, v.x);
            v.y = AxisBox(new Rect(x + w, r.y + 2, w - 6, r.height - 4), "Y", CGreen, v.y);
            v.z = AxisBox(new Rect(x + 2 * w, r.y + 2, w - 6, r.height - 4), "Z", CAxisZ, v.z);
            GUILayout.Space(4);
            return v;
        }

        float AxisBox(Rect r, string axis, Color c, float v)
        {
            RRect(r, CInput, 6); RFrame(r, CLine, 6, 1f);
            var ls = Txt(12, true, c); ls.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(r.x + 2, r.y, 16, r.height), axis, ls);

            // --- Orta tus (mouse middle) ile basili tutup saga/sola surukleyerek degeri degistir ---
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event e = Event.current;
            EditorGUIUtility.AddCursorRect(r, MouseCursor.SlideArrow);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (e.button == 2 && r.Contains(e.mousePosition))
                    { _scrubId = id; GUIUtility.hotControl = id; GUIUtility.keyboardControl = 0; _scrubVal = v; e.Use(); }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id && _scrubId == id)
                    { _scrubVal += e.delta.x * ScrubSensitivity(_scrubVal); v = _scrubVal; GUI.changed = true; e.Use(); Repaint(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id && _scrubId == id)
                    { GUIUtility.hotControl = 0; _scrubId = 0; e.Use(); }
                    break;
            }

            return EditorGUI.FloatField(new Rect(r.x + 18, r.y + 4, r.width - 22, r.height - 8), (float)System.Math.Round(v, 3), FieldStyle(12));
        }

        // Unity'nin kendi scrub hassasiyeti: deger buyudukce adim buyur (pozisyon/rotasyon/olcek icin dogal his)
        static float ScrubSensitivity(float value)
        {
            return Mathf.Max(1f, Mathf.Pow(Mathf.Abs(value), 0.5f)) * 0.03f;
        }

        bool SectionHeader(int idx, string title)
        {
            Rect r = GUILayoutUtility.GetRect(10, 38, GUILayout.ExpandWidth(true));
            bool open = _secOpen[idx];
            RRect(r, CSection, Rad);
            Icon(new Rect(r.x + 10, r.y + 12, 14, 14), open ? "chevdown" : "chevright", CText);
            GUI.Label(new Rect(r.x + 32, r.y, r.width - 64, r.height), title, Txt(14, true, CText));
            Icon(new Rect(r.xMax - 26, r.y + 12, 14, 14), open ? "chevup" : "chevdown", CDim);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) _secOpen[idx] = !open;
            GUILayout.Space(8);
            return _secOpen[idx];
        }

        void Badge(Rect r, string text, Color c)
        {
            RRect(r, new Color(c.r, c.g, c.b, 0.2f), r.height / 2f);
            var st = Txt(10, true, c); st.alignment = TextAnchor.MiddleCenter; st.clipping = TextClipping.Clip;
            GUI.Label(r, text, st);
        }

        static Color CatColor(string cat)
        {
            switch ((cat ?? "").ToLowerInvariant())
            {
                case "vehicle": case "vehicles": case "araç": case "araclar": return Hex("3B82F6");
                case "road": case "roads": case "yol": return Hex("94A3B8");
                case "environment": case "env": case "çevre": return Hex("22C55E");
                case "parking": return Hex("E7B93C");
                case "decor": return Hex("A855F7");
                case "sign": case "signs": return Hex("F97316");
                case "obstacle": case "obstacles": return Hex("EF4444");
                case "point": return Hex("22C55E");
            }
            float hue = (Mathf.Abs((cat ?? "").GetHashCode()) % 360) / 360f;
            return Color.HSVToRGB(hue, 0.55f, 0.9f);
        }

        static void SetMatColor(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        static string FormatTime(float s) { int m = (int)s / 60, ss = (int)s % 60; return m.ToString("00") + ":" + ss.ToString("00"); }
        static float ParseTime(string t)
        {
            var p = t.Split(':');
            if (p.Length == 2 && int.TryParse(p[0], out int m) && int.TryParse(p[1], out int s)) return m * 60 + s;
            return float.TryParse(t, out float f) ? f : 0f;
        }
    }
}
#endif
