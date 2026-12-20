param(
 [Parameter(Mandatory=$true)][string]$SdkRoot
)
# Rebuild the desktop UI using the SDK host and precompiled OCR helper from the same package. Use build.cmd for OCR changes.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = Get-ChildItem "$SdkRoot\sdk\8.0.*\Roslyn\bincore\csc.dll" | Sort-Object FullName -Descending | Select-Object -First 1
if (!$compiler) {throw 'Expected a .NET 8 SDK root'}
$refs = foreach ($pack in @('Microsoft.NETCore.App.Ref','Microsoft.WindowsDesktop.App.Ref')) {
 $ver=Get-ChildItem "$SdkRoot\packs\$pack\8.0.*" -Directory | Sort-Object { [Version]$_.Name } -Descending | Select-Object -First 1
 if (!$ver) {throw "Missing $pack"}
 Get-ChildItem "$($ver.FullName)\ref\net8.0\*.dll" | Where-Object FullName -NotMatch 'NETCore.App.Ref.*WindowsBase.dll'
}
$refs += Get-ChildItem "$root\NAudio*.dll"
$output=Join-Path $PSScriptRoot 'dist'
[void][IO.Directory]::CreateDirectory($output)
$receipt=Join-Path $output 'references.rsp'
$refs | ForEach-Object {'-r:"'+$_.FullName+'"'} | Set-Content -Encoding UTF8 $receipt
Push-Location -LiteralPath $PSScriptRoot
try {
 dotnet $compiler.FullName /codepage:65001 /nologo /target:winexe /win32icon:logo.ico /resource:Banner.png,VAR.Banner /resource:logo.png,VAR.Mark /optimize+ /out:"$output\VAR-Clips.dll" "@$receipt" *.cs
 if($LASTEXITCODE -ne 0){throw 'Build failed'}
 Remove-Item -LiteralPath $receipt
 $hostTemplate = Get-ChildItem "$SdkRoot\packs\Microsoft.NETCore.App.Host.win-x64\8.0.*\runtimes\win-x64\native\apphost.exe" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
 if (!$hostTemplate) {throw 'Expected the Windows x64 .NET 8 host pack'}
 $hostModel=Join-Path $compiler.Directory.Parent.Parent.FullName 'Microsoft.NET.HostModel.dll'
 [void][Reflection.Assembly]::LoadFrom($hostModel)
 [Microsoft.NET.HostModel.AppHost.HostWriter]::CreateAppHost($hostTemplate.FullName,"$output\VAR-Clips.Host.exe",'VAR-Clips.dll',$true,"$output\VAR-Clips.dll",$false)
 & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /win32icon:logo.ico "/out:$output\VAR-Clips.exe" /r:System.Net.Http.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll Launcher\Launcher.cs
 if($LASTEXITCODE){throw 'Launcher'}
 foreach($file in @('VAR-Clips.runtimeconfig.json','VAR-OCR.exe','NAudio.Core.dll','NAudio.Wasapi.dll')){
  Copy-Item -LiteralPath "$root\$file" -Destination $output -Force
 }
 foreach($item in @('logo.ico','NOTICE.txt','README.md','docs')){
  Copy-Item -LiteralPath "$PSScriptRoot\$item" -Destination $output -Recurse -Force
 }
 Write-Output "$output\VAR-Clips.exe"
} finally {Pop-Location}
