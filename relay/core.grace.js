"use strict";
// Blast Island relay core: rooms, codes, membership, forwarding.
// No game logic and no I/O. A transport adapter feeds text in and sends out
// exactly what comes back, so the same core runs on Deno Deploy and on Node.

const CODE_ALPHABET = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no I/1/O/0
const DEFAULTS = {
  maxPlayers: 4,
  maxRooms: 2000,
  roomTtlMs: 3 * 60 * 60 * 1000,
  // How long a room outlives its host's socket. A host whose tab reloads, whose
  // network blips, or whose Worker instance restarts gets this long to come back
  // and reclaim the code, and a joiner who arrives in that window still gets
  // seated instead of "no such room".
  hostGraceMs: 3 * 60 * 1000,
  rateWindowMs: 1000,
  rateMaxMsgs: 240,
  maxTextLen: 8192,
};

function makeCode(rand) {
  let s = "";
  for (let i = 0; i < 4; i++) s += CODE_ALPHABET[Math.floor(rand() * CODE_ALPHABET.length)];
  return s;
}

class Relay {
  constructor(opts = {}) {
    this.o = Object.assign({}, DEFAULTS, opts);
    this.now = this.o.now || (() => Date.now());
    this.rand = this.o.rand || Math.random;
    // code -> { code, hostConn, hostGoneAt, createdAt, members: Map(connId -> slot) }
    // hostConn is null while the host is away but the room is still in its grace window.
    this.rooms = new Map();
    this.conns = new Map(); // connId -> { connId, room, slot, msgs, windowStart }
  }

  out(connId, obj) { return { conn: connId, text: JSON.stringify(obj) }; }

  addConn(connId) {
    this.conns.set(connId, { connId, room: null, slot: 0, msgs: 0, windowStart: this.now() });
  }

  disconnect(connId) {
    const c = this.conns.get(connId);
    if (!c) return [];
    this.conns.delete(connId);
    return c.room ? this.leaveRoom(c, "socket") : [];
  }

  handle(connId, text) {
    const c = this.conns.get(connId);
    if (!c) return [];
    if (typeof text !== "string" || text.length > this.o.maxTextLen) return [];
    if (!this.rateOk(c)) return [this.out(connId, { t: "error", reason: "rate" })];
    let msg;
    try { msg = JSON.parse(text); } catch { return []; }
    const t = msg && msg.t;
    if (t === "create") return this.create(c);
    if (t === "join") return this.join(c, msg);
    if (t === "reclaim") return this.reclaim(c, msg);
    if (t === "leave") return c.room ? this.leaveRoom(c, "leave") : [];
    if (t === "ping") return [this.out(connId, { t: "pong", now: this.now() })];
    if (!c.room) return [this.out(connId, { t: "error", reason: "no_room" })];
    return this.forward(c, text); // game frame: opaque, forwarded to the rest of the room
  }

  rateOk(c) {
    const now = this.now();
    if (now - c.windowStart >= this.o.rateWindowMs) { c.windowStart = now; c.msgs = 0; }
    c.msgs++;
    return c.msgs <= this.o.rateMaxMsgs;
  }

  create(c) {
    if (c.room) return [this.out(c.connId, { t: "error", reason: "already_in_room" })];
    this.sweep();
    if (this.rooms.size >= this.o.maxRooms) return [this.out(c.connId, { t: "error", reason: "busy" })];
    let code = makeCode(this.rand), tries = 0;
    while (this.rooms.has(code) && tries++ < 64) code = makeCode(this.rand);
    if (this.rooms.has(code)) return [this.out(c.connId, { t: "error", reason: "busy" })];
    const room = { code, hostConn: c.connId, hostGoneAt: 0, createdAt: this.now(), members: new Map() };
    this.rooms.set(code, room);
    c.room = code; c.slot = 1;
    room.members.set(c.connId, 1);
    return [this.out(c.connId, {
      t: "room", code, you: "p1", host: true, max: this.o.maxPlayers, players: [{ id: "p1" }],
    })];
  }

  // A host whose socket dropped comes back with the code it was given and takes
  // the room over again, as long as nobody else has claimed the host seat.
  reclaim(c, msg) {
    if (c.room) return [this.out(c.connId, { t: "error", reason: "already_in_room" })];
    const code = String(msg.code || "").toUpperCase().trim();
    const room = this.rooms.get(code);
    if (!room) return [this.out(c.connId, { t: "error", reason: "no_such_room" })];
    if (room.hostConn) return [this.out(c.connId, { t: "error", reason: "host_present" })];
    if (room.members.has(1)) return [this.out(c.connId, { t: "error", reason: "host_taken" })];
    room.hostConn = c.connId; room.hostGoneAt = 0;
    c.room = code; c.slot = 1;
    room.members.set(c.connId, 1);
    const others = [];
    for (const [k, s] of room.members) if (k !== c.connId) others.push({ id: "p" + s });
    const out = [this.out(c.connId, {
      t: "room", code, you: "p1", host: true, max: this.o.maxPlayers,
      players: others.concat([{ id: "p1" }]),
    })];
    for (const k of room.members.keys()) if (k !== c.connId) out.push(this.out(k, { t: "peer", id: "p1" }));
    return out;
  }

