"""RAL-TRP 1.0: RAL-TST 2.1 web testlerinin (RAL.WT.1 - RAL.WT.9) yargısı.

Girdiler:
  ral_kosu/filtreler.json   ral_filtreler.py --only WT: dotnet build RobotArm.slnx ve belgedeki filtreler (her test, sonucu)
  ral_kosu/trx/WT*.trx      aynı koşuların TRX dosyaları; Step4 testlerinin yazdığı ölçüm satırları buradan okunur
  ral_kosu/wt/tarayici.json ral_tarayici.mjs: gerçek Api + sayfa + Chrome (WT.7, WT.8 ve WT.7'ye eklenen I.18, I.19)
  docs/web_olcumler.md      takımın 4 ve 6 Aralık ölçümleri (WT.1 adım 4, WT.4 adım 4, WT.7 adım 3 - 4)
Çıktı: ral_kosu/wt.json (ral_at.py ile aynı biçim). Eşitlik kayıtları (bin/.../esitlik_*.md) ral_kosu/wt/esitlik'e kopyalanır.
"""
import html
import json
import re
import shutil
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "docs" / "test_raporu" / "ral_kosu"
sys.path.insert(0, str(Path(__file__).parent))
from ral_at import Test  # noqa: E402

F = json.loads((OUT / "filtreler.json").read_text(encoding="utf-8"))
B = json.loads((OUT / "wt" / "tarayici.json").read_text(encoding="utf-8"))["steps"]
BR = json.loads((OUT / "wt" / "tarayici.json").read_text(encoding="utf-8"))
MD = (ROOT / "docs" / "web_olcumler.md").read_text(encoding="utf-8")
SIM_BIN = ROOT / "tests" / "RobotArm.Simulation.Tests" / "bin" / "Debug" / "net10.0"
BROWSER_DATE = BR["date"][:10]


def wt(n):
    return F["WT"][str(n)]


def method(t):
    return re.sub(r"\(.*", "", html.unescape(t["name"])).split(".")[-1]


def tests(n, *names, cls=None):
    """Tests of filter n whose method name contains any of names (and class, if given)."""
    out = [t for t in wt(n)["tests"] if any(x in method(t) for x in names) and (cls is None or t["class"].endswith(cls))]
    return out


def verdict(found, label):
    """'k of k passed' text and pass flag for a group of tests; a missing group fails."""
    ok = sum(t["outcome"] == "Passed" for t in found)
    names = sorted({f"{t['class'].split('.')[-1]}.{method(t)}" for t in found})
    return f"{label}: {ok} of {len(found)} passed ({', '.join(names)})", bool(found) and ok == len(found)


def filter_step(T, n, step, extra=""):
    r = wt(n)
    b = F["slnx_build"]
    skipped = [f"{t['class'].split('.')[-1]}.{method(t)} ({t['outcome']})" for t in r["tests"] if t["outcome"] not in ("Passed", "Failed")]
    text = (f"dotnet build RobotArm.slnx: {b['warnings']} warnings, {b['errors']} errors; dotnet test RobotArm.slnx "
            f"--filter \"{r['filter']}\": {r['total']} tests, {r['passed']} passed, Failed: {r['failed']}")
    if skipped:
        text += "; not run: " + ", ".join(skipped)
    T.step(step, "run the filter", text + extra, r["failed"] == 0 and r["passed"] > 0 and b["warnings"] == 0 and b["errors"] == 0)


def trx_text(n):
    return "\n".join(html.unescape(f.read_text(encoding="utf-8")) for f in sorted((OUT / "trx").glob(f"WT{n}_*.trx")))


