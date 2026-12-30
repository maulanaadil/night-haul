using NightHaul.Core;
using UnityEngine;

namespace NightHaul.Game
{
    /// <summary>
    /// Poses the kuntilanak. She drifts with limp arms and a tilted head that jerks now and then, and turns her face to
    /// whatever has her attention. Searching, she feels ahead with her hands; in a chase she leans in with her arms
    /// reaching out and her jaw dropped.
    /// </summary>
    public sealed class GhostFigure : MonoBehaviour
    {
        const float HoverHeight = 0.09f;

        // How far her neck lets her turn her face, in degrees.
        const float MostTurn = 75f;
        const float MostNod = 35f;

        [SerializeField] Transform spine, neck, head, jaw, hairTips, skirtTop, skirtHem;
        [SerializeField] Transform[] arms;

        Quaternion[] armRest;
        Vector3[] armAxis;
        Quaternion spineRest, neckRest, headRest, jawRest, hairRest, skirtTopRest, skirtHemRest;
        float fury;
        float alarm;
        float trail;
        float grope;
        float lean;
        float lastYaw;
        Vector3? interest;
        Vector2 gaze;
        Vector3 jerk;
        float nextJerk;
        Vector3 lastPosition;

        /// <summary>Arms are given as upper arm, forearm, hand for the left side, then the right.</summary>
        public void Configure(Transform spineBone, Transform neckBone, Transform headBone, Transform jawBone, Transform hair,
            Transform skirtUpper, Transform skirtLower, Transform[] armBones)
        {
            spine = spineBone;
            neck = neckBone;
            head = headBone;
            jaw = jawBone;
            hairTips = hair;
            skirtTop = skirtUpper;
            skirtHem = skirtLower;
            arms = armBones;
        }

        void Awake() => Prepare();

        void Prepare()
        {
            armRest = new Quaternion[arms.Length];
            armAxis = new Vector3[arms.Length];
            for (int i = 0; i < arms.Length; i++)
            {
                armRest[i] = Local(arms[i]);
                var tip = i % 3 < 2 ? arms[i + 1].position : arms[i].position + (arms[i].position - arms[i - 1].position);
                armAxis[i] = transform.InverseTransformDirection(tip - arms[i].position).normalized;
            }
            spineRest = Local(spine);
            neckRest = Local(neck);
            headRest = Local(head);
            jawRest = Local(jaw);
            hairRest = Local(hairTips);
            skirtTopRest = Local(skirtTop);
            skirtHemRest = Local(skirtHem);
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;
        }

        Quaternion Local(Transform bone) => Quaternion.Inverse(transform.rotation) * bone.rotation;

        /// <summary>What she turns her face to; null lets it wander.</summary>
        public void LookAt(Vector3? place) => interest = place;

        public void Animate(GhostState state, float delta)
        {
            float time = Time.time;
            fury = Mathf.MoveTowards(fury, state == GhostState.Chase ? 1f : 0f, delta * 3.5f);
            alarm = Mathf.MoveTowards(alarm, state == GhostState.Patrol ? 0f : 1f, delta * 2.5f);
            grope = Mathf.MoveTowards(grope, state == GhostState.Search ? 1f : 0f, delta * 1.2f);
            float speed = delta > 0f ? (transform.position - lastPosition).Flat().magnitude / delta : 0f;
            lastPosition = transform.position;
            trail = Mathf.Lerp(trail, Mathf.Clamp(speed * 7f, 0f, 24f), 1f - Mathf.Exp(-4f * delta));
            Lean(delta);
            Jerk(state, time, delta);
            Gaze(time, delta);
            transform.localPosition = Vector3.up * (HoverHeight + Mathf.Sin(time * 1.7f) * 0.045f);
            Pose(fury, alarm, trail, time);
        }

        /// <summary>She leans into a turn.</summary>
        void Lean(float delta)
        {
            float yaw = transform.eulerAngles.y;
            float rate = delta > 0f ? Mathf.DeltaAngle(lastYaw, yaw) / delta : 0f;
            lastYaw = yaw;
            lean = Mathf.Lerp(lean, Mathf.Clamp(-rate * 0.05f, -9f, 9f), 1f - Mathf.Exp(-5f * delta));
        }

