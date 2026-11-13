using System.Collections.Generic;
using System.Linq;

namespace SeatSeven
{
    public enum Outcome
    {
        // Before the train leaves.
        Together,
        Apart,
        // Tunnel.
        Comforted,
        Scared,
        // Wind.
        Chilled,
        Shrugs,
        // Brake.
        Bonked,
        Caught,
        LuckyLuggage,
        LuggageEmpty,
        // Curve.
        LampHit,
        LampMiss,
        LuckyLamp,
        LampEmpty,
        // Before the train leaves: rivals.
        Quarrel,
        // Curve: carsick passengers.
        Sick,
        Steady,
        // Ticket check.
        TicketOk,
        WrongSeat,
    }

    /// <summary>One thing that happens to one seat during the trip.</summary>
    public struct Beat
    {
        /// <summary>Index into the route, or -1 for the check before the train leaves.</summary>
        public int Stop;
        public int Seat;
        /// <summary>Who it happens to, or -1 for an empty seat.</summary>
        public int Passenger;
        /// <summary>For Together and Apart: the travel companion.</summary>
        public int Other;
        public Outcome Outcome;

        public bool Fails => Outcome == Outcome.Apart || Outcome == Outcome.Scared || Outcome == Outcome.Chilled ||
                             Outcome == Outcome.Bonked || Outcome == Outcome.LampHit || Outcome == Outcome.Quarrel ||
                             Outcome == Outcome.Sick || Outcome == Outcome.WrongSeat;

        public bool IsLucky => Outcome == Outcome.LuckyLuggage || Outcome == Outcome.LuckyLamp;
    }

    public sealed class Report
    {
        public readonly List<Beat> Beats = new List<Beat>();
        public bool[] WishMet;

        public bool Safe => Beats.All(b => !b.Fails);

        public bool AllWishes => WishMet.All(met => met);

        public int WishCount => WishMet.Length;

        public IEnumerable<Beat> Failures => Beats.Where(b => b.Fails);
    }

    /// <summary>
    /// Plays a layout through the route and reports what happens. The 7 seat saves its passenger
    /// from one accident: luggage or the lamp. It does nothing for cold, fear or loneliness, and it
    /// only steps in when its passenger would really get hurt.
    /// </summary>
    public static class Journey
    {
        public static Report Run(LevelDef level, Layout layout)
        {
            var report = new Report();
            bool luck = true;

            CheckPairs(level, layout, report);
            CheckRivals(level, layout, report);

            for (int stop = 0; stop < level.Route.Length; stop++)
            {
                var hazard = level.Route[stop].Hazard;
                if (hazard == Hazard.Ticket)
                {
                    CheckTickets(level, layout, report, stop);
                    continue;
                }

                foreach (int seat in level.Route[stop].Seats.OrderBy(s => s))
                {
                    int who = layout.At(seat);
                    var kind = who >= 0 ? level.Passengers[who].Kind : Kind.Adult;
                    Outcome? outcome = null;

                    switch (hazard)
                    {
                        case Hazard.Tunnel:
                            if (who >= 0 && kind == Kind.Timid)
                                outcome = Seats.Neighbours(seat).Any(n => layout.At(n) >= 0) ? Outcome.Comforted : Outcome.Scared;
                            break;

                        case Hazard.Wind:
                            if (who >= 0) outcome = kind == Kind.Kid ? Outcome.Chilled : Outcome.Shrugs;
                            break;

                        case Hazard.Brake:
                            if (who < 0) outcome = Outcome.LuggageEmpty;
                            else if (kind == Kind.Tall) outcome = Outcome.Caught;
                            else if (luck && layout.Seven == seat) { outcome = Outcome.LuckyLuggage; luck = false; }
                            else outcome = Outcome.Bonked;
                            break;

                        case Hazard.Curve:
                            if (who < 0) outcome = Outcome.LampEmpty;
                            else if (kind != Kind.Tall) outcome = Outcome.LampMiss;
                            else if (luck && layout.Seven == seat) { outcome = Outcome.LuckyLamp; luck = false; }
                            else outcome = Outcome.LampHit;
                            break;
                    }

                    if (outcome.HasValue)
                        report.Beats.Add(new Beat { Stop = stop, Seat = seat, Passenger = who, Other = -1, Outcome = outcome.Value });
                }

                // The whole carriage leans on a curve: anyone carsick must be facing forward.
                if (hazard == Hazard.Curve)
                    for (int p = 0; p < level.Passengers.Length; p++)
                        if (level.Passengers[p].Kind == Kind.Carsick)
                        {
                            int seat = layout.SeatOf(p);
                            report.Beats.Add(new Beat
                            {
                                Stop = stop, Seat = seat, Passenger = p, Other = -1,
                                Outcome = Seats.FacesForward(seat) ? Outcome.Steady : Outcome.Sick,
                            });
                        }
            }

            report.WishMet = level.Passengers
                .Select((p, i) => (p, i))
                .Where(x => x.p.Wish != WishType.None)
                .Select(x => WishMet(level, layout, x.i))
                .ToArray();
            return report;
        }

        static void CheckPairs(LevelDef level, Layout layout, Report report)
        {
            for (int i = 0; i < level.Passengers.Length; i++)
                foreach (int other in level.Partners(i))
                {
                    if (other < i) continue;
                    bool together = Seats.AreNeighbours(layout.SeatOf(i), layout.SeatOf(other));
                    report.Beats.Add(new Beat
                    {
                        Stop = -1,
                        Seat = layout.SeatOf(i),
                        Passenger = i,
                        Other = other,
                        Outcome = together ? Outcome.Together : Outcome.Apart,
                    });
                }
        }

        static void CheckRivals(LevelDef level, Layout layout, Report report)
        {
            for (int i = 0; i < level.Passengers.Length; i++)
                foreach (int other in level.RivalsOf(i))
                {
                    if (other < i) continue;
                    int a = layout.SeatOf(i), b = layout.SeatOf(other);
                    if (Seats.AreNeighbours(a, b) || Seats.FaceToFace(a, b))
                        report.Beats.Add(new Beat { Stop = -1, Seat = a, Passenger = i, Other = other, Outcome = Outcome.Quarrel });
                }
        }

        static void CheckTickets(LevelDef level, Layout layout, Report report, int stop)
        {
            for (int p = 0; p < level.Passengers.Length; p++)
            {
                int ticket = level.Passengers[p].Ticket;
                if (ticket <= 0) continue;
                int seat = layout.SeatOf(p);
                report.Beats.Add(new Beat
                {
                    Stop = stop, Seat = seat, Passenger = p, Other = -1,
                    Outcome = Seats.Label(seat, layout.Seven) == ticket ? Outcome.TicketOk : Outcome.WrongSeat,
                });
            }
        }

        public static bool WishMet(LevelDef level, Layout layout, int passenger)
        {
            var p = level.Passengers[passenger];
            int seat = layout.SeatOf(passenger);
            switch (p.Wish)
            {
                case WishType.Window: return Seats.IsWindow(seat);
                case WishType.Door: return Seats.IsDoor(seat);
                case WishType.Forward: return Seats.FacesForward(seat);
                case WishType.Backward: return !Seats.FacesForward(seat);
                case WishType.NextTo: return Seats.AreNeighbours(seat, layout.SeatOf(p.WishOther));
                case WishType.Across: return Seats.Across(seat) == layout.SeatOf(p.WishOther);
                case WishType.Seven: return layout.Seven == seat;
                default: return true;
            }
        }
    }
}
