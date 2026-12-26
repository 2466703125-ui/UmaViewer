@echo off
setlocal
cd /d "%~dp0..\..\CourseViewer-Integrated-Kawasaki" || exit /b 1
"UmaViewer.exe" -course 10103 -force-d3d11 -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "%~dp0..\..\CourseViewer-Integrated-Kawasaki\preview.log" %*
