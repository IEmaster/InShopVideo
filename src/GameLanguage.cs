using System;
using System.Collections;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace InShopVideo
{
    // Each mod owns its subscription. Never drive Unity localization from ModLoader.Awake.
    internal static class GameLanguage
    {
        internal static string Code { get; private set; } = "zh";
        private const string Id = Runtime.Id;
        private static LocalizationSettings source;
        private static Action refresh;
        private static bool following;
        private static bool warned;
        private static int generation;

        internal static void Follow(bool auto, Action onChange)
        {
            if (!auto) { Stop(); return; }
            refresh = onChange;
            if (following) return;
            following = true;
            warned = false;
            // On first enable, the loader has not registered the mod yet.
            if (ModHelper.IsModRunning(Id)) Schedule();
            else ModHook.OnModAssetsLoaded += AssetsLoaded;
        }

        private static void AssetsLoaded(LoadedMod mod)
        {
            if (following && mod?.Manifest?.ID == Id) Schedule();
        }

        private static void Schedule()
        {
            ModHook.OnModAssetsLoaded -= AssetsLoaded;
            ModHelper.StartCoroutine(Id, Connect(++generation));
        }

        internal static void Stop()
        {
            ++generation;
            following = false;
            refresh = null;
            ModHook.OnModAssetsLoaded -= AssetsLoaded;
            if (source != null) source.OnSelectedLocaleChanged -= Changed;
            source = null;
        }

        private static IEnumerator Connect(int ticket)
        {
            // StartCoroutine runs synchronously up to the first yield, even in OnEnable.
            yield return null;
            for (int attempt = 0; ticket == generation && attempt < 120; ++attempt)
            {
                if (TryConnect()) yield break;
                // Retry while the native selection is pending. A late event also updates us.
                yield return new UnityEngine.WaitForSecondsRealtime(0.25f);
            }
        }

        private static bool TryConnect()
        {
            Locale selected;
            try
            {
                if (source == null)
                {
                    var settings = LocalizationSettings.GetInstanceDontCreateDefault();
                    if (settings == null) return false;
                    settings.OnSelectedLocaleChanged += Changed;
                    source = settings;
                }
                // Unity owns this operation. Do not wait synchronously, acquire or release it.
                var selection = source.GetSelectedLocaleAsync();
                if (!selection.IsValid() || !selection.IsDone ||
                    selection.Status != AsyncOperationStatus.Succeeded) return false;
                selected = selection.Result;
                if (selected == null) return false;
            }
            // Unity.ResourceManager throws System.Exception for a stale handle.
            // Keep the last good translation and never release a game-owned operation.
            catch (Exception error)
            {
                if (!warned) UnityEngine.Debug.LogWarning("[" + Id + "] Locale not ready: " + error.Message);
                warned = true;
                return false;
            }
            Changed(selected);
            return true;
        }

        private static void Changed(Locale locale)
        {
            if (!following || locale == null) return;
            string code = locale.Identifier.Code;
            if (string.IsNullOrEmpty(code) || code == Code) return;
            Code = code;
            try { refresh?.Invoke(); }
            catch (Exception error)
            {
                // One mod's view must not interrupt the game's other language listeners.
                UnityEngine.Debug.LogWarning("[" + Id + "] Language refresh failed: " + error);
            }
        }
    }
}
