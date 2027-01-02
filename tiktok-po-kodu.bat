@echo off
setlocal
chcp 866 >nul
title TikTok с телефона по коду
set "APPDIR=%LOCALAPPDATA%\TikTokPK"

call :find
if defined SCRCPY goto installed
where winget >nul 2>&1
if errorlevel 1 goto nowinget
echo Устанавливаю scrcpy...
winget install --exact --id Genymobile.scrcpy --accept-source-agreements --accept-package-agreements
call :find
if not defined SCRCPY goto noscrcpy

:installed
set "ADB=%DIR%adb.exe"
if /i "%~f0"=="%APPDIR%\tiktok.bat" goto start
if not exist "%APPDIR%" mkdir "%APPDIR%"
copy /y "%~f0" "%APPDIR%\tiktok.bat" >nul
powershell -NoProfile -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'TikTok.lnk')); $s.TargetPath=Join-Path $env:LOCALAPPDATA 'TikTokPK\tiktok.bat'; $s.Save()"

:start
"%ADB%" start-server >nul 2>&1
timeout /t 4 >nul
"%ADB%" get-state >nul 2>&1
if not errorlevel 1 goto run

:ask
echo.
echo Телефон и ПК должны быть в одной сети Wi-Fi.
echo На телефоне: Для разработчиков - Отладка по Wi-Fi - включить.
echo Первый раз нажмите там "Подключить устройство с помощью кода подключения".
set "CODE="
set /p "CODE=Введите код из 6 цифр. Если уже подключали этот ПК, просто нажмите Enter: "
if not defined CODE goto connect
set "PAIR="
set /p "PAIR=IP-адрес и порт из окна с кодом, например 192.168.1.5:37123 : "
"%ADB%" pair "%PAIR%" "%CODE%" | findstr /c:"Successfully" >nul
if errorlevel 1 echo Не получилось, проверьте код и адрес.
if errorlevel 1 goto ask
timeout /t 4 >nul
"%ADB%" get-state >nul 2>&1
if not errorlevel 1 goto run

:connect
echo.
echo Теперь нужен адрес с главного экрана "Отладка по Wi-Fi". Порт там другой.
set "ADDR="
set /p "ADDR=IP-адрес и порт: "
"%ADB%" connect "%ADDR%" >nul 2>&1
"%ADB%" get-state >nul 2>&1
if errorlevel 1 echo Не подключилось, попробуйте ещё раз.
if errorlevel 1 goto ask

:run
"%SCRCPY%" --new-display --start-app=com.zhiliaoapp.musically
if not errorlevel 1 exit /b 0
echo Отдельное окно не открылось, показываю весь экран телефона.
"%SCRCPY%"
if errorlevel 1 pause
exit /b

:find
set "SCRCPY="
for /r "%LOCALAPPDATA%\Microsoft\WinGet\Packages" %%F in (scrcpy.exe) do if exist "%%F" (set "SCRCPY=%%F" & set "DIR=%%~dpF")
if defined SCRCPY exit /b
for /r "%ProgramFiles%\WinGet\Packages" %%F in (scrcpy.exe) do if exist "%%F" (set "SCRCPY=%%F" & set "DIR=%%~dpF")
exit /b

:nowinget
echo Не найден winget. Установите "Установщик приложений" из Microsoft Store.
pause
exit /b 1

:noscrcpy
echo Не удалось установить scrcpy. Пришлите текст из этого окна.
pause
exit /b 1
