using System;
using System.Collections.Generic;

namespace SeatSeven
{
    /// <summary>
    /// The compartment: two benches of three seats that face each other. Bench A faces the way the
    /// train goes, bench B faces back. On each bench the seats run window, middle, door.
    ///
    ///   window  [0][1][2]  door      bench A, faces forward
    ///   window  [3][4][5]  door      bench B, faces back
    ///
    /// Neighbours sit side by side on the same bench. Seats 0-3, 1-4 and 2-5 face each other.
    /// </summary>
    public static class Seats
    {
        public const int Count = 6;
        public const int PerBench = 3;

        public static int Bench(int seat) => seat / PerBench;

        /// <summary>0 by the window, 1 in the middle, 2 by the door.</summary>
        public static int Spot(int seat) => seat % PerBench;

        public static bool IsWindow(int seat) => Spot(seat) == 0;
        public static bool IsMiddle(int seat) => Spot(seat) == 1;
        public static bool IsDoor(int seat) => Spot(seat) == 2;
        public static bool FacesForward(int seat) => Bench(seat) == 0;

        public static bool AreNeighbours(int a, int b) =>
            a != b && Bench(a) == Bench(b) && Math.Abs(Spot(a) - Spot(b)) == 1;

        public static int Across(int seat) => (seat + PerBench) % Count;

        /// <summary>
        /// The number a seat shows. Seats are numbered 1 to 6; the 7 plate covers the number of
        /// whichever seat it stands on, so that seat becomes seat 7 and its own number is gone.
        /// </summary>
        public static int Label(int seat, int seven) => seat == seven ? 7 : seat + 1;

        public static bool FaceToFace(int a, int b) => Across(a) == b;

        public static IEnumerable<int> Neighbours(int seat)
        {
            if (Spot(seat) > 0) yield return seat - 1;
            if (Spot(seat) < PerBench - 1) yield return seat + 1;
        }
    }
}
