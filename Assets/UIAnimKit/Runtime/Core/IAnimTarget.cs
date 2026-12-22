using UnityEngine;

namespace UIAnimKit
{
    /// <summary>
    /// Animasyonların hedefi. Preset'ler sadece bu arayüzle konuşur; böylece aynı preset
    /// uGUI, TextMeshPro, world objeleri ve UI Toolkit üzerinde çalışır.
    /// Position: UGUI'de anchoredPosition, world'de localPosition, UITK'de translate (px).
    /// Preset'ler değerleri her zaman Origin* (başlangıç/orijinal) değerlerine göre hesaplar.
    /// </summary>
    public interface IAnimTarget
    {
        bool IsValid { get; }

        /// <summary>Mevcut değerleri "orijinal" olarak kaydeder.</summary>
        void Capture();
        /// <summary>Kaydedilmiş orijinal değerleri geri yükler.</summary>
        void Restore();

        Vector3 OriginPosition { get; }
        Vector3 OriginScale { get; }
        float OriginRotation { get; }
        float OriginAlpha { get; }
        Color OriginColor { get; }

        /// <summary>Ekranın/canvas'ın boyutu (ofsetleri ekran yüzdesine çevirmek için).</summary>
        Vector2 ReferenceSize { get; }

        void SetPosition(Vector3 position);
        void SetScale(Vector3 scale);
        void SetRotation(float zDegrees);
        void SetAlpha(float alpha);
        void SetColor(Color color);
    }
}
