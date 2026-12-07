"""RAL-TRP 1.0: docs/test_raporu/ral-test-report.tex ve docs/test_raporu/sonuclar.csv'yi üretir.

Girdiler (önce bunlar koşulur; komutlar raporun "Reproducing this report" bölümündedir):
  ral_kosu/it.json  ral_it.py      ral_kosu/at.json  ral_at.py      ral_kosu/wt.json  ral_wt.py
  ral_kosu/filtreler.json, ral_kosu/tumu.json (bütün çözümün dotnet test özeti, bu betik TRX'ten yazar)
Ayrıca hata kayıtlarının kanıtı ral_kosu/hata/'ya kopyalanır (koşunun CSV'sinden hatanın çevresi ve ekranda okunanlar).
"""
import csv
import html
import json
import re
import shutil
import subprocess
import sys
import unicodedata
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
DOCS = ROOT / "docs" / "test_raporu"
OUT = DOCS / "ral_kosu"
CSVDIR = ROOT / "tests" / "RobotArm.Simulation.Tests" / "bin" / "Debug" / "net10.0" / "ral" / "csv"
sys.path.insert(0, str(Path(__file__).parent))
import ral_izlenebilirlik as TR  # noqa: E402
from ral_filtreler import IT as IT_FILTERS  # noqa: E402

DATE_LONG = "6 December 2026"
DATE = "6 Dec 2026"
BUILD = "68d7940*"
COMMIT = subprocess.run(["git", "rev-parse", "HEAD"], cwd=ROOT, capture_output=True, text=True).stdout.strip()

IT = json.loads((OUT / "it.json").read_text(encoding="utf-8"))
AT = json.loads((OUT / "at.json").read_text(encoding="utf-8"))
WT = json.loads((OUT / "wt.json").read_text(encoding="utf-8"))
FILT = json.loads((OUT / "filtreler.json").read_text(encoding="utf-8"))

# ------------------------------------------------------------------------------------------------ LaTeX metni
UNI = {
    "→": r"$\to$", "←": r"$\leftarrow$", "↔": r"$\leftrightarrow$", "≤": r"$\le$", "≥": r"$\ge$", "×": r"$\times$",
    "°": r"$^\circ$", "−": r"$-$", "…": r"\dots{}", "–": "--", "—": "---", "‘": "`", "’": "'", "“": "``", "”": "''",
    "·": r"$\cdot$", "●": r"$\bullet$", "○": r"$\circ$", "≈": r"$\approx$", "±": r"$\pm$", "µ": r"$\mu$",
    "ψ": r"$\psi$", "τ": r"$\tau$", "θ": r"$\theta$", "Δ": r"$\Delta$", "ω": r"$\omega$", "π": r"$\pi$", "γ": r"$\gamma$",
    "ĝ": r"$\hat g$", "²": r"$^2$", "³": r"$^3$", "√": r"$\surd$", "∞": r"$\infty$", "≠": r"$\ne$", "⁻": r"$^-$",
    "ı": r"{\i}", "İ": r"\.I", "\u00a0": "~", "⤓": "", "▶": "", "⏸": "", "⏵": "", "⏹": "", "✓": r"\ding{51}", "✗": r"\ding{55}",
    "ˆ": r"\^{}", "\u2009": r"\,", "\u202f": r"\,",
}
LATIN = set("çÇğĞöÖşŞüÜâÂîÎûÛéÉèàáóúíñäëï")
SPECIAL = {"\\": r"\textbackslash{}", "{": r"\{", "}": r"\}", "$": r"\$", "&": r"\&", "#": r"\#", "^": r"\^{}",
           "_": r"\_", "%": r"\%", "~": r"\textasciitilde{}", "<": r"\textless{}", ">": r"\textgreater{}", "|": r"\textbar{}"}
UNKNOWN = set()


def _char(c):
    if c in SPECIAL:
        return SPECIAL[c]
    if c in UNI:
        return UNI[c]
    if ord(c) < 128 or c in LATIN:
        return c
    UNKNOWN.add(c)
    return "?"


def tex(s):
    """Plain text to LaTeX: specials escaped, Unicode mapped, breakpoints in long unbroken tokens (names, paths)."""
    s = str(s)
    s = re.sub(r'"([^"\n]*)"', lambda m: "\u201c" + m.group(1) + "\u201d", s)
    s = unicodedata.normalize("NFC", s)
    hats = {}

    def hat(m):   # birle\u015fen \u015fapka (m\u0302): $\hat m$ olarak yaz\u0131l\u0131r
        key = chr(0xE000 + len(hats))
        hats[key] = r"$\hat{" + m.group(1) + "}$"
        return key
    s = re.sub(r"(\w)\u0302", hat, s)
    out = []
    for tok in re.split(r"(\s+)", s):
        if tok.isspace():
            out.append(" ")
            continue
        long = len(tok) > 18
        prev = ""
        for c in tok:
            piece = hats[c] if c in hats else _char(c)
            if long and prev and ((prev.islower() and c.isupper()) or (prev.isdigit() and c.isalpha() and c.isupper())):
                out.append(r"\allowbreak{}")
            out.append(piece)
            if long and c in "./_,;:=([":
                out.append(r"\allowbreak{}")
            prev = c
    return "".join(out)


def code(s):
    return r"\texttt{" + tex(s) + "}"


MARK = {"pass": r"\stOK", "fail": r"\stNO", "demo": r"\stD", "info": r"\stI"}
RESULT = {"pass": "Pass", "fail": r"\textbf{Fail}", "demo": r"By demon\-stration"}


