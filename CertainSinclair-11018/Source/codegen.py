from common import GAME,require
import struct
from collections import Counter
def native_modules():
    # Read PE sections on disk; no execution, attachment, or native patching.
    image = (GAME / "GameAssembly.dll").read_bytes()
    def u32(p):
        return struct.unpack_from("<I", image, p)[0]

    def u64(p):
        return struct.unpack_from("<Q", image, p)[0]

    pe = u32(60)
    count = struct.unpack_from("<H", image, pe + 6)[0]
    base = u64(pe + 48)
    start = pe + 24 + struct.unpack_from("<H", image, pe + 20)[0]
    sections = [struct.unpack_from("<III", image, start + i * 40 + 12) for i in range(count)]

    def pos(va):
        for rva, size, raw in sections:
            if 0 <= va - base - rva < size:
                return raw + va - base - rva
        return None

    def address(p):
        for rva, size, raw in sections:
            if 0 <= p - raw < size:
                return base + rva + p - raw
        raise ValueError(p)

    def matches(b):
        p = image.find(b)
        while p >= 0:
            yield p
            p = image.find(b, p + 1)

    def refs(p):
        return matches(struct.pack("<Q", address(p)))

    def module(at):
        p = pos(u64(at))
        if p is None:
            return None
        n = pos(u64(p))
        if n is None:
            return None
        name = image[n:n + 200].split(b"\0", 1)[0]
        if not (name.endswith(b".dll") or name.startswith(b"__Generated")) or not name.isascii():
            return None
        total, data = u32(p + 8), pos(u64(p + 16))
        if total > 500000 or (total and data is None):
            return None
        return name.decode(), total, data

    for name in matches(b"Assembly-CSharp.dll\0"):
        for mod in refs(name):
            if mod % 8 or not 100000 <= u32(mod + 8) <= 500000:
                continue
            for at in refs(mod):
                if at % 8:
                    continue
                first = at
                while first >= 8 and module(first - 8):
                    first -= 8
                mods = {}
                p = first
                while item := module(p):
                    key, n, data = item
                    mods[key] = struct.unpack_from(f"<{n}Q", image, data) if n else ()
                    p += 8
                if len(mods) == 159:
                    require(sum(map(len, mods.values())) == 337567, "Incomplete codegen table")
                    freq = Counter(v - base for pointers in mods.values() for v in pointers if v)
                    require(sum(freq.values()) == 317663, "Nonzero method slots")
                    return mods, base, freq
    raise SystemExit("Complete 159-module table not found")



# Interop metadata pinned to the matching native method slots.
METHODS = {
    'System.Single VoiceGenerator::LimtoVoiceVolume(VoiceEventClass,System.Single)': (124123, 0x1b4a3a0, False),
    'System.Void VoiceGenerator::RefreshLimtoVoice(VoiceEventClass,System.Single,System.Boolean)': (124125, 0x1b4a610, True),
    'System.Boolean VoiceGenerator::TrySkinVoicePlay(FMOD.Studio.EventInstance,System.Int32)': (124197, 0x1b545c0, True),
    'System.Void Limtochess.LimtoSkillIconGrid::ShowIcons(Il2CppSystem.Collections.Generic.IReadOnlyList`1<ATK_BEHAVIOUR>,Il2CppSystem.Collections.Generic.IReadOnlyList`1<ATTRIBUTE_TYPE>)': (188738, 0x30440f0, True),
    'System.Void Limtochess.LimtoSkillIconGrid::Show(Il2CppSystem.Collections.Generic.IReadOnlyList`1<Limtochess.LimtoSkillIcon>)': (188739, 0x3044670, True),
    'System.Void Limtochess.LimtoSkillArtRow::ShowSkill(Limtochess.LimtoSkillArtRow/Cell,SkillStaticData,System.Int32)': (188720, 0x3041580, True),
    'System.Void Limtochess.LimtoSkillArtRow::Fill(Limtochess.LimtoSkillArtRow/Cell,UnityEngine.Sprite,ATTRIBUTE_TYPE,System.Int32,System.Boolean)': (188721, 0x3041680, True),
    'System.Void Limtochess.LimtoUIIdentityBandSkill::Set(UnityEngine.Sprite,SkillModel,System.Int32,System.Boolean)': (191075, 0x3181230, True),
    'System.Void Limtochess.LimtoUIIdentityBandSkill::Clear()': (191076, 0x3181750, True),
    'System.Void Limtochess.LimtoUIStartPersonalityRow::Finish(System.Boolean,System.Boolean)': (192066, 0x32057c0, True),
    'System.Void Limtochess.LimtoUIPersonalityCard::ApplyVisualState()': (191437, 0x31af030, True),
    'System.Void Limtochess.LimtoUIIdentityCard::Set(Limtochess.LimtoBriefingUnit,System.Boolean)': (191122, 0x3187000, True),
    'System.Void Limtochess.LimtoUIIdentityCard::SetStart(System.Int32,System.Int32,System.Boolean,System.Boolean,Il2CppSystem.Action)': (191123, 0x3187a60, True),
    'System.Void Limtochess.LimtoUIIdentityCard::SetSyncTarget(Limtochess.LimtoScenarioSinner,System.String,System.String,System.Boolean,System.Boolean)': (191125, 0x3188a50, True),
    'System.Void Limtochess.LimtoUIResultIdentityCard::Set(Limtochess.LimtoScenarioSinner,System.Int32,System.Boolean,System.Int32,System.Int32)': (191518, 0x31b6d40, True),
    'System.Void LimtoFeature_Skill3View::OnFixedUpdate(System.Single)': (43688, 0x3a2bde0, False),
    'System.Void LimtoFeature_Skill3View::OnSkillViewStart(BattleSkillViewer)': (43691, 0x3a2c090, True),
    'System.Void LimtoFeature_Skill3View::RestoreCutsceneMaterial()': (43692, 0x3a2c300, False),
    'System.Void LimtoFeature_Skill3View::ApplyCoinPresentation(UnityEngine.Rendering.ScriptableRenderContext,UnityEngine.Camera)': (43697, 0x3a2cfa0, False),
    'System.Void LimtoFeature_IdleDrift::ApplyParticleAlpha(LimtoFeature_IdleDrift/ParticleSlot,System.Single)': (42990, 0x39b9b30, True),
    'System.Void LimtoFeature_QueueHud::BuildAllyCards(SinActionModel,BattleUnitModel)': (43347, 0x39f4670, True),
    'UnityEngine.Sprite LimtoFeature_QueueHud::GetIcon(SkillModel)': (43366, 0x39f7790, True),
    'System.Void SD.CharacterAppearance::ChangeMotion(MOTION_DETAIL,System.Boolean,System.Int32,System.Boolean,Il2CppSystem.Action,System.Boolean)': (193695, 0x32934b0, True),
    'System.Void StageController::StartStage()': (45411, 0x3b11290, True),
    'System.Void StageController::EndStage()': (45450, 0x3b17130, True),
}
