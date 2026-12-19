@echo off
setlocal
cd /d "%~dp0"
dotnet publish Clips.csproj -c Release -r win-x64 --self-contained false -o "%~dp0dist" || exit /b 1
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "WINMD="
for /d %%d in ("%ProgramFiles(x86)%\Windows Kits\10\UnionMetadata\10.*") do if exist "%%d\Windows.winmd" set "WINMD=%%d\Windows.winmd"
if not defined WINMD (echo Windows SDK is required for VAR-OCR. & exit /b 1)
"%FX%\csc.exe" /nologo /target:exe /optimize+ /out:dist\VAR-OCR.exe /r:"%FX%\System.Runtime.dll" /r:"%FX%\System.Runtime.InteropServices.WindowsRuntime.dll" /r:"%FX%\System.Runtime.WindowsRuntime.dll" /r:"%WINMD%" /r:System.Drawing.dll Ocr\Ocr.cs
exit /b %errorlevel%
