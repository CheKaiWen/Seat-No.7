using UnityEngine;

namespace SeatSeven
{
    /// <summary>Best stars per station, kept in PlayerPrefs. Stars are bits: safe, wishes, par.</summary>
    public static class Progress
    {
        public const int StarSafe = 1, StarWish = 2, StarPar = 4;

        static string Key(string level) => "s7.stars." + level;

        public static int Stars(string level) => PlayerPrefs.GetInt(Key(level), 0);

        public static int StarCount(string level) => Count(Stars(level));

        public static int Count(int stars) => (stars & 1) + ((stars >> 1) & 1) + ((stars >> 2) & 1);

        public static bool Cleared(string level) => (Stars(level) & StarSafe) != 0;

        public static void Record(string level, int stars)
        {
            int merged = Stars(level) | stars;
            if (merged == Stars(level)) return;
            PlayerPrefs.SetInt(Key(level), merged);
            PlayerPrefs.Save();
        }

        const string UnlockKey = "s7.unlock_all";

        /// <summary>For testers and judges: every station open regardless of progress.</summary>
        public static bool UnlockAll
        {
            get => PlayerPrefs.GetInt(UnlockKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(UnlockKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool Unlocked(int index) => UnlockAll || index == 0 || Cleared(Levels.All[index - 1].Id);

        /// <summary>The first station not yet cleared, or the last one.</summary>
        public static int NextToPlay()
        {
            for (int i = 0; i < Levels.All.Length; i++)
                if (!Cleared(Levels.All[i].Id)) return i;
            return Levels.All.Length - 1;
        }

        public static bool AnyCleared => Cleared(Levels.All[0].Id);
    }
}
