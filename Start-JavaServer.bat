@echo off
setlocal EnableExtensions DisableDelayedExpansion
if not "%~3"=="" (
    echo Usage: %~nx0 [bind-address] [port]
    exit /b 2
)

pushd "%~dp0" || exit /b 1
set "ARENA_JAVA=java.exe"
if defined JAVA_HOME if exist "%JAVA_HOME%\bin\java.exe" set "ARENA_JAVA=%JAVA_HOME%\bin\java.exe"
set "ARENA_HOST=%~1"
if not defined ARENA_HOST set "ARENA_HOST=127.0.0.1"
set "ARENA_PORT=%~2"
if not defined ARENA_PORT set "ARENA_PORT=7777"

"%ARENA_JAVA%" "JavaServer\ArenaServer.java" --console "%ARENA_HOST%" "%ARENA_PORT%"
set "ARENA_EXIT=%ERRORLEVEL%"
popd
if not "%ARENA_EXIT%"=="0" (
    echo Failed to run the Java server. Check the message above and make sure JDK 21 or later is available.
    pause
)
exit /b %ARENA_EXIT%
