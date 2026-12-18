using System;
using System.Collections.Generic;
using HarmonyLib;
using Steamworks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InShopVideo
{
    public sealed class Entry : IMod
    {
        public void Init(ModManifest manifest)
        {
            Runtime.Configure();
            ModHook.OnGameLoadedInit += Runtime.SceneLoading;
            ModHook.OnGameLoadedLate += Runtime.SceneReady;
        }
        public void OnEnable() { Runtime.Enabled = true; Runtime.FollowLanguage(); Runtime.EnsureRunner(); }
        public void OnDisable() { Runtime.Enabled = false; GameLanguage.Stop(); Runtime.Close(); Runtime.StopRunner(); }
    }

    internal static class Runtime
    {
        internal const string Id = "in_shop_video_lounge";
        internal static bool Enabled;
        internal static ConfigEntry<string> Language;
        internal static ConfigEntry<float> LauncherX, LauncherY;
        internal static ConfigEntry<bool> LauncherPositionSaved;
        internal static FloatingLauncher Launcher;
        private static bool loading;
        internal static ConfigEntry<int> Fps, Width, Height;
        internal static ConfigEntry<float> X, Y;
        internal static ConfigEntry<string> LastUrl;
        private static GameObject runner;
        internal static VideoWindow View;
        internal static Browser Surface;
        internal static bool BlockedLastFrame;
        internal static string T(string s, string t, string e) { return Text.Get(s, t, e); }
        internal static void FollowLanguage()
        {
            GameLanguage.Follow(Enabled && Language.Value == "Auto", null);
        }
        internal static void Configure()
        {
            var config = ModConfig.For(Id);
            Language = config.Define("language", "Auto", "Language / 语言", () => "Language / 语言 / 語言", new[] { "Auto", "简体中文", "繁體中文", "English" }, null, false);
            Language.OnChanged += _ => FollowLanguage();
            Fps = config.Define("fps", 30, "Video", () => T("画面刷新上限", "畫面更新上限", "Maximum redraw rate"), 10, 60, null, false);
            Width = config.Define("width", 800, "Layout", () => "Width", Rules.MinWidth, Rules.MaxWidth, null, false);
            Height = config.Define("height", 450, "Layout", () => "Height", Rules.MinHeight, Rules.MaxHeight, null, false);
            X = config.Define("x", 0f, "Layout", () => "X", null, null, null, false);
            Y = config.Define("y", 0f, "Layout", () => "Y", null, null, null, false);
            LauncherX = config.Define("launcher_x", 0f, "Layout", () => "Launcher X", null, null, null, false);
            LauncherY = config.Define("launcher_y", 0f, "Layout", () => "Launcher Y", null, null, null, false);
            LauncherPositionSaved = config.Define("launcher_position_saved", false, "Layout", () => "Launcher position saved", null, false);
            LastUrl = config.Define("last_url", "https://www.douyin.com/", "Video", () => T("上次页面", "上次頁面", "Last page"), null, null, false);
            string saved; if (!Rules.TryVideoUrl(LastUrl.Value, out saved)) LastUrl.Set("https://www.douyin.com/");
        }
        internal static void EnsureRunner()
        {
            if (runner != null) return;
            runner = new GameObject("InShopVideoRunner");
            UnityEngine.Object.DontDestroyOnLoad(runner);
            runner.AddComponent<VideoTick>();
        }
        internal static void SceneLoading() { loading = true; Close(); RemoveLauncher(); }
        internal static void SceneReady() { loading = false; }
        private static void RemoveLauncher() { if (Launcher != null) Launcher.Dispose(); Launcher = null; }
        internal static void StopRunner() { RemoveLauncher(); if (runner != null) UnityEngine.Object.Destroy(runner); runner = null; }
        internal static void Tick()
        {
            if (!Enabled) return;
            if (loading || !PlayerStore.IsInstanceExist() || EmporiumEntry.Instance == null || CustomUIManager.Instance == null) { RemoveLauncher(); if (View != null) Close(); return; }
            if (Launcher == null || !Launcher.Alive) { RemoveLauncher(); Launcher = new FloatingLauncher(); Launcher.Build(); }
            Launcher.Tick();
            if (View != null && !View.Alive) Close();
            if (View != null) View.Tick();
            if (Surface != null) Surface.Tick();
        }
        internal static void Toggle()
        {
            if (View != null && View.Alive) { View.SetVisible(!View.Visible); return; }
            if (!PlayerStore.IsInstanceExist() || EmporiumEntry.Instance == null || CustomUIManager.Instance == null) {
                Debug.LogWarning("[InShopVideo] Open a shop save before opening the video window."); return;
            }
            if (Surface != null && Surface.Creating) return;
            View = new VideoWindow(); View.Build();
            Surface = new Browser(); Surface.Open();
        }
        internal static void Status(string message, bool important = true) { if (View != null && View.Alive) View.Status(message, important); }
        internal static void Close()
        {
            var view = View; View = null;
            if (view != null) view.Dispose();
            var browser = Surface; Surface = null;
            if (browser != null) browser.Dispose();
            BlockedLastFrame = false;
        }
        internal static bool ShouldBlock()
        {
            if (!Enabled) return false;
            if (Launcher != null && (Launcher.Dragging || Launcher.Contains(Input.mousePosition))) return true;
            if (View == null || !View.Visible) return false;
            bool inside = View.Contains(Input.mousePosition);
            if (Input.GetMouseButtonDown(0) && !inside) View.FocusBrowser(false);
            if (Input.GetMouseButtonDown(0) && !View.ContainsWeb(Input.mousePosition)) View.FocusBrowser(false);
            return Rules.BlockInput(Enabled, View.Visible, inside, View.ContainsConfirmation(Input.mousePosition), View.Dragging, View.BrowserFocus, View.AddressFocused);
        }
    }

    public sealed class VideoTick : MonoBehaviour { private void Update() { Runtime.Tick(); } }

    internal sealed class Browser : IDisposable
    {
        private static bool initialized;
        private static Browser pendingCreation;
        internal HHTMLBrowser Handle;
        internal bool Creating, Disposed;
        private CallResult<HTML_BrowserReady_t> create;
        private readonly List<IDisposable> callbacks = new List<IDisposable>();
        private Texture2D texture;
        private bool dirty;
        private bool paintFailed;
        private float lastUpload;
        internal int PixelsWide, PixelsTall;
        internal string CurrentUrl;
        private bool muted;
        internal bool Ready { get { return !Disposed && Handle.m_HHTMLBrowser != 0; } }
        internal bool Own(HHTMLBrowser handle) { return Ready && handle == Handle; }
        internal void Open()
        {
            try {
                if (!SteamManager.Initialized) throw new InvalidOperationException(Runtime.T("请通过 Steam 启动游戏。", "請透過 Steam 啟動遊戲。", "Launch the game through Steam."));
                if (pendingCreation != null) throw new InvalidOperationException(Runtime.T("网页内核仍在启动，请稍后重试。", "網頁核心仍在啟動，請稍後重試。", "The browser is still starting. Try again shortly."));
                if (!initialized) { if (!SteamHTMLSurface.Init()) throw new InvalidOperationException("Steam HTML Surface initialization failed."); initialized = true; }
                callbacks.Add(Callback<HTML_StartRequest_t>.Create(value => {
                    if (Own(value.unBrowserHandle)) SteamHTMLSurface.AllowStartRequest(Handle, Rules.AllowNavigation(value.pchURL));
                }));
                callbacks.Add(Callback<HTML_JSAlert_t>.Create(value => { if (Own(value.unBrowserHandle)) { Runtime.Status(value.pchMessage); SteamHTMLSurface.JSDialogResponse(Handle, true); } }));
                callbacks.Add(Callback<HTML_JSConfirm_t>.Create(value => {
                    if (!Own(value.unBrowserHandle)) return;
                    if (Runtime.View != null && Runtime.View.Visible) Runtime.View.Confirm(value.pchMessage, accepted => { if (Ready) SteamHTMLSurface.JSDialogResponse(Handle, accepted); });
                    else SteamHTMLSurface.JSDialogResponse(Handle, false);
                }));
                callbacks.Add(Callback<HTML_FileOpenDialog_t>.Create(value => { if (Own(value.unBrowserHandle)) { SteamHTMLSurface.FileLoadDialogResponse(Handle, IntPtr.Zero); Runtime.Status(Runtime.T("小窗不支持上传本地文件。", "小窗不支援上傳本機檔案。", "Local file uploads are not supported.")); } }));
                callbacks.Add(Callback<HTML_NeedsPaint_t>.Create(Paint));
                callbacks.Add(Callback<HTML_URLChanged_t>.Create(value => {
                    if (!Own(value.unBrowserHandle)) return;
                    CurrentUrl = value.pchURL;
                    if (Runtime.View != null) Runtime.View.SetAddress(CurrentUrl);
                    string remembered = Rules.RememberUrl(CurrentUrl); if (remembered != null) Runtime.LastUrl.Set(remembered);
                }));
                callbacks.Add(Callback<HTML_FinishedRequest_t>.Create(value => { if (Own(value.unBrowserHandle)) Runtime.Status(Runtime.T("页面已加载", "頁面已載入", "Page loaded"), false); }));
                callbacks.Add(Callback<HTML_OpenLinkInNewTab_t>.Create(value => { if (Own(value.unBrowserHandle)) Navigate(value.pchURL, false); }));
                callbacks.Add(Callback<HTML_NewWindow_t>.Create(value => { if (Own(value.unBrowserHandle)) Navigate(value.pchURL, false); }));
                create = CallResult<HTML_BrowserReady_t>.Create((value, ioFailure) => {
                    Creating = false; pendingCreation = null;
                    if (Disposed || !Runtime.Enabled || Runtime.Surface != this) {
                        if (!ioFailure && value.unBrowserHandle.m_HHTMLBrowser != 0) SteamHTMLSurface.RemoveBrowser(value.unBrowserHandle);
                        if (create != null) create.Dispose(); return;
                    }
                    if (ioFailure || value.unBrowserHandle.m_HHTMLBrowser == 0) { Runtime.Status("Browser creation failed. Close and retry."); return; }
                    Handle = value.unBrowserHandle;
                    Runtime.View?.SyncResolution();
                    SetHidden(Runtime.View == null || !Runtime.View.Visible);
                    string address; if (!Rules.TryVideoUrl(Runtime.LastUrl.Value, out address)) address = "https://www.douyin.com/";
                    Navigate(address, true);
                });
                Creating = true; pendingCreation = this;
                var call = SteamHTMLSurface.CreateBrowser("InShopVideoLounge/1.0", null);
                if (call.m_SteamAPICall == 0) throw new InvalidOperationException("Steam rejected browser creation.");
                create.Set(call);
                Runtime.Status(Runtime.T("正在启动游戏内浏览器…", "正在啟動遊戲內瀏覽器…", "Starting the in-game browser…"), false);
            } catch (Exception error) { Creating = false; if (pendingCreation == this) pendingCreation = null; Runtime.Status(error.Message); Debug.LogWarning("[InShopVideo] " + error.Message); }
        }
        internal void Navigate(string url, bool fromAddressBar)
        {
            string checkedUrl = url;
            if ((fromAddressBar && !Rules.TryVideoUrl(url, out checkedUrl)) || (!fromAddressBar && !Rules.AllowNavigation(url))) {
                Runtime.Status(Runtime.T("请输入有效的网址。", "請輸入有效網址。", "Enter a valid web address.")); return;
            }
            if (!Ready) { Runtime.Status(Runtime.T("浏览器尚未就绪。", "瀏覽器尚未就緒。", "The browser is not ready yet.")); return; }
            Runtime.View?.FocusBrowser(false);
            CurrentUrl = checkedUrl; SteamHTMLSurface.LoadURL(Handle, checkedUrl, null);
            Runtime.Status(Runtime.T("正在加载页面…", "正在載入頁面…", "Loading page…"), false);
        }
        private float dpi;
        internal void Resize(int width, int height, float scale)
        {
            if (!Ready) return;
            if (PixelsWide == width && PixelsTall == height && Math.Abs(dpi - scale) < 0.01f) return;
            PixelsWide = width; PixelsTall = height; dpi = scale;
            SteamHTMLSurface.SetDPIScalingFactor(Handle, scale);
            SteamHTMLSurface.SetSize(Handle, (uint)PixelsWide, (uint)PixelsTall);
        }
        private void Paint(HTML_NeedsPaint_t paint)
        {
            if (paintFailed || !Own(paint.unBrowserHandle) || !Rules.ValidFrame(paint.unWide, paint.unTall, paint.pBGRA) || Runtime.View == null || !Runtime.View.Visible) return;
            try {
            int width = (int)paint.unWide, height = (int)paint.unTall;
            if (texture == null || texture.width != width || texture.height != height) {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                texture = new Texture2D(width, height, TextureFormat.BGRA32, false); texture.filterMode = FilterMode.Bilinear;
                Runtime.View.SetTexture(texture);
            }
            // The Steam pointer expires at the next RunCallbacks. Copy into Unity now;
            // only the GPU upload is deferred/throttled. Never retain the native pointer.
            texture.LoadRawTextureData(paint.pBGRA, checked(width * height * 4)); dirty = true;
            } catch (Exception error) {
                paintFailed = true; SetHidden(true);
                Runtime.Status(Runtime.T("网页画面绘制失败，请关闭小窗后重试。", "網頁畫面繪製失敗，請關閉小窗後重試。", "Browser rendering failed. Close the window and retry."));
                Debug.LogWarning("[InShopVideo] Rendering failed: " + error.Message);
            }
        }
        internal void Tick()
        {
            if (!Ready || !dirty || Runtime.View == null || !Runtime.View.Visible || Time.unscaledTime - lastUpload < 1f / Math.Max(10, Runtime.Fps.Value)) return;
            texture.Apply(false, false); dirty = false; lastUpload = Time.unscaledTime;
        }
        internal void SetHidden(bool hidden) { if (Ready) SteamHTMLSurface.SetBackgroundMode(Handle, hidden); }
        internal void Focus(bool value) { if (Ready) SteamHTMLSurface.SetKeyFocus(Handle, value); }
        internal void Move(float u, float v) { if (Ready) SteamHTMLSurface.MouseMove(Handle, u < 0 ? -1 : Rules.BrowserX(u, PixelsWide), v < 0 ? -1 : Rules.BrowserY(v, PixelsTall)); }
        internal void Button(PointerEventData.InputButton button, bool down)
        {
            if (!Ready) return;
            var mapped = button == PointerEventData.InputButton.Right ? EHTMLMouseButton.eHTMLMouseButton_Right : button == PointerEventData.InputButton.Middle ? EHTMLMouseButton.eHTMLMouseButton_Middle : EHTMLMouseButton.eHTMLMouseButton_Left;
            if (down) SteamHTMLSurface.MouseDown(Handle, mapped); else SteamHTMLSurface.MouseUp(Handle, mapped);
        }
        internal void Scroll(float value) { if (Ready) SteamHTMLSurface.MouseWheel(Handle, (int)(value * 120)); }
        internal void Reload()
        {
            if (!Ready) { Dispose(); Runtime.Surface = new Browser(); Runtime.Surface.Open(); return; }
            paintFailed = false; SetHidden(Runtime.View == null || !Runtime.View.Visible); SteamHTMLSurface.Reload(Handle);
        }
        internal void ToggleMute()
        {
            if (!Ready) return; muted = !muted;
            SteamHTMLSurface.ExecuteJavascript(Handle, "document.querySelectorAll('video,audio').forEach(function(v){v.muted=" + (muted ? "true" : "false") + ";});");
        }
        internal void Keys()
        {
            if (!Ready) return;
            EHTMLKeyModifiers modifiers = EHTMLKeyModifiers.k_eHTMLKeyModifier_None;
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (ctrl) modifiers |= EHTMLKeyModifiers.k_eHTMLKeyModifier_CtrlDown;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) modifiers |= EHTMLKeyModifiers.k_eHTMLKeyModifier_ShiftDown;
            if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) modifiers |= EHTMLKeyModifiers.k_eHTMLKeyModifier_AltDown;
            if (ctrl && Input.GetKeyDown(KeyCode.V)) SteamHTMLSurface.PasteFromClipboard(Handle);
            if (ctrl && Input.GetKeyDown(KeyCode.C)) SteamHTMLSurface.CopyToClipboard(Handle);
            foreach (var pair in KeysToForward) {
                if (ctrl && (pair.Key == KeyCode.C || pair.Key == KeyCode.V)) continue;
                if (Input.GetKeyDown(pair.Key)) SteamHTMLSurface.KeyDown(Handle, pair.Value, modifiers, false);
                if (Input.GetKeyUp(pair.Key)) SteamHTMLSurface.KeyUp(Handle, pair.Value, modifiers);
            }
            if (ctrl) return;
            foreach (uint point in Rules.Characters(Input.inputString)) SteamHTMLSurface.KeyChar(Handle, point, modifiers);
        }
        private static readonly Dictionary<KeyCode, uint> KeysToForward = BuildKeys();
        private static Dictionary<KeyCode, uint> BuildKeys()
        {
            var keys = new Dictionary<KeyCode, uint> {
            {KeyCode.Backspace,8},{KeyCode.Tab,9},{KeyCode.Return,13},{KeyCode.Escape,27},
            {KeyCode.LeftArrow,37},{KeyCode.UpArrow,38},{KeyCode.RightArrow,39},{KeyCode.DownArrow,40},
            {KeyCode.Delete,46},{KeyCode.Home,36},{KeyCode.End,35},{KeyCode.PageUp,33},{KeyCode.PageDown,34},
            {KeyCode.Space,32}
            };
            for (int n = 0; n < 26; n++) keys[(KeyCode)((int)KeyCode.A + n)] = (uint)(65 + n);
            for (int n = 0; n < 10; n++) keys[(KeyCode)((int)KeyCode.Alpha0 + n)] = (uint)(48 + n);
            for (int n = 0; n < 12; n++) keys[(KeyCode)((int)KeyCode.F1 + n)] = (uint)(112 + n);
            return keys;
        }
        public void Dispose()
        {
            if (Disposed) return; Disposed = true;
            foreach (var callback in callbacks) callback.Dispose(); callbacks.Clear();
            if (Handle.m_HHTMLBrowser != 0 && SteamManager.Initialized) { try { SteamHTMLSurface.RemoveBrowser(Handle); } catch (Exception error) { Debug.LogWarning("[InShopVideo] " + error.Message); } }
            Handle = new HHTMLBrowser();
            if (!Creating && create != null) create.Dispose();
            if (texture != null) UnityEngine.Object.Destroy(texture); texture = null;
            // Do not shut down a process-wide HTML interface that another mod may use.
        }
    }

    internal sealed class VideoWindow : IDisposable
    {
        internal CustomUIWindow Window;
        private RawImage image;
        private Canvas canvas;
        private Camera UICamera { get { return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null; } }
        private CustomUIWindow confirmation;
        private Action<bool> respond;
        internal bool BrowserFocus, Dragging;
        private IMECompositionMode previousIme;
        private float resizeAt;
        private bool resizePending;
        private bool tools, importantStatus;
        private GameObject mainRow, toolRow, addressRow;
        private int ChromeHeight { get { return (tools ? 116 : 52) + (importantStatus ? 28 : 0); } }
        private readonly Vector3[] corners = new Vector3[4];
        private float nextResolutionCheck;
        internal bool Alive { get { return Window != null && Window.IsAlive; } }
        internal bool Visible { get { return Alive && Window.IsVisible; } }
        internal bool AddressFocused { get { var input = Alive ? Window.Get("address") : null; return input != null && input.input != null && input.input.isFocused; } }
        private static string T(string s,string t,string e) { return Runtime.T(s,t,e); }
        internal void Build()
        {
            var ui = CustomUIManager.Instance.CreateWindow(Runtime.Id, "", "", null, CustomUIManager.Style.Game);
            ui.SetSize(Runtime.Width.Value + 16, Runtime.Height.Value + ChromeHeight).SetPosition(new Vector2(Runtime.X.Value, Runtime.Y.Value)).SetDraggable(true).SetCloseOnEscape(false).OnClose(() => { SaveLayout(); Window = null; Runtime.Close(); });
            ui.BeginRow();
            ui.AddButton(T("更多", "更多", "More"), ToggleTools, "more");
            ui.AddButton(T("收起", "收起", "Hide"), () => SetVisible(false), "minimize");
            ui.End();
            ui.BeginRow();
            ui.AddButton(T("首页", "首頁", "Home"), () => Runtime.Surface?.Navigate("https://www.douyin.com/", true), "home");
            ui.AddButton(T("后退", "後退", "Back"), () => { if (Runtime.Surface != null && Runtime.Surface.Ready) SteamHTMLSurface.GoBack(Runtime.Surface.Handle); }, "back");
            ui.AddButton(T("刷新", "重新整理", "Reload"), () => Runtime.Surface?.Reload(), "refresh");
            ui.AddButton(T("静音", "靜音", "Mute"), () => Runtime.Surface?.ToggleMute(), "mute");
            ui.End();
            ui.BeginRow();
            ui.AddInput("URL", Runtime.LastUrl.Value, value => { }, "address");
            ui.AddButton(T("打开", "開啟", "Open"), () => Runtime.Surface?.Navigate(Window.Get("address").GetString(), true), "go");
            ui.End();
            ui.AddImage((Sprite)null, Runtime.Width.Value, Runtime.Height.Value, "web");
            ui.AddLabel("", "status"); Window = ui.Show();
            canvas = Window.Rect.GetComponentInParent<Canvas>();
            mainRow = Window.Get("more").root.transform.parent.gameObject;
            toolRow = Window.Get("back").root.transform.parent.gameObject;
            addressRow = Window.Get("address").root.transform.parent.gameObject;
            toolRow.SetActive(false); addressRow.SetActive(false);
            Window.Get("status").root.SetActive(false);
            Window.frame.titleText.gameObject.SetActive(false);
            Window.frame.closeButton.gameObject.SetActive(false);
            if (Window.frame.dragHandle != null) Window.frame.dragHandle.enabled = false;
            DisableAutoLayout(Window.Rect);
            DisableAutoLayout(Window.frame.contentRoot);
            var content = Window.frame.contentRoot;
            content.anchorMin = Vector2.zero; content.anchorMax = Vector2.one;
            content.offsetMin = new Vector2(8, 8); content.offsetMax = new Vector2(-8, -8);
            foreach (string id in new[] { "more", "minimize" }) {
                var buttonLayout = Window.Get(id).root.GetComponent<LayoutElement>() ?? Window.Get(id).root.AddComponent<LayoutElement>();
                buttonLayout.minWidth = buttonLayout.preferredWidth = 64; buttonLayout.flexibleWidth = 0;
                buttonLayout.minHeight = buttonLayout.preferredHeight = 28;
            }
            var move = new GameObject("MoveWindow", typeof(RectTransform), typeof(Image), typeof(VideoMove));
            move.transform.SetParent(mainRow.transform, false);
            var moveLayout = move.AddComponent<LayoutElement>(); moveLayout.ignoreLayout = true;
            var moveRect = (RectTransform)move.transform;
            moveRect.anchorMin = new Vector2(0, 0); moveRect.anchorMax = Vector2.one;
            moveRect.offsetMin = new Vector2(144, 0); moveRect.offsetMax = Vector2.zero;
            move.GetComponent<Image>().color = Color.clear; move.GetComponent<VideoMove>().Owner = this;
            var element = Window.Get("web");
            if (element.image != null) element.image.enabled = false;
            var web = new GameObject("WebContent", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            web.transform.SetParent(element.root.transform, false);
            var webRect = (RectTransform)web.transform; webRect.anchorMin = Vector2.zero; webRect.anchorMax = Vector2.one; webRect.offsetMin = webRect.offsetMax = Vector2.zero;
            image = web.GetComponent<RawImage>(); image.color = Color.white; image.raycastTarget = true;
            image.uvRect = new Rect(0, 1, 1, -1);
            web.AddComponent<BrowserPointer>().Owner = this;
            var grip = new GameObject("VideoResize", typeof(RectTransform), typeof(Image));
            grip.transform.SetParent(Window.Rect, false);
            var rect = (RectTransform)grip.transform; rect.anchorMin = rect.anchorMax = new Vector2(1, 0); rect.pivot = new Vector2(1, 0); rect.anchoredPosition = new Vector2(-3, 3); rect.sizeDelta = new Vector2(12, 12);
            grip.GetComponent<Image>().color = new Color(0.3f, 0.8f, 0.8f, 0.9f); grip.AddComponent<VideoResize>().Owner = this;
            FitToScreen();
        }
        private static void DisableAutoLayout(RectTransform rect)
        {
            var layout = rect.GetComponent<LayoutGroup>(); if (layout != null) layout.enabled = false;
            var fitter = rect.GetComponent<ContentSizeFitter>(); if (fitter != null) fitter.enabled = false;
        }
        private static void PlaceRow(GameObject row, float top, float height)
        {
            var rect = (RectTransform)row.transform;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(0.5f, 1);
            rect.offsetMin = new Vector2(0, -top - height); rect.offsetMax = new Vector2(0, -top);
        }
        private void LayoutContent()
        {
            PlaceRow(mainRow, 0, 28); PlaceRow(toolRow, 32, 28); PlaceRow(addressRow, 64, 28);
            var web = (RectTransform)Window.Get("web").root.transform;
            DisableAutoLayout(web);
            web.anchorMin = Vector2.zero; web.anchorMax = Vector2.one;
            web.offsetMin = new Vector2(0, importantStatus ? 28 : 0);
            web.offsetMax = new Vector2(0, tools ? -100 : -36);
            var status = (RectTransform)Window.Get("status").root.transform;
            status.anchorMin = Vector2.zero; status.anchorMax = new Vector2(1, 0);
            status.offsetMin = Vector2.zero; status.offsetMax = new Vector2(0, 24);
        }
        internal void MoveWindow(Vector2 delta)
        {
            Window.Rect.anchoredPosition += delta / Math.Max(0.01f, canvas == null ? 1 : canvas.scaleFactor);
            FitToScreen();
        }
        internal void Status(string value, bool important) { if (Alive) { bool changed = importantStatus != important; importantStatus = important; Window.Get("status").SetText(value ?? ""); Window.Get("status").root.SetActive(importantStatus); if (changed) FitToScreen(); } }
        private void ToggleTools() { tools = !tools; toolRow.SetActive(tools); addressRow.SetActive(tools); Window.Get("status").root.SetActive(importantStatus); if (!tools) FocusBrowser(false); FitToScreen(); }
        internal void SyncResolution()
        {
            if (!Visible || image == null || image.rectTransform.rect.width < 1 || image.rectTransform.rect.height < 1 || Runtime.Surface == null || !Runtime.Surface.Ready) return;
            image.rectTransform.GetWorldCorners(corners);
            Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(UICamera, corners[0]);
            Vector2 topLeft = RectTransformUtility.WorldToScreenPoint(UICamera, corners[1]);
            Vector2 bottomRight = RectTransformUtility.WorldToScreenPoint(UICamera, corners[3]);
            int width, height;
            Rules.RenderSize(Vector2.Distance(bottomLeft, bottomRight), Vector2.Distance(bottomLeft, topLeft), SystemInfo.maxTextureSize, out width, out height);
            float scale = Mathf.Clamp(width / Math.Max(1f, image.rectTransform.rect.width), 0.5f, 4f);
            Runtime.Surface.Resize(width, height, scale);
        }
        internal void SetAddress(string value) { if (Alive && !AddressFocused) Window.Get("address").SetString(value ?? "", false); }
        internal void SetTexture(Texture texture) { if (image != null) image.texture = texture; }
        internal bool Contains(Vector2 screen) { return Visible && RectTransformUtility.RectangleContainsScreenPoint(Window.Rect, screen, UICamera); }
        internal bool ContainsWeb(Vector2 screen) { return Visible && image != null && RectTransformUtility.RectangleContainsScreenPoint(image.rectTransform, screen, UICamera); }
        internal bool ContainsConfirmation(Vector2 screen) { return confirmation != null && confirmation.IsVisible && RectTransformUtility.RectangleContainsScreenPoint(confirmation.Rect, screen, UICamera); }
        internal void MovePointer(Vector2 screen)
        {
            if (image == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform, screen, UICamera, out local)) return;
            Rect rect = image.rectTransform.rect;
            Runtime.Surface?.Move((local.x - rect.xMin) / rect.width, (local.y - rect.yMin) / rect.height);
        }
        internal void FocusBrowser(bool value)
        {
            if (BrowserFocus == value) return; BrowserFocus = value;
            if (value) { previousIme = Input.imeCompositionMode; Input.imeCompositionMode = IMECompositionMode.On; if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); }
            else Input.imeCompositionMode = previousIme;
            Runtime.Surface?.Focus(value);
        }
        internal void Tick()
        {
            if (!Visible) return;
            if (BrowserFocus && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null) FocusBrowser(false);
            if (AddressFocused) FocusBrowser(false);
            if (AddressFocused && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) Runtime.Surface?.Navigate(Window.Get("address").GetString(), true);
            if (BrowserFocus) { Runtime.Surface?.Keys(); Input.compositionCursorPos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y); }
            if (resizePending && Time.unscaledTime >= resizeAt) { resizePending = false; SyncResolution(); }
            if (!resizePending && Time.unscaledTime >= nextResolutionCheck) { nextResolutionCheck = Time.unscaledTime + 0.5f; SyncResolution(); }
        }
        internal void Resize(Vector2 delta)
        {
            if (!Alive) return;
            var canvas = Window.Rect.GetComponentInParent<Canvas>(); float scale = canvas == null ? 1 : canvas.scaleFactor;
            int width = Rules.Clamp(Runtime.Width.Value + (int)(delta.x / scale), Rules.MinWidth, Rules.MaxWidth);
            int height = Rules.Clamp(Runtime.Height.Value - (int)(delta.y / scale), Rules.MinHeight, Rules.MaxHeight);
            Runtime.Width.Set(width); Runtime.Height.Set(height);
            Window.Get("web").SetPreferredSize(width, height);
            Window.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + 16);
            Window.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + ChromeHeight);
            FitToScreen();
            resizePending = true; resizeAt = Time.unscaledTime + 0.2f;
        }
        private void FitToScreen()
        {
            if (!Alive) return;
            var parent = Window.Rect.parent as RectTransform;
            if (parent == null) return;
            int width = Rules.Clamp(Runtime.Width.Value, Rules.MinWidth, Math.Max(Rules.MinWidth, (int)parent.rect.width - 60));
            int height = Rules.Clamp(Runtime.Height.Value, Rules.MinHeight, Math.Max(Rules.MinHeight, (int)parent.rect.height - ChromeHeight - 20));
            Runtime.Width.Set(width); Runtime.Height.Set(height);
            Window.Get("web").SetPreferredSize(width, height);
            Window.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + 16);
            Window.Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + ChromeHeight);
            Vector2 position = Window.Rect.anchoredPosition;
            float limitX = Math.Max(0, (parent.rect.width - width - 16) * 0.5f), limitY = Math.Max(0, (parent.rect.height - height - ChromeHeight) * 0.5f);
            position.x = Mathf.Clamp(position.x, -limitX, limitX); position.y = Mathf.Clamp(position.y, -limitY, limitY);
            Window.Rect.anchoredPosition = position;
            LayoutContent();
        }
        internal void SetVisible(bool visible)
        {
            if (!Alive) return;
            FocusBrowser(false);
            if (visible) { Window.Show(); FitToScreen(); nextResolutionCheck = 0; } else { ResolveConfirm(false); SaveLayout(); Window.Hide(); }
            Runtime.Surface?.SetHidden(!visible);
        }
        private void SaveLayout()
        {
            if (!Alive) return;
            FitToScreen();
            Vector2 position = Window.Rect.anchoredPosition; Runtime.X.Set(position.x); Runtime.Y.Set(position.y); ModConfig.For(Runtime.Id).Save();
        }
        internal void Confirm(string message, Action<bool> callback)
        {
            FocusBrowser(false);
            ResolveConfirm(false);
            respond = callback;
            var ui = CustomUIManager.Instance.CreateWindow(Runtime.Id + "_confirm", Text.Title, "", null, CustomUIManager.Style.Game);
            ui.SetSize(460, 240).Center().OnClose(() => ResolveConfirm(false));
            ui.AddLabel(message ?? "", "message");
            ui.AddButton(T("确定", "確定", "OK"), () => ResolveConfirm(true), "ok");
            ui.AddButton(T("取消", "取消", "Cancel"), () => ResolveConfirm(false), "cancel");
            confirmation = ui.Show();
        }
        private void ResolveConfirm(bool accepted)
        {
            var callback = respond; respond = null;
            var dialog = confirmation; confirmation = null;
            if (dialog != null && dialog.IsAlive) dialog.Close();
            if (callback != null) callback(accepted);
        }
        public void Dispose()
        {
            FocusBrowser(false); ResolveConfirm(false); SaveLayout();
            var window = Window; Window = null;
            if (window != null && window.IsAlive) window.Close();
        }
    }
    public sealed class BrowserPointer : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IScrollHandler, IDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        internal VideoWindow Owner;
        public void OnPointerDown(PointerEventData value) { Owner.FocusBrowser(true); Owner.Dragging = true; Owner.MovePointer(value.position); Runtime.Surface?.Button(value.button, true); }
        public void OnPointerUp(PointerEventData value) { Owner.MovePointer(value.position); Runtime.Surface?.Button(value.button, false); Owner.Dragging = false; }
        public void OnPointerClick(PointerEventData value) { if (value.clickCount == 2 && Runtime.Surface != null && Runtime.Surface.Ready) SteamHTMLSurface.MouseDoubleClick(Runtime.Surface.Handle, value.button == PointerEventData.InputButton.Right ? EHTMLMouseButton.eHTMLMouseButton_Right : EHTMLMouseButton.eHTMLMouseButton_Left); }
        public void OnDrag(PointerEventData value) { Owner.MovePointer(value.position); }
        public void OnScroll(PointerEventData value) { Owner.MovePointer(value.position); Runtime.Surface?.Scroll(value.scrollDelta.y); }
        public void OnPointerEnter(PointerEventData value) { Owner.MovePointer(value.position); }
        public void OnPointerExit(PointerEventData value) { if (!Owner.Dragging) Runtime.Surface?.Move(-1, -1); }
        private void Update() { if (Owner.ContainsWeb(Input.mousePosition)) Owner.MovePointer(Input.mousePosition); }
    }
    public sealed class VideoMove : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal VideoWindow Owner;
        public void OnBeginDrag(PointerEventData value) { Owner.Dragging = true; Owner.FocusBrowser(false); }
        public void OnDrag(PointerEventData value) { Owner.MoveWindow(value.delta); }
        public void OnEndDrag(PointerEventData value) { Owner.Dragging = false; }
    }
    public sealed class VideoResize : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal VideoWindow Owner;
        public void OnBeginDrag(PointerEventData value) { Owner.Dragging = true; Owner.FocusBrowser(false); }
        public void OnDrag(PointerEventData value) { Owner.Resize(value.delta); }
        public void OnEndDrag(PointerEventData value) { Owner.Dragging = false; }
    }
    [HarmonyPatch(typeof(InputActionManager), "Update")]
    internal static class BrowserInputShield
    {
        [HarmonyPrefix] private static bool Prefix(InputActionManager __instance)
        {
            bool block = Runtime.ShouldBlock();
            if (block && !Runtime.BlockedLastFrame) __instance.Reset();
            Runtime.BlockedLastFrame = block; return !block;
        }
    }
}
