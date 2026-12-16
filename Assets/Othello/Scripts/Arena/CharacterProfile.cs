// CharacterProfile.cs - the appearance + personality of every character.
// IMPORTANT: a profile only changes how a character LOOKS and SPEAKS. The AI strategy is chosen
// by Heuristic id alone, so appearance can never change playing strength or experiment results.
using System.Collections.Generic;
using UnityEngine;

namespace OthelloArena
{
    public enum Gender { Male, Female }
    public enum HairStyle { ShortNeat, ShortSwept, LongStraight, LongWavy }
    public enum Outfit { RoyalCoat, Dress, GuardianCape, Gown, Casual }

    [System.Serializable]
    public class OutfitColors
    {
        public string name;
        public Color main, second, accent, trim;
        public OutfitColors(string n, Color m, Color s, Color a, Color t) { name = n; main = m; second = s; accent = a; trim = t; }
    }

    public class CharacterProfile
    {
        public string id;                 // "H1".."H4", "HumanM", "HumanF"
        public string heuristic;          // AI strategy id (null for the human)
        public string title;              // "The Collector"
        public string strategy;           // "Piece Count AI"
        public string tagline;
        public string bio;
        public Gender gender;
        public HairStyle hair;
        public Outfit outfit;
        public Color hairColor, skin, eyes;
        public List<OutfitColors> outfits = new List<OutfitColors>();
        public int outfitIndex;
        public string accessory;          // "emerald", "ribbon", "cape", "rose"
        public string[] thinkLines, happyLines, surprisedLines, victoryLines, defeatLines, greetLines;
        public bool isPlaceholderModel = true;   // true until a real model (e.g. VRoid) is imported

        public OutfitColors Colors => outfits[Mathf.Clamp(outfitIndex, 0, outfits.Count - 1)];
        public string DisplayName => heuristic != null ? heuristic + " – " + title : title;

        public string Line(string[] pool, System.Random rng) => pool == null || pool.Length == 0 ? "" : pool[rng.Next(pool.Length)];

        public CharacterProfile Clone() => (CharacterProfile)MemberwiseClone();
    }

    /// <summary>The fixed roster: H1 male, H2 female, H3 male, H4 female, plus the two human avatars.</summary>
    public static class Roster
    {
        static List<CharacterProfile> ai, humans;
        static readonly Color SkinLight = Palette.Hex(0xF6DCC8), SkinWarm = Palette.Hex(0xEBC3A4);

        public static List<CharacterProfile> AI => ai ??= BuildAI();
        public static List<CharacterProfile> Humans => humans ??= BuildHumans();

        public static CharacterProfile ForHeuristic(string h)
        {
            foreach (var p in AI) if (p.heuristic == h) return p;
            return AI[3];
        }

        public static CharacterProfile Human(Gender g) => g == Gender.Male ? Humans[0] : Humans[1];

