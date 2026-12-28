@echo off
setlocal
cd /d "%~dp0CourseViewer-Integrated-Chukyo" || exit /b 1
"UmaViewer.exe" -course 10007 -force-d3d12 -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "%~dp0CourseViewer-Integrated-Chukyo\preview.log" %*
