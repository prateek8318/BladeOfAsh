using System.Collections.Generic;
using UnityEngine;

// Exploration quests between battles, plus saving, resuming and rising again after death.
public partial class GameManager
{
    Quest quest;                 // the active quest, or null when the road to the next battle is open
    int questStep, questMask;    // which quest before this battle, and what has been found / woken in it
    bool questStarted;           // the hero has reached it
    readonly List<GameObject> questProps = new List<GameObject>();
    GameObject hazard;
    float hazardAt;              // metres along the escape road
    string prompt;               // "[G] ..." shown near something interactive
    bool autoInteract;           // AutoTest presses G
    int botNode;

    public bool CanClimb => phase == Phase.Explore;
    Color QuestColor => RealmColor[SelectedMap];
    Material QuestGlow => SelectedMap == 1 ? GameAssets.I.frostGlow : SelectedMap == 2 ? GameAssets.I.stormGlow : SelectedMap == 4 ? GameAssets.I.gold : GameAssets.I.fire;

    static int Bits(int m) { int n = 0; for (; m != 0; m &= m - 1) n++; return n; }

    Vector3 QuestTarget
    {
        get
        {
            switch (quest.kind)
            {
                case QuestKind.Seek: return MapBuilder.Wilds[0].center;
                case QuestKind.Runes: return MapBuilder.Wilds[1].center;
                case QuestKind.Climb: return MapBuilder.BeaconPos;
                default: return questStarted ? MapBuilder.EscapeTo : MapBuilder.EscapeFrom;
            }
        }
    }
    string QuestPlace => quest.kind == QuestKind.Seek ? MapBuilder.Wilds[0].name
        : quest.kind == QuestKind.Escape ? (questStarted ? "RUN!" : "THE LONG ROAD") : MapBuilder.Wilds[1].name;
    // Searching and the riddle are found by exploring, not by following a marker.
    bool QuestHidesWaypoint => quest != null && questStarted && (quest.kind == QuestKind.Seek || quest.kind == QuestKind.Runes);

    // Called whenever the next battle changes (or a save is restored).
    void SetupQuest(int step, int mask, bool started)
    {
        ClearQuestProps();
        questStep = step; questMask = mask; questStarted = false; botNode = 0;
        quest = Quests.Get(SelectedMap, waveIndex, step);
        // open every wilds gate that is already earned
        if (MapBuilder.Wilds.Count == 2)
        {
            MapBuilder.Wilds[0].exit.SetImmediate(Locked(1));
            MapBuilder.Wilds[1].exit.SetImmediate(Locked(3));
        }
        if (MapBuilder.TowerDoor != null) MapBuilder.TowerDoor.SetLocked(waveIndex < 3 || (quest != null && quest.kind == QuestKind.Runes));
        if (quest == null) return;
        if (quest.kind == QuestKind.Seek)
            for (int i = 0; i < MapBuilder.SeekSpots.Count; i++)
                questProps.Add((questMask & (1 << i)) == 0 ? MakeShard(MapBuilder.SeekSpots[i]) : null);
        else if (quest.kind == QuestKind.Runes)
            for (int i = 0; i < MapBuilder.RuneSpots.Count; i++)
            {
                var f = MapBuilder.Flame(MapBuilder.RuneSpots[i] + Vector3.up * 3.3f, 0.7f, QuestColor).gameObject;
                questProps.Add(f);
                f.SetActive((questMask & (1 << i)) != 0);
            }
        if (started) BeginQuest(false);
    }

    bool Locked(int wave) => waveIndex < wave || (waveIndex == wave && quest != null);

    void ClearQuestProps()
    {
        foreach (var g in questProps) if (g != null) Destroy(g);
        questProps.Clear();
        if (hazard != null) Destroy(hazard);
        hazard = null; prompt = null;
    }

    void BeginQuest(bool announce)
    {
        questStarted = true;
        if (quest.kind == QuestKind.Escape) { hazardAt = -14f; BuildHazard(); }
        if (!announce) return;
        ShowMessage(quest.title, 2.6f);
        SFX.Play(SFX.S.Spawn, 0.6f, 0.8f);
        foreach (var l in quest.intro) dialogue.Enqueue(l);
        if (quest.kind == QuestKind.Escape) { SFX.Play(SFX.S.Roar, 1f, 0.5f); FX.Shake(1.2f); }
        Autosave();
    }

