#!/usr/bin/env python3
"""
Vagenis580 - Analisador de Desempenho e Estabilidade para RX 580 8 GB.
Extrai FPS (media, min, max, 1% low), frametime, eficiencia de mesh batching,
alinhamento/bloat do vkd3d.log e eventos de crash/device removed dos logs.
"""
import argparse
import json
import re
import statistics
import sys
from pathlib import Path


def percentile(sorted_vals, pct):
    if not sorted_vals:
        return None
    idx = max(0, min(len(sorted_vals) - 1, int(round((pct / 100.0) * (len(sorted_vals) - 1)))))
    return sorted_vals[idx]


def analyze_logs(log_dir: Path):
    report = {
        "log_dir": str(log_dir),
        "fps": {},
        "mesh_batching": [],
        "vkd3d": {},
        "crashes": {},
        "verdict": {},
    }

    # 1. play.log
    play_log = log_dir / "play.log"
    if not play_log.exists():
        # Aceita tambem arquivos prefixados como issue24_play.log
        candidates = sorted(log_dir.glob("*play.log"))
        play_log = candidates[0] if candidates else None

    fps_samples = []
    ms_samples = []
    device_removed_count = 0
    access_violation_count = 0
    pipeline_waits = []
    ambient_lines = []

    if play_log and play_log.exists():
        text = play_log.read_text(encoding="utf-8", errors="replace")
        # Captura linhas de FPS / ms (ex: "12.3 fps 81.2 ms/frame" ou "fps=14.2")
        for m in re.finditer(r"(\d+(?:\.\d+)?)\s*fps(?:\s+(\d+(?:\.\d+)?)\s*ms)?", text, re.I):
            val = float(m.group(1))
            if 0.5 <= val <= 240.0:
                fps_samples.append(val)
            if m.group(2):
                ms_samples.append(float(m.group(2)))
        for m in re.finditer(r"parts_a_batch=([0-9.]+)\s+ended_by=([^\r\n]+)", text):
            report["mesh_batching"].append({
                "parts_per_batch": float(m.group(1)),
                "ended_by": m.group(2).strip(),
            })
        for m in re.finditer(r"made \[[^\]]+\] in (\d+(?:\.\d+)?) ms", text):
            pipeline_waits.append(float(m.group(1)))
        device_removed_count += len(re.findall(r"device removed|VK_ERROR_DEVICE_LOST|0x887A0005", text, re.I))
        access_violation_count += len(re.findall(r"0xc0000005|unhandled exception", text, re.I))
        for m in re.finditer(r"stand-in for the indirect light:.*", text):
            ambient_lines.append(m.group(0))

    if fps_samples:
        s_fps = sorted(fps_samples)
        report["fps"] = {
            "samples": len(fps_samples),
            "avg": round(statistics.mean(fps_samples), 2),
            "min": round(s_fps[0], 2),
            "p1_low": round(percentile(s_fps, 1), 2),
            "median": round(statistics.median(fps_samples), 2),
            "max": round(s_fps[-1], 2),
            "avg_ms": round(statistics.mean(ms_samples), 2) if ms_samples else round(1000.0 / statistics.mean(fps_samples), 2),
        }

    # 2. vkd3d.log
    vkd3d_log = log_dir / "vkd3d.log"
    if not vkd3d_log.exists():
        candidates = sorted(log_dir.glob("*vkd3d.log"))
        vkd3d_log = candidates[0] if candidates else None

    if vkd3d_log and vkd3d_log.exists():
        size_mb = vkd3d_log.stat().st_size / (1024 * 1024)
        vk_text = vkd3d_log.read_text(encoding="utf-8", errors="replace")
        align_warns = len(re.findall(r"Padding allocation requirements", vk_text))
        vk_errs = len(re.findall(r":err:", vk_text))
        vk_lost = len(re.findall(r"VK_ERROR_DEVICE_LOST|vr -4", vk_text))
        report["vkd3d"] = {
            "file": vkd3d_log.name,
            "size_mb": round(size_mb, 2),
            "alignment_padding_warnings": align_warns,
            "error_lines": vk_errs,
            "device_lost_events": vk_lost,
        }

    # 3. crashes.log
    crashes_log = log_dir / "crashes.log"
    if not crashes_log.exists():
        candidates = sorted(log_dir.glob("*crashes.log"))
        crashes_log = candidates[0] if candidates else None

    crash_entries = 0
    if crashes_log and crashes_log.exists():
        c_text = crashes_log.read_text(encoding="utf-8", errors="replace")
        crash_entries = len(re.findall(r"^unix time ", c_text, re.M))
        device_removed_count = max(device_removed_count, len(re.findall(r"0x887A0005", c_text, re.I)))
        access_violation_count = max(access_violation_count, len(re.findall(r"0xc0000005", c_text, re.I)))

    report["crashes"] = {
        "crashes_log_entries": crash_entries,
        "device_removed_events": device_removed_count,
        "access_violation_events": access_violation_count,
        "pipeline_compile_samples": len(pipeline_waits),
        "pipeline_compile_max_ms": round(max(pipeline_waits), 2) if pipeline_waits else 0.0,
        "ambient_standin_reports": len(ambient_lines),
    }

    # Metas RX 580 8 GB (Vagenis580 pre-release -> 1.0)
    avg_fps = report["fps"].get("avg")
    vk_mb = report["vkd3d"].get("size_mb", 0.0)
    report["verdict"] = {
        "log_bloat_ok": vk_mb < 5.0,
        "stability_ok": device_removed_count == 0 and access_violation_count == 0,
        "fps_target_pre_ok": (avg_fps is not None and avg_fps >= 20.0),
        "fps_target_1_0_ok": (avg_fps is not None and avg_fps >= 28.0),
    }
    return report


