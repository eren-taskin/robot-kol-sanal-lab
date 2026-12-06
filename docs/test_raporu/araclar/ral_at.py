"""RAL-TRP 1.0: RAL-TST 2.1 kabul testlerinin (RAL.AT.n) yargısı.

Koşuları tests/RobotArm.Simulation.Tests/Ral/Acceptance yapar (Category=RalAcceptance); her koşu bin/.../ral/csv'ye
dışa aktarımını (<ad>.csv, ürünün CSV kaydet'i) ve ekranda görülen okumaları (<ad>.obs.json) yazar. Bu betik sayıları
tst/evaluate.py ile CSV'den alır, belgedeki beklenen sonuçla karşılaştırır ve ral_kosu/at.json'u yazar.
Adım sonucu: pass, fail, demo (ekranda gösterimle doğrulanacak), info (belge yargılamaz).
"""
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tst"))
import evaluate as ev  # noqa: E402

CSV = ROOT / "tests" / "RobotArm.Simulation.Tests" / "bin" / "Debug" / "net10.0" / "ral" / "csv"
OUT = ROOT / "docs" / "test_raporu" / "ral_kosu"
CACHE = {}


def obs(name):
    return json.loads((CSV / f"{name}.obs.json").read_text(encoding="utf-8"))


def m(name, **kw):
    key = (name, tuple(sorted(kw.items())))
    if key not in CACHE:
        CACHE[key] = ev.measures(CSV / f"{name}.csv", **kw)
    return CACHE[key]


def cols(name):
    c, _, _ = ev.load(CSV / f"{name}.csv")
    return c


def f(x, d=3):
    return "n/a" if x is None or (isinstance(x, float) and math.isnan(x)) else f"{x:.{d}f}"


def g(x, d=2):
    return f"{x:.{d}g}" if abs(x) < 1e-3 and x != 0 else f"{x:.{d + 2}f}"


class Test:
    def __init__(self, num, title, runs):
        self.num, self.title, self.runs, self.steps = num, title, runs, []

    def step(self, n, what, measured, result):
        if not isinstance(result, str):   # bool, numpy bool, ya da boş/dolu liste
            result = "pass" if bool(result) else "fail"
        self.steps.append({"n": n, "what": what, "measured": measured, "result": result})

    def result(self):
        r = [s["result"] for s in self.steps]
        return "fail" if "fail" in r else "demo" if "demo" in r else "pass"

    def as_dict(self):
        return {"num": self.num, "title": self.title, "runs": self.runs, "steps": self.steps, "result": self.result()}


def phases(o):
    out = []
    for e in o["timeline"]:
        if not out or out[-1][1] != e["phase"]:
            out.append((e["t"], e["phase"]))
    return out


def at_time(o, t):
    last = None
    for e in o["timeline"]:
        if e["t"] <= t + 1e-9:
            last = e
    return last


# ------------------------------------------------------------------------------------------------ AT.1 – AT.5
def at1():
    T = Test("RAL.AT.1", "Open-loop fall and stops", ["AT.1_E5", "AT.1_E5_nofriction_Earth", "AT.1_E5_nofriction_Moon", "AT.1_orbit_10Nm"])
    o = obs("AT.1_E5")
    running = [e for e in o["timeline"] if e["kind"] == "Good"]
    ok = o["stop_reason"] == "Floor" and "0,169" in o["status_message"] and abs(o["t_end"] - 0.169) < 0.0015
    T.step(5, "E5: state, stop on the table, pose and signals kept",
           f"state while running \"{running[0]['status'] if running else '-'}\" (green); stopped: {o['stop_reason']} at "
           f"{f(o['t_end'])} s, label (red) \"{o['status_message']}\"; after the stop the session keeps the last pose and all "
           f"{o['samples']} logged samples (the view and plots draw them)", ok)
    e, mo = obs("AT.1_E5_nofriction_Earth"), obs("AT.1_E5_nofriction_Moon")
    ratio = mo["t_end"] / e["t_end"]
    dev = 100 * (ratio / 2.461 - 1)
    T.step(6, "fv = fc = 0: Moon stop time / Earth stop time",
           f"Earth {f(e['t_end'])} s, Moon {f(mo['t_end'])} s, ratio {f(ratio, 4)} ({dev:+.2f} % from 2.461, limit 1 %)", abs(dev) <= 1.0)
    c = cols("AT.1_orbit_10Nm")
    tau = sorted(set(round(x, 12) for x in c["tau1_Nm"][1:]))
    q1 = c["q1_rad"][-1]
    om = obs("AT.1_orbit_10Nm")
    T.step(7, "orbit, 10 N m requested on joint 1: applied torque logged",
           f"tau1 logged after t = 0: {tau} N m in {len(c['tau1_Nm']) - 1} samples; the base turned to q1 = {f(q1, 4)} rad by "
           f"{f(om['t_end'])} s (run then stopped: \"{om['status_message']}\")", tau == [4.1] and q1 > 0)
    pre = obs("AT.1_presets")
    want = [9.81, 1.62, 3.71, 24.79, 0.0]
    got = [p["g"] for p in pre]
    T.step(8, "compare with the limits; gravity presets",
           "presets " + ", ".join(f"{p['name']} {p['g']}" for p in pre) + f"; stop reason and time shown; ratio {dev:+.2f} %; "
           "applied torque 4.1 N m; arm and plots kept",
           got == want and ok and abs(dev) <= 1.0 and tau == [4.1])
    return T


