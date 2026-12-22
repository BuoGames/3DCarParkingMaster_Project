using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace UIAnimKit
{
    /// <summary>
    /// Bir panelin çocuk animasyonlarını sırayla (stagger) başlatır.
    /// Win panelinde başlık, yıldızlar, butonlar tek tek açılsın gibi senaryolar için.
    /// Elemanların "Play On Enable" ayarı kapalı olmalı (Auto Setup bunu kendisi yapar).
    /// </summary>
    [AddComponentMenu("UIAnimKit/Sequence (Stagger)")]
    public class AnimSequence : MonoBehaviour
    {
        [Header("Elemanlar (listedeki sırayla oynar)")]
        [SerializeField] List<UIAnimBase> _items = new List<UIAnimBase>();

        [Header("Zamanlama")]
        [SerializeField, Min(0f), Tooltip("İlk elemandan önce beklenecek süre (sn).")]
        float _startDelay = 0.25f;
        [SerializeField, Min(0f), Tooltip("Her eleman arasındaki gecikme (sn).")]
        float _stagger = 0.08f;
        [SerializeField, Tooltip("Ters oynatırken (kapanış) sırayı da tersine çevir.")]
        bool _reverseOrderWhenReversed = true;

        [Header("Davranış")]
        [SerializeField] bool _playOnEnable = true;

        public UnityEvent onComplete;
        public event System.Action Completed;

        readonly List<UIAnimBase> _subscribed = new List<UIAnimBase>();
        System.Action _itemDone;
        int _remaining;
        bool _playQueued;

        public IReadOnlyList<UIAnimBase> Items { get { return _items; } }
        public float StartDelay { get { return _startDelay; } set { _startDelay = Mathf.Max(0f, value); } }
        public float Stagger { get { return _stagger; } set { _stagger = Mathf.Max(0f, value); } }

        public void Play() { Play(false); }
        public void PlayReverse() { Play(true); }

        public void Play(bool reverse)
        {
            Unsubscribe();
            if (_itemDone == null) _itemDone = OnItemDone;

            int n = _items.Count;
            int order = 0;
            _remaining = 0;

            for (int k = 0; k < n; k++)
            {
                int i = (reverse && _reverseOrderWhenReversed) ? n - 1 - k : k;
                UIAnimBase a = _items[i];
                if (a == null) continue;

                float extra = _startDelay + order * _stagger;
                if (!a.PlayInternal(reverse, extra)) continue;
                order++;

                // Sonsuz döngüdeki (idle) elemanlar "bitmez"; tamamlanma sayımına katılmaz.
                if (!a.IsInfiniteLoop)
                {
                    a.Completed += _itemDone;
                    _subscribed.Add(a);
                    _remaining++;
                }
            }
        }

        public void Stop()
        {
            Unsubscribe();
            for (int i = 0; i < _items.Count; i++)
                if (_items[i] != null) _items[i].Stop();
        }

        /// <summary>Bu objenin altındaki tüm UIAnimBase'leri hiyerarşi sırasıyla listeye toplar.</summary>
        public void Collect()
        {
            var found = new List<UIAnimBase>();
            GetComponentsInChildren(true, found);
            _items.Clear();
            for (int i = 0; i < found.Count; i++)
                if (found[i].gameObject != gameObject) _items.Add(found[i]);
        }

        void OnItemDone()
        {
            if (--_remaining > 0) return;
            Unsubscribe();
            if (onComplete != null) onComplete.Invoke();
            if (Completed != null) Completed.Invoke();
        }

        void Unsubscribe()
        {
            for (int i = 0; i < _subscribed.Count; i++)
                if (_subscribed[i] != null) _subscribed[i].Completed -= _itemDone;
            _subscribed.Clear();
        }

        // Çocukların OnEnable'ı bizden sonra çalışabilir; oynatmayı frame sonuna erteleyip hepsini yeniden hizalarız.
        void OnEnable() { if (_playOnEnable) _playQueued = true; }
        void LateUpdate() { if (_playQueued) { _playQueued = false; Play(false); } }
        void OnDisable() { _playQueued = false; Unsubscribe(); }

        void Reset() { Collect(); }

#if UNITY_EDITOR
        [ContextMenu("Collect Children")]
        void CollectInEditor()
        {
            UnityEditor.Undo.RecordObject(this, "Collect Children");
            Collect();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