# ------------------------------------------------------------------------------------------------ hata kayıtları
# Testin ölçümü json'lardan gelir; burada yalnız elle yazılan: olası neden, yeniden test notu, RAL-REQ 1.2 Bölüm 10 ile
# örtüşme ve kanıt dosyaları (koşunun CSV'sinden alınan parçalar: (koşu, t başı, t sonu)).
DEFECTS = {
    "RAL.IT.9": dict(
        cause="The session takes a controller sample at $t = kT_s$ only while $t < T$: the run of 1~s ends after the plant "
              "step that reaches 1.000~s and does not call the controller at $t = 1$~s. RAL-TST counts both ends "
              "(0 and 1000~ms, 501 calls). Either the product is to take the sample at the end time, or the expected "
              "count of RAL-TST is to be corrected to 500 by the reviewer; the held torque and the times are as required.",
        overlap="None.", files=[]),
    "RAL.IT.14": dict(
        cause="\\texttt{LabSession} stops with a fixed text (``Durumda NaN veya sonsuz değer oluştu; adım boyunu "
              "küçültün.''); the solver knows neither the time nor the state that became non-finite when it builds the "
              "message, so RAL.F.22 (message naming the time and the variable) is not met although the stop itself is "
              "correct (one step after the fault, no non-finite sample kept).",
        overlap="None.", files=[]),
    "RAL.IT.16": dict(
        cause="The limits in the refusal messages are computed by \\texttt{TaskFeasibility} from the geometry with the "
              "product's own clearances: the box limit with the block bottom 10~mm above the rim "
              "(\\texttt{BoxDropPlan.ClearanceM}; RAL.AT.16 measures the same 10~mm instead of 30~mm) gives 115~mm "
              "instead of 105~mm, and the obstacle limit gives 165~mm instead of 160~mm. The refusal itself and the "
              "reason are correct; the numbers do not match the values RAL-TST derives from RAL-REQ.",
        overlap="Related to open issue 9 (the feasibility check of RAL.F.34 tests 24 points on each segment and applies "
                "the stretch margin in the door task only); not the same defect.", files=[]),
    "RAL.IT.22": dict(
        cause="The experiment file is read with the settings validator of the prototype, which checks the arm "
              "parameters only for their sign (a body of 3~kg passes) and does not read the format version (version 99 "
              "is loaded as version 1). The malformed and incomplete files are refused correctly.",
        overlap="Open issue 9, first item (arm parameters entered without their ranges and with only a sign check, "
                "RAL.F.5, RAL.I.6). The missing version check is not listed there.", files=[]),
    "RAL.IT.26": dict(
        cause="The prototype logs every solver step (665~B per sample measured), so 600~s at 0.2~ms needs "
              "2090~MB: this is the outcome expected by the note to RAL.P.11 and settled in the design by RAL-CON 2.0 "
              "(a log of fixed memory that halves its resolution), which the WinForms prototype does not have. Step 4: "
              "the per-sample memory measured on a 10~s run over-estimates a 600~s run (683~MB measured against "
              "890~MB, $-23.3$\\,\\%), most likely because the growth of the sample list and the collector's "
              "compaction are not linear in the number of samples.",
        overlap="Open issue 7 (settled by RAL-CON 2.0 for the design; not yet in the prototype).", files=[]),
    "RAL.AT.2": dict(
        cause="The motor step limit (0.2~ms) is checked by the closed-loop validator only; the open-loop settings with "
              "the motor model are not checked, and the run is accepted at 0.5~ms.",
        overlap="Open issue 3 (\\emph{the check in open loop is to be added}): the same defect.",
        files=[("AT.2_open_motor_0.5ms", 0.0, 0.05)]),
    "RAL.AT.16": dict(
        cause="The plan releases the block 10~mm above the rim (\\texttt{BoxDropPlan.ClearanceM} = 0.01~m), not 30~mm; "
              "the measured heights follow the plan. With computed torque the controller model has no payload "
              "(E10), so the carried block pulls the wrist to 50.9$^\\circ$ instead of 45$^\\circ$, and the block bottom "
              "is at the rim ($-0.5$~mm). The block lands in the box in all six runs. Step 3: see RAL.IT.16 (115 against "
              "105~mm).",
        overlap="None.", files=[("AT.16_E10_0mm_CT", 7.1, 7.3), ("AT.16_E10_0mm_PID", 7.1, 7.3)]),
    "RAL.AT.17": dict(
        cause="Just after the grasp (3.08~s) the PID, STSMC and PD+G controllers, which do not model the carried "
              "block, let the arm sag while lifting, and the block drags on the table; computed torque and FF-STSMC "
              "lift it clear. The block still reaches B in all five runs. The run without avoidance meets its "
              "steps (contact at 5.16~s, prototype 5.27~s).",
        overlap="Similar in nature to open issue 1 (the first moments of a grasp are the weak point), which names "
                "PS-STSMC only.", files=[("AT.17_E11_PID", 2.95, 3.25)]),
    "RAL.AT.19": dict(
        cause="The duration of E13 (39~s, from RAL-TST) is shorter than the plan of the product for four jars "
              "(43.8~s, the duration the task bar sets): at 39~s every controller is carrying the fourth jar "
              "(``kavanoz 4/4 $\\cdot$ koliye taşıyor''). With the plan's duration computed torque puts 4/4 jars in the crate. "
              "Separately, PD+G lets a jar touch the belt at 4.92~s.",
        overlap="None.", files=[("AT.19_E13_CT", 38.0, 39.0), ("AT.19_E13_PDG", 4.8, 5.1)]),
    "RAL.AT.21": dict(
        cause="As RAL.IT.22: the arm parameters are checked only for their sign, so a body of 3000~g is applied "
              "without a message. The other invalid values are refused with a message.",
        overlap="Open issue 9, first item (RAL.F.5, RAL.I.6): the same defect.", files=[]),
    "RAL.AT.22": dict(
        cause="As RAL.IT.22: the file reader accepts a body of 3~kg and format version 99 without a message and "
              "changes the configuration.",
        overlap="Open issue 9, first item (ranges of the arm parameters); the version check is not listed.", files=[]),
    "RAL.AT.25": dict(
        cause="In the Windows Forms prototype \\emph{Duraklat} only stops the form timer: the session has no paused "
              "state (the label keeps the running text) and there is no control that advances a paused run by one "
              "sample or one solver step.",
        overlap="Open issue 9, second item (a paused run cannot be advanced by one step, RAL.F.19): the same defect.",
        files=[]),
    "RAL.AT.28": dict(
        cause="Q.3: no tag has been made in the repository. Q.5: the ownership list "
              "\\texttt{docs/anlatim/SAHIPLIK.md} has not been written. C.3: the core converts to millimetres and "
              "degrees itself to build the Turkish message and reading texts (11 conversions in 7 files). C.6: the "
              "ScottPlot and HelixToolkit packages carry only a licence expression; no licence file is copied with "
              "the product.",
        overlap="Q.3 and Q.5: open issue 9, last item (no version tagged, no file owners), and open issue 10 for the "
                "web version. C.3 and C.6: not listed.", files=[]),
    "RAL.WT.7": dict(
        cause="The run loop (\\texttt{RunSession}) waits for the due time of a batch, then computes its 7 frames and "
              "sends them; a live input is applied before the next frame computed after the hub has received it. A "
              "batch already computed when the input arrives cannot carry it: 3 of the 4 batches that arrived without "
              "the change came within 5~ms of the send, i.e.\\ they were on their way. One batch came 58~ms after the "
              "send without the change, which this explanation does not cover (hub scheduling or the time Chrome "
              "reports for the send). The change always appears at the first frame of the batch that carries it.",
        overlap="None.", files=[]),
}

