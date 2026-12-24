#!/usr/bin/env python3
"""
Vagenis580 - resumo de uma partida medida (tests/medir.cmd).

Uso: python tests/medir.py <pasta do jogo>

Copia os registros da partida para logs/medicoes/<data_hora>/ e escreve ali o resumo.txt: FPS, memória,
o tempo da placa por grupo de efeitos e os passes mais pesados, ao lado da partida medida antes dela ou, na
primeira, do perfil da v1.1.0 (logs/profile_gpu_v1.1.0.log). Só entra na conta o que foi medido jogando: menu, carregamento
e mapa aberto têm poucos desenhos por quadro e ficam de fora.
"""
import collections
import datetime
import re
import shutil
import statistics
import sys
import time
from pathlib import Path

GRUPOS = [
    ("esperas entre listas", r"^between lists$"),
    ("sombras do sol", r"CascadeShadow|ShadowRenderTiledCascades|Cable_Cascade"),
    ("sombras de postes e faróis", r"LinearDepth|LocalShadow|ParaboloidShadow"),
    ("luz global e reflexos", r"ScreenProbe|FinalGather|SkyRadiance|ScreenSpaceRadiance|CS_Primary_|SSRO|SSR|TemporalResolve"),
    ("nuvens e névoa", r"Cloud|Gather_Classified|Fog|Volumetric|LuxCompression|Raymarch"),
    ("plantas e árvores", r"Foliage|Grass|Tree|Octa"),
    ("espelhos", r"Mirror"),
    ("escala da imagem (FSR/DittoSR)", r"^layer: .*upscaling"),
]
# O resto, pelo começo do nome.
RESTO = [("desenhos (carros, pessoas, prédios, interface)", "draws: "), ("trabalho da própria camada", "layer")]
OUTROS = "outros cálculos"
# Abaixo disso a tela é menu, carregamento ou o mapa aberto.
DESENHOS_DE_JOGO = 800
QUADRO = re.compile(
    r"(\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d).*?([\d.]+) fps, ([\d.]+) ms/frame \(([\d.]+) ms preparing.*?\), (\d+) draws/frame; "
    r"dropped per frame: (\d+)"
)
PLACA = re.compile(r"card's own in use (\d+) MB of a budget of (\d+) MB, the PC's shared with the card in use (\d+) MB")
PC = re.compile(r"process (\d+) MB private and resident.*process commit (\d+) MB; system commit (\d+) of (\d+)")
FILA = re.compile(r"per frame over (\d+) frames: graphics queue ([\d.]+) ms")
PASSE = re.compile(r"(.*?) ([\d.]+) \([\d.]+, [\d.]+\)")


def linhas(arquivo):
    with open(arquivo, encoding="utf-8", errors="replace") as f:
        for linha in f:
            yield re.sub(r"\x1b\[[0-9;]*m", "", linha.rstrip("\n"))


def ler(arquivo):
    """Os números de uma partida; None quando ela não chegou a jogo (`DESENHOS_DE_JOGO`)."""
    quadros, placa, pc, perfis, avisos = [], [], [], [], []
    ligados = None
    jogando = False  # a última leitura de quadros era de jogo
    esperando = []  # perfis depois dela, até a próxima dizer se o jogo continuou
    for linha in linhas(arquivo):
        if m := QUADRO.search(linha):
            antes, jogando = jogando, int(m[5]) > DESENHOS_DE_JOGO
            if jogando:
                quadros.append((m[1], float(m[2]), float(m[3]), float(m[4]), int(m[5]), int(m[6])))
            if antes and jogando:
                perfis += esperando
            esperando = []
        elif m := PLACA.search(linha):
            placa.append((int(m[1]), int(m[3])))
        elif m := PC.search(linha):
            pc.append((int(m[1]), int(m[2]), int(m[3])))
        elif "the card's time by what ran" in linha and (m := FILA.search(linha)):
            comeco = linha.find("): ", linha.find("the heaviest as ms a frame")) + 3
            fim = linha.find("; the draws of all pipelines", comeco)
            passes = collections.Counter()
            for parte in linha[comeco : fim if fim > 0 else None].split("; "):
                if p := PASSE.match(parte.strip()):
                    passes[p[1]] += float(p[2])
            esperando.append((int(m[1]), float(m[2]), passes))
        elif "optisix: native engine optimizations installed" in linha and "patches=" in linha:
            ligados = linha.split("patches=", 1)[1]
        if re.search(r"device removed|host GPU failure|watchdog ended", linha):
            avisos.append(linha[:200])
    if not quadros:
        return None
    return dict(quadros=quadros, placa=placa, pc=pc, perfis=perfis, avisos=avisos, ligados=ligados)


