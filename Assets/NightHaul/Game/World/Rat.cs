using UnityEngine;
using UnityEngine.AI;
using static NightHaul.Game.HouseParts;

namespace NightHaul.Game
{
    /// <summary>A rat that keeps to the walls and bolts when someone comes near. Nothing can touch it, and ghosts ignore it.</summary>
    public sealed class Rat : MonoBehaviour
    {
        const float ScaredFrom = 3f;
        const float Speed = 3.4f;
        const float TurnSpeed = 14f;
        const float BetweenPatters = 0.085f;

        NavMeshPath path;
        int corner;
        float nextErrand;
        float nextPatter;

        public bool IsRunning { get; private set; }

        /// <summary>About as long as a hand, nose towards +Z.</summary>
        public static void Build(Transform parent, HousePalette p, Vector3 place, float yaw)
        {
            var rat = Group(parent, "Rat", place, yaw);
            var lying = Quaternion.Euler(90f, 0f, 0f);
            var body = Round(rat, "Body", new Vector3(0f, 0.035f, -0.09f), p.Fur,
                new Vector2(0f, 0f), new Vector2(0.022f, 0.008f), new Vector2(0.038f, 0.04f), new Vector2(0.036f, 0.08f), new Vector2(0.026f, 0.12f),
                new Vector2(0.021f, 0.145f), new Vector2(0.012f, 0.175f), new Vector2(0.004f, 0.19f), new Vector2(0f, 0.192f));
            body.transform.localRotation = lying;
            var tail = Round(rat, "Tail", new Vector3(0f, 0.022f, -0.085f), p.Leaf, new Vector2(0.006f, 0f), new Vector2(0.004f, 0.09f), new Vector2(0.001f, 0.19f));
            tail.transform.localRotation = Quaternion.Euler(-96f, 8f, 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                Round(rat, "Ear", new Vector3(side * 0.017f, 0.05f, 0.04f), p.Fur, new Vector2(0.004f, 0f), new Vector2(0.011f, 0.01f), new Vector2(0f, 0.02f));
                Round(rat, "Foot", new Vector3(side * 0.024f, 0f, 0.03f), p.Leaf, new Vector2(0.008f, 0f), new Vector2(0.006f, 0.014f));
                Round(rat, "Foot", new Vector3(side * 0.028f, 0f, -0.05f), p.Leaf, new Vector2(0.01f, 0f), new Vector2(0.007f, 0.016f));
            }
            rat.gameObject.AddComponent<Rat>();
        }

        void Awake()
        {
            path = new NavMeshPath();
            nextErrand = Random.Range(3f, 12f) + Time.time;
        }

        void Update()
        {
            var session = GameSession.Current;
            if (session == null || !GameSession.Haunted || !session.Round.IsPlaying)
            {
                return;
            }
            if (IsRunning)
            {
                Run(session);
                return;
            }
            var player = session.LocalPlayer.transform.position;
            var apart = player - transform.position;
            bool scared = Mathf.Abs(apart.y) < 1.5f && apart.Flat().magnitude < ScaredFrom;
            if (scared || Time.time >= nextErrand)
            {
                nextErrand = Time.time + (scared ? 0.3f : Random.Range(7f, 22f));
                Bolt(session, player, scared);
            }
        }

        void Bolt(GameSession session, Vector3 player, bool scared)
        {
            // It waits under furniture and against walls, a little outside the area people can walk in.
            const float WayOut = 1.8f;
            const int Tries = 5;
            if (!NavMesh.SamplePosition(transform.position, out var start, WayOut, NavMesh.AllAreas))
            {
                return;
            }
            for (int i = 0; i < Tries && !IsRunning; i++)
            {
                var goal = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(2.5f, 6f);
                IsRunning = NavMesh.FindClosestEdge(goal, out var wall, NavMesh.AllAreas)
                    && Mathf.Abs(wall.position.y - transform.position.y) < 0.5f
                    && HousePlan.IsInside(wall.position)
                    && Vector3.Distance(wall.position, player) > ScaredFrom + 0.5f
                    && NavMesh.CalculatePath(start.position, wall.position, NavMesh.AllAreas, path)
                    && path.status == NavMeshPathStatus.PathComplete;
            }
            if (!IsRunning)
            {
                return;
            }
            corner = 0;
            if (scared && Random.value < 0.6f)
            {
                var squeaks = session.Audio.Rats;
                SoundBank.PlayAt(squeaks[Random.Range(0, squeaks.Length)], transform.position, 0.6f, Random.Range(1f, 1.15f), 9f);
            }
        }

        void Run(GameSession session)
        {
            // The nav mesh floats a little above the floor; the rat does not.
            var goal = path.corners[corner];
            goal.y = transform.position.y;
            var way = goal - transform.position;
            transform.position = Vector3.MoveTowards(transform.position, goal, Speed * Time.deltaTime);
            if (way.Flat().sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way.Flat()), 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
            }
            if (Time.time >= nextPatter)
            {
                nextPatter = Time.time + BetweenPatters;
                var claws = session.Audio.StepsGarden;
                SoundBank.PlayAt(claws[Random.Range(0, claws.Length)], transform.position, 0.16f, Random.Range(1.9f, 2.3f), 7f);
            }
            if (transform.position == goal && ++corner >= path.corners.Length)
            {
                IsRunning = false;
            }
        }
    }
}