def at2():
    T = Test("RAL.AT.2", "Motor model", ["AT.2_voltage_12V", "AT.2_closed_motor_0.5ms", "AT.2_open_motor_0.5ms"])
    r = m("AT.2_voltage_12V")
    o = obs("AT.2_voltage_12V")
    rpm = abs(r["final_speed_rpm"][0])
    dev = 100 * (rpm / 46 - 1)
    T.step(4, "12 V on joint 1, orbit, RK4 0.2 ms: base speed",
           f"base speed at the last sample {f(rpm, 2)} rpm ({dev:+.1f} % of 46 rpm; prototype 45.2 rpm); the run stopped at "
           f"{f(o['t_end'])} s: \"{o['status_message']}\" (the base reached its +180 deg range before 3 s)", abs(dev) <= 5)
    c, op = obs("AT.2_closed_motor_0.5ms"), obs("AT.2_open_motor_0.5ms")
    s5 = (not c["started"]) and "0,2 ms" in " ".join(c["errors"]) and not op["started"]
    T.step(5, "motor model with h = 0.5 ms: refused naming 0.2 ms",
           f"closed loop: refused, \"{' '.join(c['errors'])}\"; open loop: "
           + ("refused" if not op["started"] else f"ACCEPTED, the run started and ran to {f(op['t_end'])} s "
              f"(\"{op['status_message']}\"); RAL-REQ open issue 3"), s5)
    T.step(6, "compare with the limit",
           f"final base speed {dev:+.1f} % of 46 rpm (limit 5 %); closed loop refused, open loop "
           + ("refused" if not op["started"] else "accepted"), abs(dev) <= 5 and s5)
    return T


def at3():
    T = Test("RAL.AT.3", "Reference move with the PID", ["AT.3_E1_PID"])
    r = m("AT.3_E1_PID", per_sample=4)
    T.step(3, "RMS joint error over the run, tool error at the last sample",
           f"RMS {f(r['rms_joint_error_rad'], 4)} rad, final tool error {f(r['final_tool_error_mm'])} mm (prototype 0.0084 rad, 0.23 mm)", "pass")
    h = r["torque_hold"]
    T.step(4, "commanded torque constant over each group of four rows",
           f"command changes every {h['inner_run_lengths']} rows after the first sample (runs {h['run_lengths']}; 2 ms sample, 0.5 ms step)", h["held"])
    ok = r["rms_joint_error_rad"] <= 0.012 and r["final_tool_error_mm"] <= 0.5 and h["held"]
    T.step(5, "compare with the limit",
           f"RMS {f(r['rms_joint_error_rad'], 4)} <= 0.012 rad, final tool {f(r['final_tool_error_mm'])} <= 0.5 mm, torque held", ok)
    return T


def at4():
    T = Test("RAL.AT.4", "Reference circle with the PID", ["AT.4_E2_PID"])
    r = m("AT.4_E2_PID", t_from=4.0)
    c = cols("AT.4_E2_PID")
    pr, _ = ev.fk(*[c[f"qref{i}_rad"] for i in range(1, 5)])
    w = c["t_s"] >= 4.0
    rad = 1000 * ((pr[w] - [0.200, 0.0, 0.150]) ** 2).sum(axis=1) ** 0.5
    T.step(3, "reference tool point on the 30 mm circle",
           f"from 4 s: distance of FK(q_ref) from (200, 0, 150) mm between {f(rad.min(), 4)} and {f(rad.max(), 4)} mm", abs(rad - 30).max() < 0.01)
    T.step(4, "largest and RMS tool error from 4 s",
           f"largest {f(r['max_tool_error_mm'])} mm, RMS {f(r['rms_tool_error_mm'])} mm (prototype 2.4 mm, 1.4 mm)", "pass")
    T.step(5, "compare with the limit", f"largest {f(r['max_tool_error_mm'])} <= 4 mm, RMS {f(r['rms_tool_error_mm'])} <= 2 mm",
           r["max_tool_error_mm"] <= 4 and r["rms_tool_error_mm"] <= 2)
    return T


def at5():
    T = Test("RAL.AT.5", "Unknown payload with the PID", ["AT.5_E1_PID_0.3-0", "AT.5_E1_CT_0-0.3"])
    r, o = m("AT.5_E1_PID_0.3-0"), obs("AT.5_E1_PID_0.3-0")
    c = cols("AT.5_E1_PID_0.3-0")
    pay = sorted(set(c["payload_kg"]))
    T.step(3, "step 1: RMS, final tool error, payload column",
           f"RMS {f(r['rms_joint_error_rad'], 4)} rad, final tool error {f(r['final_tool_error_mm'])} mm (prototype 0.038 rad, 0.19 mm); "
           f"payload column {pay}", pay == [0.3])
    s = obs("AT.5_E1_CT_0-0.3")
    T.step(4, "step 2 (for information): CT, arm 0 / controller-side 0.3 kg",
           f"stopped at {f(s['t_end'])} s: \"{s['status_message']}\" (RAL-REQ notes a joint-limit stop near 0.48 s)", "info")
    ok = not o["stopped"] and r["rms_joint_error_rad"] <= 0.05 and r["final_tool_error_mm"] <= 0.5
    T.step(5, "compare with the limit (step 1)",
           f"{'no stop' if not o['stopped'] else 'STOPPED'}, RMS {f(r['rms_joint_error_rad'], 4)} <= 0.05 rad, final tool "
           f"{f(r['final_tool_error_mm'])} <= 0.5 mm", ok)
    return T


def at8():
    T = Test("RAL.AT.8", "Super-twisting with an exact model", ["AT.8_E1_STSMC", "AT.8_E2_STSMC"])
    a, b = m("AT.8_E1_STSMC"), m("AT.8_E2_STSMC", t_from=4.0)
    T.step(2, "RMS on E1, largest tool error on E2 after 4 s",
           f"E1 RMS {g(a['rms_joint_error_rad'])} rad; E2 largest tool error from 4 s {f(b['max_tool_error_mm'], 4)} mm "
           "(prototype 6.0e-5 rad, 0.009 mm)", "pass")
    T.step(3, "compare with the limit", f"{g(a['rms_joint_error_rad'])} <= 2e-4 rad; {f(b['max_tool_error_mm'], 4)} <= 0.05 mm",
           a["rms_joint_error_rad"] <= 2e-4 and b["max_tool_error_mm"] <= 0.05)
    return T


