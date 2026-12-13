# Vagenis580

**Português** · [English](README.en.md)

**Continuação dedicada à AMD Radeon RX 580 8 GB (arquitetura Polaris), fork de [mateuspserra/LMScenova-Larp](https://github.com/mateuspserra/LMScenova-Larp) sobre o [larp](https://github.com/larpcity/larp).**

> **Versão atual:** pré-release **`v1.0.0-pre.5`** (branch `Vagenis580`, versionamento próprio rumo à `1.0.0`).
> **Nenhum arquivo do jogo vem neste repositório ou nas releases.** Você precisa da sua própria cópia legítima da versão de Xbox Series (build `1.0.2.1`).

---

## Parte 1 — Engenharia e Arquitetura (Visão Técnica)

### Stack e Base Upstream
| Componente | Base | Modificações `Vagenis580` |
|---|---|---|
| **Núcleo (`Scenova-Larp.exe`)** | `larpcity/larp` · `release/amd-v1.3.1` (`87f901788e88`) | [codigo/larp-rx580.patch](codigo/larp-rx580.patch) — emulação de mesh shaders, `WaveSize(64)` forçado em Polaris, bloqueio de shaders `RayQuery` sem DXR + variantes `no-rt/`, `ambient_safe`, cap de 50 ms em compute pipelines não-culling (`LARP_COMPUTE_WAIT_MS`). |
| **Camada D3D12 → Vulkan** | `vkd3d-proton` `v3.2` (`16ff748b`) | [codigo/vkd3d-proton-rx580.patch](codigo/vkd3d-proton-rx580.patch) — compatibilidade sem `VK_KHR_maintenance5/6`, alocação dinâmica acima de 64 pipelines em lote, proteção contra re-hook recursivo em `vkd3d_maintenance5_compat_install` e fallback CBV→SSBO. |
| **Swapchain / Janela** | `DXVK 2.6.2` (`dxgi.dll`) | Sem alterações. |
| **Lançador (`LMScenova-Larp.exe`)** | C# / WPF (.NET 4.8) | [codigo/lancador/](codigo/lancador/) — UI redesenhada sob sistema Carvão & Cinábrio (plano, sem sombras/gradientes), simples no início e completa em **Opções**, updater apontado para `JhonyGoncalves/Vagenis580`. |

### Avanços Implementados (Fases A → D)
1. **Fase A (`v1.0.0-pre.2`) — Base `v1.3.1` & Gestão de VRAM (< 10 GB):**
   - Rebase completo do núcleo da `v1.2.4` (`1c9c236d`) para `release/amd-v1.3.1` (`87f901788e88`), ativando **`LARP_RESIDENCY_ALIAS_POOL=1`** por padrão (aliviando o colapso de FPS em placas `< 10 GB` de VRAM; `session watch` validou `433 MB` no pool alias compartilhado na RX 580 2048SP).
   - Redução padrão de `LARP_MESH_BANK_MB` de `192` para **`128 MB` por banco** (`2 × 128 = 256 MB` em vez de `384 MB` → **-128 MB de VRAM fixa**).
   - `VKD3D_DEBUG=err` e `DXVK_LOG_LEVEL=error`, eliminando **21–25 MB/sessão** (63.860+ linhas) de spam de `Padding allocation requirements (65536 < 262144)` no disco.
   - Adição de toggles na UI para `LARP_MESH_BARRIER=full` (barreira UAV completa) e `VKD3D_CONFIG=fault` (diagnóstico exato de `VK_ERROR_DEVICE_LOST`).
2. **Fase B (`v1.0.0-pre.3`) — Fidelidade Gráfica, Iluminação e Wave64 Limpo:**
   - Guardas `#ifdef LARP_WAVE32_ANY_WAVE` + `wave32_on_64.hlsli` aplicados em **67 shaders substitutos (`*.compute.hlsl`)** + `set_host_min_wave(o1.WaveLaneCountMin)` em `lower.rs`/`shader.rs`, zerando **100% dos erros `Required WaveSize range [32, 32]`** no `vkd3d.log` da Polaris (25 erros → **0 erros**).
   - Correções em `crates/larp-gpu/src/ambient.rs`:
     - `seen()` agora escala coordenadas usando `depth.GetDimensions(dw, dh)` (corrige mismatch de UV em reflexos half-res e checkerboard resolve).
     - Sanitização de `NaN/Inf` em `mean()`, `clear_air()` e `raise()` + teto superior `clamp(0..16)` contra estouros de auto-exposição (tela branca) e `LARP_AMBIENT_HOLD=0.25`.
3. **Fase C (`v1.0.0-pre.4`) — Anti-Travadas e Novo Lançador `Vagenis580`:**
   - **Cap de 50 ms para compute pipelines não-culling (`LARP_COMPUTE_WAIT_MS=50`)** em `crates/larp-gpu/src/pipeline/make.rs`: evita travamentos de 4–11 s durante compilação de compute shaders no driver AMD, mantendo espera obrigatória apenas para shaders críticos (`Cull`, `Visib`, `Occlusion`, `Skin`, `Indirect`, `Bake`) para que árvores e objetos não desapareçam.
   - **Lançador `Vagenis580` redesenhado** (paleta Carvão `#2C2C2B` / `#242423` / `#383836` + Cinábrio `#F13030` / `#D42A24`, tipografia nativa Segoe UI, sem sombras/gradientes) com acesso rápido para iniciantes e painel completo para usuários avançados.
4. **Fase D (`v1.0.0-pre.5`) — Bloqueio de Shaders `RayQuery` em GPUs sem DXR + Ajuste de VRAM:**
   - **Correção da causa raiz dos artefatos roxos/quadrados e estouros brancos:** em placas sem inline ray tracing (`!crate::rt::has_inline_rt()`), `crates/larp-gpu/src/shader_replace.rs` deixou de injetar os 64 shaders substitutos com `RayQuery` que o `vkd3d-proton` recusava com `0x80070057` (`Requested rayquery but not exposed by device`).
   - **Variantes `no-rt/` compiladas em `apps/larp/build.rs`:** os 5 shaders `.interface` de sombra (`CS_TraceShadowRays_{Full,Half,Quarter,Eighth,FullAdaptive}`) usam `trace_shadow_rays.hlsli` com `-DLARP_NO_INLINE_RT=1`, enquanto os outros 59 voltam ao tradutor nativo do `larp` (zero `RayQuery`) e os 23 shaders sem RT permanecem ativos.
   - **Orçamento de streaming padrão ajustado para `stream_budget = 2560` MB** (antes `default` = 3977 MB do Series S) para evitar transbordo de ~1 GB para a RAM compartilhada e reduzir `VK_ERROR_DEVICE_LOST` na RX 580 8 GB.

### Bateria Automatizada de Testes (`tests/`)
```powershell
# Integridade estrutural, hunks de patches, bindings XAML<->C#, compilação do lançador e self-tests:
powershell -ExecutionPolicy Bypass -File tests\run_all.ps1

# Benchmark automatizado na RX 580 8 GB + análise de logs e detecção de artefatos em prints:
powershell -ExecutionPolicy Bypass -File tests\auto_bench_rx580.ps1 -RunSeconds 150
```
Veja [tests/README.md](tests/README.md) para o protocolo das 4 cenas de captura e os critérios de aprovação para a `v1.0.0`.

---

## Parte 2 — Explicação Didática (O que melhorou e por quê?)

Se você só quer jogar na sua **RX 580 8 GB** e entender de forma simples o que a build **Vagenis580** faz de diferente da versão original:

- **Menos travadas e menos risco de a placa parar (`device removed`):**
  - A RX 580 tem 8 GB de memória de vídeo (VRAM), e o jogo foi feito para consoles modernos com memória unificada. Na versão antiga, quase 400 MB ficavam presos só no buffer temporário de geometria e o sistema de memória antiga derrubava o FPS depois de alguns minutos.
  - Agora atualizamos a base do emulador para a **v1.3.1**, reduzimos esse buffer em **128 MB** por padrão (sem perder qualidade) e desligamos um registro excessivo de avisos que gravava mais de **20 MB de texto no seu HD/SSD a cada 10 minutos** enquanto você jogava.
- **Fim dos congelamentos de 4 a 11 segundos ao andar pelo mapa:**
  - Quando o jogo precisa de um efeito gráfico novo (*compute shader*), o driver da AMD na RX 580 demora vários segundos para compilá-lo. Antes o jogo parava completamente esperando isso acabar.
  - Agora, o **Vagenis580** espera no máximo **50 milissegundos** pelos efeitos secundários e deixa a compilação terminar em segundo plano — mas continua esperando pelos cálculos importantes de visibilidade para que árvores, carros e prédios não sumam da tela.
- **Iluminação mais estável e fim dos artefatos roxos/quadrados:**
  - Como a RX 580 não tem *Ray Tracing*, 64 shaders substitutos com `RayQuery` estavam sendo rejeitados pelo driver na hora de rodar, deixando partes da iluminação e dos reflexos sem desenhar (o que causava manchas roxas, quadrados no chão e tela estourada de branco).
  - Na `v1.0.0-pre.5`, esses shaders passaram a usar versões limpas sem Ray Tracing (variantes `no-rt/` e tradução nativa sem `RayQuery`), eliminando as falhas de compilação no `vkd3d-proton`.
  - Também corrigimos erros matemáticos (`NaN/Inf`) na iluminação de interiores e 67 shaders que pediam `WaveSize 32`, fazendo tudo rodar no modo nativo `WaveSize 64` da RX 580, e calibramos o limite padrão de texturas (`stream_budget = 2560 MB`) para não estourar os 8 GB de VRAM.
- **Lançador simples para começar, completo para ajustar:**
  - Se você é novo: basta extrair o `.zip`, abrir o `LMScenova-Larp.exe`, mostrar a pasta onde está o `game_scarlett_master.exe` e clicar em **Jogar**. Tudo já vem calibrado para a RX 580 8 GB.
  - Se você gosta de mexer nas configurações: na aba **Opções** você controla o limite de VRAM (`stream_budget`), o tamanho do buffer de mesh (`96` / `128` / `192 MB`), a barreira de sincronização, o limite de 50 ms dos compute shaders e o modo de diagnóstico de falhas da GPU.

---

## Como Instalar
1. Baixe o `.zip` mais recente na aba [**Releases**](https://github.com/JhonyGoncalves/Vagenis580/releases).
2. Extraia para uma pasta fora de `Arquivos de Programas` (ex.: `D:\Jogos\Vagenis580`).
3. Execute `LMScenova-Larp.exe`, selecione a pasta da sua cópia do jogo (`game_scarlett_master.exe`) e clique em **Jogar**.

## Licenças e Créditos
Baseado em [larpcity/larp](https://github.com/larpcity/larp) (`GPL-3.0-or-later`), [mateuspserra/LMScenova-Larp](https://github.com/mateuspserra/LMScenova-Larp) (`GPL-3.0-or-later`), [vkd3d-proton](https://github.com/HansKristian-Work/vkd3d-proton) (`LGPL-2.1-or-later`) e [DXVK](https://github.com/doitsujin/dxvk) (`zlib`). Instruções completas de compilação em [codigo/FONTE.txt](codigo/FONTE.txt).
