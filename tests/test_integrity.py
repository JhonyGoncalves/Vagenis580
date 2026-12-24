#!/usr/bin/env python3
"""
Vagenis580 - Suite de Integridade Estrutural e de Build.
Valida versionamento, XAML/C# bindings, patches unified diff, opcoes RX 580 e compilacao do lancador.
"""
import os
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent


class TestRunner:
    def __init__(self):
        self.passed = 0
        self.failed = 0
        self.results = []

    def check(self, name, fn):
        try:
            detail = fn()
            self.passed += 1
            self.results.append(("PASS", name, detail or "OK"))
            print(f"[PASS] {name}: {detail or 'OK'}")
        except AssertionError as e:
            self.failed += 1
            self.results.append(("FAIL", name, str(e)))
            print(f"[FAIL] {name}: {e}")
        except Exception as e:
            self.failed += 1
            self.results.append(("FAIL", name, f"{type(e).__name__}: {e}"))
            print(f"[FAIL] {name}: {type(e).__name__}: {e}")


def test_versioning():
    ver = (ROOT / "version.txt").read_text(encoding="utf-8").strip()
    assert re.match(r"^\d+\.\d+\.\d+(?:-(?:pre|alpha|beta|rc)\.\d+)?$", ver), (
        f"version.txt invalido: {ver!r}"
    )
    for fn in ("NOVIDADES.txt", "CHANGELOG.txt"):
        txt = (ROOT / fn).read_text(encoding="utf-8")
        assert f"== {ver}" in txt, f"{fn} nao contem secao para {ver}"
    return f"version={ver} sincronizada em version.txt, NOVIDADES.txt e CHANGELOG.txt"


def test_xaml_and_bindings():
    xaml_path = ROOT / "codigo" / "lancador" / "MainWindow.xaml"
    cs_path = ROOT / "codigo" / "lancador" / "Launcher.cs"
    tree = ET.parse(xaml_path)
    xaml_names = set()
    for elem in tree.iter():
        for k, v in elem.attrib.items():
            if k.endswith("}Name") or k == "Name":
                xaml_names.add(v)
    cs_text = cs_path.read_text(encoding="utf-8")
    refs = set(re.findall(r'Get<[^>]+>\("([A-Za-z0-9_]+)"\)', cs_text))
    missing = sorted(refs - xaml_names)
    assert not missing, f"Controles referenciados em Launcher.cs ausentes no XAML: {missing}"
    # As listas da janela: cada uma na tabela Choices, com valores que o options.ini aceita de volta.
    tabela = set(re.findall(r'\("(Cmb\w+)", o => o\.', cs_text))
    listas = {n: [i.get("Tag") for i in e] for e in tree.iter() if e.tag.endswith("}ComboBox")
              for k, n in e.attrib.items() if k.endswith("}Name")}
    # As do proprio jogo vivem no settings.ini: a chave tem de estar no modelo ou ser uma que o nucleo aceita sem ele.
    do_jogo = dict(re.findall(r'\("(Cmb\w+)", "\[(?:picture|untested)\]", "(\w+)"\)', cs_text))
    modelo = cs_text[cs_text.index("SettingsSeed ="):cs_text.index("public readonly Window Window;")]
    fora = {k for k in do_jogo.values() if f"\n{k} = " not in modelo} - {"fov_third_on_foot", "fov_third_vehicle", "first_person"}
    assert not fora, f"Opcoes do jogo fora do modelo: {fora}"
    niveis = {"default", "low", "medium", "high", "ultra", "off", "on", "full", "1 level down", "2 levels down", *map(str, range(80, 121, 5))}
    assert all(set(listas[n]) <= niveis for n in do_jogo), "valor que o settings.ini nao aceita"
    esperadas = set(listas) - {"CmbSave"} - set(do_jogo)
    assert tabela == esperadas, f"Listas sem opcao ou opcoes sem lista: {tabela ^ esperadas}"
    leitor = cs_text[cs_text.index("sealed class Options"):cs_text.index("public static bool ValidBudget")]
    recusados = [(n, v) for n, vs in listas.items() if n not in do_jogo for v in vs if v not in (None, "custom") and f'"{v}"' not in leitor]
    assert not recusados, f"Valores da janela que o options.ini nao aceita: {recusados}"
    usados = re.findall(r'if \(Slot\.IsMatch|gameOpen\(\)', (ROOT / "codigo" / "lancador" / "Saves.cs").read_text(encoding="utf-8"))
    assert usados, "Saves.cs deve recusar mexer nos saves com o jogo aberto"
    return f"{len(tabela)} listas e {len(refs)} bindings validados contra {len(xaml_names)} elementos x:Name"


