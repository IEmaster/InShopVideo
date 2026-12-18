param(
 [Parameter(Mandatory=$true)][string]$GamePath,
 [string]$CompilerPath,
 [switch]$Tests
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$managed=Join-Path $GamePath 'Probably Stolen_Data/Managed'
if(!(Test-Path -LiteralPath (Join-Path $managed 'Assembly-CSharp.dll'))){throw 'GamePath must point to the Probably Stolen installation.'}
if(!$CompilerPath){
 $command=Get-Command csc.exe -ErrorAction SilentlyContinue
 if($command){$CompilerPath=$command.Source}
 else {
  $vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
  if(Test-Path -LiteralPath $vswhere){$CompilerPath=(& $vswhere -latest -products '*' -find 'MSBuild/Current/Bin/Roslyn/csc.exe' | Select-Object -First 1)}
 }
}
if(!$CompilerPath -or !(Test-Path -LiteralPath $CompilerPath)){throw 'Install Visual Studio Build Tools (C# compiler), or supply -CompilerPath.'}
Push-Location $root
$previousGamePath=$env:PROBABLY_STOLEN_PATH
try {
 $env:PROBABLY_STOLEN_PATH=$GamePath
 New-Item -ItemType Directory -Path artifacts,dist -Force | Out-Null
 $references=@('Assembly-CSharp','Assembly-CSharp-firstpass','UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.TextRenderingModule','UnityEngine.UIModule','UnityEngine.UI','Unity.TextMeshPro','Unity.Localization','Unity.ResourceManager','0Harmony','com.rlabrecque.steamworks.net','netstandard') | ForEach-Object { '/r:'+(Join-Path $managed ($_+'.dll')) }
 $sources=@(Get-ChildItem src -Filter '*.cs' -File | ForEach-Object FullName)
 & $CompilerPath /nologo /target:library /optimize+ /out:package/InShopVideo.dll @references @sources
 if($LASTEXITCODE){throw 'Compilation failed'}
 & ./tools/scan.ps1 -GamePath $GamePath > artifacts/native-scan.txt
 if($Tests){
  & $CompilerPath /nologo /target:exe /out:artifacts/language-tests.exe src/GameLanguage.cs src/InShopVideoText.cs tests/TestLanguageStartup.cs
  if($LASTEXITCODE){throw 'Language test compilation failed'}
  & ./artifacts/language-tests.exe > artifacts/language-tests.txt
  if($LASTEXITCODE){throw 'Language startup tests failed'}
  Get-Content artifacts/language-tests.txt -Tail 1
  & $CompilerPath /nologo /target:exe /out:artifacts/video-tests.exe src/InShopVideoRules.cs tests/TestInShopVideoRules.cs
  if($LASTEXITCODE){throw 'Rules test compilation failed'}
  & ./artifacts/video-tests.exe > artifacts/video-tests.txt
  if($LASTEXITCODE){throw 'Rules tests failed'}
  & ./tests/native-contract.ps1 > artifacts/native-contract-tests.txt
  Get-Content artifacts/video-tests.txt,artifacts/native-contract-tests.txt | Select-String '^TOTAL'
 }
 [xml]$manifest=Get-Content package/manifest.xml -Raw -Encoding UTF8
 $zip=Join-Path $root ('dist/InShopVideo-'+$manifest.ModManifest.ModVersion+'.zip')
 Compress-Archive -Path package/* -DestinationPath $zip -Force
 Write-Output ('Built '+$zip)
} finally {
 $env:PROBABLY_STOLEN_PATH=$previousGamePath
 Pop-Location
}
