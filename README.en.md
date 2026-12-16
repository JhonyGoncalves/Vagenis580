# Vagenis580

[Português](README.md) · **English**

**Dedicated AMD Radeon RX 580 8 GB (Polaris) continuation built on [larpcity/larp](https://github.com/larpcity/larp).**

> **Current version:** **`v1.1.0`** (stable release tailored for AMD Radeon RX 580 8 GB, `Vagenis580` branch).
> **No game files are included.** You must supply your own legitimate Xbox Series copy (build `1.0.2.1`).

---

## Best Tested Configuration Guide (RX 580 8 GB)

Validated live on **AMD Radeon RX 580 2048SP 8 GB** (12+ continuous minutes, **0 `vkd3d.log` errors**, **0 crashes**, **`6.78 / 7.40 GB` VRAM** with `~624 MB` headroom, **`0.8–1.4 ms`** jitter, and **`14.3–17.0 FPS`** even with profiler overhead — ~15–19+ FPS without profiler):

| Setting | Recommended Value | Where | Why |
|---|---|---|---|
| **Console / Profile** | `series-s` | Launcher (`Options`) | Lower VRAM pressure on 8 GB cards. |
| **Resolution** | `1280x720` | Launcher / `settings.ini` | Best sharpness/FPS balance on Polaris. |
| **Upscaler / Mode** | `fsr` · `performance` *(or `ultra performance` in F10)* | `F10 → Picture` | `ultra performance` cuts ~40% pixel shader load while keeping 720p output. |
| **Frame Generation** | `off` *(or optional `fsr` in Launcher)* | Launcher (`Options`) | Stable `0.8 ms` jitter base pairs cleanly with FSR 3.1.6 FG. |
| **Textures / Cap** | `2 levels down` · `2048 px` | `F10` / Launcher | Prevents 8 GB VRAM overflow into shared system RAM. |
| **Stream Budget** | `2560` MB | Launcher (`Options`) | Keeps safe VRAM headroom. |
| **Mesh Bank** | `128` MB (`256 MB` total) | Launcher (`Options`) | Eliminates 1–2 s WDDM eviction stutters. |
| **RT Local Shadows** | `medium` | `F10` / `settings.ini` | **Required:** eliminates the moving orange streetlight square around the character (zero RT cost in `no-rt`). |
| **Compute Cap** | `50` ms | Launcher (`Options`) | Prevents 4–11 s shader compilation freezes. |
| **Vehicle LOD / Damage** | `vehicle_lod_bias = -1` · `damage_models_enabled = off` | `settings.ini` (v1.1.0 default) | Cuts the heaviest draw call (`MSR_VS_TransformSkinD`). |

10. **Phase J (`v1.1.0`) — Deferred `heapfeed` Coalescing, 128-bit Mesh Stores, `fat LTO` & Clean Visuals:**
    - **Deferred `heapfeed` copy coalescing (`heapfeed.rs`, `LARP_HEAP_COALESCE_GAP=4096`):** cut per-frame `CopyBufferRegion`s from `7,110–8,836` down to **`100–106` sequential blocks/frame** (`-98.8%` SDMA commands, never crossing `cards_own`), reducing CPU `preparing` to `6.5–7.0 ms` and halving jitter (`0.8–1.4 ms`).
    - **Vectorized 128-bit Emulated Mesh Stores (`lower.rs` + `mesh_pull.rs`):** hoisted `mac_group_base` in SGPR + 128-bit `rawBufferStore.i32` (`align=16`, `-75%` VMEM stores) and `align=16` attribute loads.
    - **Global barrier coalescing (`barriers.rs::Read::coalesce()`), Polaris-safe `LARP_RT_SKIP_DEAD=1` (`CSGenerateHairVB` skipped with no white screen), `fat LTO` (`Cargo.toml`), and `MeshBatch::last_args` (`draw.rs`).**
    - **Optimized `ambient.rs` + calibrated RX 580 preset:** `32×18` `gather_fast` (4x fewer barriers), `raise` with 6 precomputed golden-angle taps + hoisted `GetDimensions`, `clamp_spec` outdoor fast-path, `rt_local_shadows = medium`, clean foliage and smooth night sky.

---

## Part 1 — Engineering & Architecture (Technical Overview)

### Stack & Upstream Base
| Component | Base | `Vagenis580` Changes |
|10. **Phase J (`v1.1.0`) — Deferred `heapfeed` Coalescing, 128-bit Mesh Stores, `fat LTO` & Clean Visuals:**
    - **Deferred `heapfeed` copy coalescing (`heapfeed.rs`, `LARP_HEAP_COALESCE_GAP=4096`):** cut per-frame `CopyBufferRegion`s from `7,110–8,836` down to **`100–106` sequential blocks/frame** (`-98.8%` SDMA commands, never crossing `cards_own`), reducing CPU `preparing` to `6.5–7.0 ms` and halving jitter (`0.8–1.4 ms`).
    - **Vectorized 128-bit Emulated Mesh Stores (`lower.rs` + `mesh_pull.rs`):** hoisted `mac_group_base` in SGPR + 128-bit `rawBufferStore.i32` (`align=16`, `-75%` VMEM stores) and `align=16` attribute loads.
    - **Global barrier coalescing (`barriers.rs::Read::coalesce()`), Polaris-safe `LARP_RT_SKIP_DEAD=1` (`CSGenerateHairVB` skipped with no white screen), `fat LTO` (`Cargo.toml`), and `MeshBatch::last_args` (`draw.rs`).**
    - **Optimized `ambient.rs` + calibrated RX 580 preset:** `32×18` `gather_fast` (4x fewer barriers), `raise` with 6 precomputed golden-angle taps + hoisted `GetDimensions`, `clamp_spec` outdoor fast-path, `rt_local_shadows = medium`, clean foliage and smooth night sky.

---|10. **Phase J (`v1.1.0`) — Deferred `heapfeed` Coalescing, 128-bit Mesh Stores, `fat LTO` & Clean Visuals:**
    - **Deferred `heapfeed` copy coalescing (`heapfeed.rs`, `LARP_HEAP_COALESCE_GAP=4096`):** cut per-frame `CopyBufferRegion`s from `7,110–8,836` down to **`100–106` sequential blocks/frame** (`-98.8%` SDMA commands, never crossing `cards_own`), reducing CPU `preparing` to `6.5–7.0 ms` and halving jitter (`0.8–1.4 ms`).
    - **Vectorized 128-bit Emulated Mesh Stores (`lower.rs` + `mesh_pull.rs`):** hoisted `mac_group_base` in SGPR + 128-bit `rawBufferStore.i32` (`align=16`, `-75%` VMEM stores) and `align=16` attribute loads.
    - **Global barrier coalescing (`barriers.rs::Read::coalesce()`), Polaris-safe `LARP_RT_SKIP_DEAD=1` (`CSGenerateHairVB` skipped with no white screen), `fat LTO` (`Cargo.toml`), and `MeshBatch::last_args` (`draw.rs`).**
    - **Optimized `ambient.rs` + calibrated RX 580 preset:** `32×18` `gather_fast` (4x fewer barriers), `raise` with 6 precomputed golden-angle taps + hoisted `GetDimensions`, `clamp_spec` outdoor fast-path, `rt_local_shadows = medium`, clean foliage and smooth night sky.

---|10. **Phase J (`v1.1.0`) — Deferred `heapfeed` Coalescing, 128-bit Mesh Stores, `fat LTO` & Clean Visuals:**
    - **Deferred `heapfeed` copy coalescing (`heapfeed.rs`, `LARP_HEAP_COALESCE_GAP=4096`):** cut per-frame `CopyBufferRegion`s from `7,110–8,836` down to **`100–106` sequential blocks/frame** (`-98.8%` SDMA commands, never crossing `cards_own`), reducing CPU `preparing` to `6.5–7.0 ms` and halving jitter (`0.8–1.4 ms`).
    - **Vectorized 128-bit Emulated Mesh Stores (`lower.rs` + `mesh_pull.rs`):** hoisted `mac_group_base` in SGPR + 128-bit `rawBufferStore.i32` (`align=16`, `-75%` VMEM stores) and `align=16` attribute loads.
    - **Global barrier coalescing (`barriers.rs::Read::coalesce()`), Polaris-safe `LARP_RT_SKIP_DEAD=1` (`CSGenerateHairVB` skipped with no white screen), `fat LTO` (`Cargo.toml`), and `MeshBatch::last_args` (`draw.rs`).**
    - **Optimized `ambient.rs` + calibrated RX 580 preset:** `32×18` `gather_fast` (4x fewer barriers), `raise` with 6 precomputed golden-angle taps + hoisted `GetDimensions`, `clamp_spec` outdoor fast-path, `rt_local_shadows = medium`, clean foliage and smooth night sky.

---|
| **Core (`Scenova-Larp.exe`)** | `larpcity/larp` · `release/amd-v1.3.1` (`87f901788e88`) | [codigo/larp-rx580.patch](codigo/larp-rx580.patch) — **Indexed Mesh-as-VS (`DrawIndexedInstanced` + PTVC)**, full Polaris `WaveSize(64)` (`wave32_on_64.hlsli`), Polaris direct L1 (`LARP_COHERENT_VIEWS` off on Wave64-only), non-RT `RayQuery` gating + `no-rt/`, native DXIL `Ubfe`/`Ibfe`, `LARP_MAX_TEX_DIM`, `DCC/HTILE` (`larp#5502`), cross-queue `sparse.rs` sync, `slotfree` (`#6652`) + `watch` (`#6653`), atomic `cardmem`, `HOLD_STUCK=180s`, `gather_fast` + `floor_gloss_fix`, 50 ms compute cap. |
| **D3D12 → Vulkan** | `vkd3d-proton` `v3.2` (`16ff748b`) | [codigo/vkd3d-proton-rx580.patch](codigo/vkd3d-proton-rx580.patch) — `VK_KHR_maintenance5/6` compat layer with dynamic batch allocation (>64 pipelines), re-hook recursion guard in `vkd3d_maintenance5_compat_install`, CBV→SSBO retry. |
| **Swapchain** | `DXVK 2.6.2` (`dxgi.dll`) | Unmodified. |
| **Launcher (`Vagenis580.exe`)** | C# / WPF (.NET 4.8) | [codigo/lancador/](codigo/lancador/) — redesigned Charcoal & Cinnabar flat UI (simple Home for newcomers, complete RX 580 controls in Options), updater pointed at `JhonyGoncalves/Vagenis580`. |

### Key Milestones (Phases A → I / `v1.0.0`)
1. **Phase A (`v1.0.0-pre.2`) — `v1.3.1` Rebase & <10 GB VRAM Stability:**
   - Rebased from `v1.2.4` (`1c9c236d`) onto `release/amd-v1.3.1` (`87f901788e88`), enabling **`LARP_RESIDENCY_ALIAS_POOL=1`** by default (mitigates <10 GB VRAM FPS collapse; verified `433 MB` shared alias pool on RX 580 2048SP).
   - Reduced default `LARP_MESH_BANK_MB` from `192` to **`128 MB` per bank** (`256 MB` total instead of `384 MB` → **-128 MB fixed VRAM**).
   - Set `VKD3D_DEBUG=err` and `DXVK_LOG_LEVEL=error`, eliminating **21–25 MB/session** (63,860+ lines) of Polaris alignment warning spam.
   - Added UI controls for `LARP_MESH_BARRIER=full` and `VKD3D_CONFIG=fault`.
2. **Phase B (`v1.0.0-pre.3`) — Graphical Fidelity, Lighting & Clean Wave64:**
   - Guarded **67 replacement compute shaders (`*.compute.hlsl`)** with `LARP_WAVE32_ANY_WAVE` + `wave32_on_64.hlsli` and added `set_host_min_wave(o1.WaveLaneCountMin)` in `lower.rs`/`shader.rs` → **`Required WaveSize range [32, 32]` reduced from 25 errors to 0** on RX 580 2048SP.
   - Hardened `crates/larp-gpu/src/ambient.rs`: `depth.GetDimensions(dw, dh)` UV scaling in `seen()` (fixes half-res reflection/CB resolve mismatch), full `NaN/Inf` scrubbing in `mean()`, `clear_air()`, and `raise()`, upper clamp (`0..16`) against white-screen exposure blowouts, and `LARP_AMBIENT_HOLD=0.25`.
3. **Phase C (`v1.0.0-pre.4`) — Anti-Freeze Compute Cap & Custom `Vagenis580` Launcher:**
   - Added **`LARP_COMPUTE_WAIT_MS=50`** in `crates/larp-gpu/src/pipeline/make.rs` to cap non-culling compute shader waits at 50 ms (eliminates 4–11 s freezes on Polaris while still waiting for `Cull`/`Visib`/`Occlusion`/`Skin`/`Indirect`/`Bake` shaders).
   - Redesigned the `Vagenis580` launcher with a flat Charcoal & Cinnabar design system, keeping first-time setup effortless while exposing every RX 580 tuning knob in Options.
4. **Phase D (`v1.0.0-pre.5`) — Non-RT `RayQuery` Shader Gating & VRAM Budget Calibration:**
   - **Fixed root cause of purple/magenta artifacts and white blowouts:** gated all 64 `RayQuery` replacement shaders on `!has_inline_rt()`, added compiled `no-rt/` shadow-ray variants in `apps/larp/build.rs`, and disabled translator `sites` RayQuery substitution (`vkd3d.log` → **0 errors**).
   - **Calibrated default `stream_budget = 2560` MB**.
5. **Phase E (`v1.0.0-pre.6`) — Wave64 Tile Fix, Native `Ubfe`/`Ibfe` & `LARP_MAX_TEX_DIM`:**
   - **Eliminated 16×16 lighting tiles:** completed `wave32_on_64.hlsli` with half-wave `WaveActiveCountBits`, `WavePrefixCountBits`, `WaveActiveAnyTrue`, `WaveActiveMax`, and `WaveActiveBitOr` (fixing `b8f3f7979d6bbc50` `CS_WriteRasterClassificationResults`) and restored native Wave64 on 4 volumetric/underwater shaders.
   - **Native DXIL `Ubfe`/`Ibfe`** in `crates/larp-shader/src/emit/lower.rs` (maps directly to Polaris GCN 4 `V_BFE` hardware instructions).
   - **Streamed texture dimension ceiling (`LARP_MAX_TEX_DIM`)** in `crates/larp-gpu/src/mips.rs` (default `2048` px on RX 580 8 GB, configurable `Original / 2048 px / 1024 px` in Options) + `LARP_AMBIENT_HOLD=0.65` for smoother shadow adaptation.
6. **Phase F (`v1.0.0-pre.7`) — Indoor Sky-Reflection & Specular Gloss Fix (`LARP_FLOOR_GLOSS_FIX`):**
   - Ported `@floor_gloss_fix` (`victory-rx580` `6f69333c` + `GetDimensions` UV scaling) into `crates/larp-gpu/src/ambient.rs` and `draw.rs`: switches depth sampling from Stencil `(0, 464)` to real Scene Depth `(0, 688)`, caches `DEFERRED_MATERIAL_INTERIOR` (Stencil bit 3 `0x08`) into a 160×90 buffer, and bounds sky-tinted indoor rough-specular GI and smooth opaque reflections.
7. **Phase G (`v1.0.0-pre.8`) — Smooth SSAO Shadows, Night Green-Speckle Fix & RX 580 FPS Package:**
   - **Full `floor_gloss_fix` activation:** kept `CS_TemporalResolve2_Opaque_FrameStatistics` active in `pipeline.rs` and accepted DXGI format `22` stencil in `draw.rs`, plus extended `is_garbage()` to scrub neon-green edge speckles on glossy surfaces at night.
   - **Cleaner, flicker-free crease AO (`ambient.rs`):** clamped max radius from `128 px` to `40 px`, default `0.55, 0.35`, 4×4 Bayer ordered dither, and `0.38` floor.
   - **Polaris FPS package:** `gather_fast` (`[numthreads(8, 8, 1)]` + `groupshared` LDS tiling + `rcp`/`rsqrt`, 100% Wave64 SIMD utilization) and targeted `uav_barrier_for` (`LARP_RT_SKIP_DEAD=0` kept after live RX 580 validation).
8. **Phase H (`v1.0.0-rc.1`) — Cross-Queue Stability, DCC/HTILE, Day/Night Balance & QoL Polish:**
   - **Eliminated `device removed` (`0x887A0005`) in long sessions:** cross-queue sparse tile-unmap sync (`tiles_behind_copies` + `geometry_tiles_sent` in `sparse.rs` / `host.rs`, from `MiniXS rc.8`/`vodka 0.7.0`/`JLVI 0.5.2`) + D3D12 guards in `list.rs` (`larp#6533`) + `RWBuffer<uint>` sun-shadow tile list (`larp#6313`) + `v_permlane` Wave64 classification (`larp#6294`).
   - **Polaris `DCC/HTILE` compression (`larp#5502`) & `Batch PHI Retries` (`larp#3426`):** preserves `LAYOUT_SHADER_RESOURCE` for hardware color/depth compression on the GDDR5 bus; batches all failing PHI retries in a single shader lowering pass.
   - **Day/Night balance & input/launcher polish:** `points[POINTS_READY]` in `gather_fast`, neon-red speckle scrub in `is_garbage()`, balanced `LARP_EXPOSURE=0.60` + `LARP_AMBIENT_FLOOR=0.09`, display-awake (`SetThreadExecutionState`), focus-loss `MOUSE_BUTTONS` reset (no stuck LMB/RMB on Alt+Tab), and optional **FSR 3.1.6 Frame Generation (2x)** toggle + 16 GB RAM pagefile advisory in Launcher Options.
9. **Phase I (`v1.0.0`) — Indexed Mesh-as-VS (PTVC), Polaris Direct L1 & Descriptor/VRAM Hardening:**
   - **Indexed Mesh-as-Vertex-Shader (`LARP_MESH_VS`, default ON):** full mesh emulation rewrite onto `DrawIndexedInstanced` + indexed `ExecuteIndirect` (`MESH_DRAW_BYTES = 20`) with `R32_UINT` indices (`(group << 10) | vertex_idx`, culled `(0,0,0)`): shrinks per-group scratch blocks from `14–35 KB` to `1.5 KB` (10x–23x less GDDR5 traffic), leverages the RX 580 hardware **Post-Transform Vertex Cache** (~6x fewer VS invocations per meshlet), syncs `SYNC_INDEX_INPUT | ACCESS_INDEX_BUFFER`, invalidates `self.input_index` after mesh batches, and falls back seamlessly to `mesh_pull_vs` on any refused PSO (`vkd3d.log = 0 errors`).
   - **Polaris GCN 4 Direct L1 (`LARP_COHERENT_VIEWS`):** disables `globallycoherent` (`GLC=1`) by default on Wave64-only GPUs (`host_min_wave() >= 64`), avoiding unnecessary L1 vector cache bypasses only required on RDNA dual-CU WGPs.
   - **Descriptor & VRAM Hardening (`larp#6652`, `#6653`, `larp-amd PR 727` & `4.7.3`):** holds freed buffer-view descriptors/strides alive until `slotfree` return, forwards `watch::write_told` ranges to `heapfeed`, makes `cardmem.rs` VRAM placement reservation atomic, adds `HOLD_STUCK = 180s` watchdog in `pipeline/make.rs`, and lowers default `LARP_MESH_BANK_MB` to **`96 MB` per bank** (`192 MB` total, **-192 MB vs. 1.2.0**).

10. **Phase J (`v1.1.0`) — Deferred `heapfeed` Coalescing, 128-bit Mesh Stores, `fat LTO` & Clean Visuals:**
    - **Deferred `heapfeed` copy coalescing (`heapfeed.rs`, `LARP_HEAP_COALESCE_GAP=4096`):** cut per-frame `CopyBufferRegion`s from `7,110–8,836` down to **`100–106` sequential blocks/frame** (`-98.8%` SDMA commands, never crossing `cards_own`), reducing CPU `preparing` to `6.5–7.0 ms` and halving jitter (`0.8–1.4 ms`).
    - **Vectorized 128-bit Emulated Mesh Stores (`lower.rs` + `mesh_pull.rs`):** hoisted `mac_group_base` in SGPR + 128-bit `rawBufferStore.i32` (`align=16`, `-75%` VMEM stores) and `align=16` attribute loads.
    - **Global barrier coalescing (`barriers.rs::Read::coalesce()`), Polaris-safe `LARP_RT_SKIP_DEAD=1` (`CSGenerateHairVB` skipped with no white screen), `fat LTO` (`Cargo.toml`), and `MeshBatch::last_args` (`draw.rs`).**
    - **Optimized `ambient.rs` + calibrated RX 580 preset:** `32×18` `gather_fast` (4x fewer barriers), `raise` with 6 precomputed golden-angle taps + hoisted `GetDimensions`, `clamp_spec` outdoor fast-path, `rt_local_shadows = medium`, clean foliage and smooth night sky.

---

## Part 2 — Plain-Language Guide (What Improved and Why?)

- **Less VRAM pressure and smoother sessions:** The RX 580 only has 8 GB of VRAM. Rebasing to `larp v1.3.1` brings the shared residency pool that prevents severe FPS drops on 8 GB cards, shrinking the mesh scratch buffer frees **128 MB** of VRAM right away, and silencing redundant driver warnings stops the launcher from writing 20+ MB of log spam to your drive every 10 minutes.
- **No more 4–11 second freezes when exploring:** AMD's Polaris driver takes several seconds to compile new compute shaders. `Vagenis580` now waits at most **50 ms** for non-critical compute shaders and lets them finish in the background, while still waiting for visibility/culling shaders so trees and buildings don't pop out.
- **Cleaner lighting and no more rejected RayQuery shaders:** Because the RX 580 has no hardware Ray Tracing, 64 replacement shaders using `RayQuery` were being rejected by `vkd3d-proton`, leaving lighting and reflection buffers uninitialized (causing magenta patches, blocky ground squares, and white-screen exposure blowouts). `v1.0.0-pre.5` gates those replacements on non-RT GPUs and ships clean `no-rt/` shadow-ray builds, alongside the `ambient.rs` `NaN/Inf` fixes, `WaveSize(64)` guards, and a tuned `2560 MB` default `stream_budget` to stop VRAM from spilling into system RAM.
- **Long sessions without GPU hangs (`device removed`) and better memory bandwidth:** `v1.0.0-rc.1` synchronizes copy and direct queues before unmapping sparse tiles (eliminating `0x887A0005` crashes in long play), preserves hardware **DCC/HTILE** compression on the RX 580's GDDR5 bus, balances daytime sky and nighttime contrast, keeps the display awake, prevents stuck mouse buttons on Alt+Tab, and adds an optional **FSR 3.1.6 Frame Generation (2x)** toggle in Options.
- **Indexed Mesh Shader Rewrite (`v1.0.0`) & Polaris-native tuning:** Instead of writing full vertex attributes to VRAM in compute and reading them back per triangle corner, `v1.0.0` writes compact `R32_UINT` indices and runs vertices directly through the RX 580 hardware Vertex Shader + Post-Transform Vertex Cache — slashing GDDR5 traffic, freeing another **64 MB VRAM** (`96 MB` banks), disabling RDNA-only L1 bypasses on Polaris, and protecting in-flight buffer views (`larp#6652`).
- **Easy for newcomers, full control for tinkerers:** Pick your game folder and click **Play** on the clean Home screen — or open **Options** to tune `stream_budget`, mesh bank size (`96`/`128`/`192 MB`), full UAV barriers, the 50 ms compute cap, and GPU fault diagnostics.

## Licenses & Credits
Built on [larpcity/larp](https://github.com/larpcity/larp) (`GPL-3.0-or-later`), [mateuspserra/LMScenova-Larp](https://github.com/mateuspserra/LMScenova-Larp) (`GPL-3.0-or-later`), [vkd3d-proton](https://github.com/HansKristian-Work/vkd3d-proton) (`LGPL-2.1-or-later`), and [DXVK](https://github.com/doitsujin/dxvk) (`zlib`). Build steps in [codigo/FONTE.txt](codigo/FONTE.txt).
