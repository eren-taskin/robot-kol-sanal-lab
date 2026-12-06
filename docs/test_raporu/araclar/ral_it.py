"""RAL-TRP 1.0: RAL-TST 2.1 entegrasyon testlerinin (RAL.IT.n) yargısı.

Adım 1 (derleme ve belgedeki filtre): ral_kosu/filtreler.json (ral_filtreler.py). Sonraki adımlar ("Check case k in the
test output") iki kaynaktan gelir:
  R  tests/RobotArm.Simulation.Tests/Ral/Integration'daki RAL vakası (Tablo 4'ün "yazılacak / genişletilecek" dediği
     sayılar): ral_kosu/kayit/RAL.IT.n/s<adım>.json, ölçülen değer ve sonuç testin kendisinden;
  L  legacy/updated-interface'teki adı verilen testler: filtre koşusundaki sonuçları (trx). Ölçülen değer testin adı,
     denetlediği ve sonucudur.
"""
import html
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
RUN = ROOT / "docs" / "test_raporu" / "ral_kosu"

# Doğrudan legacy testleriyle denetlenen vakalar: (adım, ne beklenir, [sınıf.yöntem önekleri], ne denetler).
L = {
    15: [(2, "quintic move starts and ends at rest; rate and acceleration match numerical derivatives",
          ["ClosedLoopPartsTests.QuinticStartsAndEndsAtRestAndMatchesNumericalDerivatives"]),
         (3, "circle on the circle at every sample; Cartesian move ends at its target; unreachable circle or target reported",
          ["ClosedLoopPartsTests.CircleTaskPutsTheToolOnTheCircle", "ClosedLoopPartsTests.CartesianTaskEndsAtTheTargetAndRejectsUnreachableOnes",
           "ClosedLoopPartsTests.CircleOutsideTheWorkspaceIsReported"]),
         (4, "plan segments start and end at zero speed; reference tool point = planned point within 1e-9 m",
          ["PickPlaceTests.ReferenceToolPointMatchesPlanPoint", "PickPlaceTests.WholePlanIsReachableWithinJointLimits",
           "PickPlaceTests.PhasesGripperAndBlockFollowThePlan"])],
    17: [(2, "tool Jacobian matches finite differences of the forward kinematics",
          ["DoorTests.ToolJacobianMatchesFiniteDifferencesOfForwardKinematics"]),
         (3, "torques J^T F do the same virtual work as the force within 1e-12",
          ["PushTests.PushTorquesDoTheSameVirtualWorkAsTheForce", "DoorTests.ForceTorqueMappingConservesPower"]),
         (4, "side push at q = 0 loads only the base with F times the reach", ["PushTests.SidePushTurnsTheBase"]),
         (5, "push at 4 s under CT: deflection 0.05-0.2 rad, error below 1e-4 rad by 6.5 s; live push needs no reset, shows in the state",
          ["PushTests.ScheduledPushKnocksTheArmAndComputedTorqueRecovers", "PushTests.LivePushNeedsNoResetAndShowsInStatus"])],
    18: [(2, "ball: through the middle scores and settles, on the rim misses, at the board bounces back, drag slows a little, net slows "
             "below free fall, bounces off arm and post",
          ["HoopNetTests.", "BasketballTests.BallDroppedThroughTheMiddleScoresAndSettles", "BasketballTests.BallDroppedOnTheRimBouncesOffAndMisses",
           "BasketballTests.BallThrownAtTheBoardBouncesBack"]),
         (3, "block over the middle lands in the box, on the wall tips, beside falls to the table",
          ["BoxDropTests.BlockDroppedOverTheMiddleLandsInTheBox", "BoxDropTests.BlockDroppedOnTheWallTopTipsAndBlockDroppedBesideFallsToTheTable"]),
         (4, "tower block off centre topples, centred stays", ["StackTests.OffsetBlockTopplesAndCenteredBlockStays"]),
         (5, "released door closes within its stops; gripper holds the handle only when close and loses it when pulled away",
          ["DoorTests.ReleasedDoorClosesByItselfAndStaysWithinItsStops", "DoorTests.GripperGraspsOnlyNearTheHandleAndLosesItWhenPulledAway"])],
    19: [(2, "point-to-box distance zero inside, Euclidean outside", ["CollisionTests.PointToBoxDistanceIsZeroInsideAndEuclideanOutside"]),
         (3, "arm reaching into a box reported with the part", ["CollisionTests.ArmReachingIntoABoxIsReportedWithThePart"]),
         (4, "obstacle task: straight carrying reports gripper-obstacle contact; avoiding reports none",
          ["CollisionTests.CarryingStraightHitsTheObstacle", "CollisionTests.AvoidingTheObstacleCarriesTheBlockOverItWithoutContact"]),
         (5, "no other task touches its own scenery", ["CollisionTests.OtherTasksDoNotTouchTheirScenery"]),
         (6, "planned door motion keeps the arm clear of door and wall",
          ["DoorClearanceTests.ArmNeverPassesThroughTheDoorOrTheWall", "DoorClearanceTests.OldLayoutWouldHavePutTheFingersIntoTheDoor"])],
    20: [(2, "pick and place: every planned point reachable; phase, gripper, block follow the plan; payload changes at grasp and release",
          ["PickPlaceTests."]),
         (3, "drawing: shapes and texts KON445E, itü robot, 0123456789 reachable; Q and 11 characters rejected; pen down only while "
             "drawing, parks beside the paper",
          ["DrawingTests.EveryShapeIsReachable", "DrawingTests.InvalidTextIsReportedInTurkish", "DrawingTests.PenIsDownOnlyWhileDrawingAndSquareCornersAreVisited",
           "DrawingTests.PenParksBesideThePaperWhenDone"]),
         (4, "free hand: straight line reduces to its ends, circle keeps its shape, closed loop inks every stroke",
          ["FreehandTests.StraightLineCollapsesToItsEndsAndOutsidePointsAreClamped", "FreehandTests.CircleKeepsItsShapeWithinTolerance",
           "FreehandTests.ClosedLoopInksEverySketchStroke"]),
         (5, "packing: jar at the catch point at grasp time, tool at belt speed, fingertips above the crate walls",
          ["ConveyorTests.JarReachesTheCatchPointExactlyAtGraspTime", "ConveyorTests.ToolMatchesTheBeltSpeedAfterCatchingUp",
           "ConveyorTests.FingertipsStayAboveTheCrateWallsThroughoutTheTask"]),
         (6, "door: without the bell the arm waits; the bell starts the cycle; customers walk only through a wide open door",
          ["DoorTests.WithoutTheButtonTheArmWaitsAndTheButtonStartsTheCycle", "DoorTests.CustomersWalkOnlyThroughAWideOpenDoor"])],
    21: [(2, "open loop: tool position, no tracking error", ["LiveReadoutTests.OpenLoopReadoutHasToolPositionButNoError"]),
         (3, "carried block between the fingers; state names the phase", ["LiveReadoutTests.CarriedBlockSitsBetweenTheFingersAndStatusShowsPhase"]),
         (4, "PD+G feed-forward off: the state warns", ["LiveReadoutTests.PdGravityStatusWarnsWhenFeedForwardIsOff"]),
         (5, "numerical fault reported as a fault", ["LiveReadoutTests.FaultIsReportedAsFault"]),
         (6, "tool trail evenly spaced and bounded; ink follows the pen", ["LiveReadoutTests.TrailIsSpacedAndCappedAndInkFollowsThePen"])],
    23: [(2, "metrics of a hand-made signal equal their known values; settling undefined when the run ends outside the band",
          ["MetricsAndComparisonTests.MetricsOfAHandMadeSignalAreTheKnownValues", "MetricsAndComparisonTests.SettlingIsNaNWhenTheRunEndsOutsideTheBand"])],
    24: [(2, "every step of the prepared presentation sets up a valid run", ["PresentationTests.EveryDefaultStepSetsUpAValidRun"]),
         (3, "runner: gravity feed-forward off at 5 s and on at 10 s in step 2, push at 4 s in step 3, each within one sample",
          ["PresentationTests.RunnerTogglesGravityAndPushesOnTime"])],
    28: [(2, "controller model linear in the payload (20 states, 1e-9 N m); signature = Euler-Lagrange torque of 1 kg at the tool (1e-6)",
          ["PayloadSignatureTests.RAL.IT.28: ID(m)", "PayloadSignatureTests.RAL.IT.28: imza", "PayloadSignatureTests.RAL.IT.28: sarsıntısız"]),
         (3, "fuzzy supervisor at its four table points (0.4, 1.0, 1.0, 0.7) within 1e-12; inputs saturate at 1",
          ["PayloadSignatureTests.RAL.IT.28: bulanık tablo"]),
         (6, "with the fuzzy supervisor on, steady error after 3 s and mean torque change smaller than off",
          ["PayloadSignatureRunTests.RAL.IT.28: bulanık açık"]),
         (7, "live readings give m^, gain scale and carried payload; label names PS-STSMC; empty estimate for other controllers",
          ["PayloadSignatureRunTests.RAL.IT.28: canlı okuma"])],
}

