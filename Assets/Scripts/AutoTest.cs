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

    void Update()
    {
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
                if (Time.time >= nextAction)
                {
                    int kind = best > 7f ? 2 : (UnityEngine.Random.value < 0.15f ? 1 : 0);
                    if (UnityEngine.Random.value < 0.03f) kind = 4; // switch weapon now and then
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
            Debug.Log($"[AutoTest] screenshot {path}  enemies={Enemy.All.Count} hp={(p != null ? p.health.current : -1)} combo={(p != null ? p.Combo : 0)} weapon={(p != null ? p.Weapon.ToString() : "-")} fps={1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):F0} auto={RenderScale.Auto:F1} avgfps={frames / Mathf.Max(0.001f, t - lastShotT):F1} far={(GameManager.I != null ? GameManager.I.FarthestEnemy() : "-")} phase={(GameManager.I != null ? GameManager.I.PhaseName : "-")} quest={(GameManager.I != null ? GameManager.I.QuestState : "-")} pos={(p != null ? p.transform.position : Vector3.zero)} game={Time.time:F1} real={t:F1}");
            shot++;
            frames = 0; lastShotT = t;
            if (closeup && p != null) p.AutoAction(4); // next weapon for the next shot
            nextShot += shotGap > 0f ? shotGap : duration > 60f ? 12f : 6f;
        }
        if (t > duration)
        {
            Debug.Log("[AutoTest] done");
            Application.Quit();
        }
    }
}
