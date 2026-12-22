namespace UIAnimKit
{
    /// <summary>AnimRunner tarafından sürülen her şeyin ortak arayüzü (preset'ler, ButtonFeedback...).</summary>
    internal interface IAnimTickable
    {
        bool Running { get; }
        bool InList { get; set; }
        void Step(float dt, float unscaledDt);
    }
}
