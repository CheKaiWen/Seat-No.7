using System.Collections.Generic;

namespace SeatSeven
{
    /// <summary>
    /// Searches every layout reachable from a start, fewest moves first. A move is dragging one
    /// passenger to a seat (swapping with whoever is there) or dragging the 7 plate to a seat.
    /// The compartment is small enough (at most 720 seatings x 6 plate spots) to search it all.
    /// </summary>
    public static class Solver
    {
        public sealed class Result
        {
            /// <summary>Fewest moves to get everyone there safely, or -1 if it cannot be done.</summary>
            public int SafeMoves = -1;
            /// <summary>Fewest moves to arrive safely with every wish granted, or -1.</summary>
            public int PerfectMoves = -1;
            public int SafeLayouts;
            public int PerfectLayouts;
            public int AllLayouts;
            /// <summary>The moves to the nearest perfect layout (or nearest safe one if none is perfect).</summary>
            public List<Layout> Path = new List<Layout>();
        }

        public static Result Solve(LevelDef level) => Solve(level, level.StartLayout());

        public static Result Solve(LevelDef level, Layout start)
        {
            var result = new Result();
            var parent = new Dictionary<int, Layout> { [start.Key] = null };
            var depth = new Dictionary<int, int> { [start.Key] = 0 };
            var queue = new Queue<Layout>();
            queue.Enqueue(start);
            Layout bestSafe = null, bestPerfect = null;

            while (queue.Count > 0)
            {
                var layout = queue.Dequeue();
                int d = depth[layout.Key];
                result.AllLayouts++;

                var report = Journey.Run(level, layout);
                if (report.Safe)
                {
                    result.SafeLayouts++;
                    if (bestSafe == null) { bestSafe = layout; result.SafeMoves = d; }
                    if (report.AllWishes)
                    {
                        result.PerfectLayouts++;
                        if (bestPerfect == null) { bestPerfect = layout; result.PerfectMoves = d; }
                    }
                }

                foreach (var next in Moves(level, layout))
                {
                    if (parent.ContainsKey(next.Key)) continue;
                    parent[next.Key] = layout;
                    depth[next.Key] = d + 1;
                    queue.Enqueue(next);
                }
            }

            for (var at = bestPerfect ?? bestSafe; at != null; at = parent[at.Key])
                result.Path.Insert(0, at);
            return result;
        }

        public static IEnumerable<Layout> Moves(LevelDef level, Layout layout)
        {
            for (int p = 0; p < layout.PassengerCount; p++)
                for (int seat = 0; seat < Seats.Count; seat++)
                    if (seat != layout.SeatOf(p) && !level.IsBlocked(seat))
                        yield return layout.Move(p, seat);

            for (int seat = 0; seat < Seats.Count; seat++)
                if (seat != layout.Seven)
                    yield return layout.MoveSeven(seat);
        }
    }
}