    void CompleteQuest()
    {
        score += 1500;
        ShowMessage("QUEST COMPLETE", 2.4f);
        SFX.Play(SFX.S.Parry, 0.6f, 1.4f);
        foreach (var l in quest.outro) dialogue.Enqueue(l);
        PlayerController.I?.health.Heal(60f);
        bool opensGate = quest.kind == QuestKind.Seek || quest.kind == QuestKind.Climb;
        SetupQuest(questStep + 1, 0, false);
        if (opensGate) ShowWeapon("THE PATH OPENS");
        if (quest == null) foreach (var l in mission.intro) dialogue.Enqueue(l);
        Autosave();
    }

    void UpdateQuest(PlayerController p)
    {
        prompt = null;
        bool use = Input.GetKeyDown(KeyCode.G) || autoInteract;
        autoInteract = false;
        Vector3 pos = p.transform.position, flat = Flat(pos);
        if (!questStarted)
        {
            bool reached = quest.kind switch
            {
                QuestKind.Seek => Vector3.Distance(flat, Flat(MapBuilder.Wilds[0].center)) < MapBuilder.Wilds[0].radius - 3f,
                QuestKind.Runes => Vector3.Distance(flat, Flat(MapBuilder.Wilds[1].center)) < MapBuilder.Wilds[1].radius - 3f,
                QuestKind.Climb => true,
                _ => RoadMetres(pos) > 5f,
            };
            if (reached) BeginQuest(true);
            return;
        }
        switch (quest.kind)
        {
            case QuestKind.Seek:
                for (int i = 0; i < questProps.Count; i++)
                {
                    var s = questProps[i];
                    if (s == null) continue;
                    s.transform.Rotate(0, Time.deltaTime * 60f, 0);
                    if (Vector3.Distance(pos + Vector3.up, s.transform.position) > 1.9f) continue;
                    questMask |= 1 << i;
                    FX.Shards(s.transform.position, QuestGlow, 18, 5f, 0.09f);
                    FX.Ring(pos, GameAssets.I.shockwave, 3f, 0.5f);
                    SFX.Play(SFX.S.Pickup, 1f, 0.8f);
                    Destroy(s); questProps[i] = null;
                    int n = Bits(questMask);
                    score += 250;
                    ShowWeapon($"ASH MEMORY  {n} / {Quests.SeekCount}");
                    if (n <= quest.memories.Length) dialogue.Enqueue("MEMORY|" + quest.memories[n - 1]); // told in order, whatever the route
                    if (n >= Quests.SeekCount) CompleteQuest(); else Autosave();
                    return;
                }
                break;

            case QuestKind.Runes:
                for (int i = 0; i < MapBuilder.RuneSpots.Count; i++)
                {
                    if ((questMask & (1 << i)) != 0 || Vector3.Distance(flat, Flat(MapBuilder.RuneSpots[i])) > 3.2f) continue;
                    prompt = $"[G]  WAKE THE STONE OF THE {Quests.RuneName[i]}";
                    if (!use) return;
                    if (quest.order[Bits(questMask)] == i)
                    {
                        questMask |= 1 << i;
                        questProps[i].SetActive(true);
                        FX.Ring(MapBuilder.RuneSpots[i], GameAssets.I.shockwave, 4f, 0.5f);
                        SFX.Play(SFX.S.Pickup, 1f, 0.7f + 0.15f * Bits(questMask));
                        if (Bits(questMask) == 4) { prompt = null; CompleteQuest(); } else Autosave();
                    }
                    else
                    {
                        questMask = 0;
                        foreach (var g in questProps) g.SetActive(false);
                        ShowWeapon("THE STONES FALL SILENT. BEGIN AGAIN");
                        SFX.Play(SFX.S.Shatter, 0.8f, 0.7f);
                        FX.Shake(0.5f);
                        Autosave();
                    }
                    return;
                }
                break;

            case QuestKind.Climb:
                if (p.Grounded && Vector3.Distance(pos, MapBuilder.BeaconPos) < 1.9f)
                {
                    MapBuilder.Flame(MapBuilder.BeaconPos + Vector3.up * 0.8f, 1.6f, QuestColor);
                    FX.Ring(pos, GameAssets.I.shockwave, 14f, 0.9f);
                    SFX.Play(SFX.S.Boom, 1f, 0.8f);
                    CineBeacon();
                    CompleteQuest();
                }
                break;

            case QuestKind.Escape:
            {
                float at = RoadMetres(pos), len = RoadLength;
                if (at >= len - 2f) { CompleteQuest(); return; }
                // quicker than a run, slower than a sprint, for every hero
                hazardAt = Mathf.Min(hazardAt + p.Hero.runSpeed * 1.25f * Time.deltaTime, len);
                hazardAt = Mathf.Max(hazardAt, at - 34f);
                PlaceHazard();
                FX.Shake(Mathf.Lerp(0.14f, 0f, Mathf.Clamp01((at - hazardAt) / 22f)));
                if (at - hazardAt < 1.2f)
                {
                    hazardAt = at - 16f;
                    SFX.Play(SFX.S.Boom, 0.8f, 0.6f);
                    p.health.TakeDamage(new DamageInfo { amount = p.health.maxHealth * 0.2f, source = pos - RoadDir * 2f, knockback = 9f });
                }
                break;
            }
        }
    }

