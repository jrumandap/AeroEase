@echo off
setlocal
set ROOT=%~dp0
set CL_EXE=C:\Program Files\Microsoft Visual Studio\18\Community\VC\Tools\MSVC\14.52.37025\bin\Hostx64\x64\cl.exe
set LIB1=C:\Program Files\Microsoft Visual Studio\18\Community\VC\Tools\MSVC\14.52.37025\lib\onecore\x64
set LIB2=C:\Program Files\Microsoft Visual Studio\18\Community\SDK\ScopeCppSDK\vc15\SDK\lib
set LIB3=C:\Program Files\Microsoft Visual Studio\18\Community\SDK\ScopeCppSDK\vc15\VC\lib
if not exist "%ROOT%bin\Debug" mkdir "%ROOT%bin\Debug"
if not exist "%ROOT%obj\Debug" mkdir "%ROOT%obj\Debug"
pushd "%ROOT%src"
"%CL_EXE%" /nologo /clr /EHa /O2 /utf-8 /Fo"%ROOT%obj\Debug\\" /Fe:"%ROOT%bin\Debug\AeroEase.exe" Program.cpp Database.cpp Reports.cpp LoginForm.cpp RegisterForm.cpp MainForm.cpp /link /LIBPATH:"%LIB1%" /LIBPATH:"%LIB2%" /LIBPATH:"%LIB3%" /SUBSYSTEM:WINDOWS /ENTRY:main /MANIFEST:NO
set ERR=%ERRORLEVEL%
popd
if not "%ERR%"=="0" exit /b %ERR%
if not exist "%ROOT%bin\Debug\image" mkdir "%ROOT%bin\Debug\image"
xcopy /Y /Q "%ROOT%image\*" "%ROOT%bin\Debug\image\" >nul
copy /Y "%ROOT%app.manifest" "%ROOT%bin\Debug\AeroEase.exe.manifest" >nul
echo Built bin\Debug\AeroEase.exe
exit /b 0
