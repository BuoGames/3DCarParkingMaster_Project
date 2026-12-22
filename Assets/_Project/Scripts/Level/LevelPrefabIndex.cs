using System.Collections.Generic;
using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// id -> prefab eşlemesi. Level Editor bunu OTOMATİK doldurur (sen dokunmazsın);
    /// oyun runtime'da seviyeyi bu index ile kurar. Resources/LevelPrefabIndex olarak durur.
    /// </summary>
    public class LevelPrefabIndex : ScriptableObject
    {
        [System.Serializable]
        public class Entry { public string id; public GameObject prefab; }

        public List<Entry> entries = new List<Entry>();

        public GameObject Get(string id)
        {
            var e = entries.Find(x => x.id == id);
            return e != null ? e.prefab : null;
        }

#if UNITY_EDITOR
        public void Set(string id, GameObject prefab)
        {
            var e = entries.Find(x => x.id == id);
            if (e == null) { e = new Entry { id = id }; entries.Add(e); }
            e.prefab = prefab;
        }
#endif
    }
}
