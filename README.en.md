# Vagenis580

[Português](README.md) · **English**

**Dedicated AMD Radeon RX 580 8 GB (Polaris) continuation built on [larpcity/larp](https://github.com/larpcity/larp).**

> **Current version:** **`v2.0.0`** (AMD Radeon RX 580 8 GB, `Vagenis580` branch).
> **No game files are included.** You must supply your own legitimate Xbox Series copy (build `1.0.2.1`).

---

## What's new in 2.0

- **New launcher:** one compact window with the tabs Main, Graphics, OptiSIX, Mods and System, in Portuguese and English.
- **Five presets:** from the lightest to the best looking, in one click. A second click undoes it.
- **Start where you like:** six ready-made saves, from the end of the prologue to 100%, besides the start of the game, your own game and any save you import.
- **Mods:** install `.asi`, `.dll` or `.zip` from the launcher. ViceHook and Kerosene now load on this port, with Kerosene's menu on **F4**.
- **Optional OptiSIX:** switch the whole mod on or off, with 15 cuts to tick one by one.
- **More picture options:** DittoSR, FSR or no upscaler; 960x540 to 4K; no FPS limit (up to 240).
- **Picture fixes:** the yellow screen after the map, the broken map and minimap, blue specks on outlines at night and bad pixels in reflections.
- **Less waiting on the card:** memory copies have a queue of their own (about 4.5 ms less a frame) and go with the game's own submission.

The technical list is in [Phase K](#phase-k); the plain explanation is in [Part 2](#part-2--plain-language-guide-what-improved-and-why).

---

## Which preset to use

| Preset | Picture | OptiSIX | For | Measured FPS |
|---|---|---|---|---|
| **Lucid Dream** | 960x540, 33% scale, everything at the lowest, FSR 2x | On | A joke: how far the cuts can go | 13 to 20 (generated frames not counted) |
| **Performance** | 1280x720, 50% scale, near-empty streets | On | More FPS | Not measured yet |
| **Balanced** *(recommended)* | 1360x768, 58% scale, the full world | Off | Most people | 8 to 14 (with Kerosene on) |
| **Quality** | 1360x768, 77% scale, medium effects | Off | Picture first | Not measured yet |
| **Ultra quality** | 1920x1080 unscaled, high effects | Off | Screenshots | 4.5 to 6.6 |

Measured on an RX 580 2048SP 8 GB with 16 GB of RAM, in short sessions and different scenes: a reference, not a promise. With custom settings at 1280x720 and the OptiSIX cuts, three measured sessions gave 14.4, 15.3 and 15.8 FPS (`v1.1.0` gave 14.3, in another scene).

**Lowering the resolution helps little.** What weighs on the RX 580 is the number of objects drawn, which is why the light presets cut people, traffic and distance.

### Settings that suit every preset

| Setting | Recommended | Where | Why |
|---|---|---|---|
| **Console** | `series-s` | System | Uses less video memory. |
| **Streaming memory** | `2560` MB | System | Leaves headroom in 8 GB. |
| **Mesh bank** | `128` MB | System | Avoids 1–2 s stalls. |
| **Shader wait** | `50` ms | System | Avoids 4–11 s freezes. |
| **Memory copies** | `copy_queue = own` | System | Copies while the card draws. If the card stops, the launcher goes to `shared` by itself. |
| **Global illumination** | `medium` | Graphics | At `low`, flat surfaces flickered, with no measured FPS gain. |
| **Largest texture** | `2048 px` | Graphics | Keeps video memory from spilling into RAM. |
| **Windows with 16 GB of RAM** | System-managed page file | Windows | Running out of committed memory closes the game. Close what you can. |

### Known issues

- **The card can still stop (`device removed`, `0x887A0005`).** Several causes were fixed over the versions, but the problem is not gone. The launcher tells you and changes the copy queue. If it keeps happening, use `copy_queue = shared`; `codigo\Aumentar_TdrDelay_10s.bat` (optional, as administrator) gives the driver more time before Windows restarts it.
- **Flat surfaces may flicker** in some places. The cause has not been found yet.
- **The first start is slow:** the game compiles its shaders for your card.

---

## Part 1 — Engineering & Architecture (Technical Overview)

### Stack & Upstream Base
| Component | Base | `Vagenis580` Changes |
|---|---|---|
| **Core (`Scenova-Larp.exe`)** | `larpcity/larp` · `release/amd-v1.3.1` (`87f901788e88`) | [codigo/larp-rx580.patch](codigo/larp-rx580.patch) — **Indexed Mesh-as-VS (`DrawIndexedInstanced` + PTVC)**, full Polaris `WaveSize(64)` (`wave32_on_64.hlsli`), Polaris direct L1 (`LARP_COHERENT_VIEWS` off on Wave64-only), non-RT `RayQuery` gating + `no-rt/`, native DXIL `Ubfe`/`Ibfe`, `LARP_MAX_TEX_DIM`, `DCC/HTILE` (`larp#5502`), cross-queue `sparse.rs` sync, `slotfree` (`#6652`) + `watch` (`#6653`), atomic `cardmem`, `HOLD_STUCK=180s`, `gather_fast` + `floor_gloss_fix`, 50 ms compute cap. |
| **D3D12 → Vulkan** | `vkd3d-proton` `v3.2` (`16ff748b`) | [codigo/vkd3d-proton-rx580.patch](codigo/vkd3d-proton-rx580.patch) — `VK_KHR_maintenance5/6` compat layer with dynamic batch allocation (>64 pipelines), re-hook recursion guard in `vkd3d_maintenance5_compat_install`, CBV→SSBO retry. |
| **Swapchain** | `DXVK 2.6.2` (`dxgi.dll`) | Unmodified. |
| **Launcher (`Vagenis580.exe`)** | C# / WPF (.NET 4.8) | [codigo/lancador/](codigo/lancador/) — compact window with the tabs Main, Graphics, OptiSIX, Mods and System; save swapping with automatic copies (`Saves.cs`), `.asi`/`.dll`/`.zip` mods (`Mods.cs`), updater pointed at `JhonyGoncalves/Vagenis580`. |

### Key Milestones (Phases A → K)
Phases A to J read as they were written for each version; where 2.0 changed a default, it is noted.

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
   - **Fewer `device removed` (`0x887A0005`) stops in long sessions:** cross-queue sparse tile-unmap sync (`tiles_behind_copies` + `geometry_tiles_sent` in `sparse.rs` / `host.rs`, from `MiniXS rc.8`/`vodka 0.7.0`/`JLVI 0.5.2`) + D3D12 guards in `list.rs` (`larp#6533`) + `RWBuffer<uint>` sun-shadow tile list (`larp#6313`) + `v_permlane` Wave64 classification (`larp#6294`).
   - **Polaris `DCC/HTILE` compression (`larp#5502`) & `Batch PHI Retries` (`larp#3426`):** preserves `LAYOUT_SHADER_RESOURCE` for hardware color/depth compression on the GDDR5 bus; batches all failing PHI retries in a single shader lowering pass.
   - **Day/Night balance & input/launcher polish:** `points[POINTS_READY]` in `gather_fast`, neon-red speckle scrub in `is_garbage()`, balanced `LARP_EXPOSURE=0.60` + `LARP_AMBIENT_FLOOR=0.09`, display-awake (`SetThreadExecutionState`), focus-loss `MOUSE_BUTTONS` reset (no stuck LMB/RMB on Alt+Tab), and optional **FSR 3.1.6 Frame Generation (2x)** toggle + 16 GB RAM pagefile advisory in Launcher Options.
9. **Phase I (`v1.0.0`) — Indexed Mesh-as-VS (PTVC), Polaris Direct L1 & Descriptor/VRAM Hardening:**
   - **Indexed Mesh-as-Vertex-Shader (`LARP_MESH_VS`, optional: off by default since `v1.1.0`, `mesh_vs = on` turns it on):** full mesh emulation rewrite onto `DrawIndexedInstanced` + indexed `ExecuteIndirect` (`MESH_DRAW_BYTES = 20`) with `R32_UINT` indices (`(group << 10) | vertex_idx`, culled `(0,0,0)`): shrinks per-group scratch blocks from `14–35 KB` to `1.5 KB` (10x–23x less GDDR5 traffic), leverages the RX 580 hardware **Post-Transform Vertex Cache** (~6x fewer VS invocations per meshlet), syncs `SYNC_INDEX_INPUT | ACCESS_INDEX_BUFFER`, invalidates `self.input_index` after mesh batches, and falls back seamlessly to `mesh_pull_vs` on any refused PSO (`vkd3d.log = 0 errors`).
   - **Polaris GCN 4 Direct L1 (`LARP_COHERENT_VIEWS`):** disables `globallycoherent` (`GLC=1`) by default on Wave64-only GPUs (`host_min_wave() >= 64`), avoiding unnecessary L1 vector cache bypasses only required on RDNA dual-CU WGPs.
   - **Descriptor & VRAM Hardening (`larp#6652`, `#6653`, `larp-amd PR 727` & `4.7.3`):** holds freed buffer-view descriptors/strides alive until `slotfree` return, forwards `watch::write_told` ranges to `heapfeed`, makes `cardmem.rs` VRAM placement reservation atomic, adds `HOLD_STUCK = 180s` watchdog in `pipeline/make.rs`, and lowers default `LARP_MESH_BANK_MB` to **`96 MB` per bank** (`192 MB` total, **-192 MB vs. 1.2.0**).

10. **Phase J (`v1.1.0`) — Deferred `heapfeed` Coalescing, 128-bit Mesh Stores, `fat LTO` & Clean Visuals:**
    - **Deferred `heapfeed` copy coalescing (`heapfeed.rs`, `LARP_HEAP_COALESCE_GAP=4096`):** cut per-frame `CopyBufferRegion`s from `7,110–8,836` down to **`100–106` sequential blocks/frame** (`-98.8%` SDMA commands, never crossing `cards_own`), reducing CPU `preparing` to `6.5–7.0 ms` and halving jitter (`0.8–1.4 ms`).
    - **Vectorized 128-bit Emulated Mesh Stores (`lower.rs` + `mesh_pull.rs`):** hoisted `mac_group_base` in SGPR + 128-bit `rawBufferStore.i32` (`align=16`, `-75%` VMEM stores) and `align=16` attribute loads.
    - **Global barrier coalescing (`barriers.rs::Read::coalesce()`), Polaris-safe `LARP_RT_SKIP_DEAD=1` (`CSGenerateHairVB` skipped with no white screen), `fat LTO` (`Cargo.toml`), and `MeshBatch::last_args` (`draw.rs`).**
    - **Optimized `ambient.rs` + calibrated RX 580 preset:** `32×18` `gather_fast` (4x fewer barriers), `raise` with 6 precomputed golden-angle taps + hoisted `GetDimensions`, `clamp_spec` outdoor fast-path, `rt_local_shadows = medium`, clean foliage and smooth night sky.

<a id="phase-k"></a>
11. **Phase K (`v2.0.0`) — New Launcher, Presets, Saves, Mods & Picture Fixes:**
    - **Map and minimap (`mesh_pull.rs`):** 16 of the 6,594 mesh programs read two outputs swapped (the map's water and ground, pedestrians, plants and mirrors). The numbering of the outputs is fixed.
    - **Yellow screen after the map:** the final pass read the light-glare target, which was no longer drawn; it is written again.
    - **Colour clean-up (`ambient.rs`):** invalid pixels from the reflection filter take the mean of their neighbours, and lone pure blue on outlines at night is removed without touching real blue lights.
    - **Copy queue of its own (`copy_queue = own`):** copies leave the middle of the drawing (wait between lists from 12.3 to about 7 ms in full frames), going back to `shared` by itself if the card stops. Texture copies go in the game's own submission (`LARP_COALESCE_LAYER_LISTS`, an idea from Larp-Navi).
    - **The sun's shadow on AMD:** the game's original program runs, and `CS_MinMaxGenerateMipMaps` has a rule against its flicker.
    - **Memory:** copies pushed to RAM return to the card when there is room (`memrecover.rs`), and the allocator gives memory back to Windows sooner.
    - **Frame pacing (`framepace.rs`):** optional adaptive spacing between frames.
    - **Mods (`mods.rs`, `Mods.cs`):** Windows' Direct3D 11 broke beside DXVK's `dxgi.dll` and brought ViceHook down; it now gets a clean refusal and draws in software. ViceHook's `xinput1_4.dll`, which loaded the wrong `d3d12.dll`, is set aside.
    - **OptiSIX (`optisix.rs`):** the engine places of [OptiJuegos/OptiSIX](https://github.com/OptiJuegos/OptiSIX), with a main switch and 15 separate cuts.
    - **DittoSR 0.7.1** as an upscaler choice beside FSR.
    - **Defaults that changed:** `mesh_vs` off (no FPS gain on the RX 580), vehicle LOD and damage at the game's normal values, and global illumination at `medium`.

---

## Part 2 — Plain-Language Guide (What Improved and Why?)

- **Less VRAM pressure and smoother sessions:** The RX 580 only has 8 GB of VRAM. Rebasing to `larp v1.3.1` brings the shared residency pool that prevents severe FPS drops on 8 GB cards, shrinking the mesh scratch buffer frees **128 MB** of VRAM right away, and silencing redundant driver warnings stops the launcher from writing 20+ MB of log spam to your drive every 10 minutes.
- **No more 4–11 second freezes when exploring:** AMD's Polaris driver takes several seconds to compile new compute shaders. `Vagenis580` now waits at most **50 ms** for non-critical compute shaders and lets them finish in the background, while still waiting for visibility/culling shaders so trees and buildings don't pop out.
- **Cleaner lighting and no more rejected RayQuery shaders:** Because the RX 580 has no hardware Ray Tracing, 64 replacement shaders using `RayQuery` were being rejected by `vkd3d-proton`, leaving lighting and reflection buffers uninitialized (causing magenta patches, blocky ground squares, and white-screen exposure blowouts). `v1.0.0-pre.5` gates those replacements on non-RT GPUs and ships clean `no-rt/` shadow-ray builds, alongside the `ambient.rs` `NaN/Inf` fixes, `WaveSize(64)` guards, and a tuned `2560 MB` default `stream_budget` to stop VRAM from spilling into system RAM.
- **Fewer GPU stops (`device removed`) and better memory bandwidth:** `v1.0.0-rc.1` synchronizes copy and direct queues before unmapping sparse tiles (fewer `0x887A0005` stops, though they can still happen), preserves hardware **DCC/HTILE** compression on the RX 580's GDDR5 bus, balances daytime sky and nighttime contrast, keeps the display awake, prevents stuck mouse buttons on Alt+Tab, and adds an optional **FSR 3.1.6 Frame Generation (2x)** toggle in Options.
- **Indexed Mesh Shader Rewrite (`v1.0.0`) & Polaris-native tuning:** Instead of writing full vertex attributes to VRAM in compute and reading them back per triangle corner, `v1.0.0` writes compact `R32_UINT` indices and runs vertices directly through the RX 580 hardware Vertex Shader + Post-Transform Vertex Cache — slashing GDDR5 traffic, off by default since `v1.1.0` because it brought no FPS gain on the RX 580, disabling RDNA-only L1 bypasses on Polaris, and protecting in-flight buffer views (`larp#6652`).
- **Easy for newcomers, full control for tinkerers:** Pick your game folder and click **Start game** on the Main tab — or open **System** to tune `stream_budget`, mesh bank size (`64`/`96`/`128 MB`), full UAV barriers, the 50 ms compute cap, and GPU fault diagnostics.
- **Image:** the **Upscaler** can be switched off, **Resolution** goes from 960x540 to 4K and the **FPS limit** can be off (up to 240, the most the game takes).
- **Presets:** five, from the lightest to the best looking: **Lucid Dream** (everything at the lowest, as a joke), **Performance**, **Balanced** (recommended), **Quality** and **Ultra quality**; only the first two use OptiSIX. A second click brings the previous options back.
- **Saves and mods:** **Start at** picks between the start of the game, your own game, six ready-made points (Keys after the prologue, 34%, 37%, 46%, 65% and 100%; authors in `licencas\TERCEIROS.txt`) and any you import (a zip or folder with `SARC…`); each keeps its own progress and every swap first makes a copy in `saves\copias`. The **Mods** tab installs, switches on and off and removes `.asi`, `.dll` and `.zip` mods. For Kerosene the launcher sets the keys: **F4** opens the menu, **F1** ghost, **F3** clean, **F11** noclip and **F12** first person; keys you changed stay as they are. No mods come in the package.
- **Cleaner picture and less idle time in 2.0:** the map shows whole again, the screen no longer turns yellow after it, blue specks on outlines at night are filtered, and the card copies memory while it draws instead of stopping to do it.

---

## How to install
1. Download the latest `.zip` from [**Releases**](https://github.com/JhonyGoncalves/Vagenis580/releases).
2. Extract it to a folder outside `Program Files` (for example `D:\Games\Vagenis580`).
3. Run `Vagenis580.exe` and choose the folder of your copy of the game (`game_scarlett_master.exe`).
4. On the **Main** tab, click a preset (start with **Balanced**), choose where to start and click **Start game**.

On `v1.1.0` already? The launcher offers the update by itself.

## Licenses & Credits
Built on [larpcity/larp](https://github.com/larpcity/larp) (`GPL-3.0-or-later`), [mateuspserra/LMScenova-Larp](https://github.com/mateuspserra/LMScenova-Larp) (`GPL-3.0-or-later`), [vkd3d-proton](https://github.com/HansKristian-Work/vkd3d-proton) (`LGPL-2.1-or-later`), [DXVK](https://github.com/doitsujin/dxvk) (`zlib`), [kazin1898/Larp-Navi](https://github.com/kazin1898/Larp-Navi) (`GPL-3.0-or-later`: texture copies sent with the title's submission, the sun's shadow on AMD, the fix of its flicker, allocator settings), [OptiJuegos/OptiSIX](https://github.com/OptiJuegos/OptiSIX) (`MIT`: the engine places the OptiSIX mod uses), [Vancete/DittoSR](https://github.com/Vancete/DittoSR) (`MIT`: upscaler), [Darner](https://github.com/tyr0nsur/Darner) (base of the ambient light), Clancy v2.0.0 (frame pacing and memory recovery) and skuza-oss/vodka, PR 2424 (texture view age). Save authors in [licencas/TERCEIROS.txt](licencas/TERCEIROS.txt). Build steps in [codigo/FONTE.txt](codigo/FONTE.txt).
