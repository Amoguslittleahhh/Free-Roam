// How long the graphics card worked on each frame, by its own clock (Direct3D 12 timestamps). Unity's FrameTimingManager gives 0.3 ms on Intel cards.
// Build: Tools/gpu_clock/build.bat  -> Assets/Plugins/x86_64/GpuClock.dll. Used by Assets/FreeRoam/Game/Pace.cs.
#include <windows.h>
#include <d3d12.h>
#include <dxgi.h>
#include <atomic>
#include "IUnityInterface.h"
#include "IUnityGraphics.h"
#include "IUnityGraphicsD3D12.h"

static IUnityInterfaces* unity; static IUnityGraphicsD3D12v7* gfx;
static const int N = 16, M = 16;   // frames in flight, moments per frame (0 = first, 1 = last, the others where asked for)
static std::atomic<float> part[M]; static unsigned used[N];
static ID3D12QueryHeap* heap; static ID3D12Resource* back; static UINT64 freq, fenceAt[N]; static UINT64* data; static bool failed, open_;
static UINT64 frame, readTo; static std::atomic<float> ms{ -1.f }; static std::atomic<int> count{ 0 }; static std::atomic<float> gap{ 0.f }; static UINT64 lastEnd;

static bool Make()
{
    if (heap) return true; if (failed || !gfx) return false; failed = true;
    ID3D12Device* d = gfx->GetDevice(); ID3D12CommandQueue* q = gfx->GetCommandQueue(); if (!d || !q || FAILED(q->GetTimestampFrequency(&freq)) || !freq) return false;
    D3D12_QUERY_HEAP_DESC h = { D3D12_QUERY_HEAP_TYPE_TIMESTAMP, N * M, 0 }; if (FAILED(d->CreateQueryHeap(&h, __uuidof(ID3D12QueryHeap), (void**)&heap))) { heap = nullptr; return false; }
    D3D12_HEAP_PROPERTIES p = {}; p.Type = D3D12_HEAP_TYPE_READBACK;
    D3D12_RESOURCE_DESC r = {}; r.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER; r.Width = N * M * 8; r.Height = 1; r.DepthOrArraySize = 1; r.MipLevels = 1; r.SampleDesc.Count = 1; r.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
    if (FAILED(d->CreateCommittedResource(&p, D3D12_HEAP_FLAG_NONE, &r, D3D12_RESOURCE_STATE_COPY_DEST, nullptr, __uuidof(ID3D12Resource), (void**)&back)) || FAILED(back->Map(0, nullptr, (void**)&data))) { heap->Release(); heap = nullptr; return false; }
    failed = false; return true;
}

// the screen's own record, read where Unity allows it (on its drawing thread); one number, so that both halves always belong together
static std::atomic<UINT64> record{ 0 }; static std::atomic<int> recordState{ 0 };
static void ReadRecord()
{
    IDXGISwapChain* s = gfx ? gfx->GetSwapChain() : nullptr; if (!s) { recordState = -1; return; } DXGI_FRAME_STATISTICS t = {}; HRESULT r = s->GetFrameStatistics(&t); if (FAILED(r)) { recordState = (int)r; return; }
    record = (UINT64)t.PresentCount << 32 | t.PresentRefreshCount; recordState = 1;
}

