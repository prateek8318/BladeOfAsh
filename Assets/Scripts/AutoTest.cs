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
    float t;
    float nextAction;
    int shot;
    float duration = 45f;
    float nextShot = 4f;
    int frames; float lastShotT;
    bool vista;   // -vista: fly between MapBuilder.Vistas, one per screenshot
    bool closeup; // -closeup: park the player and frame the hero + weapon up close, cycling weapons

    void Start()
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) { if (args[i] == "-shotdir") shotDir = args[i + 1]; if (args[i] == "-testseconds") float.TryParse(args[i + 1], out duration); }
        foreach (var a in args) { if (a == "-closeup") closeup = true; if (a == "-vista") vista = true; }
        if (string.IsNullOrEmpty(shotDir)) shotDir = Application.persistentDataPath;
        Directory.CreateDirectory(shotDir);
        Debug.Log("[AutoTest] running, screenshots -> " + shotDir);
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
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
            if (gmI.HasWaypoint)
            {
                var d = gmI.Waypoint - p.transform.position; d.y = 0;
                if (d.magnitude > 1.5f) p.autoMoveWorld = d.normalized;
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
            Debug.Log($"[AutoTest] screenshot {path}  enemies={Enemy.All.Count} hp={(p != null ? p.health.current : -1)} combo={(p != null ? p.Combo : 0)} weapon={(p != null ? p.Weapon.ToString() : "-")} fps={1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):F0} avgfps={frames / Mathf.Max(0.001f, t - lastShotT):F1} far={(GameManager.I != null ? GameManager.I.FarthestEnemy() : "-")} game={Time.time:F1} real={t:F1}");
            shot++;
            frames = 0; lastShotT = t;
            if (closeup && p != null) p.AutoAction(4); // next weapon for the next shot
            nextShot += duration > 60f ? 12f : 6f;
        }
        if (t > duration)
        {
            Debug.Log("[AutoTest] done");
            Application.Quit();
        }
    }
}
