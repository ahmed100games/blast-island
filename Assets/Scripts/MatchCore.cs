// Blast Island - match rules core. Engine-agnostic port of the verified rules.
// Labels from the research package: VERIFIED = evidenced in the original game;
// MP = MODERN PROPOSAL tuning (original values unknown).
using System;
using System.Collections.Generic;
using System.Linq;

namespace BlastIsland {
    public static class Rules {
        public const float MATCH_SECONDS = 300f;   // VERIFIED
        public const int CHIPS_TO_WIN = 6;         // VERIFIED
        public const int START_CHIPS = 1;          // VERIFIED
        public const int MIN_CHIPS = 1;            // VERIFIED (floor)
        public const int MIN_BIMS = 1;             // VERIFIED (floor)
        public const int CROWN_AT = 5;             // VERIFIED
        public const int CDATA_MAX = 100;          // VERIFIED
        public const float RESPAWN_SECONDS = 3f;   // MP
        public const float SUPPLY_EVERY = 60f;     // MP
        public static readonly string[] STYLES = { "walker", "finder", "tracker" }; // VERIFIED
    }

    public class PlayerState {
        public string id, name, style;
        public List<string> bims;
        public int chips = Rules.START_CHIPS;
        public int cdata = 0;
        public int deaths = 0, kills = 0;
        public bool alive = true;
        public int place = 0; // frozen placement at elimination
        public float respawnT = 0f; // down timer: original respawns after ~8s, match continues (Ahmed 2026-12-04)
        public int materials = 0; // field materials for crafting (VERIFIED: crafted in-match from field materials)
        public Dictionary<string, int> inv = new(); // special BIM counts; timer/cracker are unlimited
    }

    public struct MatchEvent {
        public float t; public string type; public string a, b, s; public int n;
    }

    public static class Bims {
        // VERIFIED: Timer is the starting BIM; ALL others (incl. Cracker) are crafted in-match.
        public static readonly string[] SPECIAL = { "cracker", "placed", "homing", "flame" };
        // Craft recipes: original values UNKNOWN -> MODERN PROPOSAL placeholders.
        public static readonly Dictionary<string, int> RECIPE = new() { { "cracker", 2 }, { "placed", 2 }, { "homing", 3 }, { "flame", 3 } };
        public static bool IsSpecial(string t) => SPECIAL.Contains(t);
    }

    public class MatchCore {
        public float time;
        public bool over;
        public string winner, reason;
        public readonly List<PlayerState> players = new();
        public readonly List<MatchEvent> events = new();
        readonly Random rng;
        float nextSupply;

        public MatchCore(IEnumerable<(string id, string name, string style)> players, int seed = 42) {
            rng = new Random(seed);
            foreach (var p in players)
                this.players.Add(new PlayerState { id = p.id, name = p.name, style = p.style, bims = new List<string> { "timer" } }); // VERIFIED: Timer only at start
            nextSupply = Rules.SUPPLY_EVERY;
        }

        public PlayerState ById(string id) => players.FirstOrDefault(p => p.id == id);
        public void AddCdata(string id, int amount) {
            var p = ById(id); if (p == null || !p.alive) return;
            p.cdata = Math.Min(Rules.CDATA_MAX, p.cdata + amount);
        }
        public bool CanConvert(string id) { var p = ById(id); return p != null && p.alive && p.cdata >= 50; }

        public void AddMaterial(string id, int amount) { var p = ById(id); if (p != null) p.materials += amount; }

        // Craft a special BIM from field materials (recipes MP). Emits a "craft" event.
        // VERIFIED style focus: Finder crafts faster -> -1 MAT cost, min 1 (value MP).
        public int RecipeCost(string id, string type) {
            if (!Bims.RECIPE.TryGetValue(type, out int cost)) return 0;
            var p = ById(id);
            if (p != null && p.style == "finder") cost = Math.Max(1, cost - 1);
            return cost;
        }
        public bool Craft(string id, string type) {
            var p = ById(id);
            if (p == null || !p.alive) return false;
            int cost = RecipeCost(id, type);
            if (cost <= 0 || p.materials < cost) return false;
            p.materials -= cost;
            p.inv[type] = p.inv.TryGetValue(type, out int n) ? n + 1 : 1;
            events.Add(new MatchEvent { t = time, type = "craft", a = id, s = type });
            return true;
        }

        // Supply-drop grant: ready BIM stacks (footage sm30747971: "got 4 CRACKER" / "got 4 FLAME" from supplies).
        public void GrantBims(string id, string type, int n) {
            var p = ById(id); if (p == null) return;
            p.inv[type] = (p.inv.TryGetValue(type, out int c) ? c : 0) + n;
        }

