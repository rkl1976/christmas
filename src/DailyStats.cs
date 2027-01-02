using System;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace JuleHygge
{
    static class DailyStats
    {
        static readonly string[] Themes = { "christmas", "autumn", "day-of-the-dead", "halloween", "new-year", "carnival", "winter" };
        static readonly string[] Languages = { "da", "de", "en", "es", "es-MX", "fr", "it", "nl", "pt", "pt-BR", "sv" };

        public static void Check(Settings cfg)
        {
            if (!cfg.StatsConsent || Environment.GetEnvironmentVariable("JULE_STATS_PREVIEW") != "1") return;
            string day = DateTime.UtcNow.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
            if (cfg.StatsDay == day) return;
            string lang = Array.Find(Languages, x => x.Equals(Lang.Code, StringComparison.OrdinalIgnoreCase));
            var report = new { app = "desktop-hygge", platform = "windows", channel = Program.IsPackaged ? "store" : "github",
                version = Updater.Display(Updater.Current), language = lang ?? "unknown",
                theme = cfg.Theme >= 0 && cfg.Theme < Themes.Length ? Themes[cfg.Theme] : "unknown" };
            cfg.StatsDay = day;
            cfg.Save();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (!cfg.StatsConsent) return;
                    byte[] bytes = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new {
                        report.app, report.platform, report.channel, report.version, report.language, report.theme,
                        id = Guid.NewGuid().ToString("N") }));
                    var req = (HttpWebRequest)WebRequest.Create("https://app-insights-hub.rkl-3b2.workers.dev/v1/daily");
                    req.Method = "POST";
                    req.AllowAutoRedirect = false;
                    req.Timeout = req.ReadWriteTimeout = 8000;
                    req.ContentType = "application/json";
                    req.ContentLength = bytes.Length;
                    using (var stream = req.GetRequestStream()) stream.Write(bytes, 0, bytes.Length);
                    using (req.GetResponse()) { }
                }
                catch (WebException e) { if (e.Response != null) e.Response.Close(); }
                catch (Exception) { /* Best effort only. */ }
            });
        }
    }
}
