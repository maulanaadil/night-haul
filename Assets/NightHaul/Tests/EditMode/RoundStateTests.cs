using System.Collections.Generic;
using NightHaul.Core;
using NUnit.Framework;

namespace NightHaul.Tests
{
    public class RoundStateTests
    {
        const int You = 1;
        const int Mate = 2;

        static RoundState NewRound(int target = 300, float duration = 60f)
        {
            var round = new RoundState(new RoundConfig { TargetScore = target, DurationSeconds = duration });
            round.Begin();
            round.AddPlayer(You, "You");
            round.AddPlayer(Mate, "Teammate");
            return round;
        }

        [Test]
        public void Nothing_counts_until_the_round_begins()
        {
            var round = new RoundState(new RoundConfig());
            round.AddPlayer(You, "You");
            round.Tick(100f);
            Assert.AreEqual(0f, round.Elapsed);
            Assert.AreEqual(0, round.DesiredGhostCount);
            Assert.IsFalse(round.TryDeliver(1, "Clock", 180, You));
            Assert.IsFalse(round.KillByGhost(You));
            round.Begin();
            round.Tick(1f);
            Assert.AreEqual(1f, round.Elapsed);
        }

        [Test]
        public void Delivering_an_item_adds_its_value_to_the_team_score()
        {
            var round = NewRound();
            Delivery? seen = null;
            round.ItemDelivered += d => seen = d;

            Assert.IsTrue(round.TryDeliver(10, "Vase", 200, You));
            Assert.AreEqual(200, round.Score);
            Assert.AreEqual(200, seen.Value.Value);
            Assert.AreEqual(You, seen.Value.ByPlayerId);
        }

        [Test]
        public void Each_item_counts_only_once()
        {
            var round = NewRound();
            round.TryDeliver(10, "Vase", 200, You);
            Assert.IsFalse(round.TryDeliver(10, "Vase", 200, Mate));
            Assert.AreEqual(200, round.Score);
            Assert.AreEqual(1, round.Deliveries.Count);
        }

        [Test]
        public void Deliveries_from_different_players_share_one_score()
        {
            var round = NewRound();
            round.TryDeliver(1, "Clock", 180, You);
            round.TryDeliver(2, "Radio", 150, Mate);
            Assert.AreEqual(330, round.Score);
            Assert.IsTrue(round.TargetReached);
        }

        [Test]
        public void Nothing_can_be_delivered_after_the_round_ends()
        {
            var round = NewRound();
            round.Tick(61f);
            Assert.IsFalse(round.TryDeliver(1, "Clock", 180, You));
            Assert.AreEqual(0, round.Score);
        }

        [Test]
        public void Shoving_damages_a_teammate_without_changing_the_score()
        {
            var round = NewRound();
            round.TryDeliver(1, "Clock", 180, You);
            var result = round.ApplyDamage(Mate, FriendlyFire.ShoveDamage, DamageSource.Shove(You));

            Assert.AreEqual(FriendlyFire.ShoveDamage, result.Applied);
            Assert.IsFalse(result.Killed);
            Assert.AreEqual(100 - FriendlyFire.ShoveDamage, round.GetPlayer(Mate).Health);
            Assert.AreEqual(180, round.Score);
        }

        [Test]
        public void Enough_damage_kills_and_records_who_did_it()
        {
            var round = NewRound();
            PlayerRecord died = null;
            round.PlayerDied += p => died = p;

            round.ApplyDamage(Mate, 60, DamageSource.Thrown(You, "Small Safe"));
            var result = round.ApplyDamage(Mate, 60, DamageSource.Thrown(You, "Small Safe"));

            Assert.AreEqual(40, result.Applied);
            Assert.IsTrue(result.Killed);
            Assert.AreSame(round.GetPlayer(Mate), died);
            Assert.AreEqual(PlayerFate.Dead, died.Fate);
            Assert.AreEqual("Hit by a Small Safe thrown by You", died.DeathCause);
            Assert.IsTrue(round.IsPlaying, "One living player keeps the round going.");
        }

        [Test]
        public void Dead_players_take_no_more_damage()
        {
            var round = NewRound();
            round.KillByGhost(Mate);
            Assert.AreEqual(0, round.ApplyDamage(Mate, 10, DamageSource.Shove(You)).Applied);
            Assert.IsFalse(round.KillByGhost(Mate));
        }

        [Test]
        public void Thrown_damage_scales_with_weight_and_speed()
        {
            Assert.AreEqual(0, FriendlyFire.ThrownItemDamage(5f, 1f), "Slow items do no damage.");
            int light = FriendlyFire.ThrownItemDamage(2f, 8f);
            int heavy = FriendlyFire.ThrownItemDamage(12f, 8f);
            Assert.Greater(light, 0);
            Assert.Greater(heavy, light);
            Assert.LessOrEqual(FriendlyFire.ThrownItemDamage(30f, 20f), 60);
        }