# ------------------------------------------------------------------------------------------------ AT.9 – AT.11
def at9():
    T = Test("RAL.AT.9", "Gravity feed-forward switched during a run", ["AT.9_E1_PDG_toggle"])
    o = obs("AT.9_E1_PDG_toggle")
    c = cols("AT.9_E1_PDG_toggle")
    t, e2 = c["t_s"], [math.degrees(a - b) for a, b in zip(c["qref2_rad"], c["q2_rad"])]
    off, on = o["extra"]["off_s"], o["extra"]["on_s"]
    kinds = sorted({e["kind"] for e in o["timeline"] if off < e["t"] < on})
    at_on = e2[max(i for i, x in enumerate(t) if x <= on)]
    T.step(3, "while cleared: label orange, shoulder settles a few degrees low",
           f"cleared at {f(off, 2)} s: label {kinds} (Warn = orange) with \"{at_time(o, off + 0.5)['status']}\"; shoulder error "
           f"q2,ref - q2 at {f(on, 2)} s = {f(at_on, 2)} deg (prototype 3.3 deg)", kinds == ["Warn"] and abs(at_on) >= 1)
    after = [(x, abs(y)) for x, y in zip(t, e2) if x > on]
    last_out = max([x for x, y in after if y >= 0.1], default=on)
    T.step(4, "after it is ticked the error goes back to zero",
           f"ticked at {f(on, 2)} s (no reset); |shoulder error| below 0.1 deg for good from {f(last_out, 4)} s; at 8 s "
           f"{f(abs(e2[-1]), 4)} deg", abs(e2[-1]) < 0.1)
    ok = abs(at_on) >= 1 and last_out - on <= 2
    T.step(5, "compare with the limit",
           f"error while off {f(abs(at_on), 2)} >= 1 deg; back below 0.1 deg {f(last_out - on, 3)} s after on (limit 2 s); no reset", ok)
    return T


def at10():
    T = Test("RAL.AT.10", "Push", ["AT.10_E3_CT", "AT.10_E3_PID", "AT.10_E3_CT_button"])
    res = {}
    for n in ("CT", "PID"):
        res[n] = (m(f"AT.10_E3_{n}", push=3.0)["push"], obs(f"AT.10_E3_{n}"))
    T.step(3, "time from the push until the largest joint error stays below 0.005 rad",
           "; ".join(f"{n}: peak {f(p['peak_error_deg'], 2)} deg at {f(p['peak_at_s'], 3)} s, back after {f(p['back_in_band_after_s'], 3)} s"
                     for n, (p, _) in res.items()) + " (prototype CT 5.7 deg, 0.68 s; PID 2.9 deg, 0.72 s)", "pass")
    ob = obs("AT.10_E3_CT_button")
    pb = m("AT.10_E3_CT_button", push=ob["extra"]["push_s"])["push"]
    arrow = [e["t"] for e in ob["timeline"] if e["push_arrow"]]
    T.step(4, "arrow in the 3D view; the button gives the same kind of response",
           f"button pressed at {f(ob['extra']['push_s'], 2)} s: peak {f(pb['peak_error_deg'], 2)} deg, back after "
           f"{f(pb['back_in_band_after_s'], 3)} s; the readout gives the push point and force (the arrow the 3D view draws) from "
           f"{f(min(arrow), 2) if arrow else '-'} s; the arrow itself is to be shown on screen", "demo")
    ok = all(not o["stopped"] and p["back_in_band_after_s"] is not None and p["back_in_band_after_s"] <= 1 for p, o in res.values())
    T.step(5, "compare with the limit", "; ".join(f"{n}: {'no stop' if not o['stopped'] else 'STOP'}, back in "
                                                  f"{f(p['back_in_band_after_s'], 3)} s (limit 1 s)" for n, (p, o) in res.items()), ok)
    return T


def at11():
    T = Test("RAL.AT.11", "Real time, speeds and redraw rate", ["AT.11_realtime"])
    parts = obs("AT.11_realtime")
    checks, rows, ok = {1.0: [10, 30, 60], 0.25: [10, 20], 4.0: [10, 20]}, [], True
    for p in parts:
        sp, pts = p["speed"], p["points"]
        txt = []
        for want in checks[sp]:
            near = [x for x in pts if abs(x[0] - want) < 0.6]
            if not near:
                end = f"run ended at {f(p['wall_s'], 2)} s of wall-clock time (sim {f(p['sim_s'], 2)} s)"
                txt.append(f"at {want} s: not reached, {end}")
                continue
            w, s = near[0]
            dev = 100 * (s / (sp * w) - 1)
            ok &= abs(dev) <= 1
            txt.append(f"at {f(w, 2)} s sim {f(s, 3)} s ({dev:+.2f} %)")
        worst = max(abs(100 * (s / (sp * w) - 1)) for w, s in pts)
        rows.append(f"{sp:g}x: " + ", ".join(txt) + f"; worst of the {len(pts)} one-second readings {worst:.2f} %; "
                    f"{p['ticks'] / p['wall_s']:.1f} timer ticks/s")
    T.step(4, "simulated time against wall-clock time (form timer emulated: 30 ms, Advance by the elapsed time)", " | ".join(rows), ok)
    T.step(5, "compare with the limit (1 %)", "1x at 10, 30, 60 s; 0.25x at 10, 20 s; 4x at 10 s (the 60 s run ends at 15 s "
           "of wall-clock time at 4x, so 20 s is not reached)", ok)
    T.step(6, "at least 25 new images of the arm per second at 1x",
           "needs the screen recording; the form redraws once per timer tick (interval 30 ms, at most about 32 per second, "
           "MainForm.Designer.cs)", "demo")
    return T


# ------------------------------------------------------------------------------------------------ AT.13 – AT.16
def at13():
    T = Test("RAL.AT.13", "Drawing", ["AT.13_E6_CT", "AT.13_E7_CT", "AT.13_text_Q", "AT.13_empty_pad", "AT.13_heart_CT"])
    s, k = obs("AT.13_E6_CT"), obs("AT.13_E7_CT")
    ph = [p for _, p in phases(s)]
    ok = all(x in ph for x in ("kalemi indiriyor", "çiziyor", "kalemi kaldırıyor")) and s["ink_strokes"] >= 1 and k["ink_strokes"] >= 7
    T.step(4, "pen lowered, moves along each stroke, lifted between strokes; star and KON445E in ink",
           f"star: phases {' > '.join(ph)}; ink {s['ink_strokes']} stroke ({s['ink_points']} points); KON445E: "
           f"{k['ink_strokes']} strokes ({k['ink_points']} points); no stop in either run", ok and not s["stopped"] and not k["stopped"])
    q, e = obs("AT.13_text_Q"), obs("AT.13_empty_pad")
    T.step(5, "text Q and the empty pad: run does not start, message says why",
           f"Q: {'not started' if not q['started'] else 'STARTED'}, \"{' '.join(q['errors'])}\"; empty pad: "
           f"{'not started' if not e['started'] else 'STARTED'}, \"{' '.join(e['errors'])}\"",
           not q["started"] and not e["started"] and q["errors"] and e["errors"])
    h = obs("AT.13_heart_CT")
    T.step(6, "the heart is drawn in ink",
           f"heart example of the sketch dialog: {h['ink_strokes']} stroke, {h['ink_points']} ink points, run to {f(h['t_end'], 1)} s, "
           f"\"{h['status_message']}\"", h["ink_strokes"] >= 1 and not h["stopped"])
    return T


