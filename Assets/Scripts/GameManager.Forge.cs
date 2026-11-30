using UnityEngine;

// The forge: spend cinder shards on upgrades. Open it with U, or from the pause menu.
public partial class GameManager
{
    bool forgeOpen, forgeDirect; // forgeDirect: opened with U, so closing it goes straight back to the game
    int forgeIndex;
    float forgeFlash = -10f;
    string forgeNote;
    int missionShards; // shards dropped in this mission, so endless spawns can't be farmed

    void OpenForge(bool direct)
    {
        if (direct) SetPaused(true);
        forgeOpen = true; forgeDirect = direct; forgeNote = null;
    }

    void UpdateForge(bool back, bool ok)
    {
        if (back || Input.GetKeyDown(KeyCode.U))
        {
            forgeOpen = false;
            if (forgeDirect) SetPaused(false);
            return;
        }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) forgeIndex = (forgeIndex + Upgrades.Count - 1) % Upgrades.Count;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) forgeIndex = (forgeIndex + 1) % Upgrades.Count;
        if (ok) BuyUpgrade(forgeIndex);
    }

    void BuyUpgrade(int i)
    {
        if (Upgrades.Buy(i))
        {
            forgeFlash = Time.unscaledTime;
            forgeNote = Upgrades.level[i] == Upgrades.PerkLevel ? "NEW POWER:  " + Upgrades.Perks[i] : $"{Upgrades.Names[i]} IS NOW LEVEL {Upgrades.level[i]}";
            SFX.Play(SFX.S.Parry, 0.9f, 0.7f);
            SFX.Play(SFX.S.Boom, 0.4f, 1.4f);
            Autosave();
        }
        else
        {
            forgeNote = Upgrades.CostOf(i) < 0 ? "Already at the highest level" : $"You need {Upgrades.CostOf(i) - Upgrades.shards} more shards";
            SFX.Play(SFX.S.Hurt, 0.25f, 1.5f);
        }
    }

    void GainShards(Enemy e)
    {
        int n = e.type switch
        {
            EnemyType.Grunt => 6, EnemyType.Stalker => 8, EnemyType.Caster => 8, EnemyType.Brute => e.elite ? 35 : 14, EnemyType.Totem => 10, _ => 120
        };
        if (e.type != EnemyType.Boss) n = Mathf.Min(n, Mathf.Max(0, 150 - missionShards));
        if (n <= 0) return;
        if (e.type != EnemyType.Boss) missionShards += n;
        Upgrades.shards += n;
    }

    void DrawForge(float w, float h)
    {
        Box(new Rect(0, 0, w, h), new Color(0.02f, 0.012f, 0.01f, 0.93f));
        Embers(w, h, 45, 0.6f);
        float pw = Mathf.Min(1040f, w - 120f), x = (w - pw) * 0.5f, y = Mathf.Max(24f, h * 0.06f);
        var title = new GUIStyle(big) { font = titleFont, fontStyle = FontStyle.Normal, fontSize = 60, alignment = TextAnchor.MiddleLeft };
        Shadowed(new Rect(x, y, pw, 70), "THE FORGE", title, new Color(0.97f, 0.91f, 0.82f));
        Shadowed(new Rect(x, y + 10, pw, 50), $"{Upgrades.shards}  CINDER SHARDS", new GUIStyle(mid) { alignment = TextAnchor.MiddleRight }, new Color(1f, 0.65f, 0.3f));
        Box(new Rect(x, y + 76, pw, 2), new Color(1f, 0.5f, 0.18f, 0.7f));

        float ry = y + 94, rh = Mathf.Min(112f, (h - ry - 110f) / Upgrades.Count);
        for (int i = 0; i < Upgrades.Count; i++)
        {
            var r = new Rect(x, ry + i * rh, pw, rh - 10f);
            if (MouseMoved && Hover(r)) forgeIndex = i;
            bool sel = i == forgeIndex;
            float lit = sel ? Mathf.Clamp01(1f - (Time.unscaledTime - forgeFlash) / 0.6f) : 0f;
            Box(r, Color.Lerp(new Color(0.11f, 0.08f, 0.07f, sel ? 0.95f : 0.6f), new Color(1f, 0.55f, 0.2f, 0.9f), lit));
            if (sel) Frame(r, new Color(1f, 0.6f, 0.25f), 2);
            float dim = sel ? 1f : 0.7f;
            Shadowed(new Rect(r.x + 20, r.y + 6, 420, 32), Upgrades.Names[i], new GUIStyle(cardTitle) { alignment = TextAnchor.MiddleLeft }, new Color(1f, 0.92f, 0.82f, dim));
            for (int k = 0; k < Upgrades.MaxLevel; k++)
            {
                var pip = new Rect(r.x + 400 + k * 40, r.y + 17, 32, 10);
                Box(pip, k < Upgrades.level[i] ? new Color(1f, 0.55f, 0.2f, dim) : new Color(1f, 1f, 1f, 0.13f));
                if (k == Upgrades.PerkLevel - 1) Frame(new Rect(pip.x - 3, pip.y - 3, pip.width + 6, pip.height + 6), new Color(1f, 0.85f, 0.5f, 0.8f * dim), 1); // the power
            }
            var line = new GUIStyle(small) { fontSize = 15, wordWrap = false };
            Shadowed(new Rect(r.x + 20, r.y + 36, pw - 220, 27), Upgrades.Effects[i], line, new Color(1, 1, 1, 0.75f * dim));
            if (rh > 92f || sel)
                Shadowed(new Rect(r.x + 20, r.y + 59, pw - 220, 27), (Upgrades.Perk(i) ? "" : $"Level {Upgrades.PerkLevel}:  ") + Upgrades.Perks[i], line,
                    Upgrades.Perk(i) ? new Color(1f, 0.75f, 0.4f, dim) : new Color(1, 1, 1, 0.4f * dim));
            int cost = Upgrades.CostOf(i);
            Shadowed(new Rect(r.xMax - 210, r.y, 190, r.height), cost < 0 ? "MASTERED" : $"{cost} shards", new GUIStyle(mid) { alignment = TextAnchor.MiddleRight, fontSize = 21 },
                cost < 0 ? new Color(1f, 0.8f, 0.45f, dim) : Upgrades.shards >= cost ? new Color(0.65f, 1f, 0.6f, dim) : new Color(1f, 0.45f, 0.4f, dim));
            if (Clicked(r)) { forgeIndex = i; BuyUpgrade(i); }
        }
        if (forgeNote != null) Shadowed(new Rect(0, h - 92, w, 30), forgeNote, new GUIStyle(center) { fontStyle = FontStyle.Bold }, new Color(1f, 0.8f, 0.5f));
        Shadowed(new Rect(0, h - 54, w, 26), "W / S  choose     ENTER  forge     ESC  back     ·     mouse works too", center, new Color(1, 1, 1, 0.5f));
    }
}
