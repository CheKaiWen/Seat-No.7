using System.Collections.Generic;
using System.Linq;

namespace SeatSeven
{
    /// <summary>The four kinds of passenger. Each one reacts to a different part of the trip.</summary>
    public enum Kind
    {
        /// <summary>No special needs.</summary>
        Adult,
        /// <summary>Catches a cold in a draughty seat. Short enough that the swinging lamp misses.</summary>
        Kid,
        /// <summary>Afraid of the dark: in a dark seat during a tunnel, needs someone right beside them.</summary>
        Timid,
        /// <summary>Catches falling luggage, but is tall enough for the swinging lamp to hit.</summary>
        Tall,
        /// <summary>On a sharp curve, gets sick unless facing the way the train goes (bench A).</summary>
        Carsick,
    }

    /// <summary>What happens at one point on the route.</summary>
    public enum Hazard
    {
        /// <summary>The lights go out. Seats with a broken reading lamp go dark.</summary>
        Tunnel,
        /// <summary>Cold air pours through a draughty window.</summary>
        Wind,
        /// <summary>Emergency brake. Loose luggage falls from the rack.</summary>
        Brake,
        /// <summary>A sharp curve. The low lamp swings at head height for a tall passenger, and carsick passengers facing backward get sick.</summary>
        Curve,
        /// <summary>The conductor checks tickets: a ticket holder must sit in the seat showing their number.</summary>
        Ticket,
    }

    public enum WishType { None, Window, Door, Forward, Backward, NextTo, Across, Seven }

    public sealed class PassengerDef
    {
        public string Id;
        public Kind Kind;
        public int Seat;
        /// <summary>Passengers with the same pair number travel together and must sit side by side.</summary>
        public int Pair = -1;
        public WishType Wish;
        /// <summary>For NextTo and Across: which passenger they want to be with.</summary>
        public int WishOther = -1;
        /// <summary>Index into the colour palette for this passenger's look.</summary>
        public int Look;
        /// <summary>The seat number on this passenger's ticket (1 to 7), or 0 for none.</summary>
        public int Ticket;
        /// <summary>Passengers with the same rival number refuse to sit side by side or face to face.</summary>
        public int Rival = -1;

        public PassengerDef(string id, Kind kind, int seat, int look)
        {
            Id = id;
            Kind = kind;
            Seat = seat;
            Look = look;
        }

        public PassengerDef With(int pair) { Pair = pair; return this; }

        public PassengerDef Holds(int ticket) { Ticket = ticket; return this; }

        public PassengerDef Against(int rival) { Rival = rival; return this; }

        public PassengerDef Wants(WishType wish, int other = -1)
        {
            Wish = wish;
            WishOther = other;
            return this;
        }
    }

    public sealed class Stop
    {
        public readonly Hazard Hazard;
        public readonly int[] Seats;

        public Stop(Hazard hazard, params int[] seats)
        {
            Hazard = hazard;
            Seats = seats;
        }
    }

    public sealed class LevelDef
    {
        public string Id;
        public Stop[] Route;
        public PassengerDef[] Passengers;
        /// <summary>The seat that holds the 7 plate at the start.</summary>
        public int Seven;
        /// <summary>Seats nobody can use.</summary>
        public int[] Blocked = new int[0];

        public bool IsBlocked(int seat) => Blocked.Contains(seat);

        public bool Has(Hazard hazard) => Route.Any(s => s.Hazard == hazard);

        /// <summary>How many times the route hits this seat with this hazard.</summary>
        public int Count(Hazard hazard, int seat) => Route.Count(s => s.Hazard == hazard && s.Seats.Contains(seat));

        public bool HasPairs => Passengers.Any(p => p.Pair >= 0);

        public bool HasRivals => Passengers.Any(p => p.Rival >= 0);

        public bool HasTickets => Passengers.Any(p => p.Ticket > 0);

        public bool Has(Kind kind) => Passengers.Any(p => p.Kind == kind);

        public IEnumerable<int> RivalsOf(int passenger)
        {
            int rival = Passengers[passenger].Rival;
            if (rival < 0) yield break;
            for (int i = 0; i < Passengers.Length; i++)
                if (i != passenger && Passengers[i].Rival == rival) yield return i;
        }

        public bool HasWishes => Passengers.Any(p => p.Wish != WishType.None);

        public Layout StartLayout()
        {
            var seats = new int[Passengers.Length];
            for (int i = 0; i < seats.Length; i++) seats[i] = Passengers[i].Seat;
            return new Layout(seats, Seven);
        }

        public IEnumerable<int> Partners(int passenger)
        {
            int pair = Passengers[passenger].Pair;
            if (pair < 0) yield break;
            for (int i = 0; i < Passengers.Length; i++)
                if (i != passenger && Passengers[i].Pair == pair) yield return i;
        }
    }
}
