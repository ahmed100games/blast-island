// Blast Island - room layer on top of the relay (Cloudflare Worker, relay/core.js).
// The relay knows nothing about the game: it hands out a 4-character room code,
// assigns slots p1..p4, and forwards game frames between the room's members.
// The host is just the member that created the room; it runs the sim and talks
// through the same socket as everyone else.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace BlastIsland.Net {
    public class NetRelay {
        public bool Connected => NetClient.IsOpen;
        public bool Failed => NetClient.HasFailed;

        public string Code;          // room code once the relay assigned one
        public int MySlot;           // 1..4
        public bool IsHost;
        public string LastError;     // no_such_room | room_full | rate | ...

        readonly HashSet<int> peers = new();     // other members' slots
        readonly Queue<string> inbox = new();    // game frames (input/snap/welcome/end)

        public IReadOnlyCollection<int> Peers => peers;
        public int MemberCount => peers.Count + (Code != null ? 1 : 0);

        public void Connect(string url) { NetClient.Connect(url); }
        public void Create() { NetClient.Send("{\"t\":\"create\"}"); }
        public void Join(string code) {
            if (string.IsNullOrEmpty(code)) return;
            NetClient.Send("{\"t\":\"join\",\"code\":\"" + code.Trim().ToUpperInvariant() + "\"}");
        }
        public void Leave() { NetClient.Send("{\"t\":\"leave\"}"); Code = null; peers.Clear(); inbox.Clear(); }
        // After a dropped socket the host takes its own room back with the code it was given.
        public void Reclaim(string code) {
            if (string.IsNullOrEmpty(code)) return;
            NetClient.Send("{\"t\":\"reclaim\",\"code\":\"" + code.Trim().ToUpperInvariant() + "\"}");
        }

        // Game frame to everyone else in the room (the relay forwards it).
        public void Send(string json) { NetClient.Send(json); }

        // Game frame to one member (the relay reads a top-level "to").
        public void SendTo(int slot, string json) { NetClient.Send(WithTo(json, slot)); }

        public bool TryDequeue(out string json) {
            if (inbox.Count == 0) { json = null; return false; }
            json = inbox.Dequeue(); return true;
        }

        // Drain the socket. Room messages are applied here; game frames queue for the caller.
        // Returns true when the room membership changed (someone joined or left).
        public bool Pump() {
            bool changed = false;
            string msg;
            while ((msg = NetClient.Poll()) != null) {
                string kind = Codec.Kind(msg);
                if (kind == "room") {
                    Code = Str(msg, "code");
                    MySlot = SlotId(Str(msg, "you"));
                    IsHost = msg.Contains("\"host\":true");
                    peers.Clear();
                    foreach (var id in IdList(msg)) { int s = SlotId(id); if (s != 0 && s != MySlot) peers.Add(s); }
                    changed = true;
                } else if (kind == "peer") {
                    int s = SlotId(Str(msg, "id"));
                    if (s != 0 && s != MySlot) { peers.Add(s); changed = true; }
                } else if (kind == "peer_left") {
                    int s = SlotId(Str(msg, "id"));
                    if (peers.Remove(s)) changed = true;
                } else if (kind == "closed") {
                    Code = null; MySlot = 0; IsHost = false; peers.Clear();
                    LastError = "room_closed";
                    changed = true;
                } else if (kind == "error") {
                    LastError = Str(msg, "reason");
                } else if (kind == "pong") {
                    // ignore
                } else {
                    inbox.Enqueue(msg);
                }
            }
            return changed;
        }

        // sender slot of a forwarded game frame ("from":"p2"), 0 when absent
        public static int SlotOf(string json) => SlotId(Str(json, "from"));

        static string WithTo(string json, int slot) {
            if (string.IsNullOrEmpty(json) || json[0] != '{') return json;
            return "{\"to\":\"p" + slot + "\"," + json.Substring(1);
        }

        static string Str(string json, string field) {
            var m = Regex.Match(json ?? "", "\"" + field + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : null;
        }
        static int Int(string json, string field) {
            var m = Regex.Match(json ?? "", "\"" + field + "\"\\s*:\\s*(-?\\d+)");
            return m.Success && int.TryParse(m.Groups[1].Value, out int v) ? v : 0;
        }
        // every {"id":"pN"} in a room message
        static IEnumerable<string> IdList(string json) {
            foreach (Match m in Regex.Matches(json ?? "", "\"id\"\\s*:\\s*\"(p\\d+)\"")) yield return m.Groups[1].Value;
        }
        static int SlotId(string id) {
            if (string.IsNullOrEmpty(id) || id.Length < 2 || id[0] != 'p') return 0;
            return int.TryParse(id.Substring(1), out int n) ? n : 0;
        }
    }
}
