using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NightHaul.Core;
using NUnit.Framework;

namespace NightHaul.Tests
{
    public class GhostBrainTests
    {
        const float Dt = 0.1f;
        static readonly Vector3 Origin = Vector3.Zero;

        static GhostBrain NewBrain(GhostTuning tuning = null)
        {
            var points = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(10, 0, 10) };
            return new GhostBrain(points, tuning ?? new GhostTuning(), seed: 7);
        }

        static GhostPercept Nothing() => GhostPercept.Empty(Origin, Dt);

        static GhostPercept Seeing(int id, Vector3 where)
        {
            var p = Nothing();
            p.VisibleTargetId = id;
            p.VisibleTargetPosition = where;
            return p;
        }

        static GhostPercept Hearing(Vector3 where)
        {
            var p = Nothing();
            p.HeardNoise = true;
            p.NoisePosition = where;
            return p;
        }

        static void Run(GhostBrain brain, GhostPercept percept, float seconds)
        {
            for (float t = 0; t < seconds; t += percept.DeltaTime)
            {
                brain.Tick(percept);
            }
        }

        [Test]
        public void Starts_patrolling_toward_a_patrol_point()
        {
            var brain = NewBrain();
            var intent = brain.Tick(Nothing());
            Assert.AreEqual(GhostState.Patrol, intent.State);
            Assert.IsTrue(intent.HasDestination);
            Assert.AreEqual(brain.Tuning.PatrolSpeed, intent.Speed);
        }

        /// <summary>Stands her on a spot until she wants to go somewhere else.</summary>
        static Vector3 NextStop(GhostBrain brain, Vector3 at)
        {
            var there = GhostPercept.Empty(at, Dt);
            there.ReachedDestination = true;
            for (int i = 0; i < 100; i++)
            {
                var intent = brain.Tick(there);
                if (intent.HasDestination && intent.Destination != at)
                {
                    return intent.Destination;
                }
            }
            Assert.Fail("She never moved on.");
            return at;
        }

        /// <summary>She arrives and starts to look around a place.</summary>
        static void SendTo(GhostBrain brain, Vector3 from, Vector3 where)
        {
            brain.Arrive(where, 0f);
            Run(brain, GhostPercept.Empty(from, Dt), brain.Tuning.NoticeSeconds + Dt);
            Assert.AreEqual(GhostState.Search, brain.State);
        }

        /// <summary>Lets her walk where she wants to, and lists what she stood still to look at.</summary>
        static List<Vector3> WalkAndWatch(GhostBrain brain, Vector3 from, float seconds)
        {
            var stares = new List<Vector3>();
            var at = from;
            for (float t = 0; t < seconds; t += Dt)
            {
                var intent = brain.Tick(GhostPercept.Empty(at, Dt));
                if (intent.HasDestination)
                {
                    var way = intent.Destination - at;
                    at += way.Length() <= intent.Speed * Dt ? way : Vector3.Normalize(way) * intent.Speed * Dt;
                }
                else if (intent.State == GhostState.Search && (stares.Count == 0 || stares[stares.Count - 1] != intent.LookTarget))
                {
                    stares.Add(intent.LookTarget);
                }
            }
            return stares;
        }

        [Test]
        public void A_patrol_point_one_floor_up_is_not_reached_from_below()
        {
            var above = new Vector3(0, 3, 0);
            var brain = new GhostBrain(new[] { above, above }, new GhostTuning(), seed: 1);
            var elsewhere = new GhostBrain(new[] { above, new Vector3(9, 3, 0) }, new GhostTuning(), seed: 1);
            var first = elsewhere.Tick(Nothing()).Destination;
            Run(elsewhere, Nothing(), 3f);
            Assert.AreEqual(first, elsewhere.Tick(Nothing()).Destination, "It keeps walking there until it is on that floor.");
            Assert.AreEqual(above, brain.Tick(Nothing()).Destination);
        }

        [Test]
        public void After_a_search_it_picks_up_the_patrol_on_its_own_floor()
        {
            var points = new[] { new Vector3(0, 3, 0), new Vector3(6, 0, 0) };
            var brain = new GhostBrain(points, new GhostTuning(), seed: 3);
            brain.Tick(Hearing(new Vector3(1, 0, 0)));
            Run(brain, Nothing(), brain.Tuning.NoticeSeconds + brain.Tuning.SearchSeconds + 1f);
            Assert.AreEqual(GhostState.Patrol, brain.State);
            Assert.AreEqual(points[1], brain.Tick(Nothing()).Destination, "The nearer point is through the ceiling.");
        }

