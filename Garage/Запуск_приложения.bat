@echo off
chcp 65001 >nul
title ПС «Автомобильный гараж» (Вариант 41) — Сборка и запуск
cd /d "%~dp0"

set CSC="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist %CSC% set CSC="C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"

echo Сборка настольного приложения Garage.App.exe...
%CSC% /nologo /target:winexe /out:"%~dp0Garage.App.exe" /utf8output ^
    "%~dp0Garage.Data\Entities.cs" ^
    "%~dp0Garage.Data\GarageDbContext.cs" ^
    "%~dp0Garage.Logic\Core.cs" ^
    "%~dp0Garage.Logic\Calculator.cs" ^
    "%~dp0Garage.Logic\Services.cs" ^
    "%~dp0Garage.App\Program.cs" ^
    "%~dp0Garage.App\LoginForm.cs" ^
    "%~dp0Garage.App\MainForm.cs"

if errorlevel 1 (
    echo.
    echo Ошибка компиляции! Проверьте сообщения выше.
    pause
    exit /b 1
)

echo Запуск ПС «Автомобильный гараж»...
start "" "%~dp0Garage.App.exe"
