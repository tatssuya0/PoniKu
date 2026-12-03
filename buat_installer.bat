@echo off
cd /d "%~dp0"
echo [1/2] Membangun aplikasi...
if exist hasil rmdir /s /q hasil
dotnet publish PoniKu.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o hasil
if errorlevel 1 goto gagal

echo [2/2] Membuat installer...
set "ISCC="
for %%D in ("%ProgramFiles(x86)%\Inno Setup 6" "%ProgramFiles%\Inno Setup 6" "%LOCALAPPDATA%\Programs\Inno Setup 6" "%ProgramFiles(x86)%\Inno Setup 7" "%ProgramFiles%\Inno Setup 7" "%LOCALAPPDATA%\Programs\Inno Setup 7") do if exist "%%~D\ISCC.exe" set "ISCC=%%~D\ISCC.exe"
if not defined ISCC (
  echo Inno Setup belum ditemukan. Instal dulu dari https://jrsoftware.org/isdl.php
  goto gagal
)
"%ISCC%" installer.iss
if errorlevel 1 goto gagal

echo.
echo SELESAI. Installer ada di folder "installer": PoniKu-Setup.exe
pause
exit /b 0

:gagal
echo.
echo Gagal. Screenshot pesan di atas.
pause
exit /b 1
