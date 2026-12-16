// AvatarSelectionManager.cs - the human player's avatar choice (male / female, outfit, name),
// saved between sessions. The male / female avatar is the ONLY gender choice in the game:
// every AI agent has one fixed character (H1 male, H2 female, H3 male, H4 female).
namespace OthelloArena
{
    public static class AvatarSelectionManager
    {
        public static Gender Gender
        {
            get => GameSettings.AvatarGender;
            set { GameSettings.AvatarGender = value; GameSettings.AvatarOutfit = 0; }
        }

        public static int Outfit
        {
            get => UnityEngine.Mathf.Clamp(GameSettings.AvatarOutfit, 0, Roster.Human(Gender).outfits.Count - 1);
            set => GameSettings.AvatarOutfit = value;
        }

        public static string PlayerName
        {
            get => GameSettings.PlayerName;
            set => GameSettings.PlayerName = string.IsNullOrWhiteSpace(value) ? "Player" : value.Trim();
        }

        /// <summary>A copy of the chosen avatar profile with the chosen outfit applied.</summary>
        public static CharacterProfile Current => Profile(Gender, Outfit);

        public static CharacterProfile Profile(Gender g, int outfit)
        {
            var p = Roster.Human(g).Clone();
            p.outfitIndex = outfit;
            p.id = (g == Gender.Male ? "HumanM" : "HumanF");
            return p;
        }
    }
}
