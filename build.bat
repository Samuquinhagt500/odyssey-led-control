@echo off
setlocal
pushd "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [ERRO] Compilador C# do .NET Framework 4.x nao encontrado.
  echo        Esperado em: %CSC%
  goto :fail
)

if /i "%~1"=="clean" (
  if exist dist rmdir /s /q dist
  echo Saidas removidas.
  exit /b 0
)

if not exist dist mkdir dist

set "RUNTIME_REFS=/r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll"
set "APP_SOURCES=src\App\AppInfo.cs src\App\AssemblyInfo.cs src\App\Program.cs src\Core\KeyboardLevels.cs src\Core\Settings.cs src\Core\StartupEntry.cs src\Hardware\SamsungSabi.cs src\UI\LogoArt.cs src\UI\MainForm.cs"
set "SETUP_SOURCES=src\App\AppInfo.cs src\Setup\OdysseyLidLedSetup.cs src\Setup\AssemblyInfo.cs src\UI\LogoArt.cs"

echo Compilando aplicativo...
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /debug- ^
  /win32icon:assets\Odyssey.ico /win32manifest:assets\app.manifest ^
  %RUNTIME_REFS% ^
  /out:dist\OdysseyLidLed.exe %APP_SOURCES%
if errorlevel 1 goto :fail

echo Compilando instalador...
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /debug- ^
  /win32icon:assets\Odyssey.ico /win32manifest:assets\app.manifest ^
  /resource:dist\OdysseyLidLed.exe,Payload.exe ^
  %RUNTIME_REFS% ^
  /out:dist\OdysseyLidLedSetup.exe %SETUP_SOURCES%
if errorlevel 1 goto :fail

echo.
echo OK: dist\OdysseyLidLed.exe
echo OK: dist\OdysseyLidLedSetup.exe
popd
exit /b 0

:fail
echo.
echo Falha na compilacao.
popd
exit /b 1
