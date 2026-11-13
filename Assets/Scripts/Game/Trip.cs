using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>
    /// Acts out a journey report as a little play: the train leaves, each event on the route
    /// happens to the seats it touches, and the 7 turns one accident into a happy coincidence.
    /// The outcome is already decided by Journey; this only shows it.
    /// </summary>
    public sealed class Trip
    {
        const float Stagger = 0.28f;
        const float BagHalf = 0.17f;

        readonly SeatGame game;
        readonly Compartment compartment;
        readonly Scenery scenery;
        readonly Hud hud;
        readonly IList<PassengerView> views;
        readonly LevelDef level;
        readonly Layout layout;
        readonly Report report;
        readonly Dictionary<int, int> bagsFallen = new Dictionary<int, int>();
        int running;

        public Trip(SeatGame game, Compartment compartment, Scenery scenery, Hud hud, IList<PassengerView> views,
            LevelDef level, Layout layout, Report report)
        {
            this.game = game;
            this.compartment = compartment;
            this.scenery = scenery;
            this.hud = hud;
            this.views = views;
            this.level = level;
            this.layout = layout;
            this.report = report;
        }

        PassengerView Who(Beat beat) => beat.Passenger >= 0 ? views[beat.Passenger] : null;

        Vector3 Above(PassengerView view) => view.HeadTop + Vector3.up * 0.35f;

        Vector3 AisleFloor(int seat) => new Vector3(Compartment.Side(seat) * 0.28f, BagHalf, Compartment.SeatZ(seat) + 0.2f);

        /// <summary>Runs side jobs and lets the play wait for all of them.</summary>
        void Spawn(IEnumerator job) => game.StartCoroutine(Track(job));

        IEnumerator Track(IEnumerator job)
        {
            running++;
            yield return job;
            running--;
        }

        IEnumerator WaitForJobs()
        {
            while (running > 0) yield return null;
        }

        public IEnumerator Play()
        {
            compartment.Wobble = false;
            hud.ShowTrip(level);
            hud.SetTagsVisible(false);

            Sfx.Play(Sfx.Whistle, 0.7f);
            game.StartCoroutine(hud.Banner(Loc.T("trip.depart"), Palette.ButtonHot, null, 0.7f));
            yield return scenery.Depart(1.6f);

            var pairs = report.Beats.Where(b => b.Stop == -1).ToList();
            if (pairs.Count > 0) yield return Companions(pairs);
            yield return Anim.Wait(0.3f);

            for (int i = 0; i < level.Route.Length; i++)
            {
                hud.SetStop(i);
                var stop = level.Route[i];
                var beats = report.Beats.Where(b => b.Stop == i).ToList();
                yield return hud.Banner(Loc.T(Palette.KeyFor(stop.Hazard)), Palette.For(stop.Hazard), Palette.IconFor(stop.Hazard), 0.45f);
                switch (stop.Hazard)
                {
                    case Hazard.Tunnel: yield return Tunnel(beats); break;
                    case Hazard.Wind: yield return Wind(stop, beats); break;
                    case Hazard.Brake: yield return Brake(beats); break;
                    case Hazard.Curve: yield return Curve(beats); break;
                    case Hazard.Ticket: yield return Tickets(beats); break;
                }
                yield return WaitForJobs();
                yield return Anim.Wait(0.35f);
            }
            hud.SetStop(level.Route.Length);

            game.StartCoroutine(hud.Banner(Loc.T("trip.arrive"), Make.Hex("2E8B57"), null, 0.9f));
            yield return scenery.Arrive(2.2f);
            yield return Finale();
            hud.SetTagsVisible(true);
        }

        // ---------------------------------------------------------------- Companions

        IEnumerator Companions(List<Beat> beats)
        {
            foreach (var beat in beats)
            {
                var a = views[beat.Passenger];
                var b = views[beat.Other];
                var middle = (Above(a) + Above(b)) / 2f;
                if (beat.Outcome == Outcome.Quarrel)
                {
                    a.StartCoroutine(a.Shiver(0.8f, Palette.Rival));
                    b.StartCoroutine(b.Shiver(0.8f, Palette.Rival));
                    a.Express(Face.Angry, 2.5f);
                    b.Express(Face.Angry, 2.5f);
                    hud.Pop(Above(a), Loc.T("pop.quarrel"), Palette.Rival, 34);
                    hud.Pop(Above(b), Loc.T("pop.quarrel"), Palette.Rival, 34);
                    Sfx.Play(Sfx.Scared, 0.7f, 0.7f);
                    game.Shake(0.06f, 0.4f);
                }
                else if (beat.Outcome == Outcome.Together)
                {
                    a.StartCoroutine(a.Lean(b.HeadCentre, 12f, 0.35f));
                    b.StartCoroutine(b.Lean(a.HeadCentre, 12f, 0.35f));
                    hud.Pop(middle, Loc.T("pop.together"), Palette.Pair, 30);
                    Sfx.Play(Sfx.Heart, 0.8f);
                }
                else
                {
                    hud.Pop(Above(a), Loc.T("pop.apart"), Palette.Bad, 28);
                    hud.Pop(Above(b), Loc.T("pop.apart"), Palette.Bad, 28);
                    a.StartCoroutine(a.Droop(0.4f));
                    b.StartCoroutine(b.Droop(0.4f));
                    Sfx.Play(Sfx.Scared, 0.6f, 1.2f);
                }
                yield return Anim.Wait(Stagger);
            }
            yield return Anim.Wait(1.1f);
        }

        // ---------------------------------------------------------------- Tunnel

        IEnumerator Tunnel(List<Beat> beats)
        {
            Sfx.Play(Sfx.Whoosh, 0.9f, 0.7f);
            game.StartCoroutine(DelayedFlicker());
            yield return scenery.EnterTunnel(1.0f);
            compartment.SetReadingLamps(true);
            yield return Anim.Wait(0.4f);

            foreach (var beat in beats)
            {
                var who = Who(beat);
                if (who == null) continue;
                if (beat.Outcome == Outcome.Comforted)
                {
                    var friend = Seats.Neighbours(beat.Seat).Select(s => layout.At(s)).Where(p => p >= 0).Select(p => views[p]).FirstOrDefault();
                    if (friend != null)
                    {
                        who.StartCoroutine(who.Lean(friend.HeadCentre, 15f, 0.4f));
                        friend.StartCoroutine(friend.Lean(who.HeadCentre, 8f, 0.4f));
                    }
                    hud.Pop(Above(who), Loc.T("pop.comforted"), Palette.Pair, 30);
                    Sfx.Play(Sfx.Heart, 0.8f, 0.9f);
                }
                else
                {
                    who.StartCoroutine(who.Shiver(1.6f, Palette.Dark));
                    hud.Pop(Above(who), Loc.T("pop.scared"), Palette.Bad, 34);
                    Sfx.Play(Sfx.Scared, 0.9f);
                }
                yield return Anim.Wait(Stagger);
            }

            yield return Anim.Wait(1.6f);
            compartment.SetReadingLamps(false);
            yield return scenery.ExitTunnel(1.0f);
        }

        IEnumerator DelayedFlicker()
        {
            yield return Anim.Wait(0.6f);
            yield return compartment.FlickerBroken();
        }

        // ---------------------------------------------------------------- Wind

        IEnumerator Wind(Stop stop, List<Beat> beats)
        {
            Sfx.Play(Sfx.Wind, 0.9f);
            foreach (int seat in stop.Seats)
            {
                Spawn(Pane(seat));
                Spawn(Snow(seat, 1.8f));
            }
            yield return Anim.Wait(0.5f);

            foreach (var beat in beats)
            {
                var who = Who(beat);
                if (who == null) continue;
                if (beat.Outcome == Outcome.Chilled) Spawn(Sneeze(who));
                else
                {
                    who.StartCoroutine(who.Shiver(0.6f, Color.Lerp(Color.white, Palette.Cold, 0.5f)));
                    hud.Pop(Above(who), Loc.T("pop.shrugs"), Palette.PaperDim, 26);
                }
                yield return Anim.Wait(Stagger);
            }
        }

        IEnumerator Pane(int seat)
        {
            var pane = compartment.Pane(seat);
            var home = pane.localPosition;
            yield return Anim.Over(1.6f, t => pane.localPosition = home + new Vector3(0f, -0.12f * Anim.Hump(t), 0f));
        }

        IEnumerator Snow(int seat, float seconds)
        {
            var window = new Vector3(Compartment.Side(seat) * 0.8f, 1.45f, Compartment.WindowZ - 0.1f);
            var target = Compartment.SeatPoint(seat) + Vector3.up * 0.6f;
            var white = Mats.Glow(new Color(1.2f, 1.25f, 1.3f));
            float time = 0f;
            while (time < seconds)
            {
                var start = window + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.4f, 0.4f), 0f);
                var flake = Make.Ball(compartment.transform, start, Random.Range(0.05f, 0.09f), white, false).transform;
                Spawn(Flake(flake, start, target + Random.insideUnitSphere * 0.4f));
                yield return Anim.Wait(0.05f);
                time += 0.05f;
            }
        }

        IEnumerator Flake(Transform flake, Vector3 from, Vector3 to)
        {
            float wobble = Random.value * 10f;
            yield return Anim.Over(Random.Range(0.8f, 1.2f), t =>
            {
                if (flake == null) return;
                flake.position = Vector3.Lerp(from, to, t) + new Vector3(Mathf.Sin(t * 9f + wobble) * 0.12f, 0f, 0f);
                flake.localScale = Vector3.one * 0.08f * (1f - t * 0.7f);
            });
            if (flake != null) Object.Destroy(flake.gameObject);
        }

        IEnumerator Sneeze(PassengerView who)
        {
            Sfx.Play(Sfx.Shiver, 0.8f);
            yield return who.Shiver(1.1f, Palette.Cold);
            who.Tint(Palette.Cold, 0.45f);
            Sfx.Play(Sfx.Sneeze, 0.9f, 1.25f);
            hud.Pop(Above(who), Loc.T("pop.chilled"), Palette.Cold, 38);
            yield return who.Duck();
            who.Tint(Palette.Cold, 0.45f);
        }

        // ---------------------------------------------------------------- Brake

        IEnumerator Brake(List<Beat> beats)
        {
            Sfx.Play(Sfx.Screech, 0.8f);
            game.Shake(0.22f, 0.9f);
            game.StartCoroutine(scenery.Brake(0.7f));
            foreach (var view in views) view.StartCoroutine(view.Jump(0.07f, 0.22f));
            yield return Anim.Wait(0.35f);

            foreach (var beat in beats)
            {
                var bags = compartment.Luggage(beat.Seat);
                bagsFallen.TryGetValue(beat.Seat, out int fallen);
                bagsFallen[beat.Seat] = fallen + 1;
                int index = bags.Count - 1 - fallen;
                if (index < 0) continue;
                Spawn(Drop(beat, bags[index]));
                yield return Anim.Wait(Stagger);
            }
            yield return WaitForJobs();
            yield return scenery.Resume(0.8f);
        }

        IEnumerator Drop(Beat beat, Transform bag)
        {
            var who = Who(beat);
            var start = bag.position;
            var startTurn = bag.rotation;
            int seat = beat.Seat;

            switch (beat.Outcome)
            {
                case Outcome.LuggageEmpty:
                {
                    var end = Compartment.SeatPoint(seat) + Vector3.up * BagHalf;
                    yield return Fall(bag, start, end, 0.38f);
                    Sfx.Play(Sfx.Thud, 0.8f);
                    hud.Pop(end + Vector3.up * 0.4f, Loc.T("pop.empty"), Palette.PaperDim, 26);
                    yield return Anim.Over(0.25f, t => bag.position = end + Vector3.up * (0.12f * Anim.Hump(t)));
                    break;
                }
                case Outcome.Caught:
                {
                    who.StartCoroutine(who.Arms(-165f, 0.2f));
                    var hands = who.HeadTop + Vector3.up * (BagHalf + 0.12f);
                    yield return Fall(bag, start, hands, 0.32f);
                    Sfx.Play(Sfx.Catch, 0.9f);
                    hud.Pop(Above(who) + Vector3.up * 0.3f, Loc.T("pop.caught"), Palette.Good, 34);
                    yield return who.Squash(0.2f, 0.12f);
                    yield return Anim.Wait(0.4f);
                    var floor = AisleFloor(seat);
                    yield return Anim.Over(0.4f, t => bag.position = Anim.Arc(hands, floor, 0.3f, Anim.InOut(t)));
                    Sfx.Play(Sfx.Thud, 0.4f, 1.3f);
                    yield return who.Arms(0f, 0.2f);
                    break;
                }
                case Outcome.LuckyLuggage:
                {
                    var mid = start + Vector3.down * 0.3f;
                    yield return Fall(bag, start, mid, 0.18f);
                    var umbrella = Umbrella(bag);
                    Sfx.Play(Sfx.Lucky, 1f);
                    Lucky(who, "pop.lucky_luggage");
                    yield return Anim.Over(0.22f, t => umbrella.localScale = Vector3.one * Anim.Back(t));
                    var floor = AisleFloor(seat);
                    yield return Anim.Over(1.5f, t =>
                    {
                        float e = Anim.InOut(t);
                        bag.position = Vector3.Lerp(mid, floor, e) + new Vector3(Mathf.Sin(t * 8f) * 0.12f * (1f - t), 0f, 0f);
                        bag.rotation = startTurn * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 8f) * 10f * (1f - t));
                    });
                    yield return Anim.Over(0.25f, t => umbrella.localScale = Vector3.one * (1f - t));
                    Object.Destroy(umbrella.gameObject);
                    break;
                }
                case Outcome.Bonked:
                {
                    var head = who.HeadTop + Vector3.up * BagHalf;
                    yield return Fall(bag, start, head, 0.34f);
                    Sfx.Play(Sfx.Bonk, 1f);
                    who.StartCoroutine(who.Bonk());
                    hud.Pop(Above(who), Loc.T("pop.bonked"), Palette.Bad, 40);
                    if (layout.Seven == seat) hud.Pop(Above(who) + Vector3.up * 0.4f, Loc.T("trip.luck_spent"), Palette.Gold, 26);
                    var floor = AisleFloor(seat);
                    yield return Anim.Over(0.45f, t =>
                    {
                        bag.position = Anim.Arc(head, floor, 0.4f, t);
                        bag.rotation = startTurn * Quaternion.Euler(0f, 0f, 120f * t);
                    });
                    Sfx.Play(Sfx.Thud, 0.5f);
                    break;
                }
            }
        }

        static IEnumerator Fall(Transform bag, Vector3 from, Vector3 to, float seconds)
        {
            yield return Anim.Over(seconds, t => bag.position = Vector3.Lerp(from, to, Anim.In(t)));
        }

        Transform Umbrella(Transform bag)
        {
            var umbrella = Make.Node("Umbrella", bag, new Vector3(0f, 0.75f, 0f));
            umbrella.rotation = Quaternion.identity;
            var colors = new[] { Palette.Bad, Palette.Paper };
            for (int i = 0; i < 6; i++)
            {
                var panel = Make.Ball(umbrella, Vector3.zero, new Vector3(1.0f, 0.42f, 0.32f), Mats.Lit(colors[i % 2]));
                panel.transform.localRotation = Quaternion.Euler(0f, i * 30f, 0f);
                panel.transform.localPosition = Vector3.zero;
            }
            Make.Tube(umbrella, new Vector3(0f, -0.35f, 0f), new Vector3(0.025f, 0.35f, 0.025f), Mats.Lit(Palette.WoodDark));
            Make.Ball(umbrella, new Vector3(0f, 0.2f, 0f), 0.06f, Mats.Lit(Palette.WoodDark));
            umbrella.localScale = Vector3.zero;
            return umbrella;
        }

        void Lucky(PassengerView who, string detailKey)
        {
            var plate = compartment.SevenPlate;
            if (plate != null)
            {
                game.StartCoroutine(SpendLuck(plate));
                Sparkles(plate.transform.position, 14);
            }
            var at = who != null ? Above(who) : plate.transform.position;
            hud.Pop(at + Vector3.up * 0.25f, Loc.T("pop.lucky"), Palette.Gold, 52, 2.2f);
            game.StartCoroutine(DelayedPop(at - Vector3.up * 0.1f, Loc.T(detailKey), Palette.Paper, 26, 0.25f));
            if (who != null) who.StartCoroutine(who.Arms(-150f, 0.25f));
            Sparkles(at, 18);
            game.Shake(0.08f, 0.3f);
        }

        static IEnumerator SpendLuck(Plate plate)
        {
            yield return plate.Flash();
            if (plate != null) plate.SetSpent(true);
        }

        IEnumerator DelayedPop(Vector3 at, string text, Color color, int size, float delay)
        {
            yield return Anim.Wait(delay);
            hud.Pop(at, text, color, size, 2f);
        }

        void Sparkles(Vector3 at, int count)
        {
            var gold = Mats.Glow(new Color(1.6f, 1.25f, 0.4f));
            for (int i = 0; i < count; i++)
            {
                var spark = Make.Box(compartment.transform, at, Vector3.one * 0.07f, gold, false).transform;
                spark.rotation = Random.rotation;
                var velocity = Random.onUnitSphere * Random.Range(1.2f, 2.6f) + Vector3.up * 1.2f;
                game.StartCoroutine(Spark(spark, at, velocity));
            }
        }

        static IEnumerator Spark(Transform spark, Vector3 from, Vector3 velocity)
        {
            float life = Random.Range(0.6f, 1.0f);
            yield return Anim.Over(life, t =>
            {
                if (spark == null) return;
                float time = t * life;
                spark.position = from + velocity * time + Vector3.down * (3f * time * time);
                spark.localScale = Vector3.one * 0.08f * (1f - t);
                spark.Rotate(400f * Time.deltaTime, 300f * Time.deltaTime, 0f);
            });
            if (spark != null) Object.Destroy(spark.gameObject);
        }

        // ---------------------------------------------------------------- Curve

        IEnumerator Curve(List<Beat> beats)
        {
            Sfx.Play(Sfx.Whoosh, 0.8f);
            game.Shake(0.1f, 0.7f);
            foreach (var view in views) view.StartCoroutine(view.Lean(view.transform.position + Vector3.right, 6f, 0.3f));
            yield return Anim.Wait(0.3f);

            foreach (var beat in beats.Where(b => b.Outcome != Outcome.Sick && b.Outcome != Outcome.Steady))
            {
                Spawn(Swing(beat));
                yield return Anim.Wait(Stagger);
            }
            foreach (var beat in beats.Where(b => b.Outcome == Outcome.Sick || b.Outcome == Outcome.Steady))
            {
                var who = Who(beat);
                if (beat.Outcome == Outcome.Sick)
                {
                    who.StartCoroutine(who.Shiver(1.4f, Palette.Sick));
                    who.Express(Face.Dizzy, 3f);
                    hud.Pop(Above(who), Loc.T("pop.sick"), Palette.Sick, 32);
                    Sfx.Play(Sfx.Scared, 0.7f, 0.8f);
                }
                else
                {
                    who.Express(Face.Happy, 1.5f);
                    hud.Pop(Above(who), Loc.T("pop.steady"), Palette.PaperDim, 24);
                }
                yield return Anim.Wait(Stagger);
            }
            yield return WaitForJobs();
            foreach (var view in views) view.StartCoroutine(view.Lean(view.transform.position, 0f, 0.3f));
        }

        // ---------------------------------------------------------------- Tickets

        IEnumerator Tickets(List<Beat> beats)
        {
            var conductor = game.CallConductor();
            if (conductor != null) yield return conductor.WalkIn();
            hud.Pop(conductor != null ? conductor.Above : Compartment.ForwardArrow + Vector3.up * 1.6f, Loc.T("pop.conductor"), Palette.TicketBlue, 32);
            Sfx.Play(Sfx.Click, 0.8f, 0.8f);
            yield return Anim.Wait(0.8f);

            foreach (var beat in beats)
            {
                var who = Who(beat);
                if (conductor != null) conductor.LookAt(who.HeadCentre);
                if (beat.Outcome == Outcome.TicketOk)
                {
                    who.Express(Face.Happy, 1.2f);
                    who.StartCoroutine(who.Jump(0.1f, 0.25f));
                    hud.Pop(Above(who), Loc.T("pop.ticketok"), Palette.Good, 26);
                    Sfx.Play(Sfx.Click, 0.7f, 1.4f);
                }
                else
                {
                    who.Express(Face.Shock, 2.5f);
                    who.StartCoroutine(who.Droop(0.4f));
                    hud.Pop(Above(who), Loc.T("pop.wrongseat"), Palette.Bad, 32);
                    Sfx.Play(Sfx.Scared, 0.6f, 1.1f);
                }
                yield return Anim.Wait(0.55f);
            }
            yield return Anim.Wait(0.5f);
            if (conductor != null) yield return conductor.WalkOut();
        }

        IEnumerator Swing(Beat beat)
        {
            var pivot = compartment.Lamp(beat.Seat);
            if (pivot == null) yield break;
            var who = Who(beat);
            float apex = Compartment.Side(beat.Seat) * 24f;

            switch (beat.Outcome)
            {
                case Outcome.LampHit:
                    yield return Rotate(pivot, 0f, apex, 0.32f, Anim.In);
                    Sfx.Play(Sfx.Bonk, 1f, 1.15f);
                    who.StartCoroutine(who.Bonk());
                    hud.Pop(Above(who), Loc.T("pop.lamphit"), Palette.Bad, 40);
                    if (layout.Seven == beat.Seat) hud.Pop(Above(who) + Vector3.up * 0.4f, Loc.T("trip.luck_spent"), Palette.Gold, 26);
                    yield return Settle(pivot, apex);
                    break;

                case Outcome.LuckyLamp:
                    who.StartCoroutine(who.Duck());
                    Sfx.Play(Sfx.Sneeze, 0.6f, 1.4f);
                    yield return Rotate(pivot, 0f, apex * 1.25f, 0.4f, Anim.Out);
                    Sfx.Play(Sfx.Lucky, 1f);
                    Lucky(who, "pop.lucky_lamp");
                    yield return Settle(pivot, apex * 1.25f);
                    break;

                default:
                    Sfx.Play(Sfx.Whoosh, 0.5f, 1.3f);
                    yield return Rotate(pivot, 0f, apex * 1.25f, 0.4f, Anim.Out);
                    if (who != null) hud.Pop(Above(who) + Vector3.up * 0.2f, Loc.T("pop.lampmiss"), Palette.PaperDim, 26);
                    yield return Settle(pivot, apex * 1.25f);
                    break;
            }
        }

        static IEnumerator Rotate(Transform pivot, float from, float to, float seconds, System.Func<float, float> ease)
        {
            yield return Anim.Over(seconds, t => { if (pivot != null) pivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(from, to, ease(t))); });
        }

        /// <summary>A damped swing back to rest.</summary>
        static IEnumerator Settle(Transform pivot, float from)
        {
            yield return Anim.Over(1.4f, t =>
            {
                if (pivot != null) pivot.localRotation = Quaternion.Euler(0f, 0f, from * Mathf.Cos(t * Mathf.PI * 3f) * (1f - t));
            });
        }

        // ---------------------------------------------------------------- Arrival

        IEnumerator Finale()
        {
            var hurt = new HashSet<int>();
            foreach (var beat in report.Failures)
            {
                if (beat.Passenger >= 0) hurt.Add(beat.Passenger);
                if (beat.Other >= 0) hurt.Add(beat.Other);
            }

            if (report.Safe) Sfx.Play(Sfx.Win, 0.9f);
            else Sfx.Play(Sfx.Fail, 0.8f);

            for (int i = 0; i < views.Count; i++)
            {
                var view = views[i];
                if (hurt.Contains(i)) view.StartCoroutine(view.Droop(0.4f));
                else if (report.Safe) view.StartCoroutine(view.Cheer());
                yield return Anim.Wait(0.08f);
            }
            yield return Anim.Wait(1.1f);
        }
    }
}