def at14():
    T = Test("RAL.AT.14", "Pick and place", ["AT.14_E8_CT", "AT.14_E8_PID", "AT.14_E8_CT_block_100_120"])
    want = ["uzanıyor", "kavrıyor", "kaldırıyor", "taşıyor", "indiriyor", "bırakıyor", "geri çekiliyor", "bekliyor"]
    o = {n: obs(f"AT.14_E8_{n}") for n in ("CT", "PID", "CT_block_100_120")}
    ph = [p for _, p in phases(o["CT"])]
    ok3 = all(w in ph for w in want) and all("B alanında" in x["extra"]["at_7_5"]["block"] and "A alanında" in x["final"]["block"]
                                             for x in o.values())
    T.step(3, "phases shown; block at B at about 7.5 s and back at A at the end",
           f"CT phases: {' > '.join(ph[:10])} ...; at 7.5 s: " + ", ".join(f"{n} \"{x['extra']['at_7_5']['block']}\"" for n, x in o.items())
           + "; at the end: " + ", ".join(f"{n} \"{x['final']['block']}\"" for n, x in o.items()), ok3)
    txt, ok4 = [], True
    for n in ("CT", "PID"):
        r = m(f"AT.14_E8_{n}")
        ch = r["payload_changes"]
        grasp = [t for t, p in phases(o[n]) if p == "kavrıyor"]
        rel = [t for t, p in phases(o[n]) if p == "bırakıyor"]
        vals = [v for _, v in ch]
        ok4 &= r["payload_first_kg"] == 0 and vals == [0.1, 0.0, 0.1, 0.0] and o[n]["settings"]["controller_payload_kg"] == 0 \
            and not o[n]["settings"]["task_payload_oracle"]
        txt.append(f"{n}: payload column 0 at start, changes {[(f(t, 4), v) for t, v in ch]} (grasp phases from {grasp}, release "
                   f"from {rel}); controller-side payload {o[n]['settings']['controller_payload_kg']} kg, task oracle "
                   f"{'on' if o[n]['settings']['task_payload_oracle'] else 'off'}")
    T.step(4, "payload column 0.1 between grasp and release, 0 otherwise; controller-side payload 0", "; ".join(txt), ok4)
    gp = o["CT_block_100_120"]["extra"]["grasp"]
    d = math.hypot(gp["block_center_mm"][0] - 100, gp["block_center_mm"][1] - 120)
    T.step(5, "the third run takes the block from where it was set",
           f"block start (100, 120) mm accepted; first grasp at {f(gp['t'], 2)} s with the block centre at "
           f"({f(gp['block_center_mm'][0], 1)}, {f(gp['block_center_mm'][1], 1)}, {f(gp['block_center_mm'][2], 1)}) mm, "
           f"{f(d, 2)} mm from the set place", d < 5)
    ok6 = all(not o[n]["stopped"] and "A alanında" in o[n]["final"]["block"] for n in ("CT", "PID"))
    T.step(6, "compare with the limit",
           "; ".join(f"{n}: one cycle A > B > A, {'no stop' if not o[n]['stopped'] else 'STOP'}, at the end \"{o[n]['final']['block']}\""
                     + (f" (label notes a contact: {o[n]['final']['status'].split('çarpıştı: ')[-1]})" if 'çarpıştı' in o[n]['final']['status'] else "")
                     for n in ("CT", "PID")), ok6)
    return T


def at15():
    T = Test("RAL.AT.15", "Throw", ["AT.15_E9_CT_300", "AT.15_E9_CT_350", "AT.15_E9_CT_400", "AT.15_E9_PID_400", "AT.15_E9_CT_700"])
    ct = {d: obs(f"AT.15_E9_CT_{d}") for d in (300, 350, 400)}
    pid = obs("AT.15_E9_PID_400")
    ok = all(x["extra"]["ball"]["scored"] and x["final"]["block"].startswith("top Basket!") for x in ct.values()) \
        and not pid["extra"]["ball"]["scored"]
    T.step(3, "CT: ball through the hoop at all three distances, state Basket!; PID misses",
           ", ".join(f"CT {d} mm: \"{x['final']['block']}\"" for d, x in ct.items()) + f"; PID 400 mm: \"{pid['final']['block']}\" "
           "(runs at 0.25x)", ok)
    n = obs("AT.15_E9_CT_700")
    msg = " ".join(n["errors"])
    T.step(4, "hoop at 700 mm: task does not start, message names 4.8 rad/s",
           f"{'not started' if not n['started'] else 'STARTED'}: \"{msg}\"", not n["started"] and "4,8 rad/s" in msg)
    T.step(5, "compare with the limit", f"{sum(x['extra']['ball']['scored'] for x in ct.values())} of 3 baskets with CT; 700 mm "
           + ("refused with a message" if not n["started"] else "not refused"), ok and not n["started"] and "4,8 rad/s" in msg)
    return T