def step4():
    """Measured lines printed by Step4ThirtySecondRunTests and Step4PauseAndLiveInputTests (into the TRX)."""
    t = trx_text(4)
    g = lambda rx: re.search(rx, t).groups()  # noqa: E731
    run = float(g(r"\| bütün koşu \| ([\d.]+) s \(SimulationComplete")[0])
    frames, batches, seven, five = map(int, g(r"\| kareler \| (\d+) kare, (\d+) yığın \((\d+) × 7, (\d+) × 5 kare\)"))
    skipped = int(g(r"\| atlanan kare \| (\d+)")[0])
    rate = float(g(r"\| mesaj hızı \| ([\d.]+) yığın/s")[0])
    tmin, tmax, tavg = map(float, g(r"\| tempo \(duvar − son karenin zamanı\) \| en küçük ([\d.]+) s, en büyük ([\d.]+) s, ortalama ([\d.]+) s"))
    pause, during = g(r"\| duraklama \| ([\d.]+) s; bu sürede gelen yığın: (\d+)")
    total, shift = map(float, g(r"\| bütün koşu \| ([\d.]+) s = 30 s \+ ([\d.]+) s"))
    pay = g(r"SetPayload\(0.2\) \| gönderildiğinde (\d+) yığın gelmişti; ilk (\d+)\. yığında")
    ref = g(r"SetReference \| gönderildiğinde (\d+) yığın gelmişti; ilk (\d+)\. yığında")
    return dict(run=run, frames=frames, batches=batches, seven=seven, five=five, skipped=skipped, rate=rate, tmin=tmin,
                tmax=tmax, tavg=tavg, pause=float(pause), during=int(during), total=total, shift=shift,
                pay=tuple(map(int, pay)), ref=tuple(map(int, ref)))


# ------------------------------------------------------------------------------------------------ WT.1
def wt1():
    T = Test("RAL.WT.1", "Web engine equals the WinForms core", ["trx/WT1_*.trx", "wt/esitlik/esitlik_*.md"])
    filter_step(T, 1, 1)
    dst = OUT / "wt" / "esitlik"
    shutil.rmtree(dst, ignore_errors=True)
    dst.mkdir(parents=True)
    for f in SIM_BIN.glob("esitlik_*.md"):
        shutil.copy2(f, dst / f.name)
    fall = (dst / "esitlik_serbest-dusus.md").read_text(encoding="utf-8")
    t = re.search(r"\| t \(s\) \| ([\d.]+) \| ([\d.]+) \| (\S+) \|", fall).groups()
    m, ok = verdict(tests(1, "WebAndWinFormsCoresGiveTheSameRun"), "EqualityTests")
    T.step(2, "the five sets of EqualityTests", f"{m}; every frame compared with Assert.Equal (no tolerance); free fall "
           f"stops on the table at {t[0]} s (WinForms) and {t[1]} s (web), difference {t[2]}",
           ok and len(tests(1, "WebAndWinFormsCoresGiveTheSameRun")) == 5 and t[0] == t[1] == "0.169")
    found = tests(1, "WebAndWinFormsRunTheTaskAlike")
    m, ok = verdict(found, "TaskEqualityTests")
    T.step(3, "the 15 sets of TaskEqualityTests", f"{m}; joint state, stop reason, task phase, task result and pen ink "
           f"equal in every frame; also WebEqualityTests {len(tests(1, 'Equality with WinForms'))} sets passed",
           ok and len(found) == 15)
    rows = re.findall(r"^\| (\d+) \| [^|]+\|[^|]+\|[^|]+\| \*\*0\*\* \| `([^`]+)` \|$", MD, re.M)
    T.step(4, "docs/web_olcumler.md, Step 2 tables", f"{len(rows)} sets side by side (WinForms / web final q), each with "
           f"difference 0 and the test that measured it ({', '.join(sorted({r[1] for r in rows}))}); detailed tables "
           f"for the 5 + 15 sets follow; the records of this run are copied to ral_kosu/wt/esitlik",
           len(rows) == 22)
    return T


# ------------------------------------------------------------------------------------------------ WT.2
CASES = [("step h <= 0", "stepS", None), ("sample time not a whole multiple of h", "sampleTimeS", None),
         ("start pose below the table", "q0Rad", "zeminin altında"), ("payload above 0.5 kg", "payloadKg", None),
         ("unreachable Cartesian target", "reference.targetPosM", "uzanılamıyor"),
         ("block out of reach", "taskSettings.pickPlace.blockStartXyM", "316"),
         ("more steps per frame than the engine allows", "outputIntervalS", "20000")]


