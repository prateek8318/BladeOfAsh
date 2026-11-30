// The original story of Blade of Ash: prologue, one chapter per realm, and the ending.
// Every page is read aloud by the narrator (see Voice / Editor/VoiceForge).

public class StoryPage
{
    public string header, body;
    public bool showMap;
    public StoryPage(string header, string body, bool showMap = false) { this.header = header; this.body = body; this.showMap = showMap; }
}

public static class Story
{
    public const string WorldName = "ASHENREACH";

    // Narrated over the opening flight, one line per shot, before the title appears.
    public static readonly string[] Opening =
    {
        "For a thousand years, one Flame held back the dark.",
        "In a single night, it was broken.",
        "Now the dead walk in the ash, and tyrants burn what is left of the light.",
        "But ash remembers fire. And one blade still remembers its oath.",
    };

    // Per-hero "why I fight" lines, used in the prologue and the ending.
    static readonly string[] Oath =
    {
        "Kael was the last sworn blade of Emberhold. He watched his king burn on the throne he was sworn to guard,\nand he walked out of the fire carrying only his sword and a promise he has never said aloud.",
        "Ysra was a storm-warden, exiled for listening to the sky. When the Flame died, the sky fell silent.\nSo Ysra stole the last of its voice, and swore to give it back.",
        "Gorrun was a forge-giant of the deep mountain. When the Flame died, his forges went cold and his people with them.\nHe tore the burning heart out of the mountain and carried it into the world.",
    };

    static readonly string[] Epilogue =
    {
        "Kael laid his sword across the steps of the empty throne. \"Your kingdom stands, my king,\" he said.\nThen, for the first time since the burning, he slept without dreaming of fire.",
        "The sky spoke again. Thunder, rain, and wind over green fields. Ysra gave it back its voice,\nand the storm-wardens who had banished her came down from the mountains to kneel. She did not ask them to.",
        "Gorrun set the mountain's heart beside the Flame, and the forges of Emberhold roared to life.\nThe first thing he forged was a bell, so the whole realm would know: the long night was over.",
    };

    public static StoryPage[] Prologue(int hero) => new[]
    {
        new StoryPage("BEFORE THE ASH",
            "For a thousand years the Undying Flame burned at the heart of Emberhold,\nand the kingdom of " + WorldName + " was warm, green and free.\n\nNo one remembered who had lit it. No one thought to ask."),
        new StoryPage("THE THREE TYRANTS",
            "Then, one night, the gates of Emberhold were opened from the inside.\nThree tyrants walked in out of the dark. They broke the Flame into three Embers,\nand each carried one away to feed a cursed realm of their own.\n\nThe sky turned grey. The fields became ash. The dead stopped sleeping."),
        new StoryPage("A CHAMPION RISES", Oath[hero]),
        new StoryPage("THE OATH",
            "Three realms. Three tyrants. Three Embers.\nTake them back. Carry them home. Rekindle the Undying Flame.\n\nAnd in the dark, something that has waited a very long time... begins to listen.", true),
    };

    public static StoryPage ChapterIntro(int map)
    {
        switch (map)
        {
            case 1:
                return new StoryPage("CHAPTER II  ·  FROSTVEIL HOLLOW",
                    "North of the colosseum lies a grove that never thaws. Skaldra, the Rime Matriarch,\nfreezes the dead and raises them as her children, and calls it mercy.\n\nThe second Ember sleeps beneath her crown of ice.", true);
            case 2:
                return new StoryPage("CHAPTER III  ·  STORMSPIRE SUMMIT",
                    "At the edge of the world a mountain pierces the clouds. Ozrek, the Thunder Tyrant,\nclimbed it and tore a hole in the sky. The last Ember lights his endless storm.\n\nThere is nothing left between you and the third Ember but him.", true);
            case 3:
                return new StoryPage("CHAPTER IV  ·  EMBERHOLD",
                    "Three Embers, humming the same note, pull you home across the ash.\nBut Emberhold is not empty. Its streets are patrolled. Its censers still breathe.\nAnd on the regent's balcony, a man who should be long dead is smiling.\n\nMorvain, the king's own regent, has been waiting for you to bring the Embers back to him.", true);
            case 4:
                return new StoryPage("CHAPTER V  ·  THE UNDYING THRONE",
                    "Morvain's last words follow you down into the dark beneath the city:\nthe Flame was never a gift. It was a lock. And the Embers you carried home are the key.\n\nBelow Emberhold, on a throne older than the kingdom, something wakes and stretches.\nThe voice that has guided you since the colosseum has gone very quiet.", true);
            default:
                return new StoryPage("CHAPTER I  ·  CINDER COLOSSEUM",
                    "Emberhold's grand colosseum once held tournaments for the people. Vorthak, the Hollow King,\nturned it into a feeding pit, and sits in its ashes with the first Ember burning in his chest.\n\nEnter the arena. Survive. Take back what he stole.", true);
        }
    }

