using System.Collections.Generic;
using UnityEngine;

// Plays the campfire scenes (see Campfire): voiced lines, camera cuts between speakers, and choices.
public partial class GameManager
{
    List<CampBeat> camp;
    int campBeat, campChoice, campGain;
    readonly Queue<string> campLines = new Queue<string>();
    string campSpeaker, campText;
    float campT, campDur;
    bool campChoosing, campChosen, campEnding;
    readonly List<CampChoice> campOptions = new List<CampChoice>();
    readonly GameObject[] campActors = new GameObject[3];
    readonly int[] campBond = new int[3];
    int campHeart; bool campTogether;

    static Vector3 CampSeat(int slot) => MapBuilder.CampPos + Quaternion.Euler(0, slot * 120f, 0) * Vector3.forward * 3.2f;

    void StartCamp()
    {
        phase = Phase.Camp;
        Voice.Stop();
        dialogue.Clear(); dlgLine = null;
        if (cineActive) EndCine();
        inBossArena = false;
        int me = SelectedHero, partner = Campfire.Partner(me), friend = Campfire.Friend(me);
        camp = Campfire.Scene(Mathf.Clamp(SelectedMap, 0, 3), me);
        Quaternion Face(Vector3 p) => Quaternion.LookRotation(Flat(MapBuilder.CampPos - p));
        foreach (var a in campActors) if (a != null) Destroy(a);
        campActors[partner] = HeroModel.SpawnActor(partner, CampSeat(1), Face(CampSeat(1)));
        campActors[friend] = HeroModel.SpawnActor(friend, CampSeat(2), Face(CampSeat(2)));
        PlacePlayer(CampSeat(0), Face(CampSeat(0)).eulerAngles.y);
        System.Array.Clear(campBond, 0, 3);
        campHeart = SaveGame.Current != null ? SaveGame.Current.romance : 0;
        campTogether = SaveGame.Current != null && SaveGame.Current.together;
        campBeat = -1; campGain = 0; campEnding = false;
        fade = 1f; fadeTarget = 0f;
        ThirdPersonCamera.cineActive = true; ThirdPersonCamera.cineFov = 45f; ThirdPersonCamera.cineSmooth = 3f;
        NextCampBeat();
    }

    void NextCampBeat()
    {
        campBeat++;
        campChoosing = campChosen = false;
        campLines.Clear();
        if (campBeat >= camp.Count) { StartCoroutine(EndCamp()); return; }
        foreach (var l in camp[campBeat].lines) campLines.Enqueue(l);
        NextCampLine();
    }

    void NextCampLine()
    {
        Voice.Stop();
        campT = 0f;
        if (campLines.Count == 0)
        {
            if (campChosen) { NextCampBeat(); return; }
            campOptions.Clear();
            foreach (var c in camp[campBeat].choices) if (campHeart >= c.needHeart) campOptions.Add(c);
            campChoosing = true; campChoice = 0;
            CampShot("HERO");
            return;
        }
        var raw = campLines.Dequeue();
        int bar = raw.IndexOf('|');
        campSpeaker = raw.Substring(0, bar); campText = raw.Substring(bar + 1);
        CampShot(campSpeaker);
        if (campSpeaker == "HERO") campSpeaker = Campfire.Name[SelectedHero];
        float spoken = Voice.Speak(campSpeaker, campText);
        campDur = AutoTest.Enabled ? 2.5f : spoken > 0f ? spoken + 0.6f : Mathf.Clamp(1.5f + campText.Length / 16f, 2.6f, 8f);
    }

    void CampShot(string who)
    {
        int hero = who == "HERO" ? SelectedHero : System.Array.IndexOf(Campfire.Name, who);
        Vector3 fire = MapBuilder.CampPos;
        if (hero < 0) // the Ember speaks from the flames: the whole camp
        {
            ThirdPersonCamera.cinePos = fire + new Vector3(-6f, 2.6f, 6.5f); // between two seats
            ThirdPersonCamera.cineLook = fire + Vector3.up * 1.1f;
        }
        else
        {
            Vector3 seat = CampSeat(hero == SelectedHero ? 0 : hero == Campfire.Partner(SelectedHero) ? 1 : 2);
            Vector3 toFire = Flat(fire - seat).normalized, side = Vector3.Cross(Vector3.up, toFire);
            float s = HeroDef.All[hero].scale;
            ThirdPersonCamera.cinePos = seat + toFire * 2.4f * s + side * 1.5f + Vector3.up * 1.75f * s;
            ThirdPersonCamera.cineLook = seat + Vector3.up * 1.65f * s - side * 0.25f;
        }
        ThirdPersonCamera.cineCut = true;
    }

    void PickCamp(int i)
    {
        if (!campChoosing || i < 0 || i >= campOptions.Count) return;
        var c = campOptions[i];
        campChoosing = false; campChosen = true;
        campBond[camp[campBeat].with] += c.bond;
        campGain += c.bond;
        campHeart += c.heart;
        if (c.confess) campTogether = true;
        if (c.bond > 0) ShowWeapon($"{Campfire.Name[camp[campBeat].with]} TRUSTS YOU MORE   +{c.bond}");
        SFX.Play(SFX.S.Pickup, 0.5f, c.heart > 0 ? 1.3f : 1f);
        campLines.Enqueue("HERO|" + c.say);
        foreach (var l in c.reply) campLines.Enqueue(l);
        NextCampLine();
    }