        [Test]
        public void A_patrol_mostly_stays_on_one_floor_but_does_use_the_stairs()
        {
            var points = new List<Vector3>();
            for (int i = 0; i < 12; i++)
            {
                points.Add(new Vector3(i % 4 * 5, i / 4 * 3, 0));
            }
            var brain = new GhostBrain(points, new GhostTuning(), seed: 5);
            int changes = 0;
            var last = brain.Tick(Nothing()).Destination;
            for (int i = 0; i < 400; i++)
            {
                var next = NextStop(brain, last);
                changes += next.Y != last.Y ? 1 : 0;
                last = next;
            }
            Assert.That(changes, Is.InRange(30, 130));
        }

        [Test]
        public void A_patrol_goes_back_to_the_storey_she_haunts()
        {
            var points = new List<Vector3>();
            for (int i = 0; i < 12; i++)
            {
                points.Add(new Vector3(i % 4 * 5, i / 4 * 3, 0));
            }
            var brain = new GhostBrain(points, new GhostTuning { HomeHeight = 6f }, seed: 5);
            int atHome = 0;
            var last = brain.Tick(Nothing()).Destination;
            for (int i = 0; i < 400; i++)
            {
                last = NextStop(brain, last);
                atHome += last.Y == 6f ? 1 : 0;
            }
            Assert.That(atHome, Is.InRange(280, 370), "Mostly at home, but no floor is ever quite safe.");
        }

        [Test]
        public void Each_kuntilanak_haunts_a_storey_of_her_own()
        {
            var homes = Enumerable.Range(0, GhostKinds.Count).Select(i => GhostKinds.HomeStorey(GhostKinds.ForArrival(i)));
            CollectionAssert.AreEquivalent(new[] { -1, 0, 1 }, homes);
        }

        [Test]
        public void At_each_stop_of_a_patrol_it_stands_and_looks_around()
        {
            var brain = NewBrain();
            var stop = brain.Tick(Nothing()).Destination;
            var there = GhostPercept.Empty(stop, Dt);
            there.ReachedDestination = true;
            var first = brain.Tick(there);
            Assert.AreEqual(GhostState.Patrol, first.State);
            Assert.IsFalse(first.HasDestination, "It stops.");
            Assert.IsTrue(first.HasLookTarget);
            var later = brain.Tick(there);
            Assert.AreNotEqual(first.LookTarget, later.LookTarget, "It turns while it stands.");
            Assert.AreNotEqual(stop, NextStop(brain, stop), "Then it goes on.");
        }

        [Test]
        public void A_patrol_stays_in_a_room_and_wanders_around_it_before_it_moves_on()
        {
            var stops = new[] { new Vector3(0, 0, 0), new Vector3(20, 0, 0), new Vector3(40, 0, 0) };
            var strolls = stops.Select(s => new[] { s + new Vector3(2, 0, 0), s + new Vector3(0, 0, 2) }).ToArray();
            var brain = new GhostBrain(stops, new GhostTuning(), seed: 4, strolls: strolls);
            var at = brain.Tick(Nothing()).Destination;
            var home = at;
            var visited = new HashSet<Vector3>();
            float stayed = 0f;
            while ((at - home).Length() < 5f && stayed < 60f)
            {
                var intent = brain.Tick(GhostPercept.Empty(at, Dt));
                if (intent.HasDestination && at != intent.Destination)
                {
                    var way = intent.Destination - at;
                    at += way.Length() <= intent.Speed * Dt ? way : Vector3.Normalize(way) * intent.Speed * Dt;
                    visited.Add(intent.Destination);
                }
                stayed += Dt;
            }
            Assert.That(stayed, Is.InRange(brain.Tuning.StaySeconds * 0.6f, brain.Tuning.StaySeconds * 1.4f + 15f));
            Assert.GreaterOrEqual(visited.Count(v => (v - home).Length() < 5f), 1);
        }