# RAL vakasının yanında aynı adımı denetleyen legacy testleri (ölçülen değere eklenir).
ALSO = {
    (23, 3): ["MetricsAndComparisonTests.CompareControllersIsDeterministicAndLeavesTheSessionAlone", "PdGravityTests.ComparisonListsPdGravityAsFifthController"],
    (28, 4): ["PayloadSignatureRunTests.RAL.IT.28: referans hareket"],
    (28, 5): ["PayloadSignatureRunTests.RAL.IT.28: yörüngede", "PayloadSignatureRunTests.RAL.IT.28: kapı görevi"],
    (16, 2): ["FeasibilityTests.", "BoxDropTests.TooHighBoxIsReported", "JamPackingTests.TooFastBeltIsRefused", "BasketballTests.UnreachableHoopIsReported"],
    (16, 3): ["FeasibilityTests.BlockCanStartAnywhereReachableAndIsCarriedFromThere"],
    (22, 2): ["ScenarioFileTests.SaveThenLoadRestoresEverySetting", "ScenarioFileTests.LoadedScenarioRunsExactlyLikeTheOriginal"],
    (22, 3): ["ScenarioFileTests.BrokenFileLeavesTheSessionUntouched"],
}

TITLES = {1: "Forward and inverse kinematics", 2: "Inertia matrix and gravity", 3: "Free motion", 4: "Fall to the table", 5: "Rest in orbit",
          6: "Torque limit and motor", 7: "Order of the solvers", 8: "Energy conservation", 9: "Sampling and hold", 10: "PID algorithm",
          11: "Model-based controllers", 12: "Sensor model", 13: "Determinism", 14: "Non-finite state", 15: "References and paths",
          16: "Feasibility check", 17: "Push and Jacobian", 18: "Objects", 19: "Contact detection", 20: "Task plans", 21: "Live readings",
          22: "Files", 23: "Metrics and comparison", 24: "Presentation script", 26: "Long run and memory", 27: "Core without a window",
          28: "Payload-signature controller (PS-STSMC)"}