static void UNITY_INTERFACE_API OnEvent(int id)
{
    if (id == 7301) ReadRecord();
    if (!Make()) return; UnityGraphicsD3D12RecordingState st = {}; if (!gfx->CommandRecordingState(&st) || !st.commandList) return;
    if (id == 7301 && !open_)
    {   // a frame begins; read what has come back meanwhile
        UINT64 done = gfx->GetFrameFence()->GetCompletedValue();
        while (readTo < frame && fenceAt[readTo % N] <= done)
        {
            UINT64* t = data + (readTo % N) * M; UINT64 a = t[0], b = t[1]; for (int k = 2; k < M; k++) part[k] = (used[readTo % N] >> k & 1) && t[k] >= a ? (float)((t[k] - a) * 1000.0 / freq) : -1.f; if (b > a) { ms = (float)((b - a) * 1000.0 / freq); if (lastEnd && a > lastEnd) gap = (float)((a - lastEnd) * 1000.0 / freq); else gap = 0.f; lastEnd = b; count++; } readTo++;
        }
        if (frame - readTo >= N - 1) return;
        st.commandList->EndQuery(heap, D3D12_QUERY_TYPE_TIMESTAMP, (UINT)(frame % N) * M); used[frame % N] = 3; open_ = true;
    }
    else if (id >= 7310 && id < 7310 + M - 2 && open_)
    {   // a moment within the frame
        UINT s = (UINT)(frame % N), k = id - 7310 + 2; if (used[s] >> k & 1) return; used[s] |= 1u << k; st.commandList->EndQuery(heap, D3D12_QUERY_TYPE_TIMESTAMP, s * M + k);
    }
    else if (id == 7302 && open_)
    {
        UINT s = (UINT)(frame % N); st.commandList->EndQuery(heap, D3D12_QUERY_TYPE_TIMESTAMP, s * M + 1); for (UINT k = 0; k < M; k++) if (used[s] >> k & 1) st.commandList->ResolveQueryData(heap, D3D12_QUERY_TYPE_TIMESTAMP, s * M + k, 1, back, (s * M + k) * 8);
        fenceAt[s] = gfx->GetNextFrameFenceValue(); frame++; open_ = false;
    }
}

static void Drop() { if (back) { back->Unmap(0, nullptr); back->Release(); back = nullptr; data = nullptr; } if (heap) { heap->Release(); heap = nullptr; } }
static void UNITY_INTERFACE_API OnDevice(UnityGfxDeviceEventType e)
{
    if (e == kUnityGfxDeviceEventInitialize && unity->Get<IUnityGraphics>()->GetRenderer() == kUnityGfxRendererD3D12)
    {
        gfx = unity->Get<IUnityGraphicsD3D12v7>(); if (!gfx) return;
        UnityD3D12PluginEventConfig c = {}; c.graphicsQueueAccess = kUnityD3D12GraphicsQueueAccess_DontCare; c.flags = 0; c.ensureActiveRenderTextureIsBound = false; gfx->ConfigureEvent(7301, &c); gfx->ConfigureEvent(7302, &c); for (int k = 0; k < M - 2; k++) gfx->ConfigureEvent(7310 + k, &c);
    }
    else if (e == kUnityGfxDeviceEventShutdown) { Drop(); gfx = nullptr; }
}

extern "C"
{
    void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginLoad(IUnityInterfaces* i) { unity = i; i->Get<IUnityGraphics>()->RegisterDeviceEventCallback(OnDevice); OnDevice(kUnityGfxDeviceEventInitialize); }
    void UNITY_INTERFACE_EXPORT UNITY_INTERFACE_API UnityPluginUnload() { if (unity) unity->Get<IUnityGraphics>()->UnregisterDeviceEventCallback(OnDevice); }
    UNITY_INTERFACE_EXPORT UnityRenderingEvent UNITY_INTERFACE_API GpuClock_Event() { return OnEvent; }
    UNITY_INTERFACE_EXPORT float UNITY_INTERFACE_API GpuClock_Ms() { return ms; }          // the last finished frame: from its first to its last command
    UNITY_INTERFACE_EXPORT float UNITY_INTERFACE_API GpuClock_Part(int k) { return k >= 0 && k < M - 2 ? (float)part[k + 2] : -1.f; }   // when moment k came, counted from the first command
    UNITY_INTERFACE_EXPORT float UNITY_INTERFACE_API GpuClock_Gap() { return gap; }        // how long the card had stood idle before it
    // the screen's own record: pictures shown so far and the refresh at which the last one appeared (0 = no record)
    UNITY_INTERFACE_EXPORT int UNITY_INTERFACE_API GpuClock_Shown(unsigned* pictures, unsigned* refresh)
    {
        UINT64 v = record; *pictures = (unsigned)(v >> 32); *refresh = (unsigned)v; return recordState;
    }
    UNITY_INTERFACE_EXPORT int UNITY_INTERFACE_API GpuClock_Count() { return count; }      // frames finished so far
}