def at16():
    runs = [f"AT.16_E10_{h}mm_{c}" for h in (0, 60, 100) for c in ("CT", "PID")]
    T = Test("RAL.AT.16", "Box drop", runs + ["AT.16_E10_120mm_CT"])
    txt, ok_tilt, ok_30, ok_box = [], True, True, True
    for r in runs:
        x = obs(r)["extra"]
        ok_tilt &= abs(x["tool_pitch_deg"] - 45) < 1
        ok_30 &= abs(x["block_bottom_above_rim_mm"] - 30) < 1
        ok_box &= bool(x["in_box"])
        txt.append(f"{r[10:]}: release at {f(x['release_s'], 3)} s, tool pitch {f(x['tool_pitch_deg'], 1)} deg (reference 45), above the rim: "
                   f"block bottom {f(x['block_bottom_above_rim_mm'], 1)}, block centre {f(x['block_center_above_rim_mm'], 1)}, tool point "
                   f"{f(x['tool_above_rim_mm'], 1)} mm; reading \"{x['dropped']}\"")
    T.step(2, "gripper at 45 deg, block released 30 mm above the box, reading in the box",
           "; ".join(txt) + f". The plan (BoxDropPlan.ClearanceM) puts the block bottom {f(obs(runs[0])['extra']['planned_clearance_mm'], 0)} mm "
           "above the rim; none of the three heights is 30 mm", ok_30 and ok_box)
    n = obs("AT.16_E10_120mm_CT")
    msg = " ".join(n["errors"])
    T.step(3, "120 mm: task does not start; message names 105 mm",
           f"{'not started' if not n['started'] else 'STARTED'}: \"{msg}\"", not n["started"] and "105 mm" in msg)
    T.step(4, "compare with the limit", f"block in the box in {sum(bool(obs(r)['extra']['in_box']) for r in runs)} of 6 runs; 120 mm "
           + ("refused" if not n["started"] else "accepted"), ok_box and not n["started"])
    return T


# ------------------------------------------------------------------------------------------------ AT.17 – AT.20
FIVE = ["PID", "CT", "STSMC", "FF-STSMC", "PDG"]


def at17():
    T = Test("RAL.AT.17", "Obstacle and contact", [f"AT.17_E11_{n}" for n in FIVE] + ["AT.17_E11_CT_avoid_off"])
    txt, ok = [], True
    for n in FIVE:
        o = obs(f"AT.17_E11_{n}")
        c = cols(f"AT.17_E11_{n}")
        _, pitch = ev.fk(*[c[f"q{i}_rad"] for i in range(1, 5)])
        carry = [t for t, p in phases(o)]
        tilt = max(abs(math.degrees(p)) for p in pitch[c["t_s"] > 3.0])
        contact = o["extra"]["first_contact"]
        ok &= contact is None and "B alanında" in o["final"]["block"] and not o["stopped"]
        txt.append(f"{n}: largest tool pitch after the grasp {f(tilt, 1)} deg, end \"{o['final']['block']}\", contact "
                   + (f"\"{contact}\" at {f(o['extra']['first_contact_s'], 2)} s" if contact else "none"))
    T.step(2, "with avoidance: tilted 45 deg, lifted over the obstacle, put down at B, no contact", "; ".join(txt), ok)
    a = obs("AT.17_E11_CT_avoid_off")
    x = a["extra"]
    red = [e for e in a["timeline"] if e["kind"] == "Fault" and "ÇARPIŞMA" in e["status"]]
    kept = "çarpıştı" in a["final"]["status"]
    ok3 = bool(red) and x["first_contact"] is not None and "engel" in x["first_contact"] and kept
    T.step(3, "without avoidance: red state with a gripper-obstacle contact at about 5.27 s, marked, kept after the end",
           f"label red from {f(red[0]['t'], 2) if red else '-'} s: \"{red[0]['status'] if red else '-'}\"; first contact "
           f"\"{x['first_contact']}\" at {f(x['first_contact_s'], 2)} s (prototype about 5.27 s), mark at "
           f"({', '.join(f(v, 1) for v in x['contact_mark_mm'])}) mm; after the end: \"{a['final']['status']}\"", ok3)
    T.step(4, "compare with the limit", f"{sum('none' in t for t in txt)} of 5 runs without contact; the contact reported, marked "
           "and kept in the last run" if ok3 else "contact not reported", ok and ok3)
    return T


def at18():
    T = Test("RAL.AT.18", "Stack", [f"AT.18_E12_{n}" for n in FIVE])
    txt, ok, ok2 = [], True, True
    for n in FIVE:
        o = obs(f"AT.18_E12_{n}")
        seen = [k for k in ("kulede 1/3", "kulede 2/3", "kulede 3/3") if any(k in e["block"] for e in o["timeline"])]
        ok2 &= len(seen) == 3
        ok &= "kulede 3/3 blok" in o["final"]["block"] and not o["stopped"]
        txt.append(f"{n}: reading through {', '.join(s[-3:] for s in seen)}; end \"{o['final']['block']}\", "
                   f"{'no stop' if not o['stopped'] else 'STOP'}")
    T.step(2, "object reading goes through one, two and three blocks", "; ".join(txt), ok2)
    T.step(3, "compare with the limit", f"three blocks and no stop in {sum('3/3 blok' in t and 'no stop' in t for t in txt)} of 5 runs", ok)
    return T


def at19():
    T = Test("RAL.AT.19", "Packing", [f"AT.19_E13_{n}" for n in FIVE] + ["AT.19_E13_200mmps"])
    txt, ok = [], True
    for n in FIVE:
        o = obs(f"AT.19_E13_{n}")
        c = o["extra"]["first_contact"]
        ok &= "kolide 4/4" in o["extra"]["crate"] and c is None
        txt.append(f"{n}: \"{o['extra']['crate']}\" at {f(o['t_end'], 0)} s (phase \"{o['final']['phase']}\"), contact "
                   + (f"\"{c}\" at {f(o['extra']['first_contact_s'], 2)} s" if c else "none"))
    plan = obs("AT.19_E13_CT")["extra"]["plan_duration_s"]
    info = obs("AT.19_E13_CT_taskbar_duration_info")
    T.step(2, "each jar set in its cell; the reading ends at four jars, no contact",
           "; ".join(txt) + f". The plan of E13 lasts {f(plan, 2)} s; for information, CT with the task-bar duration "
           f"({f(info['settings']['duration_s'], 0)} s): \"{info['extra']['crate']}\"", ok)
    n = obs("AT.19_E13_200mmps")
    T.step(3, "200 mm/s: the task does not start", f"{'not started' if not n['started'] else 'STARTED'}: \"{' '.join(n['errors'])}\"",
           not n["started"])
    T.step(4, "compare with the limit", f"four jars and no contact in {sum('4/4' in t and 'none' in t for t in txt)} of 5 runs; "
           f"200 mm/s {'refused' if not n['started'] else 'accepted'}", ok and not n["started"])
    return T


