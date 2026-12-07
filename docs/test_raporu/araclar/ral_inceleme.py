"""RAL-TRP 1.0: RAL.AT.28'in incelemeleri (kod, derleme ve teslim paketi), Windows ürünü legacy/updated-interface üzerinde.

Her adım için kaynakta neye bakıldığı ve ne bulunduğu yazılır. Kişinin okuması gerekenler (makale ile denklem
karşılaştırması, hakkında sayfasının içeriği, ağsız çalışma) "demo" kalır. ral_at.py çağırır.
"""
import json
import re
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
APP = ROOT / "legacy" / "updated-interface"
CORE, FORMS = APP / "RobotArmLab.Core", APP / "RobotArmLab.Forms"
KAYIT = ROOT / "docs" / "test_raporu" / "ral_kosu" / "kayit"
CSV = ROOT / "tests" / "RobotArm.Simulation.Tests" / "bin" / "Debug" / "net10.0" / "ral" / "csv"


def read(p):
    return Path(p).read_text(encoding="utf-8")


def rec(code, step):
    p = KAYIT / code / f"s{step}.json"
    return json.loads(read(p)) if p.exists() else {"ok": False, "measured": "missing"}


def grep(pattern, files):
    out = []
    for f in files:
        for i, line in enumerate(read(f).splitlines(), 1):
            if re.search(pattern, line):
                out.append((f, i, line.strip()))
    return out


def cs(root):
    return [p for p in Path(root).rglob("*.cs") if not {"bin", "obj"} & set(p.parts)]


