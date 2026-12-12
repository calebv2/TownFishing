using System;
using System.Collections.Generic;
using System.IO;
using Alta.Networking.Scripts.Player;
using MelonLoader.Utils;
using Newtonsoft.Json;
using UnityEngine;

namespace TownFishing
{
    internal static class FishingJournal
    {
        private sealed class Angler
        {
            public string name;
            public Dictionary<string, Record> fish = new Dictionary<string, Record>();
        }

        private sealed class Record
        {
            public int caught;
            public float bestSize;
            public string bestRegion;
            public string lastRegion;
        }

        private static Dictionary<int, Angler> entries = new Dictionary<int, Angler>();
        private static string path;
        private static bool dirty;
        private static float flushAt;

        internal static void Load()
        {
            path = Path.Combine(MelonEnvironment.UserDataDirectory, "TownFishing", "journal.json");
            try
            {
                if (File.Exists(path))
                    entries = JsonConvert.DeserializeObject<Dictionary<int, Angler>>(File.ReadAllText(path)) ??
                        throw new InvalidDataException("Empty fishing journal.");
            }
            catch (Exception ex)
            {
                Core.Error("FISHING_JOURNAL_READ_FAILED " + ex.GetBaseException().Message);
                path = null;
            }
        }

        internal static void RecordCatch(IPlayer player, string species, FishingLootRegion region, float size)
        {
            var user = player?.UserInfo;
            if (path == null || user == null) return;
            if (!entries.TryGetValue(user.Identifier, out var angler) || angler == null)
                entries[user.Identifier] = angler = new Angler();
            if (angler.fish == null) angler.fish = new Dictionary<string, Record>();
            angler.name = user.Username;
            if (!angler.fish.TryGetValue(species, out var record) || record == null)
                angler.fish[species] = record = new Record();
            if (record.caught < int.MaxValue) record.caught++;
            record.lastRegion = region.ToString();
            if (size > record.bestSize)
            {
                record.bestSize = size;
                record.bestRegion = record.lastRegion;
            }
            if (!dirty) flushAt = Time.unscaledTime + 5;
            dirty = true;
        }

        internal static void Flush(bool force = false)
        {
            if (!dirty || path == null || (!force && Time.unscaledTime < flushAt)) return;
            flushAt = Time.unscaledTime + 15;
            string staging = path + ".tmp";
            try
            {
                File.WriteAllText(staging, JsonConvert.SerializeObject(entries, Formatting.Indented));
                if (File.Exists(path)) File.Replace(staging, path, path + ".bak");
                else File.Move(staging, path);
                dirty = false;
            }
            catch (Exception ex)
            {
                Core.Error("FISHING_JOURNAL_WRITE_FAILED " + ex.GetBaseException().Message);
            }
        }

        internal static string Summary(string name)
        {
            foreach (var angler in entries.Values)
            {
                if (angler?.fish == null || !string.Equals(angler.name, name, StringComparison.OrdinalIgnoreCase)) continue;
                var output = new List<string>();
                foreach (string species in FishingConfig.Species)
                    if (angler.fish.TryGetValue(species, out var record) && record != null)
                        output.Add($"{species} caught {record.caught}, best {record.bestSize:0.00}x in {record.bestRegion}, last {record.lastRegion}");
                return output.Count == 0 ? "No fishing records for " + name : string.Join("\n", output);
            }
            return "No fishing records for " + name;
        }
    }
}
