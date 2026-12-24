import re
from pathlib import Path
from common import require
HERE = Path(__file__).resolve().parent

def static_contract(ids, baseline=None):
    source = (HERE / "CoinShowcase.cs").read_text(encoding="utf8")
    if "T01" in ids:
        require('Showcase", "2.28.1")]' in source, "Wrong release identity")
        prior = (baseline or HERE.parents[1] / "v21919/CoinShowcase.cs").read_text(encoding="utf8")
        require(re.findall(r"\[HarmonyPatch\(.*?\)\]", source, re.S) ==
                re.findall(r"\[HarmonyPatch\(.*?\)\]", prior, re.S), "Harmony declarations changed")
        require(source.count(".PlayProduceOverride(") == 1 and source.count(".SetProduce()") == 1, "Playback ownership")
        require(not re.search(r"\.time\s*=(?!=)|\.Evaluate\(|\.Skill_EndCheck\(|\.OnSkillEndCheckInTimeline\(", source), "Manual timeline intervention")
        require("t*60" in source and "start=third?489:670" in source and "f<(third?1820:670)" in source and
                "brake=third?ReturnB:948" in source, "Carrier guard")
    if "T08" in ids or "T29" in ids:
        # Selection now intentionally shares a draw with the UI. Pin its
        # invariants here and exercise the actual reflection calls in Sim.T08.
        shows = source.split("internal static class Shows", 1)[1].split("[BepInPlugin(", 1)[0]
        reserve = shows.split("static bool ReserveCombo(int actor)", 1)[1].split("internal static string PlannedBranch", 1)[0]
        preview = shows.split("static string PlannedBranch(int actor)", 1)[1].split("internal static void ClearPlans", 1)[0]
        mark = shows.split("static void Mark(", 1)[1].split("static void Select(", 1)[0]
        require(source.count("RandomNumberGenerator.") == 1 and
                "RandomNumberGenerator.GetInt32(2) == 0" in reserve and
                shows.count("ReserveCombo(actor)") == 2, "Expected one shared RNG path")
        require("!First.IsSpent && First.CanPreview" in preview and
                not any(s in preview for s in ("Addressables", "First.Open(", "Select(", "Mark(")),
                "Preview must not load or start a presentation")
        require(shows.count("nextCombo.Remove(") == 1 and
                re.search(r"cast\.Started\s*=\s*true;\s*if\s*\(!cast\.Intro && !cast\.Field\)\s*nextCombo\.Remove\(", mark),
                "Only a started S4/S5 cast may consume the reservation")
        require("Shows.CheckPlanScene();" in source and "Retire(actor, c)" in preview and
                all(token in shows for token in ("internal BattleSkillViewer Viewer;", "internal CharacterAppearance Actor;",
                    "Viewer = viewer, Actor = appearance", "last.Viewer == viewer", "!last.Viewer.IsEnd",
                    "!last.Viewer.IsCancel", "(last.Version == version || !last.Started)")), "S7 viewer identity")
    if "T09" in ids:
        require("Quaternion.Euler(" not in source and "floor fallback" not in source, "Artificial fall")
    if "T19" in ids or "T20" in ids:
        footing = source.split("static float GroundedPivot(", 1)[1].split("static void TraceAnchor(", 1)[0]
        require("art.position.y-feet.position.y" in footing and "copy.localScale.y" in footing and
                ".bounds" not in footing and "Floor(" not in source and "GetPixels" not in source,
                "Anchor target copies to the live unit, independent of canvas padding")
    if "T11" in ids or "T12" in ids:
        guard = source.split("class NativeSlashGuard", 1)[1].split("class Cruise", 1)[0]
        for token in ("Instantiate(", "Simulate(", "randomSeed", "Distortion", "BlackWhite_Screen_Filter",
                      ".position=", ".rotation=", ".localPosition=", ".localScale=", ".localRotation="):
            require(token not in guard, "FX side effect: " + token)
        require("new Material(source)" in guard and "Obj.Destroy(copy)" in guard, "Material lifetime")
    if "T16" in ids:
        require(source.count("[HarmonyPatch(") == 11, "Unexpected Harmony target count")
        require(not re.search(r"Time\.timeScale\s*=(?!=)|\.(EndSkillAction|ReleaseSkillActor|SetIsPause|ResetTimeline)\(", source),
                "Global pause or combat intervention")
        for token in ("10414", "GameAssembly", "StarNative.", "StarHud.", "UnityEngine.Random", "Time.timeScale="):
            require(token not in source, "Unexpected coupling: " + token)


    if "T21" in ids or "T22" in ids:
        pace = source.split("void Pace(", 1)[1].split("internal void Draw(", 1)[0]
        require(all(token in pace for token in ("coin==1&&f>=1000", "coin==2&&f>=1190", "!Attack(before,f)",
                "f-Start[coin-1]-local", "Math.Clamp(1-lead/Math.Max(left,12),.84,1.0)", "if(lead>0)",
                "if(left<8)target=.30", "d.Pause()", "now-waitAt>=3")), "Dual-clock boundaries")
    if "T24" in ids or "T25" in ids:
        cruise = source.split("internal sealed class Cruise", 1)[1].split("internal static void CompleteObserved", 1)[0]
        require(all(token in cruise for token in ("ReturnB=585,TargetB=590", "third?7.0:4.5", "2*step/prior",
                "599-local", "Math.Abs(h.GetSpeed()-1)<1e-6", "h.GetTime()*60>=ReturnB")),
                "Carrier release before the two HitCheakers")
        require("r.tail.CanReturn(ad)&&TransitionController.Covered(r)" in source and
                source.count(".Stop();") == 1 and "if(r.dir!=null)r.dir.Stop();" in source and
                "r.dir==r.actor._playableDirector" in source and "rig.RestoreBattleViewAfterProduce();" in source and
                "q.forceRenderingOff=false;" in source, "Early finish must only release the story")
    if "T26" in ids or "T27" in ids or "T30" in ids:
        cover = source.split("static class TransitionController", 1)[1].split("// StagePulse survives", 1)[0]
        require(cover.count("Il2CppType.Of<Image>()") == 2 and cover.count("raycastTarget=false") == 2 and
                "SpriteMeshType.FullRect" in cover and "anchorMin=new Vector2(0,0)" in cover and
                "anchorMax=new Vector2(1,1)" in cover and "offsetMin=rect.offsetMax=new Vector2(0,0)" in cover and
                all(token not in cover for token in ("Material", "Shader", "Compensate", "white.color", "Color.black",
                    "1-.979f", "shakeStart", "1.85", "1780", "1968", ".88f : 0")),
                "Independent mist and full-screen coverage")
        require("StopShakeCam" not in source and "f>=1780" not in source and "now-peakStart>=12.0/60" not in source
                and all(token in cover for token in ("PeakA=744,SpanA=12,PeakB=1870,SpanB=10", "star?SpanB:SpanA",
                    "245/255f,242/255f,235/255f", "1f,253/255f,247/255f", "dx*dx+dy*dy+dz*dz<.0025",
                    "Quaternion.Angle(q,rotation)<.45f", "Math.Abs(c.fieldOfView-fov)<.25f",
                    "stable>=2&&now-returnAt>=.10", "star?.20:.22", "quick?6:12")),
                "Paper white transition and camera deadlines")
        require("next.GetSkillActor()" not in cover and "if(__2==0)First.Interrupt" not in source and
                "First.Interrupt(__instance);" in source and "fromAlpha=image.color.a" in cover and
                "next==sourceViewer&&v.SkillPresentationVersion==sourceVersion" in cover, "Next action gate")