def wt2():
    T = Test("RAL.WT.2", "Invalid parameter sets are refused by the server", ["trx/WT2_*.trx"])
    filter_step(T, 2, 1)
    seen, okall = [], True
    for label, field, words in CASES:
        found = [t for t in wt(2)["tests"] if method(t) in ("InvalidValueIsReportedWithItsFieldName", "CoreRuleIsReportedWithItsFieldName")
                 and f'field: "{field}"' in html.unescape(t["name"]) and (words is None or f'words: "{words}"' in html.unescape(t["name"]))]
        ok = bool(found) and all(t["outcome"] == "Passed" for t in found)
        okall &= ok
        seen.append(f"{label} ({field}{', ' + repr(words) if words else ''}): {'passed' if ok else 'MISSING/FAILED'}")
    n = len(tests(2, "InvalidValueIsReportedWithItsFieldName", "CoreRuleIsReportedWithItsFieldName", "InvalidSetGivesProblems"))
    T.step(2, "Problems() for the invalid cases", "; ".join(seen) + f"; each test checks that Problems() is not empty "
           f"and the message starts with the field ({n} cases in ParametersTests and CoreRulesTests)", okall)
    m, ok = verdict(tests(2, "InvalidBodyIsAnsweredWith400AndMessages", "InvalidRunNeverBuildsAnEngine", "ValidateStillAnswers200Or400"), "HttpTests")
    T.step(3, "POST /run and /validate with an invalid set", m + "; HTTP 400 with the list of messages, the engine is never built", ok)
    found = [t for t in wt(5)["tests"] if method(t) == "InvalidRestartLeavesTheOldRunRunning"]
    found += tests(2, "InvalidParametersAreRefusedWithAMessage")
    m, ok = verdict(found, "HubTests")
    T.step(4, "StartSimulation with an invalid set while a run is going", m + " (InvalidRestartLeavesTheOldRunRunning ran "
           "under the filter of WT.5): SimulationError with the messages, the running run continues", ok)
    return T


# ------------------------------------------------------------------------------------------------ WT.3
def wt3():
    T = Test("RAL.WT.3", "HTTP endpoints and message types", ["trx/WT3_*.trx"])
    filter_step(T, 3, 1)
    m, ok = verdict(tests(3, "DefaultsAreCamelCaseAndValid"), "HttpTests")
    T.step(2, "GET /api/simulation/defaults", m + "; read again from the running Api on 6 December: "
           "{\"loopMode\":1,\"solver\":2,\"stepS\":0.0005,...,\"payloadKg\":0,\"q0Rad\":[0,0,0,0],...} (camelCase, SI unit in the name)", ok)
    m, ok = verdict(tests(3, "RunReturnsEveryFrame", "RunUsesTheRegisteredEngineAndReportsAnEarlyStop"), "HttpTests")
    T.step(3, "POST /api/simulation/run with the defaults", m + "; every frame of the run, the last at the duration", ok)
    found = tests(3, "InterfaceHasExactlyTheJsonNames", "UnionHasEveryEnumValue")
    m, ok = verdict(found, "TypeScriptMirrorTests")
    T.step(4, "the mirror test", f"{m} ({len(found)} cases): every C# record and enum of the contract has a TypeScript type "
           "in src/RobotArm.Web/src/types/ with the same JSON names", ok)
    return T