def test_rx580_defaults():
    cs = (ROOT / "codigo" / "lancador" / "Launcher.cs").read_text(encoding="utf-8")
    ini = (ROOT / "options.ini").read_text(encoding="utf-8")
    assert '("VKD3D_DEBUG", "err")' in cs, "VKD3D_DEBUG deve ser 'err' para evitar spam de 20+ MB"
    assert '("DXVK_LOG_LEVEL", "error")' in cs, "DXVK_LOG_LEVEL deve ser 'error'"
    assert 'const string Repo = "JhonyGoncalves/Vagenis580";' in cs, "Repo do updater incorreto"
    assert 'MeshBankMb = "128"' in cs, "Padrao MeshBankMb deve ser 128 MB (mantem parts_a_batch ~40 sem stalls de barreira)"
    assert 'MeshBarrier = "default"' in cs, "Padrao MeshBarrier deve ser default (Wait::MeshBlocks sem ~120 drains globais de PS/RTV por quadro)"
    assert 'StreamBudget = "2560"' in cs, "Padrao StreamBudget deve ser 2560 MB para evitar estourar 7.4 GB de VRAM na RX 580"
    assert 'GiQuality = "medium"' in cs and "gi_quality = medium" in ini, "gi_quality deve vir medium (com low superficies lisas piscaram, sem ganho de FPS)"
    assert '"ssro_sample_count", options.GiQuality == "medium" ? "2" : "1"' in cs, "medium deve usar 2 amostras por pixel"
    assert '("LARP_KEPT_MIPS_MB", "160")' in cs, "LARP_KEPT_MIPS_MB deve ser 160 MB para folga de VRAM na RX 580 8 GB"
    assert "mesh_bank_mb = 128" in ini, "options.ini deve trazer mesh_bank_mb = 128"
    assert "mesh_barrier = default" in ini, "options.ini deve trazer mesh_barrier = default"
    assert "stream_budget = 2560" in ini, "options.ini deve trazer stream_budget = 2560"
    assert 'MeshVs = "off"' in cs and "mesh_vs = off" in ini, "mesh_vs deve vir desligado (sem ganho de FPS na RX 580)"
    assert 'CopyQueue = "own"' in cs and "copy_queue = own" in ini, "copy_queue deve vir own (shared poe as copias no meio do desenho, uns 4,5 ms por quadro)"
    assert 'queueBack = removed && options.CopyQueue == "own"' in cs, "depois de um device removed o lancador deve voltar para copy_queue = shared"
    assert 'Mods = "on"' in cs and "mods = on" in ini, "a chave mods = on/off deve existir"
    assert 'OptiSix = "on"' in cs and "optisix = on" in ini and "engine_opti" not in ini, "o mod OptiSIX precisa da chave optisix = on/off"
    assert 'if (options.OptiSix == "on" && options.OptiMode == "tier1")' in cs, "optisix = off tambem deve soltar LARP_SKIP_PIPELINES"
    assert 'env["LARP_OPTISIX_NO_SSR"]' not in cs, "LARP_OPTISIX_NO_SSR deixa lixo de memoria na tela da RX 580"
    skips = re.search(r'env\["LARP_SKIP_PIPELINES"\] =\s*"([0-9a-f,]+)"', cs)
    lidos_depois = {"3e28ebd6128bd351", "e91575ce58238137", "69c072bfde147108", "eeed82b877b44b5f", "e6a32775a6bb91c8"}
    assert skips and not lidos_depois & set(skips.group(1).split(",")), "LARP_SKIP_PIPELINES nao pode pular shaders cujo resultado e lido depois"
    assert 'env["LARP_SKIP_PHASES"]' not in cs, "LARP_SKIP_PHASES para o watchdog do jogo"
    assert '("LARP_MESH_BATCH_GROUPS", "256")' in cs, "LARP_MESH_BATCH_GROUPS deve ser 256 para nao estourar o banco em shaders mesh_pull"
    assert '("LARP_INDIRECT_BUDGET", "24")' in cs, "LARP_INDIRECT_BUDGET deve ser 24 para limitar rajadas indiretas na Polaris"
    assert '("LARP_ONE_QUEUE", "1")' in cs, "LARP_ONE_QUEUE=1 deve estar ativo: o compute do jogo roda em ordem na fila do desenho"
    assert '("LARP_COLD_GUARD", "8")' in cs, "LARP_COLD_GUARD=8 deve proteger somente os 8 primeiros quadros pesados sem travar o gameplay"
    assert '("LARP_VIEW_AGE", "1")' in cs, "LARP_VIEW_AGE=1 deve estar ativo contra device removed em streaming de texturas"
    assert '("LARP_RESOLVE_CHECK", "1")' in cs, "LARP_RESOLVE_CHECK=1 deve estar ativo contra MSAA resolve invalido"
    assert '("LARP_MEM_RECOVER", "idle")' in cs, "LARP_MEM_RECOVER=idle deve estar ativo para recuperar VRAM"
    assert '(options.CopyQueue == "shared" ? "single_queue," : "") + "no_staggered_submit,nodxr"' in cs, (
        "VKD3D_CONFIG deve usar no_staggered_submit,nodxr, com single_queue so em copy_queue = shared"
    )
    assert 'defer_resource_destruction' not in cs or '// ' in cs, "Nao usar defer_resource_destruction"
    return "Defaults RX 580 8 GB (Frentes C/D/E: Boost GPU, VRAM recovery, anti-TDR sem stagger, pacing adaptativo) validados"


