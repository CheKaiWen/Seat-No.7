using System;

namespace SeatSeven
{
    /// <summary>Where everyone sits and which seat holds the 7 plate. Immutable: a move makes a new one.</summary>
    public sealed class Layout : IEquatable<Layout>
    {
        readonly int[] seatOf;
        public readonly int Seven;

        public Layout(int[] seatOf, int seven)
        {
            this.seatOf = (int[])seatOf.Clone();
            Seven = seven;
        }

        public int PassengerCount => seatOf.Length;

        public int SeatOf(int passenger) => seatOf[passenger];

        /// <summary>The passenger in a seat, or -1 if it is empty.</summary>
        public int At(int seat)
        {
            for (int i = 0; i < seatOf.Length; i++)
                if (seatOf[i] == seat) return i;
            return -1;
        }

        /// <summary>Moves a passenger to a seat, swapping with whoever sits there.</summary>
        public Layout Move(int passenger, int seat)
        {
            var next = (int[])seatOf.Clone();
            int other = At(seat);
            if (other >= 0) next[other] = seatOf[passenger];
            next[passenger] = seat;
            return new Layout(next, Seven);
        }

        public Layout MoveSeven(int seat) => new Layout(seatOf, seat);

        /// <summary>A number that is unique to this layout, for the solver.</summary>
        public int Key
        {
            get
            {
                int key = Seven;
                foreach (int seat in seatOf) key = key * Seats.Count + seat;
                return key;
            }
        }

        public bool Equals(Layout other) => other != null && other.Key == Key;
        public override bool Equals(object obj) => Equals(obj as Layout);
        public override int GetHashCode() => Key;
    }
}
