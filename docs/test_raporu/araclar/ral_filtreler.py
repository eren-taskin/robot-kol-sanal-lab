"""RAL-TRP 1.0: RAL-TST 2.1'deki her `dotnet test --filter` komutunu belgedeki gibi koşturur ve sonucu kaydeder.

  * RAL.IT.n, adım 1: legacy/updated-interface'te belgedeki filtre (eski testler), ardından aynı filtre
    tests/RobotArm.Simulation.Tests'teki RAL vakalarında (Category=RalIntegration; Tablo 4'ün "yazılacak /
    genişletilecek" vakaları, sınıf adlarında belgedeki sınıf adı geçer).
  * RAL.WT.n: depo kökünde `dotnet test RobotArm.slnx --filter ...`.

Her koşu docs/test_raporu/ral_kosu/trx/<ad>.trx'e yazılır; özet ral_kosu/filtreler.json'dadır.
Kullanım (depo kökünde):  python docs/test_raporu/araclar/ral_filtreler.py [--only IT|WT]
"""
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "docs" / "test_raporu" / "ral_kosu"
TRX = OUT / "trx"
LEGACY = ROOT / "legacy" / "updated-interface"
RAL_PROJECT = ROOT / "tests" / "RobotArm.Simulation.Tests"
RAL_RECORDS = RAL_PROJECT / "bin" / "Debug" / "net10.0" / "ral"


def fq(*classes):
    return "|".join("FullyQualifiedName~" + c for c in classes)


IT = {
    1: fq("KinematicsTests", "LinkFramesTests"),
    2: fq("DynamicsTests"),
    3: fq("DynamicsTests"),
    4: fq("LabScenarioTests", "OpenLoopTests"),
    5: fq("LabScenarioTests", "OpenLoopTests"),
    6: fq("MotorTests", "LabScenarioTests"),
    7: fq("SolverTests"),
    8: fq("EnergyTests", "LabScenarioTests"),
    9: fq("ClosedLoopTests", "ClosedLoopSessionTests"),
    10: fq("PidTests"),
    11: fq("ClosedLoopPartsTests", "ClosedLoopTests", "ClosedLoopSessionTests", "PdGravityTests"),
    12: fq("ClosedLoopPartsTests"),
    13: fq("LabSessionTests"),
    14: fq("LabSessionTests"),
    15: fq("ClosedLoopPartsTests", "PickPlaceTests"),
    16: fq("FeasibilityTests", "BoxDropTests", "JamPackingTests", "BasketballTests"),
    17: fq("PushTests", "DoorTests"),
    18: fq("HoopNetTests", "BasketballTests", "BoxDropTests", "StackTests", "DoorTests"),
    19: fq("CollisionTests", "DoorClearanceTests"),
    20: fq("PickPlaceTests", "DrawingTests", "FreehandTests", "ConveyorTests", "JamPackingTests", "DoorTests"),
    21: fq("LiveReadoutTests"),
    22: fq("ScenarioFileTests", "LabSessionTests"),
    23: fq("MetricsAndComparisonTests", "PdGravityTests"),
    24: fq("PresentationTests"),
    26: fq("PerformanceTests"),
    27: None,  # the whole suite
    28: fq("PayloadSignatureTests", "PayloadSignatureRunTests"),
}

WT = {
    1: fq("Equality"),
    2: fq("CoreRules", "Parameters", "Http"),
    3: fq("Http", "TypeScriptMirror"),
    4: fq("Step4", "Pace"),
    5: fq("Step4Tests", "HubTests"),
    6: fq("LiveInput", "LiveRun"),
    8: fq("ParameterFile", "ProbeEngine"),
}


