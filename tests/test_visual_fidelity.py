#!/usr/bin/env python3
"""
Vagenis580 - Suite de Fidelidade Grafica e Deteccao de Artefatos (RX 580 8 GB).
Analisa capturas de tela (PNG/BMP/JPG) para detectar objetivamente:
  1. White-screen / estouro de exposicao (tela branca / NaN exposure)
  2. Black-crush / tela preta (iluminacao ambiente quebrada)
  3. Chuvisco colorido / fireflies NaN/Inf (manchas vermelhas/verdes/rosas isoladas)
  4. Striping / faixas (artefatos de wave64 ou mismatch de UV half-res)
  5. PSNR / diferenca estrutural contra imagem de referencia (regressao visual)
"""
import argparse
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image


def analyze_image(img_path: Path, ref_path: Path = None):
    img = Image.open(img_path).convert("RGB")
    arr = np.asarray(img, dtype=np.float32)  # H x W x 3, 0..255
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]

    # Luminancia Rec.709
    luma = 0.2126 * r + 0.7152 * g + 0.0722 * b
    total_px = float(luma.size)

    white_blowout_pct = float(np.sum(luma >= 250.0) / total_px * 100.0)
    black_crush_pct = float(np.sum(luma <= 5.0) / total_px * 100.0)
    mean_luma = float(np.mean(luma))
    std_luma = float(np.std(luma))

    # Detector de chuvisco colorido / fireflies (pixels isolados com salto extremo de cor/saturacao vs media 3x3)
    pad = np.pad(arr, ((1, 1), (1, 1), (0, 0)), mode="edge")
    nbr_sum = (
        pad[:-2, :-2] + pad[:-2, 1:-1] + pad[:-2, 2:]
        + pad[1:-1, :-2] + pad[1:-1, 2:]
        + pad[2:, :-2] + pad[2:, 1:-1] + pad[2:, 2:]
    )
    nbr_mean = nbr_sum / 8.0
    color_jump = np.max(np.abs(arr - nbr_mean), axis=2)
    cmax = np.max(arr, axis=2)
    cmin = np.min(arr, axis=2)
    sat = (cmax - cmin) / np.maximum(cmax, 1.0)
    speckle_mask = (color_jump > 110.0) & (sat > 0.65)
    speckle_pct = float(np.sum(speckle_mask) / total_px * 100.0)

    # Detector de striping (alternancia anormal linha-a-linha ou coluna-a-coluna)
    row_means = np.mean(luma, axis=1)
    col_means = np.mean(luma, axis=0)
    row_alt = float(np.mean(np.abs(np.diff(row_means)))) if len(row_means) > 1 else 0.0
    col_alt = float(np.mean(np.abs(np.diff(col_means)))) if len(col_means) > 1 else 0.0

    issues = []
    if white_blowout_pct > 25.0:
        issues.append(f"WHITE_BLOWOUT ({white_blowout_pct:.1f}% >= 250 luma)")
    if black_crush_pct > 60.0:
        issues.append(f"BLACK_CRUSH ({black_crush_pct:.1f}% <= 5 luma)")
    if speckle_pct > 0.35:
        issues.append(f"COLOR_SPECKLE_ARTIFACTS ({speckle_pct:.2f}% fireflies)")
    if row_alt > 18.0 or col_alt > 18.0:
        issues.append(f"STRIPING_DETECTED (row_alt={row_alt:.1f}, col_alt={col_alt:.1f})")

    result = {
        "file": img_path.name,
        "resolution": f"{img.width}x{img.height}",
        "mean_luma": round(mean_luma, 2),
        "std_luma": round(std_luma, 2),
        "white_blowout_pct": round(white_blowout_pct, 2),
        "black_crush_pct": round(black_crush_pct, 2),
        "color_speckle_pct": round(speckle_pct, 3),
        "row_stripe_score": round(row_alt, 2),
        "col_stripe_score": round(col_alt, 2),
        "issues": issues,
        "pass": len(issues) == 0,
    }

    if ref_path and ref_path.exists():
        ref = np.asarray(Image.open(ref_path).convert("RGB").resize((img.width, img.height)), dtype=np.float32)
        mse = float(np.mean((arr - ref) ** 2))
        psnr = 99.0 if mse < 1e-6 else 10.0 * math.log10((255.0 ** 2) / mse)
        result["ref_psnr_db"] = round(psnr, 2)

    return result