        [Test]
        public void After_a_search_a_patrol_does_not_settle_where_it_just_looked()
        {
            var stops = new[] { new Vector3(0, 0, 0), new Vector3(20, 0, 0) };
            var strolls = stops.Select(s => new[] { s + new Vector3(2, 0, 0) }).ToArray();
            var brain = new GhostBrain(stops, new GhostTuning { ReturnToClueChance = 0f }, seed: 4, strolls: strolls);
            SendTo(brain, Origin, Origin);
            Run(brain, Nothing(), brain.Tuning.SearchSeconds + 0.5f);
            Assert.AreEqual(GhostState.Patrol, brain.State);
            Run(brain, Nothing(), brain.Tuning.LookAroundSeconds * 1.4f + 2f * Dt);
            Assert.AreEqual(stops[1], brain.Tick(Nothing()).Destination);
        }

        [Test]
        public void When_she_arrives_there_is_time_to_hide_before_she_comes_looking()
        {
            var brain = NewBrain();
            brain.Arrive(new Vector3(5, 0, 5), 3f);
            for (float t = 0f; t < 3f + brain.Tuning.NoticeSeconds - Dt; t += Dt)
            {
                Assert.IsFalse(brain.Tick(Seeing(1, new Vector3(5, 0, 5))).HasDestination, "She stands still, even if she sees someone.");
            }
            Run(brain, Seeing(1, new Vector3(5, 0, 5)), 3f * Dt);
            Assert.AreEqual(GhostState.Chase, brain.State);
        }

        [Test]
        public void A_patrol_does_not_pace_between_the_same_few_places()
        {
            var points = new List<Vector3>();
            for (int i = 0; i < 9; i++)
            {
                points.Add(new Vector3(i * 4, 0, 0));
            }
            var brain = new GhostBrain(points, new GhostTuning(), seed: 11);
            var visited = new List<Vector3> { brain.Tick(Nothing()).Destination };
            for (int i = 0; i < 60; i++)
            {
                visited.Add(NextStop(brain, visited[visited.Count - 1]));
            }
            for (int i = 3; i < visited.Count; i++)
            {
                CollectionAssert.DoesNotContain(visited.GetRange(i - 3, 3), visited[i]);
            }
        }

        [Test]
        public void Seeing_a_player_makes_it_notice_then_chase()
        {
            var brain = NewBrain();
            var states = new List<GhostState>();
            brain.StateChanged += (_, next) => states.Add(next);
            var where = new Vector3(3, 0, 0);

            var intent = brain.Tick(Seeing(1, where));
            Assert.AreEqual(GhostState.Notice, intent.State);
            Assert.IsFalse(intent.HasDestination, "It stops to look first.");
            Assert.AreEqual(where, intent.LookTarget);

            Run(brain, Seeing(1, where), brain.Tuning.NoticeSeconds + Dt);
            intent = brain.Tick(Seeing(1, where));
            Assert.AreEqual(GhostState.Chase, intent.State);
            Assert.AreEqual(1, intent.ChaseTargetId);
            Assert.AreEqual(where, intent.Destination);
            Assert.AreEqual(brain.Tuning.ChaseSpeed, intent.Speed);
            CollectionAssert.AreEqual(new[] { GhostState.Notice, GhostState.Chase }, states);
        }

        [Test]
        public void A_glimpse_that_vanishes_during_notice_leads_to_a_search()
        {
            var brain = NewBrain();
            var where = new Vector3(4, 0, 2);
            brain.Tick(Seeing(1, where));
            Run(brain, Nothing(), brain.Tuning.NoticeSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Search, brain.State);
            Assert.AreEqual(where, brain.SearchCenter);
        }

        [Test]
        public void A_noise_makes_it_search_where_the_noise_was()
        {
            var brain = NewBrain();
            var noise = new Vector3(-5, 0, 3);
            Assert.AreEqual(GhostState.Notice, brain.Tick(Hearing(noise)).State);
            Run(brain, Nothing(), brain.Tuning.NoticeSeconds + 2 * Dt);
            var intent = brain.Tick(Nothing());
            Assert.AreEqual(GhostState.Search, intent.State);
            Assert.AreEqual(noise, brain.SearchCenter);
            Assert.AreEqual(brain.Tuning.SearchSpeed, intent.Speed);
        }