RETEST = {
    "RAL.IT.9": "After a fix (or a corrected count in RAL-TST)",
    "RAL.WT.7": "Log the time at which the hub receives each live input and the time each batch is computed; repeat "
                "20 payload changes. If the reviewer reads ``within one batch'' as ``in the first batch computed after the "
                "server received it'', record that reading in RAL-TST. Then",
    "RAL.AT.19": "After the reviewer has set the duration of E13 to the plan (at least 44~s) or the plan is shortened,",
}


def tests_all():
    return [("IT", t) for t in IT["tests"]] + [("AT", t) for t in AT["tests"]] + [("WT", t) for t in WT["tests"]]


def short(num):
    return num.replace("RAL.", "")


# ------------------------------------------------------------------------------------------------ izlenebilirlik
def step_codes(step):
    m = re.match(r"^((?:[FPIQC]\.\d+(?:, )?)+)", step["what"])
    return ["RAL." + c.strip() for c in m.group(1).split(",")] if m else None


def req_status():
    by_num = {t["num"]: t for _, t in tests_all()}
    rows = []
    for req, tests, src in TR.requirements():
        res = []
        for num in tests:
            t = by_num.get(num)
            if t is None:
                res.append((num, "missing"))
                continue
            steps = t["steps"]
            scope = TR.STEP_SCOPE.get((req.split(".", 1)[1], short(num)))
            coded = [s for s in steps if step_codes(s)]
            if scope:
                steps = [s for s in steps if s["n"] in scope]
            elif coded and num in ("RAL.AT.27", "RAL.AT.28"):
                steps = [s for s in coded if req in step_codes(s)] or steps
            r = [s["result"] for s in steps]
            res.append((num, "fail" if "fail" in r else "demo" if "demo" in r else "pass"))
        r = [x for _, x in res]
        status = ("Not met" if "fail" in r else "Missing test" if "missing" in r else
                  "By demonstration" if "demo" in r else "Verified")
        rows.append((req, res, status, src))
    return rows


# ------------------------------------------------------------------------------------------------ kanıt dosyaları
def evidence():
    dst = OUT / "hata"
    shutil.rmtree(dst, ignore_errors=True)
    dst.mkdir(parents=True)
    made = {}
    for num, d in DEFECTS.items():
        names = []
        for run, t0, t1 in d["files"]:
            src = CSVDIR / f"{run}.csv"
            obs = CSVDIR / f"{run}.obs.json"
            if not src.exists():   # yalnız ekranda okunanları kaydedilen koşu (CSV'si yok)
                if obs.exists():
                    shutil.copy2(obs, dst / obs.name)
                    names.append(f"hata/{obs.name}")
                continue
            with open(src, encoding="utf-8") as f, open(dst / f"{run}_{t0:g}-{t1:g}s.csv", "w", encoding="utf-8", newline="") as g:
                head = f.readline()
                g.write(head)
                n = 0
                for line in f:
                    t = float(line.split(",", 1)[0])
                    if t0 - 1e-9 <= t <= t1 + 1e-9:
                        g.write(line)
                        n += 1
            names.append(f"hata/{run}_{t0:g}-{t1:g}s.csv ({n} rows of {run}.csv)")
            obs = CSVDIR / f"{run}.obs.json"
            if obs.exists():
                shutil.copy2(obs, dst / obs.name)
                names.append(f"hata/{obs.name}")
        made[num] = names
    # Yalnız ekranda okunanları olan koşular: obs dosyaları.
    for num, runs in {"RAL.AT.21": ["AT.21_body_mass_3000g"], "RAL.AT.22": ["AT.22_files"], "RAL.AT.25": ["AT.25_E8_CT"],
                      "RAL.AT.2": ["AT.2_open_motor_0.5ms"]}.items():
        for run in runs:
            obs = CSVDIR / f"{run}.obs.json"
            if obs.exists():
                shutil.copy2(obs, dst / obs.name)
                if f"hata/{obs.name}" not in made.setdefault(num, []):
                    made[num].append(f"hata/{obs.name}")
    return made


