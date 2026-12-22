using UnityEngine;

namespace AracPark
{
    /// <summary>
    /// Yerleştirilen her objeye eklenir; hangi katalog parçası olduğunu (id) tutar.
    /// Kaydederken editör bunu okuyup JSON'a yazar.
    /// </summary>
    public class LevelItem : MonoBehaviour
    {
        public string id;
        public string category;
    }
}
