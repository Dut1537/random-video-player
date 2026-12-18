@echo off
chcp 65001 >nul
cd /d "D:\WorkBuddy\2026-12-18-11-40-57\Screenbox"
title Random Video Player - Push to GitHub
echo.
echo ============================================================
echo   Random Video Player - One-click Push to GitHub
echo ============================================================
echo.
echo Before running, create a PUBLIC repo on https://github.com/new
echo   Name: random-video-player
echo   Do NOT check README / .gitignore / license
echo.
set /p REPO=Paste your repo URL (https://github.com/USER/random-video-player.git):
if "%REPO%"=="" goto empty
echo.
echo [1/3] Setting remote...
git remote remove origin 2>nul
git remote add origin %REPO%
echo [2/3] Renaming branch to main...
git branch -M main
echo [3/3] Pushing (browser login popup may appear)...
git push -u origin main
echo.
if errorlevel 1 goto fail
echo ============================================================
echo   PUSH OK! Next steps:
echo   1. Open your repo -^> Actions tab
echo   2. Select "Build unsigned app package" -^> Run workflow
echo   3. Download the .msixbundle from Artifacts
echo ============================================================
goto end
:empty
echo ERROR: No URL entered. Nothing was done.
goto end
:fail
echo PUSH FAILED. If asked to log in, sign in via the browser popup,
echo or use a Personal Access Token as the password.
:end
echo.
pause