def run_self_test():
    import tempfile
    with tempfile.TemporaryDirectory() as td:
        p = Path(td)
        (p / "play.log").write_text(
            "2026-12-13 INFO 22.4 fps 44.6 ms/frame\n"
            "2026-12-13 INFO 24.1 fps 41.5 ms/frame\n"
            "2026-12-13 INFO 19.8 fps 50.5 ms/frame\n"
            "2026-12-13 INFO parts_a_batch=18.5 ended_by=draw.rs:2686 120\n",
            encoding="utf-8",
        )
        (p / "vkd3d.log").write_text("0001:err:sample\n", encoding="utf-8")
        rep = analyze_logs(p)
        assert rep["fps"]["avg"] > 20.0, f"Self-test FPS falhou: {rep['fps']}"
        assert rep["verdict"]["log_bloat_ok"] is True
        assert rep["verdict"]["stability_ok"] is True
        assert rep["verdict"]["fps_target_pre_ok"] is True
        print("[PASS] bench_performance self-test:", json.dumps(rep["fps"]))


def main():
    ap = argparse.ArgumentParser(description="Analisador de desempenho e estabilidade Vagenis580")
    ap.add_argument("--logs", type=Path, help="Pasta contendo play.log / vkd3d.log / crashes.log")
    ap.add_argument("--json-out", type=Path, help="Salvar relatorio JSON neste caminho")
    ap.add_argument("--self-test", action="store_true", help="Executa validacao interna com log sintetico")
    args = ap.parse_args()

    if args.self_test:
        run_self_test()
        return

    log_dir = args.logs or (Path(__file__).resolve().parent.parent / "logs")
    if not log_dir.exists():
        print(f"[SKIP] Pasta de logs nao encontrada: {log_dir} (rode o jogo ou use --self-test)")
        return

    rep = analyze_logs(log_dir)
    print(json.dumps(rep, indent=2, ensure_ascii=False))
    if args.json_out:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(json.dumps(rep, indent=2, ensure_ascii=False), encoding="utf-8")


if __name__ == "__main__":
    main()
