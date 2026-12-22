using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UIAnimKit.EditorTools
{
    /// <summary>Auto Setup'ın pencereden bağımsız mantığı: tarama, sınıflandırma ve uygulama.</summary>
    static class AutoSetupLogic
    {
        public enum Role { Button, Title, Text, Star, Icon }

        public sealed class Row
        {
            public GameObject Go;
            public string Path;
            public Role Role;
            public bool Include = true;
            public PresetInfo Preset;
            public UIAnimBase Existing;   // objede şu an olan animasyon (varsa)
        }

        /// <param name="includeAnimated">true: zaten animasyonu olan objeler de listelenir (değiştirmek için).</param>
        public static List<Row> Scan(GameObject root, IList<PresetInfo> all, bool includeAnimated)
        {
            var rows = new List<Row>();
            if (root == null) return rows;
            bool starsHandled = root.GetComponent<UIStarRating>() != null;   // yıldızları UIStarRating yönetiyor
            foreach (Transform child in root.transform)
                Collect(child, root.transform, 0, all, rows, includeAnimated, starsHandled);
            return rows;
        }

        static void Collect(Transform t, Transform root, int depth, IList<PresetInfo> all, List<Row> rows,
            bool includeAnimated, bool starsHandled)
        {
            GameObject go = t.gameObject;
            if (!go.activeSelf) return;
            if (go.GetComponent<UIConfetti>() != null || go.GetComponent<UISunburst>() != null) return;   // efekt objeleri

            UIAnimBase existing = go.GetComponent<UIAnimBase>();
            if (existing != null && !includeAnimated) return;

            bool leaf = go.GetComponent<Selectable>() != null || t.childCount == 0 || HoldsOnlyLabels(t);
            if (!leaf)
            {
                if (depth < 4) foreach (Transform c in t) Collect(c, root, depth + 1, all, rows, includeAnimated, starsHandled);
                return;
            }

            Role role = Classify(go);
            string lower = go.name.ToLowerInvariant();
            var row = new Row
            {
                Go = go,
                Role = role,
                Path = AnimationUtility.CalculateTransformPath(t, root),
                Preset = DefaultFor(role, all),
                // Arka plan/rozet gibi dekoratif elemanlar varsayılan olarak kapalı gelir
                Include = !(lower.EndsWith("_bg") || lower.Contains("background") || lower.StartsWith("badge"))
            };

            if (role == Role.Star && starsHandled && existing == null)
            {
                row.Include = false;   // UIStarRating bu yıldızları zaten sırayla gösteriyor
                row.Preset = null;
            }

            if (existing != null)
            {
                // Mevcut animasyon dropdown'da görünür; kullanıcı değiştirmedikçe dokunulmaz.
                row.Existing = existing;
                PresetInfo cur = BuiltIn(all, existing.GetType());
                if (cur != null) row.Preset = cur;
                row.Include = false;
            }
            rows.Add(row);
        }

        static bool IsTextGraphic(GameObject go)
        {
            foreach (Graphic g in go.GetComponents<Graphic>())
                if (g is Text || g.GetType().Name.StartsWith("TextMeshPro")) return true;
            return false;
        }

        /// <summary>İçinde sadece yazı (label) olan ikon/rozet gibi elemanlar tek parça sayılır.</summary>
        static bool HoldsOnlyLabels(Transform t)
        {
            if (t.GetComponent<Graphic>() == null || t.childCount == 0) return false;
            foreach (Transform c in t)
                if (c.childCount != 0 || !IsTextGraphic(c.gameObject)) return false;
            return true;
        }

        public static Role Classify(GameObject go)
        {
            string n = go.name.ToLowerInvariant();
            if (go.GetComponent<Selectable>() != null || n.Contains("button") || n.Contains("btn")) return Role.Button;

            if (IsTextGraphic(go))
                return (n.Contains("title") || n.Contains("header") || n.Contains("baslik") || n.Contains("başlık"))
                    ? Role.Title : Role.Text;

            if (n.Contains("star") || n.Contains("yildiz") || n.Contains("yıldız")) return Role.Star;
            return Role.Icon;
        }

        // ---- Preset arama (sadece hazır preset'ler; kullanıcı preset'leri ayrı)
        static PresetInfo BuiltIn(IList<PresetInfo> all, System.Type type)
        {
            return all.FirstOrDefault(p => !p.IsUser && p.Type == type);
        }

        public static PresetInfo Find(IList<PresetInfo> all, string typeName)
        {
            return all.FirstOrDefault(p => !p.IsUser && p.Type.Name == typeName);
        }

        public static string ExistingName(UIAnimBase a)
        {
            if (a == null) return "";
            PresetInfo p = BuiltIn(PresetCatalog.All.ToList(), a.GetType());
            return p != null ? p.Name : a.GetType().Name;
        }

        public static PresetInfo DefaultFor(Role role, IList<PresetInfo> all)
        {
            switch (role)
            {
                case Role.Button: return Find(all, "ButtonPop");
                case Role.Title: return Find(all, "TextDropIn");
                case Role.Text: return Find(all, "TextFloatUp");
                case Role.Star: return Find(all, "RewardPop");
                default: return Find(all, "PopupPop");
            }
        }

        public static PresetInfo DefaultPanel(GameObject root, IList<PresetInfo> all)
        {
            if (root == null) return null;

            // Panelde zaten bir animasyon varsa o seçili gelir (değiştirmedikçe dokunulmaz)
            UIAnimBase existing = root.GetComponent<UIAnimBase>();
            if (existing != null)
            {
                PresetInfo cur = BuiltIn(all, existing.GetType());
                if (cur != null) return cur;
            }

            string n = root.name.ToLowerInvariant();
            if (n.Contains("win") || n.Contains("victory") || n.Contains("complete")) return Find(all, "WinPanelPop");
            if (n.Contains("fail") || n.Contains("lose") || n.Contains("defeat") || n.Contains("gameover")) return Find(all, "FailPanelDrop");
            if (n.Contains("event")) return Find(all, "EventSlideLeft");
            return Find(all, "PopupPop");
        }

        public static PreviewShape ShapeFor(Role role)
        {
            switch (role)
            {
                case Role.Button: return PreviewShape.Button;
                case Role.Title:
                case Role.Text: return PreviewShape.Text;
                default: return PreviewShape.Icon;
            }
        }

        /// <summary>
        /// Component'leri ekler/değiştirir. Undo grubunu çağıran yönetir.
        /// Eklenen component sayısını döndürür; 'replaced' = silinen eski animasyon sayısı.
        /// </summary>
        public static int Apply(GameObject root, List<Row> rows, PresetInfo panelPreset,
            float startDelay, float stagger, bool addFeedback, bool replaceExisting, out int replaced)
        {
            int added = 0;
            replaced = 0;
            var items = new List<UIAnimBase>();

            // Panelin kendi animasyonu
            if (panelPreset != null)
            {
                UIAnimBase rootExisting = root.GetComponent<UIAnimBase>();
                if (rootExisting == null)
                {
                    UIAnimBase a = AnimReplace.CreateFromInfo(root, panelPreset);
                    AnimReplace.SetPlayOnEnable(a, true);
                    added++;
                }
                else if (replaceExisting && rootExisting.GetType() != panelPreset.Type)
                {
                    int removed;
                    UIAnimBase nu = AnimReplace.Replace(root, g => AnimReplace.CreateFromInfo(g, panelPreset), true, out removed);
                    if (nu != null)
                    {
                        AnimReplace.SetPlayOnEnable(nu, true);
                        added++;
                        replaced += removed;
                    }
                }
            }

            // Çocuk elemanlar
            foreach (Row r in rows)
            {
                if (!r.Include) continue;

                if (r.Preset != null)
                {
                    UIAnimBase a = null;
                    PresetInfo p = r.Preset;
                    if (r.Existing == null)
                    {
                        a = AnimReplace.CreateFromInfo(r.Go, p);
                        AnimReplace.SetPlayOnEnable(a, false);   // sırayı Sequence yönetir
                    }
                    else if (replaceExisting && (r.Existing.GetType() != p.Type || p.IsUser))
                    {
                        int removed;
                        a = AnimReplace.Replace(r.Go, g => AnimReplace.CreateFromInfo(g, p), true, out removed);
                        if (a != null) { AnimReplace.SetPlayOnEnable(a, false); replaced += removed; }
                    }
                    if (a != null) { items.Add(a); added++; }
                }

                if (addFeedback && r.Role == Role.Button && r.Go.GetComponent<ButtonFeedback>() == null)
                {
                    Undo.AddComponent<ButtonFeedback>(r.Go);
                    added++;
                }
            }

            if (items.Count > 0) added += AddToSequence(root, items, startDelay, stagger);
            return added;
        }

        static int AddToSequence(GameObject root, List<UIAnimBase> items, float startDelay, float stagger)
        {
            int added = 0;
            var seq = root.GetComponent<AnimSequence>();
            bool created = false;
            if (seq == null)
            {
                seq = Undo.AddComponent<AnimSequence>(root);
                created = true;
                added++;
            }

            var so = new SerializedObject(seq);
            SerializedProperty list = so.FindProperty("_items");

            // AnimSequence.Reset() çocukları kendisi toplar; yeni oluşturulduysa listeyi temizleyip sırayı biz belirleriz
            if (created) list.ClearArray();

            var present = new HashSet<UnityEngine.Object>();
            for (int i = 0; i < list.arraySize; i++)
                present.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);

            foreach (UIAnimBase it in items)
            {
                if (present.Contains(it)) continue;   // aynı eleman iki kez eklenmesin
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = it;
                present.Add(it);
            }

            so.FindProperty("_startDelay").floatValue = startDelay;
            so.FindProperty("_stagger").floatValue = stagger;
            so.ApplyModifiedProperties();
            return added;
        }
    }
}
