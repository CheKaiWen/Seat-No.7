namespace SeatSeven
{
    /// <summary>
    /// The handmade puzzles, easiest first. Seats: 0 1 2 on bench A (window, middle, door, facing
    /// forward), 3 4 5 on bench B (window, middle, door, facing back).
    /// The same travellers ride on different days, so each one keeps a name and a look.
    /// </summary>
    public static class Levels
    {
        // Looks: an index into the passenger palette, fixed per character.
        const int LookLin = 0, LookRosa = 1, LookHu = 2, LookMay = 3, LookSam = 4, LookKenji = 5,
            LookMia = 6, LookBobo = 7, LookLeo = 8, LookPip = 9, LookDan = 10, LookOlga = 11;

        static PassengerDef Lin(int seat) => new PassengerDef("lin", Kind.Adult, seat, LookLin);
        static PassengerDef Rosa(int seat) => new PassengerDef("rosa", Kind.Adult, seat, LookRosa);
        static PassengerDef Hu(int seat) => new PassengerDef("hu", Kind.Adult, seat, LookHu);
        static PassengerDef May(int seat) => new PassengerDef("may", Kind.Adult, seat, LookMay);
        static PassengerDef Sam(int seat) => new PassengerDef("sam", Kind.Adult, seat, LookSam);
        static PassengerDef Kenji(int seat) => new PassengerDef("kenji", Kind.Adult, seat, LookKenji);
        static PassengerDef Mia(int seat) => new PassengerDef("mia", Kind.Kid, seat, LookMia);
        static PassengerDef Bobo(int seat) => new PassengerDef("bobo", Kind.Kid, seat, LookBobo);
        static PassengerDef Leo(int seat) => new PassengerDef("leo", Kind.Timid, seat, LookLeo);
        static PassengerDef Pip(int seat) => new PassengerDef("pip", Kind.Timid, seat, LookPip);
        static PassengerDef Dan(int seat) => new PassengerDef("dan", Kind.Tall, seat, LookDan);
        static PassengerDef Olga(int seat) => new PassengerDef("olga", Kind.Tall, seat, LookOlga);
        static PassengerDef Nora(int seat) => new PassengerDef("nora", Kind.Carsick, seat, LookNora);
        static PassengerDef Felix(int seat) => new PassengerDef("felix", Kind.Carsick, seat, LookFelix);
        static PassengerDef Viv(int seat) => new PassengerDef("viv", Kind.Adult, seat, LookViv);
        static PassengerDef Max(int seat) => new PassengerDef("max", Kind.Adult, seat, LookMax);

        const int LookNora = 12, LookFelix = 13, LookViv = 14, LookMax = 15;

        public static readonly LevelDef[] All =
        {
            // 1. Learn to drag: move the passenger out from under the loose rack.
            new LevelDef
            {
                Id = "l1",
                Route = new[] { new Stop(Hazard.Brake, 1) },
                Passengers = new[]
                {
                    Lin(1).Wants(WishType.Window),
                    Rosa(3),
                    Hu(5),
                },
                Seven = 4,
            },

            // 2. Learn the 7: every seat is taken, so someone has to sit under the rack.
            new LevelDef
            {
                Id = "l2",
                Route = new[] { new Stop(Hazard.Brake, 4) },
                Passengers = new[]
                {
                    Lin(0),
                    Rosa(1),
                    Hu(2),
                    May(3),
                    Sam(4),
                    Kenji(5).Wants(WishType.Window),
                },
                Seven = 0,
            },

            // 3. Cold air: luck cannot keep a child warm.
            new LevelDef
            {
                Id = "l3",
                Route = new[] { new Stop(Hazard.Wind, 0), new Stop(Hazard.Brake, 2) },
                Passengers = new[]
                {
                    Mia(0).Wants(WishType.Window),
                    Rosa(1),
                    Lin(2),
                    Hu(3),
                    May(5),
                },
                Seven = 0,
            },

            // 4. Families sit together, and a tall passenger catches luggage.
            new LevelDef
            {
                Id = "l4",
                Route = new[] { new Stop(Hazard.Brake, 1, 4) },
                Passengers = new[]
                {
                    Rosa(0).With(0),
                    Mia(3).With(0),
                    Dan(5),
                    Lin(1),
                    Hu(4).Wants(WishType.Forward),
                    May(2),
                },
                Seven = 2,
            },

            // 5. The tunnel: a timid passenger in the dark needs someone beside them.
            new LevelDef
            {
                Id = "l5",
                Route = new[]
                {
                    new Stop(Hazard.Wind, 3),
                    new Stop(Hazard.Tunnel, 0, 1, 2),
                    new Stop(Hazard.Brake, 4),
                },
                Passengers = new[]
                {
                    Leo(2),
                    Mia(3).Wants(WishType.NextTo, 0),
                    Lin(4),
                    Hu(5),
                },
                Seven = 0,
            },

            // 6. The swinging lamp only hits tall heads.
            new LevelDef
            {
                Id = "l6",
                Route = new[] { new Stop(Hazard.Curve, 1, 4), new Stop(Hazard.Brake, 3, 5) },
                Passengers = new[]
                {
                    Dan(1),
                    Olga(4),
                    Kenji(3).Wants(WishType.Seven),
                    May(5),
                    Rosa(2).With(0),
                    Bobo(0).With(0),
                },
                Seven = 0,
            },

            // 7. Luck works once: the rack over one seat drops twice.
            new LevelDef
            {
                Id = "l7",
                Route = new[]
                {
                    new Stop(Hazard.Brake, 1, 3),
                    new Stop(Hazard.Wind, 0),
                    new Stop(Hazard.Brake, 3),
                },
                Passengers = new[]
                {
                    Dan(0),
                    Mia(1),
                    Rosa(3),
                    Lin(4),
                    Hu(5).Wants(WishType.Window),
                    Kenji(2),
                },
                Seven = 3,
            },

            // 8. Everything at once. The broken middle seat leaves two seats with no neighbour.
            new LevelDef
            {
                Id = "l8",
                Route = new[]
                {
                    new Stop(Hazard.Wind, 3),
                    new Stop(Hazard.Tunnel, 0, 2, 3),
                    new Stop(Hazard.Curve, 4),
                    new Stop(Hazard.Brake, 0, 5),
                },
                Passengers = new[]
                {
                    Olga(4),
                    Mia(3).With(0),
                    Rosa(0).With(0).Wants(WishType.Window),
                    Pip(2),
                    Hu(5),
                },
                Seven = 0,
                Blocked = new[] { 1 },
            },

            // 9. Tickets: a ticket holder must sit in the seat showing their number. The 7 plate hides one number.
            new LevelDef
            {
                Id = "l9",
                Route = new[] { new Stop(Hazard.Ticket), new Stop(Hazard.Brake, 2) },
                Passengers = new[]
                {
                    Lin(0).Holds(1),
                    Rosa(1).Holds(4),
                    Kenji(2).Holds(6),
                    Hu(3),
                    May(4).Wants(WishType.Seven),
                },
                Seven = 0,
            },

            // 10. A ticket for seat 7: wherever the 7 plate goes, that passenger must follow.
            new LevelDef
            {
                Id = "l10",
                Route = new[] { new Stop(Hazard.Wind, 3), new Stop(Hazard.Brake, 1, 4), new Stop(Hazard.Ticket) },
                Passengers = new[]
                {
                    Bobo(3).Holds(7),
                    Olga(5),
                    Sam(1).Holds(3),
                    May(4),
                    Hu(2).Holds(6),
                    Mia(0),
                },
                Seven = 5,
            },

            // 11. Rivals must not sit side by side or face to face.
            new LevelDef
            {
                Id = "l11",
                Route = new[] { new Stop(Hazard.Wind, 3), new Stop(Hazard.Brake, 1, 5) },
                Passengers = new[]
                {
                    Viv(0).Against(0),
                    Max(1).Against(0),
                    Rosa(2).With(0),
                    Mia(3).With(0),
                    Dan(4),
                    Kenji(5).Wants(WishType.Window),
                },
                Seven = 4,
            },

            // 12. Carsick passengers must face the way the train goes, on the bench with the lamps and racks.
            new LevelDef
            {
                Id = "l12",
                Route = new[] { new Stop(Hazard.Brake, 0, 5), new Stop(Hazard.Curve, 2, 3) },
                Passengers = new[]
                {
                    Nora(4),
                    Felix(5),
                    Dan(2),
                    Olga(3),
                    Kenji(1).Wants(WishType.NextTo, 0),
                    Sam(0),
                },
                Seven = 4,
            },

            // 13. Night run: a broken middle seat, rivals with a ticket, a timid passenger and a carsick one.
            new LevelDef
            {
                Id = "l13",
                Route = new[] { new Stop(Hazard.Tunnel, 0, 2, 3), new Stop(Hazard.Ticket), new Stop(Hazard.Curve, 4), new Stop(Hazard.Brake, 0) },
                Passengers = new[]
                {
                    Pip(0),
                    Felix(3),
                    Viv(4).Against(1).Holds(6),
                    Max(5).Against(1),
                    Dan(2),
                },
                Seven = 3,
                Blocked = new[] { 1 },
            },

            // 14. Everything twice: double luggage, a lamp over the same seat, a carsick passenger.
            new LevelDef
            {
                Id = "l14",
                Route = new[]
                {
                    new Stop(Hazard.Brake, 1, 3),
                    new Stop(Hazard.Curve, 1),
                    new Stop(Hazard.Wind, 0),
                    new Stop(Hazard.Brake, 3),
                },
                Passengers = new[]
                {
                    Nora(3),
                    Dan(5),
                    Olga(1),
                    Mia(0).With(0),
                    May(2).With(0),
                    Kenji(4).Wants(WishType.Seven),
                },
                Seven = 0,
            },

            // 15. Holiday crowd: tickets, a family, two loose racks and a ticket for seat 7.
            new LevelDef
            {
                Id = "l15",
                Route = new[]
                {
                    new Stop(Hazard.Ticket),
                    new Stop(Hazard.Wind, 0),
                    new Stop(Hazard.Brake, 2, 3),
                    new Stop(Hazard.Tunnel, 4, 5),
                },
                Passengers = new[]
                {
                    Lin(3).Holds(2),
                    Rosa(5).Holds(5).With(0),
                    Bobo(0).With(0),
                    Leo(1),
                    Olga(4).Wants(WishType.Door),
                    Hu(2).Holds(7),
                },
                Seven = 1,
            },

            // 16. The last seven: every rule at once.
            new LevelDef
            {
                Id = "l16",
                Route = new[]
                {
                    new Stop(Hazard.Ticket),
                    new Stop(Hazard.Tunnel, 0, 1, 2),
                    new Stop(Hazard.Curve, 4),
                    new Stop(Hazard.Brake, 2, 4),
                    new Stop(Hazard.Wind, 3),
                },
                Passengers = new[]
                {
                    Leo(0),
                    Nora(4),
                    Viv(2).Against(2),
                    Max(5).Against(2).Holds(1),
                    Mia(3).Holds(7),
                    Dan(1),
                },
                Seven = 1,
            },
        };
    }
}