def run_self_test():
    import tempfile
    with tempfile.TemporaryDirectory() as td:
        d = Path(td)
        # 1. Cena limpa (gradiente suave)
        h, w = 128, 128
        y = np.linspace(40, 180, h, dtype=np.uint8)[:, None]
        clean = np.repeat(np.repeat(y, w, axis=1)[:, :, None], 3, axis=2)
        Image.fromarray(clean).save(d / "clean.png")
        r_clean = analyze_image(d / "clean.png", d / "clean.png")
        assert r_clean["pass"] is True and r_clean["ref_psnr_db"] == 99.0, f"Clean falhou: {r_clean}"

        # 2. Tela branca (white blowout)
        white = np.full((h, w, 3), 254, dtype=np.uint8)
        Image.fromarray(white).save(d / "white.png")
        r_white = analyze_image(d / "white.png")
        assert not r_white["pass"] and any("WHITE_BLOWOUT" in x for x in r_white["issues"]), f"White falhou: {r_white}"

        # 3. Chuvisco colorido (NaN/RT speckles)
        speck = clean.copy()
        rng = np.random.default_rng(42)
        ys = rng.integers(2, h - 2, size=400)
        xs = rng.integers(2, w - 2, size=400)
        speck[ys, xs] = [255, 0, 255]
        Image.fromarray(speck).save(d / "speck.png")
        r_speck = analyze_image(d / "speck.png")
        assert not r_speck["pass"] and any("COLOR_SPECKLE" in x for x in r_speck["issues"]), f"Speck falhou: {r_speck}"

        # 4. Striping horizontal (wave64 / half-res mismatch)
        stripe = clean.copy()
        stripe[::2, :, :] = 220
        stripe[1::2, :, :] = 20
        Image.fromarray(stripe).save(d / "stripe.png")
        r_stripe = analyze_image(d / "stripe.png")
        assert not r_stripe["pass"] and any("STRIPING" in x for x in r_stripe["issues"]), f"Stripe falhou: {r_stripe}"

        print("[PASS] test_visual_fidelity self-test: 4/4 detectores validados (clean, white, speckle, striping)")


def main():
    ap = argparse.ArgumentParser(description="Detector de artefatos e fidelidade grafica Vagenis580")
    ap.add_argument("--dir", type=Path, help="Pasta com screenshots (.png/.bmp/.jpg) da rota de teste")
    ap.add_argument("--ref-dir", type=Path, help="Pasta opcional com screenshots de referencia para PSNR")
    ap.add_argument("--json-out", type=Path, help="Salvar relatorio JSON")
    ap.add_argument("--self-test", action="store_true", help="Valida os detectores com imagens sinteticas")
    args = ap.parse_args()

    if args.self_test:
        run_self_test()
        return

    shot_dir = args.dir or (Path(__file__).resolve().parent / "captures")
    if not shot_dir.exists():
        print(f"[SKIP] Pasta de capturas nao encontrada: {shot_dir} (coloque screenshots ou use --self-test)")
        return

    files = sorted([p for p in shot_dir.iterdir() if p.suffix.lower() in (".png", ".bmp", ".jpg", ".jpeg")])
    if not files:
        print(f"[SKIP] Nenhuma imagem encontrada em {shot_dir}")
        return

    results = []
    failed = 0
    for f in files:
        ref = (args.ref_dir / f.name) if args.ref_dir else None
        res = analyze_image(f, ref)
        results.append(res)
        tag = "PASS" if res["pass"] else "FAIL"
        if not res["pass"]:
            failed += 1
        print(f"[{tag}] {f.name}: luma={res['mean_luma']} white={res['white_blowout_pct']}% black={res['black_crush_pct']}% speckle={res['color_speckle_pct']}% issues={res['issues']}")

    if args.json_out:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(json.dumps(results, indent=2, ensure_ascii=False), encoding="utf-8")

    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