    void UpdateCamp(bool up, bool down, bool ok)
    {
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        if (campEnding) return;
        campT += Time.unscaledDeltaTime;
        if (campChoosing)
        {
            if (up) campChoice = (campChoice + campOptions.Count - 1) % campOptions.Count;
            if (down) campChoice = (campChoice + 1) % campOptions.Count;
            for (int i = 0; i < campOptions.Count; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { PickCamp(i); return; }
            if (campT > 0.35f && (ok || (AutoTest.Enabled && campT > 4f))) PickCamp(campChoice);
            return;
        }
        if (campT > campDur || (campT > 0.3f && (ok || Input.GetMouseButtonDown(0)))) NextCampLine();
    }

    System.Collections.IEnumerator EndCamp()
    {
        campEnding = true; campText = null;
        bool kiss = campTogether && (SaveGame.Current == null || !SaveGame.Current.together);
        if (kiss) ShowMessage("TWO HEARTS, ONE FIRE", 2.6f); // the camera looks away as the scene fades
        CampShot("EMBER");
        yield return new WaitForSecondsRealtime(kiss ? 2.4f : 1.2f);
        fadeTarget = 1f;
        yield return new WaitForSecondsRealtime(0.9f);
        // trust makes the hero stronger
        PlayerController.bonusHealth += campGain * 5f;
        var d = SaveGame.Current;
        if (d != null)
        {
            for (int i = 0; i < 3; i++) d.bond[i] += campBond[i];
            d.romance = campHeart; d.together = campTogether;
        }
        if (AutoTest.Enabled) Debug.Log($"[Camp] finished after chapter {SelectedMap + 1}: gain={campGain} heart={campHeart} together={campTogether}");
        NextChapter();
    }

    Story.Bond RoadsEnd()
    {
        var d = SaveGame.Current;
        if (d == null) return Story.Bond.Alone;
        if (d.together) return Story.Bond.Together;
        return d.bond[0] + d.bond[1] + d.bond[2] >= 8 ? Story.Bond.Friends : Story.Bond.Alone;
    }

    void DrawCamp(float w, float h)
    {
        Letterbox(w, h, 1f);
        if (!campEnding)
        {
            if (campChoosing)
            {
                float bw = Mathf.Min(760f, w - 80f), x = (w - bw) * 0.5f, y = h * 0.89f - campOptions.Count * 54f - 12f;
                for (int i = 0; i < campOptions.Count; i++)
                {
                    var r = new Rect(x, y + i * 54f, bw, 46f);
                    if (MouseMoved && Hover(r)) campChoice = i;
                    bool sel = i == campChoice, heart = campOptions[i].heart > 0;
                    var col = heart ? new Color(1f, 0.5f, 0.55f) : new Color(1f, 0.65f, 0.3f);
                    Box(r, new Color(0.03f, 0.02f, 0.02f, sel ? 0.92f : 0.7f));
                    if (sel) Frame(r, col, 2);
                    Shadowed(new Rect(r.x + 18, r.y, r.width - 36, r.height), $"{i + 1}.  {campOptions[i].say}" + (heart ? "   (heart)" : ""),
                        new GUIStyle(menuItem) { fontSize = 20 }, sel ? Color.white : new Color(1, 1, 1, 0.75f));
                    if (Clicked(r)) { PickCamp(i); return; }
                }
            }
            else if (campText != null)
            {
                int hero = System.Array.IndexOf(Campfire.Name, campSpeaker);
                var col = hero >= 0 ? HeroDef.All[hero].accent : new Color(1f, 0.7f, 0.25f);
                Shadowed(new Rect(0, h * 0.89f - 88f, w, 26), campSpeaker, new GUIStyle(center) { fontSize = 18, fontStyle = FontStyle.Bold }, col);
                Shadowed(new Rect(w * 0.15f, h * 0.89f - 62f, w * 0.7f, 58f), campText, new GUIStyle(center) { fontSize = 23, wordWrap = true }, Color.white);
            }
            Shadowed(new Rect(w - 520, h * 0.89f + 14, 480, 30), campChoosing ? "1 / 2 / 3  or  W / S + ENTER  choose" : "SPACE  next      ESC  pause",
                new GUIStyle(small) { alignment = TextAnchor.MiddleRight, fontSize = 15 }, new Color(1, 1, 1, 0.55f));
            Shadowed(new Rect(40, 24, 500, 30), "THE CAMPFIRE", new GUIStyle(mid) { alignment = TextAnchor.MiddleLeft, fontSize = 22 }, new Color(1f, 0.75f, 0.4f));
        }
        if (weaponMsgTimer > 0f) Shadowed(new Rect(0, h * 0.14f, w, 30), weaponMsg, mid, new Color(1f, 0.8f, 0.45f, Mathf.Clamp01(weaponMsgTimer * 2f)));
        if (messageTimer > 0f && campEnding) Glow(new Rect(0, h * 0.4f, w, 90), message, new GUIStyle(big) { fontSize = 48 }, new Color(1f, 0.6f, 0.45f, Mathf.Clamp01(messageTimer)), 1f);
    }
}
