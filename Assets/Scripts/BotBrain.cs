// Blast Island - bot brain. Simple FSM: gather C-data -> convert at tower -> fight.
// All behavior values are MODERN PROPOSAL (original AI never documented).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlastIsland {
    public class BotBrain {
        public readonly string id;
        readonly System.Random rng;
        float rethink, throwCd, dodgeCd, wanderA;
        string targetKind = "wander"; EntityRef target;

        public class EntityRef { public Entity e; public Pickup p; }

        public BotBrain(string id, int seed) { this.id = id; rng = new System.Random(seed); wanderA = (float)rng.NextDouble() * 6.28f; throwCd = 2f; }

        public struct Intent {
            public Vector3 move; public bool jump, dodge, convert;
            public string throwType; public Vector3 throwDir;
            public string craft; // special BIM to craft this tick, if any
        }

        public Intent Think(float dt, Entity self, WorldCtx ctx) {
            var o = new Intent();
            if (!self.alive) return o;
            rethink -= dt; throwCd -= dt; dodgeCd -= dt;

            if (dodgeCd <= 0) {
                foreach (var b in ctx.liveBims) {
                    var d = b.pos - self.pos; d.y = 0;
                    if (d.sqrMagnitude < 16f) {
                        o.dodge = true; dodgeCd = 2.5f;
                        o.move = new Vector3(-d.z, 0, d.x).normalized;
                        return o;
                    }
                }
            }

            var core = ctx.core.ById(id);
            if (rethink <= 0) {
                rethink = 0.7f + (float)rng.NextDouble() * 0.6f;
                Entity near = null; float nd = float.MaxValue;
                foreach (var p in ctx.entities) {
                    if (p.id == id || !p.alive) continue;
                    float d = (p.pos - self.pos).sqrMagnitude;
                    if (d < nd) { nd = d; near = p; }
                }
                // Craft when materials allow (recipes MP). Per-type caps keep the bag varied.
                // Cracker is crafted too (VERIFIED: only Timer is a starting BIM).
                if (core.materials >= 2 && rng.NextDouble() < 0.7) {
                    if (near != null && nd < 225f && core.materials >= 3 && ctx.core.BimCount(id, "flame") < 2) o.craft = "flame";
                    else if (core.materials >= 3 && ctx.core.BimCount(id, "homing") < 2) o.craft = "homing";
                    else if (ctx.core.BimCount(id, "placed") < 1) o.craft = "placed";
                    else if (ctx.core.BimCount(id, "cracker") < 2) o.craft = "cracker";
                }
                if (core.cdata >= 60) { targetKind = "tower"; target = null; }
                else if (near != null && nd < 225f && rng.NextDouble() < 0.6) { targetKind = "enemy"; target = new EntityRef { e = near }; }
                else {
                    Pickup best = null; float bd = float.MaxValue;
                    foreach (var pk in ctx.pickups) {
                        if (!pk.active) continue;
                        float d = (pk.pos - self.pos).sqrMagnitude;
                        if (d < bd) { bd = d; best = pk; }
                    }
                    if (best != null) { targetKind = "pickup"; target = new EntityRef { p = best }; }
                    else targetKind = "wander";
                }
            }

            Vector3 tp = self.pos;
            if (targetKind == "tower") tp = ctx.towerPos;
            else if (targetKind == "enemy") {
                var e = target.e;
                if (e == null || !e.alive) { rethink = 0; return o; }
                tp = e.pos;
                float d2 = (e.pos - self.pos).sqrMagnitude;
                if (d2 < 289f && throwCd <= 0) {
                    throwCd = 2.2f + (float)rng.NextDouble() * 1.6f;
                    if (d2 < 64f && ctx.core.BimCount(id, "placed") > 0 && self.hp < 80) o.throwType = "placed"; // drop a mine in a close fight
                    else if (d2 < 100f && ctx.core.BimCount(id, "flame") > 0) o.throwType = "flame";
                    else if (d2 > 49f && ctx.core.BimCount(id, "homing") > 0) o.throwType = "homing";
                    else o.throwType = d2 < 64f && ctx.core.BimCount(id, "cracker") > 0 ? "cracker" : "timer";
                    o.throwDir = (e.pos + e.vel * 0.4f) - self.pos;
                }
                if (d2 < 36f) tp = self.pos - (e.pos - self.pos); // keep distance
            }
            else if (targetKind == "pickup") {
                if (target.p == null || !target.p.active) { rethink = 0; return o; }
                tp = target.p.pos;
            }
            else {
                wanderA += ((float)rng.NextDouble() - 0.5f) * dt * 2f;
                tp = self.pos + new Vector3(Mathf.Cos(wanderA), 0, Mathf.Sin(wanderA)) * 10f;
            }

            var dir = tp - self.pos; dir.y = 0;
            o.move = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.zero;
            if (Vector3.Distance(self.pos, ctx.towerPos) < 3.2f && ctx.core.CanConvert(id)) o.convert = true;
            return o;
        }
    }
}
