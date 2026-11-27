using System;
using System.Collections.Generic;
namespace InShopVideo
{
    internal static class Rules
    {
        internal const int MinWidth = 480, MinHeight = 280, MaxWidth = 1600, MaxHeight = 1000;
        internal const int RenderMaxWidth = 3840, RenderMaxHeight = 2160;
        internal static void RenderSize(float physicalWidth, float physicalHeight, int hardwareLimit, out int width, out int height)
        {
            double w = Math.Max(1, physicalWidth), h = Math.Max(1, physicalHeight);
            double factor = Math.Min(1, Math.Min(Math.Min(RenderMaxWidth, Math.Max(1, hardwareLimit)) / w,
                Math.Min(RenderMaxHeight, Math.Max(1, hardwareLimit)) / h));
            width = Clamp((int)Math.Ceiling(w * factor), 1, Math.Min(RenderMaxWidth, Math.Max(1, hardwareLimit))); height = Clamp((int)Math.Ceiling(h * factor), 1, Math.Min(RenderMaxHeight, Math.Max(1, hardwareLimit)));
        }
        internal static bool TryVideoUrl(string value, out string url)
        {
            url = null; Uri parsed;
            if (string.IsNullOrWhiteSpace(value)) return false;
            string input = value.Trim();
            if (!input.Contains("://") && !input.Contains(":")) input = "https://" + input;
            if (!Uri.TryCreate(input, UriKind.Absolute, out parsed) ||
                (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp) || string.IsNullOrEmpty(parsed.Host)) return false;
            url = parsed.AbsoluteUri; return true;
        }
        internal static bool AllowNavigation(string url)
        {
            string valid; return url == "about:blank" || TryVideoUrl(url, out valid);
        }
        internal static string RememberUrl(string value)
        {
            string valid; if (!TryVideoUrl(value, out valid)) return null;
            var uri = new Uri(valid);
            string host = uri.Host.ToLowerInvariant(), path = uri.AbsolutePath.ToLowerInvariant();
            if (host.StartsWith("passport.") || host.StartsWith("account.") || host.StartsWith("sso.") || path.Contains("login") || path.Contains("oauth") || path.Contains("authorize")) return null;
            var builder = new UriBuilder(uri) { Fragment = "", Query = "", UserName = "", Password = "" };
            var safe = new List<string>();
            foreach (string item in uri.Query.TrimStart('?').Split('&')) {
                int at = item.IndexOf('='); if (at <= 0) continue;
                string key = item.Substring(0, at);
                if (key == "p" || key == "t" || key == "modal_id" || key == "keyword") safe.Add(item);
            }
            builder.Query = string.Join("&", safe.ToArray()); return builder.Uri.AbsoluteUri;
        }
        internal static IEnumerable<uint> Characters(string text)
        {
            if (text == null) yield break;
            for (int n = 0; n < text.Length; n++) {
                char ch = text[n]; if (char.IsControl(ch)) continue;
                if (char.IsHighSurrogate(ch)) {
                    if (n + 1 < text.Length && char.IsLowSurrogate(text[n + 1])) { yield return (uint)char.ConvertToUtf32(ch, text[++n]); }
                } else if (!char.IsLowSurrogate(ch)) yield return ch;
            }
        }
        internal static bool ValidFrame(uint width, uint height, IntPtr data)
        { return data != IntPtr.Zero && width > 0 && height > 0 && width <= RenderMaxWidth && height <= RenderMaxHeight; }
        internal static int Clamp(int value, int low, int high) { return Math.Max(low, Math.Min(high, value)); }
        internal static bool BlockInput(bool enabled, bool visible, bool inside, bool confirmation, bool capture, bool browserFocus, bool addressFocus)
        { return enabled && visible && (inside || confirmation || capture || browserFocus || addressFocus); }
        internal static int BrowserX(float u, int width) { return Clamp((int)(u * width), 0, Math.Max(0, width - 1)); }
        internal static int BrowserY(float v, int height) { return Clamp((int)((1f - v) * height), 0, Math.Max(0, height - 1)); }
    }
}