def legacy_tests(run, prefixes):
    found = []
    for t in run["tests"]:
        cls = t["class"].split(".")[-1]
        name = html.unescape(t["name"])
        short = name.split(".")[-1] if name.startswith("RobotArmLab.") else name
        key = f"{cls}.{short}"
        if any(key.startswith(p) for p in prefixes):
            found.append((key, t["outcome"]))
    return found


def describe(found):
    if not found:
        return "no matching test found"
    passed = sum(o == "Passed" for _, o in found)
    names = sorted({k.split("(")[0] for k, _ in found})
    return f"{', '.join(names)}: {passed} of {len(found)} passed"


def judge():
    filt = json.loads((RUN / "filtreler.json").read_text(encoding="utf-8"))
    lb, rb = filt["legacy_build"], filt["ral_build"]
    out = []
    for n, title in TITLES.items():
        run = filt["IT"][str(n)]
        leg, ral = run["legacy"], run["ral"]
        own = [t for t in ral["tests"] if f"RalIt{n:02d}" in t["class"]]
        own_failed = [t for t in own if t["outcome"] != "Passed"]
        flt = run["legacy"]["filter"] or "(whole suite)"
        txt = (f"legacy/updated-interface: build {lb['warnings']} warnings, {lb['errors']} errors; dotnet test --filter \"{flt}\": "
               f"{leg['passed']} passed, {leg['failed']} failed of {leg['total']}")
        if n == 27:
            others = sorted({t["class"].split(".")[-1] for t in ral["tests"] if t["outcome"] != "Passed"})
            txt += (f"; for information, all RAL cases (Category=RalIntegration): {ral['passed']} passed, {ral['failed']} failed of "
                    f"{ral['total']} (the failures belong to {', '.join(others)} and are judged there)")
        if own:
            txt += (f"; RAL cases of this test in tests/RobotArm.Simulation.Tests ({', '.join(sorted({t['class'].split('.')[-1] for t in own}))}): "
                    f"{len(own) - len(own_failed)} passed, {len(own_failed)} failed")
        ok1 = lb["errors"] == 0 and leg["failed"] == 0 and not own_failed
        steps = [{"n": 1, "what": "build and the filter of the test", "measured": txt, "result": "pass" if ok1 else "fail"}]
        recs = sorted((RUN / "kayit" / f"RAL.IT.{n}").glob("s*.json"), key=lambda p: int(p.stem[1:])) if (RUN / "kayit" / f"RAL.IT.{n}").exists() else []
        for p in recs:
            r = json.loads(p.read_text(encoding="utf-8"))
            m = r["measured"]
            if (n, r["step"]) in ALSO:
                m += f" [also: {describe(legacy_tests(leg, ALSO[(n, r['step'])]))}]"
            steps.append({"n": r["step"], "what": f"case {r['step'] - 1}", "measured": m, "result": "pass" if r["ok"] else "fail",
                          "source": "RAL case"})
        for k, what, prefixes in L.get(n, []):
            found = legacy_tests(leg, prefixes)
            ok = bool(found) and all(o == "Passed" for _, o in found)
            steps.append({"n": k, "what": what, "measured": describe(found), "result": "pass" if ok else "fail", "source": "legacy test"})
        steps.sort(key=lambda s: s["n"])
        res = "fail" if any(s["result"] == "fail" for s in steps) else "pass"
        out.append({"num": f"RAL.IT.{n}", "title": title, "steps": steps, "result": res,
                    "runs": [f"trx/legacy_IT{n:02d}.trx", f"trx/ral_IT{n:02d}.trx"] + [f"kayit/RAL.IT.{n}/{p.name}" for p in recs]})
    (RUN / "it.json").write_text(json.dumps({"tests": out, "withdrawn": {"RAL.IT.25": "withdrawn in RAL-TST 2.1"}}, indent=1,
                                            ensure_ascii=False), encoding="utf-8")
    for t in out:
        print(t["num"], t["result"], [(s["n"], s["result"]) for s in t["steps"]])


if __name__ == "__main__":
    judge()