def run_files(num, t, made):
    files = list(made.get(num, []))
    if num.startswith("RAL.IT"):
        files += [f"{r}" for r in t.get("runs", []) if r.startswith("kayit/")]
        files += [f"trx/legacy_IT{int(num.split('.')[-1]):02d}.trx", f"trx/ral_IT{int(num.split('.')[-1]):02d}.trx"]
    elif num.startswith("RAL.AT"):
        files += [f"bin/.../ral/csv/{r}.csv" if (CSVDIR / f"{r}.csv").exists() else f"bin/.../ral/csv/{r}.obs.json"
                  for r in t.get("runs", [])]
        if num == "RAL.AT.28":
            files += ["inceleme.json"]
    else:
        files += ["wt/tarayici.json", "wt/wt7_ab.json", "wt/wt7_ref.json", "wt/wt7_kapi.json"]
    return sorted(set(files), key=files.index)


def retest(num, t, rows):
    reqs = [r for r, res, _, _ in rows if any(n == num for n, _ in res)]
    others = sorted({n for r, res, _, _ in rows if r in reqs for n, _ in res if n != num},
                    key=lambda x: (x.split(".")[1], int(x.split(".")[2])))
    if num.startswith("RAL.IT"):
        k = int(num.split(".")[-1])
        flt = IT_FILTERS.get(k)
        how = (f"run \\texttt{{dotnet test}} in \\path{{legacy/updated-interface}} with the filter of the test and "
               f"\\texttt{{dotnet test tests/RobotArm.Simulation.Tests --filter \"({tex(flt)})\\&Category=RalIntegration\"}}, "
               "then \\texttt{python -I docs/test\\_raporu/araclar/ral\\_it.py}")
    elif num.startswith("RAL.AT"):
        k = int(num.split(".")[-1])
        how = (f"run \\texttt{{dotnet test tests/RobotArm.Simulation.Tests --filter \"Category=RalAcceptance\\&FullyQualifiedName\\textasciitilde{{}}AT{k:02d}\"}}"
               + (" (and the inspection script)" if k == 28 else "") + ", then \\texttt{python -I docs/test\\_raporu/araclar/ral\\_at.py}")
    else:
        how = ("run \\texttt{node docs/test\\_raporu/araclar/ral\\_tarayici.mjs <folder>} and "
               "\\texttt{python -I docs/test\\_raporu/araclar/ral\\_wt.py}")
    lead = RETEST.get(num, "After a fix,")
    return (f"{lead} {how}; together with the tests that verify the same requirements "
            f"({', '.join(short(r) for r in reqs)}): {', '.join(short(o) for o in others) or 'none'} (RAL-TST 2.4).")


# ------------------------------------------------------------------------------------------------ tablolar
def row(t, defect):
    steps = sorted(t["steps"], key=lambda s: s["n"])
    cells = []
    for s in steps:
        cells.append(f"{MARK[s['result']]}\\,\\textbf{{{s['n']}}}~{tex(s['measured'])}")
    res = RESULT[t["result"]] + (f" ({defect})" if defect else "")
    return (f"{t['num']}\\newline{{\\footnotesize {tex(t['title'])}}} & {DATE} & \\texttt{{{BUILD}}} & "
            + r" \newline ".join(cells) + f" & {res} \\\\ \\midrule[0.2pt]\n")


def longtable(caption, label, tests, codes):
    out = [r"\begin{longtable}{@{}L{2.0cm}L{1.25cm}L{1.45cm}L{9.0cm}L{1.55cm}@{}}",
           rf"\caption{{{caption}}}\label{{{label}}}\\",
           r"\rowcolor{hdr}\textbf{Num.} & \textbf{Date} & \textbf{Build} & \textbf{Measured values (step: result)} & \textbf{Result} \\",
           r"\endhead"]
    for t in tests:
        out.append(row(t, codes.get(t["num"])))
    out.append(r"\end{longtable}")
    return "\n".join(out)


def count(tests):
    r = [t["result"] for t in tests]
    return len(r), r.count("pass"), r.count("fail"), r.count("demo")


