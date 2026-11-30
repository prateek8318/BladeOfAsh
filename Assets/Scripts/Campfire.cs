using System.Collections.Generic;

// Campfire scenes between chapters. The champions walk separate roads and meet at the fire.
// Every champion is an adult and a veteran. Romance is optional, mutual, and never explicit.
// A choice's label is also what the hero says. "HERO" lines are voiced once per hero.
public class CampChoice
{
    public string say;
    public string[] reply;
    public int bond;      // trust gained with whoever the beat is about
    public int heart;     // romance gained
    public bool confess;  // begins the relationship
    public int needHeart; // only offered once romance has grown this much
}

public class CampBeat
{
    public int with;      // hero index the conversation is with
    public string[] lines;
    public CampChoice[] choices;
}

public static class Campfire
{
    public const int Kael = 0, Ysra = 1, Gorrun = 2;
    public static readonly string[] Name = { "KAEL", "YSRA", "GORRUN" };

    // Ysra is the possible partner unless you play as her, in which case it is Kael.
    public static int Partner(int hero) => hero == Ysra ? Kael : Ysra;
    public static int Friend(int hero) => hero == Gorrun ? Kael : Gorrun;

    static CampChoice C(string say, int bond, int heart, params string[] reply) => new CampChoice { say = say, bond = bond, heart = heart, reply = reply };
    static CampBeat B(int with, string[] lines, params CampChoice[] choices) => new CampBeat { with = with, lines = lines, choices = choices };

    static CampChoice Confess(string say, params string[] reply)
        => new CampChoice { say = say, bond = 2, heart = 1, confess = true, needHeart = 2, reply = reply };

    // The conversations after chapter `chapter` (0-based): first the friend, then the possible partner.
    public static List<CampBeat> Scene(int chapter, int hero) => new List<CampBeat>
    {
        (Friend(hero) == Gorrun ? FriendGorrun : FriendKael)[chapter],
        (Partner(hero) == Ysra ? PartnerYsra : PartnerKael)[chapter],
    };

    // Every beat in the game, so all of it can be voiced.
    public static IEnumerable<CampBeat> AllBeats()
    {
        foreach (var set in new[] { FriendGorrun, FriendKael, PartnerYsra, PartnerKael })
            foreach (var b in set) yield return b;
    }

    static readonly CampBeat[] FriendGorrun =
    {
        B(Gorrun, new[] { "EMBER|Footsteps. Two of them. They carry fire, not swords.", "GORRUN|Put the blade down, friend. I brought soup. It is mostly soup." },
            C("Mostly? What else is in it?", 2, 0, "GORRUN|Courage! And one boot. Do not ask about the boot."),
            C("Sit. There is room at my fire.", 2, 0, "GORRUN|Ha! You hear that? Room. Nobody ever has room for me."),
            C("I did not ask for company.", 0, 0, "GORRUN|Nobody asks. That is why I always bring soup.")),
        B(Gorrun, new[] { "GORRUN|My people shaped bells, you know. Not weapons. Bells.", "GORRUN|When the forges died, the last one was still warm. I could not finish it." },
            C("You will finish it. I will help you lift it.", 2, 0, "GORRUN|You? Lift a bell? Ha! Then I will hold you to that."),
            C("What would it have sounded like?", 2, 0, "GORRUN|Like coming home. You will know it when you hear it."),
            C("A bell never won a war.", 0, 0, "GORRUN|No. But it tells people when one is over.")),
        B(Gorrun, new[] { "GORRUN|Three tyrants down. So why does my heart feel heavy?", "GORRUN|I keep thinking of them as they were. A gardener. A shepherd." },
            C("Pity is not weakness, Gorrun.", 2, 0, "GORRUN|Good. Because I have a mountain of it."),
            C("We remember who they were. That is enough.", 2, 0, "GORRUN|Aye. Someone should. Let it be us."),
            C("They made their choices.", 0, 0, "GORRUN|So did we. I hope we are kinder judges of our own.")),
        B(Gorrun, new[] { "GORRUN|So. Tomorrow we knock on a god's door.", "GORRUN|If I fall, somebody has to eat all this soup." },
            C("Nobody falls. We go home together.", 2, 0, "GORRUN|Together, then. I will carry you both if I have to."),
            C("You have been a good friend to me.", 2, 0, "GORRUN|Stop that. Steam is getting in my eyes. It is the soup."),
            C("Get some sleep. We need you strong.", 1, 0, "GORRUN|I am always strong. But yes. Sleep is good.")),
    };

