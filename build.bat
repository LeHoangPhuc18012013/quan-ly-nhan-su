@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (echo Khong tim thay .NET Framework 4 & goto fail)
if not exist index.html (echo Thieu file index.html & goto fail)

set "APP="
set "SETUP="
for /f "delims=" %%f in ('findstr /m /c:"class LocalServer" *.cs') do set "APP=%%f"
for /f "delims=" %%f in ('findstr /m /c:"class SetupWizard" *.cs') do set "SETUP=%%f"
if not defined APP (echo Thieu file .cs cua ung dung - co class LocalServer & goto fail)
if not defined SETUP (echo Thieu file .cs cua bo cai - co class SetupWizard & goto fail)

if not exist out mkdir out
set OPT=/nologo /codepage:65001 /target:winexe /win32icon:app.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll

"%CSC%" %OPT% /out:out\GoCaiDat.exe GoCaiDat.cs || goto fail
"%CSC%" %OPT% /r:System.Web.Extensions.dll /resource:index.html,index.html /out:out\QuanLyNhanSu.exe "%APP%" || goto fail
"%CSC%" %OPT% /resource:out\QuanLyNhanSu.exe,QuanLyNhanSu.exe /resource:out\GoCaiDat.exe,GoCaiDat.exe /resource:app.ico,app.ico /out:CaiDat_QuanLyNhanSu.exe "%SETUP%" || goto fail

echo.
echo XONG: da tao CaiDat_QuanLyNhanSu.exe
pause
exit /b 0

:fail
echo.
echo BUILD THAT BAI - xem thong bao o tren.
pause
exit /b 1
