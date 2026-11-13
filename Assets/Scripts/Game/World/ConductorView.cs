using System.Collections;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>The conductor who walks down the corridor to check tickets.</summary>
    public sealed class ConductorView : MonoBehaviour
    {
        const float DoorZ = -2.0f;
        const float Offstage = 4.6f;
        const float WalkSeconds = 1.5f;

        CharacterRig rig;

        public static ConductorView Create(Transform parent)
        {
            var view = new GameObject("Conductor").AddComponent<ConductorView>();
            view.transform.SetParent(parent, false);
            view.rig = CharacterBuilder.Build(view.transform, Cast.For("conductor"), Kind.Adult, standing: true);
            view.rig.Pose.localPosition = Vector3.up * view.rig.HipHeight;
            view.gameObject.SetActive(false);
            return view;
        }

        /// <summary>A spot above the conductor's cap, for speech pops.</summary>
        public Vector3 Above => transform.position + Vector3.up * (rig.HipHeight + rig.HeadY + rig.HeadRadius * 1.6f + 0.25f);

        public IEnumerator WalkIn()
        {
            gameObject.SetActive(true);
            yield return Walk(new Vector3(-Offstage, 0f, DoorZ), new Vector3(-0.15f, 0f, DoorZ));
            yield return Turn(Quaternion.LookRotation(Vector3.forward));
        }

        public IEnumerator WalkOut()
        {
            rig.Head.localRotation = Quaternion.identity;
            yield return Walk(transform.position, new Vector3(Offstage, 0f, DoorZ));
            gameObject.SetActive(false);
        }

        public void LookAt(Vector3 point)
        {
            var local = transform.InverseTransformPoint(point) - Vector3.up * (rig.HipHeight + rig.HeadY);
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -70f, 70f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -10f, 30f);
            StartCoroutine(TurnHead(Quaternion.Euler(pitch, yaw, 0f)));
        }

        IEnumerator TurnHead(Quaternion to)
        {
            var from = rig.Head.localRotation;
            yield return Anim.Over(0.2f, t => rig.Head.localRotation = Quaternion.Slerp(from, to, Anim.Out(t)));
        }

        IEnumerator Turn(Quaternion to)
        {
            var from = transform.rotation;
            yield return Anim.Over(0.25f, t => transform.rotation = Quaternion.Slerp(from, to, Anim.InOut(t)));
        }

        IEnumerator Walk(Vector3 from, Vector3 to)
        {
            transform.rotation = Quaternion.LookRotation((to - from).normalized);
            float seconds = WalkSeconds * Vector3.Distance(from, to) / Offstage;
            yield return Anim.Over(seconds, t =>
            {
                transform.position = Vector3.Lerp(from, to, t);
                float stride = Mathf.Sin(t * seconds * 9f);
                rig.LegLeft.localRotation = Quaternion.Euler(stride * 24f, 0f, 0f);
                rig.LegRight.localRotation = Quaternion.Euler(-stride * 24f, 0f, 0f);
                rig.ArmLeft.localRotation = Quaternion.Euler(-stride * 18f, 0f, 0f);
                rig.ArmRight.localRotation = Quaternion.Euler(stride * 18f, 0f, 0f);
                rig.Pose.localPosition = Vector3.up * (rig.HipHeight + Mathf.Abs(stride) * 0.025f);
            });
            rig.LegLeft.localRotation = rig.LegRight.localRotation = Quaternion.identity;
            rig.ArmLeft.localRotation = rig.ArmRight.localRotation = Quaternion.identity;
            rig.Pose.localPosition = Vector3.up * rig.HipHeight;
        }
    }
}