        [Test]
        public void Ghost_kill_records_the_cause()
        {
            var round = NewRound();
            Assert.IsTrue(round.KillByGhost(You));
            Assert.AreEqual(0, round.GetPlayer(You).Health);
            Assert.AreEqual("Caught by a ghost", round.GetPlayer(You).DeathCause);
        }

        [Test]
        public void Extracting_with_the_target_met_is_a_success()
        {
            var round = NewRound(target: 300);
            round.TryDeliver(1, "Painting", 300, You);
            RoundState ended = null;
            round.RoundEnded += r => ended = r;

            Assert.IsTrue(round.TryExtract(You, new[] { You }));

            Assert.AreSame(round, ended);
            Assert.AreEqual(RoundOutcome.Success, round.Outcome);
            Assert.AreEqual(RoundEndReason.Extracted, round.EndReason);
            Assert.AreEqual(PlayerFate.Escaped, round.GetPlayer(You).Fate);
            Assert.AreEqual(PlayerFate.LeftBehind, round.GetPlayer(Mate).Fate);
        }

        [Test]
        public void Extracting_below_the_target_fails_but_keeps_the_score()
        {
            var round = NewRound(target: 300);
            round.TryDeliver(1, "Clock", 180, You);
            round.TryExtract(You, new List<int> { You, Mate });
            Assert.AreEqual(RoundOutcome.Failed, round.Outcome);
            Assert.AreEqual(180, round.Score);
            Assert.AreEqual(PlayerFate.Escaped, round.GetPlayer(Mate).Fate);
        }

        [Test]
        public void Dead_players_cannot_extract()
        {
            var round = NewRound();
            round.KillByGhost(You);
            Assert.IsFalse(round.TryExtract(You, new[] { You }));
            Assert.IsTrue(round.IsPlaying);
        }

        [Test]
        public void Everyone_dead_fails_at_once_even_with_the_target_met()
        {
            var round = NewRound(target: 100);
            round.TryDeliver(1, "Painting", 300, You);
            round.KillByGhost(You);
            Assert.IsTrue(round.IsPlaying);
            round.KillByGhost(Mate);

            Assert.IsFalse(round.IsPlaying);
            Assert.AreEqual(RoundOutcome.Failed, round.Outcome);
            Assert.AreEqual(RoundEndReason.AllDead, round.EndReason);
            Assert.AreEqual(300, round.Score, "Delivered items still count.");
        }

        [Test]
        public void Time_running_out_fails_the_round()
        {
            var round = NewRound(target: 100, duration: 10f);
            round.TryDeliver(1, "Painting", 300, You);
            round.Tick(9f);
            Assert.IsTrue(round.IsPlaying);
            Assert.AreEqual(1f, round.TimeRemaining, 1e-4f);
            round.Tick(2f);
            Assert.AreEqual(RoundEndReason.TimeUp, round.EndReason);
            Assert.AreEqual(RoundOutcome.Failed, round.Outcome);
            Assert.AreEqual(0f, round.TimeRemaining);
        }

        [Test]
        public void The_round_ends_only_once()
        {
            var round = NewRound();
            int ended = 0;
            round.RoundEnded += _ => ended++;
            round.TryExtract(You, new[] { You });
            round.Tick(100f);
            round.KillByGhost(Mate);
            Assert.AreEqual(1, ended);
            Assert.AreEqual(RoundEndReason.Extracted, round.EndReason);
        }

        [Test]
        public void At_most_four_players_can_join()
        {
            var round = NewRound();
            round.AddPlayer(3, "C");
            round.AddPlayer(4, "D");
            Assert.Throws<System.InvalidOperationException>(() => round.AddPlayer(5, "E"));
            Assert.Throws<System.ArgumentException>(() => NewRound().AddPlayer(You, "Again"));
        }

        [Test]
        public void Heavier_items_slow_you_down_more()
        {
            var light = ItemCatalog.Find("candlestick");
            var heavy = ItemCatalog.Find("safe");
            Assert.Greater(CarryRules.SpeedMultiplier(light.WeightKg), CarryRules.SpeedMultiplier(heavy.WeightKg));
            Assert.IsTrue(CarryRules.CanRun(light.WeightKg));
            Assert.IsFalse(CarryRules.CanRun(heavy.WeightKg));
            Assert.Greater(CarryRules.ThrowSpeed(light.WeightKg), CarryRules.ThrowSpeed(heavy.WeightKg));
        }

        [Test]
        public void The_catalog_has_ten_distinct_items()
        {
            Assert.AreEqual(10, ItemCatalog.All.Count);
            var ids = new HashSet<string>();
            foreach (var item in ItemCatalog.All)
            {
                Assert.IsTrue(ids.Add(item.Id), item.Id);
                Assert.Greater(item.Value, 0);
                Assert.Greater(item.WeightKg, 0f);
            }
            Assert.Greater(ItemCatalog.TotalValue(), new RoundConfig().TargetScore);
        }
    }
}
