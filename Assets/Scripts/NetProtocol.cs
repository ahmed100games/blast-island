// Blast Island - Phase 2 netcode protocol. Engine-agnostic message contracts shared
// by the authoritative server build and the WebGL client. JSON over WebSocket.
// Sim tick: 30Hz fixed. Snapshots: every 2nd tick (15Hz). All values MP until tuned.
using System;
using System.Collections.Generic;

namespace BlastIsland.Net {
    public static class Net {
        public const int TICK_HZ = 30;          // authoritative sim rate (MP)
        public const int SNAP_EVERY = 2;        // snapshot every N ticks (MP)
        public const float INTERP_DELAY = .1f;  // remote-entity interpolation buffer, seconds (MP)
    }

    // ---- client -> server ----
    // "seat", not "join": the relay treats t="join" as its room command and would swallow the frame
    [Serializable] public class JoinMsg { public string t = "seat"; public string name; public string style; }
    [Serializable] public class InputMsg {
        public string t = "input";
        public int tick;                 // client-side tick when sampled
        public float mx, mz;             // move intent, camera-relative already resolved server-side? NO: world-space intent
        public bool jump, dodge;
        public string act;               // null | "throw" | "craft" | "radar" | "use" | "convert"
        public int sel;                  // selected BIM slot when act == "throw"
        public float aimX, aimZ;         // throw direction (world, normalized)
    }

    // ---- server -> client ----
    [Serializable] public class WelcomeMsg { public string t = "welcome"; public string id; public int tick; public int seed; }
    [Serializable] public class EntState {
        public string id; public string name; public string style;
        public float x, y, z, ry;        // position + yaw (degrees)
        public int hp, chips, cdata, mat;
        public float stam;               // stamina 0..1 (client HUD bar; per player since 2026-12-06)
        public bool alive, crowned;
        public bool vis;                 // revealed to the radar (or inside the finder passive): the client minimap shows only these enemies
        public int b0, b1, b2, b3;       // per-BIM inventory, so a joiner's HUD can show its own counts instead of guessing
        public string anim;              // "idle" | "walk" (drives CharAnimDriver-equivalent on remotes)
    }
    [Serializable] public class BimState { public int id; public string type; public float x, y, z; public bool placed; }
    [Serializable] public class SnapMsg {
        public string t = "snap";
        public int tick;                 // server tick this snapshot reflects
        public float remain;             // seconds left in match
        public List<EntState> ents = new();
        public List<BimState> bims = new();
        public List<string> feed = new(); // killfeed/craft lines since last snap
    }
    [Serializable] public class EndMsg { public string t = "end"; public string winner; public string reason; } // reason: "chips" | "timeup"

    // Thin JSON helpers (Unity JsonUtility works on both server build and WebGL).
    public static class Codec {
        public static string Kind(string json) {
            // cheap discriminator: messages carry a "t" field
            var m = System.Text.RegularExpressions.Regex.Match(json, "\"t\"\\s*:\\s*\"(\\w+)\"");
            return m.Success ? m.Groups[1].Value : "";
        }
    }
}
