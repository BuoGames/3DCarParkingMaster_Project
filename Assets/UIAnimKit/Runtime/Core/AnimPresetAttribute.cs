using System;

namespace UIAnimKit
{
    /// <summary>Galeri penceresinde önizlemede gösterilecek örnek şekil.</summary>
    public enum PreviewShape { Panel, Button, Text, Icon }

    /// <summary>Preset'in galeride görünen adı, kategorisi ve açıklaması.</summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class AnimPresetAttribute : Attribute
    {
        public string DisplayName { get; private set; }
        public string Category { get; private set; }
        public string Description { get; private set; }
        public PreviewShape Shape { get; set; }

        public AnimPresetAttribute(string displayName, string category, string description = "")
        {
            DisplayName = displayName;
            Category = category;
            Description = description;
            Shape = PreviewShape.Panel;
        }
    }
}