        // Consume one special BIM on use; returns false when none owned (caller falls back to timer).
        public bool ConsumeBim(string id, string type) {
            var p = ById(id);
            if (p == null || !Bims.IsSpecial(type)) return true; // timer/cracker unlimited
            if (!p.inv.TryGetValue(type, out int n) || n <= 0) return false;
            if (n == 1) p.inv.Remove(type); else p.inv[type] = n - 1;
            return true;
        }

        public int BimCount(string id, string type) {
            var p = ById(id);
            return p != null && p.inv.TryGetValue(type, out int n) ? n : 0;
        }

        // VERIFIED: 50% -> 1 chip, 100% -> 2 chips; gauge consumed.
        public int Convert(string id) {
            if (!CanConvert(id)) return 0;
            var p = ById(id);
            int gain = p.cdata >= Rules.CDATA_MAX ? 2 : 1;
            p.cdata = 0; p.chips += gain;
            events.Add(new MatchEvent { t = time, type = "convert", a = id, n = gain });
            CheckWin(p);
            return gain;
        }

        // Kill: steal 1 chip (VERIFIED); victim -1 chip (floor 1), -1 random BIM (floor 1),
        // C-data kept (VERIFIED). Transfer interpretation documented in research: killer
        // gains only what the victim actually loses.
        public void Kill(string killerId, string victimId) {
            if (over) return;
            var v = ById(victimId); if (v == null || !v.alive) return;
            v.alive = false; v.deaths++;
            v.respawnT = 8f; // original: respawn after ~8s, the match keeps running (Ahmed 2026-12-04)
            int stolen = 0;
            if (v.chips > Rules.MIN_CHIPS) { v.chips--; stolen = 1; }
            // -1 random BIM (floor 1): Timer is the permanent base; the penalty costs one crafted BIM when owned.
            if (v.inv.Count > 0) {
                var owned = new List<string>();
                foreach (var kv in v.inv) for (int i = 0; i < kv.Value; i++) owned.Add(kv.Key);
                if (owned.Count > 0) {
                    string lost = owned[rng.Next(owned.Count)];
                    if (v.inv[lost] == 1) v.inv.Remove(lost); else v.inv[lost]--;
                }
            }
            var k = killerId != null && killerId != victimId ? ById(killerId) : null;
            if (k != null) { k.kills++; k.chips += stolen; }
            events.Add(new MatchEvent { t = time, type = "kill", a = killerId, b = victimId, n = stolen });
            if (k != null) CheckWin(k);
        }

        public string Crowned() {
            var p = players.Where(x => x.alive).OrderByDescending(x => x.chips).FirstOrDefault();
            return p != null && p.chips >= Rules.CROWN_AT ? p.id : null;
        }

        public void TickRespawns(float dt) {
            for (int i = 0; i < players.Count; i++) {
                var p = players[i];
                if (p.respawnT <= 0f) continue;
                p.respawnT -= dt;
                if (p.respawnT <= 0f) { p.respawnT = 0f; p.alive = true; p.place = 0; }
            }
        }

        void CheckWin(PlayerState p) {
            if (over) return;
            if (p.chips >= Rules.CHIPS_TO_WIN) { over = true; winner = p.id; reason = "six-chips"; return; }
            // permadeath endings: one fighter left takes the match; a simultaneous wipe goes to the standings tiebreak
            if (players.Any(x => x.respawnT > 0f)) return; // someone is down but coming back: no last-one-standing end
            var alive = players.Where(x => x.alive).ToList();
            if (alive.Count == 1) { over = true; winner = alive[0].id; reason = "last-one-standing"; }
            else if (alive.Count == 0) { over = true; winner = Standings()[0].id; reason = "elimination"; }
        }

        // VERIFIED tie-break: most chips, fewer deaths, more C-data.
        public List<PlayerState> Standings() =>
            players.OrderByDescending(p => p.chips).ThenBy(p => p.deaths).ThenByDescending(p => p.cdata).ToList();

        public int RankOf(string id) => Standings().FindIndex(p => p.id == id) + 1;

        public void Tick(float dt) {
            if (over) return;
            time += dt;
            if (time >= nextSupply) {
                nextSupply += Rules.SUPPLY_EVERY;
                events.Add(new MatchEvent { t = time, type = "supply" });
            }
            if (time >= Rules.MATCH_SECONDS) {
                over = true; reason = "time-up"; winner = Standings()[0].id;
                // Footage f039 ("Finish!!"): survivors get +1 chip at the time-up finish. Winner locked first.
                foreach (var p in players) if (p.alive) p.chips++;
            }
        }
    }
}