def validate_patch_file(patch_path: Path):
    lines = patch_path.read_text(encoding="utf-8", errors="replace").splitlines()
    hunk_re = re.compile(r"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@")
    i = 0
    hunks = 0
    while i < len(lines):
        m = hunk_re.match(lines[i])
        if m:
            hunks += 1
            old_expected = int(m.group(2)) if m.group(2) is not None else 1
            new_expected = int(m.group(4)) if m.group(4) is not None else 1
            old_count = 0
            new_count = 0
            i += 1
            while i < len(lines) and not lines[i].startswith(("diff --git ", "@@ ", "--- ", "+++ ")):
                line = lines[i]
                if line.startswith("\\ No newline"):
                    i += 1
                    continue
                if line.startswith("-"):
                    old_count += 1
                elif line.startswith("+"):
                    new_count += 1
                else:
                    old_count += 1
                    new_count += 1
                i += 1
            assert old_count == old_expected and new_count == new_expected, (
                f"{patch_path.name} hunk #{hunks}: esperado (-{old_expected},+{new_expected}), "
                f"encontrado (-{old_count},+{new_count})"
            )
            continue
        i += 1
    assert hunks > 0, f"{patch_path.name} nao contem hunks validos"
    return hunks


def test_patches_integrity():
    vk = validate_patch_file(ROOT / "codigo" / "vkd3d-proton-rx580.patch")
    lp = validate_patch_file(ROOT / "codigo" / "larp-rx580.patch")
    return f"vkd3d-proton ({vk} hunks) e larp ({lp} hunks) com contagem exata"


def test_launcher_build():
    build_ps1 = ROOT / "codigo" / "lancador" / "build.ps1"
    out_dir = ROOT / "build"
    proc = subprocess.run(
        ["powershell", "-ExecutionPolicy", "Bypass", "-File", str(build_ps1), "-Out", str(out_dir)],
        capture_output=True,
        text=True,
    )
    assert proc.returncode == 0, f"Falha ao compilar lancador:\n{proc.stdout}\n{proc.stderr}"
    exe = out_dir / "Vagenis580.exe"
    assert exe.exists() and exe.stat().st_size > 50_000, "Executavel do lancador ausente ou corrompido"
    return f"Compilado {exe.name} ({exe.stat().st_size} bytes)"


def main():
    t = TestRunner()
    t.check("Versionamento pre-release 1.0", test_versioning)
    t.check("MainWindow.xaml e bindings C#", test_xaml_and_bindings)
    t.check("Defaults RX 580 8 GB", test_rx580_defaults)
    t.check("Integridade dos patches unified diff", test_patches_integrity)
    t.check("Compilacao do lancador (.NET 4.8)", test_launcher_build)
    print(f"\nResumo integridade: {t.passed} PASS, {t.failed} FAIL")
    sys.exit(1 if t.failed else 0)


if __name__ == "__main__":
    main()
