@echo off
chcp 65001 >nul
title Κοινή φάρμα
rem The farms live beside the folder of the game, so a new version never touches them.
echo Ο διακομιστής ακούει μόνο σε αυτόν τον υπολογιστή: 127.0.0.1:5280
echo Άφησε το παράθυρο ανοιχτό όσο παίζετε. Για να σταματήσει πάτα Ctrl+C.
"%~dp0Host\StorybookFarm.Server.exe" --gorge --Gorge:SavePath "%~dp0..\Farangi-farmes"
pause
