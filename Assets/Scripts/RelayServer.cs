// Blast Island - authoritative host over the relay.
// Presents the same INetServer surface the local TcpListener does, so the host's
// game loop (ServerUpdate/BroadcastSnap) does not care which transport it is on.
// One WsClient stands in for one relay slot; connId carries the slot number.
using System.Collections.Generic;
using System.Linq;

namespace BlastIsland.Net {
    public class RelayServer : INetServer {
        readonly NetRelay relay;
        readonly List<WsClient> peers = new();

        public RelayServer(NetRelay relay) { this.relay = relay; }

        WsClient Peer(int slot) {
            foreach (var c in peers) if (c.connId == slot) return c;
            return null;
        }

        // Pull the socket, turn relay frames into per-peer inbox lines.
        public void Pump() {
            relay.Pump();
            foreach (var slot in relay.Peers) {
                if (Peer(slot) == null) peers.Add(new WsClient { connId = slot, alive = true });
            }
            peers.RemoveAll(c => !relay.Peers.Contains(c.connId) && c.connId != 0);
            string msg;
            while (relay.TryDequeue(out msg)) {
                int from = NetRelay.SlotOf(msg);
                var c = Peer(from);
                if (c != null && c.alive) lock (c.inbox) c.inbox.Add(msg);
            }
        }

        public void DropDead() { peers.RemoveAll(c => !c.alive || !relay.Peers.Contains(c.connId)); }

        public List<WsClient> Snapshot() { return new List<WsClient>(peers.FindAll(c => c.alive)); }

        public List<string> Drain(WsClient c) {
            lock (c.inbox) { var r = new List<string>(c.inbox); c.inbox.Clear(); return r; }
        }

        public void Send(WsClient c, string msg) { if (c != null && c.alive) relay.SendTo(c.connId, msg); }

        public void Broadcast(string msg) { relay.Send(msg); }
    }
}