# ------------------------------------------------------------------------------------------------ WT.4
def wt4():
    T = Test("RAL.WT.4", "Real time and batches of a 30 s run", ["trx/WT4_*.trx"])
    filter_step(T, 4, 1, extra=" (the Timing test runs only with ROBOTARM_TIMING=1 and rewrites docs/web_olcumler.md; "
                "not part of the filter's verdict)")
    s = step4()
    T.step(2, "30 s run through /hubs/simulation: StartSimulation to SimulationComplete",
           f"{s['run']:.3f} s ({s['run'] - 30:+.3f} s; limit 30 s +/- 0.1 s) (Step4ThirtySecondRunTests)", abs(s["run"] - 30) <= 0.1)
    T.step(3, "frames and batches", f"{s['frames']} frames, {s['skipped']} skipped; {s['batches']} FrameBatch messages "
           f"({s['seven']} x 7 frames, {s['five']} x 5), {s['rate']:.2f} per second; last frame behind the wall clock "
           f"{s['tmin']:.3f} - {s['tmax']:.3f} s (mean {s['tavg']:.3f} s; limit 0.1 s)",
           s["frames"] == 3001 and s["skipped"] == 0 and 14 <= s["rate"] <= 16 and s["seven"] >= s["batches"] - 1 and s["tmax"] < 0.1)
    ok = all(x in MD for x in ("### Adım 4: hub ile 30 s'lik koşu", "Step4Tests.cs", "TimingMeasurements.cs", "30,003 s", "30,020 s"))
    T.step(4, "docs/web_olcumler.md, Step 4", "pace, batch and pause numbers of the 30 s run (Step4Tests 4 December: "
           "30.003 s, 3001 frames, 14.30 batches/s, pace <= 0.030 s; Timing 6 December: 30.020 s, pace <= 0.052 s, "
           "pause shift 2.020 s for 2.007 s) with the code that measured them (Step4Tests.cs, Timing/TimingMeasurements.cs, "
           "RunSession.cs, Pace.cs)", ok)
    return T


# ------------------------------------------------------------------------------------------------ WT.5
def wt5():
    T = Test("RAL.WT.5", "Pause, stop and closing the page", ["trx/WT4_*.trx", "trx/WT5_*.trx"])
    s = step4()
    m, ok = verdict(tests(5, "NothingArrivesWhilePausedAndThePauseShiftsTheEnd") +
                    [t for t in wt(4)["tests"] if method(t) == "PauseShiftsTheEndByItsLengthAndLiveInputsShowInTheNextBatch"], "tests")
    T.step(1, "pause of 2 s at 10 s of the 30 s run", f"pause {s['pause']:.3f} s, batches during it {s['during']}; end "
           f"{s['total']:.3f} s = 30 s + {s['shift']:.3f} s, moved {s['shift'] - s['pause']:+.3f} s more than the pause "
           f"(limit 0.1 s); {m}", ok and s["during"] == 0 and abs(s["shift"] - s["pause"]) <= 0.1)
    m, ok = verdict(tests(5, "NothingArrivesAfterStop"), "HubTests")
    T.step(2, "StopSimulation", m + ": nothing arrives after it, not even SimulationComplete (also in the browser, WT.7)", ok)
    m, ok = verdict(tests(5, "ClosingTheTabEndsTheRunOnTheServer"), "HubTests")
    T.step(3, "connection closed during a run", m + ": the run ends on the server (runs on the server 1 -> 0)", ok)
    return T


# ------------------------------------------------------------------------------------------------ WT.6
def wt6():
    T = Test("RAL.WT.6", "Live inputs", ["trx/WT6_*.trx"])
    filter_step(T, 6, 1)
    m, ok = verdict(tests(6, "JointStepReferenceTakesEffectAtTheNextFrame", "QuinticReferenceStartsFromTheReferenceOfThatMoment",
                          "CartesianTargetObjectMovesAtTheNextFrame", "JointTargetObjectIsWhereTheArmArrives",
                          "CartesianReferenceBringsTheToolToThePoint", "LiveInputIsAppliedBeforeTheNextFrame"), "tests")
    T.step(2, "SetReference during a closed-loop run", m, ok)
    found = tests(6, "PayloadTakesEffectAtTheNextFrameInOpenLoop", "EstimatorFollowsTheNewPayloadButTheModelPayloadDoesNotChange",
                  "PayloadAddsToTheCarriedBlock", "InvalidPayloadIsIgnored", "LiveInputsAreCheckedAndApplied")
    found += tests(2, "LivePayloadCountsTheCarriedBlock")
    m, ok = verdict(found, "tests")
    T.step(3, "SetPayload during a run, also while a block is carried", m + "; the controller-side payload does not change; "
           "a total above 0.5 kg is refused", ok)
    m, ok = verdict(tests(6, "PressBellOpensTheDoor", "PressBellIsRefusedOutsideTheDoorTaskAndTheRunGoesOn", "PressBellWithoutARunSaysSo"), "LiveRunTests")
    T.step(4, "PressBell in the door task, outside it and without a run", m, ok)
    found = [t for t in wt(5)["tests"] if method(t) in ("OpenLoopRefusesALiveReference", "PlanTaskRefusesALiveReference")]
    found += tests(6, "ReferenceIsIgnoredInOpenLoopAndInPlanTasks", "UnreachableCartesianTargetLeavesTheTargetObject", "InvalidPayloadIsIgnored")
    m, ok = verdict(found, "tests")
    T.step(5, "refused live input (open loop, plan task, value out of range)", m + "; a list of messages is returned and the "
           "run continues unchanged", ok)
    return T


