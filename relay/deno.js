// Deno Deploy adapter for the Blast Island relay. No dependencies.
// Deploy: put this folder on Deno Deploy, entry point deno.js. Clients connect
// to wss://<app>.deno.dev/ . A plain GET returns live room stats.
import { Relay } from "./core.js";

const relay = new Relay();
const live = new Map();
let nextConn = 1;

function flush(list) {
  for (const m of list) {
    const s = live.get(m.conn);
    if (s && s.readyState === 1) { try { s.send(m.text); } catch {} }
  }
}

Deno.serve((req) => {
  if (req.headers.get("upgrade") !== "websocket") {
    return new Response(JSON.stringify(relay.stats()), {
      headers: { "content-type": "application/json", "cache-control": "no-store" },
    });
  }
  const { socket, response } = Deno.upgradeWebSocket(req);
  const id = nextConn++;
  live.set(id, socket);
  relay.addConn(id);
  socket.onmessage = (e) => flush(relay.handle(id, e.data));
  socket.onclose = () => { live.delete(id); flush(relay.disconnect(id)); };
  socket.onerror = () => {};
  return response;
});

setInterval(() => flush(relay.sweep()), 60_000);
