// Blast Island - Phase 2 authoritative server transport (server build only).
// Minimal WebSocket server over TcpListener: manual handshake + framing, text frames
// only, no external deps (browser clients can't use raw TCP/UDP).
// Threading: one accept thread + per-client read thread; all game-facing queues are
// locked lists drained by the main thread (GameController) each tick.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace BlastIsland.Net {
    // Transport the authoritative side talks through: the local TcpListener in a
    // standalone server, or the relay room when the host runs in the browser.
    public interface INetServer {
        void DropDead();
        List<WsClient> Snapshot();
        List<string> Drain(WsClient c);
        void Send(WsClient c, string msg);
        void Broadcast(string msg);
    }

    public class WsClient {
        public int connId;
        public TcpClient tcp;
        public NetworkStream stream;
        public readonly List<string> inbox = new();   // decoded text messages, main thread drains
        public readonly List<string> outbox = new();  // main thread fills, send loop flushes
        public bool alive = true;
        public string playerId;                        // assigned after "join"
    }

    public class WsServer : INetServer {
        public readonly List<WsClient> clients = new();
        TcpListener listener; Thread acceptThread; int nextConn = 1; bool running;
        readonly object sync = new object();

        public void Start(int port) {
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            running = true;
            acceptThread = new Thread(AcceptLoop) { IsBackground = true };
            acceptThread.Start();
        }

        public void Stop() { running = false; try { listener?.Stop(); } catch {} }

        void AcceptLoop() {
            while (running) {
                TcpClient tcp;
                try { tcp = listener.AcceptTcpClient(); } catch { return; }
                var c = new WsClient { connId = nextConn++, tcp = tcp, stream = tcp.GetStream() };
                ThreadPool.QueueUserWorkItem(_ => HandshakeAndRead(c));
            }
        }

        void HandshakeAndRead(WsClient c) {
            try {
                if (!Handshake(c)) { c.alive = false; return; }
                lock (sync) clients.Add(c);
                var sendThread = new Thread(() => SendLoop(c)) { IsBackground = true };
                sendThread.Start();
                ReadLoop(c);
            } catch { c.alive = false; }
        }

        static bool Handshake(WsClient c) {
            var s = c.stream;
            var sb = new StringBuilder();
            var buf = new byte[1];
            // read HTTP headers until blank line
            while (true) {
                int n = s.Read(buf, 0, 1);
                if (n <= 0) return false;
                sb.Append((char)buf[0]);
                if (sb.Length > 8192) return false;
                if (sb.Length >= 4 && sb.ToString(sb.Length - 4, 4) == "\r\n\r\n") break;
            }
            string headers = sb.ToString();
            string key = null;
            foreach (var line in headers.Split('\n')) {
                var t = line.Trim();
                if (t.StartsWith("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase))
                    key = t.Substring(18).Trim();
            }
            if (key == null) return false;
            string accept = Convert.ToBase64String(SHA1.Create().ComputeHash(
                Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
            var resp = Encoding.ASCII.GetBytes(
                "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n");
            s.Write(resp, 0, resp.Length);
            return true;
        }

        void ReadLoop(WsClient c) {
            var s = c.stream; var hdr = new byte[2];
            while (c.alive && running) {
                int n = ReadFull(s, hdr, 2);
                if (n < 2) break;
                int opcode = hdr[0] & 0x0F;
                bool masked = (hdr[1] & 0x80) != 0;
                long len = hdr[1] & 0x7F;
                if (len == 126) { var b = new byte[2]; if (ReadFull(s, b, 2) < 2) break; len = (b[0] << 8) | b[1]; }
                else if (len == 127) { var b = new byte[8]; if (ReadFull(s, b, 8) < 8) break; len = 0; for (int i = 0; i < 8; i++) len = (len << 8) | b[i]; }
                if (len > 65536) break;
                byte[] mask = null;
                if (masked) { mask = new byte[4]; if (ReadFull(s, mask, 4) < 4) break; }
                var payload = new byte[len];
                if (ReadFull(s, payload, (int)len) < len) break;
                if (masked) for (int i = 0; i < payload.Length; i++) payload[i] ^= mask[i & 3];
                if (opcode == 8) break;                 // close
                if (opcode == 9) { EnqueueRaw(c, Pong(payload)); continue; } // ping -> pong
                if (opcode != 1) continue;              // text only
                string msg = Encoding.UTF8.GetString(payload);
                lock (c.inbox) c.inbox.Add(msg);
            }
            c.alive = false;
        }

        static int ReadFull(NetworkStream s, byte[] buf, int count) {
            int got = 0;
            while (got < count) {
                int n = s.Read(buf, got, count - got);
                if (n <= 0) return got;
                got += n;
            }
            return got;
        }

        static byte[] Pong(byte[] payload) => Frame(10, payload);

        static byte[] Frame(int opcode, byte[] payload) {
            var ms = new List<byte> { (byte)(0x80 | opcode) };
            if (payload.Length < 126) ms.Add((byte)payload.Length);
            else if (payload.Length < 65536) { ms.Add(126); ms.Add((byte)(payload.Length >> 8)); ms.Add((byte)payload.Length); }
            else { ms.Add(127); for (int i = 7; i >= 0; i--) ms.Add((byte)((long)payload.Length >> (8 * i))); }
            ms.AddRange(payload);
            return ms.ToArray();
        }

        readonly Dictionary<int, byte[]> pendingRaw = new();
        void EnqueueRaw(WsClient c, byte[] raw) { lock (pendingRaw) pendingRaw[c.connId] = raw; }

        void SendLoop(WsClient c) {
            while (c.alive && running) {
                string[] batch = null;
                lock (c.outbox) if (c.outbox.Count > 0) { batch = c.outbox.ToArray(); c.outbox.Clear(); }
                byte[] raw = null;
                lock (pendingRaw) if (pendingRaw.Remove(c.connId, out raw)) { }
                try {
                    if (raw != null) { c.stream.Write(raw, 0, raw.Length); }
                    if (batch != null) foreach (var m in batch) {
                        var f = Frame(1, Encoding.UTF8.GetBytes(m));
                        c.stream.Write(f, 0, f.Length);
                    }
                } catch { c.alive = false; break; }
                if (batch == null && raw == null) Thread.Sleep(4);
            }
        }

        // main-thread API -------------------------------------------------
        public void Send(WsClient c, string msg) { if (c.alive) lock (c.outbox) c.outbox.Add(msg); }
        public void Broadcast(string msg) { lock (sync) foreach (var c in clients) Send(c, msg); }
        public List<string> Drain(WsClient c) { lock (c.inbox) { var r = new List<string>(c.inbox); c.inbox.Clear(); return r; } }
        public List<WsClient> Snapshot() { lock (sync) return clients.FindAll(c => c.alive); }
        public void DropDead() { lock (sync) clients.RemoveAll(c => !c.alive); }
    }
}
