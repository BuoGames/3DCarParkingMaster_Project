using System;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace UIAnimKit.EditorTools
{
    /// <summary>Pencere genelinde paylaşılan kalıcı ayarlar.</summary>
    static class KitSettings
    {
        const string ReplaceKey = "UIAnimKit.ReplaceExisting";
        const string SkinKey = "UIAnimKit.Skin";

        /// <summary>Açıkken yeni animasyon eklenince objedeki eski animasyon silinir.</summary>
        public static bool ReplaceExisting
        {
            get { return EditorPrefs.GetBool(ReplaceKey, true); }
            set { EditorPrefs.SetBool(ReplaceKey, value); }
        }

        /// <summary>Panel şablonlarında kullanılacak sprite/font seti (boşsa kit varsayılanları).</summary>
        public static UIAnimKitSkin Skin
        {
            get
            {
                string guid = EditorPrefs.GetString(SkinKey, "");
                if (string.IsNullOrEmpty(guid)) return null;
                string path = AssetDatabase.GUIDToAssetPath(guid);
                return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<UIAnimKitSkin>(path);
            }
            set
            {
                string guid = value == null ? "" : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(value));
                EditorPrefs.SetString(SkinKey, guid);
            }
        }
    }

    /// <summary>
    /// Bir objede animasyon varken yenisini eklerken eskisini değiştirir.
    /// Eski animasyon bir AnimSequence içindeyse yenisi sıradaki yerini alır; Play On Enable ayarı da korunur.
    /// </summary>
    static class AnimReplace
    {
        /// <summary>Objedeki tüm eski animasyonları yenisiyle değiştirir.</summary>
        public static UIAnimBase Replace(GameObject go, Func<GameObject, UIAnimBase> add, bool replaceExisting, out int removed)
        {
            UIAnimBase[] olds = replaceExisting ? go.GetComponents<UIAnimBase>() : new UIAnimBase[0];
            return ReplaceCore(go, olds, add, out removed);
        }

        /// <summary>Sadece verilen tek animasyonu değiştirir (objedeki diğer preset'lere dokunmaz).</summary>
        public static UIAnimBase ReplaceOne(UIAnimBase old, Func<GameObject, UIAnimBase> add, out int removed)
        {
            return ReplaceCore(old.gameObject, new[] { old }, add, out removed);
        }

        static UIAnimBase ReplaceCore(GameObject go, UIAnimBase[] olds, Func<GameObject, UIAnimBase> add, out int removed)
        {
            removed = 0;
            AnimSequence[] seqs = olds.Length > 0 ? go.GetComponentsInParent<AnimSequence>(true) : new AnimSequence[0];

            UIAnimBase nu = add(go);
            if (nu == null || olds.Length == 0) return nu;

            // Eski animasyonun "ilk oynatma" davranışını yenisi devralır
            SetPlayOnEnable(nu, olds[0].PlayOnEnable);

            foreach (AnimSequence seq in seqs) SwapInSequence(seq, olds, nu);

            foreach (UIAnimBase old in olds)
            {
                if (old == null || old == nu) continue;
                Undo.DestroyObjectImmediate(old);
                removed++;
            }
            return nu;
        }

        static void SwapInSequence(AnimSequence seq, UIAnimBase[] olds, UIAnimBase nu)
        {
            var so = new SerializedObject(seq);
            SerializedProperty list = so.FindProperty("_items");
            if (list == null) return;

            bool replaced = false, changed = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty el = list.GetArrayElementAtIndex(i);
                var cur = el.objectReferenceValue as UIAnimBase;
                if (cur == null || Array.IndexOf(olds, cur) < 0) continue;

                // İlk eşleşme yenisiyle değişir; diğer eski kayıtlar boşaltılır (Sequence null'ları atlar)
                el.objectReferenceValue = replaced ? null : nu;
                replaced = true;
                changed = true;
            }
            if (changed) so.ApplyModifiedProperties();
        }

        public static void SetPlayOnEnable(UIAnimBase c, bool value)
        {
            if (c == null) return;
            var so = new SerializedObject(c);
            SerializedProperty p = so.FindProperty("_playOnEnable");
            if (p == null) return;
            p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(c);
        }

        /// <summary>Preset'i (kullanıcı preset'i dahil) varsayılan/kaydedilmiş değerleriyle yeni component olarak ekler.</summary>
        public static UIAnimBase CreateFromInfo(GameObject go, PresetInfo info)
        {
            var c = Undo.AddComponent(go, info.Type) as UIAnimBase;
            if (c == null) return null;
            c.ApplyDefaults();
            if (!string.IsNullOrEmpty(info.UserJson)) JsonUtility.FromJsonOverwrite(info.UserJson, c);
            EditorUtility.SetDirty(c);
            return c;
        }

        /// <summary>Galerideki önizleme instance'ının ayarlarını kopyalayarak yeni component ekler.</summary>
        public static UIAnimBase AddFromTemplate(GameObject go, UIAnimBase template, bool clipboardReady)
        {
            UIAnimBase[] before = go.GetComponents<UIAnimBase>();

            if (clipboardReady && ComponentUtility.PasteComponentAsNew(go))
            {
                foreach (UIAnimBase c in go.GetComponents<UIAnimBase>())
                    if (Array.IndexOf(before, c) < 0) return c;
            }

            // Yedek yol: temiz ekle + değerleri kopyala
            var added = Undo.AddComponent(go, template.GetType()) as UIAnimBase;
            if (added != null) EditorUtility.CopySerialized(template, added);
            return added;
        }
    }
}
