using NightHaul.Core;
using UnityEngine;
using UnityEngine.AI;

namespace NightHaul.Game
{
    /// <summary>
    /// A kuntilanak who isn't there. She stands at the far end of what you can see, watches you for a moment,
    /// and is gone when the light comes back. She has no senses and touches nobody.
    /// </summary>
    public sealed class Apparition : MonoBehaviour
    {
        const float Nearest = 5f;
        const float Farthest = 9.5f;
        const float LeavesAt = 3.6f;
        const float LongestStay = 2.4f;
        const float Blackout = 0.16f;

        GameSession session;
        FlashlightBeam beam;
        GhostAgent ghost;
        GhostFigure figure;
        float leaveAt;
        float goneAt;

        public bool IsShowing => ghost.gameObject.activeSelf;

        public static Apparition Create(GameSession session, GameObject ghostPrefab)
        {
            var apparition = new GameObject("Apparition").AddComponent<Apparition>();
            apparition.session = session;
            apparition.beam = session.LocalController.GetComponentInChildren<FlashlightBeam>(true);
            var body = Instantiate(ghostPrefab, apparition.transform);
            body.GetComponent<NavMeshAgent>().enabled = false;
            apparition.ghost = body.GetComponent<GhostAgent>();
            apparition.ghost.enabled = false;
            apparition.figure = body.GetComponentInChildren<GhostFigure>();
            body.SetActive(false);
            return apparition;
        }

        /// <summary>False if there is nowhere in view for her to stand.</summary>
        public bool TryAppear()
        {
            const int Tries = 40;
            var eye = session.LocalController.View.transform;
            for (int i = 0; i < Tries; i++)
            {
                var way = Quaternion.Euler(0f, eye.eulerAngles.y + Random.Range(-20f, 20f), 0f) * Vector3.forward;
                var spot = session.LocalPlayer.transform.position + way * Random.Range(Nearest, Farthest);
                if (NavMesh.SamplePosition(spot, out var floor, 0.5f, NavMesh.AllAreas) && CanStandAt(floor.position, eye.position))
                {
                    Show(floor.position, eye.position);
                    return true;
                }
            }
            return false;
        }

        static bool CanStandAt(Vector3 floor, Vector3 eye) =>
            HousePlan.IsInside(floor)
            && Vector3.Distance(floor, eye) > Nearest - 0.5f
            && IsInPlainSight(floor, eye);

        /// <summary>Head, waist and both shoulders. Half hidden behind a door frame she would only look like a mistake.</summary>
        static bool IsInPlainSight(Vector3 floor, Vector3 eye)
        {
            var side = Vector3.Cross(Vector3.up, (floor - eye).Flat().normalized) * 0.4f;
            foreach (var part in new[] { Vector3.up * 1.6f, Vector3.up * 0.7f, Vector3.up * 1.2f + side, Vector3.up * 1.2f - side })
            {
                if (Physics.Linecast(eye, floor + part, GameLayers.SightBlockers, QueryTriggerInteraction.Ignore))
                {
                    return false;
                }
            }
            return true;
        }

        void Show(Vector3 floor, Vector3 eye)
        {
            ghost.transform.SetPositionAndRotation(floor, Quaternion.LookRotation((eye - floor).Flat()));
            ghost.Wear((GhostKind)Random.Range(0, GhostKinds.Count));
            ghost.gameObject.SetActive(true);
            leaveAt = Time.time + LongestStay;
            goneAt = float.MaxValue;
        }

        void Update()
        {
            if (!IsShowing)
            {
                return;
            }
            var eye = session.LocalController.View.transform.position;
            figure.LookAt(eye);
            figure.Animate(GhostState.Patrol, Time.deltaTime);
            bool tooClose = Vector3.Distance(eye, ghost.transform.position) < LeavesAt;
            if (goneAt == float.MaxValue && (tooClose || Time.time >= leaveAt || !session.Round.IsPlaying))
            {
                // The lights drop first, so you never see her go.
                beam.Drop(Blackout * 2f);
                LightFlicker.Fail(Blackout * 2f);
                goneAt = Time.time + Blackout;
            }
            if (Time.time >= goneAt)
            {
                ghost.gameObject.SetActive(false);
            }
        }
    }
}
