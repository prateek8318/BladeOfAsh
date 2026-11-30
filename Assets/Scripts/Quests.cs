// The journeys between the battles: exploring, puzzles, climbing and escapes.
// Four per realm. `wave` is the battle (0-based) the quest must be finished before.
public enum QuestKind { Seek, Runes, Climb, Escape }

public class Quest
{
    public QuestKind kind;
    public int wave;
    public string title, objective;
    public string[] intro, outro;
    public string[] memories = new string[0]; // Seek: what each Ash Memory shows
    public int[] order = new int[0];          // Runes: the order to wake the stones (index into Quests.RuneName)
    public string clue = "";
}

public static class Quests
{
    public const int SeekCount = 5;
    public static readonly string[] RuneName = { "FLAME", "SWORD", "CROWN", "CUP" };

    public static readonly string[][] WildsName =
    {
        new[] { "THE CINDER FIELDS", "THE WATCHER'S RISE" },
        new[] { "THE SLEEPING WOOD", "THE GLASS TOWER" },
        new[] { "THE SHEPHERD'S HEATH", "THE BROKEN LADDER" },
        new[] { "THE KING'S GARDENS", "THE OLD OBSERVATORY" },
        new[] { "THE BURIED FIELDS", "THE SINGERS' TOWER" },
    };

    static Quest Seek(string title, string[] memories, string[] intro, string[] outro) => new Quest
    { kind = QuestKind.Seek, wave = 1, title = title, objective = "Search the wilds for Ash Memories", memories = memories, intro = intro, outro = outro };
    static Quest Runes(string title, string clue, int[] order, string[] intro, string[] outro) => new Quest
    { kind = QuestKind.Runes, wave = 3, title = title, objective = "Wake the four stones in the right order", clue = clue, order = order, intro = intro, outro = outro };
    static Quest Climb(string title, string[] intro, string[] outro) => new Quest
    { kind = QuestKind.Climb, wave = 3, title = title, objective = "Climb to the top and light the beacon", intro = intro, outro = outro };
    static Quest Escape(string title, string[] intro, string[] outro) => new Quest
    { kind = QuestKind.Escape, wave = 4, title = title, objective = "Run! Reach the far gate", intro = intro, outro = outro };

