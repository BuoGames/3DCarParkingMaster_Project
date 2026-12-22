using UnityEngine.UIElements;

namespace AdsManagerTool.EditorTools
{
    /// <summary>
    /// İşlem kayıtlarını (import, güncelleme, hata) gösterir.
    /// </summary>
    public static class LogsTab
    {
        public static VisualElement Build(AdsManagerContext ctx)
        {
            var root = new VisualElement();

            var header = AdsUI.Row("toolbar");
            header.Add(AdsUI.SectionTitle("☰", "Logs"));
            header.Add(AdsUI.Spacer());
            header.Add(AdsUI.Btn("🗑 Clear", () =>
            {
                AdsManagerLogger.Clear();
                ctx.RefreshCurrentTab?.Invoke();
            }, "btn--ghost"));
            root.Add(header);

            var card = AdsUI.Card();
            var logs = AdsManagerLogger.GetAll();

            if (logs.Count == 0)
            {
                card.Add(AdsUI.Text("Henüz kayıt yok. SDK import ettikçe burada görünecek.", "empty"));
                root.Add(card);
                return root;
            }

            // Yeniden eskiye
            for (int i = logs.Count - 1; i >= 0; i--)
            {
                var e = logs[i];
                var row = new VisualElement();
                row.AddToClassList("log-row");
                row.AddToClassList("log--" + e.level.ToString().ToLower());

                row.Add(AdsUI.Text(e.time, "log-row__time"));
                row.Add(AdsUI.Text(e.level.ToString().ToUpper(), "log-row__badge"));
                var msg = AdsUI.Text(e.message, "log-row__msg");
                row.Add(msg);

                card.Add(row);
            }

            root.Add(card);
            return root;
        }
    }
}
