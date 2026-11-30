using UnityEngine;

// The opening: studio card, a flight over the realm with the narrator, then the title. Any key skips ahead.
public partial class GameManager
{
    static bool introSeen; // once per launch
    bool introLeaving;
    float introT, introShotT, introShotLen;
    int introShot = -1; // -1 = studio card, then one per line, then the title
    Vector3 introFrom, introTo, introLookFrom, introLookTo;

    const float CardTime = 4.6f;

    void StartIntro()
    {
        introSeen = true;
        phase = Phase.Intro;
        introT = introShotT = 0f; introShot = -1; introShotLen = CardTime;
        Cursor.visible = false;
        SFX.Play(SFX.S.Boom, 0.55f, 0.5f, 0f);
    }

    void UpdateIntro()
    {
        if (introLeaving) { EndIntro(); return; } // a frame after the key, so the same click can't also press a menu item
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); // loading can make the first frame last seconds: don't skip the card
        introT += dt;
        introShotT += dt;
        bool title = introShot >= Story.Opening.Length;
        if (Input.anyKeyDown && introT > 0.5f)
        {
            if (!title) ShowIntroShot(Story.Opening.Length);
            else if (introShotT > 0.6f) { introLeaving = true; return; }
        }
        else if (!title && introShotT >= introShotLen) ShowIntroShot(introShot + 1);

