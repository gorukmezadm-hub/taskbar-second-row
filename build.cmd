@echo off
rem Builds SecondRow.exe with the C# compiler that ships with Windows. No SDK needed.
setlocal
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%FW%\csc.exe" -nologo -target:winexe -optimize+ -out:"%~dp0SecondRow.exe" ^
 -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Core.dll -r:System.IO.Compression.dll ^
 -r:"%FW%\WPF\UIAutomationClient.dll" -r:"%FW%\WPF\UIAutomationTypes.dll" -r:"%FW%\WPF\WindowsBase.dll" ^
 "%~dp0SecondRow.cs"
if errorlevel 1 (echo Build failed.& exit /b 1)
echo Built SecondRow.exe