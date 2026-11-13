using UnityEngine;

namespace SeatSeven
{
    /// <summary>Starts the game in whatever scene is open, so pressing Play is all it takes.</summary>
    static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Object.FindAnyObjectByType<SeatGame>() == null)
                new GameObject("Seat No.7").AddComponent<SeatGame>();
        }
    }
}
