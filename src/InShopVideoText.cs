namespace InShopVideo
{
    internal static class Text
    {
        internal static string Get(string simplified, string traditional, string english)
        {
            string code = Runtime.Language == null ? "Auto" : Runtime.Language.Value;
            if (code == "English") return english;
            if (code == "繁體中文") return traditional;
            if (code == "简体中文") return simplified;
            code = GameLanguage.Code.Replace('_', '-').ToLowerInvariant();
            if (code.Contains("hant") || code == "zh-tw" || code == "zh-hk" || code == "zh-mo" || code == "tchinese") return traditional;
            return code.StartsWith("zh") || code == "schinese" ? simplified : english;
        }
        internal static string Title { get { return Get("摸鱼一键毕业", "摸魚一鍵畢業", "In-Shop Video Lounge"); } }
    }
}
