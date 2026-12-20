// v2.28 S8 selective UI accessory.
using System;
using System.Collections.Generic;
using SD;
using BattleUI;
using UnityEngine;
using UnityEngine.Timeline;
#if !OFFLINE_TEST
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
#endif

[assembly:System.Reflection.AssemblyVersion("2.28.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("2.28.0.0")]
namespace CertainSinclair.StarHud
{
    // Dedicated, reversible visual masks. No global SetUIHidden, no SetActive, no changes
    // to encounter direction, damage values, participant state, or UI animation clocks.
    internal sealed class PresentationMask
    {
        internal const string Box = "[Canvas]BattleRetterBoxUI/";
        internal const string Outer = Box + "[Script]OutterEffectContoller/";
        internal const string Total = Box + "[Script]BattleEncounterDamageTypoController";
        internal const string Gold = Outer + "FX_UI_Battle_OutterGradiant_2";
        internal const string Perspective = "[Canvas]PerspectiveUI/";
        internal const string Safe = Perspective + "SafeArea";
        internal const string Basic = "[Canvas,Script]BattleUIController/SafeArea/";
        internal const string Menu = Safe + "/[Script]EvilStockController/[Rect]ActiveControl/[Rect]Pivot_Right/[Rect]Setting_PauseButtonField";
        internal const string Rim = Perspective + "[Script]VinetteController";
        internal static readonly string[] Panels = {
            Safe, Basic + "[Script]NewOperationController/[Rect]ActiveControl",
            Basic + "[Script]AnnouncerUIController", "[Canvas]TutorialUIManager/[Rect]SettingUI",
            Outer+"canvas", Box+"DialogHolder", Box+"DialogHolder_Mid", Box+"DialogHolder_Upper",
            "[Canvas]BattleFrontUI/[Rect]SubtitleRoot"
        };
        internal static readonly string[] UnitPanels = {
            "[Canvas]UpperUI/[Layout]UpperUI", "[Canvas]UpperUI/[Script]BufTypo",
            "[Canvas]UIByDirection", "[Canvas]BottomUI",
            "[Canvas]BottomUI/[Rect]Pivot/[Cg]ForHighlighted/[Script]BottomBufUI"
        };
        readonly List<CanvasGroup> groups = new List<CanvasGroup>();
        readonly List<Transform> branches = new List<Transform>();
        readonly List<Renderer> held = new List<Renderer>();
        readonly HashSet<int> visited = new HashSet<int>();
        readonly HashSet<int> rendererIds = new HashSet<int>();
        readonly HashSet<int> unitIds = new HashSet<int>();
        Transform unitParent, gold, total, rim;
        int lastCoin, tickCount;
        bool goldSeen, totalSeen, rimSeen;
        double nextScan;

        void Cover(Transform item)
        {
            if (item == null || !visited.Add(item.GetInstanceID())) return;
            // The selected attachment points have no built-in opacity group in either
            // supported scene. Never edit a group's opacity if another owner added it.
            if (item.GetComponent<CanvasGroup>() != null) {
                Hud.Warn("1101806 | existing UI mask, leaving branch untouched: " + item.name);
                return;
            }
            var group = item.gameObject.AddComponent<CanvasGroup>();
            if (group == null) throw new InvalidOperationException("Cannot mask " + item.name);
            groups.Add(group);
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            branches.Add(item);
        }

        void AddUnit(BattleUnitView view)
        {
            if (view == null) return;
            var pivot = view.ZPivot;
            if (pivot == null || !unitIds.Add(pivot.GetInstanceID())) return;
            foreach (var name in UnitPanels) Cover(pivot.Find(name));
        }

        void BindUnits()
        {
            if (unitParent == null) return;
            var all = unitParent.GetComponentsInChildren<BattleUnitView>(false);
            for (int i = 0; i < all.Length; ++i) AddUnit(all[i]);
        }

        // CanvasGroup does not hide 3D UI sparks. Limit searches to visible HUD
        // branches. Never traverse a unit skin, the frame, a camera or the scene.
        void CoverSparks()
        {
            for (int i=0; i<branches.Count; ++i)
            {
                var b = branches[i];
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                var list = b.GetComponentsInChildren<Renderer>(false);
                for (int j=0; j<list.Length; ++j)
                {
                    var r = list[j];
                    if (r == null || r.forceRenderingOff || !rendererIds.Add(r.GetInstanceID())) continue;
                    held.Add(r);
                    r.forceRenderingOff = true;
                }
            }
        }

        internal void Begin(BattleUIRoot root, BattleUnitView caster, int coin, double now)
        {
            var t = root.transform;
            gold = t.Find(Gold);
            total = t.Find(Total);
            rim = t.Find(Rim);
            if (gold == null || total == null || t.Find(Menu) == null || t.Find(Outer+"canvas") == null)
                return;
            foreach (var path in Panels) Cover(t.Find(path));
            var manager = BattleObjectManager.Instance;
            if (manager != null) unitParent = manager.transform_unitParent;
            AddUnit(caster);
            Refresh(coin,now);
            Hud.Info("1101806 | selective HUD, masks=" + groups.Count + ", units=" + unitIds.Count +
                ", preserve native TOTAL, outer strokes and scene vignette. Pause and settings masked.");
        }

        internal void Refresh(int coin, double now)
        {
            if (coin == lastCoin && now < nextScan) return;
            lastCoin = coin;
            nextScan = now + .20;
            if ((tickCount++ % 4) == 0) BindUnits();
            CoverSparks();
            if (!goldSeen && gold != null)
            {
                var a = gold.Find("FX_UI_Battle_OutterGradiant_ani");
                if (a != null && a.gameObject.activeInHierarchy)
                {
                    goldSeen=true;
                    Hud.Info("1101806 | native outer animation active");
                }
            }
            if (!totalSeen && total != null)
            {
                var controller = total.GetComponent<BattleEncounterDamageTypoController>();
                var slot = controller == null ? null : controller.EnemyDamagedSlot;
                if (slot != null && slot.gameObject.activeInHierarchy && slot.GetTotalDamage() > 0)
                {
                    totalSeen = true;
                    Hud.Info("1101806 | native enemy TOTAL slot active");
                }
            }
            if (!rimSeen && rim != null && rim.gameObject.activeInHierarchy)
            {
                rimSeen = true;
                Hud.Info("1101806 | scene vignette controller active");
            }
        }

        internal void Dispose()
        {
            for (int i=held.Count-1; i>=0; --i)
            {
                var r = held[i];
                if (r != null && r.forceRenderingOff) r.forceRenderingOff=false;
                held.RemoveAt(i);
            }
            for (int i=groups.Count-1; i>=0; --i)
            {
                var g=groups[i];
                if (g != null)
                {
                    // Destroy runs at the end of this frame. Restore neutral values now.
                    g.alpha=1f; g.blocksRaycasts=true; g.interactable=true;
                    UnityEngine.Object.Destroy(g);
                }
                groups.RemoveAt(i);
            }
        }
    }

    internal static class Hud
    {
        internal const string Timeline = "Sinclair_Future_Produce_943_Coin_";
        const int Skill = 1101806;
        const double MaxRealSeconds = 45;
        internal static Action<string> Info = _ => { };
        internal static Action<string> Warn = _ => { };
        sealed class Show
        {
            public CharacterAppearance Actor;
            public BattleUIRoot Root;
            public int Version, Coin, Frame = -1, Attempts;
            public double BoundAt, LastRunning;
            public bool Owned, Releasing;
            public PresentationMask Mask;
        }
        static Show current;
        static CharacterAppearance skipActor;
        static int skipVersion;
        static bool warned;

        static void Error(Exception error)
        {
            if (warned) return;
            warned = true;
            Warn("1101806 | HUD control unavailable: " + error.Message);
        }

        static bool Named(TimelineAsset asset, int coin)
        {
            if (asset == null) return false;
            var name = asset.name;
            var expected = Timeline + coin;
            return name == expected || name == expected + "(Clone)";
        }

        static int Match(CharacterAppearance actor, TimelineAsset asset)
        {
            var slots = actor.motionList;
            if (slots == null) return 0;
            int found = 0, coin = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot == null || slot._motiondetail != MOTION_DETAIL.S8) continue;
                if (++found > 1) return 0;
                var clips = slot.timelineAssets;
                if (clips == null || clips.Count != 3) return 0;
                for (int c = 1; c <= 3; c++)
                {
                    if (!Named(clips[c-1], c)) return 0;
                    if (Named(asset, c)) coin = c;
                }
            }
            return coin;
        }

        static bool Valid(BattleUnitView view)
        {
            if (view == null) return false;
            var viewer = view.SkillPresentationViewer ?? view.GetCurrentSkillViewer() ?? view.GetTimelineSkillViewer();
            if (viewer == null || viewer.IsCancel || viewer.IsEnd || viewer.GetSkillID() != Skill)
                return false;
            var actor = viewer.GetSkillActor();
            return actor == view;
        }

        static bool Battle(BattleUIRoot root)
        {
            return root != null && root.isActiveAndEnabled && root.CurrentState == BATTLEUI_STATE.BATTLE
                && Time.timeScale > 0 && !root.IsActiveOptionPanel() && !root.IsActiveInformationPanel()
                && !root.IsActiveBuffPopup();
        }

        static void Skip(Show show)
        {
            skipActor = show.Actor;
            skipVersion = show.Version;
        }

        static void Release(string reason, bool skip = false)
        {
            var show = current;
            if (show == null) return;
            if (skip) Skip(show);
            if (!show.Owned) { current = null; return; }
            show.Releasing = true;
            try
            {
                show.Mask?.Dispose();
                current = null;
                Info("1101806 | HUD released: " + reason);
            }
            catch (Exception e)
            {
                Error(e);
                if (++show.Attempts >= 3)
                {
                    current = null;
                    Warn("1101806 | HUD release could not be verified. Check the battle UI.");
                }
            }
        }

        // Observe explicit game/user requests, including a second request to stay hidden.
        // Suppress further changes for this presentation if someone else took ownership.
        internal static void External(BattleUIRoot root)
        {
            if (current == null) return;
            try
            {
                if (current.Root != root) return;
                Release("external visibility request", true);
                Info("1101806 | HUD request from game or user. No further writes this presentation.");
            }
            catch (Exception e) { Error(e); }
        }

        internal static void Bound(CharacterAppearance actor, TimelineAsset asset, MOTION_DETAIL motion)
        {
            if (motion != MOTION_DETAIL.S8 && current == null) return;
            try
            {
                if (actor == null || (current != null && current.Actor != actor)) return;
                if (motion != MOTION_DETAIL.S8)
                {
                    Release("next motion");
                    return;
                }
                // SideView2D and the native S8 driver own Limto visibility. Do not
                // cover AllyBottomUi, EgoBar, speed controls or per-unit gauges.
                if (Battle225.Limto) { Clear(); return; }
                var view = actor.GetView();
                if (!Battle225.Original(actor,view)) { End(actor); return; }
                int coin = Match(actor, asset);
                if (!Battle225.CanMask(Battle225.Limto,true,coin!=0,Skill) || !Valid(view)) { Release("different timeline"); return; }
                int version = view.SkillPresentationVersion;
                if (skipActor == actor && skipVersion == version) return;
                if (current != null && current.Version != version) Release("next presentation");
                if (current != null)
                {
                    if (!current.Releasing) current.Coin = coin;
                    return;
                }
                var root = BattleUIRoot.Instance;
                if (root == null) return;
                var next = new Show { Actor = actor, Root = root, Version = version, Coin = coin,
                                      BoundAt = Time.unscaledTimeAsDouble };
                if (!Battle(root) || root.IsUIHidden || root.IsPresentationUIHidden)
                {
                    Skip(next);
                    Info("1101806 | HUD already hidden or menu active. No changes.");
                    return;
                }
                // Binding may happen before play. Do not write until the actor actually
                // enters its matching S8 motion and reports a running timeline.
                current = next;
            }
            catch (Exception e) { Error(e); Release("bind unavailable", true); }
        }

        // One lightweight guard per frame while a presentation is pending or active.
        // No polling of other actors, no timer threads and no off-thread Unity access.
        internal static void Tick()
        {
            var show = current;
            if (show == null) return;
            try
            {
                int frame = Time.frameCount;
                if (Battle225.Limto) { Clear(); return; }
                if (show.Frame == frame) return;
                show.Frame = frame;
                if (show.Releasing) { Release("retry"); return; }
                var actor = show.Actor;
                var root = show.Root;
                double now = Time.unscaledTimeAsDouble;
                if (actor == null || !actor.isActiveAndEnabled || root == null || root != BattleUIRoot.Instance)
                { Release("actor or battle left"); return; }
                if (now - show.BoundAt > MaxRealSeconds || now < show.BoundAt || !Battle(root))
                { Release("timeout or menu", true); return; }
                var view = actor.GetView();
                if (!Battle225.Original(actor,view) || !Valid(view) || view.SkillPresentationVersion != show.Version)
                { Release("cancelled or finished"); return; }
                if (actor.CurrentMotionDetail != MOTION_DETAIL.S8 || !actor.IsRunningTimeline)
                {
                    if (!show.Owned && now - show.BoundAt <= .5) return;
                    if (show.Owned && actor.CurrentMotionDetail == MOTION_DETAIL.S8 && now - show.LastRunning < .15) return;
                    Release("timeline stopped");
                    return;
                }
                show.LastRunning = now;
                if (show.Owned)
                {
                    if (root.IsUIHidden || root.IsPresentationUIHidden) { Release("another presentation",true); return; }
                    show.Mask.Refresh(show.Coin, now);
                    return;
                }
                if (root.IsUIHidden || root.IsPresentationUIHidden) { Release("already hidden", true); return; }
                show.Mask=new PresentationMask();
                show.Owned=true;
                show.Mask.Begin(root, view, show.Coin, now);
            }
            catch (Exception e) { Error(e); Release("guard unavailable", true); }
        }

        internal static void End(CharacterAppearance actor)
        {
            if (current == null && ReferenceEquals(skipActor, null)) return;
            try
            {
                if (skipActor == actor) skipActor = null;
                if (current != null && current.Actor == actor) Release("skill end or disable");
            }
            catch (Exception e) { Error(e); Release("actor unavailable"); }
        }

        internal static void Clear()
        {
            for (int i = 0; current != null && i < 3; i++) Release("unload");
            skipActor = null;
        }
    }

#if !OFFLINE_TEST
    [BepInPlugin(Id, "Certain Sinclair - Star HUD", "2.28")]
    [BepInProcess("LimbusCompany.exe")]
    public sealed class Plugin : BasePlugin
    {
        const string Id = "local.certainsinclair.starhud.1101806";
        Harmony hooks;
        PresentationCheck check;
        public override void Load()
        {
            Hud.Info = message => Log.LogInfo(message);
            Hud.Warn = message => Log.LogWarning(message);
            hooks = new Harmony(Id);
            try
            {
                var version = typeof(Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase).Assembly.GetName().Version;
                if (version == null || version.Major != 1 || version.Minor != 6
                    || (int)MOTION_DETAIL.S8 != 14 || (int)BATTLEUI_STATE.BATTLE != 1)
                    throw new NotSupportedException("Unexpected runtime or battle UI API.");
                hooks.PatchAll(typeof(Plugin).Assembly);
                check=AddComponent<PresentationCheck>();
                Log.LogInfo("Star HUD ready. 1101806 | v2.28 selective masks, S8 only.");
            }
            catch (Exception e)
            {
                Hud.Clear();
                hooks.UnpatchSelf();
                Log.LogError("Star HUD disabled: " + e.Message);
            }
        }
        public override bool Unload()
        {
            Hud.Clear();
            hooks?.UnpatchSelf();
            if(check)UnityEngine.Object.Destroy(check);
            return true;
        }
    }

    [HarmonyPatch(typeof(CharacterAppearance), nameof(CharacterAppearance.BindTimelineTracks),
        new Type[] { typeof(TimelineAsset), typeof(bool), typeof(MOTION_DETAIL), typeof(int) })]
    static class TimelineStart
    {
        [HarmonyPostfix]
        static void Postfix(CharacterAppearance __instance, TimelineAsset __0, MOTION_DETAIL __2)
            => Hud.Bound(__instance, __0, __2);
    }
    public sealed class PresentationCheck:MonoBehaviour {
        public PresentationCheck(IntPtr ptr):base(ptr){}
        public void LateUpdate()=>Hud.Tick();
        public void OnDisable()=>Hud.Clear();
    }
    [HarmonyPatch(typeof(CharacterAppearance), nameof(CharacterAppearance.OnSkillEnd), new Type[] { })]
    static class PresentationEnd
    {
        [HarmonyPrefix] static void Prefix(CharacterAppearance __instance) => Hud.End(__instance);
    }
    [HarmonyPatch(typeof(StageController),nameof(StageController.StartStage),new Type[]{})]
    static class NewBattle { [HarmonyPrefix] static void Prefix()=>Hud.Clear(); }
    [HarmonyPatch(typeof(StageController),nameof(StageController.EndStage),new Type[]{})]
    static class LeaveBattle { [HarmonyPrefix] static void Prefix()=>Hud.Clear(); }
    [HarmonyPatch(typeof(BattleUIRoot), nameof(BattleUIRoot.SetUIHidden), new Type[] { typeof(bool) })]
    static class VisibilityChange
    {
        [HarmonyPostfix] static void Postfix(BattleUIRoot __instance) => Hud.External(__instance);
    }
#endif
}
