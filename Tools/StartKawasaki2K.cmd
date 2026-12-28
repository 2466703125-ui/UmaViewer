@echo off
setlocal
cd /d "%~dp0..\..\CourseViewer-Kawasaki-2K" || exit /b 1
"UmaViewer.exe" -course 10103 -force-d3d11 -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "%CD%\preview.log" %*
