using System;
using System.IO;
using UnityEngine;

// Launch the game with:  -autotest -shotdir <folder>
// Skips the title, aims the camera at the nearest enemy, fights automatically,
// saves screenshots and quits after ~45 seconds. Used to smoke-test builds.
public class AutoTest : MonoBehaviour
{
    public static bool Enabled
    {
        get { foreach (var a in Environment.GetCommandLineArgs()) if (a == "-autotest") return true; return false; }
    }

    string shotDir;
    static float t; // survives chapter changes, so the test still ends on time
    float nextAction;
    static int shot;
    bool climbShot;
    static float damageTaken, lastHp; static int deaths;
    float duration = 45f, shotGap; // -shotgap <seconds>: time between screenshots
    static float nextShot = 4f;
    int frames; float lastShotT;
    bool vista;   // -vista: fly between MapBuilder.Vistas, one per screenshot
    bool closeup; // -closeup: park the player and frame the hero + weapon up close, cycling weapons

    void Start()
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) { if (args[i] == "-shotdir") shotDir = args[i + 1]; if (args[i] == "-testseconds") float.TryParse(args[i + 1], out duration); if (args[i] == "-shotgap") float.TryParse(args[i + 1], out shotGap); if (args[i] == "-killat") float.TryParse(args[i + 1], out killAt); }
        foreach (var a in args) { if (a == "-closeup") closeup = true; if (a == "-vista") vista = true; }
        if (string.IsNullOrEmpty(shotDir)) shotDir = Application.persistentDataPath;
        Directory.CreateDirectory(shotDir);
        Debug.Log("[AutoTest] running, screenshots -> " + shotDir);
        if (Array.IndexOf(args, "-flow") >= 0) { flow = true; GameManager.I.StartCoroutine(GameManager.I.BotFlow()); }
        if (Array.IndexOf(args, "-worldcheck") >= 0) { flow = true; StartCoroutine(WorldCheck()); }
        if (Array.IndexOf(args, "-moves") >= 0) { flow = true; StartCoroutine(Moves()); }
        if (Array.IndexOf(args, "-bench") >= 0) { gameObject.AddComponent<Bench>().dir = shotDir; enabled = false; } // rendering benchmark instead of a fight
    }

    // Walk toward d, sliding round whatever stands in the way (keeps to one side so it doesn't dither).
    Vector3 Steer(PlayerController p, Vector3 d)
    {
        var dir = d.normalized;
        float look = Mathf.Min(3.5f, d.magnitude);
        bool Clear(Vector3 v) => !Physics.SphereCast(p.transform.position + Vector3.up * 1.1f, 0.6f, v, out var hit, look, ~0, QueryTriggerInteraction.Ignore)
            || hit.collider.GetComponentInParent<PlayerController>() != null || hit.collider.GetComponentInParent<Enemy>() != null;
        if (Clear(dir)) { if (Time.time > steerUntil) steerSide = 0; return dir; }
        if (steerSide == 0) steerSide = UnityEngine.Random.value < 0.5f ? -1 : 1;
        steerUntil = Time.time + 1.2f;
        for (int pass = 0; pass < 2; pass++, steerSide = -steerSide)
            for (int a = 25; a <= 125; a += 20)
            {
                var v = Quaternion.Euler(0, a * steerSide, 0) * dir;
                if (Clear(v)) return v;
            }
        return -dir;
    }
    int steerSide; float steerUntil;
    float killAt = -1f; static bool killed, risen; static Vector3 fellAt; float climbT; // -killat <seconds>: die once, then check the hero rises in place

    // -worldcheck: flood-fills everywhere the hero can walk from the start (gates open) and reports places
    // where they could step off the world, and battlefields that can't be reached.
    System.Collections.IEnumerator WorldCheck()
    {
        while (PlayerController.I == null || !GameManager.I.InputEnabled) yield return null;
        yield return new WaitForSeconds(1.5f);
        PlayerController.I.GetComponent<CharacterController>().enabled = false;
        foreach (var b in FindObjectsByType<Barrier>(FindObjectsSortMode.None)) foreach (var c in b.GetComponentsInChildren<Collider>()) c.enabled = false;
        Physics.SyncTransforms();
        const float step = 0.4f;
        var start = MapBuilder.StartPos;
        Vector3 At(Vector2Int k) => new Vector3(start.x + k.x * step, 0f, start.z + k.y * step);
        bool Open(Vector3 p) => !Physics.CheckCapsule(p + Vector3.up * 0.87f, p + Vector3.up * 1.5f, 0.42f, ~0, QueryTriggerInteraction.Ignore);
        bool Floor(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.8f, Vector3.down, 1.6f, ~0, QueryTriggerInteraction.Ignore);
        var seen = new System.Collections.Generic.HashSet<Vector2Int> { Vector2Int.zero };
        var queue = new System.Collections.Generic.Queue<Vector2Int>(); queue.Enqueue(Vector2Int.zero);
        var holes = new System.Collections.Generic.List<Vector3>();
        var next = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        int walked = 0, total = 0;
        while (queue.Count > 0 && walked < 400000)
        {
            var k = queue.Dequeue(); walked++;
            foreach (var n in next)
            {
                var q = k + n;
                if (!seen.Add(q)) continue;
                var p = At(q);
                if (!Open(p)) continue;
                if (Floor(p)) { queue.Enqueue(q); continue; }
                total++;
                bool near = false;
                foreach (var h in holes) if (Vector3.Distance(h, p) < 5f) near = true;
                if (!near) holes.Add(p);
            }
            if (walked % 4000 == 0) yield return null;
        }
        bool Reached(Vector3 p)
        {
            var k = new Vector2Int(Mathf.RoundToInt((p.x - start.x) / step), Mathf.RoundToInt((p.z - start.z) / step));
            for (int x = -5; x <= 5; x++) for (int y = -5; y <= 5; y++) if (seen.Contains(k + new Vector2Int(x, y)) && Open(At(k + new Vector2Int(x, y)))) return true;
            return false;
        }
        int reached = 0;
        foreach (var z in MapBuilder.Zones) if (Reached(z.center)) reached++;
        Debug.Log($"[World] walked {walked * step * step:F0} m2, battlefields reached {reached}/{MapBuilder.Zones.Count}, great gate reached={Reached(MapBuilder.GatePos)}, edge cells={total}, places to fall off={holes.Count}");
        foreach (var h in holes) Debug.Log($"[World] can fall at {h}");
        Debug.Log("[AutoTest] done");
        Application.Quit();
    }

    // -moves: shield, each weapon thrown and recalled, fists, a forge purchase and the parry power, with screenshots.
    System.Collections.IEnumerator Moves()
    {
        while (PlayerController.I == null || !GameManager.I.InputEnabled) yield return null;
        yield return new WaitForSeconds(1.5f);
        var p = PlayerController.I; var tr = p.transform;
        var cam = FindAnyObjectByType<ThirdPersonCamera>();
        Vector3 f = cam.FlatForward, r = cam.FlatRight;
        void View(Vector3 pos, Vector3 look) { ThirdPersonCamera.cineActive = true; ThirdPersonCamera.cineCut = true; ThirdPersonCamera.cineFov = 50f; ThirdPersonCamera.cinePos = pos; ThirdPersonCamera.cineLook = look; }
        void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, name + ".png"));
        Enemy Dummy(float ahead) { var e = GameManager.I.SpawnForTest(EnemyType.Brute, tr.position + f * ahead); e.trainingDummy = true; return e; }
        float Hp(Enemy e) => e != null ? e.health.current : 0f;

        View(tr.position + f * 2.6f + r * 1.1f + Vector3.up * 1.5f, tr.position + Vector3.up * 1.2f);
        p.autoBlock = true;
        yield return new WaitForSeconds(1.2f); Shot("shield"); Debug.Log($"[Moves] blocking={p.IsBlocking}");
        p.autoBlock = false;
        yield return new WaitForSeconds(0.8f);

        var d = Dummy(8f);
        yield return new WaitForSeconds(1.5f);
        ThirdPersonCamera.cineActive = false;
        yield return null; yield return null; // the camera first takes over the cutscene's direction
        cam.yaw = Quaternion.LookRotation(f).eulerAngles.y; cam.pitch = 8f;
        yield return new WaitForSeconds(1f);
        for (int w = 0; w < 3; w++)
        {
            while (d != null && (int)p.Weapon != w) { p.AutoAction(4); yield return new WaitForSeconds(0.4f); }
            if (d == null || d.health.IsDead) { d = Dummy(8f); yield return new WaitForSeconds(1.5f); }
            float before = Hp(d);
            cam.yaw = Quaternion.LookRotation(d.transform.position - tr.position).eulerAngles.y;
            yield return new WaitForSeconds(0.3f);
            p.AutoAction(6);
            while (p.WeaponInHand) yield return null;
            yield return new WaitForSeconds(0.1f); Shot($"throw{w}_flight");
            yield return new WaitForSeconds(0.7f);
            if (!p.WeaponInHand) { Shot($"throw{w}_landed"); float landed = Hp(d); p.AutoAction(0); yield return new WaitForSeconds(0.2f); Shot($"throw{w}_fists"); yield return new WaitForSeconds(0.5f); p.AutoAction(6); yield return new WaitForSeconds(0.12f); Shot($"throw{w}_return"); Debug.Log($"[Moves] {p.Weapon}: {before:F0} -> {landed:F0} on the throw"); }
            yield return new WaitForSeconds(1.5f);
            Debug.Log($"[Moves] {p.Weapon}: {before:F0} -> {Hp(d):F0} after the return, inHand={p.WeaponInHand}");
        }
        if (d != null) Destroy(d.gameObject);
        yield return new WaitForSeconds(0.3f);

        int had = Upgrades.shards, lv = Upgrades.level[Upgrades.Shield], cost = Upgrades.CostOf(Upgrades.Shield);
        bool bought = Upgrades.Buy(Upgrades.Shield);
        Debug.Log($"[Moves] forge: had {had}, cost {cost}, bought={bought}, level {lv} -> {Upgrades.level[Upgrades.Shield]}, left {Upgrades.shards}, block lets {Upgrades.BlockedDamage:P0} through, parry {Upgrades.ParryWindow:F2}s");

        d = Dummy(2.2f);
        yield return new WaitForSeconds(1.5f);
        tr.rotation = Quaternion.LookRotation(f);
        p.health.current = p.health.maxHealth;
        p.autoBlock = true;
        yield return null; yield return null;
        float foe = Hp(d);
        var result = p.ReceiveAttack(d.transform.position, d, 30f, 5f);
        yield return new WaitForSeconds(0.6f);
        Debug.Log($"[Moves] parry: {result}, enemy {foe:F0} -> {Hp(d):F0} (repulse power: {Upgrades.Perk(Upgrades.Shield)})");
        tr.rotation = Quaternion.LookRotation((d.transform.position - tr.position).normalized);
        float me = p.health.current;
        result = p.ReceiveAttack(d.transform.position, d, 30f, 5f);
        Debug.Log($"[Moves] block: {result}, hero lost {me - p.health.current:F1} of a 30 damage hit");
        p.autoBlock = false;
        yield return new WaitForSeconds(0.5f);
        Debug.Log("[AutoTest] done");
        Application.Quit();
    }

    // -flow: how much the camera jitters, once a second (average change of its velocity per frame, in mm)
    bool flow; Vector3 camA, camB; float jitter, jitterT; int jitterN;
    void LateUpdate()
    {
        if (!flow || Camera.main == null) return;
        var pos = Camera.main.transform.position;
        var step = pos - 2f * camA + camB; camB = camA; camA = pos;
        if (step.magnitude < 3f) { jitter += step.magnitude; jitterN++; } // ignore camera cuts
        jitterT += Time.unscaledDeltaTime;
        if (jitterT < 1f) return;
        var p = PlayerController.I;
        Debug.Log($"[Flow] jitter={1000f * jitter / Mathf.Max(1, jitterN):F1}mm shake={FX.shake:F2} timeScale={Time.timeScale:F2} phase={GameManager.I.PhaseName} cine={ThirdPersonCamera.cineActive} cursor={Cursor.lockState} fps={jitterN / jitterT:F0} hero={(p != null ? p.transform.position : Vector3.zero)}");
        jitter = jitterT = 0f; jitterN = 0;
    }

    void Update()
    {
        if (flow) return;
        t += Time.unscaledDeltaTime;
        var me = PlayerController.I;
        if (killAt > 0f && t > killAt && !killed && me != null && GameManager.I.InputEnabled)
        {
            killed = true; fellAt = me.transform.position;
            Debug.Log($"[AutoTest] killing the hero at {fellAt} phase={GameManager.I.PhaseName} enemies={Enemy.All.Count}");
            me.health.invulnerable = false;
            me.health.TakeDamage(new DamageInfo { amount = 99999f, source = fellAt });
        }
        if (me != null) me.autoSprint = Array.IndexOf(Environment.GetCommandLineArgs(), "-sprint") >= 0;
        climbT = me != null && me.Climbing ? climbT + Time.deltaTime : 0f;
        if (climbT > 0.9f && !climbShot) { climbShot = true; ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "climb.png")); Debug.Log("[AutoTest] climbing at " + me.transform.position); }
        if (GameManager.I != null && GameManager.I.IsDown) GameManager.I.BotRise();
        if (killed && !risen && me != null && !me.health.IsDead)
        {
            risen = true;
            Debug.Log($"[AutoTest] hero rose {Vector3.Distance(me.transform.position, fellAt):F2}m from where they fell, hp={me.health.current} phase={GameManager.I.PhaseName} enemies={Enemy.All.Count}");
        }
        if (me != null)
        {
            if (me.health.current < lastHp) damageTaken += lastHp - me.health.current;
            if (me.health.IsDead && lastHp > 0f) deaths++;
            lastHp = me.health.current;
        }
        frames++;
        var p = PlayerController.I;
        var cam = FindAnyObjectByType<ThirdPersonCamera>();
        if (vista && MapBuilder.Vistas.Count > 0)
        {
            var view = MapBuilder.Vistas[shot % MapBuilder.Vistas.Count];
            if (ThirdPersonCamera.cinePos != view.pos) ThirdPersonCamera.cineCut = true;
            ThirdPersonCamera.cineActive = true; ThirdPersonCamera.cineFov = 60f; ThirdPersonCamera.cineSmooth = 12f;
            ThirdPersonCamera.cinePos = view.pos; ThirdPersonCamera.cineLook = view.look;
        }
        else if (closeup && p != null && GameManager.I != null && GameManager.I.InputEnabled)
        {
            var f = p.transform.forward; var r = p.transform.right;
            ThirdPersonCamera.cineActive = true;
            ThirdPersonCamera.cineFov = 40f;
            ThirdPersonCamera.cinePos = p.transform.position + f * 2.3f + r * 1.3f + Vector3.up * 1.6f;
            ThirdPersonCamera.cineLook = p.transform.position + Vector3.up * 1.15f + r * 0.2f;
        }
        else if (p != null && cam != null && !p.health.IsDead && GameManager.I != null && GameManager.I.InputEnabled)
        {
            Enemy nearest = null; float best = float.MaxValue;
            foreach (var e in Enemy.All)
            {
                float d = Vector3.Distance(e.transform.position, p.transform.position);
                if (d < best) { best = d; nearest = e; }
            }
            var gmI = GameManager.I;
            if (gmI.BotTarget(out var goal, out bool direct))
            {
                var d = goal - p.transform.position; d.y = 0;
                if (d.magnitude > (direct || gmI.QuestState != "none" ? 0.25f : 1.5f)) p.autoMoveWorld = direct ? d.normalized : Steer(p, d);
                if (nearest == null && d.sqrMagnitude > 1f) { cam.yaw = Mathf.LerpAngle(cam.yaw, Quaternion.LookRotation(d).eulerAngles.y, Time.unscaledDeltaTime * 2f); cam.pitch = 14f; }
            }
            if (nearest != null)
            {
                var to = nearest.transform.position - p.transform.position; to.y = 0;
                float yaw = Quaternion.LookRotation(to).eulerAngles.y;
                cam.yaw = Mathf.LerpAngle(cam.yaw, yaw, Time.unscaledDeltaTime * 4f);
                cam.pitch = 18f;
                if (best > 2.6f && !gmI.HasHoldTarget) p.autoMoveWorld = Steer(p, to); // close in, so casters don't stall the test
                if (Time.time >= nextAction)
                {
                    int kind = best > 7f ? 2 : (UnityEngine.Random.value < 0.15f ? 1 : 0);
                    if (UnityEngine.Random.value < 0.03f) kind = 4; // switch weapon now and then
                    if (p.WeaponInHand ? UnityEngine.Random.value < 0.1f : UnityEngine.Random.value < 0.35f) kind = 6; // throw the weapon, fight bare-handed, call it back
                    if (p.rage >= p.maxRage) kind = 3;
                    if (p.ExecutableTarget() != null) kind = 5;
                    p.AutoAction(kind);
                    nextAction = Time.time + 0.3f;
                }
            }
        }

        if (t >= nextShot)
        {
            var path = Path.Combine(shotDir, $"shot_{shot}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"[AutoTest] screenshot {path}  enemies={Enemy.All.Count} hp={(p != null ? p.health.current : -1)} combo={(p != null ? p.Combo : 0)} weapon={(p != null ? p.Weapon.ToString() : "-")} fps={1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):F0} shards={Upgrades.shards} hand={(p != null && p.WeaponInHand)} auto={RenderScale.Auto:F1} avgfps={frames / Mathf.Max(0.001f, t - lastShotT):F1} far={(GameManager.I != null ? GameManager.I.FarthestEnemy() : "-")} phase={(GameManager.I != null ? GameManager.I.PhaseName : "-")} quest={(GameManager.I != null ? GameManager.I.QuestState : "-")} pos={(p != null ? p.transform.position : Vector3.zero)} game={Time.time:F1} real={t:F1}");
            shot++;
            frames = 0; lastShotT = t;
            if (closeup && p != null) p.AutoAction(4); // next weapon for the next shot
            nextShot += shotGap > 0f ? shotGap : duration > 60f ? 12f : 6f;
        }
        if (t > duration)
        {
            Debug.Log($"[Pressure] strikes={Enemy.statStrikes} inReach={Enemy.statLanded} enemySeconds={Enemy.statTime:F0} perEnemyMinute={60f * Enemy.statStrikes / Mathf.Max(1f, Enemy.statTime):F1} standingStill={Enemy.statIdle / Mathf.Max(0.01f, Enemy.statTime):P0} damageTaken={damageTaken:F0} kills={GameManager.I.Kills} deaths={deaths}");
            Debug.Log("[AutoTest] done");
            Application.Quit();
        }
    }
}
