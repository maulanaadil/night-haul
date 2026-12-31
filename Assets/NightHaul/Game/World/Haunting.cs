using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NightHaul.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NightHaul.Game
{
    /// <summary>
    /// Makes the house act up around the local player: steps overhead, knocks, whispers, lights that die, a figure that vanishes.
    /// None of it is a ghost, so it can't hurt anyone and ghosts don't hear it. It keeps quiet while a real one is close,
    /// so that what you hear then is always her.
    /// </summary>
    public sealed class Haunting : MonoBehaviour
    {
        const float QuietAbove = 0.2f;
        const float FirstPause = 11f;
        const float TryAgain = 4f;

        readonly HauntDeck deck = new HauntDeck(System.Environment.TickCount);
        readonly List<Haunt> possible = new List<Haunt>();
        GameSession session;
        Apparition figure;
        FlashlightBeam beam;
        float next;

        public Apparition Figure => figure;

        public static Haunting Create(GameSession session, GameObject ghostPrefab)
        {
            var haunting = session.gameObject.AddComponent<Haunting>();
            haunting.session = session;
            haunting.figure = Apparition.Create(session, ghostPrefab);
            haunting.beam = session.LocalController.GetComponentInChildren<FlashlightBeam>(true);
            haunting.next = Time.time + FirstPause;
            return haunting;
        }

        void Update()
        {
            if (!session.Round.IsPlaying || session.LocalPlayer.IsDead || Time.time < next)
            {
                return;
            }
            var haunt = deck.Draw(PossibleNow());
            bool happened = haunt.HasValue && Play(haunt.Value);
            float progress = 1f - session.Round.TimeRemaining / session.Round.Config.DurationSeconds;
            next = Time.time + (happened ? deck.SecondsUntilNext(progress) : TryAgain);
        }

        List<Haunt> PossibleNow()
        {
            possible.Clear();
            var player = session.LocalPlayer;
            if (!HousePlan.IsInside(player.transform.position) || session.Danger.Level > QuietAbove)
            {
                return possible;
            }
            possible.Add(Haunt.StepsAbove);
            possible.Add(Haunt.Knocking);
            possible.Add(Haunt.Fall);
            if (!player.IsHidden)
            {
                possible.Add(Haunt.Whisper);
                possible.Add(Haunt.LightsOut);
                possible.Add(Haunt.Figure);
            }
            return possible;
        }

        /// <summary>Does one thing now. False if there was no good place for it.</summary>
        public bool Play(Haunt haunt)
        {
            var audio = session.Audio;
            var ears = session.LocalController.View.transform;
            switch (haunt)
            {
                case Haunt.StepsAbove:
                    StartCoroutine(RunAcross(ears.position));
                    return true;
                case Haunt.Knocking:
                    SoundBank.PlayAt(Any(audio.Knocks), NearestWall(ears.position), 0.85f, Random.Range(0.92f, 1.04f), 16f);
                    return true;
                case Haunt.Fall:
                    SoundBank.PlayAt(Any(audio.Falls), AnotherRoom(ears.position), 1f, Random.Range(0.9f, 1.05f), 28f);
                    return true;
                case Haunt.Whisper:
                    var behind = ears.position - ears.forward * 0.6f + ears.right * (Random.value < 0.5f ? -0.35f : 0.35f);
                    SoundBank.PlayAt(Any(audio.Whispers), behind, 0.9f, Random.Range(0.94f, 1.02f), 5f);
                    return true;
                case Haunt.LightsOut:
                    float dark = Random.Range(3.5f, 7f);
                    LightFlicker.Fail(dark);
                    beam.Falter(1.3f);
                    return true;
                default:
                    return figure.TryAppear();
            }
        }

        /// <summary>Quick steps over the ceiling, from one side of you to the other.</summary>
        IEnumerator RunAcross(Vector3 below)
        {
            const float BetweenSteps = 0.29f;
            const float Stride = 1.1f;
            int steps = Random.Range(6, 10);
            float ceiling = (Mathf.Floor(below.y / HousePlan.StoreyHeight) + 1f) * HousePlan.StoreyHeight;
            var circle = Random.insideUnitCircle.normalized;
            var way = new Vector3(circle.x, 0f, circle.y) * Stride;
            var from = new Vector3(below.x, ceiling, below.z) - way * (steps * 0.5f);
            for (int i = 0; i < steps; i++)
            {
                SoundBank.PlayAt(Any(session.Audio.StepsRunning), from + way * i, 0.75f, Random.Range(0.72f, 0.8f), 12f);
                yield return new WaitForSeconds(BetweenSteps * Random.Range(0.9f, 1.1f));
            }
        }

        static T Any<T>(IReadOnlyList<T> choices) => choices[Random.Range(0, choices.Count)];

        static HousePlan.Room RoomAt(Vector3 place) =>
            HousePlan.Rooms.OrderBy(r => Mathf.Abs(r.Y + 1f - place.y) * 10f + Vector2.Distance(r.Floor.center, new Vector2(place.x, place.z)) - (r.Floor.Contains(new Vector2(place.x, place.z)) ? 9f : 0f)).First();

        static Vector3 NearestWall(Vector3 from)
        {
            var floor = RoomAt(from).Floor;
            var walls = new[]
            {
                new Vector3(floor.xMin, from.y, from.z), new Vector3(floor.xMax, from.y, from.z),
                new Vector3(from.x, from.y, floor.yMin), new Vector3(from.x, from.y, floor.yMax),
            };
            return walls.OrderBy(wall => Vector3.Distance(wall, from)).First();
        }

        static Vector3 AnotherRoom(Vector3 from)
        {
            const float TooClose = 4f;
            const float TooFar = 13f;
            var centres = HousePlan.Rooms.Select(r => new Vector3(r.Floor.center.x, r.Y + 0.4f, r.Floor.center.y)).ToList();
            return Any(centres.Where(c => Vector3.Distance(c, from) > TooClose && Vector3.Distance(c, from) < TooFar).ToList());
        }
    }
}