def run(args, cwd):
    p = subprocess.run(args, cwd=cwd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    return p.returncode, p.stdout + p.stderr


def build(target, cwd):
    code, out = run(["dotnet", "build", target, "-nologo", "-clp:Summary"], cwd)
    warn = re.findall(r"(\d+) (?:Uyarı|Warning\(s\))", out)
    err = re.findall(r"(\d+) (?:Hata|Error\(s\))", out)
    return {"target": target, "exit": code, "warnings": int(warn[-1]) if warn else None,
            "errors": int(err[-1]) if err else None}


def trx_counts(path):
    """Counts and per-test outcomes from a .trx file (several test projects give several files)."""
    tests = []
    for f in sorted(path.parent.glob(path.stem + "*.trx")):
        t = f.read_text(encoding="utf-8")
        defs = dict(re.findall(r'<UnitTest name="[^"]*" storage="[^"]*" id="([^"]+)">\s*<Execution[^>]*/>\s*'
                               r'<TestMethod codeBase="[^"]*"[^>]*className="([^"]+)"', t))
        for m in re.finditer(r'<UnitTestResult [^>]*testId="([^"]+)"[^>]*testName="([^"]*)"[^>]*outcome="(\w+)"', t):
            tests.append({"class": defs.get(m.group(1), ""), "name": m.group(2), "outcome": m.group(3)})
    return {"total": len(tests), "passed": sum(x["outcome"] == "Passed" for x in tests),
            "failed": sum(x["outcome"] == "Failed" for x in tests),
            "skipped": sum(x["outcome"] not in ("Passed", "Failed") for x in tests), "tests": tests}


def test(name, target, flt, cwd):
    for old in TRX.glob(name + "*.trx"):
        old.unlink()
    # Çözümde iki test projesi vardır: LogFileName ikisine de aynı adı verir, sonuncusu öbürünü ezer. LogFilePrefix
    # her projeye kendi dosyasını (<ad>_<çatı>_<zaman>.trx) verir; trx_counts hepsini okur.
    log = f"trx;LogFilePrefix={name}" if target.endswith(".slnx") else f"trx;LogFileName={name}.trx"
    args = ["dotnet", "test", target, "--no-build", "-nologo", "--logger", log, "--results-directory", str(TRX)]
    if flt:
        args += ["--filter", flt]
    code, out = run(args, cwd)
    r = trx_counts(TRX / (name + ".trx"))
    r.update({"name": name, "filter": flt, "exit": code, "cwd": str(cwd.relative_to(ROOT)) or ".",
              "no_match": "eşleşen test yok" in out.lower() or "no test matches" in out.lower()})
    print(f"{name}: {r['passed']}/{r['total']} passed, {r['failed']} failed (exit {code})", flush=True)
    return r


def main():
    only = sys.argv[sys.argv.index("--only") + 1] if "--only" in sys.argv else None
    TRX.mkdir(parents=True, exist_ok=True)
    summary_path = OUT / "filtreler.json"
    summary = json.loads(summary_path.read_text(encoding="utf-8")) if summary_path.exists() else {}
    if only in (None, "IT"):
        summary["legacy_build"] = build("RobotArmLab.sln", LEGACY)
        summary["ral_build"] = build(str(RAL_PROJECT), ROOT)
        summary["IT"] = {}
        # Önce bütün takım (IT.27), sonra her testin kendi filtresi: ölçüm kayıtlarını (ral/<kod>/s*.json) en son
        # testin kendi koşusu yazar; IT.26'nın çalışma kümesi ölçümü öbür testlerle aynı anda koşunca bozulur.
        for n, flt in sorted(IT.items(), key=lambda x: x[0] != 27):
            leg = test(f"legacy_IT{n:02d}", "RobotArmLab.sln", flt, LEGACY)
            ral_filter = f"({flt})&Category=RalIntegration" if flt else "Category=RalIntegration"
            ral = test(f"ral_IT{n:02d}", str(RAL_PROJECT), ral_filter, ROOT)
            summary["IT"][str(n)] = {"legacy": leg, "ral": ral}
        # Ölçüm kayıtlarının anlık kopyası: sonraki bir `dotnet test` (ör. bütün çözüm, paralel) onları yeniden yazar.
        shutil.rmtree(OUT / "kayit", ignore_errors=True)
        for d in RAL_RECORDS.glob("RAL.IT.*"):
            shutil.copytree(d, OUT / "kayit" / d.name)
    if only in (None, "WT"):
        summary["slnx_build"] = build("RobotArm.slnx", ROOT)
        summary["WT"] = {str(n): test(f"WT{n}", "RobotArm.slnx", flt, ROOT) for n, flt in WT.items()}
    summary_path.write_text(json.dumps(summary, indent=1, ensure_ascii=False), encoding="utf-8")


if __name__ == "__main__":
    main()
