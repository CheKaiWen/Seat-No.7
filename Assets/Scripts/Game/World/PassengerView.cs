using System.Collections;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>
    /// One traveller: a character from CharacterBuilder (simple primitives by default), with idle motion, blinking,
    /// facial expressions and the little reactions the trip asks for.
    /// </summary>
    public sealed class PassengerView : MonoBehaviour
    {
        const float MoveSeconds = 0.38f;
        const float MoveLift = 0.55f;
        const float TimidLean = 8f;

        public PassengerDef Def { get; private set; }
        public int Index { get; private set; }
        public int Seat { get; set; }
        public bool Busy { get; set; }

        CharacterRig rig;
        Color skinColor, topColor, bottomColor;
        Face face = Face.Normal;
        Coroutine faceRoutine, moving;
        float phase, blinkAt;
        bool lifted;
        bool headHeld;

        /// <summary>How hard the train is rattling; set by the game.</summary>
        public static float Rumble { get; set; }

        public static PassengerView Create(Transform parent, PassengerDef def, int index)
        {
            var view = new GameObject(def.Id).AddComponent<PassengerView>();
            view.transform.SetParent(parent, false);
            view.Def = def;
            view.Index = index;
            view.Build();
            return view;
        }

        void Build()
        {
            var spec = Cast.For(Def.Id);
            rig = CharacterBuilder.Build(transform, spec, Def.Kind);
            skinColor = spec.Skin;
            topColor = spec.Top;
            bottomColor = spec.Bottom;
            phase = Random.value * 10f;
            blinkAt = Time.time + Random.Range(1f, 4f);
            rig.Pose.localRotation = BaseTurn;

            var collider = gameObject.AddComponent<CapsuleCollider>();
            float top = rig.HeadTop * rig.Scale;
            collider.center = new Vector3(0f, top * 0.5f, 0.08f);
            collider.height = top + 0.25f;
            collider.radius = 0.3f * Mathf.Max(rig.Scale, 0.85f);
        }

        Quaternion BaseTurn => Def.Kind == Kind.Timid ? Quaternion.Euler(TimidLean, 0f, 0f) : Quaternion.identity;

        // ---------------------------------------------------------------- Positions

        /// <summary>The top of the head (hair included), in world space.</summary>
        public Vector3 HeadTop => transform.position + Vector3.up * (rig.HeadTop * rig.Scale);

        public Vector3 HeadCentre => transform.position + Vector3.up * (rig.HeadY * rig.Scale);

        /// <summary>Where the name tag floats.</summary>
        public Vector3 TagPoint => HeadTop + Vector3.up * 0.34f;

        // ---------------------------------------------------------------- Idle

        void Update()
        {
            if (rig.Propeller != null) rig.Propeller.Rotate(0f, (220f + Rumble * 700f) * Time.deltaTime, 0f, Space.Self);

            if (!Busy && !lifted && !headHeld)
            {
                float t = Time.time + phase;
                float breath = Mathf.Sin(t * 2f) * 0.01f;
                float rattle = Rumble > 0f ? Mathf.Sin(t * 23f) * 0.012f * Rumble : 0f;
                rig.Pose.localPosition = new Vector3(0f, breath + rattle, 0f);
                if (Def.Kind == Kind.Timid && Rumble > 0.5f)
                    rig.Pose.localPosition += new Vector3(Mathf.Sin(t * 31f) * 0.006f, 0f, 0f);
                // A gentle head sway keeps the cast alive while you think.
                rig.Head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 3f, Mathf.Sin(t * 0.45f) * 6f, Mathf.Sin(t * 0.9f) * 2f);
            }

            if (Time.time > blinkAt)
            {
                blinkAt = Time.time + Random.Range(2.5f, 5f);
                if (face == Face.Normal) StartCoroutine(Blink());
            }
        }

        IEnumerator Blink()
        {
            ShowFace(Face.Blink);
            yield return Anim.Wait(0.11f);
            if (face == Face.Normal) ShowFace(Face.Normal);
        }

        void ShowFace(Face shown)
        {
            if (rig.Eyes != null) SimpleCharacter.Show(rig, shown);
            else Mats.SetTexture(rig.Face, FacePainter.Get(rig.Spec.Id, rig.Spec.Face, shown));
        }

        /// <summary>Shows an expression for a while, then goes back to the resting face.</summary>
        public void Express(Face expression, float seconds)
        {
            if (faceRoutine != null) StopCoroutine(faceRoutine);
            faceRoutine = StartCoroutine(Expressing(expression, seconds));
        }

        IEnumerator Expressing(Face expression, float seconds)
        {
            face = expression;
            ShowFace(expression);
            yield return Anim.Wait(seconds);
            face = Face.Normal;
            ShowFace(Face.Normal);
            faceRoutine = null;
        }

        // ---------------------------------------------------------------- Placement

        public void PlaceAt(int seat)
        {
            Seat = seat;
            transform.position = Compartment.SeatPoint(seat);
            transform.rotation = Compartment.Facing(seat);
        }

        /// <summary>Hops over to a seat.</summary>
        public void MoveTo(int seat, float delay = 0f)
        {
            Seat = seat;
            if (moving != null) StopCoroutine(moving);
            moving = StartCoroutine(Hop(seat, delay));
        }

        IEnumerator Hop(int seat, float delay)
        {
            if (delay > 0f) yield return Anim.Wait(delay);
            var start = transform.position;
            var startTurn = transform.rotation;
            var end = Compartment.SeatPoint(seat);
            var endTurn = Compartment.Facing(seat);
            yield return Anim.Over(MoveSeconds, t =>
            {
                float e = Anim.InOut(t);
                transform.position = Anim.Arc(start, end, MoveLift, e);
                transform.rotation = Quaternion.Slerp(startTurn, endTurn, e);
            });
            moving = null;
            yield return Squash(0.18f, 0.16f);
        }

        /// <summary>While dragged: lifted, legs swinging, following the pointer.</summary>
        public void SetLifted(bool on)
        {
            lifted = on;
            if (moving != null) { StopCoroutine(moving); moving = null; }
            rig.Pose.localRotation = BaseTurn;
            rig.Pose.localScale = Vector3.one * rig.Scale;
            if (on) Express(Face.Shock, 0.6f);
        }

        public void DragTo(Vector3 point)
        {
            transform.position = Vector3.Lerp(transform.position, point, 1f - Mathf.Exp(-18f * Time.deltaTime));
            float sway = Mathf.Sin(Time.time * 9f) * 8f;
            rig.Pose.localRotation = Quaternion.Euler(0f, 0f, sway);
        }

        // ---------------------------------------------------------------- Reactions

        public IEnumerator Squash(float seconds, float amount)
        {
            var baseScale = Vector3.one * rig.Scale;
            yield return Anim.Over(seconds, t =>
            {
                float s = Anim.Hump(t) * amount;
                rig.Pose.localScale = new Vector3(baseScale.x * (1f + s), baseScale.y * (1f - s), baseScale.z * (1f + s));
            });
            rig.Pose.localScale = baseScale;
        }

        public IEnumerator Jump(float height = 0.25f, float seconds = 0.35f)
        {
            Busy = true;
            yield return Anim.Over(seconds, t => rig.Pose.localPosition = Vector3.up * (height * Anim.Hump(t)));
            rig.Pose.localPosition = Vector3.zero;
            Busy = false;
        }

        public IEnumerator Cheer()
        {
            Express(Face.Happy, 2.5f);
            StartCoroutine(Arms(-150f, 0.2f));
            yield return Jump(0.22f, 0.3f);
            yield return Jump(0.16f, 0.26f);
            yield return Arms(0f, 0.2f);
        }

        public IEnumerator Arms(float angle, float seconds)
        {
            var from = rig.ArmLeft.localRotation;
            var to = Quaternion.Euler(angle, 0f, 0f);
            yield return Anim.Over(seconds, t =>
            {
                rig.ArmLeft.localRotation = Quaternion.Slerp(from, to, Anim.Out(t));
                rig.ArmRight.localRotation = rig.ArmLeft.localRotation;
            });
        }

        public IEnumerator Shiver(float seconds, Color tint)
        {
            Busy = true;
            if (face == Face.Normal) Express(Face.Sad, seconds);
            yield return Anim.Over(seconds, t =>
            {
                rig.Pose.localPosition = new Vector3(Mathf.Sin(Time.time * 70f) * 0.03f, 0f, 0f);
                Tint(tint, Mathf.Min(1f, t * 3f) * 0.45f);
            });
            rig.Pose.localPosition = Vector3.zero;
            Busy = false;
        }

        /// <summary>Knocked on the head: squashed flat with stars circling.</summary>
        public IEnumerator Bonk()
        {
            Busy = true;
            Express(Face.Dizzy, 2.2f);
            StartCoroutine(Stars(1.6f));
            yield return Squash(0.35f, 0.38f);
            yield return Anim.Over(0.6f, t => rig.Head.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 20f) * 14f * (1f - t)));
            rig.Head.localRotation = Quaternion.identity;
            Busy = false;
        }

        IEnumerator Stars(float seconds)
        {
            var ring = Make.Node("Stars", rig.Head, new Vector3(0f, rig.HeadRadius * 1.55f, 0f));
            var gold = Mats.Glow(new Color(1.4f, 1.1f, 0.3f));
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                Make.Ball(ring, new Vector3(Mathf.Cos(a) * 0.26f, 0f, Mathf.Sin(a) * 0.26f), 0.08f, gold, false);
            }
            yield return Anim.Over(seconds, t => { if (ring != null) ring.localRotation = Quaternion.Euler(0f, t * 720f, 0f); });
            if (ring != null) Destroy(ring.gameObject);
        }

        /// <summary>Ducks down and springs back up, like a sneeze.</summary>
        public IEnumerator Duck()
        {
            Busy = true;
            Express(Face.Pain, 0.7f);
            yield return Anim.Over(0.12f, t => rig.Head.localRotation = Quaternion.Euler(40f * t, 0f, 0f));
            yield return Squash(0.3f, 0.32f);
            yield return Anim.Over(0.2f, t => rig.Head.localRotation = Quaternion.Euler(40f * (1f - t), 0f, 0f));
            Busy = false;
        }

        /// <summary>Leans towards a point, used for companions and comforting.</summary>
        public IEnumerator Lean(Vector3 toward, float degrees, float seconds)
        {
            var local = transform.InverseTransformPoint(toward);
            float sign = local.x > 0f ? -1f : 1f;
            var from = rig.Pose.localRotation;
            var to = BaseTurn * Quaternion.Euler(0f, 0f, sign * degrees);
            if (degrees > 0f && face == Face.Normal) Express(Face.Happy, 1.6f);
            yield return Anim.Over(seconds, t => rig.Pose.localRotation = Quaternion.Slerp(from, to, Anim.Out(t)));
        }

        public IEnumerator Droop(float seconds)
        {
            Express(Face.Sad, 4f);
            headHeld = true;
            yield return Anim.Over(seconds, t => rig.Head.localRotation = Quaternion.Euler(25f * Anim.Out(t), 0f, 0f));
        }

        public void Tint(Color color, float amount)
        {
            Mats.SetColor(rig.Skin, Color.Lerp(skinColor, color, amount));
            Mats.SetColor(rig.Face, Color.Lerp(Color.white, color, amount));
            Mats.SetColor(rig.Top, Color.Lerp(topColor, color, amount));
            Mats.SetColor(rig.Bottom, Color.Lerp(bottomColor, color, amount));
        }

        /// <summary>Back to normal after the trip.</summary>
        public void Recover()
        {
            StopAllCoroutines();
            faceRoutine = null;
            moving = null;
            Busy = false;
            headHeld = false;
            face = Face.Normal;
            ShowFace(Face.Normal);
            Tint(Color.white, 0f);
            rig.Pose.localPosition = Vector3.zero;
            rig.Pose.localScale = Vector3.one * rig.Scale;
            rig.Pose.localRotation = BaseTurn;
            rig.Head.localRotation = Quaternion.identity;
            rig.ArmLeft.localRotation = Quaternion.identity;
            rig.ArmRight.localRotation = Quaternion.identity;
            var stars = rig.Head.Find("Stars");
            if (stars != null) Destroy(stars.gameObject);
            transform.position = Compartment.SeatPoint(Seat);
            transform.rotation = Compartment.Facing(Seat);
        }

        public void Highlight(bool on) => Tint(Color.white, on ? 0.22f : 0f);
    }
}
