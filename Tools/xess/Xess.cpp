// Intel's XeSS super resolution (the game is drawn small; the full picture is rebuilt from several frames by a trained network on the graphics chip's matrix units) for Unity's Direct3D 12.
// Build: Tools/xess/build.bat -> Assets/Plugins/x86_64/XessBridge.dll. Needs Intel's libxess.dll beside it (Tools/xess/get.sh). Used by Assets/FreeRoam/Game/Xess.cs.
#include <windows.h>
#include <d3d12.h>
#include <dxgi.h>
#include <atomic>
#include <mutex>
#include <string>
#include <vector>
#include "IUnityInterface.h"
#include "IUnityGraphics.h"
#include "IUnityGraphicsD3D12.h"
#include "IUnityRenderingExtensions.h"
#define XESS_TYPES_ONLY
#include "xess/xess.h"
#undef XESS_TYPES_ONLY
// the two structures of xess_d3d12.h (its functions are taken from the library while the game runs, so that a missing file only means: no XeSS)
#pragma pack(push, 8)
struct ExecuteParams { ID3D12Resource *color, *velocity, *depth, *exposure, *mask, *output; float jx, jy, exposureScale; uint32_t reset, w, h; xess_2d_t b0, b1, b2, b3, reserved, bo; ID3D12DescriptorHeap* heap; uint32_t heapOffset; };
struct InitParams { xess_2d_t out; xess_quality_settings_t quality; uint32_t flags, node, visible; ID3D12Heap* tb; uint64_t tbo; ID3D12Heap* tt; uint64_t tto; ID3D12PipelineLibrary* lib; };
#pragma pack(pop)

static IUnityInterfaces* unity; static IUnityGraphicsD3D12v8* gfx; static HMODULE dll; static bool tried;
static xess_result_t (*Create)(ID3D12Device*, xess_context_handle_t*); static xess_result_t (*Init)(xess_context_handle_t, const InitParams*); static xess_result_t (*Execute)(xess_context_handle_t, ID3D12GraphicsCommandList*, const ExecuteParams*);
static xess_result_t (*Destroy)(xess_context_handle_t); static xess_result_t (*Velocity)(xess_context_handle_t, float, float); static xess_result_t (*Log)(xess_context_handle_t, xess_logging_level_t, xess_app_log_callback_t); static xess_result_t (*Version)(xess_version_t*);
static xess_context_handle_t ctx; static int outW, outH, quality; static std::atomic<int> state{ 0 }, done{ 0 };   // state: 0 not used yet, 1 works, below zero: XeSS' own error number, 100: no library
struct Old { xess_context_handle_t c; UINT64 at; }; static std::vector<Old> olds;   // contexts the card may still be working with
static std::mutex guard; static std::string message;
static void Say(const char* m, xess_logging_level_t) { std::lock_guard<std::mutex> l(guard); message = m; }

static bool Load()
{
    if (dll) return true; if (tried) return false; tried = true;
    HMODULE me = nullptr; GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, (LPCWSTR)&Say, &me); wchar_t p[1024]; DWORD n = GetModuleFileNameW(me, p, 1024); while (n && p[n - 1] != L'\\') n--; std::wstring f(p, n);
    dll = LoadLibraryExW((f + L"libxess.dll").c_str(), nullptr, LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR | LOAD_LIBRARY_SEARCH_DEFAULT_DIRS); if (!dll) return false;
    *(FARPROC*)&Create = GetProcAddress(dll, "xessD3D12CreateContext"); *(FARPROC*)&Init = GetProcAddress(dll, "xessD3D12Init"); *(FARPROC*)&Execute = GetProcAddress(dll, "xessD3D12Execute"); *(FARPROC*)&Destroy = GetProcAddress(dll, "xessDestroyContext");
    *(FARPROC*)&Velocity = GetProcAddress(dll, "xessSetVelocityScale"); *(FARPROC*)&Log = GetProcAddress(dll, "xessSetLoggingCallback"); *(FARPROC*)&Version = GetProcAddress(dll, "xessGetVersion");
    if (Create && Init && Execute && Destroy && Velocity) return true; FreeLibrary(dll); dll = nullptr; return false;
}

struct Args { int w, h, outW, outH, quality, flags; float jx, jy, exposure, mx, my; int reset; };
static ID3D12Resource* tex[4];   // colour, distance, motion, finished picture