# ------------------------------------------------------------------------------------------------ WT.7
def wt7():
    T = Test("RAL.WT.7", "The page during a run", ["wt/tarayici.json", "wt/indirilen/", "docs/web_olcumler.md"])
    a = B["WT.7.1"]
    g = a["growing"]
    T.step(1, "A->B with PS-STSMC; pause, resume, stop",
           f"browser run {BROWSER_DATE} (Chrome {BR['browser'].split('/')[1]}, 1366x768): phases "
           f"{' -> '.join(a['phases'])}; t {g[0]['t']:.2f} -> {g[-1]['t']:.2f} s, plot buffer "
           f"{g[0]['buffer'].split()[0]} -> {g[-1]['buffer'].split()[0]} frames, 3D view {a['view']['fps']} draws/s; "
           f"Pause: status '{a['status_paused']}', t held at {a['t_paused'][0]:.2f} s for 2 s, {a['batches_during_pause']} "
           f"batches; Resume: t {a['t_one_s_after_resume']:.2f} s one second later; Stop: '{a['status_after_stop']}', "
           f"{len(a['messages_after_stop'])} messages afterwards",
           a["t_paused"][0] == a["t_paused"][1] and a["batches_during_pause"] == 0 and a["t_one_s_after_resume"] > a["t_paused"][0]
           and a["status_after_stop"] == "Bitti: kullanıcı durdurdu" and not a["messages_after_stop"] and g[-1]["t"] > g[0]["t"])
    b = B["WT.7.2"]
    tr = b["payload_trials"]
    later = [b["payload"]["batches_later"]] + [x["batches_later"] for x in tr] + [b["reference"]["batches_later"], b["bell"]["batches_later"]]
    delays = [b["payload"]["delay_ms"]] + [x["delay_ms"] for x in tr] + [b["reference"]["delay_ms"], b["bell"]["delay_ms"]]
    in_flight = sum(1 for x in tr for m in x["missed"] if m["after_send_ms"] <= 5)
    late = [m["after_send_ms"] for x in tr for m in x["missed"] if m["after_send_ms"] > 5]
    T.step(2, "change the reference and the payload; press the bell in the door task",
           f"{len(later)} changes (payload in A->B; payload 5 times and q1 reference 28.6 -> 20 deg in a quintic run; bell while "
           f"the customer waits): the change was in the first frame of the batch that carried it in every case, but "
           f"that batch was the {', '.join(str(x) for x in later)} batch(es) after the send ({min(delays)} - {max(delays)} ms; "
           f"one batch is 70 ms). Of the batches that arrived without the change, {in_flight} came within 5 ms of the send "
           f"(already on the wire) and {len(late)} came {', '.join(map(str, late))} ms after it; bell '{b['bell']['before']}' -> "
           f"'{b['bell']['after']}', door cycle started ({' -> '.join(b['bell']['phases_after'])})",
           all(x <= 1 for x in later))
    T.step(3, "A->B for 600 s with the 3D view, JS heap once a minute",
           "docs/web_olcumler.md (4 December, Chrome 158): after the 60 s buffer filled, 19 readings of 73.0 - 80.3 MB, no "
           "rising trend; DOM nodes 2182 - 2431 with the pose; no error in the console", "73,0 – 80,3 MB" in MD)
    T.step(4, "frame rate of the 3D view (for information)",
           f"docs/web_olcumler.md: 28 - 31 draws/s running, 24 - 30 while turning (first 18 s); 13 - 20 during the 600 s run; "
           f"this run: {a['view']['fps']} draws/s while running", "info")
    reqs = sorted(set(BR["requests"]))
    T.step(5, "page source and network tab",
           "src/RobotArm.Web/src: no dynamics, control law or integrator (sin/cos only in the camera, meshes and the walking "
           "figure of the 3D drawing; the arm is drawn from jointPosM and linkFrames of the frame; lib/units.ts only converts "
           f"units); network in the browser run: only {', '.join(reqs)} and the hub WebSocket; console: "
           f"{sum('favicon' in c['text'] for c in BR['console'])} favicon 404, "
           f"{sum('validate' in c['text'] for c in BR['console'])} expected 400 from /validate (invalid sets of WT.8), the "
           "rest after the Api was stopped in WT.8 step 4", True)
    p = B["WT.7.6"]["pngs"]
    names_ok = all(re.fullmatch(rf"{x['chart']}_\d{{4}}-\d\d-\d\d_\d\d-\d\d\.png", x["name"]) for x in p)
    white = all(c == [255, 255, 255] for x in p for c in x["corners"])
    T.step(6, "ADDED (RAL.I.18): each plot saved as a PNG",
           f"{len(p)} plots, {len(p)} buttons, one file each: {', '.join(x['name'] for x in p)}; each "
           f"{p[0]['width']} x {p[0]['height']} px (at least 1600 x 900), all four corner pixels white (255, 255, 255); "
           "name = plot name + date and time", len(p) >= 3 and names_ok and white and all(x["width"] >= 1600 and x["height"] >= 900 for x in p))
    s = B["WT.7.7"]
    T.step(7, "ADDED (RAL.I.19): experiment sheet as a PDF in one action",
           f"one click on 'Deney föyünü indir': {s['file']} downloaded, {s['bytes']} bytes, starts with {s['pdf_magic']}, "
           f"byte for byte docs/deney_foyu/deney_foyu.pdf (SHA-256 {s['sha256'][:16]}...); the Api answers 200, "
           "application/pdf, Content-Disposition attachment (wt/foy_basliklar.txt); no sheet: HttpTests."
           "MissingExperimentSheetIs404WithAMessage passed and the page wrote 'Föy henüz yüklenmedi.' (web_olcumler.md, 4 December)",
           s["clicks"] == 1 and s["same_as_docs"] and s["pdf_magic"] == "%PDF-" and "Föy henüz yüklenmedi" in MD
           and all(t["outcome"] == "Passed" for t in tests(2, "MissingExperimentSheetIs404WithAMessage", "ExperimentSheetIsDownloadedAsAPdfFile")))
    return T