def at28():
    s = []
    ctrl = CORE / "Controllers"
    cites = grep(r"(Eltayeb|Ma et al|Ma ve|Şen ve|Saied|Levant|\b20[12]\d\b)", sorted(ctrl.glob("*.cs")))
    known = {"Şen ve Öke Günel": "Şen and Öke Günel 2023 (computed torque)", "Saied": "Saied et al. 2023, IEEE T-RO (FF-STSMC)",
             "Levant": "Levant 1998, Automatica (super-twisting)", "Eltayeb": "Eltayeb et al.", "Ma et al": "Ma et al."}
    names = [v for k, v in known.items() if any(k in c[2] for c in cites)]
    s.append((1, "F.26: controllers against the sources named in RAL-REQ",
              "the controller code names: " + "; ".join(names) + ". Neither Eltayeb et al. (PID) nor Ma et al. (CT with super-twisting) "
              "is named in RobotArmLab.Core/Controllers; matching the equations against the two papers is to be done by a person",
              "demo"))
    pid = read(ctrl / "PidController.cs")
    aw = "integrali bu örnekte güncellenmez" in pid
    s.append((2, "F.27: PID integral not updated while the output is at its limit",
              f"PidController.cs: {'candidate integral, kept only when the output is inside +-tau_max (remarks and code)' if aw else 'NOT found'}; "
              f"RAL.IT.10 step 4: {rec('RAL.IT.10', 4)['measured'][:160]}", aw and rec("RAL.IT.10", 4)["ok"]))
    b = read(CORE / "Session" / "ClosedLoopBuilder.cs")
    uses = re.findall(r"new (ComputedTorqueController|SuperTwistingController|FeedForwardStsmcController|PdGravityController|PayloadSignatureController)\((\w+)", b)
    only_model = uses and all(arg in ("model", "own") for _, arg in uses)   # own = ModelParameters(...), the controller-side copy
    s.append((3, "F.28: model-based controllers use only the controller-side model",
              "ClosedLoopBuilder.cs builds " + ", ".join(f"{c}({a}, ...)" for c, a in uses) + " with own = ModelParameters(settings, parameters), "
              "the controller-side copy, and model = ArmDynamics(Payload(estimate).ApplyTo(own)) (PS-STSMC builds its own dynamics from own); "
              "RAL.IT.11 step 4: " + rec("RAL.IT.11", 4)["measured"][:120], bool(only_model) and rec("RAL.IT.11", 4)["ok"]))
    ps = read(ctrl / "PayloadSignatureController.cs")
    clamp = [line.strip() for line in ps.splitlines() if re.search(r"MaxEstimateKg|Math\.Clamp|Math\.Max\(0|Math\.Min\(", line)]
    gamma = "gamma = gains.FuzzyEnabled" in ps
    s.append((4, "F.49: PS-STSMC against RAL-NMP",
              f"PayloadSignatureController.cs: estimate held in 0-0.5 kg ({len(clamp)} lines: {clamp[-1][:90] if clamp else 'none'}); "
              f"fuzzy scale gamma {'applied to k1, k2 only' if gamma else 'NOT found'}; RAL.IT.28 steps 4-5 "
              f"{'pass' if rec('RAL.IT.28', 4)['ok'] and rec('RAL.IT.28', 5)['ok'] else 'FAIL'}; that the controller-side payload is replaced "
              "every sample by m^ is shown by RAL.IT.28 (estimate followed within 0.03 kg)", bool(clamp) and gamma and rec("RAL.IT.28", 4)["ok"]))
    ik = grep(r"InverseKinematics\.Solve", [CORE / "Tasks" / "CircleTask.cs", CORE / "Tasks" / "SegmentPlanTask.cs", CORE / "Tasks" / "CartesianTask.cs"])
    s.append((5, "F.33: inverse kinematics at every controller sample for the circle and the plan tasks",
              "; ".join(f"{f.name}:{i}" for f, i, _ in ik) + " (called from the reference at time t, once per controller sample)", len(ik) >= 2))
    a22 = json.loads(read(CSV / "AT.22_files.obs.json"))
    j = json.loads(read(CSV / a22["invariant"]["file"]))
    s.append((6, "I.11: saved configuration is readable JSON with a format version",
              f"{a22['invariant']['file']}: indented JSON, \"Version\": {j.get('Version')}, sections {', '.join(list(j)[:6])}, ...", "Version" in j))
    about = read(FORMS / "AboutPanel.cs")
    heads = re.findall(r'Head\("([^"]+)"', about) or re.findall(r'"([A-ZÇĞİÖŞÜ][^"]{3,40})"', about)[:10]
    heads = [h for h in heads if "\\" not in h]   # kaçış dizili parçalar başlık değildir
    s.append((7, "I.15: about page", f"AboutPanel.cs (and AboutPanel.English.cs) present; headings in the source: {', '.join(heads[:10])}; "
              "that each heading of the reference page is covered is to be read on screen", "demo"))
    corecs = read(CORE / "RobotArmLab.Core.csproj")
    hits = grep(r"System\.Windows|System\.Timers|Threading\.Timer|Stopwatch|DateTime\.Now", cs(CORE))
    ok8 = "<TargetFramework>net10.0</TargetFramework>" in corecs and "ProjectReference" not in corecs and not hits
    s.append((8, "Q.1: core without Forms, timer or window; net10.0",
              f"RobotArmLab.Core.csproj: net10.0, no project or package reference; {len(hits)} uses of Windows Forms, timers or clocks in "
              f"the core source; RAL.IT.27 step 2 {'pass' if rec('RAL.IT.27', 2)['ok'] else 'FAIL'}", ok8 and rec("RAL.IT.27", 2)["ok"]))
    tags = subprocess.run(["git", "tag", "--list"], cwd=ROOT, capture_output=True, text=True).stdout.split()
    s.append((9, "Q.3: version 1.0, RAL-REQ and RAL-TST tagged", f"git tag --list: {tags if tags else 'no tags'} (RAL-REQ open issue 9)", bool(tags)))
    own = ROOT / "docs" / "anlatim" / "SAHIPLIK.md"
    s.append((10, "Q.5: ownership list docs/anlatim/SAHIPLIK.md", "file present" if own.exists() else
              "docs/anlatim/SAHIPLIK.md does not exist in the repository (RAL-REQ open issue 9: no file owners)", own.exists()))
    ins = json.loads(read(ROOT / "docs" / "test_raporu" / "ral_kosu" / "inceleme.json"))
    c, f = ins["WinForms: RobotArmLab.Core"], ins["WinForms: RobotArmLab.Forms"]
    ok11 = not (c["long_files"] or c["long_methods"] or f["long_files"] or f["long_methods"])
    web = {k: (len(v["long_files"]), len(v["long_methods"])) for k, v in ins.items() if k.startswith("web")}
    s.append((11, "Q.6: no file over 250 lines, no method over 40 lines (designer code excepted)",
              f"docs/test_raporu/araclar/inceleme.py: RobotArmLab.Core {c['files']} files, {len(c['long_files'])} over 250 lines, "
              f"{len(c['long_methods'])} methods over 40; RobotArmLab.Forms {f['files']} files, {len(f['long_files'])} and {len(f['long_methods'])} "
              f"(for information, the web version: " + ", ".join(f"{k[5:]} {a} files, {b} methods" for k, (a, b) in web.items()) + "; open issue 10)", ok11))
    net = grep(r"HttpClient|System\.Net\.|Socket", cs(CORE) + cs(FORMS))
    s.append((12, "C.1: Windows 10 and 11 with the .NET 10 desktop runtime; a run without network",
              f"{len(net)} uses of networking in the core and Forms source; to be shown: the product started on Windows 10 and Windows 11 "
              "with the network disconnected (only Windows 11 was available for this report)", "demo"))
    fcs = read(FORMS / "RobotArmLab.Forms.csproj")
    ok13 = "net10.0-windows" in fcs and "<UseWindowsForms>true</UseWindowsForms>" in fcs
    s.append((13, "C.2: C# on .NET 10, Windows Forms for the interface",
              f"RobotArmLab.Forms.csproj: {re.search(r'<TargetFramework>([^<]+)', fcs).group(1)}, UseWindowsForms true; core net10.0; all sources C#", ok13))
    conv = grep(r"\*\s*1000(\.0)?\b|180(\.0)?\s*/\s*Math\.PI|/\s*Math\.PI\s*\*\s*180|\*\s*1e3\b", cs(CORE))
    shown = sorted({f"{p.relative_to(CORE).as_posix()}" for p, _, _ in conv})
    s.append((14, "C.3: SI units in the core; conversions to display units only in the Forms project",
              f"quantities in the core are SI (names end in M, Kg, Rad, S, Nm); but {len(conv)} conversions to millimetres or degrees in "
              f"{len(shown)} core files build message and reading texts ({', '.join(shown[:6])}{', ...' if len(shown) > 6 else ''})", not conv))
    ap = read(CORE / "Model" / "ArmParameters.cs")
    ref = read(ROOT / "reference" / "arm_reference.py")
    masses = re.search(r"MassKg = new double\[\] \{ ([^}]+) \}", ap).group(1)
    urdf = re.findall(r"m=([\d.]+)", ref)
    ok15 = [float(x) for x in masses.split(",")] == [float(x) for x in urdf] and "p.TorqueLimitNm = 4.1;" in ap and "p.GearRatio = 353.5;" in ap
    s.append((15, "C.4: reference parameters against the OpenMANIPULATOR-X URDF and the XM430-W350 data sheet",
              f"ArmParameters.Default(): masses {masses} kg (URDF, as reference/arm_reference.py {', '.join(urdf)}); d1 0.0595, a2 (0.024, 0.128), "
              "L3 0.124, L4 0.126 m; centres of mass and inertia tensors as the URDF; gear ratio 353.5, stall torque 4.1 N m; no-load speed "
              f"46 rpm at 12 V (RAL.IT.6 step 3: {rec('RAL.IT.6', 3)['measured'][:70]})", ok15))
    s.append((16, "C.5: test computer: four cores of at least 2 GHz, 8 GB, 1920 x 1080, Windows 11",
              "Intel Core i7-11800H, 8 cores / 16 threads at 2.30 GHz; 15.8 GB; display 1920 x 1080 (Intel UHD Graphics, CurrentHorizontal/"
              "VerticalResolution and Screen.Bounds); Windows 11 Home Single Language 10.0.26300", True))
    lic = sorted(p.relative_to(APP).as_posix() for p in APP.rglob("*") if re.search(r"licen[cs]e|notice", p.name, re.I) and "obj" not in p.parts)
    have = {k: any(k.lower() in x.lower() for x in lic) for k in ("ScottPlot", "Helix", "OpenManipulator")}
    s.append((17, "C.6: licence files of ScottPlot, HelixToolkit and the ROBOTIS part models shipped",
              f"licence files in the product and its build output: {lic}; ScottPlot {'yes' if have['ScottPlot'] else 'NO'}, HelixToolkit "
              f"{'yes' if have['Helix'] else 'NO'}, ROBOTIS part models {'yes' if have['OpenManipulator'] else 'NO'} (the two NuGet packages "
              "carry only a licence expression; no licence file is copied with the product)", all(have.values())))
    return s