        [Test]
        public void Losing_sight_during_a_chase_turns_into_a_search_at_the_last_known_position()
        {
            var brain = NewBrain();
            var lastSeen = new Vector3(6, 0, 1);
            Run(brain, Seeing(1, lastSeen), brain.Tuning.NoticeSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Chase, brain.State);

            Run(brain, Nothing(), brain.Tuning.LoseSightSeconds - 3 * Dt);
            Assert.AreEqual(GhostState.Chase, brain.State, "A short break in sight keeps the chase.");

            Run(brain, Nothing(), 4 * Dt);
            Assert.AreEqual(GhostState.Search, brain.State);
            Assert.AreEqual(lastSeen, brain.SearchCenter);
        }

        [Test]
        public void It_guesses_where_someone_running_out_of_sight_was_heading()
        {
            var brain = NewBrain();
            var at = new Vector3(4, 0, 0);
            for (float t = 0; t < 2f; t += Dt)
            {
                at += new Vector3(0, 0, 5f * Dt);
                brain.Tick(Seeing(1, at));
            }
            Assert.AreEqual(GhostState.Chase, brain.State);
            Run(brain, Nothing(), brain.Tuning.LoseSightSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Search, brain.State);
            Assert.Greater(brain.SearchCenter.Z, at.Z + 3f, "Further along the way they were going.");
            Assert.AreEqual(at.X, brain.SearchCenter.X, 0.01f);
        }

        [Test]
        public void During_a_chase_it_follows_the_sound_of_steps_round_a_corner()
        {
            var brain = NewBrain();
            Run(brain, Seeing(1, new Vector3(6, 0, 1)), brain.Tuning.NoticeSeconds + 2 * Dt);
            var steps = new Vector3(3, 0, 3);
            Run(brain, Hearing(steps), brain.Tuning.LoseSightSeconds + 1f);
            Assert.AreEqual(GhostState.Chase, brain.State, "Running is loud enough to be followed.");
            Assert.AreEqual(steps, brain.Tick(Hearing(steps)).Destination);

            Run(brain, Nothing(), brain.Tuning.LoseSightSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Search, brain.State, "Silence shakes it off.");
        }

        [Test]
        public void Someone_who_runs_far_enough_out_of_sight_shakes_off_a_chase()
        {
            var brain = NewBrain();
            Run(brain, Seeing(1, new Vector3(3, 0, 1)), brain.Tuning.NoticeSeconds + 2 * Dt);
            Run(brain, Hearing(new Vector3(brain.Tuning.ChaseHearingRange + 1f, 0, 0)), brain.Tuning.LoseSightSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Search, brain.State);
        }

        [Test]
        public void A_search_stops_to_stare_at_the_hiding_places_near_the_clue()
        {
            var near = new HidingPlace(new Vector3(3, 0, 1), new Vector3(3, 0, 2));
            var nearest = new HidingPlace(new Vector3(1, 0, 1), new Vector3(1, 0, 2));
            var far = new HidingPlace(new Vector3(30, 0, 0), new Vector3(30, 0, 1));
            var upstairs = new HidingPlace(new Vector3(0, 3, 1), new Vector3(0, 3, 2));
            var points = new[] { Origin, new Vector3(9, 0, 0) };
            var brain = new GhostBrain(points, new GhostTuning(), 2, new[] { far, near, upstairs, nearest });
            SendTo(brain, Origin, new Vector3(1, 0, 0));
            Assert.AreEqual(GhostState.Search, brain.State);
            CollectionAssert.AreEqual(new[] { nearest.Inside, near.Inside }, WalkAndWatch(brain, Origin, brain.Tuning.SearchSeconds));
        }

        [Test]
        public void After_a_search_a_patrol_comes_back_to_the_clue()
        {
            int Visits(bool withClue)
            {
                int count = 0;
                for (int seed = 0; seed < 60; seed++)
                {
                    var points = new List<Vector3>();
                    for (int i = 0; i < 12; i++)
                    {
                        points.Add(new Vector3(i * 6, 0, 0));
                    }
                    var brain = new GhostBrain(points, new GhostTuning(), seed);
                    if (withClue)
                    {
                        SendTo(brain, points[8], points[8]);
                        Run(brain, GhostPercept.Empty(points[2], Dt), brain.Tuning.SearchSeconds + 20f);
                    }
                    var at = points[2];
                    for (int stop = 0; stop < 3; stop++)
                    {
                        at = NextStop(brain, at);
                        count += at == points[8] ? 1 : 0;
                    }
                }
                return count;
            }
            Assert.Greater(Visits(true), Visits(false) * 1.5f);
        }

