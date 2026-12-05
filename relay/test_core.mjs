import { Relay, CODE_ALPHABET } from "./core.js";

let pass = 0, fail = 0;
function ok(cond, name) { if (cond) { pass++; } else { fail++; console.log("FAIL:", name); } }
const parse = (list) => list.map((m) => ({ conn: m.conn, msg: JSON.parse(m.text) }));
const to = (list, conn) => parse(list).filter((m) => m.conn === conn).map((m) => m.msg);

// create
let r = new Relay({ now: () => 1000 });
r.addConn(1); r.addConn(2); r.addConn(3); r.addConn(4); r.addConn(5);
let out = r.create ? r.handle(1, '{"t":"create"}') : null;
let room = to(out, 1)[0];
ok(room.t === "room" && room.host === true && room.you === "p1", "create returns room to host as p1");
ok(room.code.length === 4 && [...room.code].every((ch) => CODE_ALPHABET.includes(ch)), "code is 4 chars from the safe alphabet");
ok(!/[IO01]/.test(room.code), "code has no I O 0 1");
const code = room.code;

// join, case-insensitive
out = r.handle(2, JSON.stringify({ t: "join", code: code.toLowerCase() }));
ok(to(out, 2)[0].you === "p2" && to(out, 2)[0].host === false, "second player joins as p2, lowercase code accepted");
ok(to(out, 1)[0].t === "peer" && to(out, 1)[0].id === "p2", "host is told a peer arrived");
ok(to(out, 2)[0].players.length === 2, "joiner gets the roster");

// bad code
out = r.handle(3, JSON.stringify({ t: "join", code: "ZZZZ" }));
ok(to(out, 3)[0].reason === "no_such_room", "unknown code is refused");

// game frames forward to the others only
out = r.handle(2, JSON.stringify({ t: "input", tick: 7 }));
ok(out.length === 1 && out[0].conn === 1 && JSON.parse(out[0].text).tick === 7, "input forwards to host only, verbatim");
out = r.handle(1, JSON.stringify({ t: "snap", tick: 8 }));
ok(out.length === 1 && out[0].conn === 2, "snapshot forwards to the client only");

// routing: "to" addresses one member, "from" is stamped and cannot be spoofed
r.handle(3, JSON.stringify({ t: "join", code }));
out = r.handle(1, JSON.stringify({ t: "welcome", to: "p2", id: "p2" }));
ok(out.length === 1 && out[0].conn === 2, 'a frame addressed to p2 reaches only p2');
ok(JSON.parse(out[0].text).from === "p1", 'the relay stamps from with the real sender');
out = r.handle(2, JSON.stringify({ t: "input", from: "p1" }));
ok(JSON.parse(out[0].text).from === "p2", 'a client cannot claim to be the host');
out = r.handle(1, JSON.stringify({ t: "snap", to: "host" }));
ok(out.length === 0, 'a frame addressed to the host does not come back to the host');
r.handle(3, '{"t":"leave"}');

// frame before joining
out = r.handle(5, JSON.stringify({ t: "input" }));
ok(to(out, 5)[0].reason === "no_room", "frame without a room is refused");

// fill to 4, then full
r.handle(3, JSON.stringify({ t: "join", code }));
r.handle(4, JSON.stringify({ t: "join", code }));
out = r.handle(5, JSON.stringify({ t: "join", code }));
ok(to(out, 5)[0].reason === "room_full", "fifth player is refused with room_full");

// leave frees the slot
out = r.handle(2, '{"t":"leave"}');
ok(out.filter((m) => m.conn !== 2).every((m) => JSON.parse(m.text).t === "peer_left"), "leaving tells the others");
out = r.handle(5, JSON.stringify({ t: "join", code }));
ok(to(out, 5)[0].you === "p2", "freed slot is reused");

// host disconnect closes the room
out = r.disconnect(1);
ok(parse(out).every((m) => m.msg.t === "closed" && m.msg.reason === "host_left"), "host leaving closes the room for everyone");
ok(!r.rooms.has(code), "closed room is gone");
out = r.handle(3, JSON.stringify({ t: "join", code }));
ok(to(out, 3)[0].reason === "no_such_room", "closed room cannot be joined");

// rate limit
r = new Relay({ rateMaxMsgs: 5, now: () => 5000 });
r.addConn(9);
r.handle(9, '{"t":"create"}');
let rateHit = false;
for (let i = 0; i < 10; i++) {
  const o = to(r.handle(9, '{"t":"ping"}'), 9);
  if (o[0] && o[0].reason === "rate") rateHit = true;
}
ok(rateHit, "a flood of messages hits the rate limit");

// ttl sweep
let clock = 0;
r = new Relay({ now: () => clock, roomTtlMs: 1000 });
r.addConn(1); r.addConn(2);
r.handle(1, '{"t":"create"}');
const c2 = JSON.parse(r.handle(2, JSON.stringify({ t: "join", code: JSON.parse(r.handle(1, '{"t":"ping"}')[0].text) && r.rooms.keys().next().value }))[0].text);
clock = 2000;
out = r.sweep();
ok(parse(out).every((m) => m.msg.reason === "expired") && r.rooms.size === 0, "stale rooms expire with a notice");

// garbage is ignored, not fatal
r = new Relay(); r.addConn(1);
ok(r.handle(1, "not json").length === 0, "non-JSON is dropped");
ok(r.handle(1, "x".repeat(9000)).length === 0, "oversized message is dropped");

console.log(`${pass} passed, ${fail} failed`);
process.exit(fail ? 1 : 0);