    // ---------------------------------------------------------------- escape hazard
    Vector3 RoadDir => Flat(MapBuilder.EscapeTo - MapBuilder.EscapeFrom).normalized;
    float RoadLength => Vector3.Distance(Flat(MapBuilder.EscapeFrom), Flat(MapBuilder.EscapeTo));
    float RoadMetres(Vector3 p) => Vector3.Dot(Flat(p - MapBuilder.EscapeFrom), RoadDir);

    void BuildHazard()
    {
        hazard = new GameObject("Hazard");
        hazard.transform.rotation = Quaternion.LookRotation(RoadDir);
        PlaceHazard();
        var c = SelectedMap == 1 ? new Color(0.85f, 0.95f, 1f) : QuestColor;
        for (int i = 0; i < 7; i++)
            MapBuilder.Flame(hazard.transform.position + hazard.transform.right * (i - 3) * 1.5f + Vector3.up * 0.3f, 3f, c, hazard.transform);
        var l = new GameObject("HazardLight").AddComponent<Light>();
        l.transform.SetParent(hazard.transform, false);
        l.transform.localPosition = new Vector3(0, 3f, 1.5f);
        l.type = LightType.Point; l.color = c; l.range = 20f; l.intensity = 4f;
    }

    void PlaceHazard() { if (hazard != null) hazard.transform.position = MapBuilder.EscapeFrom + RoadDir * hazardAt; }

