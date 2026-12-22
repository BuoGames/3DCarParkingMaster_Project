#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Menü: "Araç Park > Test Aracı + Sahne Kur". Tek tıkla zemin, gövde, 4 tekerlek,
    /// egzoz dumanı, lastik izleri, tüm scriptler ve takip kamerası kurulup bağlanır.
    /// </summary>
    public static class CarRigSetup
    {
        [MenuItem("Araç Park/Test Aracı + Sahne Kur")]
        public static void Build()
        {
            // Zemin
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(6f, 1f, 6f);

            // Araç kökü
            var car = new GameObject("TestCar");
            car.transform.position = new Vector3(0f, 0.5f, 0f);

            // Gövde
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(car.transform, false);
            body.transform.localScale = new Vector3(1.5f, 0.5f, 3f);
            body.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            Paint(body, new Color(0.15f, 0.45f, 0.95f));

            // Çarpışma gövdesi
            var box = car.AddComponent<BoxCollider>();
            box.size = new Vector3(1.5f, 1f, 3.2f);
            box.center = Vector3.zero;

            // Rigidbody
            var rb = car.AddComponent<Rigidbody>();
            rb.mass = 1200f;
            rb.linearDamping = 0f;
            rb.angularDamping = 4f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            // Scriptler
            car.AddComponent<CarInput>();
            var ctrl = car.AddComponent<CarController>();
            var wheels = car.AddComponent<CarWheels>();

            // Tekerlekler
            Transform fl = MakeWheel(car.transform, "WheelFL", new Vector3(-0.85f, -0.2f, 1.05f));
            Transform fr = MakeWheel(car.transform, "WheelFR", new Vector3(0.85f, -0.2f, 1.05f));
            Transform rl = MakeWheel(car.transform, "WheelRL", new Vector3(-0.85f, -0.2f, -1.05f));
            Transform rr = MakeWheel(car.transform, "WheelRR", new Vector3(0.85f, -0.2f, -1.05f));
            wheels.Setup(ctrl, fl, fr, rl, rr);

            // Kamera hedefi: araç kendini tanıtır (prefab yapınca da otomatik bulunur)
            car.AddComponent<CameraTarget>().SetAsDefaultPlayer(true); // test aracı: sahnedeki tek araç, kendini aktif etsin

            // Gövde jiggle efekti (sadece Body görselini sallar)
            car.AddComponent<CarBodyJiggle>().Setup(ctrl, body.transform);

            // Egzoz dumanı (arka)
            var exhaustGo = new GameObject("Exhaust");
            exhaustGo.transform.SetParent(car.transform, false);
            exhaustGo.transform.localPosition = new Vector3(0.45f, -0.05f, -1.55f);
            exhaustGo.transform.localRotation = Quaternion.Euler(-10f, 180f, 0f);
            var ps = exhaustGo.AddComponent<ParticleSystem>();
            ConfigureSmoke(ps);
            exhaustGo.AddComponent<CarExhaust>().Setup(ctrl, ps);

            // Lastik izleri (arka tekerlekler, yere yatık)
            TrailRenderer sl = MakeSkid(car.transform, "Skid_RL", new Vector3(-0.85f, -0.48f, -1.05f));
            TrailRenderer sr = MakeSkid(car.transform, "Skid_RR", new Vector3(0.85f, -0.48f, -1.05f));
            car.AddComponent<CarSkidmarks>().Setup(ctrl, new[] { sl, sr });

            // Kamera
            var cam = Camera.main != null ? Camera.main.gameObject : null;
            if (cam == null)
            {
                cam = new GameObject("Main Camera");
                cam.AddComponent<Camera>();
                cam.tag = "MainCamera";
            }
            var follow = cam.GetComponent<CarCameraFollow>();
            if (follow == null) follow = cam.AddComponent<CarCameraFollow>();

            Selection.activeGameObject = car;
            Debug.Log("Araç Park: Araç + tekerlek + egzoz + lastik izi + kamera kuruldu. Play'e bas, WASD/ok ile sür, sert dönüşte iz bırakır.");
        }

        private static Transform MakeWheel(Transform parent, string name, Vector3 pos)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            var mesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mesh.name = "Mesh";
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localScale = new Vector3(0.6f, 0.12f, 0.6f);
            mesh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Paint(mesh, new Color(0.1f, 0.1f, 0.1f));
            return root.transform;
        }

        private static TrailRenderer MakeSkid(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // Z -> yukarı, iz yere yatar

            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 5f;
            tr.startWidth = 0.22f;
            tr.endWidth = 0.22f;
            tr.minVertexDistance = 0.08f;
            tr.numCapVertices = 2;
            tr.alignment = LineAlignment.TransformZ;
            tr.emitting = false;
            tr.startColor = new Color(0.05f, 0.05f, 0.05f, 0.65f);
            tr.endColor = new Color(0.05f, 0.05f, 0.05f, 0f);

            var sh = Shader.Find("Sprites/Default");
            if (sh != null) tr.sharedMaterial = new Material(sh);
            return tr;
        }

        private static void ConfigureSmoke(ParticleSystem ps)
        {
            var main = ps.main;
            main.startLifetime = 1.1f;
            main.startSpeed = 1.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            main.gravityModifier = -0.05f; // hafif yukarı süzülsün
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.rateOverTime = 0f; // CarExhaust kontrol eder

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.06f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.55f, 0.55f, 0.55f), 0f), new GradientColorKey(new Color(0.78f, 0.78f, 0.78f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.5f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            var sh = Shader.Find("Sprites/Default");
            if (sh != null) r.sharedMaterial = new Material(sh);
        }

        private static void Paint(GameObject go, Color c)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) return;
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            r.sharedMaterial = new Material(sh) { color = c };
        }
    }
}
#endif
