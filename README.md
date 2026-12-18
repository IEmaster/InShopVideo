# 摸鱼一键毕业-在游戏里刷抖音看视频 · 测试版 0.2.2

**适配游戏 1.0.1.5**

选择“跟随游戏”时，小窗会缓存游戏语言，切换语言时再更新，避免每帧查询 Unity。手动指定的语言独立生效。可以继续使用原有存档。

在店铺画面内浏览网页、观看视频。默认首页是抖音；地址栏可打开任意 HTTP/HTTPS 网站，不限制域名或端口，也可直接输入域名。网页直接绘制在游戏小窗中，无需另装浏览器组件。

## 使用

1. 通过 Steam 启动游戏并启用模组；更换 DLL 后按游戏提示重启。
2. 进入店铺，点击右侧“摸鱼”悬浮按钮展开；按钮可拖动，位置自动保存。
3. 没有标题栏，默认只留“更多、收起”两个按钮。“更多”展开地址栏、首页、后退、刷新和静音。“首页”返回抖音。网页两侧保持相同边距。
4. 拖动顶部按钮旁的空白处移动窗口，拖动右下角青色方块调整大小。

点击悬浮按钮或“收起”均只隐藏窗口，保留同一个网页实例、当前页面和页面内播放进度；不重新打开首页。收起时网页音视频进入 Steam 后台暂停模式。展开后可继续操作；网站可能要求点击继续播放。退出存档、禁用模组或退出游戏才会释放浏览器。这种页面保留不代表跨游戏重启恢复精确播放进度。

**已取消 F6 和所有模组快捷键。** 网页获得焦点后仍支持正常输入、复制粘贴、中文输入法及网页自身的按键。Esc 交给网页，不作为模组开关。

## 清晰度与缩放

网页纹理按照小窗实际占用的屏幕像素渲染，配合 Steam DPI 保持网页字号和布局；不再把 800×450 纹理直接放大到 4K 画布。缩放、游戏分辨率改变和重新展开时自动检查渲染尺寸，鼠标使用对应的物理像素坐标。

纹理上限为 3840×2160，同时尊重显卡纹理限制，超出时按比例缩小。小窗不必占满整块 4K 屏幕；实际视频清晰度仍由抖音片源、网站画质设置、网络和账号权限决定。可在设置中选择简体中文、繁體中文或 English，以及 10—60 帧的更新上限。默认逻辑浏览区域 800×450、30 帧；更大画面增加 CPU/GPU 占用。

## 安装与兼容性

解压到 `Probably Stolen/Mods/InShopVideo/`，使 `manifest.xml` 和 `InShopVideo.dll` 直接位于该目录。启用并按游戏提示重启；运行中的旧 DLL 不会自动替换。

需要 Steam 客户端和 **steam** 权限。使用游戏附带 Steam HTML Surface，无额外 WebView2、CEF 或配套模组。网站登录、地区和格式限制仍有效；本模组不读取或导出 Cookie，不保存登录中转链接。不支持本地文件上传。

操作小窗时阻止输入穿透到店铺，点击外部恢复游戏交互。看视频不会暂停游戏时间，不改动物品、价格、订单或存档。

## 验证

代码检查覆盖小窗规则、游戏接口和语言初始化。此前的无窗口 Steam 测试测得 1600×900 画面、800×450 CSS 布局、DPR=2；物理点击 (800,450) 正确落在 CSS (400,225)。隐藏/展开后页面内状态保持，未重新加载。

没有控制游戏窗口、鼠标、键盘或重启游戏。尚未人工验收实际 4K 游戏界面的视觉效果、悬浮按钮拖动和各网站视频行为，当前仍为测试版。

接口文档：https://partner.steamgames.com/doc/api/ISteamHTMLSurface

![Cover](https://raw.githubusercontent.com/IEmaster/InShopVideo/main/docs/cover-landscape.png)

## 项目链接

- [创意工坊一键订阅](https://steamcommunity.com/sharedfiles/filedetails/?id=3846742078)
- [GitHub 源码](https://github.com/IEmaster/InShopVideo)
- [最新安装包](https://github.com/IEmaster/InShopVideo/releases/latest)
- [English](README.en.md) · [繁體中文](README.zh-Hant.md)

## 从源码构建

安装 Visual Studio C# 编译工具，在 PowerShell 运行 `./build.ps1 -GamePath "你的Probably Stolen安装目录" -Tests`。构建引用本机游戏程序集，仓库不分发游戏程序集。安装包输出到 `dist/`。后续发布请按 [RELEASING.md](https://github.com/IEmaster/InShopVideo/blob/main/RELEASING.md) 同步 GitHub 和现有工坊条目。

## 封面与图库

主封面采用16:9横版；原正方形封面保留在工坊附加图片中。

[Original square artwork](https://raw.githubusercontent.com/IEmaster/InShopVideo/main/docs/cover.png)