def summary_csv(codes):
    path = DOCS / "sonuclar.csv"
    with open(path, "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f)
        w.writerow(["section", "num", "title", "date", "build", "measured_values", "result", "defect"])
        for sec, t in tests_all():
            meas = " | ".join(f"{s['n']} {'✓' if s['result'] == 'pass' else '✗' if s['result'] == 'fail' else 'D' if s['result'] == 'demo' else 'i'} "
                              f"{s['measured']}" for s in sorted(t["steps"], key=lambda s: s["n"]))
            res = {"pass": "Pass", "fail": "Fail", "demo": "By demonstration"}[t["result"]]
            w.writerow([sec, t["num"], t["title"], "2026-12-06", BUILD, meas, res, codes.get(t["num"], "")])
        for sec, d in (("IT", IT), ("AT", AT)):
            for num, why in d["withdrawn"].items():
                w.writerow([sec, num, "", "", "", "", "Withdrawn (not run)", ""])
    return path


def full_run():
    """Counts of the whole-solution run (dotnet test RobotArm.slnx) from its TRX files, and the failed tests."""
    sys.path.insert(0, str(Path(__file__).parent))
    from ral_filtreler import trx_counts
    r = trx_counts(OUT / "trx" / "tumu.trx")
    failed = sorted({html.unescape(t["name"]).split("(")[0] for t in r["tests"] if t["outcome"] == "Failed"})
    build = (OUT / "tumu_build.txt").read_text(encoding="utf-8", errors="replace") if (OUT / "tumu_build.txt").exists() else ""
    warn = re.findall(r"(\d+) (?:Uyarı|Warning)", build)
    err = re.findall(r"(\d+) (?:Hata|Error)", build)
    out = {"total": r["total"], "passed": r["passed"], "failed": r["failed"], "skipped": r["skipped"], "failed_tests": failed,
           "build_warnings": int(warn[-1]) if warn else None, "build_errors": int(err[-1]) if err else None}
    (OUT / "tumu.json").write_text(json.dumps(out, indent=1, ensure_ascii=False), encoding="utf-8")
    return out


# ------------------------------------------------------------------------------------------------ belge
PREAMBLE = r"""\documentclass[11pt,a4paper]{article}
\usepackage[utf8]{inputenc}
\usepackage[T1]{fontenc}
\usepackage{amsmath,amssymb}
\usepackage{pifont}
\usepackage[a4paper,margin=1.8cm]{geometry}
\usepackage[table]{xcolor}
\usepackage{booktabs,tabularx,array,longtable}
\usepackage{enumitem}
\usepackage{fancyhdr}
\usepackage{titlesec}
\usepackage[hidelinks]{hyperref}
\usepackage{xurl}
\usepackage{fvextra}
\urlstyle{tt}

\setlist{nosep}
\setlength{\parindent}{0pt}
\setlength{\parskip}{5pt}
\setlength{\emergencystretch}{3em}
\renewcommand{\arraystretch}{1.2}
\titleformat{\section}{\Large\bfseries}{\thesection}{1em}{}
\titleformat{\subsection}{\large\bfseries}{\thesubsection}{1em}{}

\pagestyle{fancy}
\fancyhf{}
\setlength{\headheight}{14pt}
\lhead{\small Robot Arm Virtual Lab $\bullet$ Test Report}
\rhead{\small RAL-TRP $\bullet$ version 1.0}
\cfoot{\small\thepage}
\renewcommand{\headrulewidth}{0.4pt}

\definecolor{hdr}{gray}{0.82}
\definecolor{okc}{rgb}{0.0,0.45,0.15}
\definecolor{noc}{rgb}{0.75,0.0,0.0}
\newcolumntype{L}[1]{>{\raggedright\arraybackslash}p{#1}}
\newcolumntype{Y}{>{\raggedright\arraybackslash}X}
\newcommand{\stOK}{\textcolor{okc}{\ding{51}}}
\newcommand{\stNO}{\textcolor{noc}{\ding{55}}}
\newcommand{\stD}{\textsf{\textbf{D}}}
\newcommand{\stI}{\textsf{i}}

% Defect entry: #1 code, #2 test, #3 measured, #4 files, #5 probable cause, #6 open issues, #7 retest
\newcommand{\defect}[7]{%
\par\medskip\noindent
\begin{tabularx}{\linewidth}{@{}L{3.0cm}Y@{}}
\rowcolor{hdr}\textbf{#1} & #2 \\
\textbf{Measured} & #3 \\ \midrule[0.2pt]
\textbf{Run files} & #4 \\ \midrule[0.2pt]
\textbf{Probable cause} & #5 \\ \midrule[0.2pt]
\textbf{RAL-REQ 1.2, Section 10} & #6 \\ \midrule[0.2pt]
\textbf{Retest} & #7 \\ \midrule[0.2pt]
\end{tabularx}\par}
"""


def document():
    made = evidence()
    rows = req_status()
    failed = [t for _, t in tests_all() if t["result"] == "fail"]
    codes = {t["num"]: f"D-{i}" for i, t in enumerate(failed, 1)}
    full = full_run()
    it, at, wt = IT["tests"], AT["tests"], WT["tests"]
    c_it, c_at, c_wt = count(it), count(at), count(wt)
    tot = [a + b + c for a, b, c in zip(c_it, c_at, c_wt)]
    sim = FILT["slnx_build"]
    leg = FILT["legacy_build"]
    demo = [t for _, t in tests_all() if t["result"] == "demo"]
    browser = json.loads((OUT / "wt" / "tarayici.json").read_text(encoding="utf-8"))
    L = [PREAMBLE, r"\begin{document}", ""]
    A = L.append

    # -------------------------------------------------------------------- kapak
    A(r"""\begin{center}
{\large KON 445E $\bullet$ Integrated Software Solutions for Control and Visualization}\\[4pt]
{\huge\bfseries Robot Arm Virtual Lab}\\[4pt]
{\LARGE Test Report}\\[4pt]
{\itshape Term project document, Team 4}
\end{center}

\vspace{4pt}
\begin{center}
\begin{tabular}{@{}L{3.8cm}L{12.6cm}@{}}
\toprule""")
    A(rf"Document & RAL-TRP, version 1.0 \\")
    A(rf"Date & {DATE_LONG} \\")
    A(r"Tests defined in & RAL-TST, version 2.1 (\texttt{docs/RAL-TST\_v2.1.pdf}); requirements RAL-REQ, version 1.2 (\texttt{docs/RAL-REQ\_v1.2.pdf}) \\")
    A(rf"Build under test & Commit \texttt{{{COMMIT}}} (branch \texttt{{main}}, merge of pull request \#7), marked \texttt{{{BUILD}}} in the tables: "
      r"the product code is that commit unchanged; the test code of this report (Section~\ref{sec:repro}) was added on top of it "
      r"in branch \texttt{ral-test-raporu} and is not committed. No repository tag exists (RAL.Q.3). \\")
    A(r"Test computer & Windows 11 Home Single Language, version 10.0.26300 (build 26300) \\")
    A(r" & Intel Core i7-11800H at 2.30~GHz, 8 cores and 16 threads, 15.8~GB memory, display 1920 $\times$ 1080 \\")
    A(r" & .NET SDK 10.0.402 (runtimes 10.0.13), Python 3.11 with NumPy, Node.js 26.13.1, " + tex(browser["browser"].replace("/", " ")) + r" \\")
    A(r"Prepared by & Team 4: H.\,A.~Yılmaz, Y.\,T.~Okutan, E.~Taşkın, Y.\,S.~Al, M.\,A.~Demetçiçek, M.~Yılmaz \\")
    A(r"\bottomrule" + "\n" + r"\end{tabular}" + "\n" + r"\end{center}")

    # -------------------------------------------------------------------- giriş
    A(r"""
\section{Introduction}

\subsection{Purpose and scope}
This report runs the tests of RAL-TST version 2.1 and records, for every verification step, the value that was measured
and whether it agrees with the expected result (\stOK) or not (\stNO), as Section~2.4 of RAL-TST asks. A test passes when
every step is \stOK. It covers the integration tests RAL.IT.1--24, 26, 27 and 28, the acceptance tests RAL.AT.1--5, 8--11
and 13--29, and the web tests RAL.WT.1--9. The tests withdrawn in RAL-TST 2.1 (RAL.IT.25, RAL.AT.6, RAL.AT.7,
RAL.AT.12) are listed in Section~\ref{sec:withdrawn} and were not run. Each failed test has a defect record in
Section~\ref{sec:defects}; Section~\ref{sec:trace} traces every requirement to its tests. This report supersedes
OMX-TRP 1.0 (\texttt{omx-test-report.tex}), which was written for OMX-TST 1.0.

\subsection{How the tests were run}
\begin{itemize}""")
    A(rf"""  \item \textbf{{Build.}} \texttt{{dotnet build RobotArm.slnx}}: {sim['warnings']} warnings, {sim['errors']} errors; the Windows Forms
        solution \path{{legacy/updated-interface/RobotArmLab.sln}}: {leg['warnings']} warnings, {leg['errors']} errors.
        \texttt{{TreatWarningsAsErrors}} is on in every project.""")
    A(r"""  \item \textbf{Integration tests.} Step~1 of each test runs the filter of RAL-TST in \path{legacy/updated-interface}
        (the existing tests). Where Table~4 of RAL-TST says a test is \emph{to be extended} or \emph{to be written}, the
        missing cases were written in \path{tests/RobotArm.Simulation.Tests/Ral/Integration}, named after the test
        (\texttt{RalItNN\dots}, \texttt{[Trait("Category", "RalIntegration")]}, displayed as \texttt{RAL.IT.n \dots}); they
        run on the Windows Forms core (\texttt{RobotArmLab.Core}), which that test project references, and the same
        filter is run on them. Legacy/updated-interface itself was not changed. Each case writes its measurements to a
        record file; the step rows quote those records.
  \item \textbf{Acceptance tests.} An experiment runner (\path{tests/RobotArm.Simulation.Tests/Ral/Acceptance},
        \texttt{Category=RalAcceptance}) sets up the experiments E1--E14 of RAL-TST in the laboratory session that the
        window drives (\texttt{LabSession}): the settings are written, \emph{Sıfırla} is applied and the run is advanced in
        10~ms frames as the form's timer does. Every run is exported with the product's own \emph{CSV kaydet}, and the
        readings the window shows (state label, task phase, object reading, contact) are recorded beside it. The numbers
        are taken from the export by \path{tst/evaluate.py}, which recomputes the tool point with the forward kinematics of
        the independent reference script; \path{docs/test_raporu/araclar/ral_at.py} compares them with RAL-TST. Steps
        that can only be seen on the screen are marked \stD{} with what is to be shown.
  \item \textbf{Web tests.} The filters of RAL-TST on \texttt{RobotArm.slnx}. The browser steps of RAL.WT.7 and RAL.WT.8
        were run on this build with the real API, the real page (\texttt{npm run dev}) and Chrome at 1366 $\times$ 768,
        driven through the DevTools protocol by \path{docs/test_raporu/araclar/ral_tarayici.mjs}, which also records every
        hub message; the 600~s memory and frame-rate readings (RAL.WT.7 steps 3 and 4) are those of
        \path{docs/web_olcumler.md} (4 December 2026).
  \item \textbf{Tolerances.} No expected value or tolerance of RAL-TST was changed, and no product code was changed.
\end{itemize}

\subsection{Additions to RAL-TST 2.1}
RAL-REQ 1.2 adds two requirements that RAL-TST 2.1 does not test: RAL.I.18 (each plot saved as a PNG image with a white
background, at least 1600 by 900 pixels, named after the plot with the date and time) and RAL.I.19 (the experiment sheet
downloaded as a PDF with one action; if the server holds no sheet, the page says so). \textbf{This report adds two steps to
RAL.WT.7 for them}: step~6 (I.18) saves every plot of a PS-STSMC run with its own button and reads the size and the
corner pixels of each file; step~7 (I.19) presses \emph{Deney föyünü indir} once and compares the downloaded file with
\path{docs/deney_foyu/deney_foyu.pdf}. In RAL.WT.8 step~1 the parameter file is saved and loaded through the page (the
file panel), as the test describes.

\subsection{Results}
\textbf{Pass}: every step \stOK. \textbf{Fail}: at least one step \stNO; the defect record gives the measured value, the
run files, the probable cause and the retest. \textbf{By demonstration}: every measured step \stOK, and at least one step
can only be seen on the screen (\stD, with what is to be shown). Steps marked \stI{} are for information (RAL-TST gives
no limit). \textbf{Not run}: withdrawn in RAL-TST 2.1. Step numbers are those of RAL-TST; action steps without an
expected result have no row.
""")

    # -------------------------------------------------------------------- özet
    A(r"\section{Summary}")
    A(r"\begin{center}" + "\n" + r"\begin{tabular}{@{}L{6.4cm}rrrr@{}}" + "\n" + r"\toprule")
    A(r"Section & Tests & Passed & Failed & By demonstration \\" + "\n" + r"\midrule")
    for name, c in (("Integration tests (RAL.IT)", c_it), ("Acceptance tests (RAL.AT)", c_at), ("Web tests (RAL.WT)", c_wt)):
        A(rf"{name} & {c[0]} & {c[1]} & {c[2]} & {c[3]} \\")
    A(r"\midrule" + "\n" + rf"\textbf{{Total}} & \textbf{{{tot[0]}}} & \textbf{{{tot[1]}}} & \textbf{{{tot[2]}}} & \textbf{{{tot[3]}}} \\")
    A(r"\bottomrule" + "\n" + r"\end{tabular}" + "\n" + r"\end{center}")
    A("Failed: " + ", ".join(f"{t['num']} ({codes[t['num']]})" for t in failed) + ". ")
    A("By demonstration: " + ", ".join(t["num"] for t in demo) + ". ")
    A("Withdrawn, not run: RAL.IT.25, RAL.AT.6, RAL.AT.7, RAL.AT.12.")
    A(r"""
Where the failures come from:
\begin{itemize}
  \item \textbf{Open issues of RAL-REQ 1.2, Section 10} (seven tests): issue 3 (RAL.AT.2), issue 7 (RAL.IT.26, whose
        result the note to RAL.P.11 predicts), issue 9 (RAL.IT.22, RAL.AT.21, RAL.AT.22, RAL.AT.25, and steps 9--10 of
        RAL.AT.28).
  \item \textbf{Numbers on which RAL-TST and the product disagree} (four tests), which need the reviewer's decision as
        well as a fix: 501 controller calls (RAL.IT.9), the limits 105 and 160~mm and the release 30~mm above the box
        (RAL.IT.16, RAL.AT.16), and the 39~s duration of E13, shorter than the product's plan (RAL.AT.19).
  \item \textbf{Not listed anywhere} (four tests): the non-finite stop message (RAL.IT.14), the carried block touching
        the table after the grasp with PID, STSMC and PD+G (RAL.AT.17), unit conversions in the core and missing licence
        files (RAL.AT.28 steps 14 and 17), and live inputs that show one or two batches late in the browser (RAL.WT.7).
\end{itemize}""")
    A(rf"""
\textbf{{Whole suite.}} \texttt{{dotnet build RobotArm.slnx}}: {full['build_warnings']} warnings, {full['build_errors']} errors.
\texttt{{dotnet test RobotArm.slnx}}: {full['total']} tests, {full['passed']} passed, {full['failed']} failed,
{full['skipped']} not run (the timing test that runs only on request). """ + (
        ("Failed: " + "; ".join(tex(x.strip()) for x in full["failed_tests"]) + r". The RAL.IT cases are the failures "
         r"of Table~\ref{tab:it}; the OMX tests are those of the superseded OMX-TRP 1.0, failing there for the reasons "
         r"recorded in that report (they are not part of RAL-TST). In this parallel run RAL.IT.26 measured a working set "
         r"disturbed by the other test projects; the values in Table~\ref{tab:it} are from its own run "
         r"(\path{ral_kosu/kayit}).") if full["failed_tests"] else ""))

    # -------------------------------------------------------------------- tablolar
    A(r"\section{Integration tests}")
    A(r"Expected values and tolerances as in Section~3 of RAL-TST. Step~1 gives the build, the RAL-TST filter in "
      r"\path{legacy/updated-interface} and the new cases of the test; \texttt{[also: \dots]} lists the existing tests that "
      r"check the same step.")
    A(longtable("Integration tests", "tab:it", it, codes))
    A(r"\section{Acceptance tests}")
    A(r"Experiments E1--E14 as in Section~4 of RAL-TST (\path{tst/E*.json}); the readings are those the window shows "
      r"(state label, phase, object reading); numbers from the CSV export through \path{tst/evaluate.py}.")
    A(longtable("Acceptance tests", "tab:at", at, codes))
    A(r"\section{Web tests}")
    A(r"Filters as in Section~5 of RAL-TST, run on \texttt{RobotArm.slnx} (both test projects). RAL.WT.7 steps~6 and 7 "
      r"are the additions of this report for RAL.I.18 and RAL.I.19.")
    A(longtable("Web tests", "tab:wt", wt, codes))

    # -------------------------------------------------------------------- geri çekilenler
    A(r"\section{Withdrawn tests}\label{sec:withdrawn}")
    A(r"\begin{center}\begin{tabular}{@{}L{3cm}L{11cm}@{}}\toprule\textbf{Num.} & \textbf{Status} \\ \midrule")
    for num in list(IT["withdrawn"]) + list(AT["withdrawn"]):
        A(rf"{short(num)} & Withdrawn in RAL-TST 2.1; not run, not counted. \\")
    A(r"\bottomrule\end{tabular}\end{center}")

    # -------------------------------------------------------------------- hatalar
    A(r"\section{Defect records}\label{sec:defects}")
    A(r"One record per failed test, as RAL-TST 2.4 asks: code, build, what was measured and the run file. Run files are "
      r"relative to \path{docs/test_raporu/ral_kosu} (\texttt{bin/.../ral/csv} is "
      r"\path{tests/RobotArm.Simulation.Tests/bin/Debug/net10.0/ral/csv}, written again by the command in the retest line; "
      r"the excerpts around each failure are kept in \path{ral_kosu/hata}). The code was not changed to make any test pass.")
    for t in failed:
        num = t["num"]
        d = DEFECTS[num]
        meas = r" \newline ".join(f"Step {s['n']} ({tex(s['what'])}): {tex(s['measured'])}" for s in sorted(t["steps"], key=lambda s: s["n"])
                                  if s["result"] == "fail")
        files = ", ".join(code(f) for f in run_files(num, t, made))
        A(rf"\defect{{{codes[num]}}}{{{short(num)} {tex(t['title'])}; build \texttt{{{BUILD}}}, {DATE}}}{{{meas}}}{{{files}}}"
          rf"{{{d['cause']}}}{{{d['overlap']}}}{{{retest(num, t, rows)}}}")

    # -------------------------------------------------------------------- izlenebilirlik
    A(r"\section{Traceability from requirements to tests}\label{sec:trace}")
    A(r"Requirements of RAL-REQ 1.2 with the tests of RAL-TST Table~7, the web guide requirements with the tests of "
      r"Table~8, and the two requirements RAL-REQ 1.2 adds (RAL.I.18, RAL.I.19), verified here by the steps added to "
      r"RAL.WT.7. \emph{Not met}: a test that verifies the requirement failed (for RAL.AT.27, RAL.AT.28 and RAL.WT.7 only "
      r"the steps of that requirement count). \emph{By demonstration}: every measured step holds and a screen step "
      r"remains.")
    A(r"\begin{longtable}{@{}L{1.9cm}L{10.6cm}L{3.6cm}@{}}")
    A(r"\rowcolor{hdr}\textbf{Req.} & \textbf{Tests (result)} & \textbf{Status} \\ \endhead")
    word = {"pass": "pass", "fail": r"\textbf{fail}", "demo": "demo", "missing": "missing"}
    for req, res, status, src in rows:
        cell = ", ".join(f"{short(n)} ({word[r]})" for n, r in res)
        if "added" in src:
            cell += " (step added in this report)"
        st = {"Not met": r"\textbf{Not met}"}.get(status, status)
        A(rf"{req.replace('RAL.', '').replace('WEB.', 'WEB.')} & {cell} & {st} \\")
    A(r"\end{longtable}")
    counts = {k: sum(1 for r in rows if r[2] == k) for k in ("Verified", "By demonstration", "Not met", "Missing test")}
    A(f"Of {len(rows)} requirements: {counts['Verified']} verified, {counts['By demonstration']} by demonstration, "
      f"{counts['Not met']} not met" + (f", {counts['Missing test']} without a test" if counts["Missing test"] else "") + ".")

    # -------------------------------------------------------------------- yeniden üretme
    A(r"\section{Reproducing this report}\label{sec:repro}")
    A(r"Test code added for this report (not committed): \path{tests/RobotArm.Simulation.Tests/Ral} (integration cases, "
      r"experiment runner and acceptance runs), \path{tst/evaluate.py} and \path{tst/E*.json}, and the scripts in "
      r"\path{docs/test_raporu/araclar} (\texttt{ral\_*.py}, \texttt{ral\_tarayici.mjs}). Commands, run in the repository "
      r"root:")
    A(r"""\begin{Verbatim}[breaklines,breakanywhere,fontsize=\footnotesize]
dotnet build RobotArm.slnx
python -I docs/test_raporu/araclar/ral_filtreler.py              # IT and WT filters, ral_kosu/filtreler.json
dotnet test tests/RobotArm.Simulation.Tests --filter Category=RalAcceptance
python -I docs/test_raporu/araclar/ral_inceleme.py               # inspections of RAL.AT.28
python -I docs/test_raporu/araclar/ral_it.py
python -I docs/test_raporu/araclar/ral_at.py
node docs/test_raporu/araclar/ral_tarayici.mjs <temporary folder>   # API, page and Chrome; WT.7, WT.8
python -I docs/test_raporu/araclar/ral_wt.py
dotnet test RobotArm.slnx --logger "trx;LogFilePrefix=tumu" --results-directory docs/test_raporu/ral_kosu/trx
python -I docs/test_raporu/araclar/ral_uret.py                   # this file and sonuclar.csv
\end{Verbatim}""")
    A(r"The last command writes this file and \path{docs/test_raporu/sonuclar.csv} (one row per test, the same table).")
    A("")
    A(r"\end{document}")
    return "\n".join(L), codes


def main():
    text, codes = document()
    if UNKNOWN:
        raise SystemExit("unmapped characters: " + " ".join(f"{c} U+{ord(c):04X} {unicodedata.name(c, '?')}" for c in sorted(UNKNOWN)))
    (DOCS / "ral-test-report.tex").write_text(text, encoding="utf-8")
    summary_csv(codes)
    for sec, d in (("IT", IT), ("AT", AT), ("WT", WT)):
        c = count(d["tests"])
        print(f"{sec}: {c[0]} tests, {c[1]} pass, {c[2]} fail, {c[3]} demo")
    print("defects:", ", ".join(f"{k} {v}" for k, v in codes.items()))


if __name__ == "__main__":
    main()
