using System;
using UnityEngine;
using UnityEngine.UI;

namespace UIAnimKit
{
    /// <summary>
    /// Onay penceresi. Kod: UIConfirmDialog.Ask("Çıkış", "Emin misin?", () => Application.Quit());
    /// Aynı objede UIPanel varsa onun açılış/kapanış animasyonu kullanılır, yoksa SetActive.
    /// Panel Templates > Confirm Dialog ile hazır oluşturabilirsin.
    /// </summary>
    [AddComponentMenu("UIAnimKit/UI/UI Confirm Dialog")]
    public class UIConfirmDialog : MonoBehaviour
    {
        [SerializeField] Graphic _title;
        [SerializeField] Graphic _message;
        [SerializeField] Button _confirm;
        [SerializeField] Button _cancel;
        [SerializeField] Graphic _confirmLabel;
        [SerializeField] Graphic _cancelLabel;

        static UIConfirmDialog _inst;
        public static UIConfirmDialog Instance
        {
            get
            {
                if (_inst == null) _inst = FindFirstObjectByType<UIConfirmDialog>(FindObjectsInactive.Include);
                return _inst;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _inst = null; }

        Action<string> _titleSet, _messageSet, _confirmSet, _cancelSet;
        Action _onConfirm, _onCancel;
        bool _wired;

        public static void Ask(string title, string message, Action onConfirm, Action onCancel = null,
            string confirmText = null, string cancelText = null)
        {
            UIConfirmDialog d = Instance;
            if (d == null) { Debug.LogWarning("[UIAnimKit] Sahnede UIConfirmDialog yok. Panel Templates > Confirm Dialog ile oluştur."); return; }
            d.Show(title, message, onConfirm, onCancel, confirmText, cancelText);
        }

        public void Show(string title, string message, Action onConfirm, Action onCancel = null,
            string confirmText = null, string cancelText = null)
        {
            EnsureWired();
            UITextBinder.Set(_titleSet, title);
            UITextBinder.Set(_messageSet, message);
            UITextBinder.Set(_confirmSet, confirmText);
            UITextBinder.Set(_cancelSet, cancelText);
            _onConfirm = onConfirm;
            _onCancel = onCancel;

            var panel = GetComponent<UIPanel>();
            if (panel != null) panel.Open();
            else gameObject.SetActive(true);
        }

        void EnsureWired()
        {
            if (_wired) return;
            _wired = true;
            _inst = this;
            _titleSet = UITextBinder.Bind(_title);
            _messageSet = UITextBinder.Bind(_message);
            _confirmSet = UITextBinder.Bind(_confirmLabel);
            _cancelSet = UITextBinder.Bind(_cancelLabel);
            if (_confirm != null) _confirm.onClick.AddListener(OnConfirmClicked);
            if (_cancel != null) _cancel.onClick.AddListener(OnCancelClicked);
        }

        void OnConfirmClicked()
        {
            Action cb = _onConfirm;
            Clear();
            Dismiss();
            if (cb != null) cb();
        }

        void OnCancelClicked()
        {
            Action cb = _onCancel;
            Clear();
            Dismiss();
            if (cb != null) cb();
        }

        void Clear() { _onConfirm = null; _onCancel = null; }

        void Dismiss()
        {
            var panel = GetComponent<UIPanel>();
            if (panel != null) panel.Close();
            else gameObject.SetActive(false);
        }
    }
}
