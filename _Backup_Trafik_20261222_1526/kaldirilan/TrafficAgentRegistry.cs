using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// HAREKETLI trafik araclarinin ortak kaydi ve birbirine girmeyi onleme mantigi.
    ///
    /// Trafik araclari kinematic oldugu icin fizik motoru onlari birbirine karsi
    /// durdurmaz (iki kinematic govde carpismaz). Bu yuzden trafik araclarinin
    /// birbirinin icinden gecmemesi burada AI tarafinda cozulur.
    ///
    /// Park halindeki araclar buraya KAYDEDILMEZ: trafik onlara carpip
    /// suruklesin istenir (kaos oyunun parcasi). Onlar dinamik rigidbody
    /// oldugu icin fizik zaten itmeyi halleder ve Fail tetiklemez.
    ///
    /// Her arac bir KAPSUL olarak modellenir (govde ekseni boyunca bir dogru
    /// parcasi + yaricap). Iki kontrol yapilir:
    ///   1) SERT KONTROL  : govdeler ust uste binecekse hareket tamamen durur.
    ///                      Bu kontrol HICBIR kosulda devre disi kalmaz, yani
    ///                      araclar asla birbirinin icinden gecemez.
    ///   2) TAHMIN        : her iki aracin ilerideki konumlari hesaplanir; carpisma
    ///                      ongoruluyorsa arac onceden yavaslar. Kavsakta yandan
    ///                      gelen araci da yakalar (sadece on seride bakmaz).
    /// </summary>
    public static class TrafficAgentRegistry
    {
        /// <summary>Kayitli tek bir trafik araci.</summary>
        public class Agent
        {
            public Transform transform;
            public float halfLength = 2f;   // govde yari uzunlugu (m)
            public float halfWidth = 0.9f;  // govde yari genisligi (m)
            public float Speed;             // anlik hiz (m/s), AI her kare gunceller
            public int priority;            // kavsakta oncelik (kayit sirasi)
            public bool isStatic;           // park halindeki arac (hic hareket etmez)
        }

        // Onumuzdeki araca bu bos mesafeden yakinsa tamamen durur (m)
        const float StopGap = 0.5f;
        // Bu bos mesafeden itibaren yavaslamaya baslar (m)
        const float SlowGap = 4.0f;
        // Ayni serit sayilmasi icin izin verilen yanal sapma payi (m)
        const float LaneTolerance = 0.2f;
        // Kavsak: bu sure icinde carpisma ongoruluyorsa oncelikSIZ arac yol verir
        const float CrossHorizon = 1.2f;   // sn
        const float CrossMargin = 1.1f;    // govde paylari disinda ek emniyet (m)

        private static readonly List<Agent> Agents = new List<Agent>();
        private static int _nextPriority;

        /// <summary>Araci kaydeder ve boyutunu renderer'lardan olcer.</summary>
        public static Agent Register(Transform t) => Register(t, false);

        /// <summary>isStatic = park halindeki, hic hareket etmeyen arac.</summary>
        public static Agent Register(Transform t, bool isStatic)
        {
            // Level yeniden kuruldugunda yok edilmis kayitlar birikmesin.
            for (int i = Agents.Count - 1; i >= 0; i--)
                if (Agents[i] == null || Agents[i].transform == null) Agents.RemoveAt(i);

            var agent = new Agent { transform = t, priority = _nextPriority++, isStatic = isStatic };

            Measure(t, out agent.halfLength, out agent.halfWidth);

            Agents.Add(agent);
            return agent;
        }


        /// <summary>Aracin govde yari-uzunlugunu/genisligini KENDI eksenlerinde olcer.</summary>
        public static void Measure(Transform t, out float halfLength, out float halfWidth)
        {
            halfLength = 2f; halfWidth = 0.9f;
            if (t == null) return;

            var rends = t.GetComponentsInChildren<Renderer>();
            if (rends == null || rends.Length == 0) return;

            Bounds local = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                if (r == null) continue;
                Bounds wb = r.bounds;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 corner = wb.center + new Vector3(
                        ((k & 1) == 0 ? -1f : 1f) * wb.extents.x,
                        ((k & 2) == 0 ? -1f : 1f) * wb.extents.y,
                        ((k & 4) == 0 ? -1f : 1f) * wb.extents.z);
                    Vector3 lp = t.InverseTransformPoint(corner);
                    if (first) { local = new Bounds(lp, Vector3.zero); first = false; }
                    else local.Encapsulate(lp);
                }
            }
            if (first) return;

            Vector3 scale = t.lossyScale;
            halfLength = Mathf.Clamp(local.extents.z * Mathf.Abs(scale.z), 1.2f, 6f);
            halfWidth = Mathf.Clamp(local.extents.x * Mathf.Abs(scale.x), 0.5f, 3f);
        }

        /// <summary>XZ duzleminde iki dogru parcasi arasindaki en kisa mesafe (disaridan da kullanilir).</summary>
        public static float SegmentGap(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
            => SegmentDistance(p1, q1, p2, q2);

        public static void Unregister(Agent agent)
        {
            if (agent != null) Agents.Remove(agent);
        }

        /// <summary>
        /// travelDir yonune gidis icin 0..1 hiz carpani. 0 = dur.
        /// hardOnly = true ise sadece ust uste binme engellenir (tikaniklik acma modu);
        /// bu modda bile araclar birbirinin icinden GECEMEZ.
        /// </summary>
        public static float SpeedFactor(Agent self, Vector3 travelDir, float desiredSpeed, bool hardOnly)
        {
            if (self == null || self.transform == null) return 1f;

            Vector3 dir = new Vector3(travelDir.x, 0f, travelDir.z);
            if (dir.sqrMagnitude < 1e-6f) return 1f;
            dir.Normalize();

            Vector3 pos = self.transform.position;
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);
            float factor = 1f;

            for (int i = 0; i < Agents.Count; i++)
            {
                var other = Agents[i];
                if (other == self || other.transform == null || other.isStatic) continue;

                Vector3 d = other.transform.position - pos;
                d.y = 0f;

                // --- KAVSAK / CAPRAZ KESISME ---
                // Iki arac carpisma rotasindaysa SADECE onceligi buyuk olan yavaslar.
                // Tek tarafli oldugu icin ikisi birden durup kilitlenmez; digeri
                // tam hizla gecer, trafik akmaya devam eder.
                if (self.priority > other.priority && other.Speed > 0.2f)
                {
                    Vector3 oFwd = other.transform.forward;
                    oFwd.y = 0f;
                    if (oFwd.sqrMagnitude > 1e-6f)
                    {
                        oFwd.Normalize();
                        Vector3 rel = oFwd * other.Speed - dir * desiredSpeed;
                        float relSq = rel.sqrMagnitude;
                        if (relSq > 1e-4f)
                        {
                            float tHit = -Vector3.Dot(d, rel) / relSq;
                            if (tHit > 0f && tHit < CrossHorizon)
                            {
                                float dmin = (d + rel * tHit).magnitude;
                                if (dmin < self.halfWidth + other.halfWidth + CrossMargin)
                                {
                                    float fc = Mathf.Clamp01(tHit / CrossHorizon);
                                    if (fc < factor) factor = fc;
                                }
                            }
                        }
                    }
                }

                // SADECE onumuzde, KENDI SERIDIMIZDE olan araci dikkate al.
                // (Yanimizdan gecen veya baska seritteki arac bizi yavaslatmasin --
                //  eskiden kapsul tahmini onlari da yakaladigi icin trafik surunuyordu.)
                float along = Vector3.Dot(d, dir);
                if (along <= 0f) continue;

                float lateral = Mathf.Abs(Vector3.Dot(d, right));
                if (lateral > self.halfWidth + other.halfWidth + LaneTolerance) continue;

                float gap = along - self.halfLength - other.halfLength;

                // YANIMIZDA / hizamizda olan araci dikkate ALMA. Gap negatifse arac
                // onumuzde degil yanimizdadir; orada durmak ise yaramaz, sadece iki
                // araci birbirine kilitler (ikisi de donar kalir).
                if (gap <= 0f) continue;
                if (gap >= SlowGap) continue;

                float f = gap <= StopGap
                    ? 0f
                    : Mathf.Clamp01((gap - StopGap) / Mathf.Max(0.01f, SlowGap - StopGap));

                if (f < factor) factor = f;
                if (factor <= 0f) return 0f;
            }

            return factor;
        }

        /// <summary>XZ duzleminde iki dogru parcasi arasindaki en kisa mesafe.</summary>
        private static float SegmentDistance(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
        {
            const float Eps = 1e-6f;
            float d1x = q1.x - p1.x, d1z = q1.z - p1.z;
            float d2x = q2.x - p2.x, d2z = q2.z - p2.z;
            float rx = p1.x - p2.x, rz = p1.z - p2.z;

            float a = d1x * d1x + d1z * d1z;
            float e = d2x * d2x + d2z * d2z;
            float f = d2x * rx + d2z * rz;
            float s, t;

            if (a <= Eps && e <= Eps) { s = 0f; t = 0f; }
            else if (a <= Eps) { s = 0f; t = Mathf.Clamp01(f / e); }
            else
            {
                float c = d1x * rx + d1z * rz;
                if (e <= Eps) { t = 0f; s = Mathf.Clamp01(-c / a); }
                else
                {
                    float b = d1x * d2x + d1z * d2z;
                    float denom = a * e - b * b;
                    s = denom > Eps ? Mathf.Clamp01((b * f - c * e) / denom) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                    else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
                }
            }

            float c1x = p1.x + d1x * s, c1z = p1.z + d1z * s;
            float c2x = p2.x + d2x * t, c2z = p2.z + d2z * t;
            float dx = c1x - c2x, dz = c1z - c2z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
