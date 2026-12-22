using UnityEngine;

namespace AracPark
{
    /// <summary>Garaj ilerlemesi: seçili araç + açılmış araçlar (PlayerPrefs).</summary>
    public static class GarageProgress
    {
        const string SelKey = "garage_selected";

        public static int Selected
        {
            get => PlayerPrefs.GetInt(SelKey, 0);
            set { PlayerPrefs.SetInt(SelKey, value); PlayerPrefs.Save(); }
        }

        public static bool IsUnlocked(CarCatalog cat, int i)
        {
            var e = cat != null ? cat.Get(i) : null;
            if (e == null) return false;
            if (e.free || i == 0) return true;
            return PlayerPrefs.GetInt("car_unlocked_" + e.id, 0) == 1;
        }

        public static void Unlock(CarCatalog.Entry e)
        {
            if (e == null) return;
            PlayerPrefs.SetInt("car_unlocked_" + e.id, 1);
            PlayerPrefs.Save();
        }

        public static GameObject SelectedPrefab(CarCatalog cat)
        {
            if (cat == null || cat.Count == 0) return null;
            var e = cat.Get(Mathf.Clamp(Selected, 0, cat.Count - 1));
            return e != null ? e.prefab : null;
        }
    }
}
