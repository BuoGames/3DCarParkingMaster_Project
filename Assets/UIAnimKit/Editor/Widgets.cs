using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIAnimKit.EditorTools
{
    /// <summary>Yeni sekmelerde ortak kullanılan küçük arayüz parçaları.</summary>
    static class Widgets
    {
        public static VisualElement Chip(string text, bool selected, Action onClick)
        {
            var chip = new Label(text).TextStyle(11.5f, selected ? Color.white : Theme.Muted, selected);
            chip.Pad(4, 11).Radius(12);
            chip.style.marginRight = 6;
            chip.style.marginBottom = 4;
            chip.style.backgroundColor = selected ? Theme.Accent : Color.clear;
            chip.RegisterCallback<PointerDownEvent>(e => onClick());
            return chip;
        }

        public static Label Section(string text)
        {
            var l = new Label(text).TextStyle(10, Theme.Muted, true);
            l.style.marginTop = 10;
            l.style.marginBottom = 4;
            return l;
        }

        public static Button Primary(string text, Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.Bg(Theme.Accent).Radius(6).Border(0, Color.clear);
            b.style.height = 30;
            b.style.color = Color.white;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            b.style.paddingLeft = 14; b.style.paddingRight = 14;
            return b;
        }

        public static Label Hint(string text)
        {
            var l = new Label(text).TextStyle(11, Theme.Muted);
            l.style.whiteSpace = WhiteSpace.Normal;
            return l;
        }
    }
}
