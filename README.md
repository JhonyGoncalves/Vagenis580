# Vagenis580

**Português** · [English](README.en.md)

**Continuação dedicada à AMD Radeon RX 580 8 GB (arquitetura Polaris), sobre o [larp](https://github.com/larpcity/larp).**

> **Versão atual:** **`v2.0.0`** (AMD Radeon RX 580 8 GB, branch `Vagenis580`).
> **Nenhum arquivo do jogo vem neste repositório ou nas releases.** Você precisa da sua própria cópia legítima da versão de Xbox Series (build `1.0.2.1`).

---

## O que há de novo na 2.0

- **Lançador novo:** uma janela compacta com as abas Principal, Gráficos, OptiSIX, Mods e Sistema, em português e inglês.
- **Cinco presets:** do mais leve ao mais bonito, com um clique. O segundo clique desfaz.
- **Comece onde quiser:** seis saves prontos, do fim do prólogo aos 100%, além do início do jogo, do seu próprio jogo e dos saves que você importar.
- **Mods:** instale `.asi`, `.dll` ou `.zip` pelo lançador. O ViceHook e o Kerosene agora carregam no port, com o menu do Kerosene no **F4**.
- **OptiSIX opcional:** liga e desliga inteiro, com 15 cortes que você marca um a um.
- **Mais opções de imagem:** DittoSR, FSR ou nenhum upscaler; de 960x540 a 4K; FPS sem limite (até 240).
- **Imagem corrigida:** tela amarela depois do mapa, mapa e minimapa quebrados, pontos azuis nos contornos à noite e pixels ruins nos reflexos.
- **Menos espera na placa:** as cópias de memória têm fila própria (cerca de 4,5 ms a menos por quadro) e vão junto com o envio do jogo.

A lista técnica está na [Fase K](#fase-k), e a explicação simples, na [Parte 2](#parte-2--explicação-didática-o-que-melhorou-e-por-quê).

---

## Qual preset usar

| Preset | Imagem | OptiSIX | Para quem | FPS medido |
|---|---|---|---|---|
| **Sonho Lúcido** | 960x540, escala 33%, tudo no mínimo, FSR 2x | Ligado | Brincadeira: ver até onde dá para cortar | 13 a 20 (sem contar os quadros gerados) |
| **Desempenho** | 1280x720, escala 50%, ruas quase vazias | Ligado | Quem quer mais FPS | Ainda não medido |
| **Equilibrado** *(recomendado)* | 1360x768, escala 58%, mundo completo | Desligado | A maioria | 8 a 14 (com o Kerosene ligado) |
| **Qualidade** | 1360x768, escala 77%, efeitos médios | Desligado | Quem prefere imagem | Ainda não medido |
| **Ultra qualidade** | 1920x1080 sem escala, efeitos altos | Desligado | Capturas de tela | 4,5 a 6,6 |

Medido em uma RX 580 2048SP 8 GB com 16 GB de RAM, em partidas curtas e cenas diferentes: use como referência, não como promessa. Com ajustes próprios em 1280x720 e os cortes do OptiSIX, três partidas medidas deram 14,4, 15,3 e 15,8 FPS (a `v1.1.0`, 14,3, em outra cena).

**Baixar a resolução ajuda pouco.** O que pesa na RX 580 é a quantidade de objetos desenhados, por isso os presets leves cortam pessoas, trânsito e distância.

### Ajustes que valem para todos

| Configuração | Valor recomendado | Onde ajustar | Por quê |
|---|---|---|---|
| **Console** | `series-s` | Sistema | Usa menos memória de vídeo. |
| **Memória de streaming** | `2560` MB | Sistema | Deixa folga nos 8 GB. |
| **Banco de malhas** | `128` MB | Sistema | Evita travadas de 1 a 2 s. |
| **Espera de shaders** | `50` ms | Sistema | Evita congelamentos de 4 a 11 s. |
| **Cópias da memória** | `copy_queue = own` | Sistema | Copia enquanto a placa desenha. Se a placa parar, o lançador passa para `shared` sozinho. |
| **Iluminação global** | `medium` | Gráficos | Em `low`, superfícies lisas piscaram, sem ganho medido de FPS. |
| **Textura máxima** | `2048 px` | Gráficos | Evita que a memória de vídeo transborde para a RAM. |
| **Windows com 16 GB de RAM** | Arquivo de paginação gerenciado pelo sistema | Windows | Falta de memória reservada derruba o jogo. Feche o que puder. |

### Problemas conhecidos

- **A placa ainda pode parar (`device removed`, `0x887A0005`).** Várias causas foram corrigidas ao longo das versões, mas o problema não acabou. O lançador avisa e troca a fila de cópias. Se repetir, use `copy_queue = shared`; o `codigo\Aumentar_TdrDelay_10s.bat` (opcional, como administrador) dá mais tempo ao driver antes de o Windows reiniciá-la.
- **Superfícies lisas podem piscar** em alguns lugares. A causa ainda não foi achada.
- **A primeira abertura é lenta:** o jogo compila os shaders para a sua placa.

---

## Parte 1 — Engenharia e Arquitetura (Visão Técnica)

### Stack e Base Upstream
| Componente | Base | Modificações `Vagenis580` |
|---|---|---|
| **Núcleo (`Scenova-Larp.exe`)** | `larpcity/larp` · `release/amd-v1.3.1` (`87f901788e88`) | [codigo/larp-rx580.patch](codigo/larp-rx580.patch) — **Mesh-as-VS Indexado (`DrawIndexedInstanced` + PTVC)**, `WaveSize(64)` completo (`wave32_on_64.hlsli`), Polaris L1 direto (`LARP_COHERENT_VIEWS` off em Wave64-only), bloqueio de `RayQuery` sem DXR + `no-rt/`, `Ubfe`/`Ibfe` nativo, `LARP_MAX_TEX_DIM`, `DCC/HTILE` (`larp#5502`), sincronização cross-queue `sparse.rs`, blindagem `slotfree` (`#6652`) + `watch` (`#6653`), `cardmem` atômico, `HOLD_STUCK=180s`, `gather_fast` + `floor_gloss_fix`, cap de 50 ms (`LARP_COMPUTE_WAIT_MS`). |
| **Camada D3D12 → Vulkan** | `vkd3d-proton` `v3.2` (`16ff748b`) | [codigo/vkd3d-proton-rx580.patch](codigo/vkd3d-proton-rx580.patch) — compatibilidade sem `VK_KHR_maintenance5/6`, alocação dinâmica acima de 64 pipelines em lote, proteção contra re-hook recursivo em `vkd3d_maintenance5_compat_install` e fallback CBV→SSBO. |
| **Swapchain / Janela** | `DXVK 2.6.2` (`dxgi.dll`) | Sem alterações. |
| **Lançador (`Vagenis580.exe`)** | C# / WPF (.NET 4.8) | [codigo/lancador/](codigo/lancador/) — janela compacta com as abas Principal, Gráficos, OptiSIX, Mods e Sistema; troca de saves com cópia automática (`Saves.cs`), mods `.asi`/`.dll`/`.zip` (`Mods.cs`), updater apontado para `JhonyGoncalves/Vagenis580`. |

### Avanços Implementados (Fases A → K)
As fases A a J ficam como foram escritas em cada versão; onde a 2.0 mudou o padrão, está anotado.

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
   - **Correção da causa raiz dos artefatos roxos/quadrados e estouros brancos:** em placas sem inline ray tracing (`!crate::rt::has_inline_rt()`), `crates/larp-gpu/src/shader_replace.rs` deixou de injetar os 64 shaders substitutos com `RayQuery` que o `vkd3d-proton` recusava com `0x80070057` (`Requested rayquery but not exposed by device`), e `sites::set_host_inline_rt(false)` desativou a substituição por `RayQuery` no tradutor (`vkd3d.log` → **0 erros**).
   - **Variantes `no-rt/` compiladas em `apps/larp/build.rs`:** os 5 shaders `.interface` de sombra (`CS_TraceShadowRays_{Full,Half,Quarter,Eighth,FullAdaptive}`) usam `trace_shadow_rays.hlsli` com `-DLARP_NO_INLINE_RT=1`.
   - **Orçamento de streaming padrão ajustado para `stream_budget = 2560` MB**.
5. **Fase E (`v1.0.0-pre.6`) — Fim dos Quadrados 16×16, `Ubfe`/`Ibfe` Nativo e Teto de Texturas (`LARP_MAX_TEX_DIM`):**
   - **Wave64 completo em `wave32_on_64.hlsli`:** adicionados `WaveActiveCountBits`, `WavePrefixCountBits`, `WaveActiveAnyTrue`, `WaveActiveMax` e `WaveActiveBitOr` por meia-wave de 32 lanes (corrige o classificador de tiles 16×16 `b8f3f7979d6bbc50` / `CS_WriteRasterClassificationResults`) + Wave64 nativo restaurado nos 4 shaders volumétricos/submersos (`6871d6e4b3ac9a10`, `926c46bab3b86bd6`, `a10179ab7eda0dc3`, `136986812880cead`).
   - **DXIL nativo `Ubfe`/`Ibfe` em `crates/larp-shader/src/emit/lower.rs`:** `v_bfe_u32/i32` e `s_bfe_u32/i32` passam a emitir 1 instrução nativa (`V_BFE` na Polaris GCN 4) em vez de 10–14 instruções de shift/máscara.
   - **Teto de resolução de texturas streaming (`LARP_MAX_TEX_DIM`) em `crates/larp-gpu/src/mips.rs`:** padrão `2048 px` na RX 580 8 GB (configurável em **Gráficos**: `Original / 2048 px / 1024 px`) para economizar VRAM e eliminar transbordo para RAM compartilhada.
   - **`LARP_AMBIENT_HOLD=0.65`** no lançador para suavizar variações de intensidade de sombra ao girar a câmera.
6. **Fase F (`v1.0.0-pre.7`) — Correção de Reflexos e Specular em Interiores (`LARP_FLOOR_GLOSS_FIX`):**
   - Portado `@floor_gloss_fix` (`victory-rx580` `6f69333c` + escala de UV via `GetDimensions` `644f1c23`) para `crates/larp-gpu/src/ambient.rs` + `draw.rs`: lê o **Scene Depth real `(0, 688)`** em vez do Stencil `(0, 464)`, armazena a máscara `DEFERRED_MATERIAL_INTERIOR` (Stencil bit 3 `0x08`) em `cache_interior` (160×90) e limita specular áspero (`rough_spec (1,160)/(1,168)`) e reflexos opacos (`CS_TemporalResolve{2,1,}Opaque`) apenas em interiores.
7. **Fase G (`v1.0.0-pre.8`) — Sombras/SSAO Suaves, Contornos Verdes Noturnos e Pacote de FPS:**
   - **Destravamento completo do `floor_gloss_fix`:** `pipeline.rs` mantém `CS_TemporalResolve2_Opaque_FrameStatistics` ativo com `floor_gloss_fix` e `draw.rs` aceita DXGI formato `22` no Stencil (`reflect=[399, 0, ...]`, `has_stencil=true`, `has_rough_spec=true`).
   - **Sombras de contato (SSAO) mais limpas e sem piscar (`ambient.rs`):** raio máximo reduzido de `128 px` para `40 px`, padrão `0.55, 0.35`, dither ordenado Bayer 4×4 e piso mínimo `0.38`; `is_garbage()` estendido para limpar pontinhos verde-neon nas bordas de carros à noite.
   - **Pacote de FPS Polaris:** `gather_fast` (`[numthreads(8, 8, 1)]` + `groupshared` LDS tiling + `rcp`/`rsqrt`, 100% de ocupação Wave64) e barreiras direcionadas `uav_barrier_for` (`LARP_RT_SKIP_DEAD=0` mantido após validação na RX 580).
8. **Fase H (`v1.0.0-rc.1`) — Estabilidade Cross-Queue, DCC/HTILE, Equilíbrio Dia/Noite e Polimento:**
   - **Menos `device removed` (`0x887A0005`) em sessões longas:** sincronização cross-queue de desmapeamento de tiles esparsos (`tiles_behind_copies` + `geometry_tiles_sent` em `sparse.rs` e `host.rs`, de `MiniXS rc.8`/`vodka 0.7.0`/`JLVI 0.5.2`) + guards D3D12 em `list.rs` (`larp#6533`) + `RWBuffer<uint>` nas listas de tiles de sombra solar (`larp#6313`) + `v_permlane` Wave64 (`larp#6294`).
   - **Compressão nativa Polaris (`DCC/HTILE`, `larp#5502`) & `Batch PHI Retries` (`larp#3426`):** preserva `LAYOUT_SHADER_RESOURCE` sem degradar para `GENERIC_READ`, economizando banda GDDR5; agrupa retentativas de PHI em uma passada na tradução de shaders.
   - **Equilíbrio Dia/Noite & Polimento de Entrada/Lançador:** `points[POINTS_READY]` no `gather_fast`, remoção de pontinhos vermelho-neon em `is_garbage()`, `LARP_EXPOSURE=0.60` + `LARP_AMBIENT_FLOOR=0.09` (céu azul de manhã e noite natural), `SetThreadExecutionState` (tela sempre acesa em `lifecycle.rs`), zeramento de `MOUSE_BUTTONS` em `WM_KILLFOCUS`/`WM_ACTIVATE` (fim de LMB/RMB travado no Alt+Tab) e toggle opcional de **FSR 3.1.6 Frame Generation (2x)** + aviso de RAM 16 GB no lançador.
9. **Fase I (`v1.0.0`) — Mesh-as-VS Indexado (PTVC), Polaris L1 Direto e Blindagem de Descritores/VRAM:**
   - **Mesh-as-Vertex-Shader Indexado (`LARP_MESH_VS`, opcional: desligado por padrão desde a `v1.1.0`, `mesh_vs = on` liga):** reescrita completa da emulação de mesh sobre `DrawIndexedInstanced` + `ExecuteIndirect` indexado (`MESH_DRAW_BYTES = 20`) com índices `R32_UINT` (`(group << 10) | vertex_idx`, culled `(0,0,0)`): reduz blocos de grupo de `14–35 KB` para `1,5 KB` (10×–23× menos banda GDDR5), usa o **Post-Transform Vertex Cache** de hardware da RX 580 (~6× menos invocações de VS por meshlet), sincroniza `SYNC_INDEX_INPUT | ACCESS_INDEX_BUFFER`, invalida `self.input_index` após cada lote e faz fallback automático para `mesh_pull_vs` em qualquer PSO recusado (`vkd3d.log = 0 erros`).
   - **Polaris GCN 4 L1 Direto (`LARP_COHERENT_VIEWS`):** desativa `globallycoherent` (`GLC=1`) por padrão em GPUs Wave64-only (`host_min_wave() >= 64`), evitando bypass desnecessário da cache L1 compartilhada por CU da Polaris.
   - **Blindagem de Descritores e VRAM (`larp#6652`, `#6653`, `larp-amd PR 727` & `4.7.3`):** mantém buffer-views liberados vivos até o retorno do `slotfree`, propaga escritas de `watch::write_told` ao `heapfeed`, torna atômica a reserva de orçamento de VRAM em `cardmem.rs`, adiciona watchdog `HOLD_STUCK = 180s` em `pipeline/make.rs` e reduz `LARP_MESH_BANK_MB` padrão para **`96 MB` por banco** (`192 MB` totais, **-192 MB vs. 1.2.0**).

10. **Fase J (`v1.1.0`) — Coalescência `heapfeed`, Mesh Stores 128-bit, `fat LTO` & Visual 100% Limpo:**
    - **Coalescência diferida da fila de cópias (`heapfeed.rs`, `LARP_HEAP_COALESCE_GAP=4096`):** reduziu de `7.110–8.836` mini-cópias/frame para **`100–106` blocos sequenciais/frame** (`-98,8%` comandos SDMA, sem jamais cruzar `cards_own`), cortando `preparing` para `6,5–7,0 ms` e reduzindo o jitter pela metade (`0,8–1,4 ms`).
    - **Mesh Shaders Emulados 128-bit Vectorizados (`lower.rs` + `mesh_pull.rs`):** `mac_group_base` em SGPR + `rawBufferStore.i32` 128-bit (`align=16`, `-75%` VMEM stores) e `align=16` nos loads de atributos.
    - **Coalescência de Barreiras (`barriers.rs::Read::coalesce()`), `LARP_RT_SKIP_DEAD=1` seguro (pula `CSGenerateHairVB` sem tela branca), `fat LTO` (`Cargo.toml`) e `MeshBatch::last_args` (`draw.rs`).**
    - **`ambient.rs` otimizado + preset RX 580 calibrado:** `gather_fast` `32×18` (4× menos barreiras), `raise` com 6 taps áureos + `GetDimensions` 1× por thread, `clamp_spec` fast-path outdoor, `rt_local_shadows = medium` (fim do quadrado de poste), folhas e céu noturno 100% limpos.

<a id="fase-k"></a>
11. **Fase K (`v2.0.0`) — Lançador Novo, Presets, Saves, Mods e Correções de Imagem:**
    - **Mapa e minimapa (`mesh_pull.rs`):** 16 dos 6.594 programas de malha liam duas saídas trocadas (água e chão do mapa, pedestres, plantas e espelhos). A numeração das saídas foi corrigida.
    - **Tela amarela depois do mapa:** o passe final lia o alvo do clarão das luzes, que tinha deixado de ser desenhado; o alvo voltou a ser escrito.
    - **Limpeza de cor (`ambient.rs`):** pixels inválidos do filtro de reflexo recebem a média dos vizinhos, e o azul puro isolado nos contornos à noite é removido sem apagar luzes azuis de verdade.
    - **Fila de cópias própria (`copy_queue = own`):** as cópias saem do meio do desenho (espera entre listas de 12,3 para cerca de 7 ms nos quadros cheios), com volta automática para `shared` se a placa parar. As cópias de textura seguem no mesmo envio do jogo (`LARP_COALESCE_LAYER_LISTS`, ideia do Larp-Navi).
    - **Sombra do sol na AMD:** roda o programa original do jogo, e `CS_MinMaxGenerateMipMaps` ganhou uma regra contra a piscada.
    - **Memória:** cópias empurradas para a RAM voltam para a placa quando sobra espaço (`memrecover.rs`), e o alocador devolve memória ao Windows mais cedo.
    - **Ritmo de quadros (`framepace.rs`):** espaçamento adaptativo entre quadros, opcional.
    - **Mods (`mods.rs`, `Mods.cs`):** o Direct3D 11 do Windows quebrava ao lado do `dxgi.dll` do DXVK e derrubava o ViceHook; agora ele recebe uma recusa limpa e desenha por software. O `xinput1_4.dll` do ViceHook, que carregava o `d3d12.dll` errado, fica de lado.
    - **OptiSIX (`optisix.rs`):** pontos do motor do [OptiJuegos/OptiSIX](https://github.com/OptiJuegos/OptiSIX), com chave geral e 15 cortes separados.
    - **DittoSR 0.7.1** como opção de upscaler, ao lado do FSR.
    - **Padrões que mudaram:** `mesh_vs` desligado (sem ganho de FPS na RX 580), LOD e danos dos veículos nos valores normais do jogo e luz global em `medium`.

### Bateria Automatizada de Testes (`tests/`)
```powershell
# Integridade estrutural, hunks de patches, bindings XAML<->C#, compilação do lançador e self-tests:
powershell -ExecutionPolicy Bypass -File tests\run_all.ps1

# Benchmark automatizado na RX 580 8 GB + análise de logs e detecção de artefatos em prints:
powershell -ExecutionPolicy Bypass -File tests\auto_bench_rx580.ps1 -RunSeconds 150
```
Para medir no jogo, dê dois cliques em `tests\medir.cmd`: ele abre a partida, mede o tempo da placa por passe e guarda um resumo em `logs\medicoes`. Veja [tests/README.md](tests/README.md).

---

## Parte 2 — Explicação Didática (O que melhorou e por quê?)

Se você só quer jogar na sua **RX 580 8 GB** e entender de forma simples o que a build **Vagenis580** faz de diferente da versão original:

- **Menos travadas e menos risco de a placa parar (`device removed`):**
  - A RX 580 tem 8 GB de memória de vídeo (VRAM), e o jogo foi feito para consoles modernos com memória unificada. Na versão antiga, quase 400 MB ficavam presos só no buffer temporário de geometria e o sistema de memória antiga derrubava o FPS depois de alguns minutos.
  - Agora atualizamos a base do emulador para a **v1.3.1**, reduzimos esse buffer em **128 MB** por padrão (sem perder qualidade) e desligamos um registro excessivo de avisos que gravava mais de **20 MB de texto no seu HD/SSD a cada 10 minutos** enquanto você jogava.
- **Fim dos congelamentos de 4 a 11 segundos ao andar pelo mapa:**
  - Quando o jogo precisa de um efeito gráfico novo (*compute shader*), o driver da AMD na RX 580 demora vários segundos para compilá-lo. Antes o jogo parava completamente esperando isso acabar.
  - Agora, o **Vagenis580** espera no máximo **50 milissegundos** pelos efeitos secundários e deixa a compilação terminar em segundo plano — mas continua esperando pelos cálculos importantes de visibilidade para que árvores, carros e prédios não sumam da tela.
- **Iluminação limpa, fim dos quadrados 16×16 e sombras mais estáveis:**
  - Como a RX 580 não tem *Ray Tracing*, 64 shaders com `RayQuery` eram rejeitados pelo driver, deixando manchas roxas e tela branca. Agora todos rodam em versão limpa sem Ray Tracing (**0 erros no `vkd3d.log`**).
  - Também corrigimos o classificador de blocos 16×16 de iluminação na arquitetura Wave64 da Polaris (eliminando 100% dos quadrados escuros/claros na rua, placas e água), aumentamos a suavização da luz ambiente (`LARP_AMBIENT_HOLD=0.65`) e ativamos o **`LARP_FLOOR_GLOSS_FIX`** para impedir que o brilho do céu externo vaze nos pisos de madeira, vidros, tela do celular, olhos e pele dentro de casas/interiores.
- **Mais eficiência na GPU e controle de VRAM nos 8 GB:**
  - Os shaders traduzidos agora usam instruções nativas de extração de bits da RX 580 (`Ubfe`/`Ibfe`), reduzindo trabalho desnecessário da GPU.
  - Na aba **Gráficos**, você pode escolher o **Limite de resolução de texturas** (`Original`, `2048 px` padrão da RX 580 ou `1024 px` para máxima folga de VRAM), evitando que o jogo estoure os 8 GB e caia na memória RAM lenta do sistema.
- **Menos paradas da placa (`device removed`) e banda de memória mais eficiente:**
  - Antes, a placa podia parar (`0x887A0005`) quando a fila de cópia ainda estava escrevendo uma textura que a fila principal já estava liberando. Agora o **Vagenis580 `v1.0.0-rc.1`** sincroniza essas filas antes de liberar blocos de memória. Isso corrigiu uma das causas, mas as paradas ainda podem acontecer.
  - Também preservamos a compressão nativa **DCC/HTILE** da RX 580 para economizar banda da GDDR5 e adicionamos o botão de **FSR 3.1.6 Frame Generation (2x)** na aba **Gráficos** do lançador para quem quiser mais fluidez visual.
- **Reescrita de Mesh Shaders para a RX 580 (`v1.0.0`) e menos artefatos de memória:**
  - Como a RX 580 não possui *Mesh Shaders* em hardware, antes o emulador calculava todos os vértices em compute, gravava tudo na memória de vídeo (até 35 KB por grupo) e lia tudo de volta para desenhar. Na **`v1.0.0`**, o **Mesh-as-Vertex-Shader Indexado** grava apenas os índices (1,5 KB) e roda os vértices direto no hardware de *Vertex Shader* usando o cache interno de vértices da placa — reduzindo drasticamente o tráfego na GDDR5 e liberando memória. Na prática ele não trouxe mais FPS na RX 580, então **vem desligado desde a `v1.1.0`** (aba **Sistema**, para quem quiser testar).
  - Também desligamos o bypass de cache L1 feito apenas para placas RDNA mais novas (acelerando shaders de compute na Polaris) e blindamos descritores liberados em voo (`larp#6652`) para evitar falhas visuais e travamentos.
- **Imagem mais limpa na 2.0:**
  - O mapa voltou a aparecer inteiro, a tela não fica mais amarela depois de abri-lo, e os pontinhos azuis que apareciam nas bordas dos objetos à noite são filtrados.
- **Menos tempo parado (2.0):**
  - Antes, a placa parava de desenhar para copiar memória. Agora ela faz as duas coisas ao mesmo tempo, o que poupa cerca de 4,5 milésimos de segundo por quadro.
- **Lançador simples para começar, completo para ajustar:**
  - Se você é novo: basta extrair o `.zip`, abrir o `Vagenis580.exe` (diretamente na pasta principal), mostrar a pasta onde está o `game_scarlett_master.exe` e clicar em **Iniciar jogo**. Tudo já vem calibrado para a RX 580 8 GB.
  - Se você gosta de mexer nas configurações: na aba **Sistema** você controla o limite de VRAM (`stream_budget`), o tamanho do buffer de mesh (`64` / `96` / `128 MB`), a barreira de sincronização, o limite de 50 ms dos compute shaders e o modo de diagnóstico de falhas da GPU.
  - **Saves:** em **Começar em** você escolhe entre o início do jogo, o seu jogo, seis pontos prontos (Keys depois do prólogo, 34%, 37%, 46%, 65% e 100%; autores em `licencas\TERCEIROS.txt`) e os que você importar (zip ou pasta com `SARC…`). Cada ponto guarda o próprio progresso, e toda troca faz antes uma cópia em `saves\copias`.
  - **Imagem:** **Upscaler** pode ficar desativado, **Resolução** vai de 960x540 a 4K e **Limite de FPS** pode ficar sem limite (até 240, o máximo do jogo).
  - **Presets:** cinco, do mais leve ao mais bonito: **Sonho Lúcido** (tudo no mínimo, de brincadeira), **Desempenho**, **Equilibrado** (recomendado), **Qualidade** e **Ultra qualidade**; só os dois primeiros usam o OptiSIX. Um segundo clique volta às opções de antes.
  - **Mods:** a aba **Mods** instala `.asi`, `.dll` ou o `.zip` do mod, liga e desliga cada um, e desmarcar **Carregar mods ao iniciar** abre o jogo sem nenhum. No Kerosene, o lançador já deixa as teclas prontas: **F4** abre o menu, **F1** modo fantasma, **F3** limpar, **F11** noclip e **F12** primeira pessoa. Teclas que você já trocou ficam como estão. Os mods não vêm no pacote.

---

## Como Instalar
1. Baixe o `.zip` mais recente na aba [**Releases**](https://github.com/JhonyGoncalves/Vagenis580/releases).
2. Extraia para uma pasta fora de `Arquivos de Programas` (ex.: `D:\Jogos\Vagenis580`).
3. Execute `Vagenis580.exe` (na pasta principal), selecione a pasta da sua cópia do jogo (`game_scarlett_master.exe`).
4. Na aba **Principal**, clique em um preset (comece pelo **Equilibrado**), escolha onde começar e clique em **Iniciar jogo**.

Já usa a `v1.1.0`? O lançador oferece a atualização sozinho.

## Licenças e Créditos
Baseado em [larpcity/larp](https://github.com/larpcity/larp) (`GPL-3.0-or-later`), [mateuspserra/LMScenova-Larp](https://github.com/mateuspserra/LMScenova-Larp) (`GPL-3.0-or-later`), [vkd3d-proton](https://github.com/HansKristian-Work/vkd3d-proton) (`LGPL-2.1-or-later`), [DXVK](https://github.com/doitsujin/dxvk) (`zlib`), [kazin1898/Larp-Navi](https://github.com/kazin1898/Larp-Navi) (`GPL-3.0-or-later`: cópias de textura no mesmo envio do jogo, sombra do sol na AMD, correção da piscada dessa sombra, ajuste de memória) [OptiJuegos/OptiSIX](https://github.com/OptiJuegos/OptiSIX) (`MIT`: pontos do motor usados pelo mod OptiSIX), [Vancete/DittoSR](https://github.com/Vancete/DittoSR) (`MIT`: upscaler), [Darner](https://github.com/tyr0nsur/Darner) (base da luz ambiente), Clancy v2.0.0 (ritmo de quadros e recuperação de memória) e skuza-oss/vodka, PR 2424 (idade das vistas de textura). Autores dos saves em [licencas/TERCEIROS.txt](licencas/TERCEIROS.txt). Instruções completas de compilação em [codigo/FONTE.txt](codigo/FONTE.txt).
