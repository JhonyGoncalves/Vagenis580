# Bateria de Testes — Branch `Vagenis580` (RX 580 8 GB)

Esta suíte mede objetivamente **integridade de build**, **desempenho/estabilidade** e **fidelidade gráfica** a cada ciclo de engenharia da pré-release `1.0`.

## Como executar

```powershell
# Validação rápida (integridade + build do lançador + self-tests):
powershell -ExecutionPolicy Bypass -File tests\run_all.ps1

# Validação completa com logs reais e capturas de tela da sua RX 580 8 GB:
powershell -ExecutionPolicy Bypass -File tests\run_all.ps1 -LogsDir "D:\Jogos\Vagenis580\logs" -CapturesDir "D:\Jogos\Vagenis580\capturas"
```

## Medir uma partida
Dê dois cliques em `tests\medir.cmd`: ele abre o jogo de `build\stage\Vagenis580`, mede o tempo da placa por passe e, quando o jogo fecha, guarda os registros e um `resumo.txt` em `logs\medicoes\<data_hora>\`. O resumo compara com a partida medida antes dela ou, na primeira, com o perfil da v1.1.0 (`logs\profile_gpu_v1.1.0.log`).

## Protocolo Padronizado de Rota na RX 580 8 GB
Para comparar builds sem viés, capture **4 screenshots** (em 1280×720 ou 1920×1080, FSR Desempenho, nitidez off) e salve os logs (`play.log`, `vkd3d.log`, `crashes.log`):
1. `01_exterior_dia.png` — Cena aberta de dia (avaliar FPS, vegetação, sombras e exposição).
2. `02_interior.png` — Ambiente fechado (avaliar chuvisco colorido, reflexos e iluminação ambiente).
3. `03_noite_luzes.png` — Cena noturna com faróis/postes (avaliar black-crush, brilho excessivo e artefatos de luz).
4. `04_cidade_densa.png` — Área urbana com veículos/NPCs após 10+ min (avaliar 1% low, VRAM e estabilidade contra `VK_ERROR_DEVICE_LOST`).

## Critérios de Aprovação para Release `1.0.0`
- **Integridade:** 100% PASS em `test_integrity.py` (patches, XAML, versionamento, build do lançador).
- **Fidelidade gráfica:** 0 alertas de `WHITE_BLOWOUT`, `BLACK_CRUSH`, `COLOR_SPECKLE_ARTIFACTS` e `STRIPING_DETECTED` nas 4 cenas.
- **Estabilidade:** 0 eventos `VK_ERROR_DEVICE_LOST` (`0x887A0005`) e 0 `0xc0000005` em sessão contínua de 30 minutos.
- **Desempenho:** média >= 20 FPS nas pré-releases intermediárias e meta >= 28 FPS (com 1% low estável) na `1.0.0`.