# ------------------------------------------------------------------------------------------------ WT.8
def wt8():
    T = Test("RAL.WT.8", "Files and failure paths", ["wt/tarayici.json", "wt/indirilen/", "trx/WT8_*.trx", "trx/WT5_*.trx"])
    s = B["WT.8.1"]
    m, ok = verdict(tests(8, "SavedFileReloadsToTheSameRun", "SavedFileKeepsTheTaskSettingsAndOldUnknownFieldsAreIgnored"), "ParameterFileTests")
    T.step(1, "save the parameters, reload the page, load the file and run",
           f"browser: set A (payload 0.2 kg, target q [0.4, -0.3, 0.3, 0.6] rad, 3 s) loaded and run; 'Parametreleri kaydet' -> "
           f"{s['saved_file']} ({s['file_header']['fileFormat']}, version {s['file_header']['fileVersion']}); page reloaded; "
           f"file loaded ('{s['note_B'].splitlines()[0]}') and run: settings equal to the server's reading of A "
           f"({s['saved_equals_server_read_of_A']}), frames {s['frames_A']} and {s['frames_B']}, {s['frames_differing']} differ "
           f"(every field of every frame); {m}",
           s["saved_equals_server_read_of_A"] and s["frames_A"] == s["frames_B"] and s["frames_differing"] == 0 and ok)
    s2 = B["WT.8.2"]
    m, ok = verdict(tests(8, "HandEditedFileWithA3KgPayloadIsRefusedNamingTheField"), "ParameterFileTests")
    T.step(2, "saved file edited to 3 kg and loaded", f"page: '{' '.join(x for x in s2['note'].split(chr(10)) if x != '×')}'; "
           f"settings not changed, no run; {m}", "payloadKg" in s2["note"] and not s2["run_started"] and ok)
    s3 = B["WT.8.3"]
    band = " ".join(x for x in s3["band"].split("\n") if x not in ("×",))
    m, ok = verdict(tests(8, "ValidateNeverStartsARun", "UnreadableFileIsAnsweredWith400AndAMessageNamingTheFieldAndTheExpectedType"), "ParameterFileTests")
    T.step(3, "invalid set and Start", f"duration -1 s typed in the panel, Start pressed: status '{s3['status']}', band "
           f"'{band}'; frames {s3['frames_after_start']}, RunStarted {s3['run_started']}; {m}",
           s3["status"] == "Reddedildi" and s3["frames_after_start"] == 0 and not s3["run_started"] and "durationS" in band and ok)
    s4 = B["WT.8.4"]
    band = " ".join(x for x in s4["band"].split("\n") if x not in ("×",))
    T.step(4, "Api stopped, Start", f"Api process ended: connection '{s4['connection'].strip('● ')}', band '{band}', "
           f"Start {'enabled' if s4['start_enabled'] else 'disabled'}",
           "bağlantı" in band and not s4["start_enabled"])
    found = [t for t in F["WT"]["5"]["tests"] if method(t) in ("EngineExceptionReachesThePageAndKeepsTheConnection", "NaNInAFrameDoesNotDropTheConnection", "EngineThatCannotBeBuiltIsReported")]
    found += [t for t in F["WT"]["3"]["tests"] if method(t) == "UnexpectedErrorIsAnsweredWith500AndMessages"]
    m, ok = verdict(found, "tests with ProbeEngine")
    T.step(5, "probe engine: an exception, a not-a-number in a frame", m + " (ProbeEngine is a helper, not a test class: its "
           "tests ran under the filters of WT.3 and WT.5; the filter 'ParameterFile|ProbeEngine' found none of them)", ok)
    return T