    public static StoryPage ChapterOutro(int map)
    {
        switch (map)
        {
            case 1:
                return new StoryPage("THE SECOND EMBER",
                    "Skaldra's crown shatters, and the grove begins, very slowly, to drip.\nThe second Ember is cold to the touch, until you hold it close. Then it remembers.\n\nAbove the northern peaks, lightning has not stopped for a hundred years.", true);
            case 2:
                return new StoryPage("THE THIRD EMBER",
                    "Ozrek falls, and the storm falls silent with him. In the sudden quiet you hear it:\nthree Embers, humming the same note.\n\nThey want to go home. And something at home wants them very badly.", true);
            case 3:
                return new StoryPage("THE REGENT'S CONFESSION",
                    "Morvain lies broken at the foot of the throne he stole. He laughs, and it costs him blood.\n\n\"I opened the gates,\" he whispers. \"I let them break it. Because something lives inside the Flame,\nchampion. Something that feeds. Three tyrants were a price worth paying to keep it starving.\"\n\nHe dies looking at the Embers in your hands. They are warm. They are pulling downward.", true);
            case 4:
                return new StoryPage("THE FLAME, UNCHAINED",
                    "Aurelion, the Ashen God, falls apart into sparks, and the sparks fall into the altar.\nFor one terrible moment, nothing.\n\nThen the Flame catches again. Smaller. Gentler. Free.\nThe voice that guided you speaks one last time: \"Thank you. I am only fire now. That is enough.\"", true);
            default:
                return new StoryPage("THE FIRST EMBER",
                    "The Hollow King crumbles into the ash he made. From his chest you pull the first Ember,\nsmall and fierce as a heartbeat. It speaks to you. It has a voice.\n\nIts warmth pulls you north, toward a grove where the dead forget how to sleep.", true);
        }
    }

    public static StoryPage[] Ending(int hero) => new[]
    {
        new StoryPage("DAWN",
            "Above Emberhold, the grey sky cracks open, and real sunlight falls for the first time in a hundred years.\nAsh becomes soil. Soil becomes green. The dead finally sleep.", true),
        new StoryPage("A FLAME WITHOUT A GOD",
            "The Undying Flame burns again at the heart of the kingdom. No god sleeps inside it now.\nIt asks for nothing. It only keeps the people warm.\n\nThe oath upon the stone still stands: to guard it, and never to use it."),
        new StoryPage("EPILOGUE", Epilogue[hero]),
        new StoryPage("BLADE OF ASH",
            "They will sing about you in every hall of Emberhold:\nthe one who walked through fire, frost and storm, who came home to a traitor,\nand who looked a god in the eye and did not kneel.\n\nTHE END"),
    };

    // How the road ended, shaped by what was said at the campfires.
    public enum Bond { Together, Friends, Alone }
    public static StoryPage BondPage(int hero, Bond b)
    {
        string partner = hero == Campfire.Ysra ? "Kael" : "Ysra";
        switch (b)
        {
            case Bond.Together:
                return new StoryPage("TWO LANTERNS",
                    partner + " was waiting at the gate, with two lanterns and no speech prepared.\nThey walked home slowly, hand in hand, with the whole of the evening ahead of them.\n\nFor once, nobody needed saving.");
            case Bond.Friends:
                return new StoryPage("THREE CHAMPIONS",
                    "Every year, on the first night of spring, three old friends light a fire on the hill above the city.\nThe soup is still terrible.\n\nNone of them has ever missed a year.");
            default:
                return new StoryPage("THE OPEN ROAD",
                    "By morning the champion's place beside the fire was empty, and the ashes were still warm.\nSome people are made for roads.\n\nBut the others left a light in the window, just in case.");
        }
    }

    public static readonly string[] Credits =
    {
        "BLADE OF ASH",
        "",
        "AN ASHBORN STUDIO GAME",
        "",
        "— HEROES —",
        "Kael the Ashborn",
        "Ysra Stormveil",
        "Gorrun Cinderwall",
        "",
        "— TYRANTS —",
        "Vorthak, the Hollow King",
        "Skaldra, the Rime Matriarch",
        "Ozrek, the Thunder Tyrant",
        "Morvain, the Ash Regent",
        "Aurelion, the Ashen God",
        "",
        "— REALMS OF ASHENREACH —",
        "Cinder Colosseum",
        "Frostveil Hollow",
        "Stormspire Summit",
        "Emberhold, the Burnt Capital",
        "The Undying Throne",
        "",
        "— MUSIC —",
        "\"Ashen Lament\"  ·  \"Ember March\"",
        "\"Tyrant's Crown\"  ·  \"Dawn Over Emberhold\"",
        "composed and synthesised in code",
        "",
        "— VOICES —",
        "performed by synthesised voices, directed in code",
        "",
        "Built entirely from code in Unity",
        "",
        "",
        "THANK YOU FOR PLAYING",
    };
}