    GameObject MakeShard(Vector3 at)
    {
        var g = new GameObject("AshMemory");
        g.transform.position = at + Vector3.up * 1.1f;
        for (int i = 0; i < 3; i++)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(c.GetComponent<Collider>());
            c.transform.SetParent(g.transform, false);
            c.transform.localRotation = Quaternion.Euler(45f + i * 30f, i * 60f, 35f);
            c.transform.localScale = Vector3.one * (0.42f - i * 0.07f);
            c.GetComponent<Renderer>().sharedMaterial = QuestGlow;
        }
        var l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = QuestColor; l.range = 6f; l.intensity = 2.4f;
        return g;
    }

    void CineBeacon()
    {
        Vector3 b = MapBuilder.BeaconPos;
        RunCine(5f, (float k, out Vector3 pos, out Vector3 look) =>
        {
            float a = 0.6f + k * 1.3f;
            pos = b + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Mathf.Lerp(6f, 15f, Ease(k)) + Vector3.up * Mathf.Lerp(2f, 6f, k);
            look = b + Vector3.up * 1.2f;
        }, "THE BEACON BURNS", MapBuilder.Wilds[1].name, true, true, 58f, 5f, true);
    }

    // ---------------------------------------------------------------- quest HUD
    string QuestProgress()
    {
        switch (quest.kind)
        {
            case QuestKind.Seek:
            {
                float best = 999f;
                var pp = PlayerController.I != null ? PlayerController.I.transform.position : Vector3.zero;
                foreach (var s in questProps) if (s != null) best = Mathf.Min(best, Vector3.Distance(pp, s.transform.position));
                string hum = best < 9f ? "The Ember is singing!" : best < 18f ? "The Ember hums loudly" : best < 30f ? "The Ember hums softly" : "The Ember is quiet";
                return $"Ash Memories  {Bits(questMask)} / {Quests.SeekCount}   ·   {hum}";
            }
            case QuestKind.Runes: return $"Stones awake  {Bits(questMask)} / 4";
            case QuestKind.Climb:
            {
                float y = PlayerController.I != null ? Mathf.Max(0f, PlayerController.I.transform.position.y) : 0f;
                return $"Height  {y:F0}m / {MapBuilder.BeaconPos.y:F0}m   ·   walk into the wooden pegs to climb";
            }
            default:
                return PlayerController.I != null ? $"Hold SHIFT to sprint   ·   {Mathf.Max(0, Mathf.RoundToInt(RoadLength - RoadMetres(PlayerController.I.transform.position)))}m to the gate" : "";
        }
    }

    void DrawQuestUI(float w, float h)
    {
        var head = new GUIStyle(center) { fontSize = 15, fontStyle = FontStyle.Bold };
        var body = new GUIStyle(center) { fontSize = 16 };
        Shadowed(new Rect(0, 24, w, 24), "QUEST  ·  " + quest.title, head, new Color(1f, 0.75f, 0.4f, 0.95f));
        if (!questStarted)
        {
            float d = PlayerController.I != null ? Vector3.Distance(Flat(PlayerController.I.transform.position), Flat(QuestTarget)) : 0f;
            Shadowed(new Rect(0, 46, w, 24), $"Travel to {QuestPlace}   ·   {Mathf.RoundToInt(d)}m", body, Color.white);
        }
        else
        {
            Shadowed(new Rect(0, 46, w, 24), quest.objective, body, Color.white);
            Shadowed(new Rect(0, 70, w, 24), QuestProgress(), body, QuestColor);
            if (quest.clue.Length > 0) Shadowed(new Rect(0, 98, w, 28), "“" + quest.clue + "”", new GUIStyle(center) { fontSize = 18, fontStyle = FontStyle.Italic }, new Color(1f, 0.92f, 0.75f));
        }
        if (!QuestHidesWaypoint) DrawWaypoint(w, h, QuestTarget + Vector3.up * 2.5f, QuestPlace, 0f);
        if (quest.kind == QuestKind.Runes && questStarted && Camera.main != null)
            for (int i = 0; i < MapBuilder.RuneSpots.Count; i++)
            {
                var sp = GraphicsLevel.ScreenPoint(Camera.main, MapBuilder.RuneSpots[i] + Vector3.up * 4.4f);
                if (sp.z < 1f || sp.z > 16f) continue; // you have to walk up to a stone to read it
                float ui = Screen.height / h;
                Shadowed(new Rect(sp.x / ui - 100, (Screen.height - sp.y) / ui, 200, 26), Quests.RuneName[i], new GUIStyle(center) { fontSize = 20, fontStyle = FontStyle.Bold }, QuestColor);
            }
        if (prompt != null) Glow(new Rect(0, h * 0.56f, w, 36), prompt, new GUIStyle(mid) { fontSize = 24 }, new Color(1f, 0.85f, 0.4f), 0.6f);
        var pl = PlayerController.I;
        if (pl != null && pl.Climbing) Shadowed(new Rect(0, h * 0.62f, w, 26), "W / S  climb     A / D  sideways     SPACE  let go", body, Color.white);
    }

    // ================================================================ rising again after death
    Phase fellDuring;

    void RiseAgain()
    {
        var p = PlayerController.I;
        if (p == null) { RestartRealm(); return; }
        if (cineActive) EndCine();
        p.Revive();
        phase = fellDuring;
        foreach (var e in Enemy.All.ToArray())
            if (e != null && e.type != EnemyType.Totem && Vector3.Distance(e.transform.position, p.transform.position) < 9f) e.Stagger(1.5f, true);
        if (hazard != null) hazardAt = RoadMetres(p.transform.position) - 24f;
        FX.Ring(p.transform.position, GameAssets.I.shockwave, 9f, 0.7f);
        SFX.Play(SFX.S.Spawn, 0.9f, 0.9f);
        ShowMessage("RISE AGAIN", 1.6f);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Autosave();
    }

    // ================================================================ saving
    static bool pendingLoad;
    SaveData resume;             // applied on the first frame, once the hero exists
    float saveT;

    void UpdateAutosave()
    {
        saveT -= Time.unscaledDeltaTime;
        if (saveT <= 0f && !paused) { saveT = 4f; Autosave(); }
    }

    void SaveStage(string stage, int map)
    {
        var d = SaveGame.Current;
        if (!storyMode || d == null) return;
        if (d.map != map) { d.wave = 0; d.quest = 0; d.questMask = 0; d.questStarted = false; }
        d.stage = stage; d.map = map; d.hero = SelectedHero;
        StoreProgress(d);
        SaveGame.Write();
    }

    void StoreProgress(SaveData d)
    {
        d.score = score; d.kills = kills; d.time = runTime;
        d.bonusHealth = PlayerController.bonusHealth; d.bonusDamage = PlayerController.bonusDamage; d.chests = EmberChest.opened;
        Upgrades.Store(d);
    }

    // Snapshot of the exact moment: place, health, quest progress, and every enemy still standing.
    void Autosave()
    {
        var d = SaveGame.Current; var p = PlayerController.I;
        if (!storyMode || d == null || p == null || resume != null || placePending || fadeTarget > 0f) return;
        var at = phase == Phase.GameOver ? fellDuring : phase;
        if (at != Phase.Explore && at != Phase.Countdown && at != Phase.Fighting) return;
        d.stage = "run"; d.hero = SelectedHero; d.map = SelectedMap; d.wave = waveIndex;
        d.quest = questStep; d.questMask = questMask; d.questStarted = questStarted;
        d.pos = p.Grounded ? p.transform.position : lastSafe;
        d.yaw = p.transform.eulerAngles.y;
        d.health = p.health.IsDead ? p.health.maxHealth : p.health.current; // fallen heroes rise at full health
        d.rage = p.rage; d.weapon = (int)p.Weapon;
        d.fighting = at == Phase.Fighting; d.inZone = activeZone != null; d.bossArena = inBossArena;
        d.missionT = missionT; d.hold = holdProgress; d.holdPos = holdPos;
        d.enemies.Clear(); d.pending.Clear();
        if (d.fighting)
        {
            foreach (var e in Enemy.All)
                if (e != null && !e.health.IsDead) d.enemies.Add(new EnemySave { type = (int)e.type, elite = e.elite, hp = e.health.Fraction, pos = e.transform.position });
            foreach (var t in pending) d.pending.Add((int)t);
        }
        StoreProgress(d);
        SaveGame.Write();
    }

    void OnApplicationQuit() { Autosave(); }

    void ContinueStory()
    {
        var d = SaveGame.Peek();
        if (d == null) return;
        SaveGame.Current = d;
        storyMode = true; pendingLoad = true; skipTitle = false;
        SelectedHero = d.hero; SelectedMap = d.map;
        Time.timeScale = 1f;
        Reload();
    }

    // Runs in Awake after the world is built.
    void LoadSaved()
    {
        var d = SaveGame.Current;
        score = d.score; kills = d.kills; runTime = d.time;
        PlayerController.bonusHealth = d.bonusHealth; PlayerController.bonusDamage = d.bonusDamage; EmberChest.opened = d.chests;
        Upgrades.Load(d);
        switch (d.stage)
        {
            case "run": phase = Phase.Countdown; countdown = 99f; resume = d; break;
            case "victory": waveIndex = Waves.Length - 1; StoryAfterVictory(); break;
            case "camp": StartCamp(); break;
            default: StartStory(new[] { Story.ChapterIntro(SelectedMap) }, BeginRun); break;
        }
    }

    // The realms grew in save version 2, so places stored by older saves may now be inside a wall.
    // Keeps all progress, but continues from the last battlefield that was cleared (or the start of the realm).
    static void MoveIntoNewWorld(SaveData d)
    {
        d.version = SaveData.Latest;
        if (d.bossArena) return; // the boss arenas have not changed
        bool first = d.wave <= 0 || MapBuilder.Zones.Count == 0;
        d.pos = first ? MapBuilder.StartPos : MapBuilder.Zones[Mathf.Min(d.wave, MapBuilder.Zones.Count) - 1].center;
        if (first) d.yaw = MapBuilder.StartYaw;
        d.fighting = d.inZone = d.questStarted = false;
        d.enemies.Clear(); d.pending.Clear();
        d.missionT = d.hold = 0f;
        if (AutoTest.Enabled) Debug.Log($"[Save] old save moved to {d.pos}");
    }

    void ApplyResume()
    {
        var d = resume; resume = null;
        var p = PlayerController.I;
        if (d.version < SaveData.Latest) MoveIntoNewWorld(d);
        startWave = d.wave;
        waveIndex = d.wave - 1;
        NextWave();
        dialogue.Clear(); // already heard
        OpenEarlierGates();
        SetupQuest(d.quest, d.questMask, d.questStarted);
        inBossArena = d.bossArena;
        arenaCenter = Vector3.zero; arenaRadius = 21f;
        phase = Phase.Explore;
        p.Teleport(d.pos, d.yaw);
        placePending = false;
        lastSafe = d.pos;
        p.RestoreState(d.health, d.rage, d.weapon);
        if (d.inZone && waveIndex < MapBuilder.Zones.Count)
        {
            activeZone = MapBuilder.Zones[waveIndex];
            arenaCenter = Flat(activeZone.center); arenaRadius = activeZone.radius;
            activeZone.entry.SetImmediate(true); activeZone.exit.SetImmediate(true);
        }
        if (d.fighting && (d.inZone || d.bossArena))
        {
            phase = Phase.Fighting;
            missionT = d.missionT; holdProgress = d.hold; holdPos = d.holdPos;
            if (mission.kind == MissionKind.Hold) BuildHoldMarker();
            foreach (var t in d.pending) pending.Enqueue((EnemyType)t);
            foreach (var s in d.enemies)
            {
                Enemy.nextElite = s.elite;
                var e = Spawn((EnemyType)s.type, s.pos);
                e.health.current = Mathf.Max(1f, s.hp * e.health.maxHealth);
                if (e.type == EnemyType.Boss) boss = e;
                else if (e.elite) huntTarget = e;
            }
            spawnTimer = 1.5f;
        }
        else if (d.inZone || d.bossArena) { phase = Phase.Countdown; countdown = 3f; }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        ShowMessage("WELCOME BACK", 1.8f);
        if (AutoTest.Enabled) Debug.Log($"[Save] resumed map={d.map} wave={d.wave} quest={d.quest} mask={d.questMask} pos={p.transform.position} hp={p.health.current:F0} phase={phase} enemies={Enemy.All.Count} pending={pending.Count}");
    }

    void OpenEarlierGates()
    {
        for (int i = 0; i < waveIndex && i < MapBuilder.Zones.Count; i++)
        {
            MapBuilder.Zones[i].entry.SetImmediate(false);
            MapBuilder.Zones[i].exit.SetImmediate(false);
        }
    }

    // ================================================================ AutoTest
    // Where a player who already knows the answers would walk next. `direct` = walk straight, even into a wall.
    public bool BotTarget(out Vector3 target, out bool direct)
    {
        direct = false; target = Waypoint;
        var p = PlayerController.I;
        if (phase != Phase.Explore) return HasHoldTarget;
        if (quest == null || p == null || !questStarted) { if (quest != null) target = QuestTarget + (quest.kind == QuestKind.Escape ? RoadDir * 8f : Vector3.zero); return true; }
        Vector3 pos = p.transform.position;
        switch (quest.kind)
        {
            case QuestKind.Seek:
            {
                float best = float.MaxValue;
                foreach (var s in questProps)
                    if (s != null && Vector3.Distance(s.transform.position, pos) < best) { best = Vector3.Distance(s.transform.position, pos); target = s.transform.position; }
                if (target.y - pos.y < 2.5f) return true;
                ClimbSurface wall = null;
                foreach (var c in ClimbSurface.All) if (wall == null || Vector3.Distance(c.Top, target) < Vector3.Distance(wall.Top, target)) wall = c;
                direct = p.Climbing || Vector3.Distance(Flat(wall.Foot), Flat(pos)) < 0.8f || botNode == 1;
                botNode = direct ? 1 : 0;
                if (Vector3.Distance(Flat(wall.Foot), Flat(pos)) > 3f) { direct = false; botNode = 0; }
                target = direct ? wall.Top : wall.Foot;
                return true;
            }
            case QuestKind.Runes:
            {
                int i = quest.order[Mathf.Min(3, Bits(questMask))];
                target = MapBuilder.RuneSpots[i];
                if (Vector3.Distance(Flat(pos), Flat(target)) < 2.8f) autoInteract = true;
                return true;
            }
            case QuestKind.Climb:
                if (botNode > 0 && pos.y < 1f && !p.Climbing && Vector3.Distance(pos, MapBuilder.ClimbRoute[0]) > 3f) botNode = 0; // fell off
                while (botNode < MapBuilder.ClimbRoute.Count - 1 && !p.Climbing && Vector3.Distance(MapBuilder.ClimbRoute[botNode], pos) < 0.7f) botNode++;
                target = MapBuilder.ClimbRoute[botNode];
                direct = botNode > 0;
                return true;
            default:
                target = MapBuilder.EscapeTo;
                foreach (var n in MapBuilder.EscapeRoute) if (RoadMetres(n) > RoadMetres(pos) + 0.8f) { target = n; break; }
                direct = true;
                return true;
        }
    }

    public string QuestState => quest == null ? "none" : $"{quest.kind}{(questStarted ? "" : "(travel)")}:{Bits(questMask)}";
    public string PhaseName => phase.ToString();
    public bool IsDown => phase == Phase.GameOver;
    public void BotRise() { if (phase == Phase.GameOver && deathT > 2.5f) RiseAgain(); }
}