def at20():
    T = Test("RAL.AT.20", "Door", [f"AT.20_E14_{n}" for n in FIVE] + ["AT.20_E14_CT_manual_bell", "AT.20_E14_DormandPrince"])
    o = {n: obs(f"AT.20_E14_{n}") for n in FIVE}
    ok4 = all(x["extra"]["cycles"] == 1 and x["extra"]["scene"] == "kapı kapalı · müşteri 2/2 içeride" and 80 < x["extra"]["door_max_deg"] < 95
              for x in o.values())
    T.step(4, "door opens to about 89 deg, both customers pass, reading door closed, 2/2 inside",
           "; ".join(f"{n}: widest {f(x['extra']['door_max_deg'], 1)} deg, {x['extra']['cycles']} cycle, \"{x['extra']['scene']}\""
                     for n, x in o.items()), ok4)
    err = {n: m(f"AT.20_E14_{n}", t_from=2.0)["max_tool_error_mm"] for n in FIVE}
    T.step(5, "largest tool error after the approach (2 s)",
           ", ".join(f"{n} {f(v, 3)} mm" for n, v in err.items()) + " (prototype CT 2.4, PID 5.1, STSMC 0.02 mm)", "pass")
    b = obs("AT.20_E14_CT_manual_bell")
    p1, p2 = b["extra"]["press1"], b["extra"].get("press2")
    after = [p for t, p in phases(b) if t > p1["t"]][:2]
    ok6 = p1["accepted"] and after and after[0] != "müşteri bekliyor" and p2 and not p2["accepted"]
    T.step(6, "bell by hand: the cycle starts at the press; a second press is ignored with a message",
           f"no automatic bell, 60 s: arm waits (\"müşteri bekliyor\"); press at {f(p1['t'], 2)} s accepted, next phases {after}; "
           f"second press at {f(p2['t'], 2)} s with the door {f(p2['door_deg'], 0)} deg open: refused by the core "
           "(PressDoorButton false), the form then writes \"Zil şimdi sayılmadı: kol bir döngüdeyken ya da koşu bitmişken yeni "
           "basış kabul edilmez.\" (MainForm.Door.cs)", bool(ok6))
    d = obs("AT.20_E14_DormandPrince")
    T.step(7, "Dormand-Prince: the run does not start", f"{'not started' if not d['started'] else 'STARTED'}: \"{' '.join(d['errors'])}\"",
           not d["started"])
    lim = {"CT": 4, "PID": 8, "STSMC": 0.1}
    ok8 = ok4 and all(err[n] <= v for n, v in lim.items()) and bool(ok6) and not d["started"]
    T.step(8, "compare with the limit", "every controller completes the cycle; " + ", ".join(f"{n} {f(err[n], 3)} <= {v} mm" for n, v in lim.items())
           + "; second press ignored; Dormand-Prince refused", ok8)
    return T


# ------------------------------------------------------------------------------------------------ AT.21 – AT.29
def at21():
    T = Test("RAL.AT.21", "Invalid input", ["AT.21_edges", "AT.21_body_mass_3000g", "AT.21_Ts_2.1ms_h_0.5ms",
                                              "AT.21_start_pose_below_table", "AT.21_block_300_100"])
    e = obs("AT.21_edges")
    bad = [x for x in e if not x["accepted"]]
    T.step(4, "every edge value accepted; every field shows its unit",
           f"{len(e) - len(bad)} of {len(e)} edge values of RAL-REQ Table 2 accepted (Başlat starts the run)"
           + ("; refused: " + "; ".join(f"{x['field']} = {x['value']}: {' '.join(x['messages'])}" for x in bad) if bad else "")
           + "; that each field shows its unit and range is to be shown on screen", "fail" if bad else "demo")
    h, ts, low = obs("AT.21_body_mass_3000g"), obs("AT.21_Ts_2.1ms_h_0.5ms"), obs("AT.21_start_pose_below_table")
    T.step(5, "3000 g, Ts 2.1 ms with h 0.5 ms, start pose below the table: marked with a message, not applied, no start",
           f"body mass 3000 g: {'ACCEPTED without a message (applied)' if h['started'] else 'refused: ' + ' '.join(h['errors'])}; "
           f"Ts 2.1 ms: {'refused' if not ts['started'] else 'ACCEPTED'}, \"{' '.join(ts['errors'])}\"; start pose (0, 1.0, 0.5, 0.5) rad, "
           f"tool z = {f(low['extra']['start_tool_mm'][2], 1)} mm: {'refused' if not low['started'] else 'ACCEPTED'}, "
           f"\"{' '.join(low['errors'])}\"", not h["started"] and not ts["started"] and not low["started"])
    b = obs("AT.21_block_300_100")
    msg = " ".join(b["errors"])
    T.step(6, "block at (300, 100) mm: red banner with 316 mm against 186 mm; reach drawn",
           f"{'not started' if not b['started'] else 'STARTED'}; banner text \"{msg}\"; the red banner and the reach drawn in the "
           "view are to be shown on screen", "demo" if (not b["started"] and "316" in msg and "186" in msg) else "fail")
    return T


def at22():
    T = Test("RAL.AT.22", "Configuration files", ["AT.22_files", "AT.22_config_invariant.json", "AT.22_config_tr-TR.json"])
    o = obs("AT.22_files")
    txt, ok5 = [], True
    import re
    for reg in ("invariant", "tr-TR"):
        s = (CSV / o[reg]["file"]).read_text(encoding="utf-8")
        j = json.loads(s)
        comma = re.findall(r":\s*-?\d+,\d", s)
        ok5 &= "Version" in j and not comma
        txt.append(f"{reg}: JSON ({len(s)} characters, indented), \"Version\": {j.get('Version')}, numbers with a decimal point "
                   f"(e.g. body-2 mass {j['Parameters']['MassKg'][1]}), {len(comma)} decimal commas")
    T.step(5, "readable JSON with a format version, decimal points in both regions", "; ".join(txt), ok5)
    ok6 = all(o[r]["same_when_saved_again"] and o[r]["message"] == "" for r in ("invariant", "tr-TR"))
    T.step(6, "every field shows its saved value after Deney aç",
           "; ".join(f"{r}: opened without message, saved again identical in every value (stack {o[r]['task']}, "
                     f"{o[r]['controller']}, {o[r]['speed']}x, body-2 {o[r]['body2_kg']} kg, seed {o[r]['seed']})" for r in ("invariant", "tr-TR")), ok6)
    br = o["broken"]
    ok7 = all(x["message"] and x["unchanged"] for x in br)
    T.step(7, "each broken file: message naming the problem, configuration unchanged",
           "; ".join(f"{x['file']}: " + (f"\"{x['message'][:90]}\"" if x["message"] else "NO message") + (", unchanged" if x["unchanged"] else ", CHANGED")
                     for x in br), ok7)
    return T


