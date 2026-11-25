// Each realm is a chain of six missions (one per wave of MapDef.waves) with in-game dialogue.
// Lines are "SPEAKER|text". "EMBER" is the voice of the stolen Flame the hero carries; "HERO" is replaced by the hero's name.
public enum MissionKind { Slay, Destroy, Hold, Survive, Hunt, Boss }

public class Mission
{
    public MissionKind kind;
    public string title, objective;
    public string[] intro, outro;
    public int count = 3;        // totems to destroy
    public float seconds = 30f;  // hold / survive duration
}

public static class Missions
{
    public static readonly string[] TotemName = { "Ash Totem", "Rime Spire", "Storm Rod" };
    public static readonly string[] HoldName = { "THE BEACON", "THE WARDSTONE", "THE GROUNDING STONE" };
    public static readonly string[] EliteName = { "GHARROK, PIT CHAMPION", "THE FROST WARDEN", "OZREK'S HERALD" };

    static Mission M(MissionKind k, string title, string obj, string[] intro, string[] outro, int count = 3, float seconds = 30f)
        => new Mission { kind = k, title = title, objective = obj, intro = intro, outro = outro, count = count, seconds = seconds };

    public static readonly Mission[][] All =
    {
        // ---------------- Chapter I : Cinder Colosseum
        new[]
        {
            M(MissionKind.Slay, "THE GATES OF ASH", "Cut down the gate guards",
                new[] { "EMBER|You hear them? The dead stand guard at their own gates.", "HERO|Then they can fall at them too." },
                new[] { "EMBER|The gate is open. Vorthak knows you are here." }),
            M(MissionKind.Destroy, "BURN THE ASH TOTEMS", "Destroy the Ash Totems",
                new[] { "EMBER|Those totems drink the ash and spit out ghouls. Break them, or this never ends.", "HERO|Then I break them." },
                new[] { "EMBER|Good. The ground stops screaming." }, 3),
            M(MissionKind.Hold, "LIGHT THE BEACON", "Stand in the beacon until it burns",
                new[] { "EMBER|The old beacon still remembers fire. Stand in it — let me wake it through you.", "EMBER|They will come for you while it burns. Hold." },
                new[] { "EMBER|Look — the first light in a hundred years.", "HERO|Let him see it from his throne." }, 3, 26f),
            M(MissionKind.Hunt, "THE PIT CHAMPION", "Slay Gharrok, the Pit Champion",
                new[] { "GHARROK|A living champion? The Hollow King will feast tonight!", "HERO|Come and take your feast." },
                new[] { "EMBER|The crowd that cheered him is only dust now. So is he." }),
            M(MissionKind.Survive, "THE FEEDING PIT", "Survive the feeding pit",
                new[] { "EMBER|The gates are sealing — they mean to bury you in bodies!", "HERO|Then I stand on top of the pile." },
                new[] { "EMBER|The pit is quiet. The throne is not." }, 3, 40f),
            M(MissionKind.Boss, "THE HOLLOW KING", "Slay Vorthak, the Hollow King",
                new[] { "VORTHAK|A crumb of the Flame, walking on two legs. I will put it out with my hand.", "HERO|You wear our Ember in your chest. I'm here to take it back." },
                new string[0]),
        },
        // ---------------- Chapter II : Frostveil Hollow
        new[]
        {
            M(MissionKind.Slay, "THE SILENT GROVE", "Clear the grove of thralls",
                new[] { "EMBER|It's cold. I am so small here...", "HERO|Then burn brighter. I'll do the rest." },
                new[] { "EMBER|The thralls were villagers once. Skaldra keeps them like dolls." }),
            M(MissionKind.Hold, "THAW THE WARDSTONE", "Stand on the Wardstone until it thaws",
                new[] { "EMBER|The wardstone kept this grove warm before the frost. Give it my heat.", "EMBER|Stay on the stone. Do not let them push you off." },
                new[] { "EMBER|Feel that? Spring, buried under the ice. Waiting." }, 3, 28f),
            M(MissionKind.Destroy, "SHATTER THE RIME SPIRES", "Shatter the Rime Spires",
                new[] { "SKALDRA|Little ember... my spires will freeze you where you stand.", "HERO|Ice breaks." },
                new[] { "EMBER|Her spires are dust. Now she will come herself — soon." }, 3),
            M(MissionKind.Survive, "THE WHITE STORM", "Survive the white storm",
                new[] { "EMBER|She's throwing every frozen soul in the hollow at us!", "HERO|Keep me warm. I'll keep us alive." },
                new[] { "EMBER|The storm breaks. Her crown is close — I can hear the second Ember singing." }, 3, 42f),
            M(MissionKind.Hunt, "THE FROST WARDEN", "Slay the Frost Warden",
                new[] { "WARDEN|None pass to the Matriarch. None.", "HERO|One will." },
                new[] { "EMBER|The way to her throne is open." }),
            M(MissionKind.Boss, "THE RIME MATRIARCH", "Shatter Skaldra, the Rime Matriarch",
                new[] { "SKALDRA|You could rest here, child. Everyone rests here. Forever.", "HERO|Not yet." },
                new string[0]),
        },
        // ---------------- Chapter III : Stormspire Summit
        new[]
        {
            M(MissionKind.Slay, "THE CLOUD STAIR", "Fight your way up the cloud stair",
                new[] { "EMBER|Two Embers in your chest, and the third above us. Climb.", "HERO|I can feel the lightning in my teeth." },
                new[] { "EMBER|Higher. He is watching us climb." }),
            M(MissionKind.Destroy, "BREAK THE STORM RODS", "Destroy the Storm Rods",
                new[] { "EMBER|Those rods pull the storm down into his soldiers. Break them and the husks go weak.", "HERO|Rods. Husks. Tyrant. In that order." },
                new[] { "EMBER|The sky flickers... he felt that." }, 4),
            M(MissionKind.Hunt, "OZREK'S HERALD", "Slay Ozrek's Herald",
                new[] { "HERALD|Kneel before the storm, and it may only kill you quickly.", "HERO|I don't kneel." },
                new[] { "EMBER|His herald is silent. Only the tyrant remains — and his storm." }),
            M(MissionKind.Hold, "GROUND THE STORM", "Hold the Grounding Stone",
                new[] { "EMBER|This stone can drink the lightning. Stand on it and I will drain his sky.", "EMBER|Every bolt he throws makes us stronger. Hold!" },
                new[] { "EMBER|The storm stutters. The Summit is open." }, 3, 30f),
            M(MissionKind.Survive, "THE EYE OF THE STORM", "Survive the eye of the storm",
                new[] { "OZREK|You want my sky? Then drown in it!", "HERO|I've walked through fire and ice. Rain won't stop me." },
                new[] { "EMBER|Three Embers, one note. Finish this." }, 3, 45f),
            M(MissionKind.Boss, "THE THUNDER TYRANT", "Silence Ozrek, the Thunder Tyrant",
                new[] { "OZREK|I tore a hole in the heavens. What are you?", "HERO|The one who closes it." },
                new string[0]),
        },
    };

    public static Mission Get(int map, int index)
    {
        var m = All[UnityEngine.Mathf.Clamp(map, 0, All.Length - 1)];
        return m[UnityEngine.Mathf.Clamp(index, 0, m.Length - 1)];
    }
}