        [Test]
        public void Finding_someone_she_lost_resumes_the_chase_immediately()
        {
            var brain = NewBrain();
            Run(brain, Seeing(2, new Vector3(6, 0, 1)), brain.Tuning.NoticeSeconds + 2 * Dt);
            Run(brain, Nothing(), brain.Tuning.LoseSightSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Search, brain.State);

            Assert.AreEqual(GhostState.Chase, brain.Tick(Seeing(2, new Vector3(3, 0, 3))).State);
        }

        [Test]
        public void Finding_someone_while_she_follows_a_sound_takes_a_moment()
        {
            var brain = NewBrain();
            brain.Tick(Hearing(new Vector3(2, 0, 2)));
            Run(brain, Nothing(), brain.Tuning.NoticeSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Search, brain.State);

            var found = Seeing(2, new Vector3(3, 0, 3));
            Assert.AreEqual(GhostState.Notice, brain.Tick(found).State);
            Run(brain, found, brain.Tuning.NoticeSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Chase, brain.State);
        }

        [Test]
        public void A_search_with_nothing_found_returns_to_patrol()
        {
            var brain = NewBrain();
            brain.Tick(Hearing(new Vector3(2, 0, 2)));
            Run(brain, Nothing(), brain.Tuning.NoticeSeconds + 2 * Dt);
            Run(brain, Nothing(), brain.Tuning.SearchSeconds - 1f);
            Assert.AreEqual(GhostState.Search, brain.State);
            // The walk there is not part of the search.
            Run(brain, Nothing(), 1f + 3f / brain.Tuning.SearchSpeed);
            Assert.AreEqual(GhostState.Patrol, brain.State);
        }

        [Test]
        public void Her_touch_kills_only_once_she_is_after_you()
        {
            var brain = NewBrain();
            var touching = Seeing(1, new Vector3(0.5f, 0, 0));
            touching.NearestTargetId = 1;
            touching.NearestTargetDistance = 0.5f;
            for (float t = 0f; t < brain.Tuning.NoticeSeconds - Dt; t += Dt)
            {
                Assert.AreEqual(-1, brain.Tick(touching).KillTargetId, "Walking into her leaves a moment to run.");
            }
            Run(brain, touching, 2f * Dt);
            Assert.AreEqual(GhostState.Chase, brain.State);
            Assert.AreEqual(1, brain.Tick(touching).KillTargetId);
            touching.NearestTargetDistance = brain.Tuning.TouchRadius + 0.1f;
            Assert.AreEqual(-1, brain.Tick(touching).KillTargetId);
        }

        [Test]
        public void Hidden_players_cannot_be_seen_even_up_close()
        {
            var t = new GhostTuning();
            Assert.IsFalse(GhostSenses.CanSee(t, Origin, Vector3.UnitZ, new Vector3(0, 0, 1), true, false, targetHidden: true, hasLineOfSight: true));
            Assert.IsTrue(GhostSenses.CanSee(t, Origin, Vector3.UnitZ, new Vector3(0, 0, 1), true, false, targetHidden: false, hasLineOfSight: true));
        }

        [Test]
        public void Sight_depends_on_walls_view_cone_flashlight_and_crouching()
        {
            var t = new GhostTuning();
            var ahead10 = new Vector3(0, 0, 10);
            Assert.IsFalse(GhostSenses.CanSee(t, Origin, Vector3.UnitZ, ahead10, true, false, false, hasLineOfSight: false), "Walls block sight.");
            Assert.IsTrue(GhostSenses.CanSee(t, Origin, Vector3.UnitZ, ahead10, true, false, false, true), "A lit flashlight is seen from far away.");
            Assert.IsFalse(GhostSenses.CanSee(t, Origin, Vector3.UnitZ, ahead10, false, false, false, true), "In the dark you are seen only up close.");
            Assert.IsFalse(GhostSenses.CanSee(t, Origin, Vector3.UnitZ, new Vector3(0, 0, -5), true, false, false, true), "Behind the ghost is out of view.");
            Assert.IsTrue(GhostSenses.CanSee(t, Origin, Vector3.UnitZ, new Vector3(0, 0, -1.5f), false, false, false, true), "Very close is sensed from any side.");
            Assert.Less(GhostSenses.SightRange(t, false, true), GhostSenses.SightRange(t, false, false));
        }

