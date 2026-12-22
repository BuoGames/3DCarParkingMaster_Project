using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>
    /// Selected Object sekmesi: seçili objenin (ve sıralı açılışının) tüm animasyonlarını tek listede yönet:
    /// süre/gecikme düzenle, değiştir, sil, sırayı değiştir, sahnede oynat.
    /// </summary>
    sealed class ManagerTab : TabView
    {
        GameObject _go;
        bool _visible;
        ScrollView _scroll;
        List<PresetInfo> _all;
        List<string> _choices;

        public ManagerTab(IUIAnimKitHost host) : base(host) { }

        public override string Hint { get { return "Süre/gecikme düzenle, değiştir, sırala, sahnede oynat"; } }

        public override void Build()
        {
            Root = new VisualElement().Grow();
            Root.style.minHeight = 0;

            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.style.flexGrow = 1;
            _scroll.contentContainer.style.paddingLeft = 12;
            _scroll.contentContainer.style.paddingRight = 12;
            _scroll.contentContainer.style.paddingTop = 10;
            Root.Add(_scroll);

            VisualElement bar = new VisualElement().Row().Pad(8, 12).Bg(Theme.Panel).BorderT(1, Theme.Border);
            bar.style.alignItems = Align.Center;
            var info = new Label("Sahnede önizleme Play'e basmadan çalışır; bitince obje eski haline döner.").TextStyle(11, Theme.Muted);
            bar.Add(info);
            bar.Add(new VisualElement().Grow());

            var play = new Button(() => Play(false)) { text = "▶ Sahnede Oynat" };
            play.style.marginRight = 6;
            var rev = new Button(() => Play(true)) { text = "◀ Ters Oynat" };
            rev.style.marginRight = 6;
            var stop = new Button(() => ScenePreview.Stop()) { text = "■ Durdur" };
            bar.Add(play); bar.Add(rev); bar.Add(stop);
            Root.Add(bar);
        }

        public override void OnShow()
        {
            _visible = true;
            _all = PresetCatalog.All.ToList();
            _choices = new List<string> { "Değiştir..." };
            _choices.AddRange(_all.Select(p => p.Category + " / " + p.Name));
            Undo.undoRedoPerformed -= OnUndo;
            Undo.undoRedoPerformed += OnUndo;
            Refresh();
        }

        public override void OnHide()
        {
            _visible = false;
            Undo.undoRedoPerformed -= OnUndo;
            ScenePreview.Stop();
        }

        public override void OnSelectionChanged() { if (_visible) Refresh(); }

        void OnUndo() { if (_visible) Refresh(); }

        void Play(bool reverse)
        {
            if (_go == null) { Host.SetStatus("Önce bir obje seç."); return; }
            string error;
            if (!ScenePreview.Play(_go, reverse, out error)) Host.SetStatus(error);
        }

        // ------------------------------------------------------------------ Liste
        void Refresh()
        {
            VisualElement c = _scroll.contentContainer;
            c.Clear();

            GameObject sel = Selection.activeGameObject;
            _go = (sel != null && !EditorUtility.IsPersistent(sel)) ? sel : null;
            if (_go == null)
            {
                var hint = new Label("Hierarchy'den bir obje veya panel seç. Üzerindeki ve altındaki tüm UIAnimKit bileşenleri burada listelenir.")
                    .TextStyle(12, Theme.Muted);
                hint.style.whiteSpace = WhiteSpace.Normal;
                hint.style.marginTop = 14;
                c.Add(hint);
                return;
            }

            c.Add(new Label(_go.name).TextStyle(15, Theme.Accent, true));

            // 1) Bu objedeki bileşenler
            c.Add(Section("BU OBJEDEKİ BİLEŞENLER"));
            UIAnimBase[] anims = _go.GetComponents<UIAnimBase>();
            foreach (UIAnimBase a in anims) c.Add(BuildAnimRow(a, null));
            foreach (Component k in KitComponents(_go)) c.Add(BuildKitRow(k));
            if (anims.Length == 0 && !KitComponents(_go).Any())
                c.Add(new Label("Bu objede UIAnimKit bileşeni yok.").TextStyle(11.5f, Theme.Muted));
            c.Add(BuildAddRow());

            // 2) Sıralı açılış
            var inSeq = new HashSet<UIAnimBase>();
            AnimSequence seq = _go.GetComponent<AnimSequence>();
            if (seq != null)
            {
                foreach (UIAnimBase it in seq.Items) if (it != null) inSeq.Add(it);
                c.Add(BuildSequence(seq));
            }

            // 3) Sequence dışındaki animasyonlu çocuklar
            var others = _go.GetComponentsInChildren<UIAnimBase>(true)
                .Where(a => a.gameObject != _go && !inSeq.Contains(a)).ToList();
            if (others.Count > 0)
            {
                c.Add(Section("DİĞER ANİMASYONLU ÇOCUKLAR (" + others.Count + ")"));
                foreach (UIAnimBase a in others) c.Add(BuildAnimRow(a, _go.transform));
            }
        }

        static Label Section(string text)
        {
            var l = new Label(text).TextStyle(10, Theme.Muted, true);
            l.style.marginTop = 14;
            l.style.marginBottom = 4;
            return l;
        }

        static IEnumerable<Component> KitComponents(GameObject go)
        {
            foreach (Component k in go.GetComponents<Component>())
            {
                if (k == null) continue;
                Type t = k.GetType();
                if (t.Namespace != "UIAnimKit") continue;
                if (k is UIAnimBase || k is AnimSequence) continue;
                yield return k;
            }
        }

        // ------------------------------------------------------------------ Animasyon satırı
        VisualElement BuildAnimRow(UIAnimBase a, Transform relativeTo)
        {
            var row = new VisualElement().Bg(Theme.Card).Radius(6).Pad(6, 8);
            row.style.marginBottom = 4;

            var head = new VisualElement().Row();
            head.style.alignItems = Align.Center;
            string title = AutoSetupLogic.ExistingName(a);
            if (relativeTo != null) title += "   ·   " + AnimationUtility.CalculateTransformPath(a.transform, relativeTo);
            head.Add(new Label(title).TextStyle(12, Theme.Text, true).Ellipsis());
            head.Children().First().style.flexGrow = 1;

            var dd = new DropdownField(_choices, 0);
            dd.style.width = 150;
            dd.RegisterValueChangedCallback(e =>
            {
                if (dd.index <= 0) return;
                ReplaceAnim(a, _all[dd.index - 1]);
            });
            head.Add(dd);

            var del = new Button(() => RemoveComponent(a)) { text = "Sil" };
            del.style.marginLeft = 4;
            head.Add(del);
            row.Add(head);

            // Süre / gecikme / ease: doğrudan component'e bağlı (Undo destekli)
            var so = new SerializedObject(a);
            var fields = new VisualElement().Row();
            fields.style.marginTop = 4;
            fields.Add(NumberField("Süre", so.FindProperty("_duration")));
            fields.Add(NumberField("Gecikme", so.FindProperty("_delay")));
            var ease = new PropertyField(so.FindProperty("_ease"), "Ease");
            ease.style.flexGrow = 1.4f;
            ease.Bind(so);
            fields.Add(ease);
            row.Add(fields);
            return row;
        }

        static FloatField NumberField(string label, SerializedProperty prop)
        {
            var f = new FloatField(label);
            f.labelElement.style.minWidth = 50;
            f.labelElement.style.width = 50;
            f.style.flexGrow = 1;
            f.style.marginRight = 8;
            f.BindProperty(prop);
            return f;
        }

        void ReplaceAnim(UIAnimBase old, PresetInfo info)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("UIAnimKit: " + info.Name);
            int group = Undo.GetCurrentGroup();

            int removed;
            AnimReplace.ReplaceOne(old, g => AnimReplace.CreateFromInfo(g, info), out removed);

            Undo.CollapseUndoOperations(group);
            Host.SetStatus("Değiştirildi: " + info.Name);
            Root.schedule.Execute(Refresh);
        }

        void RemoveComponent(Component c)
        {
            var anim = c as UIAnimBase;
            if (anim != null) RemoveFromSequences(anim);
            Undo.DestroyObjectImmediate(c);
            Host.SetStatus("Silindi: " + c.GetType().Name);
            Root.schedule.Execute(Refresh);
        }

        static void RemoveFromSequences(UIAnimBase a)
        {
            foreach (AnimSequence seq in a.GetComponentsInParent<AnimSequence>(true))
            {
                var so = new SerializedObject(seq);
                SerializedProperty list = so.FindProperty("_items");
                bool changed = false;
                for (int i = list.arraySize - 1; i >= 0; i--)
                {
                    SerializedProperty el = list.GetArrayElementAtIndex(i);
                    if (el.objectReferenceValue != a) continue;
                    el.objectReferenceValue = null;
                    list.DeleteArrayElementAtIndex(i);   // referans dizilerinde ilk çağrı boşaltır, ikincisi siler
                    changed = true;
                }
                if (changed) so.ApplyModifiedProperties();
            }
        }

        // ------------------------------------------------------------------ Diğer UIAnimKit bileşenleri
        VisualElement BuildKitRow(Component k)
        {
            var row = new VisualElement().Row().Bg(Theme.Card).Radius(6).Pad(6, 8);
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 4;
            var name = new Label(ObjectNames.NicifyVariableName(k.GetType().Name)).TextStyle(12, Theme.Text, true);
            name.style.flexGrow = 1;
            row.Add(name);

            var ping = new Button(() => { Selection.activeGameObject = k.gameObject; EditorGUIUtility.PingObject(k); }) { text = "Inspector" };
            row.Add(ping);
            var del = new Button(() => RemoveComponent(k)) { text = "Sil" };
            del.style.marginLeft = 4;
            row.Add(del);
            return row;
        }

        static readonly KeyValuePair<string, Type>[] Addable =
        {
            new KeyValuePair<string, Type>("Button Feedback", typeof(ButtonFeedback)),
            new KeyValuePair<string, Type>("UI Panel (Open/Close)", typeof(UIPanel)),
            new KeyValuePair<string, Type>("UI Shine", typeof(UIShine)),
            new KeyValuePair<string, Type>("UI Star Rating", typeof(UIStarRating)),
            new KeyValuePair<string, Type>("UI Count Up", typeof(UICountUp)),
            new KeyValuePair<string, Type>("UI Text FX (TMP)", typeof(UITextFX)),
            new KeyValuePair<string, Type>("UI Collect Fly", typeof(UICollectFly)),
            new KeyValuePair<string, Type>("Anim Sequence", typeof(AnimSequence)),
        };

        VisualElement BuildAddRow()
        {
            var names = new List<string> { "Bileşen ekle..." };
            names.AddRange(Addable.Select(a => a.Key));
            var dd = new DropdownField(names, 0);
            dd.style.marginTop = 4;
            dd.RegisterValueChangedCallback(e =>
            {
                if (dd.index <= 0) return;
                Type t = Addable[dd.index - 1].Value;
                if (_go.GetComponent(t) == null) Undo.AddComponent(_go, t);
                Host.SetStatus("Eklendi: " + Addable[dd.index - 1].Key);
                Root.schedule.Execute(Refresh);
            });
            return dd;
        }

        // ------------------------------------------------------------------ Sıralı açılış
        VisualElement BuildSequence(AnimSequence seq)
        {
            var box = new VisualElement();
            box.Add(Section("SIRALI AÇILIŞ (AnimSequence)"));

            var so = new SerializedObject(seq);
            var top = new VisualElement().Row();
            top.Add(NumberField("Başlangıç gecikmesi", so.FindProperty("_startDelay")));
            top.Add(NumberField("Eleman arası", so.FindProperty("_stagger")));
            box.Add(top);

            var rev = new PropertyField(so.FindProperty("_reverseOrderWhenReversed"), "Ters oynatırken sırayı da çevir");
            rev.Bind(so);
            box.Add(rev);

            SerializedProperty list = so.FindProperty("_items");
            for (int i = 0; i < list.arraySize; i++)
            {
                int idx = i;
                var item = list.GetArrayElementAtIndex(i).objectReferenceValue as UIAnimBase;
                box.Add(BuildSeqRow(so, list, idx, item));
            }

            var recollect = new Button(() =>
            {
                Undo.RecordObject(seq, "Collect Children");
                seq.Collect();
                EditorUtility.SetDirty(seq);
                Refresh();
            }) { text = "Çocuklardan Yeniden Topla" };
            recollect.style.marginTop = 4;
            recollect.style.alignSelf = Align.FlexStart;
            box.Add(recollect);
            return box;
        }

        VisualElement BuildSeqRow(SerializedObject so, SerializedProperty list, int idx, UIAnimBase item)
        {
            var row = new VisualElement().Row().Bg(Theme.Card).Radius(6).Pad(5, 8);
            row.style.alignItems = Align.Center;
            row.style.marginTop = 3;

            var num = new Label((idx + 1).ToString()).TextStyle(11, Theme.Muted, true, TextAnchor.MiddleCenter);
            num.style.width = 22;
            row.Add(num);

            if (item == null)
            {
                var empty = new Label("(boş kayıt)").TextStyle(11.5f, Theme.Muted);
                empty.style.flexGrow = 1;
                row.Add(empty);
            }
            else
            {
                string path = AnimationUtility.CalculateTransformPath(item.transform, _go.transform);
                var name = new Label(path).TextStyle(11.5f, Theme.Text).Ellipsis();
                name.style.flexGrow = 1;
                name.style.flexShrink = 1;
                row.Add(name);

                var preset = new Label(AutoSetupLogic.ExistingName(item)).TextStyle(10.5f, Theme.Amber, true).Ellipsis();
                preset.style.width = 110;
                preset.style.flexShrink = 0;
                row.Add(preset);

                var itemSo = new SerializedObject(item);
                var delay = NumberField("Gecikme", itemSo.FindProperty("_delay"));
                delay.style.flexGrow = 0;
                delay.style.width = 120;
                row.Add(delay);
            }

            var up = new Button(() => MoveItem(so, list, idx, idx - 1)) { text = "↑" };
            var down = new Button(() => MoveItem(so, list, idx, idx + 1)) { text = "↓" };
            up.SetEnabled(idx > 0);
            down.SetEnabled(idx < list.arraySize - 1);
            var rem = new Button(() => RemoveFromList(so, list, idx)) { text = "✕" };
            row.Add(up); row.Add(down); row.Add(rem);
            return row;
        }

        void MoveItem(SerializedObject so, SerializedProperty list, int from, int to)
        {
            if (to < 0 || to >= list.arraySize) return;
            list.MoveArrayElement(from, to);
            so.ApplyModifiedProperties();
            Root.schedule.Execute(Refresh);
        }

        void RemoveFromList(SerializedObject so, SerializedProperty list, int idx)
        {
            SerializedProperty el = list.GetArrayElementAtIndex(idx);
            el.objectReferenceValue = null;
            list.DeleteArrayElementAtIndex(idx);
            so.ApplyModifiedProperties();
            Root.schedule.Execute(Refresh);
        }
    }
}