        if (introShot >= 0)
        {
            float k = Mathf.Clamp01(introShotT / Mathf.Max(1f, introShotLen));
            if (introShot >= Story.Opening.Length) k = 1f - Mathf.Exp(-introShotT * 0.35f);
            ThirdPersonCamera.cinePos = Vector3.Lerp(introFrom, introTo, k);
            ThirdPersonCamera.cineLook = Vector3.Lerp(introLookFrom, introLookTo, k);
        }
    }

    void ShowIntroShot(int i)
    {
        introShot = i; introShotT = 0f;
        ThirdPersonCamera.cineActive = true; ThirdPersonCamera.cineCut = true;
        ThirdPersonCamera.cineSmooth = 10f;
        if (i >= Story.Opening.Length)
        {
            // title: low in front of the hero
            Voice.Stop();
            var p = PlayerController.I != null ? PlayerController.I.transform : null;
            var at = p != null ? p.position : Vector3.zero;
            var f = p != null ? p.forward : Vector3.forward;
            var r = p != null ? p.right : Vector3.right;
            introFrom = at + f * 3.6f + r * 0.5f + Vector3.up * 0.55f;
            introTo = at + f * 5.4f + r * 0.9f + Vector3.up * 0.8f;
            introLookFrom = introLookTo = at + Vector3.up * 1.75f;
            ThirdPersonCamera.cineFov = 46f; ThirdPersonCamera.cineKey = 5f;
            introShotLen = 1f;
            FX.Shake(1f);
            SFX.Play(SFX.S.Boom, 1f, 0.55f, 0f);
            SFX.Play(SFX.S.Thunder, 0.7f, 0.8f, 0f);
            SFX.Play(SFX.S.HeavyHit, 0.8f, 0.6f, 0f);
            return;
        }
        int n = MapBuilder.Vistas.Count;
        if (n > 0)
        {
            // Vistas ends with: inside the castle, high over the first castle, the arena
            int pick = i == 0 ? n - 2 : i == 1 ? 0 : i == 2 ? n - 3 : n - 1;
            var v = MapBuilder.Vistas[Mathf.Clamp(pick, 0, n - 1)];
            var fwd = v.look - v.pos; fwd.Normalize();
            var side = Vector3.Cross(Vector3.up, fwd).normalized * (i % 2 == 0 ? 1f : -1f);
            introFrom = v.pos - side * 1.5f;
            introTo = v.pos + side * 1.5f + fwd * 4f;
            introLookFrom = v.look - side * 1f;
            introLookTo = v.look + side * 1f;
        }
        ThirdPersonCamera.cineFov = 52f;
        introShotLen = Mathf.Max(4.2f, Voice.Speak("NARRATOR", Story.Opening[i]) + 0.9f);
        SFX.Play(SFX.S.Boom, 0.4f, 0.45f, 0f);
    }

    void EndIntro()
    {
        Voice.Stop();
        ThirdPersonCamera.cineActive = false; ThirdPersonCamera.cineKey = 1.6f;
        phase = Phase.MainMenu;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        SFX.Play(SFX.S.SwingHeavy, 0.6f, 0.8f);
    }

    // AutoTest -flow: intro, title, menu, play, pause, resume, the way a player gets there. No fighting.
    public System.Collections.IEnumerator BotFlow()
    {
        Debug.Log("[Flow] intro"); StartIntro();
        yield return new WaitForSecondsRealtime(2f);
        Debug.Log("[Flow] title"); ShowIntroShot(Story.Opening.Length);
        yield return new WaitForSecondsRealtime(4f);
        Debug.Log("[Flow] menu"); EndIntro();
        yield return new WaitForSecondsRealtime(4f);
        Debug.Log("[Flow] play"); storyMode = false; ConfirmSelect();
        yield return new WaitForSecondsRealtime(14f);
        Debug.Log("[Flow] pause"); SetPaused(true);
        yield return new WaitForSecondsRealtime(3f);
        Debug.Log("[Flow] resume"); SetPaused(false);
        yield return new WaitForSecondsRealtime(6f);
        Debug.Log("[Flow] done"); Application.Quit();
    }

    // Pale forged-metal letters over a faint ember glow.
    static void TitleText(Rect r, GUIStyle s, float a)
    {
        float pulse = 0.05f + 0.02f * Mathf.Sin(Time.unscaledTime * 1.8f);
        GUI.color = new Color(1f, 0.4f, 0.08f, pulse * a);
        for (int i = 0; i < 12; i++)
        {
            float ang = i * Mathf.PI / 6f, d = i % 2 == 0 ? 9f : 4f;
            GUI.Label(new Rect(r.x + Mathf.Cos(ang) * d, r.y + Mathf.Sin(ang) * d, r.width, r.height), "BLADE OF ASH", s);
        }
        GUI.color = new Color(0.1f, 0.03f, 0.01f, a);
        GUI.Label(new Rect(r.x + 2f, r.y + 4f, r.width, r.height), "BLADE OF ASH", s);
        GUI.color = new Color(1f, 0.6f, 0.3f, a);
        GUI.Label(new Rect(r.x, r.y + 1.5f, r.width, r.height), "BLADE OF ASH", s);
        GUI.color = new Color(0.97f, 0.91f, 0.82f, a);
        GUI.Label(r, "BLADE OF ASH", s);
        GUI.color = Color.white;
    }

    void DrawIntro(float w, float h)
    {
        float t = introShotT;
        if (introShot < 0)
        {
            Box(new Rect(0, 0, w, h), Color.black);
            float a = Mathf.Clamp01((t - 0.5f) / 1.2f) * Mathf.Clamp01((CardTime - t) / 0.8f);
            Embers(w, h, 60, 0.9f * a);
            var name = new GUIStyle(big) { font = titleFont, fontSize = 54, fontStyle = FontStyle.Normal };
            Glow(new Rect(0, h * 0.5f - 60, w, 80), "PRATEEK  STUDIO", name, new Color(0.96f, 0.87f, 0.74f, a), 0.5f * a);
            float line = 360f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.8f) / 1.6f));
            Box(new Rect((w - line) * 0.5f, h * 0.5f + 26, line, 2), new Color(1f, 0.5f, 0.18f, 0.8f * a));
            Shadowed(new Rect(0, h * 0.5f + 38, w, 34), "P R E S E N T S", center, new Color(1f, 0.9f, 0.78f, 0.85f * a));
            return;
        }

        if (introShot < Story.Opening.Length)
        {
            Embers(w, h, 40, 0.6f);
            Letterbox(w, h, 1f);
            float a = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((introShotLen - t) / 0.5f);
            Shadowed(new Rect(w * 0.1f, h * 0.89f, w * 0.8f, h * 0.11f), Story.Opening[introShot], new GUIStyle(center) { font = titleFont, fontSize = 27, fontStyle = FontStyle.Italic, wordWrap = true }, new Color(1f, 0.93f, 0.82f, a));
            float dark = Mathf.Max(1f - t / 0.7f, 1f - (introShotLen - t) / 0.5f); // every shot fades in from black and out again
            if (dark > 0f) Box(new Rect(0, 0, w, h), new Color(0, 0, 0, Mathf.Clamp01(dark)));
            if (introT > 3f) Shadowed(new Rect(w - 260, 18, 230, 26), "ANY KEY  skip", new GUIStyle(small) { alignment = TextAnchor.MiddleRight }, new Color(1, 1, 1, 0.5f));
            return;
        }

        // title
        Tex(new Rect(0, h * 0.45f, w, h * 0.55f), gradV, new Color(1, 1, 1, 0.95f));
        Embers(w, h, 110, 1f);
        float slam = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.35f), 3f); // lands from 1.6x size
        var style = new GUIStyle(big) { font = titleFont, fontStyle = FontStyle.Normal, fontSize = 124, clipping = TextClipping.Overflow };
        var old = GUI.matrix;
        float zoom = Mathf.Lerp(1.6f, 1f, slam); // scale the drawing rather than the font size, which would rebuild the letters every frame
        float y = h * 0.6f;
        var mid0 = new Vector3(w * 0.5f, y + 65f);
        GUI.matrix = old * Matrix4x4.Translate(mid0) * Matrix4x4.Scale(new Vector3(zoom, zoom, 1f)) * Matrix4x4.Translate(-mid0);
        TitleText(new Rect(0, y, w, 130), style, slam);
        GUI.matrix = old;
        float b = Mathf.Clamp01((t - 0.7f) / 0.9f), bar = 620f * Mathf.SmoothStep(0f, 1f, b);
        Box(new Rect((w - bar) * 0.5f, y + 136, bar, 2), new Color(1f, 0.55f, 0.2f, 0.75f));
        Shadowed(new Rect(0, y + 146, w, 34), "THE  EMBERS  OF  ASHENREACH", new GUIStyle(center) { fontSize = 23, fontStyle = FontStyle.Bold }, new Color(1f, 0.86f, 0.66f, b));
        if (t > 1.8f) Shadowed(new Rect(0, h - 74, w, 30), "PRESS  ANY  KEY", center, new Color(1, 1, 1, 0.45f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f)));
        if (t < 0.5f) Box(new Rect(0, 0, w, h), new Color(1f, 0.85f, 0.6f, 1f - t / 0.5f)); // flash
    }
}
