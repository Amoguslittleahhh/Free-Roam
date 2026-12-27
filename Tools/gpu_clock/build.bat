@echo off
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d "%~dp0"
if not exist ..\..\_work\gpu_clock mkdir ..\..\_work\gpu_clock
cl /nologo /O2 /EHsc /LD /MT /I "C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Data\PluginAPI" GpuClock.cpp /Fo..\..\_work\gpu_clock\ /Fe..\..\_work\gpu_clock\GpuClock.dll /link d3d12.lib dxguid.lib
copy /y ..\..\_work\gpu_clock\GpuClock.dll ..\..\Assets\Plugins\x86_64\GpuClock.dll
