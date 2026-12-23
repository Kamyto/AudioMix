@echo off
rem Crea AudioMix.exe accanto a questo file. Serve .NET SDK 8 o successivo: https://dotnet.microsoft.com/download
cd /d "%~dp0"
dotnet build AudioMix\AudioMix.csproj -c Release -nologo || (pause & exit /b 1)
copy /y AudioMix\bin\Release\AudioMix.exe AudioMix.exe >nul
echo.
echo Fatto: "%~dp0AudioMix.exe"
pause