    static readonly CampBeat[] FriendKael =
    {
        B(Kael, new[] { "EMBER|Footsteps. Two of them. They carry fire, not swords.", "KAEL|Easy. We saw your fire from the road. It has been a long time since I saw a friendly one." },
            C("Then sit down before it goes cold.", 2, 0, "KAEL|Thank you. I had forgotten how good it is to sit."),
            C("You wear the king's colours.", 2, 0, "KAEL|What is left of them. I was captain of his guard."),
            C("I did not ask for company.", 0, 0, "KAEL|Neither did I. Yet here we both are.")),
        B(Kael, new[] { "KAEL|I still hear the gates that night. The sound of the bolts.", "KAEL|Someone inside opened them, and I was on watch." },
            C("It was not your fault.", 2, 0, "KAEL|I have told myself that. It sounds better coming from you."),
            C("Then we will find out who it was.", 2, 0, "KAEL|Yes. I want to look that person in the eye."),
            C("You should have been watching.", 0, 0, "KAEL|I know. I think about it every night.")),
        B(Kael, new[] { "KAEL|They were people once. The tyrants. I had stopped believing that." },
            C("We remember who they were. That is enough.", 2, 0, "KAEL|Then they will not be only monsters. Good."),
            C("Does it make the fight harder?", 2, 0, "KAEL|Yes. I think it is supposed to."),
            C("They made their choices.", 0, 0, "KAEL|So did I. I try not to forget it.")),
        B(Kael, new[] { "KAEL|My king used to say that courage is fear with its boots on.", "KAEL|My boots are on. They have never felt heavier." },
            C("Nobody falls. We go home together.", 2, 0, "KAEL|That is an order I will gladly follow."),
            C("You have been a good friend to me.", 2, 0, "KAEL|And you to me. I had forgotten I could have one."),
            C("Get some sleep. We need you strong.", 1, 0, "KAEL|I will try. Wake me if the world ends early.")),
    };

    static readonly CampBeat[] PartnerYsra =
    {
        B(Ysra, new[] { "YSRA|So you are the one who broke the Hollow King. I expected someone louder.", "YSRA|I was a storm-warden for twenty years. I know trouble when I see it." },
            C("And what kind of trouble am I?", 1, 1, "YSRA|The interesting kind. Do not let it go to your head."),
            C("What does the sky say to you?", 2, 0, "YSRA|Nothing, now. I miss it the way you would miss a voice in the next room."),
            C("Let us just rest.", 0, 0, "YSRA|Fair. Rest is rarer than gold out here.")),
        B(Ysra, new[] { "YSRA|Look up. One star. The first I have seen since they exiled me.", "YSRA|I used to name them. Nobody was there to tell me I was wrong." },
            C("Name this one. I will remember it.", 1, 1, "YSRA|Then it is called Stay. Do not laugh.", "HERO|I am not laughing."),
            C("Why did they exile you?", 2, 0, "YSRA|I told them the sky was frightened. They preferred not to hear it."),
            C("It is only a star.", 0, 0, "YSRA|Nothing is only a star.")),
        B(Ysra, new[] { "YSRA|The storm is quiet at last. I should be happy.", "YSRA|But I kept looking for your fire on the road. That is new. I do not know what to do with it." },
            C("I was looking for yours too.", 1, 1, "YSRA|Were you? Well. Then we are both terrible at walking straight."),
            C("You always have a place here.", 2, 0, "YSRA|A place. I have not had one of those in a long time."),
            C("We should stay focused.", 0, 0, "YSRA|You are right. Forget I said anything.")),
        B(Ysra, new[] { "YSRA|I cannot sleep. Tomorrow there may be no one left to say things to.", "YSRA|So if there is something you want to say, I am listening." },
            Confess("I love you, Ysra. May I kiss you?",
                "YSRA|Yes. I have wanted you to ask since that ridiculous star.",
                "YSRA|Now you have to come back. Both of us do. I love you too."),
            C("I am glad it is you beside me.", 2, 0, "YSRA|And I am glad it is you. Whatever comes."),
            C("Just fight well tomorrow.", 1, 0, "YSRA|I always do. Good night, champion.")),
    };

    static readonly CampBeat[] PartnerKael =
    {
        B(Kael, new[] { "KAEL|So you broke the Hollow King. I served in that arena once. Thank you.", "KAEL|I have been a soldier most of my life. I have never seen anyone fight like you." },
            C("Were you watching me, captain?", 1, 1, "KAEL|I was. From a respectful distance."),
            C("What did you promise your king?", 2, 0, "KAEL|That the kingdom would outlive him. I am still trying."),
            C("Let us just rest.", 0, 0, "KAEL|Of course. I will take the first watch.")),
        B(Kael, new[] { "KAEL|I used to walk the walls at night, when the city was asleep.", "KAEL|Hundreds of windows, all of them lit. I have never felt less alone." },
            C("You are not alone now.", 1, 1, "KAEL|No. I had noticed. It is a good feeling."),
            C("We will light those windows again.", 2, 0, "KAEL|Every one of them. I will count."),
            C("That city is gone.", 0, 0, "KAEL|Perhaps. I am not ready to agree.")),
        B(Kael, new[] { "KAEL|I have faced three tyrants without shaking. But tonight my hands will not be still.", "KAEL|I think it is because I have something to lose again." },
            C("Give me your hand, then.", 1, 1, "KAEL|There. Look at that. Steady as stone."),
            C("What are you afraid of losing?", 2, 0, "KAEL|This. The fire. The quiet. You, arguing with me."),
            C("We should stay focused.", 0, 0, "KAEL|Yes. Forgive me. Focused.")),
        B(Kael, new[] { "KAEL|There is a promise I have never said aloud. I think it is time.", "KAEL|I swore I would never care for anyone I could not protect. I have broken it." },
            Confess("I love you, Kael. May I kiss you?",
                "KAEL|Yes. Please. I have never been so happy to break a promise.",
                "KAEL|I love you too. Come back with me. That is my only order."),
            C("Then we protect each other.", 2, 0, "KAEL|Each other. Yes. That is a better promise."),
            C("Just fight well tomorrow.", 1, 0, "KAEL|I will. Good night, my friend.")),
    };
}
