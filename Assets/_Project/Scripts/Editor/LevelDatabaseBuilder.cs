#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AracPark
{
    /// <summary>Levels klasöründeki tüm .json'ları tarayıp LevelDatabase'i günceller.</summary>
    public static class LevelDatabaseBuilder
    {
        const string ResDir = "Assets/_Project/Resources";
        const string DbPath = ResDir + "/LevelDatabase.asset";
        const string LevelsDir = "Assets/_Project/Levels";

        [MenuItem("Araç Park/Level Veritabanını Güncelle")]
        public static void Rebuild()
        {
            if (!AssetDatabase.IsValidFolder(ResDir)) AssetDatabase.CreateFolder("Assets/_Project", "Resources");

            var db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DbPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<LevelDatabase>();
                AssetDatabase.CreateAsset(db, DbPath);
            }

            db.levels.Clear();
            if (AssetDatabase.IsValidFolder(LevelsDir))
            {
                var found = new List<(int num, string name, TextAsset ta)>();
                foreach (var g in AssetDatabase.FindAssets("t:TextAsset", new[] { LevelsDir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    if (!path.EndsWith(".json")) continue;
                    var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                    if (ta == null) continue;
                    int num;
                    try
                    {
                        var d = JsonUtility.FromJson<LevelData>(ta.text);
                        if (d == null || d.levelNumber < 1 || string.IsNullOrWhiteSpace(d.levelName))
                            throw new System.FormatException("Level numarası veya adı geçersiz.");
                        num = d.levelNumber;
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogWarning($"LevelDatabase: geçersiz level atlandı ({path}): {ex.Message}");
                        continue;
                    }
                    found.Add((num, ta.name, ta));
                }
                found.Sort((a, b) => a.num != b.num ? a.num.CompareTo(b.num) : string.Compare(a.name, b.name, System.StringComparison.Ordinal));
                var usedNumbers = new HashSet<int>();
                foreach (var f in found)
                {
                    if (!usedNumbers.Add(f.num))
                    {
                        Debug.LogWarning($"LevelDatabase: yinelenen Level Number {f.num}; '{f.name}' veritabanına eklenmedi.");
                        continue;
                    }
                    db.levels.Add(f.ta);
                }
            }

            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log("Araç Park: LevelDatabase güncellendi (" + db.levels.Count + " seviye).");
        }
    }
}
#endif
