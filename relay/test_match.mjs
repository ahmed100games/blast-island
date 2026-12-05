// Simulated 4-player room at game rates: a fake host ticking 30 Hz, three fake
// clients sending inputs 20 Hz, all through the real relay. Checks the flow the
// Unity build will use, not the game logic.
import { spawn } from "node:child_process";
import { WebSocket } from "ws";

const PORT = 8934;
const srv = spawn(process.execPath, ["node.mjs"], { env: { ...process.env, PORT: String(PORT) }, stdio: ["ignore", "pipe", "pipe"] });
srv.stderr.on("data", (d) => process.stdout.write("[relay:err] " + d));
const wait = (ms) => new Promise((r) => setTimeout(r, ms));
let pass = 0, fail = 0;
const ok = (c, n) => { if (c) pass++; else { fail++; console.log("FAIL:", n); } };

function peer() {
  const ws = new WebSocket(`ws://localhost:${PORT}/`);
  const q = [];
  ws.on("message", (d) => q.push({ t: Date.now(), m: JSON.parse(d.toString()) }));
  return {
    ws, q,
    open: () => new Promise((res, rej) => { ws.once("open", res); ws.once("error", rej); }),
    send: (o) => ws.send(JSON.stringify(o)),
    take: (type) => { const i = q.findIndex((x) => x.m.t === type); return i < 0 ? null : q.splice(i, 1)[0]; },
  };
}

await wait(600);
const host = peer(), c1 = peer(), c2 = peer(), c3 = peer();
await Promise.all([host.open(), c1.open(), c2.open(), c3.open()]);
host.send({ t: "create" });
await wait(120);
const code = host.take("room").m.code;

const clients = [c1, c2, c3];
for (const [i, c] of clients.entries()) { c.send({ t: "join", code }); await wait(80); ok(!!c.take("room"), `client ${i + 2} joined`); }
ok(host.q.filter((x) => x.m.t === "peer").length === 3, "host saw three peers arrive");

// pure relay round trip (app-level ping/pong)
const rtts = [];
for (let i = 0; i < 20; i++) {
  const t0 = Date.now();
  c1.send({ t: "ping" });
  await wait(20);
  const p = c1.take("pong");
  if (p) rtts.push(p.t - t0);
}
rtts.sort((a, b) => a - b);
console.log(`  relay ping rtt p50 ${rtts[Math.floor(rtts.length / 2)]} ms`);
ok(rtts.length >= 18 && rtts[Math.floor(rtts.length / 2)] < 30, "relay round trip is under 30 ms locally");

// host loop: 30 Hz sim, snapshot every 2nd tick (15 Hz), addressed per client like the real build will
const stats = { snapsSent: 0, inputsRecv: 0, lat: [], perClient: [0, 0, 0] };
let tick = 0, running = true;
const TICK = 1000 / 30;
const loop = setInterval(() => {
  tick++;
  const idx = [];
  host.q.forEach((x, i) => { if (x.m.t === "input") idx.push(i); });
  const inputs = idx.map((i) => host.q[i]);
  for (let i = idx.length - 1; i >= 0; i--) host.q.splice(idx[i], 1);
  stats.inputsRecv += inputs.length;
  for (const x of inputs) stats.lat.push(Date.now() - x.m.stamp);
  if (tick % 2 === 0) {
    clients.forEach((c, i) => {
      host.send({ t: "snap", to: `p${i + 2}`, tick, x: Math.sin(tick / 30) });
      stats.snapsSent++;
    });
  }
}, TICK);

// clients: input at 20 Hz
const inputTimers = clients.map((c, i) => setInterval(() => {
  c.send({ t: "input", tick, mx: Math.cos(tick / 20), mz: i === 0 ? 1 : 0, stamp: Date.now() });
}, 50));

await wait(6000);
running = false;
clearInterval(loop);
inputTimers.forEach(clearInterval);
await wait(300);

const delivered = clients.map((c) => c.q.filter((x) => x.m.t === "snap").length);
const totalSnapsPerClient = stats.snapsSent / 3;
ok(delivered.every((n) => n >= totalSnapsPerClient * 0.97), `snapshots delivered: ${delivered.join(",")} of ${totalSnapsPerClient}`);
ok(stats.inputsRecv >= 3 * 20 * 5.5, `inputs reached the host: ${stats.inputsRecv} of about ${Math.round(3 * 20 * 6)}`);
stats.lat.sort((a, b) => a - b);
const p50 = stats.lat[Math.floor(stats.lat.length * 0.5)];
const p95 = stats.lat[Math.floor(stats.lat.length * 0.95)];
// this figure includes waiting for the host's next 30 Hz tick drain (up to 33 ms), not relay cost alone
ok(p50 < 45 && p95 < 80, `input to host drain p50 ${p50} ms, p95 ${p95} ms locally`);
console.log(`  snaps/client ${delivered.join(",")}/${totalSnapsPerClient}  inputs ${stats.inputsRecv}  p50 ${p50}ms p95 ${p95}ms`);

// host leaves mid-match
host.ws.close();
await wait(300);
ok(clients.every((c) => c.take("closed")?.m.reason === "host_left"), "every client is told the room closed when the host leaves");
clients.forEach((c) => c.ws.close());
await wait(150);
srv.kill();
console.log(`${pass} passed, ${fail} failed`);
process.exit(fail ? 1 : 0);