def hora(texto):
    """O horário do registro (UTC) na hora do PC."""
    return datetime.datetime.fromisoformat(texto + "+00:00").astimezone().strftime("%d/%m %H:%M")


def fatia(valores, parte):
    valores = sorted(valores)
    return valores[min(len(valores) - 1, int(parte * len(valores)))]


def grupo_de(nome):
    if nome.startswith("between lists: "):
        return None  # os detalhes das esperas, já contadas no total delas
    for grupo, padrao in GRUPOS:
        if re.search(padrao, nome):
            return grupo
    return next((grupo for grupo, comeco in RESTO if nome.startswith(comeco)), OUTROS)


def grupos(perfis):
    """Os ms por quadro de cada passe e de cada grupo, e os da placa trabalhando: cada perfil pesa os quadros dele."""
    todos = sum(n for n, _, _ in perfis)
    media = collections.Counter()
    for n, _, passes in perfis:
        for nome, ms in passes.items():
            media[nome] += ms * n / todos
    soma = collections.Counter()
    for nome, ms in media.items():
        if grupo := grupo_de(nome):
            soma[grupo] += ms
    return media, soma, sum(n * fila for n, fila, _ in perfis) / todos


def opcoes(arquivo):
    """As opções de um arquivo do lançador; vazio sem o arquivo."""
    lidas = {}
    for linha in linhas(arquivo) if arquivo.is_file() else ():
        chave, igual, valor = re.split("[;#]", linha)[0].partition("=")
        if igual:
            lidas[chave.strip().lower()] = valor.strip().lower()
    return lidas


def ajustes(da_partida, de_agora):
    """Os ajustes que mudam o tempo da placa, e se o lançador trocou a fila das cópias porque ela parou."""
    nomes = [("resolution", "imagem"), ("copy_queue", "fila das cópias"), ("gi_quality", "luz global"), ("mesh_vs", "malhas novas")]
    saida = ["Ajustes: " + ", ".join(f"{nome} {da_partida[chave]}" for chave, nome in nomes if chave in da_partida)]
    if da_partida.get("copy_queue") == "own" and de_agora.get("copy_queue") == "shared":
        saida.append("As próximas partidas usam copy_queue = shared: o lançador trocou depois que a placa parou, ou você trocou em Avançado.")
    return saida


def anterior(pasta):
    """A última partida medida antes da de `pasta` que chegou a jogo."""
    for outra in sorted((p for p in pasta.parent.iterdir() if p.is_dir() and p.name < pasta.name), reverse=True):
        if (outra / "play.log").is_file() and (lida := ler(outra / "play.log")):
            return lida
    return None


