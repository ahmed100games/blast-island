// Dev adapter: runs the relay on Node so the room flow can be tested locally.
// Not for production. Deno Deploy is the target (see deno.js).
import { WebSocketServer } from "ws";
import { Relay } from "./core.js";

const port = Number(process.env.PORT || 8932);
const relay = new Relay();
const live = new Map();
let nextConn = 1;

function flush(list) {
  for (const m of list) {
    const s = live.get(m.conn);
    if (s && s.readyState === 1) { try { s.send(m.text); } catch {} }
  }
}

const wss = new WebSocketServer({ port });
wss.on("connection", (sock) => {
  const id = nextConn++;
  live.set(id, sock);
  relay.addConn(id);
  sock.on("message", (data) => flush(relay.handle(id, data.toString())));
  sock.on("close", () => { live.delete(id); flush(relay.disconnect(id)); });
  sock.on("error", () => {});
});
setInterval(() => flush(relay.sweep()), 60_000).unref();
console.log(`blast-island relay (node dev) on ws://localhost:${port}`);
