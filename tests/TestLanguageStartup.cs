using System;
using System.Collections;
using InShopVideo;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

// Compile the actual production language paths (no NATIVE_BOUNDARY). The fake Unity
// runtime intentionally offers no synchronous locale getter, table API or wait.
public class ModManifest { public string ID, Name, Description; }
public class LoadedMod { public ModManifest Manifest; }
public static class ModHook
{
    public static event Action<LoadedMod> OnModAssetsLoaded;
    public static void Assets(string id)
    {
        OnModAssetsLoaded?.Invoke(new LoadedMod { Manifest = new ModManifest { ID = id } });
    }
}
public static class ModHelper
{
    public static bool Registered;
    public static IEnumerator Pending;
    public static bool IsModRunning(string id) { return Registered; }
    public static void StartCoroutine(string id, IEnumerator task)
    {
        if (!Registered || !task.MoveNext() || task.Current != null) throw new Exception("unsafe scheduling");
        Pending = task;
    }
}
namespace UnityEngine
{
    public static class Debug { public static void LogWarning(string message) {} }
    public class WaitForSecondsRealtime { public WaitForSecondsRealtime(float seconds) {} }
}
namespace UnityEngine.ResourceManagement.AsyncOperations
{
    public enum AsyncOperationStatus { None, Failed, Succeeded }
}
namespace UnityEngine.Localization
{
    public class Locale
    {
        public Locale(string code) { Code = code; }
        public string Code;
        public Locale Identifier => this;
    }
}
namespace UnityEngine.Localization.Settings
{
    public class Selection
    {
        public bool Valid, Done;
        public AsyncOperationStatus Outcome;
        public Locale Value;
        public bool IsValid() { return Valid; }
        public bool IsDone => Valid ? Done : throw new Exception("invalid handle accessed");
        public AsyncOperationStatus Status => IsDone ? Outcome : throw new Exception("pending status");
        public Locale Result => Status == AsyncOperationStatus.Succeeded ? Value : throw new Exception("unsafe result");
    }
    public class LocalizationSettings
    {
        public static int Reads;
        public static LocalizationSettings Instance;
        public static LocalizationSettings GetInstanceDontCreateDefault() { Reads++; return Instance; }
        public Selection Selection = new Selection();
        public bool ThrowOnce;
        public Selection GetSelectedLocaleAsync()
        {
            Reads++;
            if (ThrowOnce) { ThrowOnce = false; throw new Exception("Attempting to use an invalid operation handle"); }
            return Selection;
        }
        public event Action<Locale> OnSelectedLocaleChanged;
        public int Listeners => OnSelectedLocaleChanged?.GetInvocationList().Length ?? 0;
        public void Select(string code)
        {
            Selection.Value = new Locale(code);
            OnSelectedLocaleChanged?.Invoke(Selection.Value);
        }
    }
}
static class Runtime
{
    internal const string Id = "in_shop_video_lounge";
    internal static Option Language;
    internal class Option { internal string Value = "Auto"; }
}
static class Adapter
{
    public const string Id = Runtime.Id;
    public static void Init() { Runtime.Language = new Runtime.Option(); }
    public static void Enable() { GameLanguage.Follow(Runtime.Language.Value == "Auto", null); }
    public static void Disable() { GameLanguage.Stop(); }
    public static void Choose(string value) { Runtime.Language.Value = value; Enable(); }
    public static string Current() { return Text.Get("zh", "zh-Hant", "en"); }
}
static class LanguageStartupTests
{
    static int passed;
    static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
        passed++;
    }
    static void Main()
    {
        Adapter.Init();
        Adapter.Enable();
        Check(ModHelper.Pending == null && LocalizationSettings.Reads == 0, "loader has not registered mod");
        Check(Adapter.Current() == "zh", "bundled fallback");
        ModHook.Assets("unrelated");
        Check(ModHelper.Pending == null, "ignore foreign asset notifications");
        ModHelper.Registered = true;
        ModHook.Assets(Adapter.Id);
        var task = ModHelper.Pending;
        Check(task != null && LocalizationSettings.Reads == 0, "first frame never touches localization");
        Check(task.MoveNext(), "settings not created yet");
        var settings = LocalizationSettings.Instance = new LocalizationSettings();
        Check(task.MoveNext() && settings.Listeners == 1, "invalid operation not dereferenced");
        settings.ThrowOnce = true;
        Check(task.MoveNext(), "transient invalid handle");
        settings.Selection.Valid = true;
        Check(task.MoveNext() && Adapter.Current() == "zh", "pending locale");
        settings.Selection.Done = true;
        settings.Selection.Outcome = AsyncOperationStatus.Failed;
        Check(task.MoveNext(), "failed selection has no result");
        settings.Selection.Outcome = AsyncOperationStatus.Succeeded;
        Check(task.MoveNext(), "empty selection");
        settings.Selection.Value = new Locale("en-US");
        Check(!task.MoveNext() && Adapter.Current() == "en" && settings.Listeners == 1, "successful selection");
        int reads = LocalizationSettings.Reads;
        for (int i = 0; i < 100; ++i) Adapter.Current();
        Check(LocalizationSettings.Reads == reads, "rendering uses cached language");
        settings.Select("zh_Hant");
        Check(Adapter.Current() == "zh-Hant", "native language change");
        Adapter.Choose("English");
        settings.Select("zh-CN");
        Check(settings.Listeners == 0 && Adapter.Current() == "en", "manual selection");
        Adapter.Disable();
        Adapter.Enable();
        Check(LocalizationSettings.Reads == reads && ModHelper.Pending == task, "manual mode needs no scheduler");
        Adapter.Choose("Auto");
        var cancelled = ModHelper.Pending;
        Adapter.Disable();
        Adapter.Enable();
        Check(!cancelled.MoveNext() && LocalizationSettings.Reads == reads, "disable cancels stale work");
        Check(!ModHelper.Pending.MoveNext() && Adapter.Current() == "zh", "hot enable synchronizes current language");
        Adapter.Enable();
        Check(settings.Listeners == 1, "no extra handlers");
        Adapter.Disable();
        Check(settings.Listeners == 0, "unsubscribe");
        Console.WriteLine("TOTAL " + passed + " language startup and switching checks passed");
    }
}