static void UNITY_INTERFACE_API OnTexture(int, void* data)
{
    auto p = (UnityRenderingExtCustomBlitParams*)data; if (gfx && p && p->command < 4) tex[p->command] = gfx->TextureFromNativeTexture(p->source);
}
static void UNITY_INTERFACE_API OnRun(int, void* data)
{
    auto a = (Args*)data; if (!gfx || !a || state < 0 || !tex[0] || !tex[1] || !tex[2] || !tex[3]) return;
    UnityGraphicsD3D12RecordingState st = {}; if (!gfx->CommandRecordingState(&st) || !st.commandList) return;
    UINT64 finished = gfx->GetFrameFence()->GetCompletedValue(); for (size_t i = 0; i < olds.size();) if (olds[i].at <= finished) { Destroy(olds[i].c); olds.erase(olds.begin() + i); } else i++;
    if (!ctx || outW != a->outW || outH != a->outH || quality != a->quality)
    {
        if (ctx) olds.push_back({ ctx, gfx->GetNextFrameFenceValue() + 1 }); ctx = nullptr; xess_context_handle_t c = nullptr;
        xess_result_t r = Create(gfx->GetDevice(), &c); if (r < 0) { state = r; return; } if (Log) Log(c, XESS_LOGGING_LEVEL_WARNING, Say);
        InitParams ip = {}; ip.out = { (uint32_t)a->outW, (uint32_t)a->outH }; ip.quality = (xess_quality_settings_t)a->quality; ip.flags = (uint32_t)a->flags; r = Init(c, &ip); if (r < 0) { Destroy(c); state = r; return; }
        ctx = c; outW = a->outW; outH = a->outH; quality = a->quality; a->reset = 1;
    }
    for (int i = 0; i < 3; i++) gfx->RequestResourceState(tex[i], D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE); gfx->RequestResourceState(tex[3], D3D12_RESOURCE_STATE_UNORDERED_ACCESS);
    Velocity(ctx, a->mx, a->my);
    ExecuteParams e = {}; e.color = tex[0]; e.depth = tex[1]; e.velocity = tex[2]; e.output = tex[3]; e.jx = a->jx; e.jy = a->jy; e.exposureScale = a->exposure; e.reset = a->reset; e.w = a->w; e.h = a->h;
    xess_result_t r = Execute(ctx, st.commandList, &e); if (r < 0) { state = r; return; } gfx->NotifyResourceState(tex[3], D3D12_RESOURCE_STATE_UNORDERED_ACCESS, true); state = 1; done++;
}

static void Drop() { if (ctx) Destroy(ctx); ctx = nullptr; for (auto& o : olds) Destroy(o.c); olds.clear(); outW = outH = 0; state = 0; }
static void UNITY_INTERFACE_API OnDevice(UnityGfxDeviceEventType e)
{
    if (e == kUnityGfxDeviceEventInitialize && unity->Get<IUnityGraphics>()->GetRenderer() == kUnityGfxRendererD3D12)
    {
        gfx = unity->Get<IUnityGraphicsD3D12v8>(); if (!gfx) return; UnityD3D12PluginEventConfig c = {}; c.graphicsQueueAccess = kUnityD3D12GraphicsQueueAccess_DontCare; c.flags = kUnityD3D12EventConfigFlag_ModifiesCommandBuffersState; c.ensureActiveRenderTextureIsBound = false; gfx->ConfigureEvent(7401, &c);
    }
    else if (e == kUnityGfxDeviceEventShutdown) { Drop(); gfx = nullptr; }
}
extern "C"
{
    void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginLoad(IUnityInterfaces* i) { unity = i; i->Get<IUnityGraphics>()->RegisterDeviceEventCallback(OnDevice); OnDevice(kUnityGfxDeviceEventInitialize); }
    void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginUnload() { if (unity) unity->Get<IUnityGraphics>()->UnregisterDeviceEventCallback(OnDevice); }
    UNITY_INTERFACE_EXPORT int UNITY_INTERFACE_API Xess_Ready() { if (!gfx) return 0; return Load() ? 1 : 0; }   // is the library there, on a graphics interface it works with?
    UNITY_INTERFACE_EXPORT UnityRenderingEventAndData UNITY_INTERFACE_API Xess_Texture() { return OnTexture; }
    UNITY_INTERFACE_EXPORT UnityRenderingEventAndData UNITY_INTERFACE_API Xess_Run() { return OnRun; }
    UNITY_INTERFACE_EXPORT int UNITY_INTERFACE_API Xess_State() { return state; }
    UNITY_INTERFACE_EXPORT int UNITY_INTERFACE_API Xess_Done() { return done; }
    UNITY_INTERFACE_EXPORT int UNITY_INTERFACE_API Xess_Version() { xess_version_t v = {}; if (dll && Version) Version(&v); return v.major * 10000 + v.minor * 100 + v.patch; }
    UNITY_INTERFACE_EXPORT int UNITY_INTERFACE_API Xess_Message(char* to, int max) { std::lock_guard<std::mutex> l(guard); int n = (int)message.size(); if (n > max - 1) n = max - 1; memcpy(to, message.data(), n); to[n] = 0; return n; }
}