  join(c, msg) {
    if (c.room) return [this.out(c.connId, { t: "error", reason: "already_in_room" })];
    this.sweep();
    const code = String(msg.code || "").toUpperCase().trim();
    const room = this.rooms.get(code);
    if (!room) return [this.out(c.connId, { t: "error", reason: "no_such_room" })];
    if (room.members.size >= this.o.maxPlayers) return [this.out(c.connId, { t: "error", reason: "room_full" })];
    const slot = this.freeSlot(room);
    const pid = "p" + slot;
    c.room = code; c.slot = slot;
    room.members.set(c.connId, slot);
    const others = [];
    for (const [k, s] of room.members) if (k !== c.connId) others.push({ id: "p" + s });
    const out = [this.out(c.connId, {
      t: "room", code, you: pid, host: false, max: this.o.maxPlayers,
      players: others.concat([{ id: pid }]),
    })];
    for (const k of room.members.keys()) if (k !== c.connId) out.push(this.out(k, { t: "peer", id: pid }));
    return out;
  }

  // reason: "leave" (the client asked to go) or "socket" (the socket went away)
  leaveRoom(c, reason = "leave") {
    const code = c.room, pid = "p" + c.slot;
    const room = this.rooms.get(code);
    c.room = null; c.slot = 0;
    if (!room) return [];
    const wasHost = room.hostConn === c.connId;
    room.members.delete(c.connId);
    const out = [];
    if (wasHost && reason === "socket") {
      // The host is not necessarily gone for good: hold the room, keep everyone
      // seated, and let the host reclaim the code inside hostGraceMs.
      room.hostConn = null;
      room.hostGoneAt = this.now();
      return out;
    }
    if (room.members.size === 0) { this.rooms.delete(code); return out; }
    if (wasHost) {
      for (const k of room.members.keys()) {
        out.push(this.out(k, { t: "closed", reason: "host_left" }));
        const oc = this.conns.get(k);
        if (oc) { oc.room = null; oc.slot = 0; }
      }
      this.rooms.delete(code);
      return out;
    }
    for (const k of room.members.keys()) out.push(this.out(k, { t: "peer_left", id: pid }));
    return out;
  }

  // Game frames are opaque to the relay except for two routing fields it owns:
  // "from" (stamped here, so a client cannot claim to be someone else) and "to"
  // (an optional target: "p2", "host", or absent for everyone else in the room).
  forward(c, text) {
    const room = this.rooms.get(c.room);
    if (!room) return [];
    let msg;
    try { msg = JSON.parse(text); } catch { return []; }
    if (!msg || typeof msg !== "object") return [];
    msg.from = "p" + c.slot;
    const to = typeof msg.to === "string" ? msg.to : null;
    const text2 = JSON.stringify(msg);
    const out = [];
    for (const [k, slot] of room.members) {
      if (k === c.connId) continue;
      if (to === "host") { if (k !== room.hostConn) continue; }
      else if (to) { if ("p" + slot !== to) continue; }
      out.push({ conn: k, text: text2 });
    }
    return out;
  }

  // slot 1 belongs to the host, so it is not handed out while the host is away
  freeSlot(room) {
    const used = new Set(room.members.values());
    const first = room.hostConn ? 1 : 2;
    for (let s = first; s <= this.o.maxPlayers; s++) if (!used.has(s)) return s;
    return 0;
  }

  // drop rooms that outlived the TTL, and rooms whose host never came back;
  // returns notices to send
  sweep() {
    const now = this.now(), out = [];
    for (const [code, room] of this.rooms) {
      const expired = now - room.createdAt >= this.o.roomTtlMs;
      const hostGone = room.hostConn === null && room.hostGoneAt > 0 &&
        now - room.hostGoneAt >= this.o.hostGraceMs;
      if (!expired && !hostGone) continue;
      const reason = expired ? "expired" : "host_left";
      for (const k of room.members.keys()) {
        out.push(this.out(k, { t: "closed", reason }));
        const oc = this.conns.get(k);
        if (oc) { oc.room = null; oc.slot = 0; }
      }
      this.rooms.delete(code);
    }
    return out;
  }

  stats() {
    this.sweep();
    let players = 0;
    for (const r of this.rooms.values()) players += r.members.size;
    return { rooms: this.rooms.size, conns: this.conns.size, players };
  }
}

export { Relay, makeCode, CODE_ALPHABET, DEFAULTS };
