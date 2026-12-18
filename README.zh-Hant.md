# 摸魚一鍵畢業-在遊戲裡刷抖音看影片 · 測試版 0.2.2

**支援遊戲 1.0.1.5**

選擇「跟隨遊戲」時，小窗會快取遊戲語言，切換語言時再更新，避免每幀查詢 Unity。手動指定的語言可獨立生效。可繼續使用原有存檔。

在店鋪畫面內瀏覽網頁及觀看影片，預設首頁為抖音。可開啟任意 HTTP/HTTPS 網站，不限制網域或連接埠，也可直接輸入網域。網頁直接繪製於可拖曳、縮放的小窗，無須另外安裝瀏覽器元件。

## 使用

透過 Steam 啟動遊戲，啟用模組並依提示重新啟動。進入店鋪後點擊右側「摸魚」懸浮按鈕；按鈕可拖曳，位置會儲存。移除標題列，預設只留「更多、收起」。「更多」展開網址列、首頁、後退、重新整理和靜音。「首頁」開啟抖音，網頁左右採相同邊距。拖曳按鈕旁的頂部空白處移動，拖曳右下角青色方塊調整大小。

懸浮按鈕與「收起」都只隱藏同一個視窗與瀏覽器，保留目前頁面及頁面內的播放進度，不重新開啟首頁。收起時使用 Steam 背景模式暫停媒體；網站可能要求點擊繼續播放。離開存檔、停用模組或退出遊戲才會釋放瀏覽器。跨遊戲重新啟動不保證還原精確播放進度。

**取消 F6 及所有模組快捷鍵。** 網頁取得焦點後仍可使用正常文字輸入、中文輸入法、複製貼上及網站按鍵。Esc 交給網頁。

## 清晰度與縮放

依照小窗實際佔用的螢幕像素繪製網頁，搭配 Steam DPI 維持字號及版面，不再直接放大低解析度紋理。縮放、遊戲解析度變更及展開時會檢查尺寸；滑鼠座標同步使用實體像素。

紋理上限為 3840×2160，並遵守顯示卡限制，超出時按比例縮小。實際影片畫質仍取決於抖音片源、網站設定、帳號及網路。設定支援簡體中文、繁體中文、English，以及 10—60 FPS 上限。預設邏輯瀏覽區域 800×450、30 FPS；較大畫面增加 CPU/GPU 負擔。

## 安裝與相容性

解壓縮至 `Probably Stolen/Mods/InShopVideo/`，讓 manifest.xml 和 InShopVideo.dll 直接位於該目錄。替換 DLL 後須重新啟動遊戲。需要 Steam 客戶端與 **steam** 權限；使用遊戲附帶的 Steam HTML Surface，無須 WebView2、CEF 或配套模組。網站登入、地區和格式限制仍有效。不讀取或匯出 Cookie、不儲存登入中轉連結、不支援上傳本機檔案。

操作小窗時阻擋輸入穿透到店鋪，點擊外部恢復遊戲互動。不暫停遊戲時間，不更動物品、金錢、訂單或存檔。

## 驗證

程式檢查涵蓋小窗規則、遊戲介面和語言初始化。先前的無視窗 Steam 測試確認 1600×900 畫面、800×450 CSS 版面、DPR=2，以及正確點擊座標和收起／展開後的頁面狀態保留。

未控制遊戲視窗、滑鼠、鍵盤或重新啟動遊戲。實際 4K 遊戲視覺、懸浮按鈕拖曳及各網站播放行為仍待人工驗收，目前為測試版。

介面文件：https://partner.steamgames.com/doc/api/ISteamHTMLSurface

![Cover](https://raw.githubusercontent.com/IEmaster/InShopVideo/main/docs/cover-landscape.png)

## 專案連結

- [創意工坊一鍵訂閱](https://steamcommunity.com/sharedfiles/filedetails/?id=3846742078)
- [GitHub原始碼](https://github.com/IEmaster/InShopVideo)
- [最新安裝包](https://github.com/IEmaster/InShopVideo/releases/latest)
- [简体中文](README.md) · [English](README.en.md)

## 從原始碼建置

安裝 Visual Studio C# 編譯工具，在 PowerShell 執行 `./build.ps1 -GamePath "你的Probably Stolen安裝目錄" -Tests`。建置參照本機遊戲組件，倉庫不分發遊戲組件。ZIP輸出至 `dist/`。後續發布請依 [RELEASING.md](https://github.com/IEmaster/InShopVideo/blob/main/RELEASING.md) 同步GitHub與既有工坊項目。

## 封面與圖庫

主封面採用16:9橫版；原正方形封面保留於工坊附加圖片。

[Original square artwork](https://raw.githubusercontent.com/IEmaster/InShopVideo/main/docs/cover.png)
