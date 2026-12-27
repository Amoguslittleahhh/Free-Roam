@echo off
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d "%~dp0"
if not exist ..\..\_work\xess mkdir ..\..\_work\xess
cl /nologo /O2 /EHsc /LD /MT /I "C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Data\PluginAPI" /I ..\..\_downloads\xess\sdk\inc Xess.cpp /Fo..\..\_work\xess\ /Fe..\..\_work\xess\XessBridge.dll /link d3d12.lib dxguid.lib user32.lib
copy /y ..\..\_work\xess\XessBridge.dll ..\..\Assets\Plugins\x86_64\XessBridge.dll