        [Test]
        public void Ghost_count_grows_over_time_up_to_the_cap()
        {
            var config = new RoundConfig { FirstGhostDelaySeconds = 10f, GhostIntervalSeconds = 30f, MaxGhosts = 6 };
            Assert.AreEqual(0, GhostSpawnSchedule.DesiredCount(config, 5f));
            Assert.AreEqual(1, GhostSpawnSchedule.DesiredCount(config, 10f));
            Assert.AreEqual(2, GhostSpawnSchedule.DesiredCount(config, 41f));
            Assert.AreEqual(6, GhostSpawnSchedule.DesiredCount(config, 10000f));
        }

        [Test]
        public void A_normal_round_starts_without_ghosts_then_adds_them_one_at_a_time()
        {
            var config = new RoundConfig();
            float first = config.FirstGhostDelaySeconds;
            Assert.AreEqual(0, GhostSpawnSchedule.DesiredCount(config, first - 0.1f));
            Assert.AreEqual(1, GhostSpawnSchedule.DesiredCount(config, first));
            Assert.AreEqual(1, GhostSpawnSchedule.DesiredCount(config, first + config.GhostIntervalSeconds - 0.1f));
            Assert.AreEqual(2, GhostSpawnSchedule.DesiredCount(config, first + config.GhostIntervalSeconds));
            Assert.AreEqual(3, GhostSpawnSchedule.DesiredCount(config, config.DurationSeconds), "Never more than three.");
        }

        [Test]
        public void Every_kuntilanak_outpaces_walking_but_not_running()
        {
            const float walk = 3f, run = 5.2f;
            for (int i = 0; i < GhostKinds.Count; i++)
            {
                var kind = GhostKinds.ForArrival(i);
                Assert.Greater(GhostKinds.Tuning(kind).ChaseSpeed, walk, GhostKinds.NameOf(kind));
                Assert.Less(GhostKinds.Tuning(kind).ChaseSpeed, run, GhostKinds.NameOf(kind));
            }
            Assert.Greater(GhostKinds.Tuning(GhostKind.Merah).ChaseSpeed, GhostKinds.Tuning(GhostKind.Putih).ChaseSpeed);
            Assert.Greater(GhostKinds.Tuning(GhostKind.Hitam).SightRangeDark, GhostKinds.Tuning(GhostKind.Putih).SightRangeDark);
        }

        [Test]
        public void Noise_carries_only_so_far()
        {
            Assert.IsTrue(NoiseRules.Hears(5f, NoiseRules.Running));
            Assert.IsFalse(NoiseRules.Hears(20f, NoiseRules.Running));
            Assert.Greater(NoiseRules.ItemImpact(8f), NoiseRules.ItemImpact(2f));
        }

        [Test]
        public void Steps_can_be_heard_unless_you_crouch()
        {
            float walking = NoiseRules.Step(false, false, 0f);
            Assert.AreEqual(0f, NoiseRules.Step(false, true, 0f));
            Assert.Greater(walking, new GhostTuning().CloseSenseRange, "Walking gives you away before it senses you anyway.");
            Assert.Greater(NoiseRules.Step(true, false, 0f), walking * 2f);
            Assert.Greater(NoiseRules.Step(false, false, CarryRules.HeavyKg), walking);
        }

        [Test]
        public void A_floor_in_between_swallows_sound()
        {
            var below = new Vector3(0, -3, 0);
            Assert.IsFalse(NoiseRules.Hears(NoiseRules.Distance(Origin, below), NoiseRules.Walking));
            Assert.IsTrue(NoiseRules.Hears(NoiseRules.Distance(Origin, new Vector3(3, 0, 0)), NoiseRules.Walking));
        }

        [Test]
        public void The_front_door_shuts_only_on_someone_inside_and_never_near_the_end()
        {
            var config = new RoundConfig();
            Assert.IsTrue(FrontDoorRules.ShouldShut(config, 300f, someoneInside: true));
            Assert.IsFalse(FrontDoorRules.ShouldShut(config, 300f, someoneInside: false));
            Assert.IsFalse(FrontDoorRules.ShouldShut(config, config.FrontDoorShutSeconds + 10f, someoneInside: true));
            config.FrontDoorShutSeconds = 0f;
            Assert.IsFalse(FrontDoorRules.ShouldShut(config, 300f, someoneInside: true));
        }
    }
}
