using System;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CertainSinclair.Voice221
{
    internal sealed class Clip
    {
        internal readonly string Id, Event, Sha;
        internal readonly float GainDb;
        internal readonly bool PcmOnly;
        internal readonly double Duration;
        internal Clip(string id, JsonElement e)
        {
            Id = id;
            Event = e.GetProperty("event").GetString();
            Sha = e.GetProperty("sha256").GetString();
            PcmOnly = e.TryGetProperty("pcmOnly", out var only) && only.GetBoolean();
            if (PcmOnly && !string.IsNullOrEmpty(Event))
                throw new InvalidDataException("PCM-only event");
            // A centibel-rounded trim can leave a fraction of a dB above the ceiling.
            // Compute the effective static gain once. Never meter or compress live audio.
            double peak = e.GetProperty("peakDbFS").GetDouble();
            GainDb = (float)Math.Min(e.GetProperty("gainDb").GetDouble(), -1.00001 - peak);
            Duration = e.GetProperty("durationSec").GetDouble();
        }
    }

    internal sealed class Line
    {
        internal readonly Clip Audio;
        internal readonly string Text, Dialogue;
        internal readonly double Start;
        internal Line(Clip audio, string text, double start = 0, string dialogue = null)
        {
            Audio = audio;
            Text = text;
            Dialogue = dialogue ?? text;
            Start = start;
        }
    }

    internal sealed class VoiceConfig
    {
        // Only immutable entries and read-only wrappers escape the parser.
        readonly Dictionary<string, ReadOnlyCollection<Line>> slots = new(StringComparer.Ordinal);
        internal readonly bool Enabled;
        static readonly ReadOnlyCollection<Line> Empty = Array.AsReadOnly(Array.Empty<Line>());
        internal static readonly VoiceConfig Off = new(false);
        internal static readonly IReadOnlyDictionary<string, Clip> Clips = LoadClips();

        static IReadOnlyDictionary<string, Clip> LoadClips()
        {
            using var doc = JsonDocument.Parse(Catalog.Files);
            var clips = new Dictionary<string, Clip>(StringComparer.Ordinal);
            foreach (var p in doc.RootElement.EnumerateObject()) clips.Add(p.Name, new Clip(p.Name, p.Value));
            if (clips.Count != 40) throw new InvalidDataException("Clip catalog");
            for (int i = 1; i <= 3; i++)
                if (!clips[Rules.Drunk + "-943B-" + i].PcmOnly) throw new InvalidDataException("943-B catalog");
            return new ReadOnlyDictionary<string, Clip>(clips);
        }

        VoiceConfig(bool on) { Enabled = on; }
        internal ReadOnlyCollection<Line> Get(string slot) =>
            Enabled && slot != null && slots.TryGetValue(slot, out var lines) ? lines : Empty;

        internal static VoiceConfig Parse(string data)
        {
            using var doc = JsonDocument.Parse(data);
            var root = doc.RootElement;
            if (root.GetProperty("schema").GetString() != "future_sinclair_v221_voice_mapping_v1")
                throw new InvalidDataException("mapping schema");
            if (root.TryGetProperty("enabled", out var on) && !on.GetBoolean()) return Off;
            var cfg = new VoiceConfig(true);
            void Add(string key, JsonElement values, double budget)
            {
                var lines = new List<Line>();
                bool seals = key == "cutscene_943b";
                double end = 0;
                foreach (var e in values.EnumerateArray())
                {
                    var id = e.GetProperty("id").GetString();
                    if (!Clips.TryGetValue(id, out var clip)) throw new InvalidDataException("Unpackaged clip " + id);
                    string dialogue = e.TryGetProperty("text", out var body) ? body.GetString() : null;
                    string text = e.GetProperty("captionEnabled").GetBoolean() ? dialogue : null;
                    double start = budget == 0 ? 0 : e.GetProperty("startSec").GetDouble();
                    if (seals && (!clip.PcmOnly || id != Rules.Drunk + "-943B-" + (lines.Count + 1) ||
                        e.GetProperty("durationSec").GetDouble() != clip.Duration))
                        throw new InvalidDataException("943-B cue");
                    if (budget > 0 && (!double.IsFinite(start) || start < end || start + clip.Duration > budget))
                        throw new InvalidDataException(key + " timing");
                    end = start + clip.Duration;
                    lines.Add(new Line(clip, text, start, dialogue));
                }
                if (seals && lines.Count != 3) throw new InvalidDataException("943-B count");
                cfg.slots.Add(key, lines.AsReadOnly());
            }
            foreach (var p in root.GetProperty("slots").EnumerateObject())
            {
                if (p.Value.TryGetProperty("enabled", out var enabled) && !enabled.GetBoolean()) continue;
                string mode = p.Value.GetProperty("mode").GetString();
                if (mode == "disabled") continue;
                if (mode != "custom") throw new InvalidDataException("Mode " + mode);
                Add(p.Name, p.Value.GetProperty("entries"), 0);
            }
            for (int i = 1; i <= 3; i++) cfg.slots["skill_s" + (i + 3)] = cfg.Get("skill_s" + i);
            foreach (string key in new[] { "cutscene_943a", "cutscene_943b" })
            {
                var scene = root.GetProperty("cutscenes").GetProperty(key);
                if (!scene.GetProperty("enabled").GetBoolean()) continue;
                double budget = scene.GetProperty("budgetSec").GetDouble();
                if (!double.IsFinite(budget) || budget <= 0 || budget > (key == "cutscene_943a" ? 12.4 : 16.833))
                    throw new InvalidDataException(key + " budget");
                Add(key, scene.GetProperty("cues"), budget);
            }
            return cfg;
        }
    }

    // Main-thread polling avoids callbacks from file-system threads during unload.
    internal sealed class ConfigPoll
    {
        string previous;
        double next;
        internal VoiceConfig Current { get; private set; } = VoiceConfig.Off;
        internal bool Poll(double now, string path)
        {
            if (now < next) return false;
            next = now + 1;
            string data = File.ReadAllText(path);
            if (previous == data) return false;
            var snapshot = VoiceConfig.Parse(data);
            Current = snapshot;
            previous = data;
            return true;
        }
    }
}