        /// <summary>Every few seconds her head snaps to one side and creeps back.</summary>
        void Jerk(GhostState state, float time, float delta)
        {
            jerk = Vector3.Lerp(jerk, Vector3.zero, 1f - Mathf.Exp(-3.5f * delta));
            if (time < nextJerk)
            {
                return;
            }
            bool calm = state == GhostState.Patrol;
            nextJerk = time + (calm ? Random.Range(3f, 9f) : Random.Range(0.8f, 2.6f));
            float side = Random.value < 0.5f ? -1f : 1f;
            jerk = new Vector3(Random.Range(-8f, 6f), side * Random.Range(6f, 22f), side * Random.Range(8f, 24f));
        }

        void Gaze(float time, float delta)
        {
            // With nothing to look at, her face drifts from side to side.
            var goal = new Vector2((Mathf.PerlinNoise(time * 0.22f, 3f) - 0.5f) * 90f, 0f);
            if (interest is Vector3 place)
            {
                var to = transform.InverseTransformPoint(place) - transform.InverseTransformPoint(head.position);
                float turn = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                float nod = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                goal = new Vector2(Mathf.Clamp(turn, -MostTurn, MostTurn), Mathf.Clamp(nod, -MostNod, MostNod));
            }
            gaze = Vector2.Lerp(gaze, goal, 1f - Mathf.Exp(-(interest.HasValue ? 7f : 1.5f) * delta));
        }

        /// <summary>Sets the pose directly; the editor's preview uses this too.</summary>
        public void Pose(float rage, float notice, float drag, float time)
        {
            if (armRest == null)
            {
                Prepare();
            }
            float sway = Mathf.Sin(time * 1.1f);
            float shake = Mathf.Sin(time * 31f) * rage;
            Turn(spine, spineRest, new Vector3(3f + rage * 13f + grope * 5f, gaze.x * 0.15f, sway * 1.5f + lean));
            Turn(neck, neckRest, new Vector3(12f - rage * 6f + gaze.y * 0.4f, gaze.x * 0.5f, 5f + sway * 2f + lean));
            var nod = new Vector3(Mathf.Lerp(15f, -4f, Mathf.Max(rage, notice * 0.7f)) + gaze.y, gaze.x + shake * 1.5f, Mathf.Lerp(15f, 6f, rage) + sway * 3f + shake * 2f) + jerk;
            Turn(head, headRest, nod);
            jaw.rotation = transform.rotation * Quaternion.Euler(nod) * Quaternion.Euler(Mathf.Lerp(3f, 25f, rage), 0f, 0f) * jawRest;
            Turn(hairTips, hairRest, new Vector3(-drag * 0.5f + sway * 2f, gaze.x * 0.7f, sway * 2.5f));
            Turn(skirtTop, skirtTopRest, new Vector3(drag * 0.6f + sway, 0f, Mathf.Sin(time * 1.4f) * 1.5f));
            Turn(skirtHem, skirtHemRest, new Vector3(drag * 1.4f + sway * 2f, 0f, Mathf.Sin(time * 1.4f - 0.8f) * 3f));
            for (int side = 0; side < 2; side++)
            {
                float outward = side == 0 ? -1f : 1f;
                float reach = Mathf.Sin(time * 5f + side * 2.4f) * 0.08f;
                // Searching, one hand after the other feels the air in front of her.
                float raised = Mathf.Max(rage, grope * (0.36f + 0.16f * Mathf.Sin(time * 1.3f + side * Mathf.PI)));
                Aim(side * 3, new Vector3(outward * 0.24f, -1f, 0.05f), new Vector3(outward * 0.26f, -0.12f + reach, 1f), raised);
                Aim(side * 3 + 1, new Vector3(outward * 0.1f, -1f, 0.2f), new Vector3(-outward * 0.1f, 0.16f + reach, 1f), raised);
                Aim(side * 3 + 2, new Vector3(outward * 0.02f, -1f, 0.12f), new Vector3(-outward * 0.05f, 0.3f - reach, 1f), raised);
            }
        }

        void Turn(Transform bone, Quaternion rest, Vector3 angles) =>
            bone.rotation = transform.rotation * Quaternion.Euler(angles) * rest;

        void Aim(int bone, Vector3 limp, Vector3 reaching, float raised)
        {
            var direction = Vector3.Slerp(limp.normalized, reaching.normalized, raised);
            arms[bone].rotation = transform.rotation * Quaternion.FromToRotation(armAxis[bone], direction) * armRest[bone];
        }
    }
}