def resumo(agora, v110=None, ultima=None, como=None):
    q = agora["quadros"]
    fps, ms = [x[1] for x in q], [x[2] for x in q]
    saida = [
        f"Partida medida de {hora(q[0][0])} a {hora(q[-1][0])}, {len(q)} leituras com o jogo na tela.",
        "",
        f"FPS: {statistics.median(fps):.1f} no meio (de {fatia(fps, 0.1):.1f} a {fatia(fps, 0.9):.1f} na maior parte do tempo)",
        f"Tempo por quadro: {statistics.median(ms):.1f} ms   Desenhos por quadro: {statistics.median([x[4] for x in q]):.0f}"
        f"   Preparação no processador: {statistics.median([x[3] for x in q]):.1f} ms",
    ]
    if agora["placa"]:
        saida.append(
            f"Memória da placa: até {max(x[0] for x in agora['placa'])} MB, mais {max(x[1] for x in agora['placa'])} MB emprestados da RAM"
        )
    if agora["pc"]:
        saida.append(f"Memória do jogo no PC: até {max(x[0] for x in agora['pc'])} MB de RAM, {max(x[1] for x in agora['pc'])} MB reservados")
    for nome, outra in (("Na partida medida anterior", ultima), ("Na v1.1.0, também medindo", v110)):
        if outra:
            a = outra["quadros"]
            quando = f", {hora(a[0][0])}" if outra is ultima else ""
            saida.append(
                f"{nome}{quando}: {statistics.median([x[1] for x in a]):.1f} FPS, {statistics.median([x[2] for x in a]):.1f} ms, "
                f"{statistics.median([x[4] for x in a]):.0f} desenhos"
            )
    saida.append("")
    if agora["avisos"]:
        saida += ["A PLACA OU O JOGO PAROU:"] + ["  " + a for a in agora["avisos"][:4]] + [""]
    else:
        saida += ["Nenhuma queda da placa registrada.", ""]
    saida += como or []
    if agora["ligados"]:
        saida.append("OptiSIX ligado: " + agora["ligados"])
    if como or agora["ligados"]:
        saida.append("")
    if not agora["perfis"]:
        return saida + ["Sem o tempo da placa por passe: a partida foi curta demais ou não foi aberta pelo medir.cmd."]
    media, soma, fila = grupos(agora["perfis"])
    # Ao lado: a partida anterior, que gravou todos os passes, ou a v1.1.0, que só gravou os 40 maiores.
    lado, rotulo = (ultima, "antes") if ultima and ultima["perfis"] else (v110, "v1.1.0")
    media_antes, soma_antes, fila_antes = grupos(lado["perfis"]) if lado and lado["perfis"] else (None, None, None)

    def coluna(tabela, nome):
        return f"   {rotulo} {tabela.get(nome, 0):6.2f}" if lado and lado["perfis"] else ""

    def total(texto, valor, valor_antes):
        return f"{texto}: {valor:.1f} ms por quadro" + (f" ({rotulo}: {valor_antes:.1f})" if valor_antes is not None else "")

    esperas = GRUPOS[0][0]
    saida.append(total("Placa trabalhando", fila, fila_antes))
    saida.append(total("Placa parada, esperando", soma[esperas], soma_antes and soma_antes[esperas]))
    minimo = " (a v1.1.0 só gravou os 40 passes maiores, então lá os números são o mínimo)" if fila_antes is not None and rotulo == "v1.1.0" else ""
    saida.append(f"Por grupo, em ms por quadro{minimo}:")
    for grupo in [g for g, _ in GRUPOS[1:]] + [g for g, _ in RESTO] + [OUTROS]:
        saida.append(f"  {soma.get(grupo, 0):6.2f}{coluna(soma_antes, grupo)}   {grupo}")
    saida += ["", "Passes mais pesados:"]
    mais = [(nome, valor) for nome, valor in media.most_common() if grupo_de(nome) not in (None, esperas)]
    for nome, valor in mais[:40]:
        saida.append(f"  {valor:6.2f}{coluna(media_antes, nome)}   {nome[:170]}")
    saida += ["", "Esperas:"]
    for nome, valor in media.most_common():
        if nome.startswith("between lists") and valor >= 0.1:
            saida.append(f"  {valor:6.2f}{coluna(media_antes, nome)}   {nome[:170]}")
    return saida


def main():
    if len(sys.argv) != 2:
        print(__doc__.strip())
        return 2
    jogo = Path(sys.argv[1]).resolve()
    registro = jogo / "logs" / "play.log"
    if not registro.is_file():
        print(f"Não achei {registro}.")
        return 1
    escrito = registro.stat().st_mtime
    pasta = jogo / "logs" / "medicoes" / time.strftime("%Y-%m-%d_%H-%M", time.localtime(escrito))
    pasta.mkdir(parents=True, exist_ok=True)
    # As opções com que a partida abriu; um lançador de antes delas só tem o options.ini.
    usadas = jogo / "logs" / "options-used.ini"
    if not usadas.is_file():
        usadas = jogo / "options.ini"
    guardar = [registro, jogo / "logs" / "vkd3d.log", usadas, *jogo.glob("data/*/settings.ini")]
    for arquivo in guardar:
        if arquivo.is_file():
            shutil.copy2(arquivo, pasta / arquivo.name)
    agora = ler(registro)
    if agora is None:
        texto = ["O jogo não chegou a ficar na tela tempo suficiente para medir."]
    else:
        perfil = jogo / "logs" / "profile_gpu_v1.1.0.log"
        como = ajustes(opcoes(usadas), opcoes(jogo / "options.ini"))
        texto = resumo(agora, ler(perfil) if perfil.is_file() else None, anterior(pasta), como)
    if time.time() - escrito > 600:
        aviso = time.strftime("%d/%m às %H:%M", time.localtime(escrito))
        texto = [f"ATENÇÃO: este registro é antigo, de {aviso}. Se o jogo devia ter aberto agora, ele não abriu.", ""] + texto
    (pasta / "resumo.txt").write_text("\n".join(texto) + "\n", encoding="utf-8")
    print("\n".join(texto).split("\n\nPasses mais pesados:")[0])
    print(f"\nTudo guardado em {pasta}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
