$ErrorActionPreference='Stop'
$g=Join-Path $env:PROBABLY_STOLEN_PATH 'Probably Stolen_Data/Managed'
[void][Reflection.Assembly]::LoadFrom((Join-Path $g 'Unity.Burst.Cecil.dll'))
$video=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path package/InShopVideo.dll).Path)
$passed=0
function Check([bool]$ok,[string]$label){if(!$ok){throw "Video contract failed: $label"};$script:passed++;Write-Output "PASS $label"}
function Calls($type,$method){$video.MainModule.GetType($type).Methods | Where-Object Name -eq $method | ForEach-Object {$_.Body.Instructions | ForEach-Object {[string]$_.Operand}}}
$paint=@(Calls InShopVideo.Browser Paint)
Check (@($paint|Where-Object {$_ -match 'Rules::ValidFrame'}).Count -eq 1) 'BGRA frame bounds checked before upload'
Check (@($paint|Where-Object {$_ -match 'Texture2D::LoadRawTextureData\(System.IntPtr,System.Int32\)'}).Count -eq 1) 'Steam pixels copied directly into Unity texture before pointer expiry'
Check (@($video.MainModule.GetType('InShopVideo.Browser').Fields|Where-Object {$_.FieldType.FullName -eq 'System.IntPtr'}).Count -eq 0) 'native paint pointer never retained in browser state'
Check (@($paint|Where-Object {$_ -match 'Texture2D::Apply'}).Count -eq 0) 'GPU upload kept out of paint callback'
Check (@((Calls InShopVideo.Browser Tick)|Where-Object {$_ -match 'Texture2D::Apply'}).Count -eq 1) 'dirty frame GPU upload throttled in Unity tick'
$dispose=@(Calls InShopVideo.Browser Dispose)
Check (@($dispose|Where-Object {$_ -match 'SteamHTMLSurface::RemoveBrowser'}).Count -eq 1) 'close removes only the owned browser'
Check (@($dispose|Where-Object {$_ -match 'SteamHTMLSurface::Shutdown'}).Count -eq 0) 'close does not shut down other mods HTML browsers'
Check (@($dispose|Where-Object {$_ -match 'System.IDisposable::Dispose'}).Count -gt 0) 'Steam callbacks disposed on close'
Check (@((Calls InShopVideo.Browser SetHidden)|Where-Object {$_ -match 'SteamHTMLSurface::SetBackgroundMode'}).Count -eq 1) 'hidden browser uses native media pause mode'
Check (@((Calls InShopVideo.BrowserInputShield Prefix)|Where-Object {$_ -match 'Runtime::ShouldBlock'}).Count -eq 1) 'native input loop consults window shield'
Check (@((Calls InShopVideo.BrowserInputShield Prefix)|Where-Object {$_ -match 'InputActionManager::Reset'}).Count -eq 1) 'entering browser cancels stale game drag input'
Check (@((Calls InShopVideo.Runtime ShouldBlock)|Where-Object {$_ -match 'Rules::BlockInput'}).Count -eq 1) 'tested input state decision is used by runtime'
$steam=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $g 'com.rlabrecque.steamworks.net.dll'))
foreach($name in 'HTML_BrowserReady_t','HTML_StartRequest_t','HTML_JSAlert_t','HTML_JSConfirm_t','HTML_FileOpenDialog_t','HTML_NeedsPaint_t'){
 Check ($null -ne $steam.MainModule.GetType('Steamworks.'+$name)) "required native browser callback exists: $name"
}
Check (@($video.MainModule.Types.Methods|Where-Object IsPInvokeImpl).Count -eq 0) 'mod declares no native DLL imports'
$references=@($video.MainModule.GetMemberReferences()|ForEach-Object FullName)
Check (@($references|Where-Object {$_ -match 'Process::Start|Application::OpenURL|SteamFriends::ActivateGameOverlayToWebPage'}).Count -eq 0) 'video remains inside Unity instead of launching another window or overlay'
Check (@($references|Where-Object {$_ -match 'GeneralHelper::SetItemOwned|PlayerStore::ModCash|PlayerStore::BuyItem'}).Count -eq 0) 'browser does not change inventory money or transactions'
Check (@($references|Where-Object {$_ -match 'AddGameOptionKeyBind|DefineEnum.*KeyCode'}).Count -eq 0) 'mod registers no game hotkey'
Check (@($video.MainModule.GetType('InShopVideo.Runtime').Fields|Where-Object {$_.Name -eq 'Hotkey'}).Count -eq 0) 'legacy F6 configuration removed'
$visible=@(Calls InShopVideo.VideoWindow SetVisible)
Check (@($visible|Where-Object {$_ -match 'LoadURL|Navigate|RemoveBrowser|Dispose|Runtime::Close'}).Count -eq 0) 'hide and reopen never navigate dispose or replace browser'
Check (@($visible|Where-Object {$_ -match 'CustomUIWindow::Hide'}).Count -eq 1 -and @($visible|Where-Object {$_ -match 'CustomUIWindow::Show'}).Count -eq 1) 'same Unity window hidden and restored'
Check (@((Calls InShopVideo.Browser Resize)|Where-Object {$_ -match 'SetDPIScalingFactor'}).Count -eq 1) 'physical surface paired with CSS DPI scaling'
Check (@((Calls InShopVideo.VideoWindow SyncResolution)|Where-Object {$_ -match 'GetWorldCorners'}).Count -eq 1) 'render size measured from actual viewport screen corners'
Check (@((Calls InShopVideo.VideoWindow SyncResolution)|Where-Object {$_ -match 'Rules::RenderSize'}).Count -eq 1) 'hardware and 4K texture bounds applied to viewport'
Check (@((Calls InShopVideo.Runtime ShouldBlock)|Where-Object {$_ -match 'FloatingLauncher::Contains'}).Count -eq 1) 'floating launcher shields underlying game input'
Check (@((Calls InShopVideo.FloatingLauncher Build)|Where-Object {$_ -match 'UnityEngine.UI.Selectable::set_navigation'}).Count -eq 1) 'launcher cannot steal keyboard navigation as an implicit hotkey'
$toggle=$video.MainModule.GetType('InShopVideo.Runtime').Methods|Where-Object Name -eq Toggle
$instructions=@($toggle.Body.Instructions)
$show=@($instructions|Where-Object {[string]$_.Operand -match 'VideoWindow::SetVisible'})
Check ($show.Count -eq 1 -and $show[0].Next.OpCode.Name -eq 'ret') 'existing page restored and returns before browser construction'
Check (@($references|Where-Object {$_ -match 'Bilibili|b23.tv'}).Count -eq 0) 'no Bilibili API dependency'
$build=@(Calls InShopVideo.VideoWindow Build)
Check (@($build|Where-Object {$_ -match 'DisableAutoLayout'}).Count -eq 2) 'stock header and content layout cannot displace manually centered viewport'
Check (@((Calls InShopVideo.VideoWindow FitToScreen)|Where-Object {$_ -match 'LayoutContent'}).Count -eq 1) 'viewport placement reapplied after resize and reopen'
Check (@((Calls InShopVideo.VideoWindow MoveWindow)|Where-Object {$_ -match 'FitToScreen'}).Count -eq 1) 'titleless drag remains clamped inside screen'
Write-Output "TOTAL $passed video runtime/native API contract checks passed"