    public static readonly Quest[][] All =
    {
        new[]
        {
            Seek("THE LAST TOURNAMENT",
                new[]
                {
                    "A crowd on its feet. Wooden swords. No one has ever died here.",
                    "A child on a father's shoulders asks why the Flame never needs wood.",
                    "A man in a regent's cloak watches the Flame, not the fight. He looks afraid.",
                    "The king laughs. Fire needs nothing, he says. The regent does not laugh.",
                    "Night. The regent stands alone before the Flame, whispering. Something whispers back.",
                },
                new[] { "EMBER|Wait. The ash here is full of memories. I can almost hear them.", "HERO|Then we listen before we fight again.", "EMBER|Wander. I will hum when one is near. Some lie high up, where only climbers go." },
                new[] { "HERO|The regent knew something.", "EMBER|Yes. And it frightened him more than any sword." }),
            Runes("THE WATCHER'S RIDDLE", "The flame woke first. Then the sword was drawn.  The crown was raised, and last, the cup ran dry.", new[] { 0, 1, 2, 3 },
                new[] { "EMBER|The old watchtower is sealed. Four stones guard it, and a riddle.", "HERO|No blood this time? I will take the riddle." },
                new[] { "EMBER|The chains are falling. The tower is open." }),
            Climb("THE WATCHER'S RISE",
                new[] { "EMBER|Climb. If we light the beacon up there, every road below will wake." },
                new[] { "HERO|I can see all of it from here. Every burnt field.", "EMBER|Remember it like this. One day you will not recognise it." }),
            Escape("THE ASH TIDE",
                new[] { "EMBER|The ground is moving. Behind us! Run!", "HERO|For once, I agree with running!" },
                new[] { "HERO|Still alive?", "EMBER|I am a flame. You are the one who needs to breathe." }),
        },
        new[]
        {
            Seek("THE WOMAN WHO PLANTED TREES",
                new[]
                {
                    "Skaldra, long ago, plants the first tree of this grove with her bare hands.",
                    "A winter of fever. She carries the sick to the wardstone, one by one.",
                    "She begs the Flame for their lives. The voice that answers is not fire.",
                    "Sleep is kinder than death, it tells her. She is tired enough to believe it.",
                    "The first thrall opens its eyes. She weeps with joy. She does not see that it weeps too.",
                },
                new[] { "EMBER|There are memories frozen in this wood. They are hers.", "HERO|Skaldra's? Then I want to know who she was." },
                new[] { "HERO|She was trying to save them.", "EMBER|Something used her kindness against her." }),
            Runes("THE GLASS LOCK", "Drink from the cup before you lift the sword.  Feed the flame, and only then take the crown.", new[] { 3, 1, 0, 2 },
                new[] { "EMBER|The tower is locked in ice. These four stones hold it shut." },
                new[] { "EMBER|Listen. The ice is letting go." }),
            Climb("THE GLASS TOWER",
                new[] { "HERO|It looks slippery.", "EMBER|It is slippery. Hold on tight." },
                new[] { "EMBER|The frost can see my light for a hundred miles now.", "HERO|Good. Let it worry." }),
            Escape("THE WHITE SLIDE",
                new[] { "EMBER|Avalanche! The whole slope is coming down!", "HERO|Do not look back. Just run!" },
                new[] { "EMBER|That was too close.", "HERO|It was exactly close enough." }),
        },
        new[]
        {
            Seek("THE SHEPHERD'S PRAYER",
                new[]
                {
                    "A shepherd named Ozrek climbs this mountain to ask the sky for rain.",
                    "Three years of drought. He climbs again, and his hands bleed on the stone.",
                    "A voice from far below tells him that the sky is only a door.",
                    "He pulls. The sky tears open. The rain falls, and falls, and does not stop.",
                    "In the valley his village drowns. He calls it thunder, so he need not call it screaming.",
                },
                new[] { "EMBER|These stones remember a man, before the storm had his name.", "HERO|Show me." },
                new[] { "HERO|He only wanted rain.", "EMBER|The same voice again. It was under the Flame. Under me." }),
            Runes("THE THUNDER LOCK", "The crown fell in the storm, and the flame went out.  They raised a cup to the dead, and then they raised a sword.", new[] { 2, 0, 3, 1 },
                new[] { "EMBER|Four stones again. These ones hum like a held breath." },
                new[] { "EMBER|The way up is open. Mind the wind." }),
            Climb("THE BROKEN LADDER",
                new[] { "HERO|Who builds a tower on top of a mountain?", "EMBER|Someone who did not think the mountain was tall enough." },
                new[] { "HERO|We are above the clouds.", "EMBER|It is beautiful. I did not expect it to be beautiful." }),
            Escape("THE WALL OF STORM",
                new[] { "EMBER|The storm has found us! Get to the gate!", "HERO|Then we race the thunder!" },
                new[] { "HERO|I won.", "EMBER|You are smoking a little. But yes. You won." }),
        },
        new[]
        {
            Seek("THREE BLACK LETTERS",
                new[]
                {
                    "Morvain reads an old oath by candlelight. One line has been scratched away.",
                    "He finds the missing line beneath the altar. Guard the lock. Never feed the prisoner.",
                    "He warns the king. The king orders an even greater feast for the Flame.",
                    "Three letters, sealed in black, are sent to three broken people.",
                    "He opens the gates himself. He cannot look at the faces of the guards.",
                },
                new[] { "HERO|These were the king's gardens. People were married here.", "EMBER|Their memories are still here. So are his." },
                new[] { "HERO|A lock. He believed the Flame was a lock.", "EMBER|If he was right, then what am I?" }),
            Runes("THE STARGAZER'S RIDDLE", "No sword without a crown to command it.  No cup without a sword to guard it. And the flame outlives them all.", new[] { 2, 1, 3, 0 },
                new[] { "EMBER|The royal observatory. The stargazers loved riddles more than people." },
                new[] { "EMBER|It still works. They would be unbearable about it." }),
            Climb("THE OLD OBSERVATORY",
                new[] { "EMBER|From the top, the whole city will see our light." },
                new[] { "HERO|There. My old street.", "EMBER|Someone has put a candle in a window." }),
            Escape("THE FALLING CITY",
                new[] { "EMBER|He is burning the street behind us! Go!", "HERO|He is burning his own city to stop us!" },
                new[] { "EMBER|He is frightened now.", "HERO|He should be." }),
        },
        new[]
        {
            Seek("BEFORE THE KINGDOM",
                new[]
                {
                    "Before the kingdom, a god of ash fell burning out of the sky.",
                    "Seven keepers drew it down into the dark, and sang until it slept.",
                    "They lit a fire above it, so that no one would ever dig.",
                    "But a fire that keeps watch for long enough begins to wake. It learned to wonder. It learned to care.",
                    "That is the voice beside you now. Not the god. Never the god. The lock that learned to love.",
                },
                new[] { "EMBER|These are the oldest memories of all. I am afraid of them.", "HERO|Then we will face them together." },
                new[] { "EMBER|I am not him. I was never him.", "HERO|I knew that before any memory told me." }),
            Runes("THE KEEPERS' SONG", "We laid down the sword, and we took up the flame.  We emptied the cup, and we wore no crown again.", new[] { 1, 0, 3, 2 },
                new[] { "EMBER|The keepers left a song on these stones. The order matters." },
                new[] { "EMBER|I know this song. I have always known it." }),
            Climb("THE SINGERS' TOWER",
                new[] { "HERO|One last climb?", "EMBER|One last climb. Let him see us coming." },
                new[] { "EMBER|The keepers' beacon is burning again.", "HERO|Then they did not sing for nothing." }),
            Escape("THE WAKING GOD",
                new[] { "AURELION|Run, little key. Run to my door.", "EMBER|Do not listen! Just run!" },
                new[] { "HERO|He wants us here.", "EMBER|Then he has made a mistake." }),
        },
    };

    // The quest that has to be done before battle `wave`, or null when the road is clear.
    public static Quest Get(int map, int wave, int step)
    {
        foreach (var q in All[UnityEngine.Mathf.Clamp(map, 0, All.Length - 1)])
            if (q.wave == wave && step-- == 0) return q;
        return null;
    }
}
