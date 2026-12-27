using System.Collections.Generic;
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
            Run(brain, Nothing(), brain.Tuning.NoticeSeconds + brain.Tuning.SearchSeconds + 0.5f);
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
                var there = GhostPercept.Empty(last, Dt);
                there.ReachedDestination = true;
                var next = brain.Tick(there).Destination;
                Assert.AreNotEqual(last, next);
                changes += next.Y != last.Y ? 1 : 0;
                last = next;
            }
            Assert.That(changes, Is.InRange(30, 130));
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
        public void Seeing_a_player_while_searching_resumes_the_chase_immediately()
        {
            var brain = NewBrain();
            brain.Tick(Hearing(new Vector3(2, 0, 2)));
            Run(brain, Nothing(), brain.Tuning.NoticeSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Search, brain.State);

            Assert.AreEqual(GhostState.Chase, brain.Tick(Seeing(2, new Vector3(3, 0, 3))).State);
        }

        [Test]
        public void A_search_with_nothing_found_returns_to_patrol()
        {
            var brain = NewBrain();
            brain.Tick(Hearing(new Vector3(2, 0, 2)));
            Run(brain, Nothing(), brain.Tuning.NoticeSeconds + 2 * Dt);
            Run(brain, Nothing(), brain.Tuning.SearchSeconds + 2 * Dt);
            Assert.AreEqual(GhostState.Patrol, brain.State);
        }

        [Test]
        public void Touching_a_player_kills_in_any_state()
        {
            var brain = NewBrain();
            var p = Nothing();
            p.NearestTargetId = 3;
            p.NearestTargetDistance = brain.Tuning.TouchRadius - 0.1f;
            Assert.AreEqual(3, brain.Tick(p).KillTargetId);

            p.NearestTargetDistance = brain.Tuning.TouchRadius + 0.5f;
            Assert.AreEqual(-1, brain.Tick(p).KillTargetId);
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
    }
}
