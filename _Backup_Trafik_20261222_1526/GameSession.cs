using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Oynanabilir oturumu kurar: level objeleri + oyuncu aracı (S'de) + park hedefi (F'de) +
    /// S/F görünür işaretleri + kamera/ışık (yoksa) + GameManager + Win/Fail HUD.
    /// ZEMİN OLUŞTURMAZ — oyun, Game sahnesindeki sabit zemini kullanır. "Tekrar" bunu yeniden kurar.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        private LevelData _data;
        private Transform _container;
        // Park halindeki (dinamik) araclar ve hareketli trafik araclari.
        // Trafik araclari ISINLANARAK hareket ettigi icin onlarin fizik
        // carpismasi kapatilir (yoksa araclari havaya firlatir); itme isini
        // TrafficPusher kontrollu yapar. Park araclari birbiriyle carpismaya
        // devam eder -> zincirleme kaos.
        private readonly List<GameObject> _parkedCars = new List<GameObject>();
        private readonly List<GameObject> _trafficCars = new List<GameObject>();
        private GameManager _gm;
        private GameObject _playerCar;
        private GameObject _bestGhost;
        private GameObject _replayGhost;
        private Material _ghostMaterial;
        private LevelReplayData _bestReplay;
        private LevelReplayData _lastRun;
        private readonly List<ReplayFrame> _recording = new List<ReplayFrame>();
        private float _nextReplaySample;
        private Coroutine _replayRoutine;
        private const float ReplaySampleInterval = 0.2f;

        public static GameSession Create(LevelData data)
        {
            if (Instance != null) { Instance._data = data; Instance.Rebuild(); return Instance; }
            var go = new GameObject("GameSession");
            Instance = go.AddComponent<GameSession>();
            Instance._data = data;
            Instance.FullBuild();
            return Instance;
        }

        private void FullBuild()
        {
            // Işık yoksa ekle (Game sahnesinde varsa dokunmaz)
            if (FindFirstObjectByType<Light>() == null)
            {
                var lgo = new GameObject("Sun");
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.15f;
                l.color = new Color(1f, 0.97f, 0.9f);
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.7f;
                l.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.38f, 0.40f, 0.45f);
            }

            // Kamera yoksa ekle
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
            }
            if (cam.GetComponent<CarCameraFollow>() == null) cam.gameObject.AddComponent<CarCameraFollow>();

            // GameManager + HUD — sahnede zaten varsa KULLAN, yoksa kur (çift panel olmasın)
            _gm = FindFirstObjectByType<GameManager>();
            if (_gm == null)
            {
                _gm = new GameObject("GameManager").AddComponent<GameManager>();
                var (win, fail) = RuntimeHUD.Build(_gm);
                _gm.Setup(win, fail);
            }

            Rebuild();
        }

        public void Rebuild()
        {
            if (_replayRoutine != null)
            {
                StopCoroutine(_replayRoutine);
                _replayRoutine = null;
                var cameraFollow = FindFirstObjectByType<CarCameraFollow>();
                if (cameraFollow != null) cameraFollow.EndReplayFollow();
            }
            if (_container != null) Destroy(_container.gameObject);
            _container = new GameObject("Level").transform;
            _playerCar = null;
            _bestGhost = null;
            _replayGhost = null;
            _bestReplay = null;
            _lastRun = null;
            _recording.Clear();
            _parkedCars.Clear();
            _trafficCars.Clear();
            _nextReplaySample = 0f;

            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null) DailyChallengeHUD.Ensure(canvas.transform);

            var settings = Resources.Load<GameSettings>("GameSettings");
            var index = Resources.Load<LevelPrefabIndex>("LevelPrefabIndex");

            // Level objeleri (zemin oluşturulmaz!)
            if (index != null)
                foreach (var it in _data.items)
                {
                    var pf = index.Get(it.id);
                    if (pf == null) continue;
                    var g = Instantiate(pf, it.position, Quaternion.Euler(it.euler), _container);
                    g.transform.localScale = it.scale == Vector3.zero ? Vector3.one : it.scale;
                    if (MakeObstacleIfCar(g, settings)) _parkedCars.Add(g);
                }

            // Başlangıç (S): görünür işaret + oyuncu aracı
            if (_data.hasStart)
            {
                MakePad("StartPad", _data.startPos, _data.startRot, PointSize(_data.startSize), new Color(0.13f, 0.77f, 0.37f, 0.5f));
                GameObject playerCar = GarageProgress.SelectedPrefab(Resources.Load<CarCatalog>("CarCatalog"));
                if (playerCar == null && settings != null) playerCar = settings.playerCar;
                if (playerCar != null)
                {
                    var car = Instantiate(playerCar, _data.startPos + Vector3.up * 0.5f, Quaternion.Euler(0f, _data.startRot, 0f), _container);
                    car.name = "Player";
                    _playerCar = car;
                    SnapToGround(car, 0f);   // oyuncu aracı da zemine otursun
                    var ct = car.GetComponent<CameraTarget>();
                    if (ct == null) ct = car.AddComponent<CameraTarget>();
                    ct.Activate();
                    var oc = car.GetComponent<ObstacleCollision>();
                    if (oc == null) oc = car.AddComponent<ObstacleCollision>();
                    oc.SetObstacleLayers(LayerMask.GetMask(settings != null ? settings.obstacleLayer : "Obstacles"));
                    if (car.GetComponent<CarSkidmarks>() == null) car.AddComponent<CarSkidmarks>();
                    if (car.GetComponent<CarEngineAudio>() == null) car.AddComponent<CarEngineAudio>();
                }
                else Debug.LogWarning("GameSession: Oyuncu aracı atanmamış. Level Editor > Settings > Oyuncu Aracı.");
            }

            // Bitiş (F): görünür işaret + park hedefi
            if (_data.hasFinish)
            {
                Vector3 fsz = PointSize(_data.finishSize);

                // Park_Yeri prefab'ını items'ten bul — snap'li olduğu için
                // ParkingSpot'u doğrudan onun üzerine ekle (pozisyon farkı olmasın)
                GameObject parkObj = null;
                if (index != null)
                {
                    foreach (Transform ch in _container)
                    {
                        if (ch.name.Contains("Park_Yeri"))
                        {
                            float dist = Vector3.Distance(
                                new Vector3(ch.position.x, 0f, ch.position.z),
                                new Vector3(_data.finishPos.x, 0f, _data.finishPos.z));
                            if (dist < 5f) { parkObj = ch.gameObject; break; }
                        }
                    }
                }

                Vector3 spotPos = parkObj != null ? parkObj.transform.position : _data.finishPos;
                float spotRotY = _data.finishRot;

                MakePad("FinishPad", spotPos, spotRotY, fsz, new Color(0.88f, 0.66f, 0.18f, 0.5f));
                var ps = new GameObject("ParkingSpot");
                ps.transform.SetParent(_container);
                ps.transform.SetPositionAndRotation(spotPos, Quaternion.Euler(0f, spotRotY, 0f));
                var box = ps.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(fsz.x, 1.2f, fsz.z);
                box.center = new Vector3(0f, 0.6f, 0f);
                var parkingSpot = ps.AddComponent<ParkingSpot>();
                parkingSpot.Configure(_data.showParkingTask ? _data.parkingTask : ParkingTaskType.AnyDirection);
                MakeFinishArrow(spotPos, settings);
            }

            SpawnTrafficVehicles(settings);

            // Trafik araclari isinlanarak hareket ettiginden fizik carpismasi
            // onlarda patlamaya (aracin havaya ucmasi) yol acar. Bu yuzden
            // trafik <-> diger araclar carpismasi kapatilir; itmeyi TrafficPusher
            // kontrollu yapar. Park <-> park carpismasi ACIK kalir (zincir kaos).
            IgnoreTrafficCarCollisions();

            if (_gm != null) _gm.ResetState();
            SpawnBestGhost();
            if (_playerCar != null) RecordFrame(true);
            var fuelSystem = GetComponent<FuelSystem>();
            if (fuelSystem == null) fuelSystem = gameObject.AddComponent<FuelSystem>();
            fuelSystem.Configure(_data, _playerCar, _container);
        }

        private void Update()
        {
            if (_playerCar == null || GameManager.Instance == null) return;
            if (GameManager.Instance.State == GameState.Playing && GameManager.Instance.PlayTime >= _nextReplaySample)
            {
                RecordFrame(false);
                _nextReplaySample = GameManager.Instance.PlayTime + ReplaySampleInterval;
            }
            if (_bestGhost != null && _bestReplay != null)
                ApplyReplayFrame(_bestGhost.transform, _bestReplay, GameManager.Instance.PlayTime);
        }

        private void RecordFrame(bool force)
        {
            if (_playerCar == null) return;
            float time = GameManager.Instance != null ? GameManager.Instance.PlayTime : 0f;
            if (_recording.Count > 0 && Mathf.Approximately(_recording[_recording.Count - 1].time, time))
            {
                var current = _recording[_recording.Count - 1];
                current.position = _playerCar.transform.position;
                current.euler = _playerCar.transform.eulerAngles;
                _recording[_recording.Count - 1] = current;
                return;
            }
            if (!force && _recording.Count > 0 && time - _recording[_recording.Count - 1].time < ReplaySampleInterval * 0.8f) return;
            if (_recording.Count >= 1800) return;
            _recording.Add(new ReplayFrame { time = time, position = _playerCar.transform.position, euler = _playerCar.transform.eulerAngles });
        }

        public void OnPlayerWon()
        {
            if (_data != null && _data.timeLimitOn) TimeBonusBank.Consume();
            var completed = SaveLatestRunReplay();
            if (completed == null) return;

            string key = ReplayKey(_data.levelNumber);
            LevelReplayData previous = null;
            if (PlayerPrefs.HasKey(key))
            {
                try { previous = JsonUtility.FromJson<LevelReplayData>(PlayerPrefs.GetString(key)); }
                catch { previous = null; }
            }
            if (previous == null || previous.frames == null || previous.frames.Count < 2 || completed.duration < previous.duration)
            {
                PlayerPrefs.SetString(key, JsonUtility.ToJson(completed));
                PlayerPrefs.Save();
            }
        }

        public void OnPlayerFailed()
        {
            SaveLatestRunReplay();
        }

        private LevelReplayData SaveLatestRunReplay()
        {
            RecordFrame(true);
            if (_data == null || _recording.Count < 2) return null;
            var catalog = Resources.Load<CarCatalog>("CarCatalog");
            int carIndex = catalog != null ? Mathf.Clamp(GarageProgress.Selected, 0, Mathf.Max(0, catalog.Count - 1)) : 0;
            string carId = catalog != null && catalog.Get(carIndex) != null ? catalog.Get(carIndex).id : string.Empty;
            var latest = new LevelReplayData
            {
                levelNumber = _data.levelNumber,
                carIndex = carIndex,
                carId = carId,
                duration = _gm != null ? _gm.PlayTime : 0f,
                frames = new List<ReplayFrame>(_recording)
            };
            _lastRun = latest;
            PlayerPrefs.SetString(LatestReplayKey(_data.levelNumber), JsonUtility.ToJson(latest));
            PlayerPrefs.Save();
            return latest;
        }

        private void SpawnBestGhost()
        {
            if (_data == null || _playerCar == null) return;
            // Ghost shows the most recent attempt, even if it was slower or ended
            // in a failure. Keep the best successful replay separately for medals/records.
            try { _bestReplay = JsonUtility.FromJson<LevelReplayData>(PlayerPrefs.GetString(LatestReplayKey(_data.levelNumber), "")); }
            catch { _bestReplay = null; }
            if (_bestReplay == null || _bestReplay.frames == null || _bestReplay.frames.Count < 2)
            {
                try { _bestReplay = JsonUtility.FromJson<LevelReplayData>(PlayerPrefs.GetString(ReplayKey(_data.levelNumber), "")); }
                catch { _bestReplay = null; }
            }
            if (_bestReplay == null || _bestReplay.frames == null || _bestReplay.frames.Count < 2) { _bestReplay = null; return; }

            var catalog = Resources.Load<CarCatalog>("CarCatalog");
            GameObject prefab = null;
            if (catalog != null)
            {
                if (!string.IsNullOrEmpty(_bestReplay.carId))
                    foreach (var entry in catalog.cars)
                        if (entry != null && entry.id == _bestReplay.carId) { prefab = entry.prefab; break; }
                if (prefab == null && catalog.Count > 0) prefab = catalog.Get(Mathf.Clamp(_bestReplay.carIndex, 0, catalog.Count - 1))?.prefab;
            }
            if (prefab == null) prefab = GarageProgress.SelectedPrefab(catalog);
            if (prefab == null) return;
            var first = _bestReplay.frames[0];
            _bestGhost = Instantiate(prefab, first.position, Quaternion.Euler(first.euler), _container);
            _bestGhost.name = "LatestRunGhost";
            PrepareGhost(_bestGhost);
            ApplyReplayFrame(_bestGhost.transform, _bestReplay, 0f);
        }

        public void PlayLastRunReplay()
        {
            if (_playerCar == null) return;
            var replay = _lastRun ?? _bestReplay;
            if (replay == null || replay.frames == null || replay.frames.Count < 2) return;
            if (_replayRoutine != null) StopCoroutine(_replayRoutine);
            if (_replayGhost != null) Destroy(_replayGhost);
            if (_bestGhost != null) _bestGhost.SetActive(false);
            _replayGhost = Instantiate(_playerCar, replay.frames[0].position, Quaternion.Euler(replay.frames[0].euler), _container);
            _replayGhost.name = "ReplayPlayback";
            PrepareGhost(_replayGhost);
            var cameraFollow = FindFirstObjectByType<CarCameraFollow>();
            if (cameraFollow != null) cameraFollow.BeginReplayFollow(_replayGhost.transform);
            _replayRoutine = StartCoroutine(PlayReplayRoutine(replay));
        }

        private IEnumerator PlayReplayRoutine(LevelReplayData replay)
        {
            float elapsed = 0f;
            while (elapsed <= replay.duration && _replayGhost != null)
            {
                ApplyReplayFrame(_replayGhost.transform, replay, elapsed);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            _replayRoutine = null;
            var cameraFollow = FindFirstObjectByType<CarCameraFollow>();
            if (cameraFollow != null) cameraFollow.EndReplayFollow();
            if (_replayGhost != null) Destroy(_replayGhost);
            _replayGhost = null;
            if (_bestGhost != null) _bestGhost.SetActive(true);
        }

        private void PrepareGhost(GameObject ghost)
        {
            foreach (var child in ghost.GetComponentsInChildren<Transform>(true))
                if (string.Equals(child.name, "Shadow", StringComparison.OrdinalIgnoreCase))
                    child.gameObject.SetActive(false);

            foreach (var behaviour in ghost.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour != null) behaviour.enabled = false;
            foreach (var collider in ghost.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in ghost.GetComponentsInChildren<Rigidbody>(true))
            {
                body.isKinematic = true;
                body.detectCollisions = false;
            }
            if (_ghostMaterial == null) _ghostMaterial = CreateGhostMaterial();
            if (_ghostMaterial == null) return;
            foreach (var renderer in ghost.GetComponentsInChildren<Renderer>(true))
            {
                var source = renderer.sharedMaterials;
                var replacements = new Material[source.Length];
                for (int i = 0; i < replacements.Length; i++) replacements[i] = _ghostMaterial;
                renderer.sharedMaterials = replacements;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            // Instantiate edilen araç prefabındaki CameraTarget.OnEnable, oyuncunun
            // aktif hedefini hayalete çevirebilir. Hayaletin bileşenlerini kapattıktan
            // sonra hedefi oyuncu aracına geri bağla; yoksa CarInput sürüş girdisi alamaz.
            var playerTarget = _playerCar != null ? _playerCar.GetComponent<CameraTarget>() : null;
            if (playerTarget != null) playerTarget.Activate();
        }

        private static Material CreateGhostMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;
            var material = new Material(shader) { name = "Best Run Ghost (Runtime)", renderQueue = 3000 };
            var color = new Color(0.15f, 0.85f, 1f, 0.32f);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            return material;
        }

        private static void ApplyReplayFrame(Transform target, LevelReplayData replay, float time)
        {
            if (target == null || replay == null || replay.frames == null || replay.frames.Count == 0) return;
            var frames = replay.frames;
            if (time <= frames[0].time) { target.SetPositionAndRotation(frames[0].position, Quaternion.Euler(frames[0].euler)); return; }
            int last = frames.Count - 1;
            for (int i = 0; i < last; i++)
            {
                var a = frames[i]; var b = frames[i + 1];
                if (time > b.time) continue;
                float t = Mathf.InverseLerp(a.time, b.time, time);
                target.SetPositionAndRotation(Vector3.Lerp(a.position, b.position, t), Quaternion.Slerp(Quaternion.Euler(a.euler), Quaternion.Euler(b.euler), t));
                return;
            }
            var end = frames[last];
            target.SetPositionAndRotation(end.position, Quaternion.Euler(end.euler));
        }

        private static string ReplayKey(int levelNumber) => "best_replay_level_" + levelNumber;
        private static string LatestReplayKey(int levelNumber) => "latest_replay_level_" + levelNumber;

        // ---- Trafik araçları ----
        private void SpawnTrafficVehicles(GameSettings settings)
        {


            var index = Resources.Load<LevelPrefabIndex>("LevelPrefabIndex");
            if (index == null) return;

            // Hız çarpanı
            float speedMult = 1f;
            switch (_data.trafficSpeed)
            {
                case "Slow": speedMult = 0.5f; break;
                case "Normal": speedMult = 1f; break;
                case "Fast": speedMult = 1.6f; break;
            }

            string obsLayer = settings != null ? settings.obstacleLayer : "Obstacles";
            float obsMass = settings != null && settings.obstacleCarMass > 0f ? settings.obstacleCarMass : 400f;
            bool knock = settings != null && settings.obstacleCarsKnockable;


            foreach (var route in (_data.trafficRoutes ?? new List<TrafficRouteData>()))
            {
                if (route.waypoints == null || route.waypoints.Count < 2) continue;

                // Araç prefab'ı bul
                var prefab = index.Get(route.carId);
                if (prefab == null)
                {
                    Debug.LogWarning($"TrafficRoute: carId '{route.carId}' bulunamadı.");
                    continue;
                }

                // İlk waypoint'te spawn
                Vector3 spawnPos = route.waypoints[0];
                Vector3 lookDir = (route.waypoints[1] - route.waypoints[0]).normalized;
                lookDir.y = 0f;
                Quaternion spawnRot = lookDir.sqrMagnitude > 0.001f
                    ? Quaternion.LookRotation(lookDir)
                    : Quaternion.identity;

                var car = Instantiate(prefab, spawnPos, spawnRot, _container);
                car.name = "TrafficCar_" + route.carId;
                _trafficCars.Add(car);
                if (car.GetComponent<TrafficPusher>() == null) car.AddComponent<TrafficPusher>();

                // Sürüş scriptlerini devre dışı bırak
                foreach (var m in car.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (m != null && (m is CarController || m is CarInput || m is CarExhaust ||
                        m is CarSkidmarks || m is CarBodyJiggle || m is CameraTarget || m is ObstacleCollision))
                        m.enabled = false;
                }

                SnapToGround(car, 0f);

                // Patrol AI ekle
                var ai = car.AddComponent<TrafficPatrolAI>();
                ai.SetRoute(new System.Collections.Generic.List<Vector3>(route.waypoints));
                ai.SetSpeedMultiplier(speedMult);

                // Knockable — savrulsun ama fail olmasın → Obstacles layer'ına atma
                if (knock)
                {
                    // Traffic araçları Obstacles layer'a koy (çarpınca fail) + knockable yap (savrulsunlar)
                    ai.MakeKnockable(obsMass, obsLayer);
                }
                else
                {
                    // Knockable değilse Obstacles layer → çarpınca fail
                    int layer = LayerMask.NameToLayer(obsLayer);
                    if (layer >= 0) SetLayerRecursive(car.transform, layer);
                }
            }

            // ---- Roam araçları ----
            if (_data.roamAreas != null)
            {
                foreach (var area in _data.roamAreas)
                {
                    if (area.carIds == null || area.carIds.Count == 0) continue;
                    if (area.size.x < 1f || area.size.z < 1f) continue;

                    foreach (var carId in area.carIds)
                    {
                        var prefab = index.Get(carId);
                        if (prefab == null)
                        {
                            Debug.LogWarning($"RoamArea: carId '{carId}' bulunamadı.");
                            continue;
                        }

                        // Alan içinde rastgele spawn pozisyonu
                        float rx = UnityEngine.Random.Range(area.center.x - area.size.x * 0.5f, area.center.x + area.size.x * 0.5f);
                        float rz = UnityEngine.Random.Range(area.center.z - area.size.z * 0.5f, area.center.z + area.size.z * 0.5f);
                        float ry = UnityEngine.Random.Range(0f, 360f);
                        Vector3 spawnPos = new Vector3(rx, 0f, rz);
                        Quaternion spawnRot = Quaternion.Euler(0f, ry, 0f);

                        var car = Instantiate(prefab, spawnPos, spawnRot, _container);
                        car.name = "RoamCar_" + carId;
                        _trafficCars.Add(car);
                        if (car.GetComponent<TrafficPusher>() == null) car.AddComponent<TrafficPusher>();
        
                        // Sürüş scriptlerini devre dışı bırak
                        foreach (var m in car.GetComponentsInChildren<MonoBehaviour>(true))
                        {
                            if (m != null && (m is CarController || m is CarInput || m is CarExhaust ||
                                m is CarSkidmarks || m is CarBodyJiggle || m is CameraTarget || m is ObstacleCollision))
                                m.enabled = false;
                        }

                        SnapToGround(car, 0f);

                        // Roam AI ekle
                        var ai = car.AddComponent<TrafficRoamAI>();
                        ai.SetArea(area.center, area.size);
                        ai.SetSpeedMultiplier(speedMult);

                        if (knock)
                        {
                            ai.MakeKnockable(obsMass, obsLayer);
                        }
                        else
                        {
                            int layer = LayerMask.NameToLayer(obsLayer);
                            if (layer >= 0) SetLayerRecursive(car.transform, layer);
                        }
                    }
                }
            }

            // Traffic araçlarının CameraTarget'ı geçici olarak Active'ı çalmış olabilir.
            // Oyuncu aracının CameraTarget'ını tekrar aktif et.
            if (_container != null)
            {
                foreach (Transform c in _container)
                {
                    if (c.name == "Player")
                    {
                        var ct = c.GetComponent<CameraTarget>();
                        if (ct != null) ct.Activate();
                        break;
                    }
                }
            }
        }

                static readonly Vector3 DefaultPointSize = new Vector3(2.4f, 0.1f, 4.5f);
        private static Vector3 PointSize(Vector3 s) => s == Vector3.zero ? DefaultPointSize : s;

        // Finish noktasının üstüne zıplayan ok koyar (GameSettings'te prefab varsa onu, yoksa otomatik yeşil ok).
        private void MakeFinishArrow(Vector3 finishPos, GameSettings settings)
        {
            float height = settings != null ? settings.finishArrowHeight : 1.8f;
            GameObject arrow;
            if (settings != null && settings.finishArrowPrefab != null)
                arrow = Instantiate(settings.finishArrowPrefab);
            else
                arrow = BuildDefaultArrow();

            arrow.name = "FinishArrow";
            arrow.transform.SetParent(_container);
            arrow.transform.position = finishPos + Vector3.up * height;
            if (arrow.GetComponent<BobbingArrow>() == null) arrow.AddComponent<BobbingArrow>();
        }

        private static GameObject BuildDefaultArrow()
        {
            var go = new GameObject("FinishArrow", typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = DownConeMesh(0.45f, 0.8f, 16);
            var mr = go.GetComponent<MeshRenderer>();
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            var mat = new Material(sh) { hideFlags = HideFlags.DontSave };
            var col = new Color(0.2f, 1f, 0.45f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // çift taraflı (winding sorunu olmasın)
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        // Aşağı bakan koni (ok ucu): apex altta (y=0), taban üstte (y=height).
        private static Mesh DownConeMesh(float radius, float height, int seg)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            verts.Add(Vector3.zero); // 0 = apex (alt, aşağıyı gösterir)
            int baseStart = verts.Count;
            for (int i = 0; i < seg; i++)
            {
                float a = (i / (float)seg) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, height, Mathf.Sin(a) * radius));
            }
            int center = verts.Count; verts.Add(new Vector3(0f, height, 0f)); // taban merkezi
            for (int i = 0; i < seg; i++)
            {
                int a = baseStart + i, b = baseStart + (i + 1) % seg;
                tris.Add(0); tris.Add(b); tris.Add(a);        // yan yüzler
            }
            for (int i = 0; i < seg; i++)
            {
                int a = baseStart + i, b = baseStart + (i + 1) % seg;
                tris.Add(center); tris.Add(a); tris.Add(b);   // taban kapağı
            }
            var m = new Mesh { name = "DownCone" };
            m.SetVertices(verts); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // Yere yatık, yarı saydam işaret karesi (S/F göstergesi)
        private void MakePad(string name, Vector3 pos, float rotY, Vector3 size, Color color)
        {
            var pad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pad.name = name;
            var col = pad.GetComponent<Collider>();
            if (col != null) Destroy(col);
            pad.transform.SetParent(_container);
            pad.transform.position = new Vector3(pos.x, 0.03f, pos.z);
            pad.transform.rotation = Quaternion.Euler(90f, rotY, 0f);
            pad.transform.localScale = new Vector3(size.x, size.z, 1f);
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Unlit/Transparent");
            if (sh != null) pad.GetComponent<Renderer>().sharedMaterial = new Material(sh) { color = color };
        }

        // Level'a koyulan bir araç ise: sürülmez, yerinden oynamaz engel yap
        /// <summary>Arac ise engel haline getirir. Donus: bu obje bir arac miydi.</summary>
        private static bool MakeObstacleIfCar(GameObject go, GameSettings settings)
        {
            if (go.GetComponent<CarController>() == null) return false; // araç değilse dokunma

            foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (m != null && (m is CarController || m is CarInput || m is CarExhaust ||
                    m is CarSkidmarks || m is CarBodyJiggle || m is CameraTarget || m is ObstacleCollision))
                    m.enabled = false;
            }

            var rb = go.GetComponent<Rigidbody>();
            bool knock = settings != null && settings.obstacleCarsKnockable;
            if (rb != null)
            {
                if (knock)
                {
                    // Çarpınca savrulsun: dinamik rigidbody, dönme kilidi yok.
                    rb.isKinematic = false;
                    rb.constraints = RigidbodyConstraints.None;   // CarController'ın X/Z kilidini kaldır
                    rb.mass = settings.obstacleCarMass > 0f ? settings.obstacleCarMass : 400f;
                    rb.linearDamping = 0.4f;
                    rb.angularDamping = 0.6f;
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                    // CarController sürtünmesiz materyal koymuştu; savrulunca sonsuza kaymasın diye normal sürtünme ver.
                    var pm = new PhysicsMaterial("ObstacleCar")
                    {
                        dynamicFriction = 0.6f, staticFriction = 0.7f,
                        frictionCombine = PhysicsMaterialCombine.Average,
                        bounceCombine = PhysicsMaterialCombine.Average
                    };
                    foreach (var col in go.GetComponentsInChildren<Collider>())
                        if (!col.isTrigger) col.sharedMaterial = pm;
                }
                else rb.isKinematic = true; // sağlam, itilmez engel
            }

            if (settings != null)
            {
                int layer = LayerMask.NameToLayer(settings.obstacleLayer);
                if (layer >= 0) SetLayerRecursive(go.transform, layer);
            }

            SnapToGround(go, 0f);   // tekerlekler zemine otursun (pivot/tekerlek ofseti ne olursa olsun)
            return true;
        }


        /// <summary>
        /// Trafik rotalarinin uzerinde kalan park araclarini, gercek govde olculeriyle
        /// hesaplayip yoldan cekilecek kadar kenara kaydirir. Yer bulunamazsa
        /// arac oldugu gibi birakilir (trafik orada geri doner, icinden gecmez).
        /// <summary>Verilen araclarin colliderlarini ikili olarak birbirinden yalitir:

        /// <summary>
        /// Trafik araclarinin colliderlarini hem birbirinden hem de park halindeki
        /// araclardan yalitir. Isinlanan kinematic govde dinamik govdeyle temas
        /// edince PhysX siddetli ayristirma uygular ve araci havaya firlatir.
        /// Itme isini bunun yerine TrafficPusher yapar.
        /// </summary>
        private void IgnoreTrafficCarCollisions()
        {
            if (_trafficCars.Count == 0) return;

            var trafficCols = new List<Collider[]>(_trafficCars.Count);
            foreach (var go in _trafficCars)
            {
                if (go == null) continue;
                var cols = go.GetComponentsInChildren<Collider>(false);
                if (cols != null && cols.Length > 0) trafficCols.Add(cols);
            }

            var parkedCols = new List<Collider[]>(_parkedCars.Count);
            foreach (var go in _parkedCars)
            {
                if (go == null) continue;
                var cols = go.GetComponentsInChildren<Collider>(false);
                if (cols != null && cols.Length > 0) parkedCols.Add(cols);
            }

            for (int i = 0; i < trafficCols.Count; i++)
            {
                for (int j = i + 1; j < trafficCols.Count; j++) IgnorePair(trafficCols[i], trafficCols[j]);
                for (int k = 0; k < parkedCols.Count; k++) IgnorePair(trafficCols[i], parkedCols[k]);
            }
        }

        private static void IgnorePair(Collider[] a, Collider[] b)
        {
            foreach (var x in a)
            {
                if (x == null || !x.enabled) continue;
                foreach (var y in b)
                {
                    if (y == null || !y.enabled) continue;
                    Physics.IgnoreCollision(x, y, true);
                }
            }
        }

        private static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayerRecursive(c, layer);
        }

        // Objenin en alt görünür noktasını groundY'ye hizalar (araç tekerlekleri zemine otursun).
        private static void SnapToGround(GameObject go, float groundY)
        {
            bool has = false; Bounds b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            if (!has) return;
            go.transform.position += Vector3.up * (groundY - b.min.y);
        }

        public int CurrentLevelNumber => _data != null ? _data.levelNumber : 1;
        public LevelData CurrentLevelData => _data;
        public bool HasTimeLimit => _data != null && _data.timeLimitOn;
        public float TimeLimit => _data != null ? _data.timeLimit + TimeBonusBank.AvailableSeconds : 0f;

        /// <summary>Bir sonraki level'a geç (varsa). PlayerPrefs ilerlemesini de günceller.</summary>
        public bool LoadNext()
        {
            var ta = NextLevelAsset();
            if (ta == null) return false;
            var d = JsonUtility.FromJson<LevelData>(ta.text);
            if (d == null) return false;
            _data = d;
            PlayerPrefs.SetInt("level", d.levelNumber);
            PlayerPrefs.Save();
            Rebuild();
            return true;
        }

        private TextAsset NextLevelAsset()
        {
            var db = Resources.Load<LevelDatabase>("LevelDatabase");
            if (db == null || db.Count == 0) return null;
            int idx = -1;
            for (int i = 0; i < db.levels.Count; i++)
            {
                var ta = db.levels[i];
                if (ta == null) continue;
                var d = JsonUtility.FromJson<LevelData>(ta.text);
                if (d != null && d.levelNumber == CurrentLevelNumber) { idx = i; break; }
            }
            int next = idx + 1; // bulunamazsa 0 -> ilk sonraki denemesi
            return (next >= 0 && next < db.levels.Count) ? db.levels[next] : null;
        }

        private void OnDestroy()
        {
            if (_ghostMaterial != null) Destroy(_ghostMaterial);
            if (Instance == this) Instance = null;
        }
    }

    [Serializable]
    public class LevelReplayData
    {
        public int levelNumber;
        public int carIndex;
        public string carId;
        public float duration;
        public List<ReplayFrame> frames = new List<ReplayFrame>();
    }

    [Serializable]
    public struct ReplayFrame
    {
        public float time;
        public Vector3 position;
        public Vector3 euler;
    }
}
