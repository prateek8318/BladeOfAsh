// Each realm is a chain of six missions (one per wave of MapDef.waves) with voiced in-game dialogue.
// Lines are "SPEAKER|text". "EMBER" is the voice of the stolen Flame the hero carries; "HERO" is spoken
// by whichever champion is playing (recorded once per hero). Every line is voiced (see Voice / VoiceForge).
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
    public static readonly string[] TotemName = { "Ash Totem", "Rime Spire", "Storm Rod", "Ash Censer", "Godflame Pillar" };
    public static readonly string[] HoldName = { "THE BEACON", "THE WARDSTONE", "THE GROUNDING STONE", "THE BELL OF EMBERHOLD", "THE OATHSTONE" };
    public static readonly string[] EliteName = { "GHARROK, PIT CHAMPION", "THE FROST WARDEN", "OZREK'S HERALD", "THE REGENT'S SENTINEL", "THE LAST KEEPER" };

    static Mission M(MissionKind k, string title, string obj, string[] intro, string[] outro, int count = 3, float seconds = 30f)
        => new Mission { kind = k, title = title, objective = obj, intro = intro, outro = outro, count = count, seconds = seconds };

    public static readonly Mission[][] All =
    {
        // ================================================================ Chapter I : Cinder Colosseum
        new[]
        {
            M(MissionKind.Slay, "THE GATES OF ASH", "Cut down the gate guards",
                new[]
                {
                    "EMBER|Wake. You are standing on the bones of Emberhold's champions.",
                    "HERO|I know where I stand. I came here to stand.",
                    "EMBER|The dead keep the gate now. They do not tire, and they do not forgive.",
                    "HERO|Neither do I.",
                },
                new[] { "EMBER|The gate is open. Somewhere above us, Vorthak has turned his head.", "HERO|Let him watch." }),
            M(MissionKind.Destroy, "BURN THE ASH TOTEMS", "Destroy the Ash Totems",
                new[]
                {
                    "EMBER|Those totems drink the ash of the fallen and give it back as ghouls.",
                    "HERO|Then they are wells. And wells can be broken.",
                    "EMBER|Break them, and this arena forgets how to bleed.",
                },
                new[] { "EMBER|Listen. The ground has stopped screaming.", "HERO|It will scream again. Not for us." }, 3),
            M(MissionKind.Hold, "LIGHT THE BEACON", "Stand in the beacon until it burns",
                new[]
                {
                    "EMBER|This beacon called the people to the games, long ago. It still remembers fire.",
                    "EMBER|Stand in it. Let me burn through you. It will hurt.",
                    "HERO|Everything worth doing hurts. Begin.",
                    "EMBER|They will come for you while it burns. Do not step out. Not for anything.",
                },
                new[] { "EMBER|Look up. The first true light in a hundred years.", "HERO|Let the Hollow King see it from his throne. Let him count the hours." }, 3, 26f),
            M(MissionKind.Hunt, "THE PIT CHAMPION", "Slay Gharrok, the Pit Champion",
                new[]
                {
                    "GHARROK|A living fighter, in my pit! The crowd is dust, but I still hear them roar!",
                    "HERO|Then let them hear you fall.",
                    "GHARROK|I have broken a thousand like you. The Hollow King will feast tonight!",
                    "HERO|Come, then. Take your feast.",
                },
                new[] { "EMBER|He fought for an empty crowd. Even the dead deserve better.", "HERO|He chose his master. I only chose the ending." }),
            M(MissionKind.Survive, "THE FEEDING PIT", "Survive the feeding pit",
                new[]
                {
                    "EMBER|The gates are sealing. He means to bury you under bodies.",
                    "HERO|Then I will stand on the pile until it reaches his throne.",
                    "EMBER|Breathe. Strike. Breathe. Do not let them circle you.",
                },
                new[] { "EMBER|The pit is quiet. The throne is not.", "HERO|Good. I am tired of his servants." }, 3, 40f),
            M(MissionKind.Boss, "THE HOLLOW KING", "Slay Vorthak, the Hollow King",
                new[]
                {
                    "VORTHAK|A crumb of the Flame... walking on two legs. How brave. How small.",
                    "HERO|You wear our Ember in your chest, Vorthak. I have come to cut it out.",
                    "VORTHAK|I sat on this throne when your grandfathers were children. I will sit here when your name is ash.",
                    "HERO|Then stand up from it. One last time.",
                },
                new string[0]),
        },
        // ================================================================ Chapter II : Frostveil Hollow
        new[]
        {
            M(MissionKind.Slay, "THE SILENT GROVE", "Clear the grove of thralls",
                new[]
                {
                    "EMBER|It is so cold here. I feel... small.",
                    "HERO|You were small in the colosseum too. You burned anyway.",
                    "EMBER|These thralls were villagers once. Woodcutters. Mothers. She keeps them like dolls.",
                    "HERO|Then I will set them down. Gently, if I can. Quickly, if I cannot.",
                },
                new[] { "EMBER|They are at rest now. Thank you for that.", "HERO|Do not thank me. Thank me when the Matriarch is gone." }),
            M(MissionKind.Hold, "THAW THE WARDSTONE", "Stand on the Wardstone until it thaws",
                new[]
                {
                    "EMBER|The wardstone kept this grove green before the frost. Give it my heat.",
                    "HERO|And you? What does it leave you?",
                    "EMBER|Enough. Stay on the stone. Do not let them push you off.",
                },
                new[] { "EMBER|Feel that? Spring. Buried under the ice, waiting all this time.", "HERO|Then it waited long enough." }, 3, 28f),
            M(MissionKind.Destroy, "SHATTER THE RIME SPIRES", "Shatter the Rime Spires",
                new[]
                {
                    "SKALDRA|Little ember. You come into my hollow and you bring... warmth? How rude.",
                    "SKALDRA|My spires will hold you still, child. As still as all the others.",
                    "HERO|I have broken stone. Ice is only stone that forgot it was water.",
                },
                new[] { "EMBER|Her spires are dust. She will come for us herself now.", "HERO|Good. I am done talking to her shadows." }, 3),
            M(MissionKind.Survive, "THE WHITE STORM", "Survive the white storm",
                new[]
                {
                    "EMBER|She is throwing every frozen soul in the hollow at us!",
                    "HERO|Keep me warm, Ember. I will keep us alive.",
                    "SKALDRA|Why struggle? Lie down in the snow. It is soft. It is quiet. It is forever.",
                    "HERO|Forever can wait.",
                },
                new[] { "EMBER|The storm breaks. I can hear the second Ember singing beneath her crown.", "HERO|Then we go and listen." }, 3, 42f),
            M(MissionKind.Hunt, "THE FROST WARDEN", "Slay the Frost Warden",
                new[]
                {
                    "WARDEN|None pass to the Matriarch. None have passed in a hundred winters.",
                    "HERO|Then count to a hundred and one.",
                },
                new[] { "EMBER|The way to her throne is open.", "HERO|Stay close to me, little flame. This is where it gets cold." }),
            M(MissionKind.Boss, "THE RIME MATRIARCH", "Shatter Skaldra, the Rime Matriarch",
                new[]
                {
                    "SKALDRA|You could rest here, child. Everyone rests here. No hunger. No grief. Only the quiet.",
                    "HERO|I have grief. I carry it like a sword. You will not take it from me.",
                    "SKALDRA|Then I will take the sword. And then the hand.",
                    "HERO|Try.",
                },
                new string[0]),
        },
        // ================================================================ Chapter III : Stormspire Summit
        new[]
        {
            M(MissionKind.Slay, "THE CLOUD STAIR", "Fight your way up the cloud stair",
                new[]
                {
                    "EMBER|Two Embers in your chest, and the third above us. Climb.",
                    "HERO|I can feel the lightning in my teeth.",
                    "EMBER|That is him. Ozrek. He knows we are coming. He wants us to know he knows.",
                    "HERO|Then let us not keep him waiting.",
                },
                new[] { "EMBER|Higher. He is watching every step.", "HERO|Let him. A man who watches is a man who is afraid." }),
            M(MissionKind.Destroy, "BREAK THE STORM RODS", "Destroy the Storm Rods",
                new[]
                {
                    "EMBER|Those rods pull his storm down into the husks. Break them and his soldiers go weak.",
                    "HERO|Rods. Then husks. Then the tyrant. In that order.",
                },
                new[] { "EMBER|The sky flickered. He felt that.", "HERO|Good. I want him to feel all of it." }, 4),
            M(MissionKind.Hunt, "OZREK'S HERALD", "Slay Ozrek's Herald",
                new[]
                {
                    "HERALD|Kneel before the storm, and it may kill you quickly. That is the only mercy here.",
                    "HERO|I have not knelt to fire or frost. I will not kneel to weather.",
                },
                new[] { "EMBER|His herald is silent. Only the tyrant remains. Him, and his storm." }),
            M(MissionKind.Hold, "GROUND THE STORM", "Hold the Grounding Stone",
                new[]
                {
                    "EMBER|This stone can drink the lightning. Stand on it, and I will drain his sky.",
                    "OZREK|You would steal my storm? I am the storm, insect!",
                    "EMBER|Every bolt he throws makes us stronger. Hold!",
                },
                new[] { "EMBER|The storm stutters. The summit is open.", "HERO|Then we finish it." }, 3, 30f),
            M(MissionKind.Survive, "THE EYE OF THE STORM", "Survive the eye of the storm",
                new[]
                {
                    "OZREK|You want my sky? Then drown in it!",
                    "HERO|I have walked through fire and ice. Rain will not stop me.",
                    "EMBER|Stay on your feet. When the sky splits, move.",
                },
                new[] { "EMBER|Three Embers. One note. Finish this.", "HERO|Together, then." }, 3, 45f),
            M(MissionKind.Boss, "THE THUNDER TYRANT", "Silence Ozrek, the Thunder Tyrant",
                new[]
                {
                    "OZREK|I tore a hole in the heavens with my bare hands. What have you done, little thing?",
                    "HERO|I have walked here. Through your brothers. Through your sister. Now through you.",
                    "OZREK|Then come, and learn what a god sounds like when he is angry.",
                    "HERO|You are not a god. You are a thief standing on a mountain.",
                },
                new string[0]),
        },
        // ================================================================ Chapter IV : Emberhold, the Burnt Capital
        new[]
        {
            M(MissionKind.Slay, "THE ROAD HOME", "Break the ash legion at the gates",
                new[]
                {
                    "EMBER|Emberhold. We are home. Why does it not feel like home?",
                    "HERO|Because someone else is living in it.",
                    "MORVAIN|Champion! You have carried my Embers so very far. Kneel, and I will take the weight from you.",
                    "HERO|Morvain. The king's own regent. I should have known the rot had a face.",
                    "MORVAIN|I opened the gates, yes. Hate me later. You have soldiers to kill first.",
                },
                new[] { "EMBER|He opened the gates to the tyrants. He let the Flame be broken.", "HERO|Then he will answer for every year of ash." }),
            M(MissionKind.Destroy, "SNUFF THE CENSERS", "Destroy the Ash Censers",
                new[]
                {
                    "EMBER|Those censers breathe ash over the whole city. That is why nothing grows here.",
                    "HERO|Then they go out. All of them.",
                    "MORVAIN|Do you know how long it took to choke this city? You are undoing a masterpiece.",
                },
                new[] { "EMBER|The air is clearing. I can smell rain.", "HERO|I had forgotten what that smelled like." }, 4),
            M(MissionKind.Hold, "RING THE BELL OF EMBERHOLD", "Hold the bell tower until the bell rings",
                new[]
                {
                    "EMBER|The great bell. It rang for every king's crowning, every harvest, every victory.",
                    "HERO|And it has been silent for a hundred years. Let it speak.",
                    "EMBER|Stand fast while I warm the bronze. The whole city will hear it. So will he.",
                },
                new[] { "EMBER|Listen to it. Every soul in Emberhold just remembered its name.", "MORVAIN|Ring your little bell. It changes nothing." }, 3, 32f),
            M(MissionKind.Hunt, "THE REGENT'S SENTINEL", "Slay the Regent's Sentinel",
                new[]
                {
                    "SENTINEL|The Regent's door is sealed. My life is the seal.",
                    "HERO|Then I will break it.",
                },
                new[] { "EMBER|The way to the throne hall is open.", "HERO|He is waiting for us. He has been waiting a long time." }),
            M(MissionKind.Survive, "THE BURNING MARKET", "Survive the burning market",
                new[]
                {
                    "MORVAIN|You want to know why I did it? Live long enough, and I will tell you!",
                    "EMBER|He is setting the old market on fire with us in it!",
                    "HERO|Then we fight in the fire. We have done it before.",
                },
                new[] { "EMBER|The flames are dying. The throne hall is ahead.", "HERO|Now he talks. Or now he dies." }, 3, 45f),
            M(MissionKind.Boss, "THE ASH REGENT", "Defeat Morvain, the Ash Regent",
                new[]
                {
                    "MORVAIN|Champion. Before you swing that blade, ask yourself one question.",
                    "MORVAIN|Why would a loyal man break the Flame he was sworn to protect?",
                    "HERO|Greed. Fear. It does not matter which.",
                    "MORVAIN|It matters more than anything you have ever done. But you will not listen. They never listen.",
                },
                new string[0]),
        },
        // ================================================================ Chapter V : The Undying Throne
        new[]
        {
            M(MissionKind.Slay, "WHAT THE FLAME REMEMBERS", "Cut through the ash-born",
                new[]
                {
                    "HERO|Ember. Morvain said the Flame was a prison. Is it true?",
                    "EMBER|...",
                    "HERO|Answer me.",
                    "EMBER|I do not know. There are places inside me I cannot see. Something sleeps there. Something old.",
                    "HERO|Then we see it together. Stay with me.",
                },
                new[] { "EMBER|The altar is close. I can feel it pulling. Like a hand around my heart." }),
            M(MissionKind.Destroy, "TOPPLE THE GODFLAME PILLARS", "Topple the Godflame Pillars",
                new[]
                {
                    "EMBER|Those pillars were not built by people. They were built for him.",
                    "HERO|For who?",
                    "AURELION|For me, little champion. Hello. Thank you for carrying my heart home.",
                    "HERO|Ember. Was that you?",
                    "EMBER|No. No! That was the thing beneath me. It is waking!",
                },
                new[] { "AURELION|Break my pillars if it pleases you. A god does not need furniture.", "HERO|We will see what a god needs." }, 4),
            M(MissionKind.Hold, "THE OATHSTONE", "Swear your oath upon the Oathstone",
                new[]
                {
                    "EMBER|Every keeper of the Flame swore an oath on this stone. To guard it. Not to use it.",
                    "HERO|Then I swear it now. Hold the line, Ember. Let them come.",
                    "AURELION|Oaths. Mortals love their little promises.",
                },
                new[] { "EMBER|It is sworn. Whatever happens, the Flame belongs to the living now.", "HERO|Then let us take it back from the dead god." }, 3, 34f),
            M(MissionKind.Survive, "THE GOD'S ARMY", "Survive Aurelion's ash-born legion",
                new[]
                {
                    "AURELION|Morvain broke me into pieces. Three tyrants fed on me for a hundred years. I am hungry.",
                    "HERO|You were never the Flame. You were the thing it was guarding against.",
                    "AURELION|Clever. It changes nothing. Kneel, or be fuel.",
                },
                new[] { "EMBER|He is pouring everything he has into the altar. He is coming.", "HERO|Good. I am done with his children." }, 3, 48f),
            M(MissionKind.Hunt, "THE LAST KEEPER", "Free the Last Keeper",
                new[]
                {
                    "KEEPER|I guarded the Flame for three hundred years. Now I guard him. I cannot stop.",
                    "HERO|Then let me stop you. You have earned your rest.",
                },
                new[] { "EMBER|The last keeper is free. There is no one left between us and him.", "HERO|There never was. Only us." }),
            M(MissionKind.Boss, "THE UNDYING THRONE", "Defeat Aurelion, the Ashen God",
                new[]
                {
                    "AURELION|I was here before your kingdom. Before your language. Before your gods learned to crawl.",
                    "HERO|And you will be gone before the morning.",
                    "EMBER|Champion. Whatever happens, I am with you. Burn bright.",
                    "AURELION|You cannot kill a fire, mortal.",
                    "HERO|I do not need to kill the fire. Only you.",
                },
                new string[0]),
        },
    };

    public static Mission Get(int map, int index)
    {
        var m = All[UnityEngine.Mathf.Clamp(map, 0, All.Length - 1)];
        return m[UnityEngine.Mathf.Clamp(index, 0, m.Length - 1)];
    }
}