        static List<CharacterProfile> BuildAI() => new List<CharacterProfile>
        {
            new CharacterProfile
            {
                id = "H1", heuristic = "H1", title = "The Collector", strategy = "Piece Count AI",
                tagline = "Focus on material advantage.",
                bio = "A confident young noble who counts every disc. He grabs as many pieces as he can, right now.",
                gender = Gender.Male, hair = HairStyle.ShortNeat, outfit = Outfit.RoyalCoat, accessory = "emerald",
                hairColor = Palette.Hex(0x15131A), skin = SkinLight, eyes = Palette.Hex(0x2E8F5E),
                outfits = { new OutfitColors("Black & Gold", Palette.Hex(0x121214), Palette.Hex(0x1E1E22), Palette.EmeraldBright, Palette.Gold) },
                thinkLines = new[] { "Counting... every disc matters.", "Which move gives me the most?", "More discs, more glory." },
                happyLines = new[] { "Look at that haul!", "Mine, mine, all mine.", "A fine collection." },
                surprisedLines = new[] { "Hey, those were mine!", "You took my corner?!", "Hmm, clever." },
                victoryLines = new[] { "The board is my treasury!", "Counted and conquered." },
                defeatLines = new[] { "I counted wrong...", "Well played. I'll collect revenge." },
                greetLines = new[] { "Ready to lose some discs?", "Let's count who wins." },
            },
            new CharacterProfile
            {
                id = "H2", heuristic = "H2", title = "The Navigator", strategy = "Mobility AI",
                tagline = "Control available moves.",
                bio = "A calm, friendly analyst. She keeps her options open and quietly takes away yours.",
                gender = Gender.Female, hair = HairStyle.LongStraight, outfit = Outfit.Dress, accessory = "ribbon",
                hairColor = Palette.Hex(0x1A2C6B), skin = SkinLight, eyes = Palette.Hex(0x3A6FD8),
                outfits = { new OutfitColors("Blue & White", Palette.Hex(0xF1F3FA), Palette.Hex(0x2F5BC0), Palette.Hex(0x4C86F0), Palette.Hex(0xD8E4FF)) },
                thinkLines = new[] { "Where can you move next?", "Keeping my options open...", "Let me chart the course." },
                happyLines = new[] { "Smooth sailing!", "You're running out of moves.", "Just as planned." },
                surprisedLines = new[] { "Oh! I didn't see that route.", "A new current...", "Interesting move!" },
                victoryLines = new[] { "Navigation complete!", "Thank you for a lovely game." },
                defeatLines = new[] { "You found a better path.", "Lost my way this time." },
                greetLines = new[] { "Shall we set sail?", "Let's have a thoughtful game." },
            },
            new CharacterProfile
            {
                id = "H3", heuristic = "H3", title = "The Guardian", strategy = "Corner & Safety AI",
                tagline = "Protect corners and edges.",
                bio = "A loyal palace guardian. He defends the corners, avoids risky squares and never panics.",
                gender = Gender.Male, hair = HairStyle.ShortSwept, outfit = Outfit.GuardianCape, accessory = "cape",
                hairColor = Palette.Hex(0x5A3622), skin = SkinWarm, eyes = Palette.Hex(0x7A4E2A),
                outfits = { new OutfitColors("Emerald & Ivory", Palette.Hex(0xEDE4CC), Palette.Emerald, Palette.EmeraldBright, Palette.Gold) },
                thinkLines = new[] { "Guarding the corners...", "Safety first.", "No weak squares for you." },
                happyLines = new[] { "The corner is secured!", "A fortress stands.", "Steady and safe." },
                surprisedLines = new[] { "My defences!", "A breach in the wall?", "Bold move!" },
                victoryLines = new[] { "The arena is protected!", "Defence wins championships." },
                defeatLines = new[] { "My walls have fallen...", "You broke through. Respect." },
                greetLines = new[] { "I will guard every corner.", "Let us begin, with honour." },
            },
            new CharacterProfile
            {
                id = "H4", heuristic = "H4", title = "The Grandmaster", strategy = "Adaptive Hybrid AI",
                tagline = "Combine strategies wisely.",
                bio = "The arena's champion. She changes her plan with the phase of the game: mobility early, corners and stable discs later.",
                gender = Gender.Female, hair = HairStyle.LongWavy, outfit = Outfit.Gown, accessory = "rose",
                hairColor = Palette.Hex(0x5B2018), skin = SkinLight, eyes = Palette.Hex(0xB8283C),
                outfits = { new OutfitColors("Red & Black", Palette.Hex(0x8E1428), Palette.Hex(0x141015), Palette.Hex(0xD23A4E), Palette.Gold) },
                thinkLines = new[] { "Every phase needs a new plan.", "Mobility, corners, stability...", "Let me read the whole board." },
                happyLines = new[] { "Exactly as I foresaw.", "Checkmate is a chess word, but... close.", "Elegant." },
                surprisedLines = new[] { "Oh? You surprise me.", "A worthy move!", "Now this is interesting." },
                victoryLines = new[] { "The Grandmaster prevails.", "A beautiful game. Thank you." },
                defeatLines = new[] { "Magnificent. You have earned it.", "I shall study this game." },
                greetLines = new[] { "Welcome to my arena.", "Show me your strategy." },
            },
        };

        static List<CharacterProfile> BuildHumans() => new List<CharacterProfile>
        {
            new CharacterProfile
            {
                id = "HumanM", title = "Challenger", strategy = "Human player", tagline = "A brave challenger of the arena.",
                bio = "A sharp young strategist who came to the Emerald Arena to beat its four AI masters.",
                gender = Gender.Male, hair = HairStyle.ShortSwept, outfit = Outfit.Casual, accessory = "none",
                hairColor = Palette.Hex(0x221A14), skin = SkinWarm, eyes = Palette.Hex(0x3D2A1E),
                outfits =
                {
                    new OutfitColors("Navy Scholar", Palette.Navy, Palette.Hex(0xEDE6D6), Palette.Gold, Palette.Gold),
                    new OutfitColors("Emerald Knight", Palette.Emerald, Palette.Ivory, Palette.EmeraldBright, Palette.Gold),
                    new OutfitColors("Crimson Duelist", Palette.Red, Palette.Black, Palette.RedBright, Palette.Gold),
                },
                thinkLines = new[] { "Hmm..." }, happyLines = new[] { "Yes!", "Got it!" }, surprisedLines = new[] { "Whoa!" },
                victoryLines = new[] { "Victory!" }, defeatLines = new[] { "Next time..." }, greetLines = new[] { "Let's play!" },
            },
            new CharacterProfile
            {
                id = "HumanF", title = "Challenger", strategy = "Human player", tagline = "A brave challenger of the arena.",
                bio = "A bright, determined strategist who came to the Emerald Arena to beat its four AI masters.",
                gender = Gender.Female, hair = HairStyle.LongStraight, outfit = Outfit.Dress, accessory = "ribbon",
                hairColor = Palette.Hex(0x2A1A12), skin = SkinLight, eyes = Palette.Hex(0x4A2F20),
                outfits =
                {
                    new OutfitColors("Ivory Scholar", Palette.Ivory, Palette.Navy, Palette.Gold, Palette.Gold),
                    new OutfitColors("Emerald Princess", Palette.EmeraldBright, Palette.Ivory, Palette.Gold, Palette.Gold),
                    new OutfitColors("Night Rose", Palette.Hex(0x1A1420), Palette.Red, Palette.RedBright, Palette.Gold),
                },
                thinkLines = new[] { "Hmm..." }, happyLines = new[] { "Yes!", "Got it!" }, surprisedLines = new[] { "Oh no!" },
                victoryLines = new[] { "Victory!" }, defeatLines = new[] { "Next time..." }, greetLines = new[] { "Let's play!" },
            },
        };
    }
}
