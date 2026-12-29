@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo csc.exe not found - .NET Framework 4.x is required.
  exit /b 1
)
if not exist "%~dp0dist" mkdir "%~dp0dist"

set "SFXRES="
if exist "%~dp0sfx\sfxpack.bin" set "SFXRES=/resource:"%~dp0sfx\sfxpack.bin",sfxpack.bin"

set "REFS=/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll"
set "SRCS="%~dp0Config.cs" "%~dp0Clips.cs" "%~dp0SmallPetClips.cs" "%~dp0ZooClips.cs" "%~dp0AquaticClips.cs" "%~dp0CatEngine.cs" "%~dp0Native.cs" "%~dp0Renderer.cs" "%~dp0ZooRenderer.cs" "%~dp0AquaticRenderer.cs" "%~dp0Details.cs" "%~dp0Accessories.cs" "%~dp0Companion.cs" "%~dp0RendererFx.cs" "%~dp0OverlayForm.cs" "%~dp0Sound.cs" "%~dp0SettingsForm.cs" "%~dp0App.cs" "%~dp0Program.cs""

if not exist "%~dp0cat.ico" (
  "%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /out:"%~dp0dist\CatCursorFree.exe" %REFS% %SRCS%
  if errorlevel 1 exit /b 1
  start /wait "" "%~dp0dist\CatCursorFree.exe" --make-icon "%~dp0cat.ico" black
  if errorlevel 1 exit /b 1
  echo Generated: %~dp0cat.ico
)

"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /win32icon:"%~dp0cat.ico" %SFXRES% /out:"%~dp0dist\CatCursorFree.exe" %REFS% %SRCS%
if errorlevel 1 exit /b 1
echo Built: %~dp0dist\CatCursorFree.exe

"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /win32icon:"%~dp0cat.ico" /win32manifest:"%~dp0uiaccess.manifest" %SFXRES% /out:"%~dp0dist\CatCursorFree-UIAccess.exe" %REFS% %SRCS%
if errorlevel 1 exit /b 1
echo Built: %~dp0dist\CatCursorFree-UIAccess.exe

"%CSC%" /nologo /target:winexe /optimize+ /platform:anycpu /win32icon:"%~dp0cat.ico" /win32manifest:"%~dp0setup.manifest" /resource:"%~dp0dist\CatCursorFree-UIAccess.exe",CatCursorFree.exe /out:"%~dp0dist\CatCursorFree-Setup.exe" %REFS% "%~dp0Setup.cs"
if errorlevel 1 exit /b 1
echo Built: %~dp0dist\CatCursorFree-Setup.exe