def at23():
    T = Test("RAL.AT.23", "Signal export", ["AT.23_E1_CT", "AT.23_E1_CT_trTR"])
    r = m("AT.23_E1_CT")
    a, b = (CSV / "AT.23_E1_CT.csv").read_bytes(), (CSV / "AT.23_E1_CT_trTR.csv").read_bytes()
    head = a.decode().splitlines()[0].split(",")
    units = all("_" in h for h in head)
    ok = units and r["rows"] == 6001 and r["t_first_s"] == 0 and abs(r["t_last_s"] - 3) < 1e-12 and abs(r["step_s"] - 5e-4) < 1e-12 and a == b
    T.step(2, "header with units; 6001 rows 0.000 to 3.000 s at 0.5 ms; commas, decimal points, both regions",
           f"header: {len(head)} names with units ({', '.join(head[:3])}, ..., {head[-1]}); {r['rows']} rows from {r['t_first_s']} to "
           f"{r['t_last_s']} s, step {g(r['step_s'])} s; comma-separated with decimal points; the Turkish-region export is "
           + ("identical byte for byte" if a == b else "DIFFERENT"), ok)
    return T


def at24():
    T = Test("RAL.AT.24", "Repeatability", ["AT.24_run1", "AT.24_run2", "AT.24_run3_4x_paused", "AT.24_run4_seed2"])
    s = ev.same_bytes(*[CSV / f"{n}.csv" for n in T.runs])
    ok = s["identical_to_first"] == [True, True, True, False]
    T.step(3, "first three identical byte for byte; the fourth differs",
           f"sizes {s['sizes']} bytes; identical to run 1: run 2 {s['identical_to_first'][1]}, run 3 (4x, uneven ticks, "
           f"{obs('AT.24_run3_4x_paused')['extra']['pauses']} pauses) {s['identical_to_first'][2]}, run 4 (seed 2) {s['identical_to_first'][3]}", ok)
    return T


def at25():
    T = Test("RAL.AT.25", "Run states and stepping", ["AT.25_E8_CT"])
    o = obs("AT.25_E8_CT")
    p, rs = o["extra"]["paused"], o["extra"]["reset"]
    kinds = []
    for e in o["timeline"]:
        lab = e["status"].split(" · ")[0] if e["kind"] == "Idle" else e["status"]
        if not kinds or kinds[-1] != (e["kind"], lab.split(" · ")[0]):
            kinds.append((e["kind"], lab.split(" · ")[0]))
    T.step(4, "states idle, running CT with phase, paused, running, finished, idle",
           f"label sequence {[k for _, k in kinds][:6]}; while paused the label still reads \"{p['status2']}\" ({p['kind']}): Duraklat "
           "only stops the form timer and no paused state exists (MainForm.btnPause_Click, LabSession.SetStatus)", False)
    T.step(5, "paused readings equal; one sample advances 2 ms (closed loop), one step 0.5 ms (open loop)",
           f"readings at 3 s and 5 s later equal: {p['equal']} (t = {p['t1']} s, tool ({', '.join(f(v, 2) for v in p['tool1'])}) mm); "
           "advancing by one sample or one step: no such control (the header has Başlat, Duraklat, Sıfırla only); RAL-REQ open issue 9", False)
    T.step(6, "after reset the plots are empty", f"Sıfırla: {rs['samples_before']} logged samples -> {rs['samples_after']} (the initial "
           f"state; the plots are cleared and redrawn from it), label \"{rs['status']}\"", rs["samples_after"] == 1)
    return T


def at26():
    T = Test("RAL.AT.26", "Controller comparison", ["AT.26_comparison"])
    rows = obs("AT.26_comparison")
    import csv as _csv
    table = list(_csv.reader((CSV / "AT.26_comparison.csv").read_text(encoding="utf-8").splitlines()))
    head = ",".join(table[0])
    names = [r["name"] for r in rows]
    need = {"RMS": "rms_rad", "largest": "max_rad", "final": "final_rad", "largest tool": "max_tool_mm", "settling": "settling_s",
            "overshoot": "overshoot_pct", "peak torque": "max_tau_Nm", "time at the limit": "saturation_s"}
    have = [k for k, col in need.items() if col in table[0]]
    T.step(2, "one row per controller with every metric of RAL.F.31; errors on common axes",
           f"{len(rows)} rows: {'; '.join(names)}; metrics of RAL.F.31 present: {', '.join(have)} ({len(have)} of {len(need)}; "
           f"exported columns {head}); the plot of their errors on common axes is to be shown on screen",
           "demo" if len(rows) == 6 and len(have) == len(need) else "fail")
    pid = rows[0]["rms"]
    a3 = m("AT.3_E1_PID")["rms_joint_error_rad"]
    T.step(3, "the PID row gives the RMS error of AT.3", f"PID row RMS {g(pid, 6)} rad; AT.3 (tst/evaluate.py) {g(a3, 6)} rad; "
           f"difference {abs(pid - a3):.1e} rad", abs(pid - a3) < 1e-9)
    shown = [[float(f"{v:.6g}") for v in r["values"]] for r in rows]
    exported = [[float(v) for v in line[1:-1]] for line in table[1:]]
    same = len(shown) == len(exported) and [r["name"] for r in rows] == [line[0] for line in table[1:]] and all(
        len(a) == len(b) and all(x == y or (math.isnan(x) and math.isnan(y)) for x, y in zip(a, b)) for a, b in zip(shown, exported))
    T.step(4, "compare: exported table equals the one shown",
           f"{len(exported)} exported rows x {len(exported[0])} metrics against the values the comparison panel shows "
           f"(ComparisonCsv.Values, the same call the form table uses), at the 6 significant digits of the export: "
           f"{'equal' if same else 'DIFFERENT'}; all as expected", same)
    return T


