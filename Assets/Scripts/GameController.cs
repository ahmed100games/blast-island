// Blast Island - GameController. Builds the whole scene from code (no external assets),
// runs the match loop: 8 players, 300s, bombs only, chips + C-data. Milestone 1: bots only.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlastIsland {
    // Crossfades idle/walk on a rigged character based on real movement speed.
    public class CharAnimDriver : MonoBehaviour {
        public Animation anim; public string idle, walk;
        Vector3 last; string cur;
        void Start() {
            last = transform.position;
            if (idle != null && anim[idle] != null) { anim[idle].wrapMode = WrapMode.Loop; anim.CrossFade(idle); cur = idle; }
            if (walk != null && anim[walk] != null) anim[walk].wrapMode = WrapMode.Loop;
        }
        void Update() {
            var p = transform.position;
            float sp = (p - last).magnitude / Mathf.Max(Time.deltaTime, .0001f);
            last = p;
            string want = sp > .8f ? walk : idle;
            if (want != null && want != cur && anim[want] != null) { anim.CrossFade(want, .25f); cur = want; }
        }
    }

    // Procedural walk/idle for the proportioned human fighter: pivots swing with real movement speed.
    public class HumanWalk : MonoBehaviour {
        public Transform legL, legR, kneeL, kneeR, armL, armR, elbowL, elbowR, torso, head;
        Vector3 last; float phase, amp, torsoY, run;
        // RUN TUNING (Ahmed 2026-12-05: "it walks, it doesn't run"). All numbers are MY tuning, not original-game data.
        // Gait is driven by real ground speed: stride length per full cycle (two steps) grows with speed, so cadence = speed / stride and the feet do not skate.
        // Was: fixed 1.5 rad per metre (4.19 m per cycle, but a 42 deg swing only covers ~2.5 m) -> feet slid, and the same pose at every speed.
        const float WALK_CYCLE = 2.5f, RUN_CYCLE = 3.3f;      // metres of ground per full cycle
        const float RUN_FROM = 3.2f, RUN_FULL = 5.6f;         // m/s where the gait starts / finishes blending into a run (BASE_SPEED 6, walker 7.1)
        const float SWING_WALK = 42f, SWING_RUN = 62f;        // leg swing, degrees
        const float KNEE_WALK = 55f, KNEE_RUN = 110f;         // knee flexion on the recovery leg
        const float ARM_WALK = 34f, ARM_RUN = 62f;            // arm swing
        const float ELBOW_WALK = 30f, ELBOW_RUN = 95f;        // forearm bend (a run holds the elbows near 90)
        const float LEAN_RUN = 15f, BOB_RUN = .085f;          // forward lean, vertical bounce (two bounces per cycle, a flight phase)
        void Start() { last = transform.position; if (torso != null) torsoY = torso.localPosition.y; }
        void Update() {
            var p = transform.position; float dt = Mathf.Max(Time.deltaTime, .0001f);
            var d = p - last; d.y = 0; float sp = d.magnitude / dt; last = p;
            sp = Mathf.Min(sp, 12f);
            amp = Mathf.Lerp(amp, Mathf.Clamp01(sp / 5f), 1f - Mathf.Exp(-12f * dt));
            run = Mathf.Lerp(run, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RUN_FROM, RUN_FULL, sp)), 1f - Mathf.Exp(-9f * dt));
            float cycle = Mathf.Lerp(WALK_CYCLE, RUN_CYCLE, run);
            phase += sp / cycle * 6.2832f * dt;
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase), t = Time.time;
            float sw = Mathf.Lerp(SWING_WALK, SWING_RUN, run) * amp;
            if (legL != null) legL.localRotation = Quaternion.Euler(s * sw, 0, 0);
            if (legR != null) legR.localRotation = Quaternion.Euler(-s * sw, 0, 0);
            float kn = Mathf.Lerp(KNEE_WALK, KNEE_RUN, run) * amp, kb = 3f + 10f * run * amp;
            if (kneeL != null) kneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, -c) * kn + kb, 0, 0);
            if (kneeR != null) kneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, c) * kn + kb, 0, 0);
            float asw = Mathf.Lerp(ARM_WALK, ARM_RUN, run) * amp + Mathf.Sin(t * 1.3f) * 1.5f;
            if (armL != null) armL.localRotation = Quaternion.Euler(-s * asw, 0, -4f);
            if (armR != null) armR.localRotation = Quaternion.Euler(s * asw, 0, 4f);
            float eb = 18f + Mathf.Lerp(ELBOW_WALK, ELBOW_RUN, run) * amp;
            if (elbowL != null) elbowL.localRotation = Quaternion.Euler(-(eb + Mathf.Max(0f, s) * 12f * amp), 0, 0);
            if (elbowR != null) elbowR.localRotation = Quaternion.Euler(-(eb + Mathf.Max(0f, -s) * 12f * amp), 0, 0);
            float bob = Mathf.Lerp(.03f, BOB_RUN, run) * amp;
            if (torso != null) { var lp = torso.localPosition; lp.y = torsoY + Mathf.Abs(Mathf.Sin(phase)) * bob + Mathf.Sin(t * 1.6f) * .004f; torso.localPosition = lp; torso.localRotation = Quaternion.Euler(4f * amp + LEAN_RUN * run, s * Mathf.Lerp(5f, 9f, run) * amp, 0); }
            if (head != null) head.localRotation = Quaternion.Euler(-3f * amp - LEAN_RUN * .7f * run, -s * 3f * amp, 0); // head stays level while the torso leans
        }
    }

    // Mecanim twin of CharAnimDriver: feeds Speed into a humanoid-retargeted Idle/Walk controller.
    public class CharAnimDriverMecanim : MonoBehaviour {
        public Animator animator;
        Vector3 last;
        string testPose;
        void Start() {
            last = transform.position;
            string u = Application.absoluteURL ?? "";
            if (u.Contains("pose=walk")) testPose = "Walk";
            else if (u.Contains("pose=throw")) testPose = "Throw";
            else if (u.Contains("pose=sprint")) testPose = "Sprint";
            else if (u.Contains("pose=idle")) testPose = "Idle";
            if (animator != null) { animator.Rebind(); animator.Update(0); }
        }
        void Update() {
            if (animator != null && testPose != null) {
                animator.Play(testPose, 0, testPose == "Throw" ? .35f : .2f);
                animator.speed = 0;
                animator.Update(0);
                return; // URL-only frozen pose for repeatable visual verification, not gameplay
            }
    var p = transform.position;
            float sp = (p - last).magnitude / Mathf.Max(Time.deltaTime, .0001f);
            last = p;
            if (animator != null) animator.SetFloat("Speed", sp);
        }
    }

    // One frame of human intent, world-space (camera-relative already resolved).
    // Filled from devices offline, from the network on the server.
    public struct HumanCmd {
        public Vector3 move;
        public bool jump, dodge, throwNow, craft, radar;
        public int sel;          // -1 = no selection change
        public float aimYaw;
    }

    public class Entity {
        public string id, name, style;
        public GameObject go, crown;
        public Renderer[] rends; public Material[] origMats; public bool ghosted; // radar: green see-through silhouette while revealed
        public Vector3 pos { get => go.transform.position; set => go.transform.position = value; }
        public Vector3 vel = Vector3.zero;
        public float hp = 100, throwCd, dodgeCd, dodgeT, channel, kdT;
        public float stam = 1f;     // per-player stamina: p0 and every net-driven human; bots do not drain
        public int chips, cdata, mat; // client view only: values copied from the snapshot so the HUD can draw them
        public int b0, b1, b2, b3;    // client view only: per-BIM counts from the snapshot
        public bool vis;              // client view only: this enemy is revealed to the radar right now
        public bool alive = true, grounded, isBot;
        public int sel;
        public BotBrain brain;
        public bool netDriven;      // server: controlled by a remote client
        public HumanCmd netCmd;     // server: latest command from that client
    }

    public class Pickup { public Vector3 pos; public GameObject go; public bool active = true; public float respawnAt; public string kind = "cdata"; }
    public class LiveBim { public string type, owner; public Vector3 pos, vel; public float fuse; public GameObject go; public Entity target; public bool placed; public float arm; public float trailT; }
    public class FlameField { public string owner; public Vector3 center; public float expires; public readonly List<GameObject> visuals = new(); }
    public struct WorldCtx {
        public MatchCore core; public List<Entity> entities; public List<LiveBim> liveBims;
        public List<Pickup> pickups; public Vector3 towerPos;
    }

    public class GameController : MonoBehaviour {
        const float ARENA = 70f, HALF = 35f, GRAV = 22f, JUMP_V = 8.5f, THROW_V = 17f, THROW_UP = 4.5f;
        // Terrain heightfield: flat jungle clearing in the middle, rolling hills outward, a rocky ridge
        // before the coast, then a cliff drop to the sand ring. Single analytic source of truth so
        // movement, throws, the crate and every placement agree with the visible ground.
        public static float GroundH(float x, float z) {
            float r = Mathf.Sqrt(x * x + z * z);
            float hills = Mathf.PerlinNoise(x * .05f + 11.3f, z * .05f + 7.7f) * 2.6f
                        + Mathf.PerlinNoise(x * .13f + 3.1f, z * .13f + 19.4f) * .7f;
            hills = Mathf.Max(0f, hills - .5f);
            float flat = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 12f, r));    // clearing + tower pad stay flat
            float ridge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 29.5f, r)) * 3.4f;
            float beach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(31.5f, 34f, r)); // cliff falls to the sand ring
            return 0f; // Ahmed 2026-12-05: level arena floor - the surface stays flat and detail comes from rocks and props, not terrain shaping
            // (hills/ridge/beach kept above so the coast maths stays in one place if the shaping comes back)
        }
        const float BASE_SPEED = 6f, TIMER_FUSE = 4f, EXP_RADIUS = 4.5f, EXP_DMG = 62f, CRACKER_DMG = 42f;
        const int HIT_CDATA = 8, PICKUP_CDATA = 25;
        const float PICKUP_RESPAWN = 6f;

        static readonly string[] NAMES = { "YOU", "REX", "MIKA", "JIN", "SARA", "KEN", "LULU", "DAO" };
        static readonly Color[] COLORS = { new Color(.25f,.65f,1f), new Color(1f,.35f,.23f), new Color(.6f,1f,.23f), new Color(1f,.23f,.83f), new Color(.23f,1f,.83f), new Color(1f,.7f,.23f), new Color(.7f,.23f,1f), Color.white };
        static readonly Dictionary<string, float> STYLE_SPEED = new() { { "walker", 1.18f }, { "finder", 1f }, { "tracker", 1.05f } };

        static readonly string[] BIM_TYPES = { "timer", "cracker", "placed", "homing", "flame" }; // flame was missing here, so it could not be selected or crafted (fixed 2026-12-05)
        bool craftHook, craftDone; // test hook: ?craft=1 grants materials and crafts once after the match starts, so the craft banner can be captured
        static readonly string[] BIM_LABEL = { "TIMER", "CRACK", "MINE", "HOMING" };
        // Radar tuning: MP values (original radar timing unknown); instance fields so skills can modify them.
        float radarCdMax = 12f, radarReveal = 4f, waveMaxR = 40f;
        // Skill system (documented system; catalog UNKNOWN -> small labeled MP set; W-skill uses the one
        // documented example's exact numbers, S21). Equip 1 slot (equip count UNKNOWN).
        static readonly string[] SKILL_NAME = { "", "TERA-SHORT TIMER W", "LONG RADAR F", "SILENT STEP T" };
        static readonly string[] SKILL_STYLE = { "", "WALKER", "FINDER", "TRACKER" };
        static readonly string[] SKILL_DESC = {
            "",
            "Timer fuse -2s / blast power -12.3 (documented example, S21)",
            "Radar wave +50% range, +2s reveal, faster recharge (MODERN PROPOSAL)",
            "Dodge recharges 20% faster, wider gathering (MODERN PROPOSAL)" };
        static readonly string[] SKILL_SHORT = { "", "W", "F", "T" };
        int eqSkill; readonly int[] skillLvl = new int[4]; readonly int[] skillExp = new int[4];
        float timerFuse = TIMER_FUSE, timerDmg = EXP_DMG;
        int bp = 80, stage = 1, bpOld = 80, bpGain; // BP/STAGE visible progression stub (MP)
        bool expView = true, sortByLevel; bool matchEndDone; int placement;
        readonly System.Collections.Generic.List<(Vector3 pos, string text, float t)> floaters = new(); // +CData popups (VERIFIED V1)
        GameObject victoryRig;

        MatchCore core;
        List<Entity> ents = new();
        List<LiveBim> bims = new();
        List<Pickup> pickups = new();
        List<FlameField> flames = new();
        List<(GameObject go, float t, float s)> flashes = new();
        class Fx { public GameObject go; public Vector3 vel, spin; public float t, life, s0, rise, a0; public bool smoke; }
        readonly List<Fx> parts = new(); // explosion debris + smoke puffs + homing trail (graphic04 / graphic01)
        readonly Dictionary<string, string> killVia = new();
        readonly Dictionary<string, float> revealed = new(); // radar wave reveal-until per entity
        float radarCd, waveT = -1;
        GameObject waveGo; Material waveMat; Mesh ringMesh; // world-space golden radar wave (footage: gold ring sweeps the ground)
        readonly List<Bounds> obstacles = new();
        readonly List<Bounds> camBlockers = new(); // canopy etc: block the camera, not movement
        readonly List<(GameObject go, string kind)> natureProps = new(); // every placed rock and tree, so the collider audit can count them per instance
        GameObject crate; GameObject chute; bool crateLanded = true;
        GameObject crateBeam, crateBeacon; // visibility aids for the drop (MY tuning: a translucent column and a pulsing beacon)
        Vector3 towerPos = Vector3.zero;
        System.Random rng = new(42);

        string phase = "menu"; // menu | play | over
        bool flagsRead;  // URL test flags are read once, before the first Update runs
        static string charPick; static bool charPickRead; // ?char=<substring of prefab name>: pin which candidate model spawns
        static string dbgPrefab = "-"; // last prefab BuildCharacter picked, shown by ?dbg=1
        bool dbgOn;      // ?dbg=1: draw the showcase parameters on the canvas so a still proves what actually loaded
        bool showMode;   // ?show=1: fixed showcase spawn for character-comparison frames (test hook, not gameplay)
        bool hudOff;     // ?hud=0: hide the whole overlay so a comparison frame is not covered by the joysticks
        float camMult = 1f; // ?cam=<mult> test hook: scales the third-person boom so a close-up frame can be captured
        float camYaw, camPitch = 0.12f; float stam = 1f; // third-person over-the-shoulder default (Ahmed 2026-12-02: PUBG-style view)
        Vector2 stick; bool stickOn; Vector2 stickOrigin;
        const float STICK_R = 62f, STICK_KNOB = 34f; // thumb travel for full deflection, and how far the knob is drawn from its anchor
        Texture2D circleTex, ringTex, bombTex, gearTex, lensTex; bool gearOpen; bool bimOpen;
        static readonly Vector2 CAM_PAD = new Vector2(842f, 124f); // touch coords (y from bottom): look pad, clear of the action column and the craft row
        static readonly Vector2 MOVE_PAD = new Vector2(132f, 124f); // touch coords (y from bottom), fixed original-style pad; right of the HUD panel so the label never overlaps it
        static readonly string[] BIM_SHORT = { "TIM", "CRA", "MNE", "HOM" };
        static readonly Color[] BIM_COL = { new Color(.72f,.78f,.62f), new Color(.95f,.55f,.18f), new Color(.90f,.30f,.25f), new Color(.40f,.70f,.95f), new Color(1f,.62f,.12f) };

        static Texture2D MakeCircle(int size, bool ring) {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size / 2f;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(r, r));
                float a = ring ? Mathf.Clamp01(1.5f - Mathf.Abs(d - (r - 2.5f))) : Mathf.Clamp01(r - d);
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            t.Apply(); return t;
        }
        bool CircleBtn(float cx, float cy, float r, Color tint, string label, GUIStyle st) {
            var rc = new Rect(cx - r, cy - r, r * 2, r * 2);
            GUI.color = tint; GUI.DrawTexture(rc, circleTex); GUI.color = Color.white;
            if (label != null) GUI.Label(rc, label, st);
            return GUI.Button(rc, "", GUIStyle.none);
        }

        // IMGUI only sees the primary touch, so a finger that lands on a HUD button while the sticks are held never
        // clicks it. Hit-test the same rects against every finger ourselves (phone play: move + aim + throw at once).
        bool HudTouch(Vector2 tp, int fid) {
            bool clientMode = clientUrl != null || netClient; // online member: no local match core, but the same touch HUD
            if (phase != "play" || (core == null && !clientMode) || ents.Count == 0) return false;
            if (gearOpen || bimOpen) return false; // modal panels are tap-only; IMGUI handles those
            bool In(Rect r) => tp.x >= r.x && tp.x <= r.x + r.width && tp.y >= VH - (r.y + r.height) && tp.y <= VH - r.y;
            if (craftOpen && !clientMode) { // craft list: rows craft on tap; a tap anywhere else closes it and still acts normally
                for (int ri = 0; ri < CRAFT_LIST.Length; ri++) if (In(CraftRow(ri, 504, 49))) { CraftRowTap(ri); Click(); return true; }
                if (!In(new Rect(430 - 35, 504 - 24.5f, 70, 49))) craftOpen = false;
            }
            if (In(new Rect(809.5f + 6, 14.5f + 6, 121 - 12, 121 - 12))) { Debug.Log("BTN minimap tap radarCd=" + radarCd); if (core != null) FireRadar(); Click(); return true; }
            if (In(new Rect(787 - 16, 156 - 16, 32, 32))) { Debug.Log("BTN magnifier radarCd=" + radarCd); if (core != null) FireRadar(); Click(); return true; }
            if (In(new Rect(761 - 22, 39 - 20, 45, 41))) { gearOpen = !gearOpen; Debug.Log("BTN gear gearOpen=" + gearOpen); Click(); return true; }
            if (In(new Rect(821 - 56, 291 - 15, 112, 31))) {
                bool nearCrate2 = crate != null && Vector3.Distance(ents[0].pos, crate.transform.position) < 3.2f;
                Debug.Log("BTN jump/action near=" + nearCrate2); if (!nearCrate2) wantJump = true; Click(); return true;
            }
            if (In(new Rect(663 - 24, 390 - 24, 48, 48))) {
                Debug.Log("BTN bim switch from sel=" + ents[0].sel);
                for (int n = 1; n <= BIM_TYPES.Length; n++) { int k2 = (ents[0].sel + n) % BIM_TYPES.Length; if (k2 == 0 || core == null || core.BimCount("p0", BIM_TYPES[k2]) > 0) { ents[0].sel = k2; break; } }
                Click(); return true;
            }
            if (In(new Rect(731 - 53, 446 - 16, 106, 33))) { gearOpen = !gearOpen; Debug.Log("BTN escape gearOpen=" + gearOpen); Click(); return true; }
            float cy4 = 504, ch4 = 49;
            if (In(new Rect(430 - 35, cy4 - ch4 / 2, 70, ch4))) {
                if (clientMode) { wantCraft = true; Debug.Log("BTN craft (client) sel=" + ents[0].sel); } // the server crafts from the selection; no local recipe list
                else { craftOpen = !craftOpen; bimOpen = false; Debug.Log("BTN craft list open=" + craftOpen + " materials=" + core.ById("p0").materials); }
                Click(); return true;
            }
            if (In(new Rect(525 - 52, cy4 - ch4 / 2, 105, ch4))) { bimOpen = !bimOpen; Debug.Log("BTN bimselect open=" + bimOpen); Click(); return true; }
            if (In(new Rect(585, cy4 - 29, 104, 58))) { if (throwFinger == -1) { throwFinger = fid; aimHoldT = 0; } Debug.Log("BTN throw press sel=" + ents[0].sel); Click(); return true; } // hold-to-aim: press starts aiming, release throws
            return false;
        }
        Vector2 lastTouch, camKnob, camStart; int camFinger = -1, stickFinger = -1;
        bool wantThrow, wantJump, wantDodge, wantCraft; int clientSnaps;
        int throwFinger = -1; float aimHoldT; const float AIM_MAX = 4f, AIM_ORANGE = 2.5f; // hold-to-aim: auto-throw cap and orange warning time (MY tuning)
        bool AimHeld() { return throwFinger != -1 || Input.GetKey(KeyCode.F); }
        readonly HashSet<int> hudFingers = new(); // fingers parked on a HUD button (IMGUI ignores non-primary touches)
        int eventCursor;
        readonly List<string> feed = new();
        string banner = ""; float bannerT;

        // ---- Phase 2 net modes ----
        public static bool SERVER => Environment.CommandLine.Contains("-blast-server");
        string clientUrl, myNetId, pendingJoin;   // clientUrl non-null => this build is a client
        Net.INetServer ws;                         // authoritative transport: local TcpListener, or the relay room in the browser
        Net.RelayServer relayHost;                 // browser host: relay room standing in for the TcpListener
        Net.NetRelay relay;                        // room layer (create / join / slots) on the relay socket
        string roomCode = "", joinCodeInput = "", roomError = ""; // online room UI state
        bool roomHost, netClient, botsOn = true;   // roomHost: this tab runs the match; netClient: this tab only sends input
        const int ROOM_MAX = 4;                    // 4 slots, per the lobby spec
        // ?relay=<host> on the page URL points the build at another relay (a scratch worker),
        // so a test page never has to talk to the live relay.
        static string relayUrlCache;
        public static string RELAY_URL {
            get {
                if (relayUrlCache == null) relayUrlCache = ResolveRelayUrl();
                return relayUrlCache;
            }
        }
        static string ResolveRelayUrl() {
            const string Fallback = "wss://blast-island.ahmed100alkholy.workers.dev/ws";
            string url = Application.absoluteURL;
            if (string.IsNullOrEmpty(url)) return Fallback;
            int q = url.IndexOf("relay=", StringComparison.Ordinal);
            if (q < 0) return Fallback;
            int start = q + 6, end = url.IndexOf('&', start);
            string v = end < 0 ? url.Substring(start) : url.Substring(start, end - start);
            if (string.IsNullOrEmpty(v)) return Fallback;
            if (v.StartsWith("wss://") || v.StartsWith("ws://")) return v.EndsWith("/ws") ? v : v.TrimEnd('/') + "/ws";
            return "wss://" + v + "/ws";
        }
        float joinResendT;
        bool roomCreate, roomSent; // the socket opens after Connect, so create/join waits for it
        float roomRetryT;          // socket-drop reconnect timer on the room screen
        int roomRetries;           // consecutive reconnect attempts
        bool roomRejoin;           // this reconnect should reclaim/join the code we already had
        float roomRejoinT;         // how long we have waited for the relay to give the old code back
        float roomNoticeT;         // how long the "room expired" notice stays on the room screen
        float roomResendT;         // retry timer for taking a seat on the current socket
        float roomWaitT;           // time on a socket that has neither opened nor failed (a hung connect never reports)
        int joinsSeated; string lastSeated = ""; int framesSeen; string lastKind = ""; int msgsSeen; // room debug line (my instrumentation, not game data)
        int tick, clientTick; float tickAcc, inputAcc;
        readonly List<string> netFeed = new();     // server: feed lines not yet broadcast
        readonly Dictionary<string, Entity> views = new();   // client: entity visuals by id
        readonly Dictionary<int, GameObject> bimViews = new(); // client: bomb visuals by id
        Net.SnapMsg lastSnap; int clientSel;
        GUIStyle big, mid, small, btnStyle, titleStyle, tiny;

        // ---- phone-safe layout: fixed design space + letterbox (VERIFIED phone pass) ----
        const float VW = 960f, VH = 540f; // design resolution; every IMGUI coordinate is in this space
        float uiScale = 1f, uiOffX = 0f, uiOffY = 0f;
        Vector2 MouseVP { get { var m = Input.mousePosition; return new Vector2((m.x - uiOffX) / Mathf.Max(.0001f, uiScale), (m.y - uiOffY) / Mathf.Max(.0001f, uiScale)); } }
        Vector3 W2S(Vector3 world) {
            var cam = Camera.main; if (cam == null) return Vector3.zero;
            var p = cam.WorldToScreenPoint(world);
            return new Vector3((p.x - uiOffX) / Mathf.Max(.0001f, uiScale), (p.y - uiOffY) / Mathf.Max(.0001f, uiScale), p.z);
        }
        bool touchDevice = true; // phone-first: hide keyboard hints on touch devices
        const string UI_BUILD_TAG = "phone-ui-v2-2606"; // build content marker (grep the wasm for this)
        void LayoutForScreen() {
            float rw = UnityEngine.Screen.width, rh = UnityEngine.Screen.height;
            uiScale = Mathf.Min(rw / VW, rh / VH);
            if (uiScale <= 0f) uiScale = 1f;
            uiOffX = (rw - VW * uiScale) * .5f;
            uiOffY = (rh - VH * uiScale) * .5f;
            var cam = Camera.main;
            if (cam != null) {
                float w = VW * uiScale / rw, h = VH * uiScale / rh;
                cam.rect = new Rect((1f - w) * .5f, (1f - h) * .5f, w, h); // letterbox/pillarbox: never stretch the scene
            }
        }
        Texture2D white;

        void Start() {
            Debug.Log("UI_BUILD_TAG=" + UI_BUILD_TAG);
            ApplyPerfSettings();
            touchDevice = Input.touchSupported;
            white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply();
            LoadProgress();
            BuildWorld();
            ApplyPalmTexAll();
            BatchWorld();
            Debug.Log("BATCH_DONE renderers=" + FindObjectsOfType<Renderer>().Length);
            BuildHomeRig();
            clientUrl = ParseServerParam();
            if (SERVER) { var srv = new Net.WsServer(); srv.Start(8932); ws = srv; }
        }

        // ---- phone performance block (Ahmed 2026-12-05: smoothness first). Every value is a lever; PERF log line records what was applied.
        // WebGL default was the High quality tier: 2 pixel lights, 2048 soft shadows out to 150 m with cascades, MSAA, anisotropic filtering.
        float fpsAcc, fpsShown; int fpsN; float fpsT;
        void ApplyPerfSettings() {
            QualitySettings.pixelLightCount = 0;            // only the sun is a light that matters; extra pixel lights re-draw every lit object
            QualitySettings.shadowCascades = 1;             // 4 cascades = 4 shadow passes
            QualitySettings.shadowDistance = 26f;           // the playable ring is ~33 m across from the camera; nothing farther needs a shadow
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.antiAliasing = 0;               // MSAA on a phone GPU costs more than it shows at this resolution
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            QualitySettings.softParticles = false;
            QualitySettings.lodBias = .8f;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60;
            foreach (var (nm, vol) in new[] { ("amb_birds", .6f), ("amb_wind", .6f), ("amb_leaves", .6f) }) { // ambient bed, looped, 2D (volumes are MY tuning)
                var c = Clip(nm); if (c == null) continue;
                var g = new GameObject(nm); var src = g.AddComponent<AudioSource>(); src.clip = c; src.loop = true; src.volume = vol; src.spatialBlend = 0; src.Play();
            }
            Debug.Log("PERF applied pixelLights=0 cascades=1 shadowDist=26 shadowRes=Medium msaa=0 aniso=off targetFps=60 dprCap=1.5(index.html)");
        }
        void TickFps() {
            fpsAcc += Time.unscaledDeltaTime; fpsN++; fpsT += Time.unscaledDeltaTime;
            if (fpsT >= .5f) { fpsShown = fpsN / fpsAcc; fpsAcc = 0; fpsN = 0; fpsT = 0; }
        }

        // ---- audio (Ahmed 2026-12-05). Clips are CC0 from OpenGameArt, listed in AUDIO_CREDITS.txt. ----
        readonly Dictionary<string, AudioClip> clips = new();
        AudioSource[] sfxPool; int sfxNext; readonly Dictionary<string, float> stepAcc = new();
        AudioClip Clip(string n) { if (!clips.TryGetValue(n, out var c)) { c = Resources.Load<AudioClip>("Audio/" + n); clips[n] = c; } return c; }
        void Sfx(string n, Vector3 at, float vol = 1f, float pitch = 1f) {
            var c = Clip(n); if (c == null) return;
            if (sfxPool == null) {
                if (FindObjectOfType<AudioListener>() == null && Camera.main != null) Camera.main.gameObject.AddComponent<AudioListener>();
                sfxPool = new AudioSource[14];
                for (int i = 0; i < sfxPool.Length; i++) {
                    var g = new GameObject("Sfx" + i); var a = g.AddComponent<AudioSource>();
                    a.spatialBlend = .75f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 4f; a.maxDistance = 55f; a.playOnAwake = false;
                    sfxPool[i] = a;
                }
            }
            var src = sfxPool[sfxNext++ % sfxPool.Length];
            src.transform.position = at; src.clip = c; src.volume = Mathf.Clamp01(vol); src.pitch = pitch; src.Play();
        }
        void Click() { if (Camera.main != null) Sfx("click", Camera.main.transform.position + Camera.main.transform.forward * 2f, .8f, 1f); }
        void Footsteps(Entity e, Vector3 move, float dt) {
            if (ents.Count == 0 || Vector3.Distance(e.pos, ents[0].pos) > 22f) return;
            stepAcc.TryGetValue(e.id, out float acc);
            if (e.grounded && e.alive && move.sqrMagnitude > .04f) {
                acc += dt * (e.dodgeT > 0 ? 2.2f : 1f);
                if (acc >= .36f) { acc = 0; Sfx("step" + rng.Next(6), e.pos - Vector3.up, e.id == "p0" ? .45f : .3f, .9f + (float)rng.NextDouble() * .2f); }
            } else acc = Mathf.Min(acc, .2f);
            stepAcc[e.id] = acc;
        }

        static string ParseServerParam() {
            try {
                var url = Application.absoluteURL;
                int q = url.IndexOf("server=", StringComparison.Ordinal);
                if (q < 0) return null;
                var v = url.Substring(q + 7);
                int amp = v.IndexOf('&');
                if (amp >= 0) v = v.Substring(0, amp);
                return Uri.UnescapeDataString(v);
            } catch { return null; }
        }

        Material Mat(Color c) { // pure matte diffuse: flat anime shading, no specular wash, identical on every GPU
            var sh = Shader.Find("Legacy Shaders/Diffuse");
            var m = sh != null ? new Material(sh) : new Material(Shader.Find("Hidden/InternalErrorShader"));
            m.color = c;
            return m;
        }

        readonly Dictionary<int, Material> matWCache = new Dictionary<int, Material>();
        Material MatW(Color c) { // world props: one shared instanced material per quantised colour, so trees and bushes batch instead of one draw call each
            int key = (Mathf.RoundToInt(Mathf.Clamp01(c.r) * 12f) << 8) | (Mathf.RoundToInt(Mathf.Clamp01(c.g) * 12f) << 4) | Mathf.RoundToInt(Mathf.Clamp01(c.b) * 12f);
            Material m; if (matWCache.TryGetValue(key, out m) && m != null) return m;
            m = Mat(c); m.enableInstancing = true; matWCache[key] = m; return m;
        }

        // Procedural surface textures so big props stop reading as flat boxes (no assets, tiny, mipmapped)
        Texture2D texConcrete, texWood;
        static float Hash2(int x, int y, int sd) { unchecked { int h = x * 374761393 + y * 668265263 + sd * 2147483647; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        static float VNoise(float x, float y, int sd) { int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash2(xi, yi, sd), Hash2(xi + 1, yi, sd), fx), Mathf.Lerp(Hash2(xi, yi + 1, sd), Hash2(xi + 1, yi + 1, sd), fx), fy); }
        Texture2D MakeConcreteTex() {
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGB24, true); var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
                float v = .62f + (VNoise(x / 6f, y / 6f, 1) - .5f) * .22f + (VNoise(x / 20f, y / 20f, 2) - .5f) * .26f + (Hash2(x, y, 3) - .5f) * .06f;
                if (y % 43 < 2) v -= .12f;                              // block seams
                if (VNoise(x / 9f, y / 40f, 4) > .78f) v -= .1f;         // rain streaks
                float moss = Mathf.Clamp01((.28f - y / (float)N) * 3f) * VNoise(x / 5f, y / 5f, 5); // green growth at the base
                var c = new Color(v, v * .98f, v * .93f); c = Color.Lerp(c, new Color(.28f, .4f, .2f), moss * .75f);
                px[y * N + x] = c;
            }
            t.SetPixels(px); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear; t.Apply(true); return t;
        }
        Texture2D MakeWoodTex() {
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGB24, true); var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
                int plank = y / 21; float pv = .8f + Hash2(plank, 7, 8) * .3f;                  // each plank slightly different
                float grain = VNoise(x / 28f, y / 1.6f + plank * 9f, 9) * .35f + VNoise(x / 6f, y / .8f, 10) * .1f;
                float v = pv * (.62f + grain * .5f);
                if (y % 21 == 0) v *= .45f;                                                       // plank gaps
                bool frame = x < 10 || x >= N - 10 || y < 10 || y >= N - 10; if (frame) v *= .72f; // dark frame
                if (Mathf.Abs(x - y) < 5 || Mathf.Abs(x - (N - 1 - y)) < 0) v *= .8f;            // brace
                var c = new Color(v * 1.0f, v * .73f, v * .42f);
                if (frame && ((x % 118 < 4 || x % 118 > 113) && (y % 118 < 4 || y % 118 > 113))) c = new Color(.18f, .18f, .2f); // corner nails
                px[y * N + x] = c;
            }
            t.SetPixels(px); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear; t.anisoLevel = 0; t.Apply(true); return t;
        }
        Texture2D MakeBarkTex() { // fallen log: long ridged bark, dark cracks, moss patches, a few knots (v runs along the log)
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGB24, true); var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
                float u = x / (float)N * 6.2832f; float cx = Mathf.Cos(u) * 9f, cz = Mathf.Sin(u) * 9f; // periodic around the trunk so there is no seam
                float ridge = VNoise(cx + cz * .7f + 20f, y / 26f, 21) * .55f + VNoise(cx * 2.1f + 50f, cz * 2.1f + y / 9f, 22) * .25f;
                float v = .30f + ridge * .55f;
                if (VNoise(cx * 1.4f + 80f, cz * 1.4f + y / 22f, 23) > .70f) v *= .38f;           // deep cracks
                float kn = VNoise(cx * .5f + 30f, y / 18f + cz * .5f, 24); if (kn > .86f) v *= .55f; // knots
                var c = new Color(v * 1.0f, v * .72f, v * .46f);
                float moss = Mathf.Clamp01((VNoise(cx * .6f + 90f, y / 16f + cz * .6f, 25) - .62f) * 5f);
                c = Color.Lerp(c, new Color(.22f, .36f, .14f), moss * .7f);
                px[y * N + x] = c;
            }
            t.SetPixels(px); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear; t.Apply(true); return t;
        }
        Texture2D MakeSupplyTex() { // painted steel supply crate: yellow, scuffed edges, hazard band, rivets, stencil box, rust
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGB24, true); var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
                float n = VNoise(x / 9f, y / 9f, 31) * .14f + Hash2(x, y, 32) * .05f + VNoise(x / 40f, y / 2.5f, 33) * .06f;
                var c = new Color(.92f - n, .72f - n, .12f - n * .3f);
                int ed = Mathf.Min(Mathf.Min(x, y), Mathf.Min(N - 1 - x, N - 1 - y));
                if (ed < 8) { c *= .62f; if (ed < 2) c *= .6f; }                              // raised frame
                if (y > 50 && y < 76 && ed >= 8) c = (((x + y) / 9) % 2 == 0) ? new Color(.08f, .08f, .08f) : new Color(.95f, .78f, .16f); // hazard band
                if (y > 22 && y < 42 && x > 36 && x < 92 && (y < 25 || y > 38 || x < 39 || x > 89)) c = new Color(.9f, .9f, .85f); // white stencil box
                bool rivet = (x % 116 < 6 && y % 116 < 6 && ed < 10) || (ed >= 8 && ed < 12 && ((x % 24 < 3) && (y < 14 || y > N - 14)));
                if (rivet) c = new Color(.25f, .22f, .15f);
                float rust = Mathf.Clamp01((VNoise(x / 7f, y / 7f, 34) - .6f) * 4f) * Mathf.Clamp01((14 - ed) / 14f); // rust creeps in from the edges
                c = Color.Lerp(c, new Color(.5f, .25f, .1f), rust * .8f);
                px[y * N + x] = c;
            }
            t.SetPixels(px); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear; t.Apply(true); return t;
        }
        Texture2D MakeTowerTex() { // chip tower shaft: gold panels with seams, vertical channels and lit rune slots
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGB24, true); var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
                int px0 = x / 32, py0 = y / 32; float pv = .88f + Hash2(px0, py0, 41) * .22f;
                float n = VNoise(x / 5f, y / 14f, 42) * .12f + Hash2(x, y, 43) * .04f;
                var c = new Color((1f - n) * pv, (.78f - n) * pv, (.30f - n * .5f) * pv);
                if (y % 32 < 2) c *= .5f;                                                        // panel seams
                if (x % 32 < 2) c *= .62f;
                if (x % 32 > 11 && x % 32 < 20 && y % 32 > 8 && y % 32 < 24) { var g = new Color(.55f, 1f, .85f); c = Color.Lerp(c * .5f, g, (x % 32 > 13 && x % 32 < 18 && y % 32 > 11 && y % 32 < 21) ? .95f : .25f); } // rune slot, lit
                px[y * N + x] = c;
            }
            t.SetPixels(px); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear; t.Apply(true); return t;
        }
        Material barkMat, supplyMat, towerMat, towerBaseMat;
        Material BarkMat() { if (barkMat == null) { barkMat = Mat(Color.white); barkMat.mainTexture = MakeBarkTex(); barkMat.enableInstancing = true; } return barkMat; }
        Material SupplyMat() { if (supplyMat == null) { supplyMat = Mat(Color.white); supplyMat.mainTexture = MakeSupplyTex(); } return supplyMat; }
        Material TowerMat() { if (towerMat == null) { towerMat = Mat(Color.white); towerMat.mainTexture = MakeTowerTex(); towerMat.mainTextureScale = new Vector2(2f, 3f); } return towerMat; }
        Material TowerBaseMat() { if (towerBaseMat == null) { towerBaseMat = Mat(Color.white); towerBaseMat.mainTexture = ConcreteMat().mainTexture; towerBaseMat.mainTextureScale = new Vector2(4f, 1f); } return towerBaseMat; }
        Material concreteMat, woodMat;
        Material ConcreteMat() { if (concreteMat == null) { if (texConcrete == null) texConcrete = MakeConcreteTex(); concreteMat = Mat(Color.white); concreteMat.mainTexture = texConcrete; concreteMat.enableInstancing = true; } return concreteMat; }
        Material WoodMat() { if (woodMat == null) { if (texWood == null) texWood = MakeWoodTex(); woodMat = Mat(Color.white); woodMat.mainTexture = texWood; woodMat.enableInstancing = true; } return woodMat; }

        Material MatT(Color c) { // translucent matte for smoke / trail puffs (alpha fades over the particle's life)
            var sh = Shader.Find("Legacy Shaders/Transparent/Diffuse");
            var m = sh != null ? new Material(sh) : Mat(c);
            m.color = c;
            return m;
        }

        // A partial world must never pass as a finished one: every build ends with a sentinel line, and a failure during
        // the world build logs what died instead of silently truncating everything placed after it (2026-12-05: a null
        // reference in the beach ring killed BuildWorld and the whole tree scatter never ran, which a frame alone hid).
        void BuildWorld() {
            try {
                BuildWorldInner();
                int palms = 0, trees = 0;
                foreach (var mf in FindObjectsOfType<MeshFilter>()) {
                    if (mf.name.Contains("PalmTree")) palms++;
                    else if (mf.name.Contains("Tree") || mf.name.Contains("Pine")) trees++;
                }
                Debug.Log("BUILD_WORLD_COMPLETE palms=" + palms + " trees=" + trees + " renderers=" + FindObjectsOfType<Renderer>().Length);
                {   // renderers, distinct materials, and a draw-call estimate (one per distinct material+mesh pair)
                    var mats = new System.Collections.Generic.HashSet<Material>();
                    var pairs = new System.Collections.Generic.HashSet<string>();
                    var rends = FindObjectsOfType<Renderer>();
                    worldRenderers = rends.Length;
                    foreach (var r in rends) {
                        var m = r.sharedMaterial; if (m != null) mats.Add(m);
                        var mf = r.GetComponent<MeshFilter>();
                        pairs.Add((m != null ? m.GetInstanceID() : 0) + ":" + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.GetInstanceID() : 0));
                    }
                    worldMats = mats.Count; worldDrawEst = pairs.Count;
                    Debug.Log("WORLD_COST renderers=" + worldRenderers + " materials=" + worldMats + " drawEstimate=" + worldDrawEst);
                }
                AuditColliders();
            } catch (System.Exception e) {
                Debug.Log("BUILD_WORLD_FAILED " + e.GetType().Name + " " + e.Message);
                throw;
            }
        }

        void BuildWorldInner() {
            // Frame evidence (2026-12-05, coast capture): the old sage fog colour made a dirty green band where sea meets sky. Fog now matches the pale sky at the horizon so water fades into sky instead of into a green stripe.
            RenderSettings.fog = true; RenderSettings.fogColor = new Color(.62f, .74f, .82f);
            RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 30; RenderSettings.fogEndDistance = 115;
            var skyBase = Resources.Load<Material>("MatSky");
            if (skyBase != null) { // hazy tropical gradient: warm pale band at the horizon into deeper blue overhead
                var skyM = new Material(skyBase);
                skyM.SetColor("_Horizon", new Color(.62f, .74f, .82f)); skyM.SetColor("_Zenith", new Color(.30f, .52f, .84f)); skyM.SetColor("_Below", new Color(.62f, .74f, .82f)); skyM.SetFloat("_Power", .5f); // horizon band was sage and read as a dirty stripe over the sea (frame 2026-12-05)
                RenderSettings.skybox = skyM;
            } else RenderSettings.skybox = null;
            var sky = Camera.main;
            if (sky != null) { sky.clearFlags = skyBase != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; sky.backgroundColor = new Color(.60f, .74f, .74f); } // sky from #269BD1, lightened toward the horizon

            // Forest look selection via ?forest=dense|mega|autumn (default = classic Quaternius).
            // Ahmed 2026-12-02: Poly Haven realistic scans REJECTED; trying nicer stylized sets.
            string forest = ForestSet();
            NATURE_REAL = forest == "real";
            if (NATURE_REAL) {
                treeModels = LoadModelsReal(REAL_TREE_NAMES);
                rockModels = LoadModelsReal(REAL_ROCK_NAMES);
                bushModels = LoadModelsReal(REAL_BUSH_NAMES);
                grassModels = LoadModelsReal(REAL_GRASS_NAMES);
                if (treeModels.Length == 0) NATURE_REAL = false;
            }
            NATURE_MEGA = !NATURE_REAL && (forest == "mega" || forest == "autumn");
            if (NATURE_MEGA) {
                treeModels = LoadModelsMega(MEGA_TREE_NAMES); if (treeModels.Length == 0) { treeModels = LoadModels(TREE_NAMES); NATURE_MEGA = false; }
                rockModels = LoadModelsMega(MEGA_ROCK_NAMES); if (rockModels.Length == 0) rockModels = LoadModels(ROCK_NAMES);
                bushModels = LoadModelsMega(MEGA_BUSH_NAMES); if (bushModels.Length == 0) bushModels = LoadModels(BUSH_NAMES);
                grassModels = LoadModelsMega(MEGA_GRASS_NAMES); if (grassModels.Length == 0) grassModels = LoadModels(GRASS_NAMES);
            } else {
                treeModels = LoadModels(TREE_NAMES);
                rockModels = LoadModels(ROCK_NAMES);
                bushModels = LoadModels(BUSH_NAMES);
                grassModels = LoadModels(GRASS_NAMES);
            }

            for (int i = 0; i < 16; i++) { // soft white clouds drifting high over the island
                var cl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                float ca = Rng() * Mathf.PI * 2f, cd = 40f + Rng() * 70f;
                cl.transform.position = new Vector3(Mathf.Cos(ca) * cd, 55f + Rng() * 25f, Mathf.Sin(ca) * cd);
                cl.transform.localScale = new Vector3(18f + Rng() * 22f, 3f + Rng() * 2f, 10f + Rng() * 10f);
                cl.GetComponent<Renderer>().material = MatW(new Color(.96f, .98f, 1f));
                cl.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Destroy(cl.GetComponent<Collider>());
            }
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(50, -35, 0); // sun from upper right
            sun.intensity = NATURE_REAL ? 1.25f : .8f; sun.color = new Color(1f, .96f, .86f); // cool diffuse light under cloud cover
            sun.shadows = LightShadows.Soft; sun.shadowStrength = NATURE_REAL ? .32f : .55f;
            RenderSettings.ambientLight = new Color(.56f, .60f, .52f); // overcast daylight - keeps shaded faces readable
            if (forest == "autumn") {
                RenderSettings.fogColor = new Color(.74f, .6f, .5f); // warm dusk haze
                if (Camera.main != null) Camera.main.backgroundColor = RenderSettings.fogColor;
                sun.color = new Color(1f, .82f, .62f);
                RenderSettings.ambientLight = new Color(.5f, .42f, .38f);
            }

            // Island terrain (Ahmed 2026-12-02, original-game look): ocean ring, sand beach, grass interior.
            var ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ocean.name = "Ocean"; ocean.transform.localScale = new Vector3(60f, 1, 60f); ocean.transform.position = new Vector3(0, -.18f, 0);
            { var seaBase = Resources.Load<Material>("MatSea"); // animated sea that hazes into the sky at the horizon
              var seaM = seaBase != null ? new Material(seaBase) : MatW(new Color(.06f, .3f, .4f));
              // the sea carried its own sage haze colour, which is what painted the dirty stripe across the horizon (frame 2026-12-05); match it to the sky haze and push it out
              if (seaM.HasProperty("_Haze")) seaM.SetColor("_Haze", new Color(.62f, .74f, .82f));
              if (seaM.HasProperty("_HazeStart")) seaM.SetFloat("_HazeStart", 30f);
              if (seaM.HasProperty("_HazeEnd")) seaM.SetFloat("_HazeEnd", 150f);
              if (Application.absoluteURL != null && Application.absoluteURL.Contains("sea=plain")) { // test hook: is the sea shader the cost?
                  var su = Shader.Find("Unlit/Color");
                  if (su != null) { seaM = new Material(su); seaM.color = new Color(.06f, .3f, .45f); Debug.Log("SEA plain unlit material"); }
              }
              ocean.GetComponent<Renderer>().material = seaM; }
            Destroy(ocean.GetComponent<Collider>());

            BuildTerrain(forest);

            // forest floor texture: moss, bare dirt and dry-leaf patches
            for (int i = 0; i < 190; i++) {
                var patch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                float pr = 1.2f + Rng() * 3.2f;
                float px = (Rng() - .5f) * ARENA, pz = (Rng() - .5f) * ARENA;
                if (Mathf.Abs(GroundH(px + .6f, pz) - GroundH(px, pz)) + Mathf.Abs(GroundH(px, pz + .6f) - GroundH(px, pz)) > .18f) { i--; continue; } // no floating patches on slopes
                patch.transform.position = new Vector3(px, GroundH(px, pz) + .015f + i * .0004f, pz);
                patch.transform.localScale = new Vector3(pr, .012f, pr);
                float t = Rng();
                Color pc = t < .45f ? new Color(.24f + Rng() * .04f, .31f + Rng() * .04f, .17f)   // moss
                       : t < .75f ? new Color(.33f + Rng() * .04f, .29f + Rng() * .04f, .18f)  // dirt
                       : new Color(.38f + Rng() * .04f, .34f + Rng() * .04f, .19f);             // dry leaves
                Destroy(patch); // Ahmed 2026-12-04: flat decals read as sand blotches; floor variation now lives in the ground texture (rng calls kept so the tree layout is unchanged)
            }

            // palms along the coastal belt (Ahmed: palms only with a downscaled texture; the trunk png was 21 MB and is now 512 px)
            if (palmModels == null) {
                var pl = new List<GameObject>();
                foreach (var pn in new[] { "PalmTree_1", "PalmTree_2" }) { var pm = Resources.Load<GameObject>("Models/NatureMega/" + pn); if (pm != null) pl.Add(pm); }
                palmModels = pl.ToArray();
            }
            for (int i = 0; i < 18 && palmModels.Length > 0; i++) {
                float pa = i / 18f * Mathf.PI * 2f + (Rng() - .5f) * .22f;
                float pr = 34.5f + Rng() * 2.5f;
                float px = Mathf.Cos(pa) * pr, pz = Mathf.Sin(pa) * pr;
                if (Mathf.Sqrt(px * px + (pz - 32.5f) * (pz - 32.5f)) < 5f) continue; // keep the coast test spawn clear
                placeXZ = 1f; var pRoot = PlaceModel(palmModels, px, pz, 6f + Rng() * 1.8f);
                if (pRoot != null) { // palm textures are applied in one sweep after the world is built (ApplyPalmTexAll)
                }
            }
            // trees (trunk + layered canopy), rocks, bushes, a few supply crates as cover.
            if (ShowcaseTree()) { Tree(0f, 0f, 1.4f); return; } // single-tree inspection: one tree, nothing else
            treePts.Clear(); bool denseForest = forest != "classic"; // classic keeps the original sparse layout; candidates go dense
            int nTrees = denseForest ? 24 : 10, nRocks = denseForest ? 70 : 20, nBush = denseForest ? 55 : 10, nGrass = denseForest ? 120 : 26; // Ahmed 2026-12-05: far fewer trees, far more rocks on the flat floor // Ahmed 2026-12-03: denser, richer jungle like the original
            for (int i = 0; i < nTrees; i++) {
                float x = (Rng() - .5f) * (ARENA - 10), z = (Rng() - .5f) * (ARENA - 10);
                float r = Mathf.Sqrt(x * x + z * z);
                if (r < 3.5f || r > 33.0f || NearSpawn(x, z, NATURE_REAL ? 5.5f : 4.5f)) { i--; continue; } // keep center + the spawn ring itself clear; jungle now grows right up to it (original look)
                Tree(x, z, .45f + Rng() * .95f); // wider range = tall palms and broadleaf at several heights
            }
            if (denseForest) for (int i = 0; i < 9; i++) { // guaranteed jungle belt: dense trees across the playable ring so no camera angle is a bare field
                float a = Rng() * Mathf.PI * 2f, rr2 = 8.5f + Rng() * 15.5f;
                float bx2 = Mathf.Cos(a) * rr2, bz2 = Mathf.Sin(a) * rr2;
                if (NearSpawn(bx2, bz2, NATURE_REAL ? 5.5f : 0f)) continue;
                Tree(bx2, bz2, .5f + Rng() * .95f);
            }
            if (denseForest) for (int i = 0; i < 13; i++) { // coastal jungle: trees out to the shoreline so looking seaward is not a bare slope
                float ca = Rng() * Mathf.PI * 2f, crr = 29.5f + Rng() * 3.5f;
                float cx3 = Mathf.Cos(ca) * crr, cz3 = Mathf.Sin(ca) * crr;
                if (NearSpawn(cx3, cz3, NATURE_REAL ? 5.5f : 0f)) continue;
                Tree(cx3, cz3, .5f + Rng() * .95f);
            }
            Debug.Log("ROCKSET models=" + (rockModels == null ? 0 : rockModels.Length) + " n=" + nRocks); // a missing model set is why rocks can be counted but never seen
            for (int i = 0; i < nRocks; i++) {
                float x = (Rng() - .5f) * (ARENA - 10), z = (Rng() - .5f) * (ARENA - 10);
                float r = Mathf.Sqrt(x * x + z * z);
                if (r < 4f || r > 31f) { i--; continue; } // flat floor: rocks are the cover now, spread wider and denser (Ahmed 2026-12-05)
                Rock(x, z, i < 6); // first six are big landmark boulders, the rest are waist-high cover
            }
            Debug.Log("ROCK_COUNT placed=" + rockLogN + " of=" + nRocks);
            if (denseForest) for (int g = 0; g < 4; g++) { // groves: clustered tall trees with bush undergrowth, spread across the island
                float ga = Rng() * Mathf.PI * 2f, gd = 8f + Rng() * 10f, gcx = Mathf.Cos(ga) * gd, gcz = Mathf.Sin(ga) * gd;
                for (int k = 0; k < 3; k++) {
                    float tx = gcx + (Rng() - .5f) * 9f, tz = gcz + (Rng() - .5f) * 9f, tr = Mathf.Sqrt(tx * tx + tz * tz);
                    if (tr < 6 || tr > 21.5f) continue; // groves stay inside the spawn ring so the camera never ends up inside a canopy
                    Tree(tx, tz, .9f + Rng() * 1.7f);
                    float ux = tx + (Rng() - .5f) * 3f, uz = tz + (Rng() - .5f) * 3f;
                    if (PlaceModel(bushModels, ux, uz, .8f + Rng() * .5f) == null) continue;
                }
            }
            for (int i = 0; i < 4; i++) { // rock massif ring behind the coast ridge (reference scene backdrop)
                float ang = (i + .2f + Rng() * .6f) / 4f * Mathf.PI * 2f, rr = 34.5f + Rng() * 1.5f;
                PlaceModel(rockModels, Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr, 3.5f + Rng() * 1.5f);
            }
            for (int i = 0; i < nBush; i++) { // bushes (no collision)
                float bx = (Rng() - .5f) * (ARENA - 6), bz = (Rng() - .5f) * (ARENA - 6);
                if (NearSpawn(bx, bz, NATURE_REAL ? 3.2f : 0f)) { i--; continue; }
                { float br = Mathf.Sqrt(bx * bx + bz * bz); if (br > 30f) { bx *= 30f / br; bz *= 30f / br; } }
                if (PlaceModel(bushModels, bx, bz, .7f + Rng() * .4f) != null) continue;
                var bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bush.transform.position = new Vector3(bx, GroundH(bx, bz) + .3f, bz);
                bush.transform.localScale = new Vector3(1 + Rng(), .55f + Rng() * .3f, 1 + Rng());
                bush.GetComponent<Renderer>().material = MatW(new Color(.1f + Rng() * .06f, .26f + Rng() * .08f, .1f));
                Destroy(bush.GetComponent<Collider>());
            }
            if (denseForest) for (int k = 0; k < 8; k++) { // undergrowth thickets around every spawn point: ferns, bushes, tall grass, so spawn is never open ground
                float sa = k / 8f * Mathf.PI * 2f, scx = Mathf.Cos(sa) * 26f, scz = Mathf.Sin(sa) * 26f;
                for (int j = 0; j < 16; j++) {
                    float ja = Rng() * Mathf.PI * 2f, jr = 5f + Rng() * 6f;
                    float jx = scx + Mathf.Cos(ja) * jr, jz = scz + Mathf.Sin(ja) * jr;
                    float jd = Mathf.Sqrt(jx * jx + jz * jz); if (jd > 31f) continue;
                    var thk = PlaceModel(bushModels, jx, jz, (j % 2 == 0 ? 0.8f : 0.6f) + Rng() * .3f); if (k == 0 && j < 3) { Debug.Log("THICKET bushModels=" + (bushModels == null ? -1 : bushModels.Length) + " placed=" + (thk == null ? "null" : thk.name + " size=" + WorldBounds(thk).size.ToString("F2") + " pos=" + thk.transform.position.ToString("F1") + " rend=" + thk.GetComponentsInChildren<Renderer>().Length)); }
                }
            }
            for (int i = 0; i < 4; i++) { // fallen logs, low cover
                float x = (Rng() - .5f) * (ARENA - 12), z = (Rng() - .5f) * (ARENA - 12);
                float r = Mathf.Sqrt(x * x + z * z);
                if (r < 7 || Mathf.Abs(r - 26) < 4.5f) { i--; continue; }
                var log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                float len = 4f + Rng() * 3f;
                log.transform.position = new Vector3(x, GroundH(x, z) + .5f, z);
                log.transform.localScale = new Vector3(1.0f, len / 2f, 1.0f);
                log.transform.rotation = Quaternion.Euler(90, 0, Rng() * 180f);
                log.GetComponent<Renderer>().sharedMaterial = BarkMat();
                log.transform.localScale = new Vector3(.9f + Rng() * .3f, len / 2f, .9f + Rng() * .3f); // slightly oval, never a perfect pipe
                Destroy(log.GetComponent<Collider>());
                for (int bk = 0; bk < 2; bk++) { // broken branch stubs and a flared root end so the silhouette is not a plain cylinder
                    var st = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(st.GetComponent<Collider>());
                    st.transform.SetParent(log.transform, false);
                    st.transform.localPosition = new Vector3(.45f, (bk == 0 ? -.2f : .25f) + Rng() * .1f, 0);
                    st.transform.localRotation = Quaternion.Euler(0, 0, -75f + Rng() * 20f);
                    st.transform.localScale = new Vector3(.22f, .22f + Rng() * .1f, .22f);
                    st.GetComponent<Renderer>().sharedMaterial = BarkMat();
                }
                var flare = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(flare.GetComponent<Collider>());
                flare.transform.SetParent(log.transform, false); flare.transform.localPosition = new Vector3(0, -.92f, 0); flare.transform.localScale = new Vector3(1.3f, .09f, 1.3f);
                flare.GetComponent<Renderer>().sharedMaterial = BarkMat();
                obstacles.Add(new Bounds(new Vector3(x, .5f, z), new Vector3(len, 1.1f, len)));
            }
            for (int i = 0; i < nGrass; i++) { // grass + flower tufts (no collision)
                float gx = (Rng() - .5f) * (ARENA - 6), gz = (Rng() - .5f) * (ARENA - 6);
                if (NearSpawn(gx, gz, NATURE_REAL ? 2.6f : 0f)) { i--; continue; }
                { float gr = Mathf.Sqrt(gx * gx + gz * gz); if (gr > 30f) { gx *= 30f / gr; gz *= 30f / gr; } }
                if (PlaceModel(grassModels, gx, gz, .4f + Rng() * .35f) != null) continue;
                var fern = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fern.transform.position = new Vector3(gx, .16f, gz);
                fern.transform.localScale = new Vector3(.7f + Rng() * .6f, .28f + Rng() * .14f, .7f + Rng() * .6f);
                fern.GetComponent<Renderer>().material = MatW(new Color(.14f + Rng() * .1f, .34f + Rng() * .12f, .1f));
                Destroy(fern.GetComponent<Collider>());
            }
            for (int i = 0; i < 4; i++) { // wooden crates, climbable cover
                float s = 2.5f + Rng() * 1.5f; // original-game scale: crates clearly bigger than the character
                float x = (Rng() - .5f) * (ARENA - 14), z = (Rng() - .5f) * (ARENA - 14);
                float r = Mathf.Sqrt(x * x + z * z);
                if (r < 7 || Mathf.Abs(r - 26) < 4.5f) { i--; continue; }
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.transform.position = new Vector3(x, GroundH(x, z) + s / 2, z);
                b.transform.localScale = new Vector3(s, s, s);
                b.GetComponent<Renderer>().sharedMaterial = WoodMat();
                Destroy(b.GetComponent<Collider>());
                obstacles.Add(new Bounds(new Vector3(x, s / 2, z), new Vector3(s + 1, s, s + 1)));
            }

            // Contact shadows: soft dark ellipses under every tree and rock, merged into ONE mesh so the whole island
            // costs a single draw call. Real-time shadow casting from the canopy was the biggest frame cost, so ground
            // contact is faked instead: it is what stops props from looking pasted onto the grass.
            if (Application.absoluteURL == null || !Application.absoluteURL.Contains("shadows=0")) {
                var sv = new System.Collections.Generic.List<Vector3>();
                var st2 = new System.Collections.Generic.List<int>();
                var sc = new System.Collections.Generic.List<Color>();
                foreach (var np in natureProps) {
                    if (np.go == null) continue;
                    var b = WorldBounds(np.go);
                    float rx = Mathf.Clamp(b.size.x * .62f, .9f, 7f), rz = Mathf.Clamp(b.size.z * .62f, .9f, 7f);
                    Vector3 c0 = new Vector3(b.center.x, GroundH(b.center.x, b.center.z) + .12f, b.center.z);
                    float a = np.kind == "tree" ? .30f : .24f;
                    int start = sv.Count; const int SEG = 12;
                    sv.Add(c0); sc.Add(new Color(0, 0, 0, a));
                    for (int i = 0; i <= SEG; i++) {
                        float ang = i / (float)SEG * Mathf.PI * 2f;
                        var pp = c0 + new Vector3(Mathf.Cos(ang) * rx, 0, Mathf.Sin(ang) * rz);
                        sv.Add(pp); sc.Add(new Color(0, 0, 0, 0));
                    }
                    for (int i = 1; i <= SEG; i++) { st2.Add(start); st2.Add(start + i); st2.Add(start + i + 1); }
                }
                if (sv.Count > 0) {
                    var mesh = new Mesh { name = "ContactShadows" };
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetVertices(sv); mesh.SetTriangles(st2, 0); mesh.SetColors(sc); mesh.RecalculateBounds();
                    var sg = new GameObject("ContactShadows");
                    sg.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var smr = sg.AddComponent<MeshRenderer>();
                    // Own shader from Resources: unlit, vertex-colour alpha, ZWrite off, depth-offset so it never
                    // z-fights the terrain. Shader.Find alone came back usable but the effect never appeared on
                    // screen (2026-12-06: +1 renderer, +1 material, +1 draw, zero pixels changed), so the shader
                    // now ships in Resources and the depth handling is explicit.
                    var shd = Resources.Load<Shader>("ContactShadow");
                    if (shd == null) shd = Shader.Find("BlastIsland/ContactShadow");
                    if (shd == null) shd = Shader.Find("Sprites/Default");
                    smr.sharedMaterial = shd != null ? new Material(shd) : MatW(new Color(0, 0, 0, .3f));
                    smr.sharedMaterial.renderQueue = 4000; // DIAG
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; smr.receiveShadows = false;
                    Debug.Log("CONTACT_SHADOW verts=" + sv.Count + " tris=" + (st2.Count / 3) + " shader=" + (shd == null ? "NULL" : shd.name) + " mat=" + (smr.sharedMaterial == null ? "NULL" : smr.sharedMaterial.shader.name) + " bounds=" + mesh.bounds.center.ToString("F1") + " " + mesh.bounds.size.ToString("F1"));
                }
            }

            // Concrete ruins clusters (footage: the island has ruined buildings among the jungle)
            RuinsCluster(15, -14, 20);
            RuinsCluster(-16, 10, -35);
            RuinsCluster(8, 20, 70);

            // Chip tower: golden glowing lattice obelisk with orbiting rings (footage f054; replaces the plain blue cylinder)
            var tower = new GameObject("ChipTower");
            GameObject TPart(PrimitiveType prim, Vector3 lp, Vector3 ls, Color c, float yaw = 0) {
                var g = GameObject.CreatePrimitive(prim);
                g.transform.SetParent(tower.transform, false);
                g.transform.localPosition = lp; g.transform.localScale = ls;
                g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                g.GetComponent<Renderer>().material = MatW(c);
                Destroy(g.GetComponent<Collider>());
                return g;
            }
            Color gold1 = new Color(1f, .8f, .28f), gold2 = new Color(.85f, .62f, .18f);
            TPart(PrimitiveType.Cylinder, new Vector3(0, 3.2f, 0), new Vector3(2.4f, 3.2f, 2.4f), gold1).GetComponent<Renderer>().sharedMaterial = TowerMat();            // main shaft (panelled gold)
            TPart(PrimitiveType.Cylinder, new Vector3(0, .4f, 0), new Vector3(4.4f, .4f, 4.4f), gold2).GetComponent<Renderer>().sharedMaterial = TowerBaseMat();      // stone plinth
            TPart(PrimitiveType.Cylinder, new Vector3(0, .95f, 0), new Vector3(3.2f, .2f, 3.2f), gold2).GetComponent<Renderer>().sharedMaterial = TowerBaseMat();      // second step
            TPart(PrimitiveType.Cube, new Vector3(0, 7.6f, 0), new Vector3(1.7f, 1.7f, 1.7f), gold1, 45f);           // top diamond
            TPart(PrimitiveType.Cylinder, new Vector3(0, 6.6f, 0), new Vector3(1.1f, .5f, 1.1f), gold1);             // neck
            for (int k = 0; k < 4; k++) { // lattice struts around the shaft
                float a = k * Mathf.PI / 2 + Mathf.PI / 4;
                TPart(PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 1.5f, 3.2f, Mathf.Sin(a) * 1.5f), new Vector3(.22f, 6.2f, .22f), gold2);
            }
            // Main 2026-12-05: the shaft read as a flat gold cylinder at phone distance. Ribs, a hazard band, a ladder
            // and a lit crown give it relief you can read from the play area (MY tuning: proportions).
            var ribDark = new Color(.42f, .3f, .09f);
            for (int k = 0; k < 8; k++) {
                float a = k * Mathf.PI / 4f;
                TPart(PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 1.2f, 3.2f, Mathf.Sin(a) * 1.2f), new Vector3(.13f, 6.0f, .13f), gold2);
            }
            TPart(PrimitiveType.Cylinder, new Vector3(0, 5.5f, 0), new Vector3(2.62f, .12f, 2.62f), ribDark);   // hazard band
            TPart(PrimitiveType.Cylinder, new Vector3(0, 1.15f, 0), new Vector3(2.62f, .1f, 2.62f), ribDark);    // foot band
            for (int k = 0; k < 9; k++)                                                                          // ladder rungs up one face
                TPart(PrimitiveType.Cube, new Vector3(-1.27f, .7f + k * .62f, 0f), new Vector3(.07f, .06f, .52f), ribDark);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)                              // plinth corner bolts
                TPart(PrimitiveType.Cube, new Vector3(sx * 1.9f, .62f, sz * 1.9f), new Vector3(.34f, .34f, .34f), ribDark);
            TPart(PrimitiveType.Sphere, new Vector3(0, 8.85f, 0), Vector3.one * .72f, new Color(1f, .96f, .7f)); // lit crown
            TPart(PrimitiveType.Cylinder, new Vector3(0, 8.35f, 0), new Vector3(.5f, .22f, .5f), gold2);
            // Main 2026-12-05 (MY tuning): the two wide rings read as pagoda eaves at phone distance. They are now
            // narrow collars that hug the shaft, and each face gets a recessed panel with a proud lip so the shaft
            // has depth instead of one flat lit surface.
            var panelDark = new Color(.30f, .21f, .05f);
            var lipGold = new Color(1f, .90f, .52f);
            for (int k = 0; k < 4; k++) {
                float yaw = k * 90f, sy = Mathf.Sin(yaw * Mathf.Deg2Rad), cy = Mathf.Cos(yaw * Mathf.Deg2Rad);
                Vector3 P(float r, float y, float off) => new Vector3(sy * r + cy * off, y, cy * r - sy * off);
                TPart(PrimitiveType.Cube, P(1.215f, 3.2f, 0f), new Vector3(.78f, 4.2f, .04f), panelDark, yaw);      // recessed inset
                TPart(PrimitiveType.Cube, P(1.258f, 5.42f, 0f), new Vector3(.92f, .13f, .10f), lipGold, yaw);       // top lip
                TPart(PrimitiveType.Cube, P(1.258f, .98f, 0f), new Vector3(.92f, .13f, .10f), lipGold, yaw);        // bottom lip
                TPart(PrimitiveType.Cube, P(1.258f, 3.2f, -.44f), new Vector3(.11f, 4.2f, .10f), lipGold, yaw);     // side lips
                TPart(PrimitiveType.Cube, P(1.258f, 3.2f, .44f), new Vector3(.11f, 4.2f, .10f), lipGold, yaw);
                TPart(PrimitiveType.Cube, P(1.31f, 3.2f, 0f), new Vector3(.46f, .46f, .06f), gold1, yaw);           // rune slot boss
            }
            for (int k = 0; k < 2; k++) { // narrow collars hugging the shaft (were wide discs)
                var ring = TPart(PrimitiveType.Cylinder, new Vector3(0, 4.35f + k * 1.7f, 0), new Vector3(2.78f - k * .1f, .12f, 2.78f - k * .1f), lipGold);
                towerRings.Add(ring);
            }
            TPart(PrimitiveType.Cylinder, new Vector3(0, 8.05f, 0), new Vector3(1.35f, .09f, 1.35f), lipGold);      // lip under the crown
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = "Pad"; pad.transform.position = new Vector3(0, .06f, 0);
            pad.transform.localScale = new Vector3(7.2f, .05f, 7.2f);
            pad.GetComponent<Renderer>().material = Mat(new Color(1f, .85f, .3f));
            Destroy(pad.GetComponent<Collider>());

            for (int i = 0; i < 10; i++) {
                var pk = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pk.transform.localScale = Vector3.one * .7f;
                float px = (Rng() - .5f) * (ARENA - 8), pz = (Rng() - .5f) * (ARENA - 8);
                pk.transform.position = new Vector3(px, GroundH(px, pz) + .8f, pz); // sit on the terrain, not at flat y=.8
                pk.GetComponent<Renderer>().material = Mat(new Color(.95f, .76f, 0));
                Destroy(pk.GetComponent<Collider>());
                pickups.Add(new Pickup { go = pk, pos = pk.transform.position, kind = "cdata" });
            }
            for (int i = 0; i < 14; i++) { // crafting materials (VERIFIED: BIMs crafted in-match from field materials)
                var mk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mk.transform.localScale = Vector3.one * .5f;
                float mx2 = (Rng() - .5f) * (ARENA - 8), mz2 = (Rng() - .5f) * (ARENA - 8);
                mk.transform.position = new Vector3(mx2, GroundH(mx2, mz2) + .7f, mz2); // sit on the terrain, not at flat y=.7
                mk.GetComponent<Renderer>().material = MatW(new Color(.2f, .9f, .7f));
                Destroy(mk.GetComponent<Collider>());
                pickups.Add(new Pickup { go = mk, pos = mk.transform.position, kind = "mat" });
            }
        }

        // One ruins cluster: broken pillars + lintel + wall + rubble. Approximate axis-aligned collision.
        void BatchWorld() { // merge the static world props into shared batches: WebGL lives or dies on draw calls, not on tree count
            var roots = new List<GameObject>();
            var skip = new HashSet<GameObject>();
            foreach (var p in pickups) if (p.go != null) skip.Add(p.go);
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) {
                if (go == gameObject) continue;
                if (go.GetComponent<Renderer>() == null) continue;
                if (go.name == "Ocean") continue;
                if (skip.Contains(go)) continue;
                roots.Add(go);
            }
            if (roots.Count < 2) { Debug.Log("STATICBATCH skipped roots=" + roots.Count); return; }
            var holder = new GameObject("WorldStatic");
            foreach (var g in roots) g.transform.SetParent(holder.transform, true);
            StaticBatchingUtility.Combine(holder);
            Debug.Log("STATICBATCH merged roots=" + roots.Count);
        }

        void RuinsCluster(float cx, float cz, float yaw) {
            Color conc = new Color(.6f, .58f, .52f), conc2 = new Color(.5f, .48f, .44f);
            void RBox(Vector3 lp, Vector3 ls, Color c, float tilt = 0) {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lp *= 1.8f; ls *= 1.8f; // ruins scaled up to the original game's size
                b.transform.position = new Vector3(cx, GroundH(cx, cz), cz) + Quaternion.Euler(0, yaw, 0) * lp;
                b.transform.rotation = Quaternion.Euler(tilt, yaw, 0);
                b.transform.localScale = ls;
                b.GetComponent<Renderer>().sharedMaterial = ConcreteMat();
                Destroy(b.GetComponent<Collider>());
                obstacles.Add(new Bounds(new Vector3(b.transform.position.x, lp.y, b.transform.position.z), ls + Vector3.one * .4f));
            }
            RBox(new Vector3(-1.6f, 1.6f, 0), new Vector3(.7f, 3.2f, .7f), conc);     // pillars
            RBox(new Vector3(1.6f, 1.25f, 0), new Vector3(.7f, 2.5f, .7f), conc2);    // broken pillar
            RBox(new Vector3(0, 3.3f, 0), new Vector3(4f, .5f, .9f), conc);           // lintel
            RBox(new Vector3(.4f, 1f, 2.6f), new Vector3(3.4f, 2f, .45f), conc2);     // wall
            RBox(new Vector3(-2.2f, .4f, 2.2f), new Vector3(1.1f, .8f, 1f), conc, 12); // rubble
        }

        // CC0 Quaternius models (see Assets/Resources/Models/CREDITS.md), loaded once
        static float placeXZ = 1f; static int treeLogN, rockLogN; static GameObject[] treeModels, rockModels, bushModels, grassModels, palmModels, inlandTreeModels;
        static readonly string[] TREE_NAMES = { "PineTree_1", "PineTree_2", "PineTree_3", "NormalTree_1", "NormalTree_2", "BirchTree_1", "BirchTree_2", "DeadTree_1" };
        // Poly Haven photoreal scans (CC0, decimated locally, see CREDITS.md)
        // Quaternius Stylized Nature MegaKit (CC0, ghibli-inspired; see CREDITS.md)
        static bool NATURE_MEGA = false;
        static readonly string[] MEGA_TREE_NAMES = { "PalmTree_1", "PalmTree_2", "CommonTree_2", "CommonTree_3" }; // tropical palms + broadleaf canopy mix
        // Poly Haven photoreal CC0 scans (decimated locally) - the realistic foliage pass
        static bool NATURE_REAL = false;
        // World cost readout (my instrumentation): what the island actually costs to draw, so a look change can be
        // measured instead of argued about. Drawn only when the page carries ?stats=1.
        int worldRenderers, worldMats, worldDrawEst;
        static bool SHOW_STATS { get { try { return Application.absoluteURL != null && Application.absoluteURL.Contains("stats=1"); } catch { return false; } } }
        static readonly string[] REAL_TREE_NAMES = { "island_tree_02", "quiver_tree_01" }; // searsia dropped: its leaf textures carry no alpha, so it renders as an opaque blob
        static readonly string[] REAL_ROCK_NAMES = { "boulder_01", "rock_moss_set_01", "rock_moss_set_02" };
        static readonly string[] REAL_BUSH_NAMES = { "shrub_01", "fern_02", "tree_stump_01" };
        static readonly string[] REAL_GRASS_NAMES = { "grass_medium_01" };
        static readonly string[] MEGA_ROCK_NAMES = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3", "Pebble_Round_1", "Pebble_Round_2" };
        static readonly string[] MEGA_BUSH_NAMES = { "Bush_Common", "Bush_Common_Flowers", "Plant_1", "Fern_1" };
        static readonly string[] MEGA_GRASS_NAMES = { "Grass_Common_Short", "Grass_Common_Tall", "Grass_Wispy_Short", "Clover_1", "Flower_3_Group", "Mushroom_Common" };

        static string FOREST = null;
        static bool SHOWCASE_TREE = false; // ?showcase=tree : one tree, nothing else, for asset inspection
        static bool showcaseChecked = false;
        static bool ShowcaseTree() {
            if (!showcaseChecked) {
                showcaseChecked = true;
                try { SHOWCASE_TREE = Application.absoluteURL != null && Application.absoluteURL.Contains("showcase=tree"); } catch { }
            }
            return SHOWCASE_TREE;
        }
        static string ForestSet() {
            if (FOREST != null) return FOREST;
            FOREST = "mega"; // (was real: NatureReal assets are not in this tree, so every model set came back empty and the game drew primitive cylinders) Ahmed 2026-12-04: photoreal foliage pass (Poly Haven CC0); ?forest=mega|classic|autumn still overrides
            try {
                var url = Application.absoluteURL;
                int q = url.IndexOf("forest=", StringComparison.Ordinal);
                if (q >= 0) {
                    var v = url.Substring(q + 7); int amp = v.IndexOf('&'); if (amp >= 0) v = v.Substring(0, amp);
                    v = v.ToLowerInvariant();
                    if (v == "mega" || v == "autumn" || v == "dense") FOREST = v;
                    if (v == "classic" || v == "dense") FOREST = "real"; // classic pack removed from builds (itch upload size)
                }
            } catch { }
            return FOREST;
        }
        static readonly string[] ROCK_NAMES = { "Rock_1", "Rock_2", "Rock_3", "Rock_4", "Rock_5" };
        static readonly string[] BUSH_NAMES = { "Bush_Large", "Bush_Small" };
        static readonly string[] GRASS_NAMES = { "Grass_Large", "Flower_1_Clump", "Flower_2_Clump" };

        // CC0 rigged characters (UAL, see CREDITS.md): 7 casual humans, each FBX carries 11 clips
        static GameObject[] charModels;
        static GameObject[] animeModels; // Ahmed 2026-12-02: fighters must be anime-style (CC0, see CREDITS.md)
        static readonly Dictionary<string, AnimationClip[]> charClips = new();
        static readonly string[] CHAR_NAMES = { "Casual_Male", "Casual_Female", "Casual2_Male", "Casual2_Female", "Casual3_Male", "Casual3_Female", "Casual_Bald" };

        static readonly Dictionary<string, Texture2D> softTexCache = new();
        static Texture2D SoftTex(string path) { // cached so the lash texture is loaded once, not per renderer
            if (softTexCache.TryGetValue(path, out var t)) return t;
            t = Resources.Load<Texture2D>(path); softTexCache[path] = t; return t;
        }

        static string CharPick() { // ?char=Teen / ?char=Base_Male pins the candidate; absent means the old round-robin
            if (charPickRead) return charPick;
            charPickRead = true;
            try {
                string u = Application.absoluteURL ?? ""; int q = u.IndexOf("char=", System.StringComparison.Ordinal);
                if (q >= 0) { var v = u.Substring(q + 5); int amp = v.IndexOf('&'); if (amp >= 0) v = v.Substring(0, amp); charPick = v.ToLowerInvariant(); }
            } catch { }
            return charPick;
        }

        void LoadCharacters() {
            if (charModels != null) return;
            var list = new List<GameObject>();
            foreach (var n in CHAR_NAMES) {
                var m = Resources.Load<GameObject>("Models/Characters/" + n);
                if (m == null) continue;
                list.Add(m);
                charClips[n] = Resources.LoadAll<AnimationClip>("Models/Characters/" + n);
            }
            charModels = list.ToArray();
            animeModels = Resources.LoadAll<GameObject>("Models/Anime");
        }

        // Replaces the procedural body with a rigged casual human. Returns false -> caller uses fallback.
        bool BuildCharacter(Transform root, int i) {
            LoadCharacters();
            if ((charModels == null || charModels.Length == 0) && (animeModels == null || animeModels.Length == 0)) return false;
            bool anime = animeModels != null && animeModels.Length > 0; // Ahmed 2026-12-02: original-game look = casual modern humans, Maid only as fallback
            GameObject prefab = null;
            string pick = CharPick();
            if (pick != null && animeModels != null) foreach (var g in animeModels) if (g != null && g.name.ToLowerInvariant().Contains(pick)) { prefab = g; break; }
            // Ahmed 2026-12-06 picked the VRoid anime male: it is the fighter, no flag needed. ?char=teen still tests the other candidate.
            if (prefab == null && animeModels != null) foreach (var g in animeModels) if (g != null && g.name.StartsWith("Base_Male")) { prefab = g; break; }
            if (prefab == null) prefab = anime ? animeModels[i % animeModels.Length] : charModels[i % charModels.Length];
            dbgPrefab = prefab.name;
            Debug.Log("CHAR_PICK pick=" + (pick ?? "none") + " prefab=" + prefab.name);
            var src = Instantiate(prefab);
            src.transform.position = Vector3.zero;
            src.transform.localScale = Vector3.one;
            var b = WorldBounds(src);
            if (b.size.z > b.size.y * 1.4f) src.transform.rotation = Quaternion.Euler(-90f, 0, 0); // Z-up fix
            if (prefab.name.StartsWith("Base_Male")) src.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // VRM faces -Z at rest; match the teen's +Z forward
            b = WorldBounds(src);
            if (b.size.y < .0001f) { Destroy(src); return false; }
            float k = 1.75f / b.size.y;
            src.transform.SetParent(root, false);
            src.transform.localScale = Vector3.one * k;
            src.transform.localPosition = new Vector3(0, -b.min.y * k - 1f, 0); // feet on ground (root hovers at y=1)
            foreach (var c in src.GetComponentsInChildren<Collider>()) Destroy(c);
            // matte re-shade, keep imported colors/textures (Standard specular washes out in WebGL).
            // Anime pack materials import untextured: rebind from Models/Anime/Textures by material name.
            // Per-fighter identity: tint hair (and clothes lightly) with the fighter color.
            var tint = COLORS[i % COLORS.Length];
            var sh = Shader.Find("Legacy Shaders/Diffuse");
            if (sh != null) foreach (var r in src.GetComponentsInChildren<Renderer>()) {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // hair self-shadow was rendering the face near-black
                var mats = r.sharedMaterials; var nm = new Material[mats.Length];
                for (int j = 0; j < mats.Length; j++) {
                    var m = new Material(sh);
                    if (mats[j] != null) { m.color = mats[j].color; if (mats[j].mainTexture != null) m.mainTexture = mats[j].mainTexture; }
                    string mn = mats[j] != null ? mats[j].name : "";
                    if (m.mainTexture == null && mn.Length > 0) { var tx = AnimeTex(mn); if (tx != null) m.mainTexture = tx; }
                    if (mn.Contains("_HAIR")) m.color = tint;
                    else if (mn.Contains("_CLOTH")) m.color = Color.Lerp(Color.white, tint, .35f);
                    // Quaternius casual pack (untextured): deterministic palette from the pack MTLs, shirt = fighter color.
                    // mainTexture nulled: the FBX can carry an embedded dark palette texture that multiplies the color down.
                    else if (mn == "Shirt") { m.mainTexture = null; m.color = Color.Lerp(Color.white, tint, .55f); }
                    else if (mn == "Face") { m.mainTexture = null; m.color = new Color(.95f, .95f, .95f); } // eyes/brow detail
                    else if (mn == "Skin") { m.mainTexture = null; m.color = new Color(1f, .86f, .68f); } // pack default is near-black; bright skin tone matches the original game's humans
                    else if (mn == "Hair") { m.mainTexture = null; m.color = new Color(.25f, .13f, .06f); }
                    else if (mn == "Pants") { m.mainTexture = null; m.color = new Color(.55f, .5f, .4f); } // khaki - kept light; also a probe: if the face submesh is misassigned to this slot it stops rendering dark
                    else if (mn == "Belt") { m.mainTexture = null; m.color = new Color(.35f, .22f, .12f); }
                    // VRM candidate: its toon materials come in white-ish under a flat shader. Two small corrections only:
                    // warm the skin so the face is not washed out, and pull the eye line off pure black.
                    else if (prefab.name.StartsWith("Base_Male")) {
                        string tn = m.mainTexture != null ? m.mainTexture.name : "";
                        string key = (mn + "|" + tn).ToLowerInvariant();
                        if (key.Contains("lash")) { var so = SoftTex("Models/Anime/VRMTextures/eyelash_soft"); if (so != null) { m.mainTexture = so; m.color = Color.white; } }      // lightened lash: the flat shader multiplies, so a black lash can only be fixed by a lighter texture
                        else if (key.Contains("eyeline")) { var so2 = SoftTex("Models/Anime/VRMTextures/eyeline_soft"); if (so2 != null) { m.mainTexture = so2; m.color = Color.white; } }
                        else if (key.Contains("face_00") || key.Contains("body_00") || key.Contains("skin")) m.color = new Color(1f, .82f, .70f); // warm skin so the face is not washed out
                    }
                    // casual pack reads best fullbright (toon look, matches the flat matte world): shade side no longer goes muddy
                    if (!anime && (mn == "Shirt" || mn == "Skin" || mn == "Face" || mn == "Hair" || mn == "Pants" || mn == "Belt")) {
                        var su = Shader.Find("Unlit/Color"); if (su != null) m.shader = su;
                    }
                    nm[j] = m;
                }
                r.sharedMaterials = nm;
            }
            // The Grab3D teen FBX ships its material with no texture, so it rendered flat grey. The base colour
            // map was extracted next to it (Assets/Resources/Models/Anime/TeenTextures) and is bound here.
            if (prefab.name.StartsWith("Teen")) {
                var tx = Resources.Load<Texture2D>("Models/Anime/TeenTextures/teen-character-rigged_basecolor");
                foreach (var r in src.GetComponentsInChildren<Renderer>()) {
                    var ms = r.sharedMaterials;
                    for (int j = 0; j < ms.Length; j++) if (ms[j] != null) { ms[j].mainTexture = tx; ms[j].color = Color.white; }
                }
                Debug.Log("TEEN_TEX " + (tx != null ? tx.name : "NULL"));
            }
            if (prefab.name.StartsWith("Base_Male")) { var allm = new List<string>(); foreach (var r2 in src.GetComponentsInChildren<Renderer>()) foreach (var mm in r2.sharedMaterials) if (mm != null) allm.Add(mm.name + "<" + (mm.mainTexture != null ? mm.mainTexture.name : "-") + ">"); Debug.Log("VRM_MATS " + string.Join(",", allm.Distinct())); }
            // Mecanim (humanoid retarget of the Quaternius donor clips onto any humanoid avatar)
            var animator = src.GetComponentInChildren<Animator>();
            if (animator == null && prefab.name.StartsWith("Base_Male")) animator = src.AddComponent<Animator>(); // glTF import brings no Animator
            if (animator != null && prefab.name.StartsWith("Base_Male")) { var vrmAv = Resources.Load<Avatar>("Models/Anime/Base_Male_Avatar"); if (vrmAv != null) { animator.avatar = vrmAv; Debug.Log("VRM_AVATAR " + (vrmAv.isValid ? "VALID" : "INVALID") + " human=" + vrmAv.isHuman); } }
            if (prefab.name.StartsWith("Base_Male")) BlankFace(src.transform); // no mask: the face is blanked to plain skin (his call, Dec 6)
            var ctrl = Resources.Load<RuntimeAnimatorController>("Models/Anime/FighterAnims");
            if (animator != null && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman && ctrl != null) {
                animator.runtimeAnimatorController = ctrl;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = false;
                Debug.Log("FIGHTER_BOUND model=" + prefab.name + " human=" + animator.avatar.isHuman + " controller=" + ctrl.name);
                var drv2 = src.AddComponent<CharAnimDriverMecanim>();
                drv2.animator = animator;
            } else {
                // legacy Animation: idle/walk crossfade driven by actual movement speed
                AnimationClip[] clips;
                if (charClips.TryGetValue(prefab.name, out clips) && clips != null && clips.Length > 0) {
                    var anim = src.AddComponent<Animation>();
                    anim.playAutomatically = false;
                    string idle = null, walk = null;
                    foreach (var c in clips) {
                        anim.AddClip(c, c.name);
                        if (c.name.EndsWith("|Idle") || c.name == "Idle") idle = c.name;
                        else if (c.name.EndsWith("|Walk") || c.name == "Walk") walk = c.name;
                    }
                    if (idle != null || walk != null) {
                        var drv = src.AddComponent<CharAnimDriver>();
                        drv.anim = anim; drv.idle = idle; drv.walk = walk ?? idle;
                    }
                }
            }
            return true;
        }

        // VRoid-style material names (N00_000_00_Body_00_SKIN etc.) -> the pack's PNG textures.
        static Texture2D AnimeTex(string mn) {
            Texture2D L(string n) => Resources.Load<Texture2D>("Models/Anime/Textures/" + n);
            if (mn.Contains("EyeHighlight")) return L("EyeHighlights_tex");
            if (mn.Contains("EyeIris")) return L("Eyes_Tex");
            if (mn.Contains("EyeWhite")) return L("EyeWhite_Tex");
            if (mn.Contains("FaceMouth")) return L("Mouth_tex");
            if (mn.Contains("FaceBrow")) return L("Eyebrows_tex");
            if (mn.Contains("FaceEyeline")) return L("Eyelashes_Tex");
            if (mn.Contains("Face")) return L("Face_Tex");
            if (mn.Contains("Body")) return L("Body_Tex");
            if (mn.Contains("HairBack")) return L("Hair2_Tex");
            if (mn.Contains("Hair")) return L("Hair1_Tex");
            if (mn.Contains("Tops")) return L("Clothes_Tex");
            if (mn.Contains("Shoes")) return L("Shoes_Tex");
            return null;
        }

        static GameObject[] LoadModels(string[] names) {
            var list = new System.Collections.Generic.List<GameObject>();
            foreach (var n in names) {
                var m = Resources.Load<GameObject>("Models/Nature/" + n);
                if (m != null) list.Add(m);
            }
            return list.ToArray();
        }

        static GameObject[] LoadModelsReal(string[] names) {
            var list = new List<GameObject>();
            foreach (var n in names) {
                var m = Resources.Load<GameObject>("Models/NatureReal/" + n);
                if (m != null) list.Add(m);
            }
            return list.ToArray();
        }

        static GameObject[] LoadModelsMega(string[] names) {
            var list = new System.Collections.Generic.List<GameObject>();
            foreach (var n in names) {
                var m = Resources.Load<GameObject>("Models/NatureMega/" + n);
                if (m != null) list.Add(m);
            }
            return list.ToArray();
        }

        // targetH = desired world height in meters; normalizes for any FBX unit weirdness
        void BuildTerrain(string forest) { // heightfield mesh: grass interior, sand ring, ocean plane already laid
            const int N = 56; // 1.25 m grid
            var mesh = new Mesh { name = "Terrain" };
            var verts = new Vector3[(N + 1) * (N + 1)];
            var tris = new int[N * N * 6];
            float step = ARENA / N;
            for (int iz = 0; iz <= N; iz++) for (int ix = 0; ix <= N; ix++) {
                float x = -HALF + ix * step, z = -HALF + iz * step;
                verts[iz * (N + 1) + ix] = new Vector3(x, GroundH(x, z), z);
            }
            int t = 0;
            for (int iz = 0; iz < N; iz++) for (int ix = 0; ix < N; ix++) {
                int a = iz * (N + 1) + ix, b = a + 1, c = a + N + 1, d = c + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
            var uvs = new Vector2[(N + 1) * (N + 1)];
            for (int iz = 0; iz <= N; iz++) for (int ix = 0; ix <= N; ix++) uvs[iz * (N + 1) + ix] = new Vector2(ix / (float)N, iz / (float)N);
            mesh.vertices = verts; mesh.triangles = tris; mesh.uv = uvs; mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("Ground");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var gmat = Mat(forest == "autumn" ? new Color(.16f, .125f, .07f) : new Color(.20f, .30f, .19f));
            gmat.mainTexture = MakeGroundTex(); gmat.mainTextureScale = new Vector2(16f, 16f); if (forest != "autumn") gmat.color = new Color(.60f, .68f, .56f); if (gmat.HasProperty("_Mottle")) gmat.SetFloat("_Mottle", 1f); // deeper, varied ground: it read as one flat bright green (Ahmed 2026-12-05)
            go.AddComponent<MeshRenderer>().material = gmat; // forest green family (#367C54 darkened for the foreground), not flat (reference scene)
            // sand beach ring sits just above the water line, hides the terrain skirt
            // RING, not a disc: the flat arena clearing sits at y=0, so a filled cylinder at y=.02 poked through the
            // middle of the map as a cream circle (frame 2026-12-05 02:46). The ring only covers the shore.
            int segs = 96; float r0 = HALF - 2f, r1 = HALF + 9f;
            var rv = new Vector3[segs * 2]; var rt = new int[segs * 12];
            for (int i = 0; i < segs; i++) {
                float a = i / (float)segs * Mathf.PI * 2f, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                rv[i * 2] = new Vector3(ca * r0, .02f, sa * r0);
                rv[i * 2 + 1] = new Vector3(ca * r1, .02f, sa * r1);
            }
            int q = 0;
            for (int i = 0; i < segs; i++) {
                int a0 = i * 2, b0 = i * 2 + 1, a1 = ((i + 1) % segs) * 2, b1 = a1 + 1;
                rt[q++] = a0; rt[q++] = a1; rt[q++] = b0;
                rt[q++] = a1; rt[q++] = b1; rt[q++] = b0;
                rt[q++] = a0; rt[q++] = b0; rt[q++] = a1; // same quad wound both ways: the sand can never vanish from a wrong winding
                rt[q++] = a1; rt[q++] = b0; rt[q++] = b1;
            }
            var ring = new Mesh { name = "Beach" };
            var rn = new Vector3[segs * 2]; for (int i = 0; i < rn.Length; i++) rn[i] = Vector3.up; // flat sand: normals up, not averaged (the quad is wound both ways)
            ring.vertices = rv; ring.normals = rn; ring.triangles = rt; ring.RecalculateBounds();
            var beach = new GameObject("Beach");
            beach.AddComponent<MeshFilter>().sharedMesh = ring;
            beach.AddComponent<MeshRenderer>().material = Mat(new Color(.5f, .44f, .32f)); // muted tan; the old .78/.7/.5 blew out to cream under the scene light
        }

        // Palms arrive by two paths (the coastal ring and the tree scatter) and their trunk and fronds are separate
        // submeshes sharing one material name, so one pass over every palm renderer fixes them all. The trunk is tall
        // and narrow, the fronds are wide and flat, so the texture is picked from each submesh's own shape, not its index.
        void ApplyPalmTexAll() {
            var leafTex = Resources.Load<Texture2D>("Models/NatureMega/PalmTree_Leaves");
            var trunkTex = Resources.Load<Texture2D>("Models/NatureMega/PalmTree_Trunk");
            if (leafTex == null || trunkTex == null) { Debug.Log("PALM textures missing leaf=" + (leafTex != null) + " trunk=" + (trunkTex != null)); return; }
            int palms = 0, trunkSubs = 0, leafSubs = 0;
            var shared = new System.Collections.Generic.Dictionary<string, Material[]>(); // one material set per palm model, not per instance
            foreach (var mf in FindObjectsOfType<MeshFilter>()) {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || mf.sharedMesh == null || !mf.name.Contains("PalmTree")) continue;
                var mesh = mf.sharedMesh; palms++;
                if (shared.TryGetValue(mf.name, out var cached)) { mr.sharedMaterials = cached; continue; }
                var mats = new Material[mesh.subMeshCount];
                var sb = new System.Text.StringBuilder();
                for (int s = 0; s < mesh.subMeshCount; s++) {
                    var sz = SubMeshSize(mesh, s);
                    // Submesh bounds come back empty on these imported meshes (log 2026-12-05 03:12: every size 0), so the
                    // shape test cannot be used. Both palm models carry the trunk as submesh 0 - that is the order the
                    // frame-verified textured palms were produced with.
                    bool isTrunk = s == 0;
                    if (isTrunk) trunkSubs++; else leafSubs++;
                    var src = s < mr.sharedMaterials.Length ? mr.sharedMaterials[s] : null;
                    var mm = src != null ? new Material(src) : new Material(Shader.Find("Legacy Shaders/Diffuse"));
                    mm.mainTexture = isTrunk ? trunkTex : leafTex;
                    if (!isTrunk) mm.color = new Color(.62f, .72f, .55f); // muted fronds, not near-neon (2026-12-05)
                    mats[s] = mm;
                    sb.Append(" s").Append(s).Append(isTrunk ? "=trunk" : "=leaf").Append("(").Append(sz.x.ToString("F1")).Append("x").Append(sz.y.ToString("F1")).Append("x").Append(sz.z.ToString("F1")).Append(")");
                }
                mr.sharedMaterials = mats;
                shared[mf.name] = mats;
                Debug.Log("PALM " + mf.name + " sub=" + mesh.subMeshCount + sb.ToString());
            }
            Debug.Log("PALM summary palms=" + palms + " trunkSubs=" + trunkSubs + " leafSubs=" + leafSubs);
        }

        static Vector3 SubMeshSize(Mesh m, int s) {
            return m.GetSubMesh(s).bounds.size; // no read/write access needed, unlike GetTriangles
        }

        GameObject PlaceModel(GameObject[] set, float x, float z, float targetH) {
            if (set == null || set.Length == 0) return null;
            var src = Instantiate(set[rng.Next(set.Length)]);
            src.transform.position = new Vector3(x, 0, z);
            src.transform.localScale = Vector3.one;
            // some pack FBX are Z-up (taller in Z than Y): stand them up first
            var b = WorldBounds(src);
            if (b.size.z > b.size.y * 1.4f) src.transform.rotation = Quaternion.Euler(-90f, 0, 0);
            var root = new GameObject(src.name + "_placed");
            root.transform.position = new Vector3(x, GroundH(x, z), z);
            src.transform.SetParent(root.transform, true);
            root.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            b = WorldBounds(root);
            if (b.size.y < .0001f) { Destroy(root); return null; }
            float k = targetH / b.size.y;
            root.transform.localScale = new Vector3(k * placeXZ, k, k * placeXZ);
            var p = root.transform.position; var b2 = WorldBounds(root); p.y += GroundH(x, z) - b2.min.y; root.transform.position = p; // sit exactly on the ground at any height (the old formula buried small props on slopes)
            foreach (var c in root.GetComponentsInChildren<Collider>()) Destroy(c);
            FixMaterials(root);
            return root;
        }

        Bounds WorldBounds(GameObject go) {
            var b = new Bounds(go.transform.position, Vector3.zero);
            bool init = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds); }
            if (!init) b = new Bounds(go.transform.position, Vector3.zero);
            return b;
        }

        // FBX materials arrive untextured; rebind pack textures by material name (matte, cutout for foliage)
        readonly Dictionary<string, Material> megaMatCache = new Dictionary<string, Material>();
        void FixMaterials(GameObject go) {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) {
                var mats = r.sharedMaterials;
                var nm = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++) {
                    string n = mats[i] != null ? mats[i].name.Replace(" (Instance)", "") : "";
                    var tex = Resources.Load<Texture2D>("Models/Nature/Textures/" + n);
                    if (tex == null) tex = Resources.Load<Texture2D>("Models/NatureMega/" + n); // palms: their textures live beside the models, not in Nature/Textures
                    if (tex == null && n == "Rock") { n = "Rocks"; tex = Resources.Load<Texture2D>("Models/Nature/Textures/" + n); }
                    if (tex == null && n == "Default-Material") { n = "Grass"; tex = Resources.Load<Texture2D>("Models/Nature/Textures/" + n); }
                    bool cutout = n.Contains("Leaves") || n == "Grass" || n == "Flowers";
                    if (NATURE_REAL) {
                        // Poly Haven glTF (glTFast): textures live on _BaseColorMap, not _MainTex - reading mainTexture here
                        // returned null and everything fell back to flat colour (the "green blob" bug)
                        var srcMat = mats[i];
                        Texture texR = null;
                        if (srcMat != null) {
                            texR = srcMat.GetTexture("_BaseColorMap");
                            if (texR == null) texR = srcMat.GetTexture("_BaseMap");
                            if (texR == null) texR = srcMat.GetTexture("_MainTex");
                            if (texR == null) texR = srcMat.mainTexture;
                        }
                        string ln = n.ToLowerInvariant();
                        bool cut = ln.Contains("leaf") || ln.Contains("leaves") || ln.Contains("fern") || ln.Contains("grass")
                                   || ln.Contains("shrub") || ln.Contains("plant") || ln.Contains("frond") || ln.Contains("needle")
                                   || (texR != null && texR is Texture2D t2 && t2.format == TextureFormat.RGBA32);
                        var shR = Shader.Find(cut ? "BlastIsland/MatteCutoutDS" : "BlastIsland/MatteDS");
                        var mR = new Material(shR != null ? shR : Shader.Find(cut ? "Legacy Shaders/Transparent/Cutout/Diffuse" : "Legacy Shaders/Diffuse"));
                        if (texR != null) mR.mainTexture = texR;
                        Color bc2 = Color.white;
                        if (srcMat != null) {
                            if (srcMat.HasProperty("_BaseColor")) bc2 = srcMat.GetColor("_BaseColor");
                            else if (srcMat.HasProperty("_Color")) bc2 = srcMat.color;
                        }
                        mR.color = texR != null ? bc2 : new Color(.26f, .34f, .22f); // no texture: stay green, never white
                        nm[i] = mR;
                        continue;
                    }
                    int varIdx = (int)(Rng() * 3f); string mkey = n + "#" + varIdx; // three tints per pack material: varied foliage, still batchable
                    if (NATURE_MEGA && megaMatCache.TryGetValue(mkey, out var cachedM)) { nm[i] = cachedM; continue; }
                    if (NATURE_MEGA) {
                        // Quaternius MegaKit: rebind pack textures by material name; matte double-sided; cutout where textures carry alpha
                        bool cut = n.Contains("Leaves") || n.Contains("Leaf") || n == "Flowers" || n.Contains("Clover") || n.Contains("Petal") || n.Contains("Fern");
                        string texName = n;
                        if (n == "Leaves_TwistedTree") texName = "Leaves_TwistedTree_C"; // red accent in both looks
                        else if (ForestSet() != "autumn") {
                            if (n == "Leaves_NormalTree") texName = "Leaves_NormalTree_C";
                            else if (n == "Leaves_Pine") texName = "Leaf_Pine_C";
                        }
                        if (n == "Rocks") texName = "Rocks_Diffuse";
                        else if (n == "PathRocks") texName = "PathRocks_Diffuse";
                        var texM = Resources.Load<Texture2D>("Models/NatureMega/Textures/" + texName);
                        var shM = Shader.Find(cut ? "BlastIsland/MatteCutoutDS" : "BlastIsland/MatteDS");
                        var mM = new Material(shM != null ? shM : Shader.Find(cut ? "Legacy Shaders/Transparent/Cutout/Diffuse" : "Legacy Shaders/Diffuse"));
                        if (texM != null) mM.mainTexture = texM;
                        if (ForestSet() == "autumn") {
                            // white tint-masks get a warm fantasy palette; twisted trees keep their red _C texture
                            if (n == "Leaves_NormalTree") mM.color = new Color(1f, .62f, .28f);
                            else if (n == "Leaves_Pine") { mM.mainTexture = Resources.Load<Texture2D>("Models/NatureMega/Textures/Leaf_Pine"); mM.color = new Color(1f, .5f, .2f); }
                            else if (n == "Grass") mM.color = new Color(1f, .85f, .55f);
                            else if (n == "Leaves") mM.color = new Color(1f, .72f, .42f);
                        }
                        if (ForestSet() != "autumn" && (cut || n == "Grass" || n.Contains("Leaves"))) { float vs = .84f + varIdx * .15f; mM.color = new Color(.44f * vs, .54f * vs, .38f * vs); } // muted jungle green, three tints (Ahmed 2026-12-05)
                        nm[i] = mM; megaMatCache[mkey] = mM;
                        continue;
                    }
                    var sh = Shader.Find(cutout ? "Legacy Shaders/Transparent/Cutout/Diffuse" : "Legacy Shaders/Diffuse");
                    var m = new Material(sh != null ? sh : Shader.Find("Hidden/InternalErrorShader"));
                    if (tex != null) m.mainTexture = tex; else m.color = new Color(.3f, .4f, .27f);
                    nm[i] = m;
                }
                r.sharedMaterials = nm;
            }
        }

        static bool NearSpawn(float x, float z, float clear) { // keep the spawn ring walkable: no trunk on top of a spawn point
            if (clear <= 0f) return false;
            for (int k = 0; k < 8; k++) {
                float a = k / 8f * Mathf.PI * 2f;
                float dx = x - Mathf.Cos(a) * 26f, dz = z - Mathf.Sin(a) * 26f;
                if (dx * dx + dz * dz < clear * clear) return true;
            }
            return false;
        }

        static readonly System.Collections.Generic.List<Vector3> treePts = new System.Collections.Generic.List<Vector3>();

        void Tree(float x, float z, float s) {
            // Ahmed: fewer trees - a treeline you can see through, open floor between trunks, not a wall.
            // Trees planted closer than 7 m to one another are skipped outright rather than counted.
            foreach (var tp in treePts) { float ddx = tp.x - x, ddz = tp.z - z; if (ddx * ddx + ddz * ddz < 49f) return; }
            if (treeModels != null && treeModels.Length > 0) {
                // palms belong to the coast: inland they were 181 instances of a heavy model (BUILD_WORLD_COMPLETE
                // palms=181 trees=162 renderers=1070 on 2026-12-05), which stalls a phone and the cloud browser alike
                if (inlandTreeModels == null) {
                    var l = new List<GameObject>();
                    foreach (var m in treeModels) if (m != null && !m.name.Contains("PalmTree")) l.Add(m);
                    inlandTreeModels = l.ToArray();
                }
                var set = (Mathf.Sqrt(x * x + z * z) < 24f && inlandTreeModels.Length > 0) ? inlandTreeModels : treeModels;
                placeXZ = 1f; var t = PlaceModel(set, x, z, NATURE_REAL ? (6.5f + s * 2.6f) : (5.2f + s * 3.2f)); if (t != null && treeLogN++ < 4) { var lb = WorldBounds(t); Debug.Log("TREEDIM " + t.name + " size=" + lb.size.ToString("F2") + " scale=" + t.transform.localScale.x.ToString("F2")); } // photoreal scans are real-scale: 7-12 units, not 7-18 placeXZ = 1f;
                if (t != null) {
                    var b = new Bounds(new Vector3(x, 3f, z), Vector3.one);
                    foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                    // The trunk box goes where the model actually draws, not at the planting point: a pack model whose pivot
                    // is off-centre left the box metres from the visible trunk, which is a tree you can walk through.
                    obstacles.Add(new Bounds(new Vector3(b.center.x, 1.4f * s, b.center.z), new Vector3(1f, 2.8f * s, 1f))); // trunk only
                    natureProps.Add((t, "tree"));
                    var top = b; top.center = new Vector3(b.center.x, b.max.y - 2f, b.center.z);
                    camBlockers.Add(new Bounds(top.center, new Vector3(b.size.x * .6f, 4f, b.size.z * .6f)));
                    treePts.Add(new Vector3(x, 0f, z));
                    return;
                }
            }
            TreeProcedural(x, z, s);
        }

        void TreeProcedural(float x, float z, float s) {
            // tapered two-segment trunk, bark variance, slight lean
            float lean = (Rng() - .5f) * .3f;
            float gy = GroundH(x, z);
            float bark = Rng();
            Color barkC = bark < .6f ? new Color(.25f + Rng() * .06f, .16f + Rng() * .04f, .09f)
                        : bark < .85f ? new Color(.3f + Rng() * .05f, .23f + Rng() * .04f, .15f)
                        : new Color(.4f + Rng() * .05f, .35f + Rng() * .04f, .27f); // pale birch
            var trunkLo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunkLo.transform.position = new Vector3(x, gy + .9f * s, z);
            trunkLo.transform.localScale = new Vector3(.85f * s, .9f * s, .85f * s);
            trunkLo.transform.rotation = Quaternion.Euler(lean * 8f, 0, lean * 6f);
            trunkLo.GetComponent<Renderer>().material = MatW(barkC);
            Destroy(trunkLo.GetComponent<Collider>());
            var trunkHi = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunkHi.transform.position = new Vector3(x + lean * .4f, gy + 2.2f * s, z + lean * .3f);
            trunkHi.transform.localScale = new Vector3(.52f * s, .85f * s, .52f * s);
            trunkHi.GetComponent<Renderer>().material = MatW(barkC * .9f);
            Destroy(trunkHi.GetComponent<Collider>());
            // layered canopy: one broad lower mass + offset crowns, hue-varied greens
            float hue = Rng();
            Color leafBase = hue < .5f ? new Color(.08f, .23f + Rng() * .06f, .09f)
                           : hue < .8f ? new Color(.1f, .3f + Rng() * .06f, .1f)
                           : new Color(.16f, .3f + Rng() * .05f, .07f); // yellow-green
            int blobs = 4 + (int)(Rng() * 3); // 4-6
            for (int k = 0; k < blobs; k++) {
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                float ls = (k == 0 ? 2.9f : 1.4f + Rng() * 1.2f) * s;
                Vector3 lp = k == 0
                    ? new Vector3(x, gy + (3f + Rng() * .3f) * s, z)
                    : new Vector3(x + lean * .5f + (Rng() - .5f) * 2.4f * s, gy + (3.4f + Rng() * 1.5f) * s, z + lean * .4f + (Rng() - .5f) * 2.4f * s);
                leaf.transform.position = lp;
                leaf.transform.localScale = new Vector3(ls, ls * (.68f + Rng() * .25f), ls);
                float shade = .82f + Rng() * .34f;
                leaf.GetComponent<Renderer>().material = MatW(new Color(leafBase.r * shade, leafBase.g * shade, leafBase.b * shade));
                leaf.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // canopy shadow pass was the single biggest frame cost
                Destroy(leaf.GetComponent<Collider>());
                camBlockers.Add(new Bounds(lp, leaf.transform.localScale));
            }
            obstacles.Add(new Bounds(new Vector3(x, 1.4f * s, z), new Vector3(1f, 2.8f * s, 1f))); // trunk only
            natureProps.Add((trunkLo, "tree"));
        }

        // A rock is cover to fight around, not a wall: PlaceModel normalizes by height only, so a flat pebble model
        // stretched to 2 m tall came out 13 m wide and the map turned into a quarry (frame 2026-12-05 05:10).
        void ClampFootprint(GameObject root, float maxXZ) {
            var b = WorldBounds(root);
            float m = Mathf.Max(b.size.x, b.size.z);
            if (m <= maxXZ || m < .0001f) return;
            float k = maxXZ / m;
            var sc = root.transform.localScale;
            root.transform.localScale = new Vector3(sc.x * k, sc.y * k, sc.z * k);
            var p = root.transform.position; var b2 = WorldBounds(root);
            p.y += GroundH(p.x, p.z) - b2.min.y; root.transform.position = p; // still sits on the floor after the shrink
        }

        void Rock(float x, float z, bool big = false) {
            float h = big ? (2.0f + Rng() * .6f) : (.7f + Rng() * .7f); // knee to waist high, a few genuine boulders
            float maxXZ = big ? (4.2f + Rng() * 2f) : (1.6f + Rng() * 1.4f);
            float w = maxXZ, d = maxXZ * (.8f + Rng() * .3f);
            var rm = PlaceModel(rockModels, x, z, h);
            if (rm != null) {
                ClampFootprint(rm, maxXZ);
                var b = new Bounds(new Vector3(x, .5f, z), Vector3.one);
                foreach (var rr in rm.GetComponentsInChildren<Renderer>()) b.Encapsulate(rr.bounds);
                obstacles.Add(new Bounds(b.center, new Vector3(b.size.x * .8f, b.size.y, b.size.z * .8f)));
                natureProps.Add((rm, "rock"));
                if (rockLogN++ < 6) Debug.Log("ROCKDIM big=" + big + " " + rm.name + " pos=" + rm.transform.position.ToString("F2") + " worldSize=" + b.size.ToString("F2") + " scale=" + rm.transform.localScale.x.ToString("F2") + " targetH=" + h.ToString("F2"));
                return;
            }
            var r = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            r.transform.position = new Vector3(x, GroundH(x, z) + h * .35f, z);
            r.transform.localScale = new Vector3(w, h, d);
            float g = .42f + Rng() * .1f;
            r.GetComponent<Renderer>().material = MatW(new Color(g, g + .02f, g + .04f));
            Destroy(r.GetComponent<Collider>());
            obstacles.Add(new Bounds(new Vector3(x, h * .35f, z), new Vector3(w * .8f, h, d * .8f)));
            natureProps.Add((r, "rock"));
        }

        static readonly Color[] PANTS = { new Color(.17f, .21f, .30f), new Color(.30f, .27f, .20f), new Color(.14f, .16f, .15f), new Color(.24f, .26f, .20f) }; // jeans, khaki, charcoal, olive (MY tuning)
        static readonly Color[] SKINS = { new Color(1f, .87f, .75f), new Color(.96f, .8f, .62f), new Color(.89f, .71f, .55f), new Color(1f, .9f, .82f) };

        // Scene light (ambient .56/.60/.52 + sun 1.25) multiplies an albedo by about 1.6 in gamma space, which washed
        // the shirt out to pale grey and blew the skin to white. Pre-divide so the lit result lands on the intended colour.
        static Color Shaded(Color c) {
            return new Color(Mathf.Clamp01(c.r / 1.62f), Mathf.Clamp01(c.g / 1.62f), Mathf.Clamp01(c.b / 1.43f), c.a);
        }

        GameObject Part(Transform parent, PrimitiveType prim, Vector3 lp, Vector3 ls, Color c) {
            c = Shaded(c);
            var p = GameObject.CreatePrimitive(prim);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = lp;
            p.transform.localScale = ls;
            p.GetComponent<Renderer>().material = MatW(c);
            return p;
        }

        // Proportioned human (7.5 heads, 1.75 m): pivoted limbs, shirt in the fighter colour, jeans, shoes, hair. Root stays at y=1, feet at -1.
        Transform Pivot(Transform parent, string n, Vector3 lp) { var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.localPosition = lp; return g.transform; }
        // Face mask: CC0 twin-cartridge respirator (Innerscene), sized to an adult head and placed on
        // the head bone. Offsets are URL-tunable (?maskf= / ?masku= / ?masks=) so the fit can be fixed
        // from a frame without another build; the tuned numbers get baked in afterwards.
        void BlankFace(Transform src) {
            // His call, Dec 6: mask off entirely, face blank - no eyes, lashes, eyeline or brows, mouth kept.
            // The VRoid face is one baked mesh whose features are separate submeshes. Deleting the eye submeshes left
            // open sockets (the face has holes where the eyeballs sit); repainting them with a flat colour read as a
            // paler patch; pointing their UVs at a skin pixel kept sampling the dark eye area. So the feature slots
            // keep their geometry and get the face's own skin shader carrying a one-pixel skin colour: same lighting,
            // same tone, no hole and nothing drawn.
            var skinCol = new Color(1f, 1f, .843f); // measured off the rendered face in a frame: the face lights up to near-white cream
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, skinCol); tex.Apply();
            int slots = 0;
            foreach (var r in src.GetComponentsInChildren<Renderer>()) {
                var mats = r.sharedMaterials;
                Material skinMat = null;
                for (int i = 0; i < mats.Length; i++) {
                    var m = mats[i]; if (m == null) continue;
                    string k = (m.name + "|" + (m.mainTexture != null ? m.mainTexture.name : "")).ToLowerInvariant();
                    if (k.Contains("skin")) { skinMat = m; break; }
                }
                Material blank = null;
                if (skinMat != null) { blank = new Material(skinMat); blank.mainTexture = tex; blank.color = Color.white; }
                else { var sh = Shader.Find("Unlit/Color"); if (sh != null) { blank = new Material(sh); blank.color = skinCol; } }
                if (blank == null) continue;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++) {
                    var m = mats[i]; if (m == null) continue;
                    string k = (m.name + "|" + (m.mainTexture != null ? m.mainTexture.name : "")).ToLowerInvariant();
                    if (k.Contains("eye") || k.Contains("lash") || k.Contains("brow")) { mats[i] = blank; changed = true; slots++; }
                }
                if (changed) r.sharedMaterials = mats;
            }
            Debug.Log("FACE_BLANK slots=" + slots);
        }

        static float QFloat(string key, float dflt) { // small URL number reader for the mask fit
            try {
                string u = Application.absoluteURL ?? ""; int q = u.IndexOf(key + "=", System.StringComparison.Ordinal);
                if (q < 0) return dflt;
                int start = q + key.Length + 1, end = u.IndexOf('&', start);
                string v = end < 0 ? u.Substring(start) : u.Substring(start, end - start);
                return float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : dflt;
            } catch { return dflt; }
        }

        void BuildHumanFighter(Transform root, int i) {
            var tint = COLORS[i % COLORS.Length];
            Color skin = SKINS[i % SKINS.Length], shirt = Color.Lerp(new Color(.42f, .47f, .55f), tint, .12f), jeans = PANTS[i % PANTS.Length], shoe = new Color(.12f, .10f, .09f);
            Color hair = Color.Lerp(new Color(.09f, .06f, .045f), tint, .10f), belt = new Color(.14f, .10f, .07f);
            var hips = Pivot(root, "hips", new Vector3(0, -.12f, 0));
            var torso = Pivot(root, "torso", new Vector3(0, -.12f, 0));
            // legs
            Transform[] leg = new Transform[2], knee = new Transform[2];
            for (int sd = 0; sd < 2; sd++) {
                float x = sd == 0 ? -.095f : .095f;
                leg[sd] = Pivot(root, "leg" + sd, new Vector3(x, -.12f, 0));
                Part(leg[sd], PrimitiveType.Capsule, new Vector3(0, -.21f, 0), new Vector3(.165f, .225f, .165f), jeans);
                knee[sd] = Pivot(leg[sd], "knee" + sd, new Vector3(0, -.43f, 0));
                Part(knee[sd], PrimitiveType.Capsule, new Vector3(0, -.21f, 0), new Vector3(.135f, .22f, .135f), jeans);
                Part(knee[sd], PrimitiveType.Cube, new Vector3(0, -.44f, .045f), new Vector3(.12f, .075f, .27f), shoe); // shoe
                Part(knee[sd], PrimitiveType.Cube, new Vector3(0, -.40f, -.01f), new Vector3(.115f, .08f, .13f), shoe * 1.3f);
            }
            Part(hips, PrimitiveType.Capsule, new Vector3(0, 0, 0), new Vector3(.34f, .11f, .21f), jeans); // pelvis
            Part(hips, PrimitiveType.Cube, new Vector3(0, .09f, 0), new Vector3(.32f, .04f, .205f), belt);
            // torso (local to torso pivot at hip line)
            Part(torso, PrimitiveType.Capsule, new Vector3(0, .24f, 0), new Vector3(.31f, .24f, .19f), shirt); // chest + belly (slimmer, closer to the reference build)
            Part(torso, PrimitiveType.Capsule, new Vector3(0, .40f, 0), new Vector3(.35f, .1f, .19f), shirt); // shoulder line
            Part(torso, PrimitiveType.Cube, new Vector3(0, .475f, .052f), new Vector3(.135f, .05f, .06f), shirt * .82f); // open shirt collar (reference: button-up shirt)
            Part(torso, PrimitiveType.Cube, new Vector3(0, .30f, .092f), new Vector3(.02f, .34f, .012f), shirt * .76f); // shirt placket
            Part(torso, PrimitiveType.Cylinder, new Vector3(0, .51f, 0), new Vector3(.085f, .045f, .085f), skin); // neck
            var head = Pivot(torso, "head", new Vector3(0, .54f, 0));
            Part(head, PrimitiveType.Sphere, new Vector3(0, .095f, 0), new Vector3(.175f, .215f, .20f), skin); // skull (slightly smaller, closer to the reference head-to-body ratio)
            Part(head, PrimitiveType.Sphere, new Vector3(0, .05f, .065f), new Vector3(.14f, .155f, .11f), skin * .985f); // jaw/face
            Part(head, PrimitiveType.Sphere, new Vector3(0, .135f, -.012f), new Vector3(.19f, .185f, .21f), hair); // hair cap
            Part(head, PrimitiveType.Sphere, new Vector3(0, .125f, .082f), new Vector3(.185f, .10f, .115f), hair * .95f); // fringe over the brow (reference: brown hair with a fringe)
            Part(head, PrimitiveType.Sphere, new Vector3(0, .07f, -.07f), new Vector3(.19f, .2f, .12f), hair); // back hair
            Part(head, PrimitiveType.Sphere, new Vector3(-.092f, .095f, .0f), Vector3.one * .04f, skin * .95f); // ears
            Part(head, PrimitiveType.Sphere, new Vector3(.092f, .095f, .0f), Vector3.one * .04f, skin * .95f);
            Part(head, PrimitiveType.Cube, new Vector3(0, .085f, .108f), new Vector3(.026f, .045f, .03f), skin * .93f); // nose
            Part(head, PrimitiveType.Sphere, new Vector3(-.042f, .115f, .098f), new Vector3(.022f, .018f, .012f), new Color(.08f, .06f, .05f)); // eyes
            Part(head, PrimitiveType.Sphere, new Vector3(.042f, .115f, .098f), new Vector3(.022f, .018f, .012f), new Color(.08f, .06f, .05f));
            Part(head, PrimitiveType.Cube, new Vector3(0, .043f, .1f), new Vector3(.05f, .008f, .01f), skin * .75f); // mouth
            // arms
            Transform[] arm = new Transform[2], elbow = new Transform[2];
            for (int sd = 0; sd < 2; sd++) {
                float x = sd == 0 ? -.225f : .225f;
                arm[sd] = Pivot(torso, "arm" + sd, new Vector3(x, .40f, 0));
                Part(arm[sd], PrimitiveType.Capsule, new Vector3(0, -.13f, 0), new Vector3(.105f, .15f, .105f), shirt); // sleeve
                elbow[sd] = Pivot(arm[sd], "elbow" + sd, new Vector3(0, -.28f, 0));
                Part(elbow[sd], PrimitiveType.Capsule, new Vector3(0, -.13f, 0), new Vector3(.085f, .14f, .085f), skin); // forearm
                Part(elbow[sd], PrimitiveType.Cylinder, new Vector3(0, -.02f, 0), new Vector3(.098f, .018f, .098f), shirt * .88f); // rolled shirt cuff
                Part(elbow[sd], PrimitiveType.Sphere, new Vector3(0, -.28f, 0), new Vector3(.098f, .108f, .088f), skin); // hand
            }
            // ---- Ahmed 2026-12-05 "primitive": silhouette and read-at-5-6m detail only. Everything hangs off the existing pivots, so HumanWalk is untouched. Colours/sizes are MY tuning.
            Color pack = Color.Lerp(new Color(.22f, .25f, .18f), tint, .12f), strap = new Color(.10f, .09f, .08f), leather = new Color(.30f, .20f, .12f), steel = new Color(.20f, .21f, .22f);
            Part(torso, PrimitiveType.Capsule, new Vector3(0, .27f, -.15f), new Vector3(.27f, .17f, .10f), pack);                // backpack body
            Part(torso, PrimitiveType.Cube, new Vector3(0, .42f, -.14f), new Vector3(.22f, .045f, .08f), pack * .8f);             // pack flap
            Part(torso, PrimitiveType.Cube, new Vector3(0, .12f, -.17f), new Vector3(.17f, .09f, .07f), pack * .7f);              // bedroll/pouch under the pack
            for (int sd = 0; sd < 2; sd++) {
                float sx = sd == 0 ? -.095f : .095f;
                Part(torso, PrimitiveType.Cube, new Vector3(sx, .30f, .086f), new Vector3(.036f, .34f, .02f), strap);              // chest straps
                Part(torso, PrimitiveType.Cube, new Vector3(sx * 1.55f, .43f, 0), new Vector3(.05f, .03f, .17f), strap);          // over-shoulder strap
                Part(hips, PrimitiveType.Cube, new Vector3(sx * 1.7f, .045f, .105f), new Vector3(.075f, .09f, .06f), leather);     // belt pouches
                Part(hips, PrimitiveType.Cube, new Vector3(sx * 1.7f, .09f, .105f), new Vector3(.08f, .02f, .065f), leather * .7f);
                Part(knee[sd], PrimitiveType.Cube, new Vector3(0, -.43f, .045f), new Vector3(.124f, .02f, .275f), new Color(.82f, .80f, .74f)); // pale shoe sole
                Part(elbow[sd], PrimitiveType.Cylinder, new Vector3(0, -.2f, 0), new Vector3(.092f, .03f, .092f), strap);          // wrist band
            }
            Part(hips, PrimitiveType.Sphere, new Vector3(.2f, -.03f, -.04f), Vector3.one * .095f, steel);                         // a bomb on the hip
            Part(hips, PrimitiveType.Cylinder, new Vector3(.2f, .03f, -.04f), new Vector3(.025f, .018f, .025f), strap);
            for (int sd = 0; sd < 2; sd++) { float ex = sd == 0 ? -.042f : .042f; Part(head, PrimitiveType.Sphere, new Vector3(ex, .115f, .094f), new Vector3(.034f, .026f, .012f), Color.white); } // eye whites behind the pupils
            if (i % 2 == 1) { // cap on every second fighter, so the silhouettes differ
                Color cap = Color.Lerp(new Color(.15f, .16f, .20f), tint, .5f);
                Part(head, PrimitiveType.Sphere, new Vector3(0, .165f, -.005f), new Vector3(.205f, .14f, .225f), cap);
                Part(head, PrimitiveType.Cube, new Vector3(0, .135f, .12f), new Vector3(.17f, .014f, .11f), cap * .85f);
            } else if (i % 4 == 2) { // headband
                Part(head, PrimitiveType.Cylinder, new Vector3(0, .15f, 0), new Vector3(.2f, .012f, .22f), tint * .9f);
            }
            var w = root.gameObject.AddComponent<HumanWalk>();
            w.legL = leg[0]; w.legR = leg[1]; w.kneeL = knee[0]; w.kneeR = knee[1]; w.armL = arm[0]; w.armR = arm[1]; w.elbowL = elbow[0]; w.elbowR = elbow[1]; w.torso = torso; w.head = head;
        }

        // Anime fighter, adult proportions (~1.9 tall): slim body, large eyes, styled hair.
        // Root pivot stays at y=1 (feet at local -1) so collision and respawn math are unchanged.
        void BuildFighter(Transform root, Color hair, Color outfit, Color skin) {
            Color pants = outfit * .45f, boots = outfit * .3f;
            Part(root, PrimitiveType.Capsule, new Vector3(-.13f, -.58f, 0), new Vector3(.15f, .3f, .15f), pants); // legs
            Part(root, PrimitiveType.Capsule, new Vector3(.13f, -.58f, 0), new Vector3(.15f, .3f, .15f), pants);
            Part(root, PrimitiveType.Capsule, new Vector3(0, -.38f, 0), new Vector3(.42f, .18f, .3f), pants); // pelvis
            Part(root, PrimitiveType.Cube, new Vector3(-.13f, -.93f, .04f), new Vector3(.17f, .13f, .28f), boots); // shoes
            Part(root, PrimitiveType.Cube, new Vector3(.13f, -.93f, .04f), new Vector3(.17f, .13f, .28f), boots);
            Part(root, PrimitiveType.Cube, new Vector3(-.13f, -.8f, 0), new Vector3(.19f, .07f, .3f), outfit * .38f); // boot cuffs
            Part(root, PrimitiveType.Cube, new Vector3(.13f, -.8f, 0), new Vector3(.19f, .07f, .3f), outfit * .38f);
            Part(root, PrimitiveType.Capsule, new Vector3(0, -.08f, 0), new Vector3(.5f, .3f, .32f), outfit); // torso
            Part(root, PrimitiveType.Cube, new Vector3(0, -.04f, .15f), new Vector3(.34f, .3f, .06f), outfit * .8f); // chest panel
            Part(root, PrimitiveType.Cube, new Vector3(0, .19f, .02f), new Vector3(.3f, .07f, .24f), outfit * .7f); // collar
            Part(root, PrimitiveType.Cube, new Vector3(0, -.3f, 0), new Vector3(.44f, .09f, .28f), boots); // belt
            Part(root, PrimitiveType.Cylinder, new Vector3(0, .27f, 0), new Vector3(.14f, .1f, .14f), skin); // neck
            Part(root, PrimitiveType.Capsule, new Vector3(-.33f, .06f, 0), new Vector3(.13f, .15f, .13f), outfit); // sleeves
            Part(root, PrimitiveType.Capsule, new Vector3(.33f, .06f, 0), new Vector3(.13f, .15f, .13f), outfit);
            Part(root, PrimitiveType.Capsule, new Vector3(-.35f, -.17f, .02f), new Vector3(.11f, .15f, .11f), skin); // forearms
            Part(root, PrimitiveType.Capsule, new Vector3(.35f, -.17f, .02f), new Vector3(.11f, .15f, .11f), skin);
            Part(root, PrimitiveType.Sphere, new Vector3(-.36f, -.36f, .03f), Vector3.one * .13f, skin); // hands
            Part(root, PrimitiveType.Sphere, new Vector3(.36f, -.36f, .03f), Vector3.one * .13f, skin);
            Part(root, PrimitiveType.Sphere, new Vector3(-.31f, .16f, 0), Vector3.one * .2f, outfit); // shoulders
            Part(root, PrimitiveType.Sphere, new Vector3(.31f, .16f, 0), Vector3.one * .2f, outfit);
            Part(root, PrimitiveType.Sphere, new Vector3(0, .52f, 0), Vector3.one * .42f, skin); // head
            Part(root, PrimitiveType.Sphere, new Vector3(-.21f, .52f, 0), Vector3.one * .07f, skin); // ears
            Part(root, PrimitiveType.Sphere, new Vector3(.21f, .52f, 0), Vector3.one * .07f, skin);
            Part(root, PrimitiveType.Cube, new Vector3(0, .47f, .21f), new Vector3(.045f, .07f, .05f), skin * .93f); // nose
            Part(root, PrimitiveType.Cube, new Vector3(-.2f, .44f, .02f), new Vector3(.07f, .32f, .1f), hair); // side hair
            Part(root, PrimitiveType.Cube, new Vector3(.2f, .44f, .02f), new Vector3(.07f, .32f, .1f), hair);
            Part(root, PrimitiveType.Sphere, new Vector3(0, .64f, -.04f), new Vector3(.46f, .44f, .46f), hair); // hair cap
            Part(root, PrimitiveType.Cube, new Vector3(0, .42f, -.2f), new Vector3(.34f, .48f, .12f), hair); // back hair
            for (int s = -1; s <= 1; s++) { // bangs
                var bang = Part(root, PrimitiveType.Cube, new Vector3(s * .13f, .66f, .16f), new Vector3(.15f, .2f, .08f), hair);
                bang.transform.localRotation = Quaternion.Euler(-18f, 0, s * -12f);
            }
            for (int s = -1; s <= 1; s += 2) { // top spikes
                var spike = Part(root, PrimitiveType.Cube, new Vector3(s * .1f, .82f, -.04f), new Vector3(.09f, .22f, .09f), hair);
                spike.transform.localRotation = Quaternion.Euler(0, 0, s * -30f);
            }
            Part(root, PrimitiveType.Sphere, new Vector3(-.1f, .52f, .16f), Vector3.one * .13f, Color.white); // eyes
            Part(root, PrimitiveType.Sphere, new Vector3(.1f, .52f, .16f), Vector3.one * .13f, Color.white);
            Color iris = Color.Lerp(hair, Color.white, .25f);
            Part(root, PrimitiveType.Sphere, new Vector3(-.1f, .52f, .21f), Vector3.one * .075f, iris); // irises
            Part(root, PrimitiveType.Sphere, new Vector3(.1f, .52f, .21f), Vector3.one * .075f, iris);
            Part(root, PrimitiveType.Sphere, new Vector3(-.1f, .52f, .24f), Vector3.one * .04f, new Color(.08f, .07f, .1f)); // pupils
            Part(root, PrimitiveType.Sphere, new Vector3(.1f, .52f, .24f), Vector3.one * .04f, new Color(.08f, .07f, .1f));
            Part(root, PrimitiveType.Cube, new Vector3(-.1f, .63f, .18f), new Vector3(.1f, .025f, .03f), hair); // brows
            Part(root, PrimitiveType.Cube, new Vector3(.1f, .63f, .18f), new Vector3(.1f, .025f, .03f), hair);
            Part(root, PrimitiveType.Cube, new Vector3(0, .4f, .19f), new Vector3(.07f, .02f, .02f), skin * .8f); // mouth
        }

        float Rng() => (float)rng.NextDouble();

        // Fighter visuals + crown, no sim state. Used by StartMatch and by client-side views.
        Entity SpawnFighterVisual(string name, int i, Vector3 pos) {
            var go = new GameObject(name);
            go.transform.position = pos;
            // Every fighter gets the rigged character by default; ?model=proc forces the old primitive body for comparison.
            bool procBody = (Application.absoluteURL ?? "").Contains("model=proc");
            if (procBody || !BuildCharacter(go.transform, i)) BuildHumanFighter(go.transform, i); // procedural body only as a fallback
            var crown = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crown.transform.SetParent(go.transform);
            crown.transform.localPosition = new Vector3(0, .78f, 0); // feet sit at root-1, fighters are 1.75 tall -> head top ~= root+0.75
            crown.transform.localScale = new Vector3(.3f, .14f, .3f);
            crown.GetComponent<Renderer>().material = Mat(new Color(1f, .85f, .3f));
            Destroy(crown.GetComponent<Collider>());
            crown.SetActive(false);
            var ent = new Entity { name = name, go = go, crown = crown };
            ent.rends = go.GetComponentsInChildren<Renderer>();
            return ent;
        }

        void StartMatch(string style) {
            {   // showcase hooks: ?show=1 stands the player on open sand facing the camera, ?hud=0 hides the overlay
                string absQ = Application.absoluteURL ?? "";
                showMode = absQ.Contains("show=1"); hudOff = absQ.Contains("hud=0");
            }
            if (clientUrl != null && !SERVER) { // client mode: join the remote match instead of simulating
                pendingJoin = JsonUtility.ToJson(new Net.JoinMsg { name = "YOU", style = style });
                Net.NetClient.Connect(clientUrl);
                phase = "wait";
                return;
            }
            var styles = Rules.STYLES;
            core = new MatchCore(NAMES.Select((n, i) => ("p" + i, n, i == 0 ? style : styles[rng.Next(3)])));
            LoadProgress();
            ApplySkill();
            for (int i = 0; i < 8; i++) {
                float a = i / 8f * Mathf.PI * 2;
                if ((ShowcaseTree() || showMode) && i > 0) break; // showcase: only the local player
                var e = SpawnFighterVisual(NAMES[i], i, showMode ? new Vector3(0f, 1f, 31f) : (ShowcaseTree() ? new Vector3(0f, 1f, -9f) : new Vector3(Mathf.Cos(a) * 26, 1f, Mathf.Sin(a) * 26)));
                e.id = "p" + i; e.style = i == 0 ? style : core.ById("p" + i).style; e.isBot = i != 0;
                if (e.isBot) e.brain = new BotBrain(e.id, 42 + i * 7);
                ents.Add(e);
            }
            camYaw = showMode ? 0f : (ShowcaseTree() ? Mathf.PI : Mathf.Atan2(ents[0].pos.x, ents[0].pos.z)); // spawn facing the island centre so the jungle fills the first view (Ahmed: no bare green slope)
            try { if (Application.absoluteURL != null && Application.absoluteURL.Contains("seaview=1")) camYaw += Mathf.PI; } catch { } // test hook: face the sea
            try { // test hooks for framing the coast from the cloud browser: ?coast=1 stands the player on the sand ring, ?yaw=<degrees> aims the camera
                string abs = Application.absoluteURL ?? "";
                if (abs.Contains("coast=1")) { var cp = ents[0].pos; cp.x = 0f; cp.z = 32.5f; cp.y = GroundH(0f, 32.5f) + 1f; ents[0].pos = cp; }
                int ci = abs.IndexOf("cam=");
                if (ci >= 0) {
                    int ce = abs.IndexOf('&', ci);
                    string cs = abs.Substring(ci + 4, (ce < 0 ? abs.Length : ce) - ci - 4);
                    if (float.TryParse(cs, out float cv) && cv > 0f) camMult = cv;
                }
                int yi = abs.IndexOf("yaw=");
                if (yi >= 0) {
                    int ye = abs.IndexOf('&', yi);
                    string ys = abs.Substring(yi + 4, (ye < 0 ? abs.Length : ye) - yi - 4);
                    if (float.TryParse(ys, out float yv)) camYaw = yv * Mathf.Deg2Rad;
                }
            } catch { }
            Banner("STYLES LOCKED IN - GO");
            phase = "play";
            try { craftHook = Application.absoluteURL != null && Application.absoluteURL.Contains("craft=1"); } catch { craftHook = false; }
        }

        void Banner(string s) { banner = s; bannerT = 2.4f; }
        void Banner(string s, float dur) { banner = s; bannerT = dur; } // long banners for events the player must not miss
        void Feed(string s) { feed.Insert(0, s); if (feed.Count > 5) feed.RemoveAt(5); if (SERVER || roomHost) netFeed.Add(s); }

        static readonly Dictionary<string, Color> BIM_COLOR = new() {
            { "timer", new Color(.27f, .29f, .33f) }, { "cracker", new Color(.76f, .23f, .18f) },
            { "homing", new Color(.25f, .5f, 1f) }, { "flame", new Color(1f, .5f, .1f) }, { "placed", new Color(.2f, .2f, .22f) },
        };

        void ThrowBim(Entity e, string type, Vector3 dir) {
            Sfx("whoosh", e.pos, e.id == "p0" ? .8f : .6f, .92f + (float)rng.NextDouble() * .16f); 
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.localScale = Vector3.one * .55f;
            go.transform.position = e.pos + Vector3.up * 1.6f;
            go.GetComponent<Renderer>().material = Mat(BIM_COLOR[type]);
            Destroy(go.GetComponent<Collider>());
            { var fa = go.AddComponent<AudioSource>(); fa.clip = Clip("fuse"); fa.loop = true; fa.spatialBlend = 1f; fa.rolloffMode = AudioRolloffMode.Linear; fa.minDistance = 2f; fa.maxDistance = 28f; fa.volume = .55f; fa.pitch = .95f + (float)rng.NextDouble() * .1f; if (fa.clip != null) fa.Play(); } // looping fuse hiss rides the bomb
            if (type == "homing") { // original: drone-like white/black sphere with a green light (graphic01)
                go.GetComponent<Renderer>().material = Mat(new Color(.12f, .12f, .14f));
                var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cap.transform.SetParent(go.transform, false);
                cap.transform.localPosition = new Vector3(0, .38f, 0);
                cap.transform.localScale = new Vector3(.82f, .55f, .82f);
                cap.GetComponent<Renderer>().material = Mat(new Color(.93f, .93f, .95f));
                Destroy(cap.GetComponent<Collider>());
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                lamp.transform.SetParent(go.transform, false);
                lamp.transform.localPosition = new Vector3(0, 0, -.52f);
                lamp.transform.localScale = Vector3.one * .3f;
                lamp.GetComponent<Renderer>().material = Mat(new Color(.3f, 1f, .45f));
                Destroy(lamp.GetComponent<Collider>());
            }
            dir.y = 0; dir.Normalize();
            float fuse = type == "timer" ? (e.id == "p0" ? timerFuse : TIMER_FUSE) : type == "flame" ? 2f : type == "homing" ? 5f : float.MaxValue; // flame/homing fuses MP
            Entity lockOn = null;
            if (type == "homing") { // lock-on: nearest enemy in a forward cone (spec: Homing = lock-on)
                float bd = 30f;
                foreach (var en in ents) {
                    if (!en.alive || en.id == e.id) continue;
                    var to = en.pos - e.pos; to.y = 0;
                    float d = to.magnitude;
                    if (d < bd && Vector3.Angle(dir, to) < 75f) { bd = d; lockOn = en; }
                }
            }
            var animDriver = e.go.GetComponentInChildren<CharAnimDriverMecanim>();
            if (animDriver != null && animDriver.animator != null) animDriver.animator.SetTrigger("Throw");
            bims.Add(new LiveBim { type = type, owner = e.id, go = go, pos = go.transform.position, vel = dir * THROW_V + Vector3.up * THROW_UP, fuse = fuse, target = lockOn });
        }

        void PlaceMine(Entity e) { // Placed BIM: proximity mine (spec VERIFIED, values MP)
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.localScale = Vector3.one * .4f;
            go.transform.position = e.pos + Vector3.up * .25f - e.go.transform.forward * .5f;
            go.GetComponent<Renderer>().material = Mat(BIM_COLOR["placed"]);
            Destroy(go.GetComponent<Collider>());
            bims.Add(new LiveBim { type = "placed", owner = e.id, go = go, pos = go.transform.position, vel = Vector3.zero, fuse = 30f, placed = true, arm = 1f });
        }

        void SpawnFlameField(LiveBim b) { // Flame BIM: cross-shaped 5-tile DoT field, 10s (spec VERIFIED cross + duration)
            var f = new FlameField { owner = b.owner, center = b.pos, expires = core.time + 10f };
            foreach (var off in new[] { Vector3.zero, new Vector3(2.6f, 0, 0), new Vector3(-2.6f, 0, 0), new Vector3(0, 0, 2.6f), new Vector3(0, 0, -2.6f) }) {
                var v = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                v.transform.position = new Vector3(b.pos.x + off.x, .45f, b.pos.z + off.z);
                v.transform.localScale = new Vector3(2.6f, .8f, 2.6f);
                v.GetComponent<Renderer>().material = Mat(new Color(1f, .42f, .08f));
                Destroy(v.GetComponent<Collider>());
                f.visuals.Add(v);
            }
            flames.Add(f);
        }

        void Explode(LiveBim b) {
            b.fuse = -1; // marks dead
            Destroy(b.go);
            Sfx(b.type == "homing" || b.type == "placed" ? "boom_big" : (rng.Next(2) == 0 ? "boom_a" : "boom_b"), b.pos, 1f, .9f + (float)rng.NextDouble() * .2f);
            {   // original: the whole screen washes orange when a blast goes off near you
                float bd = ents.Count > 0 ? Vector3.Distance(b.pos, ents[0].pos) : 99f;
                if (bd < 16f) blastOrangeT = Mathf.Max(blastOrangeT, Mathf.Clamp01(1.15f - bd / 16f));
                if (bd < 22f) Kick(1.25f - bd / 18f);
            }
            // layered fireball: hot core + orange body + red outer wall (footage f019: big flame walls, not a single sphere)
            void Flash(Vector3 p, Color c, float s) {
                var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                f.transform.position = p;
                f.GetComponent<Renderer>().material = Mat(c);
                Destroy(f.GetComponent<Collider>());
                flashes.Add((f, 0, s));
            }
            Flash(b.pos + Vector3.up * .4f, new Color(1f, .9f, .5f), .8f);
            Flash(b.pos, new Color(1f, .55f, .12f), 1.2f);
            Flash(b.pos + Vector3.up * .9f, new Color(1f, .3f, .06f), 1.5f);
            if (b.type != "flame") { // dirt/debris chunks + lingering smoke column (graphic04: fireball with flying dirt)
                Flash(b.pos + Vector3.up * .15f, new Color(.45f, .32f, .18f), 1.9f); // dirt burst hugging the ground
                for (int i = 0; i < 12; i++) {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2, sp = 4f + (float)rng.NextDouble() * 8f;
                    float sc2 = .12f + (float)rng.NextDouble() * .22f;
                    var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    d.transform.position = b.pos + Vector3.up * .3f;
                    d.transform.localScale = Vector3.one * sc2;
                    d.GetComponent<Renderer>().material = Mat(rng.NextDouble() < .5 ? new Color(.24f, .16f, .1f) : new Color(.38f, .28f, .17f));
                    Destroy(d.GetComponent<Collider>());
                    parts.Add(new Fx { go = d, vel = new Vector3(Mathf.Cos(a) * sp, 5f + (float)rng.NextDouble() * 8f, Mathf.Sin(a) * sp), spin = new Vector3((float)rng.NextDouble() * 500 - 250, (float)rng.NextDouble() * 500 - 250, (float)rng.NextDouble() * 200 - 100), life = .5f + (float)rng.NextDouble() * .35f, s0 = sc2 });
                }
                for (int i = 0; i < 6; i++) {
                    float a2 = (float)rng.NextDouble() * Mathf.PI * 2, rr = (float)rng.NextDouble() * .9f;
                    float ss = .9f + (float)rng.NextDouble() * .8f, gg = .26f + (float)rng.NextDouble() * .12f;
                    var s2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    s2.transform.position = b.pos + new Vector3(Mathf.Cos(a2) * rr, .6f + i * .3f, Mathf.Sin(a2) * rr);
                    s2.transform.localScale = Vector3.one * ss;
                    s2.GetComponent<Renderer>().material = MatT(new Color(gg, gg * .95f, gg * .9f, .5f));
                    Destroy(s2.GetComponent<Collider>());
                    parts.Add(new Fx { go = s2, life = 1.1f + (float)rng.NextDouble() * .5f, s0 = ss, smoke = true, rise = 1.4f + (float)rng.NextDouble() * 1.2f, a0 = .5f });
                }
            }
            float dmg0 = b.type switch { "timer" => (b.owner == "p0" ? timerDmg : EXP_DMG), "homing" => 46f, "placed" => 55f, "flame" => 18f, _ => CRACKER_DMG }; // specials MP
            foreach (var e in ents) {
                if (!e.alive) continue;
                float d = Vector3.Distance(e.pos + Vector3.up * .8f, b.pos);
                if (d > EXP_RADIUS) continue;
                float dmg = dmg0 * (1 - d / EXP_RADIUS) + 8;
                if (e.id == b.owner) dmg *= .5f;
                Hurt(e, dmg, b.owner, b.type);
            }
            if (b.type == "flame") SpawnFlameField(b);
        }

        void Hurt(Entity e, float dmg, string attackerId, string via, bool awardCdata = true) {
            if (e.dodgeT > 0) { // dodge i-frames (spec STRONGLY SUPPORTED: dodge has invincibility frames; window is MP tuning)
                if (dmg >= 20) { var da = ents.Find(x => x.id == attackerId); Feed(e.name + " dodged " + (da != null ? da.name + "'s" : "the") + " blast"); }
                return;
            }
            if (e.kdT > 0) dmg *= 2f; // confirm-kill punish: hits on a downed fighter deal double (spec STRONGLY SUPPORTED; multiplier MP)
            e.hp -= dmg;
            if (e.id == "p0") { Sfx("hurt" + rng.Next(3), e.pos, .9f, .95f + (float)rng.NextDouble() * .1f); Kick(.35f + dmg / 120f); }
            else if (ents.Count > 0 && Vector3.Distance(e.pos, ents[0].pos) < 20f) Sfx("hurt" + rng.Next(3), e.pos, .6f, .9f + (float)rng.NextDouble() * .2f);
            if (e.id == "p0") { // footage f019: red vignette on damage; damage interrupts channels
                hurtFlashT = Mathf.Min(1f, hurtFlashT + .3f + dmg / 90f);
                CancelChannel("INTERRUPTED");
            }
            if (awardCdata && attackerId != e.id) {
                core.AddCdata(attackerId, HIT_CDATA);
               
            }
            if (e.hp <= 0) {
                bool chipStolen = core.ById(e.id) != null && core.ById(e.id).chips > Rules.MIN_CHIPS;
                e.alive = false; e.go.SetActive(false);
                killVia[e.id] = via;
                core.Kill(attackerId, e.id);
                Sfx("death" + rng.Next(2), e.pos, e.id == "p0" ? 1f : .7f, .95f);
                if (attackerId == "p0" || e.id == "p0") Sfx("boom_big", e.pos + Vector3.up, .8f, .65f);
                if (attackerId == "p0" && e.id != "p0") { Kick(.9f); slowT = KILL_SLOWMO_TIME; Time.timeScale = KILL_SLOWMO; }
                if (e.id == "p0") { Kick(1f); slowT = KILL_SLOWMO_TIME * 1.6f; Time.timeScale = KILL_SLOWMO; }
               
            } else if (dmg >= 45 && e.kdT <= 0) { // heavy hit knocks down (spec STRONGLY SUPPORTED; threshold/duration MP)
                e.kdT = 1.6f;
                e.channel = 0;
                var ka = ents.Find(x => x.id == attackerId);
                Feed((ka != null ? ka.name : "???") + " knocked down " + e.name);
            }
        }

        void SpawnCrate() {
            if (crate != null) return; // one drop at a time: a second drop used to overwrite the first and leak it
            crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.transform.localScale = Vector3.one * 2.4f;
            crate.transform.position = new Vector3((Rng() - .5f) * (ARENA - 16), 34f, (Rng() - .5f) * (ARENA - 16));
            crate.GetComponent<Renderer>().sharedMaterial = SupplyMat();
            Destroy(crate.GetComponent<Collider>());
            CrateDetail();
            crateLanded = false;
            chute = BuildChute(); chute.transform.localScale = Vector3.one * 1.6f;
            chute.transform.position = crate.transform.position + Vector3.up * 4.2f;
            Banner("SUPPLY DROP INBOUND");
            Feed("SUPPLY DROP INBOUND");
        }

        // Detail on the drop crate, plus the two visibility aids. Local units: the crate root is scaled 2.4, so 1 local unit = 2.4 m.
        void CrateDetail() {
            void Piece(Vector3 lp, Vector3 ls, Color c) {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.transform.SetParent(crate.transform, false);
                g.transform.localPosition = lp; g.transform.localScale = ls;
                g.GetComponent<Renderer>().sharedMaterial = MatW(c);
                Destroy(g.GetComponent<Collider>());
            }
            var dark = new Color(.22f, .2f, .17f);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                Piece(new Vector3(sx * .455f, 0f, sz * .455f), new Vector3(.09f, 1.02f, .09f), dark); // corner posts
            Piece(new Vector3(0f, .5f, 0f), new Vector3(1.03f, .07f, 1.03f), new Color(.3f, .27f, .2f)); // lid frame
            Piece(new Vector3(0f, .55f, 0f), new Vector3(.66f, .03f, .05f), new Color(.88f, .88f, .82f));  // lid seam
            for (int sx = -1; sx <= 1; sx += 2)
                Piece(new Vector3(sx * .3f, -.47f, 0f), new Vector3(.16f, .12f, 1.02f), dark);          // skids
            // translucent gold column: a landed crate is findable across the arena (MY tuning: 16 m tall, faint)
            crateBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            crateBeam.name = "crateBeam";
            crateBeam.transform.localScale = new Vector3(.55f, 9f, .55f);
            crateBeam.GetComponent<Renderer>().material = MatT(new Color(1f, .9f, .45f, .2f));
            Destroy(crateBeam.GetComponent<Collider>());
            // pulsing beacon on the lid
            crateBeacon = new GameObject("crateBeacon");
            var bm = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bm.transform.SetParent(crateBeacon.transform, false);
            bm.transform.localScale = Vector3.one * .55f;
            bm.GetComponent<Renderer>().material = Mat(new Color(1f, .93f, .55f));
            Destroy(bm.GetComponent<Collider>());
        }

        void DestroyCrate() {
            if (crate != null) Destroy(crate);
            if (crateBeam != null) Destroy(crateBeam);
            if (crateBeacon != null) Destroy(crateBeacon);
            if (chute != null) Destroy(chute);
            crate = null; crateBeam = null; crateBeacon = null; chute = null;
        }

        GameObject BuildChute() { // red/white round parachute (graphic02; seen mid-drop in v1_t150)
            var root = new GameObject("chute");
            void Dome(Color c, float sx, float sy, float y) {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.transform.SetParent(root.transform, false);
                s.transform.localPosition = Vector3.up * y;
                s.transform.localScale = new Vector3(sx, sy, sx);
                s.GetComponent<Renderer>().material = Mat(c);
                Destroy(s.GetComponent<Collider>());
            }
            Dome(new Color(.78f, .12f, .1f), 3.2f, 1.15f, 0);   // red rim band
            Dome(new Color(.93f, .91f, .87f), 2.35f, 1.0f, .45f); // white mid band
            Dome(new Color(.78f, .12f, .1f), 1.35f, .85f, .9f);   // red cap
            for (int i = 0; i < 4; i++) { // suspension lines
                float a = i * Mathf.PI * .5f + Mathf.PI * .25f;
                var l = GameObject.CreatePrimitive(PrimitiveType.Cube);
                l.transform.SetParent(root.transform, false);
                l.transform.localPosition = new Vector3(Mathf.Cos(a) * .7f, -1.5f, Mathf.Sin(a) * .7f);
                l.transform.localScale = new Vector3(.05f, 2.4f, .05f);
                l.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 16f, 0, -Mathf.Cos(a) * 16f);
                l.GetComponent<Renderer>().material = Mat(new Color(.92f, .92f, .9f));
                Destroy(l.GetComponent<Collider>());
            }
            return root;
        }

        // Per-instance proof that the visible rock or tree has a solid footprint: for every placed instance, is there an
        // obstacle box covering the centre of what the renderer actually draws? Counted, not assumed (Ahmed 2026-12-05).
        void AuditColliders() {
            int rTot = 0, rOk = 0, tTot = 0, tOk = 0;
            float rWorst = 0f, tWorst = 0f;
            foreach (var (go, kind) in natureProps) {
                if (go == null) continue;
                var b = WorldBounds(go);
                float cx = b.center.x, cz = b.center.z;
                float gap = 99f;
                foreach (var o in obstacles) {
                    float dx = Mathf.Abs(cx - o.center.x) - o.extents.x;
                    float dz = Mathf.Abs(cz - o.center.z) - o.extents.z;
                    gap = Mathf.Min(gap, Mathf.Max(dx, dz));
                }
                bool covered = gap <= 0f;
                if (kind == "rock") { rTot++; if (covered) rOk++; else rWorst = Mathf.Max(rWorst, gap); }
                else { tTot++; if (covered) tOk++; else tWorst = Mathf.Max(tWorst, gap); }
            }
            Debug.Log("COLLIDER_AUDIT rocks=" + rTot + " rocksSolid=" + rOk + " rocksNotSolid=" + (rTot - rOk) + " worstRockGap=" + rWorst.ToString("F2") +
                      " trees=" + tTot + " treesSolid=" + tOk + " treesNotSolid=" + (tTot - tOk) + " worstTreeGap=" + tWorst.ToString("F2") +
                      " obstacleBoxes=" + obstacles.Count);
        }

        void Collide(Entity e) {
            var p = e.pos;
            p.x = Mathf.Clamp(p.x, -HALF + 1, HALF - 1);
            p.z = Mathf.Clamp(p.z, -HALF + 1, HALF - 1);
            // Ahmed 2026-12-05: he walks through rocks. e.pos.y is the capsule centre, a full metre above the floor, and the old
            // test compared that +1 against the obstacle top - so every rock shorter than 1 m (most of the waist-high cover)
            // failed the test and was never solid. Test the feet, not the centre.
            float feet = p.y - 1f;
            foreach (var o in obstacles) {
                if (feet - GroundH(o.center.x, o.center.z) < o.max.y && Mathf.Abs(p.x - o.center.x) < o.extents.x && Mathf.Abs(p.z - o.center.z) < o.extents.z) {
                    float dx = p.x - o.center.x, dz = p.z - o.center.z;
                    if (Mathf.Abs(dx) / o.extents.x > Mathf.Abs(dz) / o.extents.z) p.x = o.center.x + Mathf.Sign(dx) * o.extents.x;
                    else p.z = o.center.z + Mathf.Sign(dz) * o.extents.z;
                }
            }
            e.pos = p;
        }

        void Step(float dt) {
            core.Tick(dt);
            core.TickRespawns(dt);
            for (int ei = 0; ei < ents.Count; ei++) {
                var e2 = ents[ei]; var ps2 = core.ById(e2.id);
                if (ps2 != null && ps2.alive && !e2.alive) { // original: back in after ~8s, -1 chip already taken
                    float ra = ei * 45f * Mathf.Deg2Rad;
                    var rp = new Vector3(Mathf.Cos(ra) * 26f, 1f, Mathf.Sin(ra) * 26f);
                    rp.y = GroundH(rp.x, rp.z) + 1f;
                    e2.alive = true; e2.hp = 100f; e2.vel = Vector3.zero; e2.kdT = 0f; e2.channel = 0; e2.pos = rp;
                    if (e2.go != null) { e2.go.SetActive(true); e2.go.transform.position = rp; }
                    if (e2.id == "p0") Banner("BACK IN");
                }
            }
            // drain events
            for (; eventCursor < core.events.Count; eventCursor++) {
                var ev = core.events[eventCursor];
                if (ev.type == "kill") {
                    string k = ev.a == null ? "-" : ents.Find(x => x.id == ev.a)?.name ?? ev.a;
                    string via = killVia.TryGetValue(ev.b, out var vv) ? vv : null;
                    Feed($"{k} BOOM {ents.Find(x => x.id == ev.b)?.name ?? ev.b}" + (via != null ? $" ({via.ToUpper()})" : "") + (ev.n > 0 ? " +1 chip" : ""));
                } else if (ev.type == "craft") { if (ev.a == "p0") Feed($"{ents.Find(x => x.id == ev.a)?.name ?? ev.a} crafted {ev.s.ToUpper()}"); } // bots crafting stays off the feed: it stacked banners over the screen
                else if (ev.type == "supply") SpawnCrate();
                else if (ev.type == "convert" && ev.a == "p0") Banner($"CONVERTED +{ev.n} CHIP" + (ev.n > 1 ? "S" : ""));
            }

            if (crate != null) {
                if (crateBeam != null) crateBeam.transform.position = crate.transform.position + Vector3.up * 8f;
                if (crateBeacon != null) {
                    crateBeacon.transform.position = crate.transform.position + Vector3.up * 1.55f;
                    crateBeacon.transform.localScale = Vector3.one * (.8f + .35f * Mathf.Sin(core.time * 4f));
                }
                if (!crateLanded) { // parachute descent: slow fall with a gentle sway, chute follows above
                    var cp = crate.transform.position;
                    cp.y -= 3.2f * dt;
                    cp.x += Mathf.Sin(core.time * 1.6f) * dt * .7f;
                    float cg = GroundH(cp.x, cp.z) + 1.2f;
                    if (cp.y <= cg) { cp.y = cg; crateLanded = true; Destroy(chute); chute = null; Banner("SUPPLY DROP LANDED", 4.5f); Feed("SUPPLY DROP LANDED"); }
                    crate.transform.position = cp;
                    if (chute != null) chute.transform.position = cp + Vector3.up * 4.2f;
                }
                if (crateLanded) foreach (var e in ents) {
                    // VERIFIED style focus: Tracker collects supplies faster -> wider claim radius (value MP)
                    if (!e.alive || Vector3.Distance(e.pos, crate.transform.position) >= (e.style == "tracker" ? 3.6f : 2.6f)) continue;
                    if (e.id == "p0") { // footage f053: supply collection is a channel (物資回収中) with cancel
                        if (chanType == null) StartChannel("supply");
                    } else { ClaimCrate(e); break; } // bots claim without the player-facing channel UI
                }
            }

            // channel progression for the local player (convert at tower / craft / supply collection)
            if (chanType != null) {
                chanT -= dt;
                if (chanType == "supply" && crate == null) CancelChannel(); // a bot took it first
                else if (chanT <= 0) {
                    string ct = chanType, arg = chanArg;
                    chanType = null;
                    if (ct == "convert") core.Convert("p0");
                    else if (ct == "craft") { core.Craft("p0", arg); if (ents.Count > 0) { Sfx("pickup", ents[0].pos, .6f, 1.1f); } }
                    else if (ct == "supply" && crate != null) ClaimCrate(ents[0]);
                }
            }

            // radar wave (spec: radar tap emits a wave that reveals enemies; Tracker resists)
            radarCd = Mathf.Max(0, radarCd - dt);
            if (waveT >= 0) {
                waveT += dt;
                float wr = waveT / 1.6f * waveMaxR; // wave radius grows over 1.6s (MP)
                foreach (var e in ents) {
                    if (e.id == "p0" || !e.alive) continue;
                    // rule: the wave only catches players who are actually moving; standing still stays hidden
                    if (Vector3.Distance(e.pos, ents[0].pos) <= wr && e.vel.magnitude > .8f)
                        revealed[e.id] = core.time + (e.style == "tracker" ? radarReveal * .5f : radarReveal); // Tracker presence-vanish (VERIFIED)
                }
                if (waveT > 1.6f) waveT = -1;
            }
            foreach (var e in ents) { // revealed players show as a green see-through silhouette, then go back to normal
                if (e.id == "p0") continue;
                bool on = e.alive && revealed.TryGetValue(e.id, out float ru3) && core.time < ru3;
                ApplyGhost(e, on);
            }
            if (craftHook && !craftDone && core.time > 1.5f) { craftDone = true; core.AddMaterial("p0", 5); ents[0].sel = 1; CraftSelected(); bannerT = 30f; } // ?craft=1 test hook: hold the banner so it survives a slow frame rate
            if (waveGo != null) { // animate the world-space golden ring with the wave
                float f = waveT >= 0 ? waveT / 1.6f : 1f;
                if (f >= 1f) { Destroy(waveGo); waveGo = null; }
                else {
                    float r = Mathf.Lerp(2f, waveMaxR, f);
                    waveGo.transform.localScale = new Vector3(r, 1f, r);
                    var wc = waveMat.color; wc.a = .85f * (1f - f * f); waveMat.color = wc;
                }
            }

            var ctx = new WorldCtx { core = core, entities = ents, liveBims = bims.Where(b => b.fuse > 0).ToList(), pickups = pickups, towerPos = towerPos };
            foreach (var e in ents) {
                var st = core.ById(e.id);
                if (!e.alive) continue; // PERMADEATH (Ahmed 2026-12-03): eliminated players stay down and spectate to match end

                Vector3 move = Vector3.zero; bool jump = false, dodge = false;
                if (e.isBot) {
                    var o = e.brain.Think(dt, e, ctx);
                    move = o.move; jump = o.jump; dodge = o.dodge;
                    if (o.convert) core.Convert(e.id);
                    if (o.craft != null) core.Craft(e.id, o.craft);
                    if (o.throwType != null && e.throwCd <= 0 && core.ConsumeBim(e.id, o.throwType)) {
                        if (o.throwType == "placed") PlaceMine(e); else ThrowBim(e, o.throwType, o.throwDir);
                        e.throwCd = e.style == "finder" ? .9f : 1.2f; // VERIFIED style focus: Finder throw boost (value MP)
                    }
                } else {
                    HumanCmd h = e.netDriven ? e.netCmd : SampleLocalInput();
                    if (e.netDriven) { e.netCmd.throwNow = false; e.netCmd.craft = false; e.netCmd.radar = false; e.netCmd.sel = -1; } // one-shots consumed
                    move = h.move; jump = h.jump; dodge = h.dodge;
                    if (h.throwNow && e.throwCd <= 0) {
                        string t = BIM_TYPES[e.sel];
                        if (core.ConsumeBim(e.id, t)) {
                            if (t == "placed") PlaceMine(e);
                            else if (e.id == "p0" && !e.netDriven) { ThrowBim(e, t, new Vector3(-Mathf.Sin(h.aimYaw), 0, -Mathf.Cos(h.aimYaw))); Sfx("whoosh", e.pos, .5f, 1.25f); recoverT = RECOVER; }
                            else ThrowBim(e, t, new Vector3(-Mathf.Sin(h.aimYaw), 0, -Mathf.Cos(h.aimYaw)));
                            e.throwCd = e.style == "finder" ? .6f : .8f; // Finder throw boost (MP)
                        }
                    }
                    if (h.sel >= 0 && h.sel < BIM_TYPES.Length) e.sel = h.sel;
                    if (h.craft && e.sel >= 1) { // sel 0 = Timer (starting BIM, not crafted)
                        if (e.netDriven) core.Craft(e.id, BIM_TYPES[e.sel]);
                        else if (chanType == null && core.ById(e.id).materials >= core.RecipeCost(e.id, BIM_TYPES[e.sel]))
                            StartChannel("craft", BIM_TYPES[e.sel]); // footage f022: crafting is a channel (BIM合成中) with cancel
                    }
                    if (h.radar) FireRadar();
                    // channeling locks actions; any action input cancels the channel (footage: CANCEL radial / interrupted by acting)
                    if (e.id == "p0" && !e.netDriven && chanType != null) {
                        if (h.move.sqrMagnitude > .04f || h.jump || h.dodge || h.throwNow) CancelChannel("CANCELLED");
                        h.jump = h.dodge = h.throwNow = false;
                    }
                }
                wantThrow = wantJump = wantDodge = false;

                if (e.kdT > 0) { e.kdT -= dt; move = Vector3.zero; jump = dodge = false; } // knocked down: can't act until up
                if (dodge && e.dodgeCd <= 0) {
                    e.dodgeT = .35f;
                    e.dodgeCd = (e.style == "walker" ? 1.6f : 2.2f) * (e.id == "p0" && eqSkill == 3 ? .8f : 1f); // Walker stamina focus (VERIFIED) + skill (MP)
                }
                e.dodgeT = Mathf.Max(0, e.dodgeT - dt); e.dodgeCd -= dt; e.throwCd -= dt;

                float spd = BASE_SPEED * STYLE_SPEED[e.style] * (e.dodgeT > 0 ? 2.2f : 1);
                if (e.id == "p0" && !e.netDriven) {
                    if (AimHeld()) { aimHoldT += dt; spd *= THROW_SLOW; if (aimHoldT >= AIM_MAX && throwFinger != -1) { throwFinger = -1; wantThrow = true; } } // aiming slows you; the cap auto-throws
                    else aimHoldT = 0;
                    if (recoverT > 0) { recoverT -= dt; spd *= Mathf.Lerp(1f, THROW_SLOW, Mathf.Clamp01(recoverT / RECOVER)); }
                }
                if (e.id == "p0") { // stamina (original): drains while moving, slows when empty, refills standing still
                    float mm = new Vector2(move.x, move.z).magnitude;
                    stam = Mathf.Clamp01(stam + (mm > .12f ? -dt * .035f : dt * .20f)); // Ahmed 2026-12-05: the old .085 drained the bar in 12 s, so most of a match ran at the slow penalty and the stick felt heavy
                    if (stam <= 0f) spd *= .85f; // gentler penalty: .65 read as the character refusing to move
                    e.stam = stam; // mirror onto the entity so the snapshot carries the host's own bar too
                } else if (e.netDriven) { // a joining human gets the same stamina rule; the client HUD needs a real value to draw
                    float mm = new Vector2(move.x, move.z).magnitude;
                    e.stam = Mathf.Clamp01(e.stam + (mm > .12f ? -dt * .035f : dt * .20f));
                    if (e.stam <= 0f) spd *= .85f;
                }
                { // movement weight: ramp horizontal speed toward the stick target instead of snapping (MY tuning, UNKNOWN in the original data)
                  var cur = new Vector2(e.vel.x, e.vel.z); var tgt = new Vector2(move.x * spd, move.z * spd);
                  float rate = (tgt.sqrMagnitude > cur.sqrMagnitude ? MOVE_ACCEL : MOVE_DECEL) * (e.grounded ? 1f : .35f);
                  if (e.dodgeT > 0) rate = 1e4f; // dodge stays an instant burst
                  cur = Vector2.MoveTowards(cur, tgt, rate * dt);
                  e.vel = new Vector3(cur.x, e.vel.y - GRAV * dt, cur.y); }
                if (jump && e.grounded) e.vel = new Vector3(e.vel.x, JUMP_V, e.vel.z);
                e.pos += e.vel * dt;
                float gh = GroundH(e.pos.x, e.pos.z) + 1f;
                if (e.pos.y <= gh) { var p = e.pos; p.y = gh; e.pos = p; e.vel = new Vector3(e.vel.x, 0, e.vel.z); e.grounded = true; } else e.grounded = false;
                Collide(e);
                Footsteps(e, move, dt);
                if (move.sqrMagnitude > .01f) e.go.transform.rotation = Quaternion.RotateTowards(e.go.transform.rotation, Quaternion.LookRotation(move), TURN_RATE * dt);
                if (e.kdT > 0) e.go.transform.rotation = Quaternion.Euler(82f, e.go.transform.eulerAngles.y, 0); // lying flat while downed

                foreach (var pk in pickups) {
                    // VERIFIED style focus: Tracker supply-collection speed -> wider pickup radius (value MP)
                    float pr = (e.style == "tracker" ? 1.8f : 1.3f) + (e.id == "p0" && eqSkill == 3 ? .3f : 0f);
                    if (pk.active && Vector3.Distance(e.pos, pk.pos) < pr) {
                        pk.active = false; pk.go.SetActive(false); pk.respawnAt = core.time + PICKUP_RESPAWN;
                        if (e.id == "p0") Sfx("pickup", e.pos, .8f, pk.kind == "mat" ? 1f : 1.25f);
                        if (pk.kind == "mat") {
                            core.AddMaterial(e.id, 1);
                           
                        } else {
                            core.AddCdata(e.id, PICKUP_CDATA);
                           
                        }
                    }
                }
                // Tower conversion is MANUAL for the human (original showed a "chip generation possible" prompt, V1);
                // bots convert via their brain. See TryConvert() + the tower prompt in OnGUI.
            }

            foreach (var pk in pickups) {
                if (!pk.active && core.time >= pk.respawnAt) { pk.active = true; pk.go.SetActive(true); }
                if (pk.active) pk.go.transform.Rotate(0, 120 * dt, 0);
            }

            for (int i = bims.Count - 1; i >= 0; i--) {
                var b = bims[i];
                if (b.fuse <= 0) { bims.RemoveAt(i); continue; }
                if (b.placed) { // proximity mine: sits armed, triggers on enemy approach
                    b.fuse -= dt; b.arm -= dt;
                    b.go.transform.localScale = Vector3.one * (.4f + .05f * Mathf.Sin(core.time * 8));
                    if (b.fuse <= 0) { Destroy(b.go); bims.RemoveAt(i); continue; }
                    if (b.arm <= 0) {
                        bool trip = false;
                        foreach (var e in ents)
                            if (e.alive && e.id != b.owner && Vector3.Distance(b.pos, e.pos) < 2f) { trip = true; break; }
                        if (trip) Explode(b);
                    }
                    continue;
                }
                if (b.type == "homing") { // steer toward locked target with a turn limit (MP)
                    if (b.target != null && b.target.alive) {
                        var want = (b.target.pos + Vector3.up * .9f - b.pos).normalized * 13f;
                        b.vel = Vector3.RotateTowards(b.vel, want, 3.4f * dt, 0f);
                        if (Vector3.Distance(b.pos, b.target.pos + Vector3.up * .8f) < 1.1f) { Explode(b); continue; }
                    }
                    b.vel += Vector3.down * (GRAV * .25f * dt);
                    if (b.vel.sqrMagnitude > .1f) b.go.transform.forward = b.vel.normalized; // drone nose (green lamp) faces travel
                    b.trailT -= dt;
                    if (b.trailT <= 0) { // glowing spiral trail (graphic01: cyan spiral behind the homing drone)
                        b.trailT = .05f;
                        var perp = Vector3.Cross(b.vel.sqrMagnitude > .01f ? b.vel.normalized : Vector3.forward, Vector3.up).normalized;
                        var tp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        tp.transform.position = b.pos + perp * (Mathf.Sin(core.time * 22f) * .3f) + Vector3.up * (Mathf.Cos(core.time * 22f) * .3f);
                        tp.transform.localScale = Vector3.one * .22f;
                        tp.GetComponent<Renderer>().material = MatT(new Color(.35f, 1f, .9f, .7f));
                        Destroy(tp.GetComponent<Collider>());
                        parts.Add(new Fx { go = tp, life = .38f, s0 = .22f, smoke = true, a0 = .7f });
                    }
                } else b.vel += Vector3.down * (GRAV * dt);
                b.pos += b.vel * dt;
                b.go.transform.position = b.pos;
                b.fuse -= dt;
                bool hit = b.pos.y <= GroundH(b.pos.x, b.pos.z) + .25f;
                if (!hit) foreach (var o in obstacles) {
                    if (b.pos.y - GroundH(o.center.x, o.center.z) < o.max.y && Mathf.Abs(b.pos.x - o.center.x) < o.extents.x && Mathf.Abs(b.pos.z - o.center.z) < o.extents.z) { hit = true; break; }
                }
                if (b.type is "cracker" or "homing") {
                    if (hit) { Explode(b); continue; }
                    foreach (var e in ents) {
                        if (e.alive && e.id != b.owner && Vector3.Distance(b.pos, e.pos + Vector3.up * .8f) < .9f) { Explode(b); break; }
                    }
                } else if (b.fuse <= 0) { Explode(b); continue; }
                else if (hit) { b.pos = new Vector3(b.pos.x, .25f, b.pos.z); b.vel *= .4f; b.vel = new Vector3(b.vel.x, Mathf.Abs(b.vel.y) * .3f, b.vel.z); }
            }

            for (int i = flames.Count - 1; i >= 0; i--) { // flame fields burn (DoT 16/s MP, no C-data farm)
                var f = flames[i];
                if (core.time >= f.expires) { foreach (var v in f.visuals) Destroy(v); flames.RemoveAt(i); continue; }
                float flick = 1f + .12f * Mathf.Sin(core.time * 17 + i * 2.1f);
                foreach (var v in f.visuals) v.transform.localScale = new Vector3(2.6f * flick, .8f, 2.6f * flick);
                foreach (var e in ents) {
                    if (!e.alive || e.pos.y > 2.2f) continue;
                    float dx = Mathf.Abs(e.pos.x - f.center.x), dz = Mathf.Abs(e.pos.z - f.center.z);
                    if ((dx < 1.4f && dz < 1.4f) || (dx < 3.9f && dz < 1.3f) || (dz < 3.9f && dx < 1.3f))
                        Hurt(e, 16f * dt, f.owner, "flame", false);
                }
            }

            for (int i = flashes.Count - 1; i >= 0; i--) {
                var (go, t, s) = flashes[i]; t += dt;
                go.transform.localScale = Vector3.one * (s * (1 + t * EXP_RADIUS * 1.7f));
                flashes[i] = (go, t, s);
                if (t > .45f) { Destroy(go); flashes.RemoveAt(i); }
            }
            for (int i = parts.Count - 1; i >= 0; i--) { // debris flies with gravity + spin; smoke/trail puffs rise and fade
                var p = parts[i]; p.t += dt;
                if (p.smoke) {
                    p.go.transform.position += Vector3.up * (p.rise * dt);
                    p.go.transform.localScale = Vector3.one * (p.s0 * (1 + p.t * 1.8f));
                    var rend = p.go.GetComponent<Renderer>(); var mc = rend.material.color;
                    mc.a = Mathf.Max(0, p.a0 * (1 - p.t / p.life)); rend.material.color = mc;
                } else {
                    p.vel += Vector3.down * (22f * dt);
                    p.go.transform.position += p.vel * dt;
                    p.go.transform.Rotate(p.spin * dt);
                    if (p.go.transform.position.y <= .06f) p.t = p.life + 1;
                }
                if (p.t > p.life) { Destroy(p.go); parts.RemoveAt(i); }
            }

            string cid = core.Crowned();
            foreach (var e in ents) e.crown.SetActive(e.id == cid);

            if (core.over) {
                if (!matchEndDone) { OnMatchEnd(); overDelay = 2.2f; Banner("FINISH!!"); } // footage f039: giant green "FINISH!!" before the results
                overDelay -= dt;
                if (overDelay <= 0)
                    phase = core.winner == "p0" ? "victory" : "over"; // VERIFIED V1: 1st place gets a victory-pose screen
            }
        }

        bool CamLineFree(Vector3 a, Vector3 b) {
            for (int i = 1; i <= 8; i++) {
                var p = Vector3.Lerp(a, b, i / 8f);
                foreach (var o in obstacles) if (o.Contains(p)) return false;
                foreach (var o in camBlockers) if (o.Contains(p)) return false;
            }
            return true;
        }

        // Samples this device's input into a world-space HumanCmd (offline play + client send path).
        HumanCmd SampleLocalInput() {
            var h = new HumanCmd { sel = -1, aimYaw = camYaw };
            float mx = 0, mz = 0;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) mz += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) mz -= 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) mx -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) mx += 1;
            mx += stick.x; mz += stick.y;
            var mv = new Vector3(mx, 0, mz); if (mv.sqrMagnitude > 1) mv.Normalize();
            // camera-relative: screen-forward = (-sin yaw,0,-cos yaw), screen-right = cross(forward,up) = (cos yaw,0,-sin yaw)
            float c = Mathf.Cos(camYaw), s = Mathf.Sin(camYaw);
            // Ahmed 2026-12-05: stick right still moved him screen-left. Camera right is Cross(up, forward) = (-cos yaw, 0, sin yaw);
            // the previous line used its negation, which is camera LEFT. That was the mirror, not the cure for one.
            h.move = new Vector3(-mv.x * c - mv.z * s, 0, mv.x * s - mv.z * c);
            h.jump = Input.GetKey(KeyCode.Space) || wantJump;
            h.dodge = Input.GetKey(KeyCode.LeftShift) || wantDodge;
            h.throwNow = Input.GetKeyUp(KeyCode.F) || wantThrow;
            for (int k = 0; k < BIM_TYPES.Length; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k)) h.sel = k;
            h.craft = Input.GetKeyDown(KeyCode.C) || wantCraft; wantCraft = false; // wantCraft: the client HUD's CRAFT button
            h.radar = Input.GetKeyDown(KeyCode.R);
            return h;
        }

        // ================= Phase 2: authoritative server mode =================
        void ServerUpdate() {
            if (ws == null) return; // a reconnect can take the transport away mid-frame; no sim without one
            ws.DropDead();
            foreach (var c in ws.Snapshot()) {
                foreach (var msg in ws.Drain(c)) {
                    string kind = Net.Codec.Kind(msg);
                    lastKind = kind; msgsSeen++;
                    if (kind == "seat" || kind == "join") { // "seat" = a peer asking for a slot (the relay owns "join")
                        var j = JsonUtility.FromJson<Net.JoinMsg>(msg);
                        if (phase == "menu") StartMatch(j.style ?? "finder");
                        if (phase != "play" || c.playerId != null) continue;
                        Entity slot = null;
                        if (!roomHost) foreach (var e in ents) if (!e.netDriven && !e.isBot) { slot = e; break; } // standalone server: p0 goes first (a room host's p0 is the host itself)
                        if (slot == null) foreach (var e in ents) if (!e.netDriven && e.isBot) { slot = e; break; } // then bots
                        if (slot == null) continue; // full
                        slot.isBot = false; slot.brain = null; slot.netDriven = true;
                        c.playerId = slot.id;
                        joinsSeated++; lastSeated = slot.id;
                        ws.Send(c, JsonUtility.ToJson(new Net.WelcomeMsg { id = slot.id, tick = tick }));
                    } else if (kind == "input" && c.playerId != null) {
                        var im = JsonUtility.FromJson<Net.InputMsg>(msg);
                        var e = ents.FirstOrDefault(x => x.id == c.playerId);
                        if (e == null) continue;
                        var cmd = e.netCmd;
                        cmd.move = new Vector3(im.mx, 0, im.mz);
                        if (cmd.move.sqrMagnitude > 1) cmd.move.Normalize();
                        cmd.jump = im.jump; cmd.dodge = im.dodge; cmd.aimYaw = im.aimX; // aimX carries camera yaw
                        if (im.act == "throw") cmd.throwNow = true;
                        else if (im.act == "craft") cmd.craft = true;
                        else if (im.act == "radar") cmd.radar = true;
                        if (im.sel >= 0) cmd.sel = im.sel;
                        e.netCmd = cmd;
                    }
                }
            }
            if (phase != "play") return;
            tickAcc += Time.deltaTime;
            float step = 1f / Net.Net.TICK_HZ;
            while (tickAcc >= step && phase == "play") {
                tickAcc -= step; tick++;
                Step(step);
                if (tick % Net.Net.SNAP_EVERY == 0) BroadcastSnap();
            }
            if (phase == "over")
                ws.Broadcast(JsonUtility.ToJson(new Net.EndMsg { winner = core != null ? core.Crowned() ?? "" : "", reason = "chips" }));
        }

        void BroadcastSnap() {
            var snap = new Net.SnapMsg { tick = tick, remain = Mathf.Max(0, Rules.MATCH_SECONDS - core.time) };
            string crowned = core.Crowned();
            foreach (var e in ents) {
                var st = core.ById(e.id);
                snap.ents.Add(new Net.EntState {
                    id = e.id, name = e.name, style = e.style,
                    x = e.pos.x, y = e.pos.y, z = e.pos.z, ry = e.go.transform.eulerAngles.y,
                    hp = Mathf.Max(0, (int)e.hp), chips = st.chips, cdata = st.cdata, mat = st.materials, stam = Mathf.Clamp01(e.stam),
                    alive = e.alive, crowned = e.id == crowned,
                    vis = e.id == "p0" || (revealed.TryGetValue(e.id, out float ru) && core.time < ru)
                          || (ents[0].style == "finder" && Vector3.Distance(e.pos, ents[0].pos) < 20f),
                    b0 = core.BimCount(e.id, BIM_TYPES[0]), b1 = core.BimCount(e.id, BIM_TYPES[1]),
                    b2 = core.BimCount(e.id, BIM_TYPES[2]), b3 = core.BimCount(e.id, BIM_TYPES[3]),
                    anim = new Vector3(e.vel.x, 0, e.vel.z).magnitude > .8f ? "walk" : "idle",
                });
            }
            int bi = 0;
            foreach (var b in bims) if (b.fuse > 0) snap.bims.Add(new Net.BimState { id = bi++, type = b.type, x = b.pos.x, y = b.pos.y, z = b.pos.z, placed = b.placed });
            snap.feed.AddRange(netFeed); netFeed.Clear();
            ws.Broadcast(JsonUtility.ToJson(snap));
        }

        // ================= Phase 2: client mode =================
        void PollWelcome() {
            if (pendingJoin != null && Net.NetClient.IsOpen) { Net.NetClient.Send(pendingJoin); pendingJoin = null; }
            string msg;
            while ((msg = NextNetMsg()) != null) {
                if (Net.Codec.Kind(msg) == "welcome") {
                    var w = JsonUtility.FromJson<Net.WelcomeMsg>(msg);
                    myNetId = w.id; phase = "play";
                }
            }
            if (Net.NetClient.HasFailed) { clientUrl = null; netClient = false; relay = null; roomError = "CONNECTION LOST"; phase = "menu"; } // fall back to offline
        }

        // next queued game frame: from the relay room when in one, else the direct client socket
        string NextNetMsg() {
            if (relay != null) { string j; return relay.TryDequeue(out j) ? j : null; }
            return Net.NetClient.Poll();
        }

        void ClientNetUpdate() {
            string msg;
            while ((msg = NextNetMsg()) != null) {
                string kind = Net.Codec.Kind(msg);
                if (kind == "snap") { lastSnap = JsonUtility.FromJson<Net.SnapMsg>(msg); ApplySnap(lastSnap); clientSnaps++; if (ents.Count > 0) ents[0].sel = clientSel; }
                else if (kind == "end") { phase = "over"; }
            }
            inputAcc += Time.deltaTime;
            if (inputAcc >= 1f / Net.Net.TICK_HZ) {
                inputAcc = 0;
                var h = SampleLocalInput();
                if (h.sel >= 0) clientSel = h.sel;
                var im = new Net.InputMsg {
                    tick = clientTick++, mx = h.move.x, mz = h.move.z, jump = h.jump, dodge = h.dodge,
                    aimX = h.aimYaw, sel = h.sel, // sel=-1 when unchanged
                };
                if (h.throwNow) im.act = "throw"; else if (h.craft) im.act = "craft"; else if (h.radar) im.act = "radar";
                Net.NetClient.Send(JsonUtility.ToJson(im));
            }
            // ease views toward latest snapshot positions (CharAnimDriver reads the motion)
            foreach (var kv in views) {
                var v = kv.Value;
                v.go.transform.position = Vector3.Lerp(v.go.transform.position, v.vel, Time.deltaTime * 12f);
            }
        }

        void ApplySnap(Net.SnapMsg s) {
            foreach (var es in s.ents) {
                if (!views.TryGetValue(es.id, out var v)) {
                    v = SpawnFighterVisual(es.name, views.Count, new Vector3(es.x, es.y, es.z));
                    v.id = es.id; v.name = es.name; v.style = es.style;
                    views[es.id] = v;
                    RebuildEntsOrder();
                }
                v.vel = new Vector3(es.x, es.y, es.z); // lerp target (client mode only)
                v.go.transform.rotation = Quaternion.Euler(0, es.ry, 0);
                v.alive = es.alive; v.hp = es.hp; v.stam = es.stam; v.chips = es.chips; v.cdata = es.cdata; v.mat = es.mat;
                v.vis = es.vis; v.b0 = es.b0; v.b1 = es.b1; v.b2 = es.b2; v.b3 = es.b3;
                v.go.SetActive(es.alive);
                v.crown.SetActive(es.crowned && es.alive);
            }
            foreach (var ln in s.feed) Feed(ln);
            var seen = new HashSet<int>();
            foreach (var bs in s.bims) {
                seen.Add(bs.id);
                if (!bimViews.TryGetValue(bs.id, out var bg)) {
                    bg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bg.transform.localScale = Vector3.one * (bs.placed ? .4f : .55f);
                    if (BIM_COLOR.TryGetValue(bs.type, out var bc)) bg.GetComponent<Renderer>().material = Mat(bc);
                    Destroy(bg.GetComponent<Collider>());
                    bimViews[bs.id] = bg;
                }
                bg.transform.position = new Vector3(bs.x, bs.y, bs.z);
            }
            var dead = new List<int>();
            foreach (var kv in bimViews) if (!seen.Contains(kv.Key)) { Destroy(kv.Value); dead.Add(kv.Key); }
            foreach (var d in dead) bimViews.Remove(d);
        }

        void RebuildEntsOrder() { // ents[0] must be the local player (camera follows it)
            ents.Clear();
            if (myNetId != null && views.TryGetValue(myNetId, out var mine)) ents.Add(mine);
            foreach (var kv in views) if (kv.Key != myNetId) ents.Add(kv.Value);
        }

        float lastCamTap = -1f;
        // Footage-fidelity pass (Ahmed 2026-12-02; source: real BTOOOM! Online gameplay, NicoNico sm30747971).
        // Where the research package conflicts with the footage, the footage wins (parent ruling 16:13).
        static readonly Color THEME_BG = new Color(.02f, .1f, .05f, .93f);   // dark-green holo panels (footage UI)
        static readonly Color THEME_ACCENT = new Color(.45f, 1f, .8f);        // cyan-green glow text
        static readonly Color THEME_BTN = new Color(.16f, .62f, .42f, .92f);  // green holo buttons
        static readonly Color GOLD = new Color(1f, .85f, .3f);
        const string MAP_NAME = "PENINSULA"; // original maps have names (footage results: 半島 = Peninsula)
        string chanType, chanArg; float chanT;   // channel: convert|craft|supply (footage: all timed channels with cancel)
        float hurtFlashT;                        // red damage vignette (footage f019)
        // ---- FEEL TUNING (all numbers are MY tuning, not original-game data; UNKNOWN in the research package) ----
        const float CAM_FOV = 64f;          // deliberate base FOV (was Unity default 60)
        const float MOVE_ACCEL = 34f;       // m/s^2 to reach full speed (about .2 s)
        const float MOVE_DECEL = 46f;       // m/s^2 to stop (about .15 s)
        const float TURN_RATE = 900f;       // deg/s body turn toward move direction
        const float WINDUP = .16f, RECOVER = .24f, THROW_SLOW = .45f; // throw wind-up, recovery, and the speed you keep during them (MY tuning)
        float arcA; float windT, recoverT; string windType; Vector3 windDir;
        const float CAM_FOLLOW = 9f;        // follow rate (1/s): about 0.11 s of lag behind the runner (MY tuning)
        Vector3 camAnchor; bool camAnchorInit;
        const float KICK_SHAKE = .42f;      // max camera shake in metres at point-blank
        const float KICK_FOV = 6f;          // FOV punch in degrees at point-blank
        const float KICK_TIME = .5f;        // seconds the kick takes to die out
        const float KILL_SLOWMO = .3f;      // time scale during the kill moment
        const float KILL_SLOWMO_TIME = .28f;// real seconds of slow-mo on your own kill
        float kickK, slowT;
        void Kick(float k) { kickK = Mathf.Max(kickK, Mathf.Clamp01(k)); }
        float blastOrangeT;                      // full-screen orange wash when a blast goes off close by (original)
        float overDelay = -1;                    // FINISH!! banner hold before results (footage f039)
        string spectName;                        // spectate target while knocked out (footage: 観戦中)
        readonly List<GameObject> towerRings = new(); // orbiting rings on the golden obelisk (footage f054)
        readonly List<GameObject> convRings = new(); // green spiral rings climbing the tower while converting (playguide_fig2)
        GameObject homeRig;
        string lockStyle; float lobbyT; // lobby: hidden style pick (VERIFIED S15) + countdown (VERIFIED V1)
        void SnapCamBehind(Entity me) { // double-tap camera pad: snap view behind movement direction (VERIFIED S7)
            var m = new Vector3(me.vel.x, 0, me.vel.z);
            if (m.sqrMagnitude < .01f) m = me.go.transform.forward;
            camYaw = Mathf.Atan2(-m.x, -m.z);
        }

        // Radar rule: the tap costs stamina, so it is a choice, not a free wallhack.
        const float RADAR_STAM_COST = .25f;
        Material ghostMat;
        void ApplyGhost(Entity e, bool on) {
            if (e.rends == null || e.ghosted == on) return;
            if (on) {
                if (ghostMat == null) {
                    var gs = Shader.Find("Legacy Shaders/Transparent/Diffuse");
                    ghostMat = new Material(gs != null ? gs : Shader.Find("Legacy Shaders/Diffuse"));
                    ghostMat.color = new Color(.25f, 1f, .5f, .42f); // green, see-through
                }
                if (e.origMats == null) {
                    e.origMats = new Material[e.rends.Length];
                    for (int i = 0; i < e.rends.Length; i++) if (e.rends[i] != null) e.origMats[i] = e.rends[i].sharedMaterial;
                }
                for (int i = 0; i < e.rends.Length; i++) if (e.rends[i] != null) e.rends[i].sharedMaterial = ghostMat;
            } else {
                for (int i = 0; i < e.rends.Length; i++) if (e.rends[i] != null && e.origMats != null && e.origMats[i] != null) e.rends[i].sharedMaterial = e.origMats[i];
            }
            e.ghosted = on;
        }

        // CRAFT: one tap crafts the selected bomb; say so on screen either way (2026-12-05: crafting had no feedback at all)
        bool craftOpen;
        static readonly string[] CRAFT_LIST = { "cracker", "placed", "homing", "flame" };
        static Rect CraftRow(int i, float cy4, float ch4) => new Rect(430 - 120, cy4 - ch4 / 2 - 24 - (CRAFT_LIST.Length - i) * 30 + 6, 240, 28);
        void CraftRowTap(int i) {
            if (core == null || ents.Count == 0) return;
            string bt = CRAFT_LIST[i]; int need = core.RecipeCost("p0", bt);
            if (core.Craft("p0", bt)) { ents[0].sel = System.Array.IndexOf(BIM_TYPES, bt); Banner("CRAFTED " + bt.ToUpper()); Debug.Log("CRAFT_LIST ok " + bt + " materials=" + core.ById("p0").materials); }
            else { Banner("NEED " + need + " MATERIALS"); Debug.Log("CRAFT_LIST need " + need + " have=" + core.ById("p0").materials); }
        }
        void DrawCraftList(PlayerState st, float cy4, float ch4) {
            var ts = new GUIStyle(btnStyle) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
            var cs = new GUIStyle(ts) { alignment = TextAnchor.MiddleRight };
            var hdr = CraftRow(0, cy4, ch4);
            GUI.color = new Color(.02f, .10f, .05f, .95f); GUI.DrawTexture(new Rect(hdr.x - 6, hdr.y - 22, 252, CRAFT_LIST.Length * 30 + 28), white); GUI.color = Color.white;
            GUI.Label(new Rect(hdr.x, hdr.y - 20, 240, 16), "CRAFT  (you have " + st.materials + " MAT)", new GUIStyle(ts) { fontStyle = FontStyle.Bold });
            for (int i = 0; i < CRAFT_LIST.Length; i++) {
                var r = CraftRow(i, cy4, ch4); string bt = CRAFT_LIST[i]; int need = core.RecipeCost("p0", bt); bool can = st.materials >= need;
                GUI.color = can ? new Color(.95f, .76f, 0, .85f) : new Color(1f, 1f, 1f, .16f); GUI.DrawTexture(r, white);
                GUI.color = BIM_COL[System.Array.IndexOf(BIM_TYPES, bt)]; GUI.DrawTexture(new Rect(r.x + 4, r.y + 2, 24, 24), bombTex); GUI.color = Color.white;
                GUI.Label(new Rect(r.x + 34, r.y, 90, r.height), bt.ToUpper(), ts);
                GUI.Label(new Rect(r.x + 110, r.y, 124, r.height), "cost " + need + "   own " + core.BimCount("p0", bt), cs);
                if (!touchDevice && GUI.Button(r, "", GUIStyle.none)) CraftRowTap(i);
            }
        }
        void CraftSelected() {
            if (core == null || ents.Count == 0) return;
            var p = core.ById("p0");
            if (ents[0].sel < 1) { Banner("PICK A BOMB FIRST"); Debug.Log("BTN craft no-selection"); return; }
            string bt = BIM_TYPES[ents[0].sel];
            int need = core.RecipeCost("p0", bt);
            if (core.Craft("p0", bt)) { Debug.Log("BTN craft ok sel=" + ents[0].sel + " materials=" + p.materials); } // success is already announced by the match event banner/feed
            else { Banner("NEED " + need + " MATERIALS"); Debug.Log("BTN craft failed need=" + need + " have=" + p.materials); }
        }

        void FireRadar() {
            if (radarCd > 0 || phase != "play") return;
            if (stam < RADAR_STAM_COST) { Banner("NO STAMINA"); return; }
            stam = Mathf.Clamp01(stam - RADAR_STAM_COST);
            radarCd = radarCdMax; waveT = 0; Debug.Log("RADAR fired stam=" + stam.ToString("0.00"));
            Banner("RADAR WAVE");
            // visible golden ring sweeping the ground around the player (footage: the wave is seen expanding on the terrain)
            if (ringMesh == null) ringMesh = MakeRingMesh();
            if (waveGo != null) Destroy(waveGo);
            waveGo = new GameObject("radarWave");
            waveGo.AddComponent<MeshFilter>().mesh = ringMesh;
            if (waveMat == null) {
                var sh = Shader.Find("Legacy Shaders/Transparent/Diffuse"); // translucent gold sheet like the original; additive washes out to white over bright sand
                waveMat = new Material(sh != null ? sh : Shader.Find("Legacy Shaders/Diffuse"));
            }
            waveMat.color = new Color(.93f, .76f, .4f, .92f); // champagne gold, deepened so it reads over bright sand too (original sample rgb ~218,192,117)
            waveGo.AddComponent<MeshRenderer>().material = waveMat;
            waveGo.transform.position = ents[0].pos + Vector3.up * .12f;
        }

        static Mesh MakeRingMesh() { // flat annulus (inner .82, outer 1) in the XZ plane, normals up
            const int segs = 72; const float inner = .68f; // wide band: strong, clearly visible ring (Ahmed 2026-12-03)
            var v = new Vector3[segs * 2]; var t = new int[segs * 6];
            for (int i = 0; i < segs; i++) {
                float a = i / (float)segs * Mathf.PI * 2;
                v[i * 2] = new Vector3(Mathf.Cos(a) * inner, 0, Mathf.Sin(a) * inner);
                v[i * 2 + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            }
            for (int i = 0; i < segs; i++) {
                int n = (i + 1) % segs, o = i * 6;
                t[o] = i * 2; t[o + 1] = n * 2; t[o + 2] = i * 2 + 1;
                t[o + 3] = i * 2 + 1; t[o + 4] = n * 2; t[o + 5] = n * 2 + 1;
            }
            var m = new Mesh { vertices = v, triangles = t };
            m.RecalculateNormals();
            return m;
        }

        void LoadProgress() { // local BP/STAGE + skill persistence (progression stub, MP)
            bp = PlayerPrefs.GetInt("bi_bp", 80); stage = PlayerPrefs.GetInt("bi_stage", 1);
            eqSkill = PlayerPrefs.GetInt("bi_skill", 0);
            for (int i = 1; i <= 3; i++) {
                skillLvl[i] = PlayerPrefs.GetInt("bi_slvl_" + i, 1);
                skillExp[i] = PlayerPrefs.GetInt("bi_sexp_" + i, 0);
            }
        }

        void ApplySkill() { // equip effects; W-skill numbers are the one documented example (S21), F/T are MP
            timerFuse = eqSkill == 1 ? TIMER_FUSE - 2f : TIMER_FUSE;
            timerDmg = eqSkill == 1 ? EXP_DMG - 12.3f : EXP_DMG;
            radarCdMax = eqSkill == 2 ? 10f : 12f;
            radarReveal = eqSkill == 2 ? 6f : 4f;
            waveMaxR = eqSkill == 2 ? 60f : 40f;
        }

        // Channels (footage: conversion, crafting and supply collection are all timed channels with a cancel).
        // Durations are MP: the footage shows the channels but not their exact lengths.
        const float CHAN_CONVERT = 4f, CHAN_CRAFT = 2.5f, CHAN_SUPPLY = 2.5f;
        void StartChannel(string type, string arg = null) {
            if (type == "craft" && ents.Count > 0) Sfx("craft_start", ents[0].pos, .8f);
            chanType = type; chanArg = arg;
            if (type == "convert") { // green energy rings climb the obelisk during conversion (playguide_fig2)
                foreach (var g in convRings) Destroy(g);
                convRings.Clear();
                for (int k = 0; k < 3; k++) {
                    var rg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Destroy(rg.GetComponent<Collider>());
                    var mr = new Material(Shader.Find("Legacy Shaders/Diffuse")); mr.color = new Color(.18f, 1f, .42f);
                    rg.GetComponent<Renderer>().material = mr;
                    rg.transform.position = towerPos;
                    convRings.Add(rg);
                }
            }
            chanT = type == "convert" ? CHAN_CONVERT : type == "craft" ? CHAN_CRAFT : CHAN_SUPPLY;
        }
        void CancelChannel(string why = null) {
            if (chanType == null) return;
            chanType = null;
            if (why != null) Feed(why);
        }
        void ClaimCrate(Entity e) { // footage: supply drops hand out ready BIM stacks x4 (cracker/flame announcements)
            // Main 2026-12-05: supply drops carry chips, not a x4 BIM stack. 1 chip per drop, capped one short of the win so a crate alone never ends the match (MY tuning).
            var pl = core.ById(e.id);
            if (pl != null && pl.chips < Rules.CHIPS_TO_WIN - 1) { pl.chips++; Feed(e.name + " got a CHIP from the drop"); }
            else Feed(e.name + " claimed the drop (chips already at the cap)");
            if (e.id == "p0") Sfx("pickup", e.pos, 1f, 1.5f);
            DestroyCrate();
        }

        // Tower conversion: manual, from the world-anchored prompt (VERIFIED V1) or the E key.
        // Footage f054: conversion is a channel ("chip generating ...46%") at the tower, not instant.
        void TryConvert() {
            if (phase != "play" || clientUrl != null || netClient || core == null || ents.Count == 0) return;
            if (chanType == null && Vector3.Distance(ents[0].pos, towerPos) < 3.2f && core.CanConvert("p0")) StartChannel("convert");
        }

        // BP/STAGE progression stub (MP) + skill EXP (level via EXP; duplicates documented but need gacha, out of MVP)
        void OnMatchEnd() {
            matchEndDone = true;
            placement = core.RankOf("p0");
            bpOld = bp;
            bpGain = placement == 1 ? 100 : placement == 2 ? 60 : placement == 3 ? 40 : 20; // MP
            bp += bpGain;
            stage = 1 + bp / 200; // MP
            if (eqSkill > 0) {
                skillExp[eqSkill] += 10; // MP: 10 EXP per match, level-up every 20
                if (skillExp[eqSkill] >= 20) { skillExp[eqSkill] -= 20; skillLvl[eqSkill]++; }
            }
            PlayerPrefs.SetInt("bi_bp", bp); PlayerPrefs.SetInt("bi_stage", stage);
            for (int i = 1; i <= 3; i++) {
                PlayerPrefs.SetInt("bi_slvl_" + i, skillLvl[i]);
                PlayerPrefs.SetInt("bi_sexp_" + i, skillExp[i]);
            }
            PlayerPrefs.Save();
            if (core.winner == "p0") BuildVictoryRig();
        }

        // Home = 3D room, ruined interior with a sea view, avatar standing in it (footage f003).
        void BuildHomeRig() {
            homeRig = new GameObject("HomeRig");
            homeRig.transform.position = new Vector3(0, 230, 0);
            Material M(Color c) { var m = new Material(Shader.Find("Legacy Shaders/Diffuse")); m.color = c; return m; }
            GameObject Box(Vector3 lp, Vector3 ls, Color c) {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(homeRig.transform, false);
                b.transform.localPosition = lp; b.transform.localScale = ls;
                b.GetComponent<Renderer>().material = M(c);
                return b;
            }
            Color conc = new Color(.5f, .48f, .44f), conc2 = new Color(.42f, .4f, .37f);
            Box(new Vector3(0, -.05f, 0), new Vector3(7, .1f, 7), new Color(.32f, .24f, .16f));  // wooden floor
            Box(new Vector3(0, 3f, 1f), new Vector3(7, .1f, 5), conc2);                          // partial ceiling (collapsed)
            Box(new Vector3(-3.5f, 1.5f, 0), new Vector3(.12f, 3f, 7), conc);                    // side walls
            Box(new Vector3(3.5f, 1.5f, 0), new Vector3(.12f, 3f, 7), conc);
            // back wall, broken open to the sea: segments around a big hole
            Box(new Vector3(-2.6f, 1.5f, -3.5f), new Vector3(1.8f, 3f, .12f), conc);
            Box(new Vector3(2.6f, 1.5f, -3.5f), new Vector3(1.8f, 3f, .12f), conc);
            Box(new Vector3(0, 2.7f, -3.5f), new Vector3(3.4f, .6f, .12f), conc);
            Box(new Vector3(0, .25f, -3.5f), new Vector3(3.4f, .5f, .12f), conc2);
            // the sea + sky outside the hole
            Box(new Vector3(0, 1.7f, -4.2f), new Vector3(4f, 2f, .06f), new Color(.55f, .78f, .92f)); // sky
            Box(new Vector3(0, 1f, -4.15f), new Vector3(4f, .9f, .07f), new Color(.08f, .42f, .58f)); // sea
            Box(new Vector3(-1.8f, .3f, 1.8f), new Vector3(1f, .6f, .9f), conc2);                // rubble
            Box(new Vector3(2.2f, .2f, 2.4f), new Vector3(.7f, .4f, .6f), conc);
            var spot = new GameObject("RoomLight").AddComponent<Light>();
            spot.type = LightType.Point; spot.range = 9; spot.intensity = 1.5f; spot.color = new Color(1f, .93f, .78f);
            spot.transform.SetParent(homeRig.transform, false);
            spot.transform.localPosition = new Vector3(0, 2.5f, 1.2f);
            var f = SpawnFighterVisual("YOU", 0, new Vector3(1.3f, 230f, 0.4f)); // left of SKILLS, fully on screen (phone pass)
            f.go.transform.SetParent(homeRig.transform, true);
            f.go.transform.rotation = Quaternion.Euler(0, -20f, 0);
        }

        // 1st-place victory pose: fighter in the rescue-helicopter interior (VERIFIED V1 t340; interior is MP reconstruction)
        void BuildVictoryRig() {
            victoryRig = new GameObject("VictoryRig");
            victoryRig.transform.position = new Vector3(0, 220, 0);
            Material M(Color c) { var m = new Material(Shader.Find("Legacy Shaders/Diffuse")); m.color = c; return m; }
            GameObject Box(Vector3 lp, Vector3 ls, Color c) {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(victoryRig.transform, false);
                b.transform.localPosition = lp; b.transform.localScale = ls;
                b.GetComponent<Renderer>().material = M(c);
                return b;
            }
            Color hull = new Color(.34f, .37f, .4f);
            Box(new Vector3(0, -.05f, 0), new Vector3(6, .1f, 6), new Color(.18f, .2f, .22f)); // floor
            Box(new Vector3(0, 3f, 0), new Vector3(6, .1f, 6), hull);                          // ceiling
            Box(new Vector3(-3f, 1.5f, 0), new Vector3(.1f, 3f, 6), hull);                     // side walls
            Box(new Vector3(3f, 1.5f, 0), new Vector3(.1f, 3f, 6), hull);
            // back wall with a window: sky + ocean visible outside (the rescue flight home)
            Box(new Vector3(0, 2.4f, -3f), new Vector3(6, 1.2f, .1f), hull);                   // wall above window
            Box(new Vector3(0, .35f, -3f), new Vector3(6, .7f, .1f), hull);                    // wall below window
            Box(new Vector3(-2.5f, 1.4f, -3f), new Vector3(1f, 1.4f, .1f), hull);
            Box(new Vector3(2.5f, 1.4f, -3f), new Vector3(1f, 1.4f, .1f), hull);
            Box(new Vector3(0, 1.4f, -3.4f), new Vector3(4f, 1.1f, .05f), new Color(.42f, .88f, .97f)); // sky
            Box(new Vector3(0, 1.05f, -3.38f), new Vector3(4f, .4f, .06f), new Color(.1f, .55f, .7f)); // sea line
            var spot = new GameObject("CabinLight").AddComponent<Light>();
            spot.type = LightType.Point; spot.range = 9; spot.intensity = 2.4f;
            spot.transform.SetParent(victoryRig.transform, false);
            spot.transform.localPosition = new Vector3(0, 2.6f, 1.5f);
            var f = SpawnFighterVisual("YOU", 0, new Vector3(0, 221f, -0.6f));
            f.go.transform.SetParent(victoryRig.transform, true);
            f.go.transform.rotation = Quaternion.Euler(0, 0f, 0); // facing the camera (model forward is +Z)
            f.crown.SetActive(true); // gold 1st: the winner wears the gold crown on the ride home
            var vAnim = f.go.GetComponentInChildren<Animator>(); if (vAnim != null) vAnim.enabled = false;
            var vLegacy = f.go.GetComponentInChildren<Animation>(); if (vLegacy != null) vLegacy.enabled = false;
            foreach (var bt in f.go.GetComponentsInChildren<Transform>()) { // arms up: the winner celebrates
                if (!bt.name.Contains("UpperArm")) continue;
                float side = bt.name.EndsWith(".R") ? -1f : 1f;
                bt.localRotation = bt.localRotation * Quaternion.Euler(0, 0, -side * 125f);
            }
        }

        void Update() {
            if (!flagsRead) { // showcase hooks read once, before the menu can draw
                flagsRead = true;
                string q0 = Application.absoluteURL ?? "";
                showMode = q0.Contains("show=1"); hudOff = q0.Contains("hud=0"); dbgOn = q0.Contains("dbg=1");
            }
            if (showMode && phase == "menu") { StartMatch("finder"); return; } // ?show=1 skips the menu so a still needs no clicks
            TickFps();
            LayoutForScreen();
            if (convRings.Count > 0) {
                if (chanType == "convert") {
                    float pr = 1 - chanT / CHAN_CONVERT;
                    for (int k = 0; k < convRings.Count; k++) {
                        float f2 = Mathf.Repeat(pr * 1.4f + k / (float)convRings.Count, 1f);
                        convRings[k].transform.position = towerPos + Vector3.up * (1.2f + f2 * 7f);
                        float rr = 3.4f - f2 * 1.8f;
                        convRings[k].transform.localScale = new Vector3(rr, .05f, rr);
                        convRings[k].transform.Rotate(0, 140f * Time.deltaTime, 0);
                    }
                } else { foreach (var g in convRings) Destroy(g); convRings.Clear(); }
            }
            if (towerRings.Count > 0) { // tower ring orbit + bob (footage f054)
                for (int k = 0; k < towerRings.Count; k++) {
                    towerRings[k].transform.Rotate(0, (k == 0 ? 26f : -18f) * Time.deltaTime, 0);
                    var rp = towerRings[k].transform.localPosition;
                    rp.y = (k == 0 ? 4.6f : 6.6f) + Mathf.Sin(Time.time * 1.2f + k * 2.1f) * .3f;
                    towerRings[k].transform.localPosition = rp;
                }
            }
            if (slowT > 0) { slowT -= Time.unscaledDeltaTime; if (slowT <= 0) Time.timeScale = 1f; }
            kickK = Mathf.Max(0, kickK - Time.unscaledDeltaTime / KICK_TIME);
            hurtFlashT = Mathf.Max(0, hurtFlashT - Time.unscaledDeltaTime * 1.5f); // damage vignette fade
            blastOrangeT = Mathf.Max(0, blastOrangeT - Time.unscaledDeltaTime * 1.6f); // orange wash fade
            if (SERVER) { ServerUpdate(); return; }
            if (roomHost) { // browser host: same authoritative loop over the relay
                if (relayHost != null) relayHost.Pump(); else if (relay != null) relay.Pump(); // before the room is confirmed there is no RelayServer yet
                if (phase == "room") RoomUpdate();   // the room screen owns the reconnect
                if (ws != null) ServerUpdate();       // RoomUpdate can drop the transport; never dereference it blind
                return;
            }
            if (relay != null) relay.Pump();                                               // room member: refresh membership + queue game frames
            if (phase == "room") { RoomUpdate(); return; }
            if (phase == "wait") { PollWelcome(); return; }
            if (phase is "menu" or "room" or "lobby" or "skills" or "help") { // home 3D room camera (footage f003: avatar standing in a ruined room)
                var hc = Camera.main.transform;
                hc.position = new Vector3(0, 231.55f, 3.8f);
                hc.LookAt(new Vector3(-0.7f, 231.1f, -0.5f));
            }
            if (phase == "lobby") {
                if (lockStyle != null) {
                    lobbyT -= Time.unscaledDeltaTime; // countdown on wall time (VERIFIED V1: lobby countdown)
                    if (lobbyT <= 0) { var s = lockStyle; lockStyle = null; StartMatch(s); }
                }
                return;
            }
            if (phase == "victory") { // 1st-place victory pose (VERIFIED V1 t340)
                var vcam = Camera.main.transform;
                vcam.position = new Vector3(0, 222.05f, 2.9f);
                vcam.LookAt(new Vector3(0, 221.6f, -0.6f));
                return;
            }
            if (phase != "play") return;
            if (clientUrl != null || netClient) ClientNetUpdate(); else Step(Mathf.Min(.05f, Time.deltaTime));
            if (ents.Count == 0) return; // client mode: no snapshot yet
            if (Input.GetKeyDown(KeyCode.X)) CancelChannel("CANCELLED");
            for (int i = floaters.Count - 1; i >= 0; i--) { // +CData popups rise and fade
                var fl = floaters[i]; fl.t += Time.deltaTime; floaters[i] = fl;
                if (fl.t > 1.1f) floaters.RemoveAt(i);
            }

            // camera (spectate the leader while knocked out - footage: death goes to spectate mode)
            var me = ents[0];
            var view = me;
            spectName = null;
            if (!me.alive) {
                if (core != null) foreach (var p in core.Standings()) { // client mode has no local core: stay on the last view
                    var cand = ents.Find(x => x.id == p.id && x.alive);
                    if (cand != null && cand.id != "p0") { view = cand; spectName = cand.name; break; }
                }
            }
            if (Input.GetMouseButtonDown(0) && MouseVP.x > VW * .45f) { // double-tap camera pad = snap behind movement
                if (Time.time - lastCamTap < .35f) SnapCamBehind(me);
                lastCamTap = Time.time;
            }
            if (Input.GetMouseButton(0) && MouseVP.x > VW * .45f && camFinger == -1) {
                camYaw += Input.GetAxis("Mouse X") * .004f; // Ahmed 2026-12-05: dragging right turned the view left; raising yaw is the sign that turns it right
                camPitch = Mathf.Clamp(camPitch - Input.GetAxis("Mouse Y") * .003f, -.12f, .55f); // FIX: mouse up looks up
            }
            foreach (var t in Input.touches) {
                // FIX: touch positions are screen pixels; the pads, the split line and the stick radius are design units.
                // Convert once so the pad origin lands on the drawn ring at ANY screen size (it only matched at 960x540 before).
                var tp = new Vector2((t.position.x - uiOffX) / Mathf.Max(.0001f, uiScale), (t.position.y - uiOffY) / Mathf.Max(.0001f, uiScale));
                if (t.phase == TouchPhase.Began) {
                    if (HudTouch(tp, t.fingerId)) { hudFingers.Add(t.fingerId); continue; }
                    if (tp.x > VW * .45f && camFinger == -1) { camFinger = t.fingerId; lastTouch = tp; camStart = tp; camKnob = Vector2.zero; if (Time.time - lastCamTap < .35f) SnapCamBehind(me); lastCamTap = Time.time; }
                    else if (tp.x <= VW * .45f && stickFinger == -1) {
                        // The stick anchors where the thumb actually lands (kept within reach of the pad), not at the pad centre.
                        // With a fixed centre, any touchdown off-centre started at full deflection: the knob was pinned at the
                        // edge on the first frame and dragging it did nothing, which is exactly "the button does not move" (Ahmed 2026-12-05).
                        stickFinger = t.fingerId; stickOrigin = MOVE_PAD + Vector2.ClampMagnitude(tp - MOVE_PAD, 34f);
                        stick = Vector2.zero; stickOn = true;
                    }
                } else if (t.phase is TouchPhase.Moved or TouchPhase.Stationary) {
                    if (hudFingers.Contains(t.fingerId)) continue;
                    if (t.fingerId == camFinger) {
                        camYaw += (tp.x - lastTouch.x) * .005f; // same sign as the mouse: drag right looks right
                        camPitch = Mathf.Clamp(camPitch - (tp.y - lastTouch.y) * .004f, -.12f, .55f); // up-drag looks up, phone convention
                        lastTouch = tp;
                        camKnob = Vector2.ClampMagnitude(tp - camStart, 26f);
                    } else if (t.fingerId == stickFinger) {
                        stick = Vector2.ClampMagnitude(new Vector2((tp.x - stickOrigin.x) / STICK_R, (tp.y - stickOrigin.y) / STICK_R), 1f); // STICK_R design units of thumb travel = full speed; 42 saturated after ~17 px on a phone // touch y is bottom-up, up-drag is forward
                    }
                } else if (t.phase is TouchPhase.Ended or TouchPhase.Canceled) {
                    if (hudFingers.Remove(t.fingerId)) { if (t.fingerId == throwFinger) { throwFinger = -1; wantThrow = true; Debug.Log("BTN throw release held=" + aimHoldT); } continue; }
                    if (t.fingerId == camFinger) { camFinger = -1; camKnob = Vector2.zero; }
                    if (t.fingerId == stickFinger) { stickFinger = -1; stick = Vector2.zero; stickOn = false; }
                }
            }
            float cd = 5.6f * camMult; // over-the-shoulder boom far enough back to show the whole character
            var cam = Camera.main.transform;
            float cy = Mathf.Cos(camYaw), sy = Mathf.Sin(camYaw);
            var aim = view.pos + Vector3.up * 1.55f + new Vector3(-cy, 0, sy) * .5f; // right-shoulder anchor
            if (!camAnchorInit || (camAnchor - aim).sqrMagnitude > 64f) { camAnchor = aim; camAnchorInit = true; } // snap after a respawn or teleport
            camAnchor = Vector3.Lerp(camAnchor, aim, 1f - Mathf.Exp(-CAM_FOLLOW * Time.unscaledDeltaTime)); aim = camAnchor; // follow lag: the camera trails the runner, turning is still instant
            var off = new Vector3(sy * Mathf.Cos(camPitch), Mathf.Sin(camPitch) + .05f, cy * Mathf.Cos(camPitch));
            var offL = Quaternion.Euler(0, -20, 0) * off;
            var offR = Quaternion.Euler(0, 20, 0) * off;
            for (int s = 0; s < 12; s++) { // pull in until center + side view lines are clear of trunks/canopy
                if (CamLineFree(aim, aim + off * cd) && CamLineFree(aim, aim + offL * cd) && CamLineFree(aim, aim + offR * cd)) break;
                cd -= .28f;
            }
            float cdf = Mathf.Max(3.4f * camMult, cd); // floor keeps the whole character in frame even when cover pulls the boom in
            cam.position = aim + off * cdf;
            { float kk = kickK * kickK; // eased: sharp hit, soft tail
              if (kk > 0) cam.position += new Vector3(Mathf.Sin(Time.unscaledTime * 63f), Mathf.Sin(Time.unscaledTime * 71f + 1f), Mathf.Sin(Time.unscaledTime * 57f + 2f)) * KICK_SHAKE * kk;
              Camera.main.fieldOfView = CAM_FOV + KICK_FOV * kk; }
            cam.LookAt(aim + new Vector3(-sy, 0, -cy) * 1.5f * camMult + Vector3.up * -1.25f * camMult); // aim well below the head anchor so the whole body sits in the lower half
            // ?show=1 test hook: a fixed showcase camera for character-comparison frames. The player stands on the
            // open pad at the island centre and the camera sits 3.2 m in front at chest height, so two captures of
            // two different meshes differ only by the mesh. ?face=<deg> turns the character without a rebuild.
            try {
                string absS = Application.absoluteURL ?? "";
                if (absS.Contains("show=1")) {
                    float face = 0f; int fi = absS.IndexOf("face=");
                    if (fi >= 0) { int fe = absS.IndexOf('&', fi); if (float.TryParse(absS.Substring(fi + 5, (fe < 0 ? absS.Length : fe) - fi - 5), out float fv)) face = fv; }
                    view.pos = new Vector3(0f, 1f, 31f); // open sand ring: no ruin geometry in the shot
                    view.go.transform.rotation = Quaternion.Euler(0f, face, 0f);
                    var pb = WorldBounds(view.go);        // frame from the character's own bounds, so every candidate
                    float hh = Mathf.Max(.5f, pb.size.y); // lands at the same size no matter its scale
                    // ?showd=<mult> pulls the showcase camera in (0.55 = head and shoulders) and ?showy=<0..1>
                    // moves the focus up the body (0.9 = face), so a close still needs no rebuild.
                    float sd = QFloat("showd", 1.7f), sy2 = QFloat("showy", .5f);
                    var focus = pb.center + Vector3.up * (hh * (sy2 - .5f));
                    cam.position = focus + new Vector3(0f, hh * .12f * (sd / 1.7f), hh * sd);
                    cam.LookAt(focus);
                    camAnchorInit = false;
                }
            } catch { }
        }

        // ---------- HUD (OnGUI: zero-asset, works in WebGL + editor) ----------
        static string dbgInfo = "";
        void OnGUI() {
            if (dbgOn) { var dbgSt = new GUIStyle(GUI.skin.label); dbgSt.fontSize = 22; dbgSt.normal.textColor = Color.yellow; GUI.Label(new Rect(12, 34, 1400, 30), "DBG char=" + (CharPick() ?? "-") + " prefab=" + dbgPrefab + " cam=" + camMult.ToString("0.00") + " yaw=" + camYaw.ToString("0.00") + " phase=" + phase, dbgSt); }
            if (hudOff) return; // ?hud=0: comparison frames only, no overlay
            if (dbgInfo.Length > 0 && Application.absoluteURL.Contains("dbg=1")) { GUI.color = Color.yellow; GUI.Label(new Rect(10, 120, 620, 120), dbgInfo); }
            // fixed design space: scale the whole IMGUI layer to the screen, bars outside the 16:9 box
            LayoutForScreen();
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, Mathf.Max(0f, uiOffY)), white);
            GUI.DrawTexture(new Rect(0, UnityEngine.Screen.height - Mathf.Max(0f, uiOffY), UnityEngine.Screen.width, Mathf.Max(0f, uiOffY)), white);
            GUI.DrawTexture(new Rect(0, 0, Mathf.Max(0f, uiOffX), UnityEngine.Screen.height), white);
            GUI.DrawTexture(new Rect(UnityEngine.Screen.width - Mathf.Max(0f, uiOffX), 0, Mathf.Max(0f, uiOffX), UnityEngine.Screen.height), white);
            GUI.color = Color.white;
            GUI.matrix = Matrix4x4.TRS(new Vector3(uiOffX, uiOffY, 0f), Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            if (UnityEngine.Screen.height > UnityEngine.Screen.width) { // portrait: landscape-only game
                GUI.matrix = Matrix4x4.identity;
                GUI.color = new Color(.02f, .05f, .03f, 1f); GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), white); GUI.color = Color.white;
                var rot = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(UnityEngine.Screen.width * .055f), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
                rot.normal.textColor = Color.white;
                GUI.Label(new Rect(UnityEngine.Screen.width * .06f, UnityEngine.Screen.height * .42f, UnityEngine.Screen.width * .88f, UnityEngine.Screen.height * .18f), "ROTATE YOUR PHONE\nlandscape only", rot);
                return;
            }
            if (big == null) {
                big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
                mid = new GUIStyle(GUI.skin.label) { fontSize = 18 };
                small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
                tiny = new GUIStyle(GUI.skin.label) { fontSize = 12 };
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold, wordWrap = true };
                foreach (var s in new[] { big, mid, small, titleStyle, tiny }) s.normal.textColor = Color.white;
                circleTex = MakeCircle(96, false); ringTex = MakeCircle(96, true); bombTex = MakeBomb(); gearTex = MakeGear(); lensTex = MakeLens();
            }
            if (phase == "menu") { DrawHome(); return; }
            if (phase == "room") { DrawRoom(); return; }
            if (phase == "help") { DrawHelp(); return; }
            if (phase == "lobby") { DrawLobby(); return; }
            if (phase == "skills") { DrawSkills(); return; }
            if (phase == "victory") { DrawVictoryOverlay(); return; }
            if (phase == "play") GUI.DrawTexture(new Rect(VW / 2 - 3, VH / 2 - 3, 6, 6), white); // center crosshair (camera-forward aiming)
            { // FPS readout, always on (Ahmed's phone is the only real device we have); green >=50, yellow >=30, red below
                var fs = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                GUI.color = new Color(0, 0, 0, .55f); GUI.DrawTexture(new Rect(VW / 2 - 70, 2, 140, 16), white);
                GUI.color = fpsShown >= 50 ? new Color(.5f, 1f, .5f) : fpsShown >= 30 ? new Color(1f, .9f, .4f) : new Color(1f, .45f, .4f);
                GUI.Label(new Rect(VW / 2 - 70, 2, 140, 16), Mathf.RoundToInt(fpsShown) + " FPS  " + (fpsShown > 0 ? (1000f / fpsShown).ToString("F0") : "-") + " ms", fs);
                GUI.color = Color.white;
            }
            if (roomHost) { // room host debug (my instrumentation): proves whether peer frames arrive and get seated
                var hs = new GUIStyle(tiny) { fontStyle = FontStyle.Bold };
                hs.normal.textColor = new Color(.7f, 1f, .8f);
                GUI.color = new Color(0, 0, 0, .5f); GUI.DrawTexture(new Rect(4, 22, 330, 16), white); GUI.color = Color.white;
                GUI.Label(new Rect(6, 23, 330, 15), $"msgs {msgsSeen} last {lastKind} joins {joinsSeated} {lastSeated}", hs);
            }
            if (clientUrl != null || netClient) {
                if (phase == "wait") { GUI.Label(new Rect(VW / 2 - 100, VH / 2, 220, 40), "CONNECTING...", big); return; }
                if (phase == "over") { GUI.Label(new Rect(VW / 2 - 120, VH / 2, 260, 40), "MATCH OVER", big); return; }
                DrawClientHud();
                return;
            }
            if (core == null) return;
            var st = core.ById("p0");
            float t = Mathf.Max(0, Rules.MATCH_SECONDS - core.time);

            // top-left vitals panel (footage f011: TIME in seconds, HP bar + C-data bar, chip-gen text) - phone-safe single column, nothing outside its panel
            var hdrStyle = new GUIStyle(tiny) { fontStyle = FontStyle.Bold };
            hdrStyle.normal.textColor = Color.white;
            GUI.color = new Color(.05f, .08f, .07f, .78f); GUI.DrawTexture(new Rect(19, 3, 52, 17), white); // dark plate so the header reads over bright sky
            GUI.color = new Color(.55f, 1f, .70f, 1f);
            GUI.Label(new Rect(21, 5, 70, 14), "TIME", hdrStyle);
            GUI.color = Color.white;
            var bigT = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(33.6f - 40, 35.6f - 15, 80, 30), Mathf.CeilToInt(t).ToString(), bigT);
            {   // HP: dark track, lost health in red, then the green fill (measured from the original frame)
                float hx = 89, hy = 24f, hw = 297f, hh = 12f;
                GUI.color = new Color(.05f, .05f, .05f, .75f); GUI.DrawTexture(new Rect(hx - 1, hy - 1, hw + 2, hh + 2), white);
                GUI.color = new Color(.75f, .12f, .10f, .95f); GUI.DrawTexture(new Rect(hx, hy, hw, hh), white);
                GUI.color = new Color(.22f, .78f, .28f); GUI.DrawTexture(new Rect(hx, hy, hw * Mathf.Clamp01(ents[0].hp / 100f), hh), white);
                GUI.color = Color.white;
                var hps = new GUIStyle(tiny) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(hx + 4, hy - 1, 80, hh + 2), ((int)Mathf.Max(0, ents[0].hp)).ToString(), hps);
            }
            {   // thin blue stamina bar under the HP bar
                float sx = 89, sy = 46.5f, sw = 196f, sh = 4.2f;
                GUI.color = new Color(1, 1, 1, .16f); GUI.DrawTexture(new Rect(sx, sy, sw, sh), white);
                GUI.color = new Color(.30f, .58f, .95f, .95f); GUI.DrawTexture(new Rect(sx, sy, sw * Mathf.Clamp01(stam), sh), white);
                GUI.color = Color.white;
            }
            GUI.color = new Color(.05f, .08f, .07f, .78f); GUI.DrawTexture(new Rect(20, 58, 62, 17), white); // same dark plate as TIME
            GUI.color = new Color(.55f, 1f, .70f, 1f);
            GUI.Label(new Rect(22, 60, 90, 14), "C-data", hdrStyle);
            {   // C-data gauge: three notches, value always readable
                float cx2 = 15.4f, cy3 = 75.1f, cw = 202.5f, chh = 15.1f;
                GUI.color = new Color(.05f, .05f, .05f, .85f); GUI.DrawTexture(new Rect(cx2 - 1.5f, cy3 - 1.5f, cw + 3, chh + 3), white);
                GUI.color = new Color(1, 1, 1, .22f); GUI.DrawTexture(new Rect(cx2, cy3, cw, chh), white);
                GUI.color = GOLD;
                for (int g = 0; g < 3; g++) {
                    float seg = Mathf.Clamp01((st.cdata / 100f) * 3f - g);
                    if (seg > 0) GUI.DrawTexture(new Rect(cx2 + g * 68, cy3, 65 * seg, chh), white);
                }
                GUI.color = new Color(.05f, .05f, .05f, .55f); // notch separators, so an empty gauge still reads as a gauge
                for (int g = 1; g < 3; g++) GUI.DrawTexture(new Rect(cx2 + g * 68 - 1.5f, cy3, 3, chh), white);
                GUI.color = Color.white;
                var cds = new GUIStyle(tiny) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
                cds.normal.textColor = Color.white;
                var cdsShadow = new GUIStyle(cds); cdsShadow.normal.textColor = new Color(0, 0, 0, .85f);
                string cdt = st.cdata + "/" + Rules.CDATA_MAX;
                GUI.Label(new Rect(cx2 + 1, cy3 + 1, cw - 4, chh), cdt, cdsShadow);
                GUI.Label(new Rect(cx2, cy3, cw - 4, chh), cdt, cds);
            }
            {   // rank strip: crown + rank text, then the leaf/chip count
                float rx = 5.8f, ry = 123.7f, rw = 212.1f, rh = 18.9f;
                GUI.color = new Color(.05f, .05f, .05f, .62f); GUI.DrawTexture(new Rect(rx, ry, rw, rh), white);
                GUI.color = GOLD;
                GUI.Label(new Rect(rx + 2, ry + 1, 26, rh - 2), "#" + core.RankOf("p0"), tiny);
                GUI.color = Color.white;
                var rk = new GUIStyle(tiny) { fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(rx + 30, ry + 1, 110, rh - 2), ents[0].name, rk);
                GUI.color = new Color(.35f, 1f, .85f);
                GUI.Label(new Rect(rx + 148, ry + 1, 62, rh - 2), st.chips + " / 6", tiny);
                GUI.color = Color.white;
            }

            // kill feed: red banner upper-center (latest) + small history below, original-style (VERIFIED S7)
            // suppressed while knocked out (placement/spectate owns center) and while channeling (radial owns center)
            bool dead = ents.Count > 0 && !ents[0].alive;
            if (feed.Count > 0 && !dead && chanType == null) {
                GUI.color = new Color(.02f, .1f, .05f, .85f);
                GUI.DrawTexture(new Rect(VW / 2 - 230, 144, 460, 24), white);
                GUI.color = Color.white;
                var bnr = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
                GUI.Label(new Rect(VW / 2 - 230, 146, 460, 22), feed[0], bnr);
            }
            // feed history: small lines under the latest banner (same suppression as the banner)
            if (!dead && chanType == null) for (int i = 1; i < feed.Count && i < 3; i++) {
                GUI.color = new Color(0, 0, 0, .42f);
                GUI.DrawTexture(new Rect(VW / 2 - 160, 172 + (i - 1) * 18, 320, 16), white);
                GUI.color = Color.white;
                var hs = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
                GUI.Label(new Rect(VW / 2 - 160, 172 + (i - 1) * 18, 320, 16), feed[i], hs);
            }

            // banner
            if (bannerT > 0) {
                bannerT -= Time.deltaTime;
                GUI.color = new Color(0, 0, 0, .7f);
                GUI.DrawTexture(new Rect(VW / 2 - 200, VH * .12f, 400, 40), white);
                var bs = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter, fontSize = banner == "FINISH!!" ? 32 : 19, fontStyle = FontStyle.Bold };
                bs.normal.textColor = banner == "FINISH!!" ? new Color(.4f, 1f, .5f) : THEME_ACCENT; // footage f039: green FINISH!!
                GUI.color = bs.normal.textColor;
                GUI.Label(new Rect(VW / 2 - 200, VH * .12f, 400, 40), banner, bs);
                GUI.color = Color.white;
            }

            // tower conversion prompt, world-anchored (VERIFIED V1: "chip generation possible" + gauge at the tower)
            if (phase == "play" && ents.Count > 0 && ents[0].alive && Vector3.Distance(ents[0].pos, towerPos) < 3.2f) {
                var tp = W2S(towerPos + Vector3.up * 5f);
                if (tp.z > 0) {
                    // clamp on-screen so the prompt never slides off the top/bottom edge when the camera tilts
                    tp.x = Mathf.Clamp(tp.x, 140f, VW - 140f);
                    float ty = Mathf.Clamp(VH - tp.y, 72f, VH - 40f);
                    var tps = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                    GUI.color = new Color(0, 0, 0, .6f); GUI.DrawTexture(new Rect(tp.x - 130, ty - 56, 260, 84), white);
                    if (chanType == "convert") { // footage f054: "chip generating ...46%" channel at the tower
                        tps.normal.textColor = GOLD;
                        GUI.color = GOLD;
                        GUI.Label(new Rect(tp.x - 130, ty - 54, 260, 22), "CHIP GENERATING ..." + (int)((1 - chanT / CHAN_CONVERT) * 100) + "%", tps);
                        GUI.color = Color.white;
                        Bar(tp.x - 110, ty - 30, 180, 8, 1 - chanT / CHAN_CONVERT, GOLD, "");
                        GUI.backgroundColor = new Color(1f, .5f, .35f, .95f);
                        if (GUI.Button(new Rect(tp.x - 100, ty - 14, 200, 24), "CANCEL", btnStyle)) CancelChannel("CANCELLED");
                        GUI.backgroundColor = Color.white;
                    } else if (core.CanConvert("p0")) {
                        int gain = st.cdata >= Rules.CDATA_MAX ? 2 : 1;
                        GUI.color = GOLD;
                        tps.normal.textColor = GOLD;
                        GUI.Label(new Rect(tp.x - 130, ty - 54, 260, 22), "CHIP GENERATION POSSIBLE", tps);
                        GUI.color = Color.white;
                        Bar(tp.x - 110, ty - 30, 180, 8, st.cdata / 100f, new Color(.95f, .76f, 0), st.cdata + "/100");
                        GUI.backgroundColor = new Color(1f, .85f, .3f, .95f);
                        if (GUI.Button(new Rect(tp.x - 100, ty - 14, 200, 24), "CONVERT +" + gain + " CHIP" + (gain > 1 ? "S" : ""), btnStyle)) TryConvert();
                        GUI.backgroundColor = Color.white;
                    } else {
                        GUI.color = Color.white;
                        GUI.Label(new Rect(tp.x - 130, ty - 54, 260, 22), "CHIP TOWER - NEED 50 C-DATA", tps);
                        Bar(tp.x - 110, ty - 30, 180, 8, st.cdata / 100f, new Color(.95f, .76f, 0), st.cdata + "/100");
                    }
                    GUI.color = Color.white;
                }
            }


            // world-space distance markers (footage f011: floating "54m" markers over supplies and revealed enemies)
            void Marker(Vector3 pos, string txt, Color c) {
                var sp = W2S(pos);
                if (sp.z <= 0 || sp.x < 40 || sp.x > VW - 40) return;
                float sy = VH - sp.y;
                if (sy < 40 || sy > VH - 40) return;
                var mst = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold };
                GUI.color = new Color(0, 0, 0, .55f); GUI.DrawTexture(new Rect(sp.x - 36, sy - 34, 72, 17), white);
                GUI.color = c; GUI.Label(new Rect(sp.x - 40, sy - 34, 80, 16), txt, mst); GUI.color = Color.white;
            }
            // Supply crate marker: a gold distance plate when the crate is on screen, and a gold plate pinned to the screen
            // edge with a direction when it is off screen or behind the camera, so a drop is never lost (MY tuning: inset).
            void CrateMarker() {
                if (crate == null) return;
                var cp = crate.transform.position;
                int d = (int)Vector3.Distance(ents[0].pos, cp);
                var sp = W2S(cp + Vector3.up * 1.4f);
                if (sp.z > 0 && sp.x > 40 && sp.x < VW - 40 && (VH - sp.y) > 40 && (VH - sp.y) < VH - 40) { Marker(cp + Vector3.up * 1.4f, d + "m", GOLD); return; }
                var cam = Camera.main; if (cam == null) return;
                var l = cam.transform.InverseTransformDirection(cp + Vector3.up * 1.4f - cam.transform.position);
                var d2 = new Vector2(l.x, l.y);
                if (l.z < 0f) d2 = -d2;
                if (d2.sqrMagnitude < 1e-4f) d2 = Vector2.up;
                d2.Normalize();
                float ex = VW * .5f + d2.x * (VW * .5f - 58f), ey = VH * .5f - d2.y * (VH * .5f - 58f);
                var est = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold };
                GUI.color = new Color(0f, 0f, 0f, .6f); GUI.DrawTexture(new Rect(ex - 42, ey - 21, 84, 36), white);
                GUI.color = GOLD;
                GUI.Label(new Rect(ex - 42, ey - 22, 84, 16), "SUPPLY", est);
                GUI.Label(new Rect(ex - 42, ey - 8, 84, 16), d + "m", est);
                GUI.color = Color.white;
            }
            if (crate != null) CrateMarker();
            foreach (var e in ents) {
                if (e.id == "p0" || !e.alive) continue;
                if (revealed.TryGetValue(e.id, out float ru2) && core.time < ru2)
                    Marker(e.pos + Vector3.up * 2.2f, e.name + " " + (int)Vector3.Distance(ents[0].pos, e.pos) + "m", new Color(1f, .3f, .25f));
            }

            // craft / supply channel radial, center-screen (footage f022 "BIM crafting" + f053 "collecting supplies": circular CANCEL)
            if (chanType is "craft" or "supply") {
                float dur = chanType == "craft" ? CHAN_CRAFT : CHAN_SUPPLY;
                float f = 1 - chanT / dur;
                float cx2 = VW / 2f, cy2 = VH * .4f, rr = 66;
                GUI.color = new Color(0, 0, 0, .65f); GUI.DrawTexture(new Rect(cx2 - rr, cy2 - rr, rr * 2, rr * 2), circleTex);
                GUI.color = chanType == "craft" ? THEME_ACCENT : new Color(1f, .35f, .28f);
                GUI.DrawTexture(new Rect(cx2 - rr + 5, cy2 - rr + 5, rr * 2 - 10, rr * 2 - 10), ringTex);
                GUI.color = Color.white;
                var cst = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(cx2 - 90, cy2 - 36, 180, 52), chanType == "craft" ? "BIM CRAFTING\n" + chanArg.ToUpper() : "COLLECTING\nSUPPLIES", cst);
                GUI.Label(new Rect(cx2 - 90, cy2 + 10, 180, 26), (int)(f * 100) + "%", cst);
                GUI.backgroundColor = new Color(1f, .3f, .25f, .95f);
                if (GUI.Button(new Rect(cx2 - 60, cy2 + rr + 10, 120, 28), "CANCEL", btnStyle)) CancelChannel("CANCELLED");
                GUI.backgroundColor = Color.white;
            }

            // full-screen orange blast wash (original: close blast floods the screen orange)
            if (blastOrangeT > 0) {
                GUI.color = new Color(1f, .45f, .08f, blastOrangeT * .55f);
                GUI.DrawTexture(new Rect(0, 0, VW, VH), white);
                GUI.color = Color.white;
            }

            // red damage vignette on the screen edges (footage f019)
            if (hurtFlashT > 0) {
                GUI.color = new Color(1f, .08f, .05f, hurtFlashT * .6f);
                GUI.DrawTexture(new Rect(-24, -24, VW + 48, VH + 48), ringTex);
                GUI.color = Color.white;
            }

            // danger markers: red pulse + distance over live enemy BIMs near the player (footage t0404: red "9.6m" marker)
            if (ents[0].alive) {
                bool imminent = false;
                foreach (var b in bims) {
                    if (b.owner == "p0" || b.fuse <= 0) continue;
                    float d = Vector3.Distance(b.pos, ents[0].pos);
                    if (d > 30f) continue;
                    if (!b.placed && b.fuse < 1.5f && d < 13f) imminent = true;
                    Vector3 sp3 = W2S(b.pos + Vector3.up * .8f);
                    if (sp3.z < 0) continue;
                    float sx = sp3.x, sy = VH - sp3.y;
                    float pulse = 1f + .3f * Mathf.Sin(Time.time * 9f);
                    Dot(sx, sy, 9f * pulse, new Color(1f, .12f, .08f, .95f));
                    var dst = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold };
                    dst.normal.textColor = new Color(1f, .25f, .15f);
                    GUI.Label(new Rect(sx - 45, sy - 36, 90, 20), d.ToString("0.0") + "m", dst);
                }
                if (imminent) { // pulsing red edge warning: a live enemy BIM is about to blow within blast range
                    GUI.color = new Color(1f, .1f, .05f, .22f + .14f * Mathf.Sin(Time.time * 10f));
                    GUI.DrawTexture(new Rect(-24, -24, VW + 48, VH + 48), ringTex);
                    GUI.color = Color.white;
                }
            }

            // minimap: circular radar-style (footage f011)
            float ms = 121, mx0 = 809.5f, my0 = 14.5f, sc = ms / ARENA;
            float mcx = mx0 + ms / 2, mcy = my0 + ms / 2;
            bool InMap(float x, float y) { float dx = x - mcx, dy = y - mcy; return dx * dx + dy * dy < (ms / 2 - 3) * (ms / 2 - 3); }
            GUI.color = new Color(.07f, .14f, .06f, .9f);
            GUI.DrawTexture(new Rect(mx0, my0, ms, ms), circleTex);
            if (GUI.Button(new Rect(mx0 + 6, my0 + 6, ms - 12, ms - 12), "", GUIStyle.none) && !touchDevice) { Debug.Log("BTN minimap tap radarCd=" + radarCd); FireRadar(); } // touch: tapping the minimap fires the radar (magnifier button stays as a second route)
            GUI.color = new Color(.35f, .4f, .45f);
            foreach (var o in obstacles) {
                float ox = mcx + o.center.x * sc, oy = mcy + o.center.z * sc;
                if (InMap(ox, oy)) GUI.DrawTexture(new Rect(ox - o.extents.x * sc, oy - o.extents.z * sc, o.extents.x * 2 * sc, o.extents.z * 2 * sc), white);
            }
            Dot(mcx + towerPos.x * sc, mcy + towerPos.z * sc, 5, GOLD);
            GUI.color = new Color(.95f, .76f, 0);
            foreach (var pk in pickups) if (pk.active) { float px2 = mcx + pk.pos.x * sc, py2 = mcy + pk.pos.z * sc; if (InMap(px2, py2)) GUI.DrawTexture(new Rect(px2 - 1, py2 - 1, 3, 3), white); }
            if (crate != null) { float kx = mcx + crate.transform.position.x * sc, ky = mcy + crate.transform.position.z * sc; if (InMap(kx, ky)) Dot(kx, ky, 5 + Mathf.RoundToInt(Mathf.PingPong(core.time * 3f, 2f)), new Color(1f, .95f, .55f)); }
            bool finder = ents[0].style == "finder";
            foreach (var e in ents) {
                if (!e.alive) continue;
                bool vis = e.id == "p0"
                    || (revealed.TryGetValue(e.id, out float ru) && core.time < ru)
                    || (finder && Vector3.Distance(e.pos, ents[0].pos) < 20f); // Finder passive: wider radar
                if (!vis) continue;
                float ex2 = mcx + e.pos.x * sc, ey2 = mcy + e.pos.z * sc;
                if (InMap(ex2, ey2)) Dot(ex2, ey2, e.id == "p0" ? 4 : 3, e.id == "p0" ? Color.white : new Color(1f, .3f, .25f));
            }
            {   // view cone from the player dot (original round minimap with view cone)
                float pcx = mcx + ents[0].pos.x * sc, pcy = mcy + ents[0].pos.z * sc;
                float ang = Mathf.Atan2(-Mathf.Cos(camYaw), -Mathf.Sin(camYaw));
                GUI.color = new Color(.80f, .97f, 1f, .20f);
                for (int k = -3; k <= 3; k++) {
                    float a2 = ang + k * .095f;
                    for (int rr = 7; rr <= 36; rr += 4) {
                        float qx = pcx + Mathf.Cos(a2) * rr, qy = pcy + Mathf.Sin(a2) * rr;
                        if (InMap(qx, qy)) GUI.DrawTexture(new Rect(qx - 2, qy - 2, 4, 4), white);
                    }
                }
                GUI.color = Color.white;
            }
            if (waveT >= 0) { // expanding radar wave ring
                GUI.color = new Color(.4f, 1f, .9f, .9f);
                float wr = waveT / 1.6f * 40f * sc;
                float wcx = mcx + ents[0].pos.x * sc, wcy = mcy + ents[0].pos.z * sc;
                for (int k = 0; k < 28; k++) {
                    float a = k / 28f * Mathf.PI * 2;
                    float wx2 = wcx + Mathf.Cos(a) * wr, wy2 = wcy + Mathf.Sin(a) * wr;
                    if (InMap(wx2, wy2)) GUI.DrawTexture(new Rect(wx2 - 1, wy2 - 1, 2, 2), white);
                }
            }
            GUI.color = new Color(.45f, 1f, .8f, .8f); // holo ring frame
            GUI.DrawTexture(new Rect(mx0 - 1, my0 - 1, ms + 2, ms + 2), ringTex);
            GUI.color = new Color(.80f, .95f, .88f, .85f);
            for (int k = 0; k < 12; k++) { // tick marks around the ring
                float a2 = k * Mathf.PI / 6f;
                float tx2 = mcx + Mathf.Cos(a2) * (ms / 2f - 5f), ty2 = mcy + Mathf.Sin(a2) * (ms / 2f - 5f);
                GUI.DrawTexture(new Rect(tx2 - 2, ty2 - 2, 4, 4), white);
            }
            GUI.color = Color.white;
            var cs = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            cs.normal.textColor = new Color(.70f, 1f, .90f);
            GUI.color = new Color(0, 0, 0, .55f); GUI.DrawTexture(new Rect(mcx - 11, my0 + 1, 22, 20), white); GUI.color = Color.white;
            GUI.Label(new Rect(mcx - 11, my0 + 2, 22, 18), "N", cs);

            // knocked out: pink placement + spectate (footage f026 elimination placement + spectate mode)
            if (!ents[0].alive) {
                var st2 = core.ById("p0");
                int rk = st2.place > 0 ? st2.place : core.RankOf("p0"); // frozen placement at elimination
                string ord = rk == 1 ? "1ST" : rk == 2 ? "2ND" : rk == 3 ? "3RD" : rk + "TH";
                var ps2 = new GUIStyle(titleStyle) { fontSize = 56 }; ps2.normal.textColor = new Color(1f, .35f, .6f);
                GUI.Label(new Rect(0, VH * .28f, VW, 70), ord, ps2);
                var ds = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                ds.normal.textColor = new Color(1f, .42f, .37f);
                GUI.color = new Color(.02f, .06f, .04f, .78f); // dark backing so the red line reads over foliage
                GUI.DrawTexture(new Rect(VW / 2 - 240, VH * .28f + 71, 480, 56), white);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, VH * .28f + 76, VW, 26), st2.respawnT > 0f ? "DOWN - RESPAWNING IN " + Mathf.CeilToInt(st2.respawnT) + "S" : "KNOCKED OUT", ds);
                GUI.color = Color.white;
                var rs = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, VH * .28f + 102, VW, 22), st2.respawnT > 0f ? "-1 CHIP  -  BACK IN " + Mathf.CeilToInt(st2.respawnT) + "S" : "SPECTATING UNTIL MATCH END", rs);
            }

            // ---- controls: original BTOOOM layout (VERIFIED S7 playguide) ----
            float H = VH, W = VW;
            var ctr = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var ctrBig = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var ctr9 = new GUIStyle(ctr) { fontSize = 9 };

            // round BIM switch (original layout: centre 0.691w, 0.722h, radius 0.025w): icon + count, cycles the slot
            {
                int sk = ents[0].sel;
                int scnt2 = sk < 1 ? -1 : core.BimCount("p0", BIM_TYPES[sk]);
                float bx = 663, by = 390;
                GUI.color = new Color(.16f, .18f, .22f, .92f); GUI.DrawTexture(new Rect(bx - 24, by - 24, 48, 48), circleTex);
                GUI.color = BIM_COL[sk]; GUI.DrawTexture(new Rect(bx - 14, by - 18, 28, 28), bombTex);
                GUI.color = Color.white;
                if (GUI.Button(new Rect(bx - 24, by - 24, 48, 48), "", GUIStyle.none) && !touchDevice) { Debug.Log("BTN bim switch from sel=" + ents[0].sel);
                    for (int n = 1; n <= BIM_TYPES.Length; n++) { int k2 = (ents[0].sel + n) % BIM_TYPES.Length; if (k2 == 0 || core.BimCount("p0", BIM_TYPES[k2]) > 0) { ents[0].sel = k2; break; } }
                }
                var yl = new GUIStyle(ctr9); yl.normal.textColor = new Color(1f, .85f, .25f, 1f);
                GUI.Label(new Rect(bx - 26, by + 18, 52, 14), scnt2 < 0 ? "x5" : "x" + scnt2, yl);
                var gm = GUI.matrix;
                GUIUtility.RotateAroundPivot(35f, new Vector2(731, 446));
                GUI.backgroundColor = new Color(1f, 1f, 1f, .20f);
                if (GUI.Button(new Rect(731 - 53, 446 - 16, 106, 33), "ESCAPE", new GUIStyle(btnStyle) { fontSize = 11 }) && !touchDevice) { gearOpen = !gearOpen; Debug.Log("BTN escape gearOpen=" + gearOpen); }
                GUI.matrix = gm;
                GUI.backgroundColor = Color.white;
            }
            // action pill (original: context button at 0.855w, 0.539h - "Action" glowing when a crate is in reach, otherwise "Jump")
            {
                bool nearCrate = crate != null && Vector3.Distance(ents[0].pos, crate.transform.position) < 3.2f;
                GUI.color = nearCrate ? new Color(1f, .85f, .25f, .95f) : new Color(.16f, .62f, .42f, .92f);
                GUI.DrawTexture(new Rect(821 - 56, 291 - 15, 112, 31), circleTex);
                GUI.color = Color.white;
                if (GUI.Button(new Rect(821 - 56, 291 - 15, 112, 31), nearCrate ? "Action" : "Jump", new GUIStyle(btnStyle) { fontSize = 12 }) && !touchDevice) {
                    Debug.Log("BTN jump/action near=" + nearCrate); if (!nearCrate) wantJump = true;
                }
            }
            // right side is only the action pill, the round BIM button, the escape pill and the camera pad (original)

            // bottom cluster (measured): CRAFT box, BIM SELECT panel with four slot pips, selected-icon box
            {
                float cy4 = 504, ch4 = 49;
                int selCnt = ents[0].sel < 1 ? -1 : core.BimCount("p0", BIM_TYPES[ents[0].sel]);
                GUI.backgroundColor = new Color(.95f, .76f, 0, ents[0].sel >= 1 && st.materials >= core.RecipeCost("p0", BIM_TYPES[ents[0].sel]) ? .95f : .35f);
                if (GUI.Button(new Rect(430 - 35, cy4 - ch4 / 2, 70, ch4), "CRAFT", new GUIStyle(btnStyle) { fontSize = 12 }) && !touchDevice) { craftOpen = !craftOpen; bimOpen = false; }
                { var matSt = new GUIStyle(btnStyle) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter }; matSt.normal.textColor = new Color(.4f, 1f, .9f);
                  GUI.color = new Color(0, 0, 0, .5f); GUI.DrawTexture(new Rect(430 - 35, cy4 - ch4 / 2 - 19, 70, 17), white); GUI.color = Color.white;
                  GUI.Label(new Rect(430 - 35, cy4 - ch4 / 2 - 19, 70, 17), "MAT " + st.materials, matSt); }
                if (craftOpen) DrawCraftList(st, cy4, ch4);
                GUI.backgroundColor = new Color(1f, 1f, 1f, .18f);
                if (GUI.Button(new Rect(525 - 52, cy4 - ch4 / 2, 105, ch4), "", new GUIStyle(btnStyle)) && !touchDevice) { bimOpen = !bimOpen; Debug.Log("BTN bimselect open=" + bimOpen); }
                GUI.backgroundColor = Color.white;
                for (int k = 0; k < BIM_TYPES.Length; k++) {
                    GUI.color = ents[0].sel == k ? new Color(1f, .85f, .25f, 1f) : new Color(1f, 1f, 1f, .30f);
                    GUI.DrawTexture(new Rect(525 - 52 + 10 + k * 18, cy4 - 15, 12, 10), white);
                }
                GUI.color = Color.white;
                GUI.Label(new Rect(525 - 52, cy4 + 2, 105, 18), "BIM SELECT", new GUIStyle(btnStyle) { fontSize = 12, alignment = TextAnchor.MiddleCenter });
                // Ahmed 2026-12-05: this was a bare 45 px icon with no word on it, so there was no way to find out that tapping it throws.
                // It is now a named, wider, taller target that says THROW and still shows the selected bomb and its count.
                float thw = 104f, thh = 58f, thx = 585f, thy = cy4 - thh / 2;
                GUI.backgroundColor = new Color(.95f, .76f, 0, .92f);
                if (GUI.Button(new Rect(thx, thy, thw, thh), "", new GUIStyle(btnStyle)) && !touchDevice) { wantThrow = true; Debug.Log("BTN throw sel=" + ents[0].sel); }
                GUI.backgroundColor = Color.white;
                GUI.Label(new Rect(thx + 4, thy + 4, thw - 8, 18), "THROW", new GUIStyle(btnStyle) { fontSize = 14, alignment = TextAnchor.MiddleCenter });
                if (ents[0].sel < 1 || core.BimCount("p0", BIM_TYPES[ents[0].sel]) != 0) {
                    GUI.color = BIM_COL[ents[0].sel]; GUI.DrawTexture(new Rect(thx + thw / 2 - 26, thy + 25, 24, 24), bombTex);
                    GUI.color = Color.white;
                    var ibs = new GUIStyle(ctr9); ibs.normal.textColor = new Color(1f, .85f, .25f, 1f);
                    GUI.Label(new Rect(thx + thw / 2 + 2, thy + 31, 34, 14), selCnt < 0 ? "x5" : "x" + selCnt, ibs);
                } else {
                    GUI.Label(new Rect(thx + 30, thy + 31, 44, 16), "Empty", new GUIStyle(ctr9));
                }
                if (bimOpen) {
                    float lx = 525 - 165, ly = cy4 - ch4 / 2 - 78;
                    GUI.color = new Color(.02f, .10f, .05f, .95f);
                    GUI.DrawTexture(new Rect(lx, ly, 330, 74), white);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(lx, ly + 2, 330, 14), "BIM SELECT", new GUIStyle(ctr9));
                    for (int k = 0; k < BIM_TYPES.Length; k++) {
                        float sx2 = lx + 10 + k * 62;
                        GUI.backgroundColor = ents[0].sel == k ? new Color(.95f, .76f, 0, .85f) : new Color(1f, 1f, 1f, .16f);
                        if (GUI.Button(new Rect(sx2, ly + 18, 56, 48), "", new GUIStyle(btnStyle))) { ents[0].sel = k; bimOpen = false; }
                        GUI.backgroundColor = Color.white;
                        int kc = k < 1 ? -1 : core.BimCount("p0", BIM_TYPES[k]);
                        if (k < 1 || kc > 0) {
                            GUI.color = BIM_COL[k]; GUI.DrawTexture(new Rect(sx2 + 15, ly + 22, 26, 26), bombTex);
                            GUI.color = Color.white;
                            var ks = new GUIStyle(ctr9); ks.normal.textColor = new Color(1f, .85f, .25f, 1f);
                            GUI.Label(new Rect(sx2, ly + 48, 56, 14), kc < 0 ? "x5" : "x" + kc, ks);
                        } else {
                            GUI.Label(new Rect(sx2, ly + 36, 56, 14), "Empty", new GUIStyle(ctr9));
                        }
                    }
                }
            }
            // gear + radar magnifier beside the minimap (positions VERIFIED S7; gear menu contents are MODERN PROPOSAL)
            GUI.backgroundColor = new Color(.85f, .87f, .90f, .55f);
            if (GUI.Button(new Rect(761 - 22, 39 - 20, 45, 41), "", new GUIStyle(btnStyle)) && !touchDevice) { gearOpen = !gearOpen; Debug.Log("BTN gear gearOpen=" + gearOpen); }
            GUI.backgroundColor = Color.white;
            GUI.color = new Color(1f, 1f, 1f, 1f);
            GUI.DrawTexture(new Rect(761 - 17, 39 - 17, 34, 34), gearTex);
            GUI.color = Color.white;
            GUI.backgroundColor = radarCd <= 0 ? new Color(.55f, .95f, .90f, .75f) : new Color(.6f, .62f, .64f, .45f);
            if (GUI.Button(new Rect(787 - 16, 156 - 16, 32, 32), "", new GUIStyle(btnStyle)) && !touchDevice) { Debug.Log("BTN magnifier radarCd=" + radarCd); FireRadar(); }
            GUI.backgroundColor = Color.white;
            GUI.color = new Color(1f, 1f, 1f, radarCd <= 0 ? .95f : .5f);
            GUI.DrawTexture(new Rect(787 - 11, 156 - 11, 22, 22), lensTex);
            GUI.color = Color.white;
            // equipped skill icon, right edge (VERIFIED S7/V1: skill icons on the right edge)
            if (eqSkill > 0) {
                GUI.color = new Color(.6f, .85f, 1f, .9f);
                GUI.DrawTexture(new Rect(W - 46, H * .5f - 20, 40, 40), ringTex);
                GUI.color = Color.white;
                var sk = new GUIStyle(ctrBig);
                GUI.Label(new Rect(W - 46, H * .5f - 12, 40, 24), SKILL_SHORT[eqSkill] + skillLvl[eqSkill], sk);
                GUI.Label(new Rect(W - 56, H * .5f + 22, 60, 14), "SKILL", ctr9);
            }
            if (gearOpen) {
                GUI.color = new Color(.02f, .1f, .05f, .92f); GUI.DrawTexture(new Rect(W / 2 - 110, H / 2 - 70, 220, 140), white); GUI.color = Color.white;
                GUI.backgroundColor = new Color(.16f, .62f, .42f, .9f);
                if (GUI.Button(new Rect(W / 2 - 80, H / 2 - 44, 160, 36), "RESUME", btnStyle)) gearOpen = false;
                GUI.backgroundColor = new Color(1f, .5f, .35f, .9f);
                if (GUI.Button(new Rect(W / 2 - 80, H / 2 + 4, 160, 36), "QUIT TO MENU", btnStyle)) UnityEngine.SceneManagement.SceneManager.LoadScene(0);
                GUI.backgroundColor = Color.white;
            }

            // Move + Camera pads: always-visible circles, original-style
            GUI.color = new Color(1, 1, 1, .35f);
            void Pad(Vector2 c, float r) {
                float cxp = c.x, cyp = H - c.y;
                GUI.color = new Color(.10f, .11f, .12f, .72f);
                GUI.DrawTexture(new Rect(cxp - r, cyp - r, r * 2, r * 2), circleTex);
                GUI.color = new Color(.78f, .80f, .82f, .85f);
                GUI.DrawTexture(new Rect(cxp - r, cyp - r, r * 2, r * 2), ringTex);
                GUI.color = new Color(.55f, .58f, .60f, .9f);
                for (int k = 0; k < 8; k++) {
                    float a = k * Mathf.PI / 4f;
                    float tx = cxp + Mathf.Cos(a) * (r - 7f), ty = cyp + Mathf.Sin(a) * (r - 7f);
                    GUI.DrawTexture(new Rect(tx - 3, ty - 3, 6, 6), white);
                }
                GUI.color = new Color(.22f, .24f, .26f, .95f);
                GUI.DrawTexture(new Rect(cxp - r * .42f, cyp - r * .42f, r * .84f, r * .84f), circleTex);
                GUI.color = new Color(.55f, .58f, .60f, .55f);
                GUI.DrawTexture(new Rect(cxp - r * .30f, cyp - r * .34f, r * .60f, r * .46f), circleTex);
                GUI.color = Color.white;
            }
            Pad(MOVE_PAD, 79f);
            Pad(CAM_PAD, 66f);
            GUI.color = new Color(1, 1, 1, .5f);
            GUI.DrawTexture(new Rect(MOVE_PAD.x - 38, H - MOVE_PAD.y - 38, 76, 76), circleTex);
            GUI.DrawTexture(new Rect(CAM_PAD.x - 30, H - CAM_PAD.y - 30, 60, 60), circleTex);
            GUI.color = Color.white;
            GUI.Label(new Rect(MOVE_PAD.x - 38, H - MOVE_PAD.y - 12, 76, 24), "Move", ctr);
            GUI.Label(new Rect(CAM_PAD.x - 44, H - CAM_PAD.y - 12, 88, 24), "Camera", ctr);
            if (camFinger >= 0) { // knob feedback: the look pad shows your thumb offset, like the move pad
                GUI.color = new Color(1, 1, 1, .8f);
                GUI.DrawTexture(new Rect(CAM_PAD.x + camKnob.x - 14, H - (CAM_PAD.y + camKnob.y) - 14, 28, 28), circleTex);
                GUI.color = Color.white;
            }
            // context ACTION button (playguide_fig3): converts at the tower, claims a landed supply crate
            {
                string act = null;
                if (chanType == null && core.CanConvert("p0") && Vector3.Distance(ents[0].pos, towerPos) < 3.2f) act = "CONVERT";
                else if (chanType == null && crate != null && crateLanded && Vector3.Distance(ents[0].pos, crate.transform.position) < (ents[0].style == "tracker" ? 3.6f : 2.6f)) act = "CLAIM";
                if (act != null) {
                    GUI.color = new Color(.4f, 1f, .6f, .95f);
                    GUI.DrawTexture(new Rect(360 - 37, H - 110 - 37, 74, 74), ringTex);
                    GUI.color = Color.white;
                    if (CircleBtn(360, H - 110, 33, new Color(.1f, .45f, .28f, .92f), act, ctr)) { if (act == "CONVERT") TryConvert(); else StartChannel("supply"); }
                }
            }
            // aiming: dotted throw arc + CANCEL (playguide_fig3: visible trajectory while aiming, cancel button)
            // Aim arc (Ahmed 2026-12-05: "what does the throw arc mean?"). Shown only while he is actually aiming: camera thumb held, wind-up, or mouse hold.
            // It fades in/out (0.12 s / 0.5 s) so it reads as a response to the thumb, and ends in a landing ring where the bomb will come down. Fade rates are MY tuning.
            bool alive0 = phase == "play" && ents.Count > 0 && ents[0].alive;
            bool mouseAim = false;
            bool aimNow = alive0 && AimHeld();
            if (aimNow && ents[0].sel >= 1 && core != null && core.BimCount("p0", BIM_TYPES[ents[0].sel]) <= 0) aimNow = false; // empty slot: nothing to throw, no arc
            if (Event.current.type == EventType.Repaint) arcA = Mathf.MoveTowards(arcA, aimNow ? 1f : 0f, Time.unscaledDeltaTime / (aimNow ? .12f : .5f));
            if (alive0 && arcA > .01f) {
                var org = ents[0].pos + Vector3.up * 1.6f;
                Vector3 dir = new Vector3(-Mathf.Sin(camYaw), 0, -Mathf.Cos(camYaw));
                var vd = dir * THROW_V + Vector3.up * THROW_UP;
                Color ac = aimHoldT > AIM_ORANGE ? new Color(1f, .6f, .2f) : (ents[0].sel >= 0 && ents[0].sel < BIM_COL.Length ? Color.Lerp(Color.white, BIM_COL[ents[0].sel], .5f) : Color.white);
                Vector3 land = Vector3.zero; bool landed = false;
                for (int i2 = 1; i2 <= 24; i2++) {
                    float tt = i2 * .08f;
                    var pp = org + vd * tt + Vector3.down * (GRAV * .5f * tt * tt);
                    if (pp.y <= GroundH(pp.x, pp.z) + .15f) { land = pp; landed = true; break; }
                    var sp2 = W2S(pp);
                    if (sp2.z <= 0) break;
                    GUI.color = new Color(ac.r, ac.g, ac.b, arcA * (.95f - i2 * .025f));
                    GUI.DrawTexture(new Rect(sp2.x - 3f, VH - sp2.y - 3f, 6, 6), white);
                }
                if (landed) {
                    var sl = W2S(land);
                    if (sl.z > 0) { GUI.color = new Color(ac.r, ac.g, ac.b, arcA * .9f); GUI.DrawTexture(new Rect(sl.x - 20, VH - sl.y - 20, 40, 40), ringTex); }
                }
                GUI.color = Color.white;
                GUI.backgroundColor = new Color(1f, .5f, .35f, .9f);
                if (mouseAim && GUI.Button(new Rect(VW / 2 - 55, VH * .66f, 110, 28), "CANCEL", btnStyle)) ents[0].sel = 0;
                GUI.backgroundColor = Color.white;
            }
            if (stickOn) { // stick knob: base ring sits on the anchor, knob follows the thumb from it
                GUI.color = new Color(1, 1, 1, .30f);
                GUI.DrawTexture(new Rect(stickOrigin.x - 36, H - stickOrigin.y - 36, 72, 72), ringTex);
                GUI.color = new Color(1, 1, 1, .88f);
                GUI.DrawTexture(new Rect(stickOrigin.x + stick.x * STICK_KNOB - 17, H - (stickOrigin.y + stick.y * STICK_KNOB) - 17, 34, 34), circleTex);
                GUI.color = Color.white;
            }

            if (phase == "over") DrawResults();
        }

        // Client HUD for online mode: the same vitals panel and the same touch layout the host gets, drawn from the
        // latest snapshot, so a joining player is not blind (Ahmed 2026-12-06). Anything the client genuinely cannot
        // know yet (per-BIM counts, crafting recipe costs, crate state) is left out rather than faked.
        void DrawClientHud() {
            var me = ents.Count > 0 ? ents[0] : null;
            float remain = lastSnap != null ? lastSnap.remain : 0f;
            float H = VH, W = VW;
            var ctr = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var ctr9 = new GUIStyle(ctr) { fontSize = 9 };
            var hdrStyle = new GUIStyle(tiny) { fontStyle = FontStyle.Bold };
            hdrStyle.normal.textColor = Color.white;
            int BimCnt(int k) { // own per-BIM count from the snapshot; -1 means "not limited" (the timer bomb)
                if (me == null || k < 1) return -1;
                return k == 1 ? me.b1 : k == 2 ? me.b2 : me.b3;
            }

            // TIME: same plate, same type, same place as the host panel
            GUI.color = new Color(.05f, .08f, .07f, .78f); GUI.DrawTexture(new Rect(19, 3, 52, 17), white);
            GUI.color = new Color(.55f, 1f, .70f, 1f);
            GUI.Label(new Rect(21, 5, 70, 14), "TIME", hdrStyle);
            GUI.color = Color.white;
            var bigT = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(33.6f - 40, 35.6f - 15, 80, 30), Mathf.CeilToInt(Mathf.Max(0f, remain)).ToString(), bigT);

            if (me != null) {
                {   // HP: the host's measured bar, fed from my own entity in the snapshot
                    float hx = 89, hy = 24f, hw = 297f, hh = 12f;
                    GUI.color = new Color(.05f, .05f, .05f, .75f); GUI.DrawTexture(new Rect(hx - 1, hy - 1, hw + 2, hh + 2), white);
                    GUI.color = new Color(.75f, .12f, .10f, .95f); GUI.DrawTexture(new Rect(hx, hy, hw, hh), white);
                    GUI.color = new Color(.22f, .78f, .28f); GUI.DrawTexture(new Rect(hx, hy, hw * Mathf.Clamp01(me.hp / 100f), hh), white);
                    GUI.color = Color.white;
                    var hps = new GUIStyle(tiny) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
                    GUI.Label(new Rect(hx + 4, hy - 1, 80, hh + 2), ((int)Mathf.Max(0, me.hp)).ToString(), hps);
                }
                {   // thin blue stamina bar under the HP bar
                    float sx = 89, sy = 46.5f, sw = 196f, sh = 4.2f;
                    GUI.color = new Color(1, 1, 1, .16f); GUI.DrawTexture(new Rect(sx, sy, sw, sh), white);
                    GUI.color = new Color(.30f, .58f, .95f, .95f); GUI.DrawTexture(new Rect(sx, sy, sw * Mathf.Clamp01(me.stam), sh), white);
                    GUI.color = Color.white;
                }
                {   // C-data plate + three-notch gauge, same geometry as the host
                    GUI.color = new Color(.05f, .08f, .07f, .78f); GUI.DrawTexture(new Rect(20, 58, 62, 17), white);
                    GUI.color = new Color(.55f, 1f, .70f, 1f);
                    GUI.Label(new Rect(22, 60, 90, 14), "C-data", hdrStyle);
                    float cx2 = 15.4f, cy3 = 75.1f, cw = 202.5f, chh = 15.1f;
                    GUI.color = new Color(.05f, .05f, .05f, .85f); GUI.DrawTexture(new Rect(cx2 - 1.5f, cy3 - 1.5f, cw + 3, chh + 3), white);
                    GUI.color = new Color(1, 1, 1, .22f); GUI.DrawTexture(new Rect(cx2, cy3, cw, chh), white);
                    GUI.color = GOLD;
                    for (int g = 0; g < 3; g++) { float seg = Mathf.Clamp01((me.cdata / 100f) * 3f - g); if (seg > 0) GUI.DrawTexture(new Rect(cx2 + g * 68, cy3, 65 * seg, chh), white); }
                    GUI.color = new Color(.05f, .05f, .05f, .55f);
                    for (int g = 1; g < 3; g++) GUI.DrawTexture(new Rect(cx2 + g * 68 - 1.5f, cy3, 3, chh), white);
                    GUI.color = Color.white;
                    var cds = new GUIStyle(tiny) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
                    cds.normal.textColor = Color.white;
                    var cdsShadow = new GUIStyle(cds); cdsShadow.normal.textColor = new Color(0, 0, 0, .85f);
                    string cdt = me.cdata + "/" + Rules.CDATA_MAX;
                    GUI.Label(new Rect(cx2 + 1, cy3 + 1, cw - 4, chh), cdt, cdsShadow);
                    GUI.Label(new Rect(cx2, cy3, cw - 4, chh), cdt, cds);
                }
                {   // rank strip: my place by chips inside this snapshot, then the chip count
                    int rank = 1, chips = me.chips;
                    if (lastSnap != null) foreach (var es in lastSnap.ents) if (es.alive && es.chips > chips) rank++;
                    float rx = 5.8f, ry = 123.7f, rw = 212.1f, rh = 18.9f;
                    GUI.color = new Color(.05f, .05f, .05f, .62f); GUI.DrawTexture(new Rect(rx, ry, rw, rh), white);
                    GUI.color = GOLD;
                    GUI.Label(new Rect(rx + 2, ry + 1, 26, rh - 2), "#" + rank, tiny);
                    GUI.color = Color.white;
                    var rk = new GUIStyle(tiny) { fontStyle = FontStyle.Bold };
                    GUI.Label(new Rect(rx + 30, ry + 1, 110, rh - 2), me.name, rk);
                    GUI.color = new Color(.35f, 1f, .85f);
                    GUI.Label(new Rect(rx + 148, ry + 1, 62, rh - 2), chips + " / 6", tiny);
                    GUI.color = Color.white;
                }
            }

            // minimap: the host's circle, same geometry, drawn from the snapshot so a joiner can read the island
            {
                float ms = 121, mx0 = 809.5f, my0 = 14.5f, sc = ms / ARENA;
                float mcx = mx0 + ms / 2, mcy = my0 + ms / 2;
                bool InMap(float x, float y) { float dx = x - mcx, dy = y - mcy; return dx * dx + dy * dy < (ms / 2 - 3) * (ms / 2 - 3); }
                GUI.color = new Color(.07f, .14f, .06f, .9f);
                GUI.DrawTexture(new Rect(mx0, my0, ms, ms), circleTex);
                GUI.color = new Color(.35f, .4f, .45f);
                foreach (var o in obstacles) {
                    float ox = mcx + o.center.x * sc, oy = mcy + o.center.z * sc;
                    if (InMap(ox, oy)) GUI.DrawTexture(new Rect(ox - o.extents.x * sc, oy - o.extents.z * sc, o.extents.x * 2 * sc, o.extents.z * 2 * sc), white);
                }
                Dot(mcx + towerPos.x * sc, mcy + towerPos.z * sc, 5, GOLD);
                foreach (var e in ents) {
                    if (!e.alive) continue;
                    bool mine = e.id == myNetId;
                    if (!mine && !e.vis) continue; // an enemy shows only once the radar has revealed it
                    float ex2 = mcx + e.pos.x * sc, ey2 = mcy + e.pos.z * sc;
                    if (!InMap(ex2, ey2)) continue;
                    Dot(ex2, ey2, mine ? 4 : 3, mine ? Color.white : new Color(1f, .3f, .25f));
                }
                GUI.color = new Color(.45f, 1f, .8f, .8f); // holo ring frame
                GUI.DrawTexture(new Rect(mx0 - 1, my0 - 1, ms + 2, ms + 2), ringTex);
                GUI.color = new Color(.80f, .95f, .88f, .85f);
                for (int k = 0; k < 12; k++) { // tick marks around the ring, same as the host
                    float a2 = k * Mathf.PI / 6f;
                    float tx2 = mcx + Mathf.Cos(a2) * (ms / 2f - 5f), ty2 = mcy + Mathf.Sin(a2) * (ms / 2f - 5f);
                    GUI.DrawTexture(new Rect(tx2 - 2, ty2 - 2, 4, 4), white);
                }
                GUI.color = new Color(0, 0, 0, .55f); GUI.DrawTexture(new Rect(mcx - 11, my0 + 1, 22, 20), white); GUI.color = Color.white;
                var ns = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                ns.normal.textColor = new Color(.70f, 1f, .90f);
                GUI.Label(new Rect(mcx - 11, my0 + 1, 22, 20), "N", ns);
                GUI.color = Color.white;
            }

            // kill feed: latest banner plus two history lines, same place as the host
            if (feed.Count > 0) {
                GUI.color = new Color(.02f, .1f, .05f, .85f);
                GUI.DrawTexture(new Rect(VW / 2 - 230, 144, 460, 24), white);
                GUI.color = Color.white;
                var bnr = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
                GUI.Label(new Rect(VW / 2 - 230, 146, 460, 22), feed[0], bnr);
                for (int i = 1; i < feed.Count && i < 3; i++) {
                    GUI.color = new Color(0, 0, 0, .42f);
                    GUI.DrawTexture(new Rect(VW / 2 - 160, 172 + (i - 1) * 18, 320, 16), white);
                    GUI.color = Color.white;
                    var hs = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
                    GUI.Label(new Rect(VW / 2 - 160, 172 + (i - 1) * 18, 320, 16), feed[i], hs);
                }
            }

            // controls: the host's layout, so a joiner learns one screen
            int sel = me != null ? me.sel : 0;
            if (sel < 0 || sel >= BIM_TYPES.Length) sel = 0;
            {   // action pill (Jump; there is no crate state on the client yet)
                GUI.color = new Color(.16f, .62f, .42f, .92f);
                GUI.DrawTexture(new Rect(821 - 56, 291 - 15, 112, 31), circleTex);
                GUI.color = Color.white;
                if (GUI.Button(new Rect(821 - 56, 291 - 15, 112, 31), "Jump", new GUIStyle(btnStyle) { fontSize = 12 }) && !touchDevice) wantJump = true;
            }
            {   // round BIM switch: icon + slot name, cycles the selection
                float bx = 663, by = 390;
                GUI.color = new Color(.16f, .18f, .22f, .92f); GUI.DrawTexture(new Rect(bx - 24, by - 24, 48, 48), circleTex);
                GUI.color = BIM_COL[sel]; GUI.DrawTexture(new Rect(bx - 14, by - 18, 28, 28), bombTex);
                GUI.color = Color.white;
                if (GUI.Button(new Rect(bx - 24, by - 24, 48, 48), "", GUIStyle.none) && !touchDevice) sel = (sel + 1) % BIM_TYPES.Length;
                var yl = new GUIStyle(ctr9); yl.normal.textColor = new Color(1f, .85f, .25f, 1f);
                int selCnt2 = BimCnt(sel);
                GUI.Label(new Rect(bx - 26, by + 18, 52, 14), BIM_LABEL[sel] + (selCnt2 < 0 ? " x5" : selCnt2 > 0 ? " x" + selCnt2 : " -"), yl);
            }
            {   // bottom cluster: MAT, CRAFT, BIM SELECT with four slot pips, THROW
                float cy4 = 504, ch4 = 49;
                var matSt = new GUIStyle(btnStyle) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                matSt.normal.textColor = new Color(.4f, 1f, .9f);
                GUI.color = new Color(0, 0, 0, .5f); GUI.DrawTexture(new Rect(430 - 35, cy4 - ch4 / 2 - 19, 70, 17), white); GUI.color = Color.white;
                GUI.Label(new Rect(430 - 35, cy4 - ch4 / 2 - 19, 70, 17), "MAT " + (me != null ? me.mat : 0), matSt);
                GUI.backgroundColor = new Color(.95f, .76f, 0, .95f);
                if (GUI.Button(new Rect(430 - 35, cy4 - ch4 / 2, 70, ch4), "CRAFT", new GUIStyle(btnStyle) { fontSize = 12 }) && !touchDevice) wantCraft = true;
                GUI.backgroundColor = new Color(1f, 1f, 1f, .18f);
                if (GUI.Button(new Rect(525 - 52, cy4 - ch4 / 2, 105, ch4), "", new GUIStyle(btnStyle)) && !touchDevice) bimOpen = !bimOpen;
                GUI.backgroundColor = Color.white;
                for (int k = 0; k < BIM_TYPES.Length; k++) {
                    GUI.color = sel == k ? new Color(1f, .85f, .25f, 1f) : new Color(1f, 1f, 1f, .30f);
                    GUI.DrawTexture(new Rect(525 - 52 + 10 + k * 18, cy4 - 15, 12, 10), white);
                }
                GUI.color = Color.white;
                GUI.Label(new Rect(525 - 52, cy4 + 2, 105, 18), "BIM SELECT", new GUIStyle(btnStyle) { fontSize = 12, alignment = TextAnchor.MiddleCenter });
                float thw = 104f, thh = 58f, thx = 585f, thy = cy4 - thh / 2;
                GUI.backgroundColor = new Color(.95f, .76f, 0, .92f);
                if (GUI.Button(new Rect(thx, thy, thw, thh), "", new GUIStyle(btnStyle)) && !touchDevice) wantThrow = true;
                GUI.backgroundColor = Color.white;
                GUI.Label(new Rect(thx + 4, thy + 4, thw - 8, 18), "THROW", new GUIStyle(btnStyle) { fontSize = 14, alignment = TextAnchor.MiddleCenter });
                int selCnt = BimCnt(sel);
                GUI.color = BIM_COL[sel]; GUI.DrawTexture(new Rect(thx + thw / 2 - 26, thy + 25, 24, 24), bombTex);
                GUI.color = Color.white;
                if (selCnt < 0 || selCnt > 0) {
                    var ibs = new GUIStyle(ctr9); ibs.normal.textColor = new Color(1f, .85f, .25f, 1f);
                    GUI.Label(new Rect(thx + thw / 2 + 2, thy + 31, 34, 14), selCnt < 0 ? "x5" : "x" + selCnt, ibs);
                } else {
                    GUI.Label(new Rect(thx + 30, thy + 31, 44, 16), "Empty", new GUIStyle(ctr9));
                }
                if (bimOpen) { // slot picker (tap only): sets the selection the next input tick sends
                    float lx = 525 - 165, ly = cy4 - ch4 / 2 - 78;
                    GUI.color = new Color(.02f, .10f, .05f, .95f);
                    GUI.DrawTexture(new Rect(lx, ly, 330, 74), white);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(lx, ly + 2, 330, 14), "BIM SELECT", new GUIStyle(ctr9));
                    for (int k = 0; k < BIM_TYPES.Length; k++) {
                        float sx2 = lx + 10 + k * 62;
                        GUI.backgroundColor = sel == k ? new Color(.95f, .76f, 0, .85f) : new Color(1f, 1f, 1f, .16f);
                        if (GUI.Button(new Rect(sx2, ly + 18, 56, 48), "", new GUIStyle(btnStyle))) { sel = k; bimOpen = false; }
                        GUI.backgroundColor = Color.white;
                        GUI.color = BIM_COL[k]; GUI.DrawTexture(new Rect(sx2 + 15, ly + 22, 26, 26), bombTex);
                        GUI.color = Color.white;
                        int kc = BimCnt(k);
                        GUI.Label(new Rect(sx2, ly + 48, 56, 14), BIM_LABEL[k] + (kc < 0 ? "" : kc > 0 ? " x" + kc : " -"), new GUIStyle(ctr9));
                    }
                }
            }
            if (me != null) me.sel = sel;
            clientSel = sel;

            {   // Move + Camera pads: the touch handler already drives them, the rings are what was missing
                void Pad(Vector2 c, float r) {
                    float cxp = c.x, cyp = H - c.y;
                    GUI.color = new Color(.10f, .11f, .12f, .72f);
                    GUI.DrawTexture(new Rect(cxp - r, cyp - r, r * 2, r * 2), circleTex);
                    GUI.color = new Color(.78f, .80f, .82f, .85f);
                    GUI.DrawTexture(new Rect(cxp - r, cyp - r, r * 2, r * 2), ringTex);
                    GUI.color = new Color(.22f, .24f, .26f, .95f);
                    GUI.DrawTexture(new Rect(cxp - r * .42f, cyp - r * .42f, r * .84f, r * .84f), circleTex);
                    GUI.color = Color.white;
                }
                Pad(MOVE_PAD, 79f);
                Pad(CAM_PAD, 66f);
                GUI.color = new Color(1, 1, 1, .5f);
                GUI.DrawTexture(new Rect(MOVE_PAD.x - 38, H - MOVE_PAD.y - 38, 76, 76), circleTex);
                GUI.DrawTexture(new Rect(CAM_PAD.x - 30, H - CAM_PAD.y - 30, 60, 60), circleTex);
                GUI.color = Color.white;
                GUI.Label(new Rect(MOVE_PAD.x - 38, H - MOVE_PAD.y - 12, 76, 24), "Move", ctr);
                GUI.Label(new Rect(CAM_PAD.x - 44, H - CAM_PAD.y - 12, 88, 24), "Camera", ctr);
                if (stickOn) {
                    GUI.color = new Color(1, 1, 1, .30f);
                    GUI.DrawTexture(new Rect(stickOrigin.x - 36, H - stickOrigin.y - 36, 72, 72), ringTex);
                    GUI.color = new Color(1, 1, 1, .88f);
                    GUI.DrawTexture(new Rect(stickOrigin.x + stick.x * STICK_KNOB - 17, H - (stickOrigin.y + stick.y * STICK_KNOB) - 17, 34, 34), circleTex);
                    GUI.color = Color.white;
                }
                if (camFinger >= 0) {
                    GUI.color = new Color(1, 1, 1, .8f);
                    GUI.DrawTexture(new Rect(CAM_PAD.x + camKnob.x - 14, H - (CAM_PAD.y + camKnob.y) - 14, 28, 28), circleTex);
                    GUI.color = Color.white;
                }
            }

            {   // net debug (my instrumentation): proves snapshots arrive and which slot this tab owns
                var ds = new GUIStyle(tiny) { fontStyle = FontStyle.Bold };
                ds.normal.textColor = new Color(.7f, 1f, .8f);
                GUI.color = new Color(0, 0, 0, .5f); GUI.DrawTexture(new Rect(4, 96, 330, 16), white); GUI.color = Color.white;
                GUI.Label(new Rect(6, 97, 330, 15), $"net slot {myNetId} snaps {clientSnaps} ents {(lastSnap != null ? lastSnap.ents.Count : 0)} sel {sel}", ds);
            }
        }

        Texture2D MakeBomb() { // small bomb silhouette used on the round switch and the item box (no text label)
            int N = 32; var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color[N * N];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(1, 1, 1, 0);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
                float dx = x - 15.5f, dy = y - 12f;
                if (dx * dx + dy * dy < 92f) px[y * N + x] = new Color(1, 1, 1, 1);
            }
            for (int y = 18; y < 24; y++) for (int x = 14; x < 18; x++) px[y * N + x] = new Color(1, 1, 1, 1);
            for (int i = 0; i < 8; i++) { int xx = 17 + i, yy = 23 + i; if (xx < N && yy < N) px[yy * N + xx] = new Color(1, 1, 1, 1); }
            t.SetPixels(px); t.Apply();
            return t;
        }

        Texture2D MakeGroundTex() { // jungle floor: moss, dirt, leaf litter so the terrain stops reading as a flat slab
            int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, true);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
                float n = Mathf.PerlinNoise(x * .035f, y * .035f);
                float n2 = Mathf.PerlinNoise(x * .13f + 31f, y * .13f + 57f);
                float n3 = Mathf.PerlinNoise(x * .55f + 7f, y * .55f + 91f);
                var moss = new Color(.22f + n2 * .10f, .36f + n2 * .12f, .17f + n2 * .06f);
                var dirt = new Color(.36f + n3 * .08f, .27f + n3 * .06f, .16f + n3 * .04f);
                float k = Mathf.SmoothStep(.40f, .62f, n * .7f + n2 * .3f); // 0 = moss, 1 = dirt
                var c = Color.Lerp(moss, dirt, k);
                var lite = new Color(.40f + n3 * .10f, .55f + n3 * .12f, .22f + n3 * .06f); c = Color.Lerp(c, lite, Mathf.SmoothStep(.55f, .75f, n2) * (1f - k) * .85f); // sunlit grass tone
                c *= .86f + n3 * .28f; // fine speckle
                if (n3 > .70f) c = Color.Lerp(c, new Color(.52f, .36f, .14f), .55f); // leaf litter specks
                else if (n3 < .22f) c = c * .72f; // shaded pits
                px[y * N + x] = c;
            }
            t.SetPixels(px); t.Apply(); t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear;
            return t;
        }

        Texture2D MakeGear() { // gear glyph for the settings button
            int N = 32; var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color[N * N];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(1, 1, 1, 0);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
                float dx = x - 15.5f, dy = y - 15.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r < 6f || (r > 9.5f && r < 12.5f)) px[y * N + x] = new Color(1, 1, 1, 1);
            }
            for (int k = 0; k < 8; k++) {
                float a = k * Mathf.PI / 4f;
                for (int d = 10; d < 16; d++) {
                    int xx = Mathf.RoundToInt(15.5f + Mathf.Cos(a) * d), yy = Mathf.RoundToInt(15.5f + Mathf.Sin(a) * d);
                    if (xx >= 0 && xx < N && yy >= 0 && yy < N) px[yy * N + xx] = new Color(1, 1, 1, 1);
                }
            }
            t.SetPixels(px); t.Apply(); return t;
        }

        Texture2D MakeLens() { // magnifier glyph for the radar button
            int N = 32; var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color[N * N];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(1, 1, 1, 0);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
                float dx = x - 13f, dy = y - 18f, r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 6f && r < 9f) px[y * N + x] = new Color(1, 1, 1, 1);
            }
            for (int i = 0; i < 9; i++) { int xx = 19 + i, yy = 12 - i; if (xx >= 0 && xx < N && yy >= 0 && yy < N) { px[yy * N + xx] = new Color(1, 1, 1, 1); if (yy + 1 < N) px[(yy + 1) * N + xx] = new Color(1, 1, 1, 1); } }
            t.SetPixels(px); t.Apply(); return t;
        }

        void Bar(float x, float y, float w, float h, float f, Color c, string label) {
            GUI.color = new Color(1, 1, 1, .15f); GUI.DrawTexture(new Rect(x, y, w, h), white);
            GUI.color = c; GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(f), h), white);
            GUI.color = Color.white;
            var bs = new GUIStyle(tiny) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(x, y - 1, w, h + 2), label, bs);
        }

        void Dot(float cx, float cy, float r, Color c) {
            GUI.color = c; GUI.DrawTexture(new Rect(cx - r / 2, cy - r / 2, r, r), white); GUI.color = Color.white;
        }

        // Entry screen (Ahmed 2026-12-05: clear, almost no text, one obvious way in). Title, one large PLAY, one help icon.
        void DrawHome() {
            float W = VW, H = VH;
            if (SHOW_STATS) { // ?stats=1: what the world costs to draw (my instrumentation)
                var ws = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };
                ws.normal.textColor = new Color(.55f, 1f, .8f);
                GUI.color = new Color(0, 0, 0, .6f); GUI.DrawTexture(new Rect(8, 8, 300, 22), white); GUI.color = Color.white;
                GUI.Label(new Rect(12, 9, 300, 20), "renderers " + worldRenderers + "  materials " + worldMats + "  draws~" + worldDrawEst, ws);
            }
            GUI.color = new Color(.01f, .05f, .02f, .5f);
            GUI.DrawTexture(new Rect(0, 0, W, H), white);
            GUI.color = THEME_ACCENT;
            var ts = new GUIStyle(titleStyle) { fontSize = 58 };
            GUI.Label(new Rect(0, H * .15f, W, 72), "BLAST ISLAND", ts);
            GUI.color = Color.white;
            // online first: create a room, or join one by its 4-character code. SOLO keeps the offline match.
            float bw = 430f, bh = 92f;
            float bx = W * .5f - bw * .5f, by = H * .40f;
            var pb = new GUIStyle(btnStyle) { fontSize = 34, fontStyle = FontStyle.Bold };
            GUI.color = new Color(1f, .86f, .32f, 1f);
            GUI.DrawTexture(new Rect(bx - 6, by - 6, bw + 12, bh + 12), white); // bright rim: creating a room is the headline action
            GUI.color = Color.white;
            GUI.backgroundColor = new Color(.03f, .42f, .24f, 1f);
            if (GUI.Button(new Rect(bx, by, bw, bh), "CREATE ROOM", pb)) CreateRoom();
            GUI.backgroundColor = Color.white;
            // join: 4-character code field + JOIN
            float jy = by + bh + 26f;
            GUI.backgroundColor = new Color(1f, 1f, 1f, .9f);
            GUI.color = new Color(1f, 1f, 1f, .9f);
            joinCodeInput = GUI.TextField(new Rect(bx, jy, 210, 64), joinCodeInput ?? "", 4);
            GUI.color = Color.white;
            joinCodeInput = FilterCode(joinCodeInput);
            GUI.backgroundColor = new Color(.03f, .42f, .24f, 1f);
            var jb = new GUIStyle(btnStyle) { fontSize = 26, fontStyle = FontStyle.Bold };
            bool canJoin = joinCodeInput != null && joinCodeInput.Length == 4;
            GUI.enabled = canJoin;
            if (GUI.Button(new Rect(bx + 226, jy, bw - 226, 64), "JOIN ROOM", jb)) JoinRoom(joinCodeInput);
            GUI.enabled = true;
            GUI.backgroundColor = Color.white;
            var ss = new GUIStyle(btnStyle) { fontSize = 22, fontStyle = FontStyle.Bold };
            GUI.backgroundColor = new Color(1f, 1f, 1f, .18f);
            if (GUI.Button(new Rect(bx, jy + 82f, bw, 46), "SOLO VS BOTS", ss)) phase = "lobby";
            GUI.backgroundColor = Color.white;
            if (!string.IsNullOrEmpty(roomError)) {
                var es = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter };
                es.normal.textColor = new Color(1f, .55f, .45f);
                GUI.Label(new Rect(0, jy + 140f, W, 24), roomError, es);
            }
            // one small help icon, top right: the rules and the controls live behind it
            GUI.backgroundColor = new Color(1f, 1f, 1f, .22f);
            var hb = new GUIStyle(btnStyle) { fontSize = 26, fontStyle = FontStyle.Bold };
            if (GUI.Button(new Rect(W - 68, 14, 54, 54), "?", hb)) phase = "help";
            GUI.backgroundColor = Color.white;
        }

        // Help page behind the entry-screen icon: short, and the only place the rules and controls are spelled out.
        void DrawHelp() {
            float W = VW, H = VH;
            GUI.color = new Color(.02f, .1f, .05f, .97f);
            GUI.DrawTexture(new Rect(0, 0, W, H), white);
            GUI.color = THEME_ACCENT;
            GUI.Label(new Rect(0, H * .09f, W, 52), "HOW TO PLAY", titleStyle);
            GUI.color = Color.white;
            var ls = new GUIStyle(mid) { alignment = TextAnchor.MiddleLeft, fontSize = 23, wordWrap = true };
            float y = H * .3f, lh = 38f;
            GUI.Label(new Rect(W * .12f, y, W * .76f, lh), "First to 6 chips wins.", ls);
            GUI.Label(new Rect(W * .12f, y + lh, W * .76f, lh), "Left stick moves, right stick aims, THROW throws.", ls);
            GUI.Label(new Rect(W * .12f, y + lh * 2, W * .76f, lh), "Stand at the gold tower to make a chip.", ls);
            GUI.Label(new Rect(W * .12f, y + lh * 3, W * .76f, lh), "Collect the supply drop for a free chip.", ls);
            GUI.backgroundColor = new Color(.16f, .62f, .42f, .9f);
            var bb = new GUIStyle(btnStyle) { fontSize = 20 };
            if (GUI.Button(new Rect(W * .5f - 158, H * .76f, 148, 54), "SKILLS", bb)) phase = "skills";
            if (GUI.Button(new Rect(W * .5f + 10, H * .76f, 148, 54), "BACK", bb)) phase = "menu";
            GUI.backgroundColor = Color.white;
        }

        // ================= online room (relay) =================
        static string FilterCode(string v) {
            if (string.IsNullOrEmpty(v)) return "";
            var sb = new System.Text.StringBuilder(4);
            foreach (char ch in v) {
                if (sb.Length >= 4) break;
                char u = char.ToUpperInvariant(ch);
                if ((u >= 'A' && u <= 'Z') || (u >= '0' && u <= '9')) sb.Append(u);
            }
            return sb.ToString();
        }

        void CreateRoom() {
            roomError = "";
            relay = new Net.NetRelay();
            relay.Connect(RELAY_URL);
            roomHost = true; netClient = false; botsOn = true;
            roomCode = ""; roomCreate = true; roomSent = false;
            phase = "room";
        }

        void JoinRoom(string code) {
            roomError = "";
            relay = new Net.NetRelay();
            relay.Connect(RELAY_URL);
            roomHost = false; netClient = true;
            roomCode = FilterCode(code); roomCreate = false; roomSent = false;
            pendingJoin = JsonUtility.ToJson(new Net.JoinMsg { name = "YOU", style = "finder" });
            joinResendT = 0f;
            phase = "room";
        }

        void LeaveRoom() {
            if (relay != null) relay.Leave();
            relay = null; relayHost = null; ws = null;
            roomHost = false; netClient = false; roomCode = ""; roomError = "";
            pendingJoin = null; phase = "menu";
        }

        // Runs while the room screen is up: room code, membership, and (for a joiner) the welcome that starts play.
        void RoomUpdate() {
            if (relay == null) { phase = "menu"; return; }
            if (roomNoticeT > 0f) roomNoticeT -= Time.unscaledDeltaTime;
            if (!string.IsNullOrEmpty(relay.LastError)) {
                string err = relay.LastError; relay.LastError = null; // read once: the branches below must not re-deref it
                if (err == "room_closed") { LeaveRoom(); roomError = "ROOM CLOSED"; return; }
                // the relay no longer has our code (it restarted or the grace window ran out):
                // the host opens a fresh room instead of sitting on a dead code
                if (err == "no_such_room" && roomHost) {
                    roomCode = ""; roomCreate = true; roomRejoin = false; roomRejoinT = 0f; roomResendT = 0f;
                    roomError = "ROOM EXPIRED - NEW CODE";
                } else if (err == "no_such_room") { LeaveRoom(); roomError = "ROOM CLOSED"; return; }
                else roomError = err.ToUpperInvariant().Replace('_', ' ');
            }
            // A socket that closes (tab reload, Worker restart, network blip) used to end the
            // room screen. Reconnect and take the same seat back instead: the host reclaims its
            // code, a joiner asks to be seated again. The relay holds a hostless room for a few
            // minutes, so this works as long as we come back inside that window.
            if (!relay.Connected) {
                roomWaitT += Time.unscaledDeltaTime;
                // A connect that hangs (blocked host, no DNS answer) never sets Failed, so the retry path
                // below never armed and the screen said "reconnecting" forever. After 8 s say plainly that
                // the server is not answering instead of promising a code that is not coming.
                if (!roomSent && roomWaitT > 8f) { LeaveRoom(); roomError = "SERVER NOT REACHABLE - PLAY SOLO"; return; }
                if (relay.Failed && string.IsNullOrEmpty(roomCode) && !roomCreate) { roomError = "RELAY UNREACHABLE"; LeaveRoom(); return; }
                if (roomSent || relay.Failed) {
                    roomRetryT += Time.unscaledDeltaTime;
                    if (roomRetryT >= 1.5f) {
                        roomRetryT = 0f;
                        if (++roomRetries > 20) { roomError = "RELAY UNREACHABLE"; LeaveRoom(); return; } // about 30 s of trying
                        relay = new Net.NetRelay(); relayHost = null; ws = null;
                        relay.Connect(RELAY_URL);
                        roomSent = false; roomRejoin = !string.IsNullOrEmpty(roomCode); roomWaitT = 0f;
                    }
                }
                return;
            }
            // Seat ourselves, and keep asking until the relay confirms a code. A socket that came
            // back after a drop carries no room, so this is what retakes the seat; it also covers
            // the first create/join, since BI_Send drops frames until the socket is open.
            if (relay.Code == null) {
                roomSent = true;
                roomResendT -= Time.unscaledDeltaTime;
                if (roomResendT <= 0f) {
                    roomResendT = 1.5f;
                    if (!string.IsNullOrEmpty(roomCode)) {
                        if (roomHost) relay.Reclaim(roomCode);
                        else { pendingJoin = JsonUtility.ToJson(new Net.JoinMsg { name = "YOU", style = "finder" }); joinResendT = .8f; relay.Join(roomCode); }
                    } else if (roomCreate) relay.Create();
                }
                // a reclaim the relay never answers means the room is gone: stop showing a dead code
                if (roomHost && roomRejoin && !string.IsNullOrEmpty(roomCode)) {
                    roomRejoinT += Time.unscaledDeltaTime;
                    if (roomRejoinT > 12f) {
                        roomRejoin = false; roomRejoinT = 0f; roomCode = ""; roomCreate = true; roomResendT = 0f;
                        roomError = "ROOM EXPIRED - NEW CODE";
                    }
                }
            }
            if (relay.Code != null) {
                if (roomCode != relay.Code && roomError == "ROOM EXPIRED - NEW CODE") roomNoticeT = 8f; // a fresh code after a lost room: say so for a moment
                roomCode = relay.Code; roomRetries = 0; roomRejoin = false; roomRejoinT = 0f; roomWaitT = 0f;
                if (roomHost && relayHost == null) { relayHost = new Net.RelayServer(relay); ws = relayHost; }
            }
            if (!roomHost) { // joiner: keep asking to be seated until the host seats us
                if (pendingJoin != null) {
                    joinResendT -= Time.unscaledDeltaTime;
                    if (relay.Connected && joinResendT <= 0f) { relay.Send(pendingJoin); joinResendT = .8f; }
                }
                string msg;
                while (relay.TryDequeue(out msg)) {
                    framesSeen++;
                    if (Net.Codec.Kind(msg) == "welcome") {
                        var w = JsonUtility.FromJson<Net.WelcomeMsg>(msg);
                        myNetId = w.id; pendingJoin = null; phase = "play"; return;
                    }
                }
            }
        }

        // Host start: a ROOM_MAX-slot match. Humans take the low slots as their joins arrive, bots hold the rest.
        void StartRoomMatch() {
            int slots = botsOn ? ROOM_MAX : Mathf.Clamp(1 + (relay != null ? relay.Peers.Count : 0), 1, ROOM_MAX);
            var list = new List<(string id, string name, string style)>();
            for (int i = 0; i < slots; i++) list.Add(("p" + i, NAMES[i], i == 0 ? "finder" : Rules.STYLES[rng.Next(3)]));
            core = new MatchCore(list);
            LoadProgress();
            ApplySkill();
            ents.Clear();
            for (int i = 0; i < slots; i++) {
                float a = i / (float)slots * Mathf.PI * 2f;
                var e = SpawnFighterVisual(NAMES[i], i, new Vector3(Mathf.Cos(a) * 26, 1f, Mathf.Sin(a) * 26));
                e.id = "p" + i; e.style = i == 0 ? "finder" : core.ById("p" + i).style;
                e.isBot = i != 0;
                if (e.isBot) e.brain = new BotBrain(e.id, 42 + i * 7);
                ents.Add(e);
            }
            camYaw = Mathf.Atan2(ents[0].pos.x, ents[0].pos.z);
            Banner("BATTLE START");
            phase = "play";
        }

        // Room screen: the code to share, the four slots, and the host's start.
        void DrawRoom() {
            float W = VW, H = VH;
            GUI.color = new Color(.02f, .1f, .05f, .95f);
            GUI.DrawTexture(new Rect(0, 0, W, H), white);
            GUI.color = THEME_ACCENT;
            GUI.Label(new Rect(0, H * .05f, W, 44), roomHost ? "YOUR ROOM" : "JOINED ROOM", titleStyle);
            GUI.color = Color.white;
            var cs = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter };
            var codeStyle = new GUIStyle(titleStyle) { fontSize = 64 };
            // only a room the relay has confirmed is presented as a room: after a drop the code hides
            // until the relay hands it back, so the screen can never look healthy on a room that is gone
            bool live = relay != null && relay.Connected && relay.Code != null;
            bool hasCode = live && !string.IsNullOrEmpty(roomCode);
            string shown = hasCode ? roomCode : "----";
            GUI.color = new Color(1f, .86f, .32f);
            GUI.Label(new Rect(0, H * .16f, W, 74), shown, codeStyle);
            GUI.color = Color.white;
            string waitLine = hasCode ? "share this code - friends type it on JOIN ROOM"
                : (roomWaitT > 4f ? "no answer from the server - play SOLO VS BOTS"
                : (roomHost ? "reconnecting to the relay - the code comes back when it answers" : "talking to the relay..."));
            GUI.Label(new Rect(0, H * .16f + 76f, W, 22), waitLine, cs);
            // four slots
            float sy = H * .38f, sh = 40f;
            int peers = relay != null ? relay.Peers.Count : 0;
            for (int i = 0; i < ROOM_MAX; i++) {
                bool me = roomHost ? i == 0 : false;
                bool human = me || i < peers + (roomHost ? 1 : 0);
                string label;
                if (me) label = "SLOT " + (i + 1) + "   YOU (HOST)";
                else if (roomHost) label = "SLOT " + (i + 1) + (i < peers + 1 ? "   PLAYER" : (botsOn ? "   BOT" : "   EMPTY"));
                else label = "SLOT " + (i + 1) + (i == 0 ? "   HOST" : (i <= peers ? "   PLAYER" : (botsOn ? "   BOT" : "   EMPTY")));
                GUI.color = me ? GOLD : human ? Color.white : new Color(1f, 1f, 1f, .45f);
                GUI.Label(new Rect(W * .28f, sy + i * sh, W * .5f, sh - 8f), label, mid);
                GUI.color = Color.white;
            }
            var bs = new GUIStyle(btnStyle) { fontSize = 22, fontStyle = FontStyle.Bold };
            if (roomHost) {
                GUI.backgroundColor = botsOn ? new Color(.16f, .62f, .42f, .9f) : new Color(1f, 1f, 1f, .2f);
                if (GUI.Button(new Rect(W * .5f - 250, H * .80f, 230, 52), "BOTS: " + (botsOn ? "ON" : "OFF"), bs)) botsOn = !botsOn;
                bool canStart = live; // no START on a room the relay is not confirming
                GUI.backgroundColor = canStart ? new Color(1f, .78f, .25f, .95f) : new Color(1f, 1f, 1f, .2f);
                if (GUI.Button(new Rect(W * .5f + 10, H * .80f, 230, 52), "START", bs) && canStart) StartRoomMatch();
            } else {
                GUI.Label(new Rect(0, H * .78f, W, 26), peers == 0 ? "waiting for the host..." : "waiting for the host to start...", cs);
            }
            GUI.backgroundColor = new Color(1f, .5f, .35f, .9f);
            if (GUI.Button(new Rect(W - 170, 14, 150, 44), "LEAVE", bs)) LeaveRoom();
            GUI.backgroundColor = Color.white;
            bool showError = !string.IsNullOrEmpty(roomError) && (roomError != "ROOM EXPIRED - NEW CODE" || roomNoticeT > 0f);
            if (showError) {
                var es = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
                es.normal.textColor = new Color(1f, .55f, .45f);
                GUI.Label(new Rect(0, H * .90f, W, 20), roomError, es);
            }
            { // room debug (my instrumentation): proves who is seated without guessing
                var ds = new GUIStyle(tiny) { alignment = TextAnchor.MiddleCenter };
                ds.normal.textColor = new Color(.6f, 1f, .75f, .9f);
                string dbg = roomHost
                    ? $"net slot {(relay != null ? relay.MySlot : 0)} peers {(relay != null ? relay.Peers.Count : 0)} joins {joinsSeated} last {lastSeated}"
                    : $"net slot {(relay != null ? relay.MySlot : 0)} frames {framesSeen}";
                GUI.Label(new Rect(0, H * .94f, W, 18), dbg, ds);
            }
        }

        // Lobby (VERIFIED V1 t090: player list, avg STAGE, style select, map preview, countdown)
        void DrawLobby() {
            float W = VW, H = VH;
            GUI.color = new Color(.02f, .1f, .05f, .95f);
            GUI.DrawTexture(new Rect(0, 0, W, H), white);
            GUI.color = THEME_ACCENT;
            GUI.Label(new Rect(0, H * .05f, W, 44), "RANKED BATTLE", titleStyle);
            GUI.color = Color.white;
            var cs = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, H * .05f + 46, W, 22), "8 players - avg STAGE 1.00 - MAP: " + MAP_NAME, cs);
            // map preview schematic, center (footage f027: island outline between the two player columns; no original layouts survive -> reconstruction)
            float px = W / 2 - 95, py = H * .22f, ps = 190;
            GUI.color = new Color(.08f, .42f, .58f); GUI.DrawTexture(new Rect(px, py, ps, ps), white);
            GUI.color = new Color(.78f, .7f, .5f); GUI.DrawTexture(new Rect(px + 14, py + 14, ps - 28, ps - 28), circleTex);
            GUI.color = new Color(.13f, .3f, .1f); GUI.DrawTexture(new Rect(px + 36, py + 36, ps - 72, ps - 72), circleTex);
            GUI.color = new Color(1f, .85f, .3f); GUI.DrawTexture(new Rect(px + ps / 2 - 5, py + ps / 2 - 5, 10, 10), circleTex);
            GUI.color = Color.white;
            var cs3 = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(px - 25, py + ps + 6, ps + 50, 32), MAP_NAME + " (reconstruction -\nno original layouts survive)", cs3);
            // player list in TWO columns of 4 flanking the map (footage f027), styles hidden (VERIFIED S15)
            float ly = H * .24f;
            for (int i = 0; i < 8; i++) {
                int col = i / 4, row = i % 4;
                GUI.color = i == 0 ? GOLD : Color.white;
                string st2 = lockStyle == null ? " picking..." : " LOCKED IN";
                GUI.Label(new Rect(W * .05f + col * W * .6f, ly + row * 26, 340, 24), $"{i + 1}. {NAMES[i]}   STAGE 1   style ?{st2}", mid);
            }
            GUI.color = Color.white;
            if (lockStyle == null) {
                GUI.Label(new Rect(0, H * .70f, W, 22), "PICK YOUR STYLE - it stays secret until everyone locks in", cs);
                string[][] cards = {
                    new[] { "walker", "WALKER", "Fast movement, stamina.\nGet in, get out." },
                    new[] { "finder", "FINDER", "Wider radar, faster crafting\nand throws." },
                    new[] { "tracker", "TRACKER", "Faster supply pickup,\nharder to spot." },
                };
                float cw = 190, gap = 20, x0 = W / 2 - (cw * 3 + gap * 2) / 2, y0 = H * .74f;
                foreach (var c in cards) {
                    if (GUI.Button(new Rect(x0, y0, cw, 100), c[1] + "\n\n" + c[2], btnStyle)) { lockStyle = c[0]; lobbyT = 3.2f; }
                    x0 += cw + gap;
                }
            } else {
                GUI.Label(new Rect(0, H * .72f, W, 26), "LOCKED IN: " + lockStyle.ToUpper() + " - syncing until battle start", cs);
                var bs = new GUIStyle(titleStyle);
                GUI.color = THEME_ACCENT;
                GUI.Label(new Rect(0, H * .78f, W, 60), Mathf.CeilToInt(Mathf.Max(0, lobbyT)).ToString(), bs);
                GUI.color = Color.white;
            }
        }

        // Skill units (VERIFIED system: gacha/EXP leveling, EXP display toggle, sort by style - V1 t420;
        // full catalog UNKNOWN -> small labeled MODERN PROPOSAL set; gacha itself is out of MVP)
        void DrawSkills() {
            float W = VW, H = VH;
            GUI.color = new Color(.02f, .1f, .05f, .95f);
            GUI.DrawTexture(new Rect(0, 0, W, H), white);
            GUI.color = THEME_ACCENT;
            GUI.Label(new Rect(0, H * .05f, W, 44), "SKILL UNITS", titleStyle);
            GUI.color = Color.white;
            var cs = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, H * .05f + 40, W, 20), "Full catalog UNKNOWN - MODERN PROPOSAL set; the Walker unit uses the one documented example (S21). Duplicates need gacha: out of MVP.", cs);
            GUI.backgroundColor = new Color(.16f, .62f, .42f, .85f);
            if (GUI.Button(new Rect(W / 2 - 180, H * .195f, 170, 26), "DISPLAY: " + (expView ? "EXP" : "DUPLICATES"), btnStyle)) expView = !expView;
            if (GUI.Button(new Rect(W / 2 + 10, H * .195f, 170, 26), "SORT: " + (sortByLevel ? "LEVEL" : "STYLE"), btnStyle)) sortByLevel = !sortByLevel;
            GUI.backgroundColor = Color.white;
            var order = new List<int> { 1, 2, 3 };
            if (sortByLevel) order = order.OrderByDescending(i => skillLvl[i]).ToList();
            float y = H * .25f;
            foreach (var i in order) {
                GUI.color = new Color(0, 0, 0, .5f); GUI.DrawTexture(new Rect(W / 2 - 310, y, 620, 96), white); GUI.color = Color.white;
                GUI.color = THEME_ACCENT;
                GUI.Label(new Rect(W / 2 - 296, y + 6, 420, 22), SKILL_NAME[i] + "   Lv" + skillLvl[i], mid);
                GUI.color = new Color(.6f, .85f, 1f);
                GUI.Label(new Rect(W / 2 - 296, y + 28, 420, 18), "STYLE: " + SKILL_STYLE[i], small);
                GUI.color = Color.white;
                GUI.Label(new Rect(W / 2 - 296, y + 46, 440, 20), SKILL_DESC[i], small);
                GUI.Label(new Rect(W / 2 - 296, y + 68, 440, 18), expView ? $"EXP {skillExp[i]}/20" : "DUPLICATES 0/1 (gacha out of MVP)", small);
                GUI.backgroundColor = eqSkill == i ? new Color(.3f, .8f, .4f, .95f) : new Color(.16f, .62f, .42f, .85f);
                if (GUI.Button(new Rect(W / 2 + 170, y + 28, 120, 40), eqSkill == i ? "EQUIPPED" : "EQUIP", btnStyle)) {
                    eqSkill = eqSkill == i ? 0 : i;
                    PlayerPrefs.SetInt("bi_skill", eqSkill); PlayerPrefs.Save();
                    ApplySkill();
                }
                GUI.backgroundColor = Color.white;
                y += 106;
            }
            GUI.backgroundColor = new Color(1f, .5f, .35f, .9f);
            if (GUI.Button(new Rect(W - 160, H * .05f, 140, 36), "BACK", btnStyle)) phase = "menu";
            GUI.backgroundColor = Color.white;
        }

        // 1st-place victory overlay over the helicopter-interior pose (VERIFIED V1 t340)
        void DrawVictoryOverlay() {
            GUI.color = new Color(0, 0, 0, .3f);
            GUI.DrawTexture(new Rect(0, 0, VW, VH), white);
            GUI.color = new Color(1f, .85f, .3f);
            GUI.Label(new Rect(0, VH * .07f, VW, 60), "1st PLACE", titleStyle);
            GUI.color = Color.white;
            var cs = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, VH * .07f + 58, VW, 24), "RESCUED - the helicopter is taking you home", cs);
            GUI.backgroundColor = new Color(.16f, .62f, .42f, .9f);
            if (GUI.Button(new Rect(VW / 2 - 80, VH * .9f, 160, 40), "RESULTS", btnStyle)) phase = "over";
            GUI.backgroundColor = Color.white;
        }

        void DrawResults() {
            GUI.color = new Color(.02f, .1f, .05f, .92f);
            GUI.DrawTexture(new Rect(0, 0, VW, VH), white);
            GUI.color = new Color(1f, .85f, .3f);
            var st = core.Standings();
            string head = core.winner == "p0" ? "VICTORY" : (ents.Find(x => x.id == core.winner)?.name ?? core.winner) + " WINS";
            GUI.Label(new Rect(0, VH * .12f, VW, 50), head, titleStyle);
            GUI.color = Color.white;
            var cs = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter };
            string why = core.reason == "six-chips" ? "First to 6 chips" : core.reason == "last-one-standing" ? "Last one standing" : "Most chips (ties: deaths, then C-data)";
            GUI.Label(new Rect(0, VH * .12f + 54, VW, 24), "MAP: " + MAP_NAME + " - " + why, cs);
            GUI.Label(new Rect(0, VH * .12f + 80, VW, 22), $"BP {bpOld} -> {bp} (+{bpGain})    STAGE {stage}" + (eqSkill > 0 ? $"    {SKILL_NAME[eqSkill]} EXP +10" : ""), cs);
            float y = VH * .3f + 26f; // clear of the BP/STAGE gain line above
            var ls = new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter };
            for (int i = 0; i < st.Count; i++) {
                var p = st[i];
                if (i == 0) ls.normal.textColor = new Color(1f, .85f, .3f); else ls.normal.textColor = Color.white;
                GUI.Label(new Rect(0, y, VW, 24), $"#{i + 1}  {p.name}   chips {p.chips}/6   deaths {p.deaths}   C-DATA {p.cdata}", ls); // footage f040 columns: chips / deaths / C-data
                y += 28;
            }
            if (GUI.Button(new Rect(VW / 2 - 90, y + 20, 180, 50), "PLAY AGAIN", btnStyle)) UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
    }
}