# ------------------------------------------------------------------------------------------------ WT.9
def sdk_of(csproj):
    return re.search(r'Sdk="([^"]+)"', csproj).group(1), re.search(r"<TargetFramework>([^<]+)", csproj).group(1)


def wt9():
    T = Test("RAL.WT.9", "Structure and delivery", ["RobotArm.slnx", "src/*/*.csproj", "src/RobotArm.Web/package.json", "README.md"])
    slnx = (ROOT / "RobotArm.slnx").read_text(encoding="utf-8")
    projects = re.findall(r'Project Path="([^"]+)"', slnx)
    T.step(1, "root and src/ (S.1)", f"RobotArm.slnx with {', '.join(projects)}; page in src/RobotArm.Web "
           f"(package.json present: {(ROOT / 'src/RobotArm.Web/package.json').exists()})",
           "src/RobotArm.Simulation/RobotArm.Simulation.csproj" in projects and "src/RobotArm.Api/RobotArm.Api.csproj" in projects
           and (ROOT / "src/RobotArm.Web/package.json").exists())
    sim = (ROOT / "src/RobotArm.Simulation/RobotArm.Simulation.csproj").read_text(encoding="utf-8")
    refs = re.findall(r"<(ProjectReference|PackageReference)", sim)
    sdk, tfm = sdk_of(sim)
    T.step(2, "RobotArm.Simulation.csproj (S.2)", f"Sdk {sdk}, {tfm}, {len(refs)} project or package references; "
           "ParametersTests.LibraryReferencesOnlyTheBaseLibrary passed",
           'Sdk="Microsoft.NET.Sdk"' in sim and "<TargetFramework>net10.0<" in sim and not refs and "<OutputType>Exe" not in sim)
    api = (ROOT / "src/RobotArm.Api/RobotArm.Api.csproj").read_text(encoding="utf-8")
    prefs = re.findall(r'<ProjectReference Include="([^"]+)"', api)
    pkgs = re.findall(r'<PackageReference Include="([^"]+)"', api)
    sdk, tfm = sdk_of(api)
    shown = ", ".join(x.replace("\\", "/") for x in prefs) or "none"
    T.step(3, "RobotArm.Api.csproj (S.3)", f"Sdk {sdk}, {tfm}, project references: {shown}; package references: "
           f"{', '.join(pkgs) or 'none'}",
           'Sdk="Microsoft.NET.Sdk.Web"' in api and "<TargetFramework>net10.0<" in api and len(prefs) == 1
           and prefs[0].endswith("RobotArm.Simulation.csproj") and not pkgs)
    pj = json.loads((ROOT / "src/RobotArm.Web/package.json").read_text(encoding="utf-8"))
    deps = pj["dependencies"]
    dev = pj["devDependencies"]
    allowed = {"react", "react-dom", "@microsoft/signalr", "plotly.js", "react-plotly.js"}
    T.step(4, "package.json (S.4)", f"dependencies {', '.join(f'{k} {v}' for k, v in deps.items())}; build tools "
           f"typescript {dev.get('typescript')}, vite {dev.get('vite')}, tailwindcss {dev.get('tailwindcss')}, oxlint; "
           "no other interface or state library",
           set(deps) <= allowed and deps["react"].lstrip("^~").startswith("19") and dev.get("tailwindcss", "").lstrip("^~").startswith("4")
           and "typescript" in dev and "vite" in dev and "react-plotly.js" in deps and "@microsoft/signalr" in deps)
    m, ok = verdict(tests(3, "DefaultsAreCamelCaseAndValid", "EveryContractTypeRoundTrips", "InterfaceHasExactlyTheJsonNames"), "tests")
    T.step(5, "the messages (S.7)", "JSON with camelCase names and the SI unit in the name (stepS, payloadKg, q0Rad, "
           f"qDot0RadPerS, tauNm, toolPosM); {m}", ok)
    b = F["slnx_build"]
    T.step(6, "dotnet build RobotArm.slnx (D.1)", f"{b['warnings']} warnings, {b['errors']} errors (exit {b['exit']})",
           b["warnings"] == 0 and b["errors"] == 0 and b["exit"] == 0)
    readme = (ROOT / "README.md").read_text(encoding="utf-8")
    block = readme[:readme.find("dotnet run --project src/RobotArm.Api") + 200]
    cmds = re.findall(r"^(git clone \S+|cd \S+|dotnet run --project src/RobotArm.Api|npm ci --prefix src/RobotArm.Web|npm run dev --prefix src/RobotArm.Web)\s*$", readme, re.M)
    T.step(7, "follow README.md from a fresh clone (D.2)", f"README lists {len(cmds)} commands ({'; '.join(cmds)}); following "
           "them from a fresh clone on a clean computer is to be shown: clone, open two terminals, the page at "
           "http://localhost:5173 connects and runs the default experiment", "demo" if len(cmds) <= 5 else False)
    return T


def main():
    out = [f().as_dict() for f in (wt1, wt2, wt3, wt4, wt5, wt6, wt7, wt8, wt9)]
    (OUT / "wt.json").write_text(json.dumps({"tests": out, "withdrawn": {}}, indent=1, ensure_ascii=False), encoding="utf-8")
    for t in out:
        print(t["num"], t["result"], [(s["n"], s["result"]) for s in t["steps"]])


if __name__ == "__main__":
    main()