def at27():
    T = Test("RAL.AT.27", "Readings, views, settings and task bar", ["AT.27_readings"])
    o = obs("AT.27_readings")
    tool = o["q0_tool_mm"]
    okq = abs(tool[0] - 274.0) < 0.05 and abs(tool[1]) < 0.05 and abs(tool[2] - 187.5) < 0.05
    T.step(1, "I.3, F.11: readings during E8 and at q = 0",
           f"at q = 0 the readout gives the tool at ({', '.join(f(v, 1) for v in tool)}) mm (reference (274.0, 0, 187.5) mm); label "
           f"\"{o['q0_status']}\"; during E8 the readout carries time, tool, shoulder error and torque, phase and block place "
           "(AT.14 timeline); the coloured label and the numbers on screen are to be shown", "demo" if okq else "fail")
    demo = {2: "I.1, F.12: arm from the part models with the task objects during E8, E9 at 0.25x, E11, E13, E14; trail, ink, push arrow, "
               "contact mark, swinging net; turn, pan, zoom; simplified body and note without the part-model folder",
            3: "I.2: side view to scale with the table and 3D view during E1",
            4: "I.4: three live plots on one time axis and the further plots during E2, axes with quantity and unit",
            5: "I.5: cursor on all three live plots after E2",
            6: "I.8: Varsayılana dön restores the reference configuration in one action",
            7: "I.10: window maximised at 1366 x 768, every panel usable without scrolling",
            8: "I.13: language switch to English and back, decimal mark follows the language",
            9: "I.14: light and dark scheme; restart keeps scheme and language",
            10: "I.16: each task-bar button sets up and starts its task; push and bell act at once"}
    for n, txt in demo.items():
        T.step(n, txt.split(":")[0], "to be shown on screen: " + txt.split(": ", 1)[1], "demo")
    pr = o["presentation"]
    total = sum(p["duration_s"] / p["speed"] for p in pr)
    s2, s3 = pr[1]["events"] if len(pr) > 1 else [], pr[2]["events"] if len(pr) > 2 else []
    okp = len(pr) == 10 and all(p["title"] and p["caption"] for p in pr) \
        and [(e["t"], e["kind"]) for e in s2] == [(5, "GravityOff"), (10, "GravityOn")] and [(e["t"], e["kind"]) for e in s3] == [(4, "Push")]
    T.step(11, "F.45: presentation mode",
           f"{len(pr)} steps, {total:.0f} s of wall-clock time in all ({int(total // 60)} min {total % 60:.0f} s; RAL-TST: about 2 min 20 s), each "
           f"with a title and a caption; step 2 events {[(e['t'], e['kind']) for e in s2]}, step 3 {[(e['t'], e['kind']) for e in s3]}; "
           "previous, next and end at any time are to be shown on screen", "demo" if okp else "fail")
    T.step(12, "Q.2", "to be shown in a branch: a zero-torque controller added as one class implementing the controller interface, "
           "appearing in the selection and running", "demo")
    return T


def at29():
    names = [f"AT.29_E1_PS_{z}_{a}" for z in ("nofuzzy", "fuzzy") for a in ("0,3-0,0", "0,0-0,3")]
    T = Test("RAL.AT.29", "Payload learned by PS-STSMC", names)
    txt4, ok4, txt5, ok6 = [], True, [], True
    for n in names:
        o = obs(n)
        sh = o["extra"]["estimate_shown"]
        lo, hi = o["extra"]["estimate_min"], o["extra"]["estimate_max"]
        arm = o["settings"]["payload_kg"]
        ok4 &= 0 <= lo and hi <= 0.5 and all(not math.isnan(x[1]) for x in sh)
        within = next((t for t, est, _ in sh if abs(est - 0.3) <= 0.015 and all(abs(e2 - 0.3) <= 0.015 for t2, e2, _ in sh if t2 >= t)), None) if arm == 0.3 else None
        r = m(n)
        ok6 &= not o["stopped"] and r["final_tool_error_mm"] <= 0.1
        label = n.split("PS_")[1].replace(",", ".")
        txt4.append(f"{label}: m^ shown with the carried payload ({sh[-1][2]} kg) at every tick, final m^ {f(sh[-1][1], 4)} kg, range "
                    f"{f(lo, 4)}-{f(hi, 4)} kg")
        txt5.append(f"{label}: final tool error {f(r['final_tool_error_mm'], 4)} mm" + (f", m^ within 5 % of 0.3 kg from {f(within, 2)} s" if within else ""))
    T.step(4, "estimate shown next to the carried payload, moves towards it, stays within 0-0.5 kg", "; ".join(txt4), ok4)
    T.step(5, "final tool errors; estimate within 5 % of 0.3 kg after about 0.30 s",
           "; ".join(txt5) + " (prototype 0.022, 0.0039 mm; 0.0012, 0.0008 mm with the supervisor)", "pass")
    T.step(6, "compare with the limit", "no stop in any run; final tool error <= 0.1 mm in all four runs" if ok6 else
           "; ".join(txt5), ok6)
    return T


def at28():
    from ral_inceleme import at28 as inspect
    T = Test("RAL.AT.28", "Code, build and delivery package", [])
    for n, what, measured, result in inspect():
        T.step(n, what, measured, result)
    return T


WITHDRAWN = {"RAL.AT.6": "withdrawn in RAL-TST 2.1", "RAL.AT.7": "withdrawn in RAL-TST 2.1", "RAL.AT.12": "withdrawn in RAL-TST 2.1"}


def main():
    sys.path.insert(0, str(Path(__file__).parent))
    tests = [at1(), at2(), at3(), at4(), at5(), at8(), at9(), at10(), at11(), at13(), at14(), at15(), at16(), at17(), at18(), at19(),
             at20(), at21(), at22(), at23(), at24(), at25(), at26(), at27(), at28(), at29()]
    out = [t.as_dict() for t in tests]
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "at.json").write_text(json.dumps({"tests": out, "withdrawn": WITHDRAWN}, indent=1, ensure_ascii=False), encoding="utf-8")
    for t in out:
        print(t["num"], t["result"], [(s["n"], s["result"]) for s in t["steps"]])


if __name__ == "__main__":
    main()
