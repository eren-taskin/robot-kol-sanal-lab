"""RAL-TST 2.1: measures read from a signal export (CSV kaydet, RAL.F.48) of the Robot Arm Virtual Lab.

The tool point is computed again with the forward kinematics of the independent reference script
(reference/arm_reference.py), not taken from the product: tool error = |FK(q) - FK(q_ref)| in mm. The joint error is
e = q_ref - q; the RMS is taken over all four joints and all logged samples of the window (as RAL.F.31 defines it).

Usage (from the repository root):
  python tst/evaluate.py RUN.csv [--from S] [--to S] [--band RAD] [--push S] [--per-sample N]
  python tst/evaluate.py --same A.csv B.csv [C.csv ...]        byte-for-byte comparison
Prints one JSON object. As a library: load(), measures(), same_bytes().
"""
import argparse
import importlib.util
import json
import math
import sys
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
_spec = importlib.util.spec_from_file_location("arm_reference", ROOT / "reference" / "arm_reference.py")
REF = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(REF)


def load(path):
    """Header and rows of an export; columns by name."""
    with open(path, encoding="utf-8") as f:
        header = f.readline().strip().split(",")
    # Açık çevrimde referans ve komut sütunları boştur: boş hücre NaN olur.
    data = np.genfromtxt(path, delimiter=",", skip_header=1, ndmin=2)
    return {name: data[:, k] for k, name in enumerate(header)}, header, data


def fk(q1, q2, q3, q4):
    """Tool point (m) and pitch (rad) of the reference script, vectorised over samples (same formula as REF.fk)."""
    t1, t2, t3 = q2, q2 + q3, q2 + q3 + q4
    r = REF.L2 * np.cos(t1 - REF.BETA) + REF.L3 * np.cos(t2) + REF.L4 * np.cos(t3)
    z = REF.D1 - REF.L2 * np.sin(t1 - REF.BETA) - REF.L3 * np.sin(t2) - REF.L4 * np.sin(t3)
    return np.stack([r * np.cos(q1), r * np.sin(q1), z], axis=1), t3


def _q(c, prefix):
    return [c[f"{prefix}{i}_rad"] for i in range(1, 5)]


def measures(path, t_from=0.0, t_to=math.inf, band=0.005, push=None, per_sample=None):
    c, header, data = load(path)
    t = c["t_s"]
    out = {"file": Path(path).name, "rows": int(len(t)), "t_first_s": float(t[0]), "t_last_s": float(t[-1]),
           "step_s": float(np.median(np.diff(t))) if len(t) > 1 else None, "columns": len(header)}
    q = np.stack(_q(c, "q"), axis=1)
    p, pitch = fk(*_q(c, "q"))
    logged = np.stack([c["x_m"], c["y_m"], c["z_m"]], axis=1)
    out["logged_tool_vs_reference_fk_mm"] = float(1000 * np.max(np.linalg.norm(logged - p, axis=1)))
    out["final_tool_mm"] = (1000 * p[-1]).tolist()
    out["final_pitch_deg"] = float(math.degrees(pitch[-1]))
    out["final_speed_rpm"] = [float(c[f"qd{i}_radps"][-1] * 60 / (2 * math.pi)) for i in range(1, 5)]
    out["peak_abs_tau_Nm"] = [float(np.max(np.abs(c[f"tau{i}_Nm"]))) for i in range(1, 5)]
    if "payload_kg" in c:
        pay = c["payload_kg"]
        ch = np.nonzero(np.diff(pay))[0] + 1
        out["payload_first_kg"] = float(pay[0])
        out["payload_changes"] = [[float(t[k]), float(pay[k])] for k in ch]
    if "qref1_rad" not in c or np.all(np.isnan(c["qref1_rad"])):
        out["open_loop"] = True
        return out

    qr = np.stack(_q(c, "qref"), axis=1)
    e = qr - q
    pr, _ = fk(*_q(c, "qref"))
    tool = 1000 * np.linalg.norm(p - pr, axis=1)
    w = (t >= t_from - 1e-12) & (t <= t_to + 1e-12)
    worst = np.max(np.abs(e), axis=1)
    out["window_s"] = [float(t[w][0]), float(t[w][-1])]
    out["rms_joint_error_rad"] = float(np.sqrt(np.mean(e[w] ** 2)))
    out["max_joint_error_rad"] = float(np.max(worst[w]))
    out["final_joint_error_rad"] = float(worst[-1])
    out["max_joint_error_deg"] = [float(math.degrees(np.max(np.abs(e[w, i])))) for i in range(4)]
    out["max_tool_error_mm"] = float(np.max(tool[w]))
    out["rms_tool_error_mm"] = float(np.sqrt(np.mean(tool[w] ** 2)))
    out["final_tool_error_mm"] = float(tool[-1])
    outside = np.nonzero(worst > band)[0]
    out["settling_band_rad"] = band
    out["settling_time_s"] = (0.0 if len(outside) == 0 else
                              (float("nan") if outside[-1] == len(t) - 1 else float(t[outside[-1]])))
    cmd = np.stack([c[f"taucmd{i}_Nm"] for i in range(1, 5)], axis=1)
    out["torque_hold"] = _hold(t, cmd, per_sample)
    out["reference_tool_mm"] = {"first": (1000 * pr[0]).tolist(), "last": (1000 * pr[-1]).tolist()}
    if push is not None:
        after = t >= push - 1e-12
        k = np.nonzero(after & (worst > band))[0]
        out["push"] = {"at_s": push, "peak_error_deg": float(math.degrees(np.max(worst[after]))),
                       "peak_at_s": float(t[after][np.argmax(worst[after])]),
                       "last_outside_band_s": float(t[k[-1]]) if len(k) else None,
                       "back_in_band_after_s": (float(t[k[-1] + 1] - push) if len(k) and k[-1] + 1 < len(t) else
                                                (0.0 if not len(k) else None))}
    return out


def _hold(t, cmd, per_sample):
    """How the commanded torque is held: lengths of the runs of equal rows (zero-order hold over Ts / h rows)."""
    change = np.nonzero(np.any(np.diff(cmd, axis=0) != 0, axis=1))[0] + 1
    bounds = np.concatenate([[0], change, [len(t)]])
    runs = np.diff(bounds)
    inner = runs[1:-1] if len(runs) > 2 else runs
    res = {"runs": int(len(runs)), "run_lengths": sorted({int(x) for x in runs}),
           "inner_run_lengths": sorted({int(x) for x in inner}), "first_change_row": int(change[0]) if len(change) else None}
    if per_sample:
        res["held_over_groups_of"] = per_sample
        res["held"] = bool(np.all(inner == per_sample))
    return res


def same_bytes(*paths):
    blobs = [Path(p).read_bytes() for p in paths]
    return {"files": [Path(p).name for p in paths], "sizes": [len(b) for b in blobs],
            "identical_to_first": [b == blobs[0] for b in blobs]}


def main(argv):
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("files", nargs="+")
    a.add_argument("--from", dest="t_from", type=float, default=0.0)
    a.add_argument("--to", dest="t_to", type=float, default=math.inf)
    a.add_argument("--band", type=float, default=0.005)
    a.add_argument("--push", type=float)
    a.add_argument("--per-sample", type=int)
    a.add_argument("--same", action="store_true")
    x = a.parse_args(argv)
    r = same_bytes(*x.files) if x.same else measures(x.files[0], x.t_from, x.t_to, x.band, x.push, x.per_sample)
    print(json.dumps(r, indent=1))


if __name__ == "__main__":
    main(sys.argv[1:])
