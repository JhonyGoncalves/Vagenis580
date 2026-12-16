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
    return f"{len(refs)} bindings validados contra {len(xaml_names)} elementos x:Name"


def test_rx580_defaults():
    cs = (ROOT / "codigo" / "lancador" / "Launcher.cs").read_text(encoding="utf-8")
    ini = (ROOT / "options.ini").read_text(encoding="utf-8")
    assert '("VKD3D_DEBUG", "err")' in cs, "VKD3D_DEBUG deve ser 'err' para evitar spam de 20+ MB"
    assert '("DXVK_LOG_LEVEL", "error")' in cs, "DXVK_LOG_LEVEL deve ser 'error'"
    assert 'const string Repo = "JhonyGoncalves/Vagenis580";' in cs, "Repo do updater incorreto"
    assert 'MeshBankMb = "128"' in cs, "Padrao MeshBankMb deve ser 128 MB (256 MB totais, sem estourar VRAM na RX 580 8 GB)"
    assert "mesh_bank_mb = 128" in ini, "options.ini deve trazer mesh_bank_mb = 128"
    assert '("LARP_MESH_BATCH_GROUPS", "256")' in cs, "LARP_MESH_BATCH_GROUPS deve ser 256 para elevar parts_a_batch com 128 MB"
    return "Defaults RX 580 8 GB (VRAM, logs e repo) validados"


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
