// End-to-end: four real WebSocket clients through the actual node adapter.
import { spawn } from "node:child_process";
import { WebSocket } from "ws";

const PORT = 8933;
const srv = spawn(process.execPath, ["node.mjs"], { env: { ...process.env, PORT: String(PORT) }, stdio: ["ignore", "pipe", "pipe"] });
srv.stdout.on("data", (d) => process.stdout.write("[relay] " + d));
srv.stderr.on("data", (d) => process.stdout.write("[relay:err] " + d));

const wait = (ms) => new Promise((r) => setTimeout(r, ms));
let pass = 0, fail = 0;
const ok = (c, n) => { if (c) pass++; else { fail++; console.log("FAIL:", n); } };

function client(name) {
  const ws = new WebSocket(`ws://localhost:${PORT}/`);
  const inbox = [];
  ws.on("message", (d) => inbox.push(JSON.parse(d.toString())));
  return {
    name, ws, inbox,
    open: () => new Promise((res, rej) => { ws.once("open", res); ws.once("error", rej); }),
    send: (o) => ws.send(JSON.stringify(o)),
    next: async (t, ms = 1500) => {
      const t0 = Date.now();
      while (Date.now() - t0 < ms) {
        const i = inbox.findIndex((m) => m.t === t);
        if (i >= 0) return inbox.splice(i, 1)[0];
        await wait(5);
      }
      return null;
    },
  };
}

await wait(600);
const a = client("host"), b = client("p2"), c = client("p3"), d = client("p4"), e = client("p5");
await Promise.all([a.open(), b.open(), c.open(), d.open(), e.open()]);

a.send({ t: "create" });
const roomA = await a.next("room");
ok(roomA && roomA.host && roomA.you === "p1", "host creates a room");
const code = roomA.code;

b.send({ t: "join", code });
const roomB = await b.next("room");
ok(roomB && roomB.you === "p2" && !roomB.host, "second player joins as p2");
ok(!!(await a.next("peer")), "host sees the peer arrive");

c.send({ t: "join", code }); d.send({ t: "join", code });
ok((await c.next("room")).you === "p3" && (await d.next("room")).you === "p4", "p3 and p4 join");
e.send({ t: "join", code });
ok((await e.next("error"))?.reason === "room_full", "fifth connection is refused");

// forwarding both ways
const t0 = Date.now();
a.send({ t: "snap", tick: 42 });
const snaps = await Promise.all([b.next("snap"), c.next("snap"), d.next("snap")]);
ok(snaps.every((s) => s && s.tick === 42), "snapshot reaches all three clients");
b.send({ t: "input", tick: 43, mx: 1 });
const inp = await a.next("input");
ok(inp && inp.tick === 43 && inp.mx === 1, "input reaches the host");
ok(Date.now() - t0 < 100, "forwarding is immediate locally");

// throughput: 15 Hz snapshots for 2 s, measure delivery to three clients
const before = [b.inbox.length, c.inbox.length, d.inbox.length];
for (let i = 0; i < 30; i++) { a.send({ t: "snap", tick: 100 + i }); await wait(66); }
await wait(200);
const got = [b.inbox.length - before[0], c.inbox.length - before[1], d.inbox.length - before[2]];
ok(got.every((n) => n >= 29), `all 30 snapshots delivered to all clients (${got.join(",")})`);

// leave and host close
b.ws.close();
const left = await a.next("peer_left");
ok(left?.id === "p2", "host is told p2 left");
a.ws.close();
const closed = await c.next("closed");
ok(closed?.reason === "host_left", "clients are told the host left and the room closed");
c.ws.close(); d.ws.close(); e.ws.close();
await wait(200);
srv.kill();

console.log(`${pass} passed, ${fail} failed`);
process.exit(fail ? 1 : 0);
