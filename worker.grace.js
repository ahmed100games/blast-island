// Blast Island relay on Cloudflare Workers.
// One Durable Object holds the relay core (rooms, codes, forwarding) and every
// live socket, so the game logic stays identical to relay/core.js. Static files
// from ./web are served by the same Worker.
import { Relay } from "./relay/core.js";

export class RelayDO {
  constructor(state, env) {
    this.state = state;
    this.env = env;
    this.relay = new Relay({});
    this.sockets = new Map(); // connId -> WebSocket
  }

  stats() {
    this.relay.sweep(); // drop expired rooms and rooms whose host never came back
    let rooms = 0, players = 0;
    for (const r of this.relay.rooms.values()) { rooms++; players += r.members.size; }
    return { rooms, players, conns: this.relay.conns.size };
  }

  send(outs) {
    for (const o of outs) {
      const ws = this.sockets.get(o.conn);
      if (!ws) continue;
      try { ws.send(o.text); } catch { /* socket already gone */ }
    }
  }

  drop(connId) {
    this.send(this.relay.disconnect(connId));
    this.sockets.delete(connId);
  }

  async fetch(request) {
    const upgrade = request.headers.get("Upgrade");
    if (upgrade !== "websocket") {
      return new Response(JSON.stringify(this.stats()), {
        headers: { "content-type": "application/json", "access-control-allow-origin": "*" },
      });
    }
    const pair = new WebSocketPair();
    const client = pair[0];
    const server = pair[1];
    server.accept();
    const connId = crypto.randomUUID();
    this.sockets.set(connId, server);
    this.relay.addConn(connId);
    server.addEventListener("message", (e) => {
      if (typeof e.data !== "string") return;
      this.send(this.relay.handle(connId, e.data));
    });
    server.addEventListener("close", () => this.drop(connId));
    server.addEventListener("error", () => this.drop(connId));
    return new Response(null, { status: 101, webSocket: client });
  }
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    const wantsSocket = request.headers.get("Upgrade") === "websocket";
    if (wantsSocket || url.pathname === "/ws" || url.pathname === "/stats") {
      const id = env.RELAY.idFromName("relay");
      return env.RELAY.get(id).fetch(request);
    }
    // Unity's loader asks for the .gz payloads directly; they must be served
    // with Content-Encoding: gzip or the browser hands raw gzip bytes to Unity.
    const gz = url.pathname.match(/^\/Build\/([^/]+\.gz)$/);
    if (gz) {
      const assetUrl = new URL(request.url);
      const res = await env.ASSETS.fetch(new Request(assetUrl.toString(), request));
      if (!res.ok) return res;
      const inner = gz[1].replace(/\.gz$/, "");
      const type = inner.endsWith(".wasm") ? "application/wasm"
        : inner.endsWith(".js") ? "application/javascript"
        : "application/octet-stream";
      const h = new Headers(res.headers);
      h.set("Content-Encoding", "gzip");
      h.set("Content-Type", type);
      return new Response(res.body, { status: 200, headers: h });
    }
    return env.ASSETS.fetch(request);
  },
};
