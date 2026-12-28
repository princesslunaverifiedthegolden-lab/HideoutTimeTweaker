@echo off
setlocal
cd /d "%~dp0"
dotnet build Client\HideoutTimeTweaker.Client.csproj -c Release || goto :fail
dotnet build Server\HideoutTimeTweaker.Server.csproj -c Release || goto :fail

if exist dist rmdir /s /q dist
mkdir dist\BepInEx\plugins\HideoutTimeTweaker || goto :fail
mkdir dist\SPT_Runtime\user\mods\HideoutTimeTweaker || goto :fail
copy /y Client\bin\Release\HideoutTimeTweaker.Client.dll dist\BepInEx\plugins\HideoutTimeTweaker\ >nul || goto :fail
copy /y Server\bin\Release\HideoutTimeTweaker.Server.dll dist\SPT_Runtime\user\mods\HideoutTimeTweaker\ >nul || goto :fail

powershell -NoProfile -Command "Compress-Archive -Force -Path 'dist\BepInEx','dist\SPT_Runtime' -DestinationPath 'HideoutTimeTweaker-1.1.0_SPT5.zip'" || goto :fail
echo.
echo Done: HideoutTimeTweaker-1.1.0_SPT5.zip
echo Extract it into your SPT folder.
pause
exit /b 0

:fail
echo.
echo Build failed. Copy the errors above and send them.
pause
exit /b 1
