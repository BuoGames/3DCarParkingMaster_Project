using UnityEngine;

namespace UIAnimKit
{
    /// <summary>
    /// Panel şablonlarının kullanacağı kendi sprite ve fontların. Boş bırakılanlar için kitin ürettiği varsayılanlar kullanılır.
    /// Oluştur: Project'te sağ tık > Create > UIAnimKit > Skin. Panel Templates sekmesinden seçilir.
    /// </summary>
    [CreateAssetMenu(fileName = "UIAnimKitSkin", menuName = "UIAnimKit/Skin")]
    public class UIAnimKitSkin : ScriptableObject
    {
        [Tooltip("Buton, panel ve rozet arka planı (9-slice önerilir).")] public Sprite roundedRect;
        [Tooltip("İkon ve kapat butonu zemini.")] public Sprite circle;
        [Tooltip("Yıldız sprite'ı.")] public Sprite star;
        [Tooltip("Legacy Text kullanılırsa font.")] public Font legacyFont;
        [Tooltip("TextMeshPro kullanılırsa TMP_FontAsset.")] public Object tmpFont;
    }
}
