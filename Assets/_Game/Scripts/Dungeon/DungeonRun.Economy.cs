using Ashbound.Relics;
using UnityEngine;

namespace Ashbound.Dungeon
{
    public sealed partial class DungeonRun
    {
        public bool StationOpen { get; private set; }
        public int MarksEarned { get; private set; }
        public int MarksSpent { get; private set; }
        public int RelicsAcquired { get; private set; }
        public int RelicsUpgraded { get; private set; }
        public int Purchases { get; private set; }

        private void OnEnemyDefeated(int marks)
        {
            EnemiesDefeated++;
            Credit(marks);
            effects.Play(World.earn, 1f, 0.30f, 0.10f);
        }

        private void Credit(int amount)
        {
            Marks += amount;
            MarksEarned += amount;
        }

        private void Spend(int amount)
        {
            Marks -= amount;
            MarksSpent += amount;
        }

        private bool InStationRange() => Vector2.Distance(motor.Position, Current.Template.reward) <= interactRadius;
        private bool StationInReach() => World != null && Current.Kind is (RoomKind.Merchant or RoomKind.Forge or RoomKind.Rest) && InStationRange();

        private string StationPrompt() => Current.Kind switch
        {
            RoomKind.Merchant => "E  ·  Browse the Wandering Trader’s stock",
            RoomKind.Forge => State.StationUsed ? "The forge has cooled" : "E  ·  Inspect relic upgrades",
            _ => State.StationUsed ? "The shrine is exhausted" :
                player.Current == player.maximum ? "Health full" : "E  ·  Drink from the healing shrine"
        };

        public static int ShrineHealing(int maximum) => Mathf.Max(1, Mathf.RoundToInt(maximum * 0.30f));

        private bool UseStation()
        {
            if (Current.Kind == RoomKind.Rest)
            {
                if (State.StationUsed || player.Current >= player.maximum) return false;
                int previous = player.Current;
                player.Heal(ShrineHealing(player.maximum));
                State.StationUsed = true;
                ScheduleCheckpoint();
                view.ApplyState(State);
                Announce($"+{player.Current - previous} health");
                StationFeedback(World.heal, new Color(0.52f, 0.98f, 0.82f));
                return true;
            }

            if (State.StationUsed) return false;
            StationOpen = true;
            controls.enabled = false;
            sword.CancelForRoomTransition();
            sword.enabled = false;
            effects.Play(Current.Kind == RoomKind.Forge ? World.upgrade : World.trade, 0.9f, 0.45f);
            return true;
        }

        public void CloseStation()
        {
            if (!StationOpen) return;
            StationOpen = false;
            if (!Ended && !Transitioning && !reloading) sword.enabled = controls.enabled = true;
        }

        private bool AtOpenStation(RoomKind kind) => StationOpen && !Ended && !Transitioning && !reloading &&
            Current.Kind == kind && InStationRange();

        public string PurchaseBlockReason(MerchantOffer item)
        {
            if (item.Sold) return "Sold";
            return item.Reward.Kind switch
            {
                LootKind.Healing when player.Current >= player.maximum => "Health full",
                LootKind.Relic when Relics.Contains(item.Reward.Relic) => "Already bound",
                LootKind.Weapon when Equipment.Carries(item.Reward.Weapon) => "Already carried",
                LootKind.Weapon when State.DroppedWeapon != null => "Collect the weapon first",
                _ when Marks < item.Price => "Insufficient marks",
                _ => null
            };
        }

        public bool TryBuy(int offerIndex)
        {
            if (!AtOpenStation(RoomKind.Merchant) || offerIndex < 0 || offerIndex >= State.Stock.Length) return false;
            var item = State.Stock[offerIndex];
            if (PurchaseBlockReason(item) is string blocked) return Decline(blocked);
            var reward = item.Reward;
            switch (reward.Kind)
            {
                case LootKind.Healing:
                    player.Heal(reward.Units);
                    break;
                case LootKind.Relic:
                    if (!Relics.Acquire(reward.Relic)) return Decline("Relic unavailable");
                    RelicsAcquired++;
                    break;
                case LootKind.Weapon:
                    State.DroppedWeapon = reward.Weapon;
                    break;
                default:
                    return false;
            }
            Spend(item.Price);
            item.Sold = true;
            Purchases++;
            ScheduleCheckpoint();
            view.ApplyState(State);
            Announce(reward.Kind == LootKind.Weapon ? "Weapon is ready beside the stall" : $"Purchased {item.Title}");
            StationFeedback(World.trade, new Color(0.95f, 0.71f, 0.36f));
            return true;
        }

        public bool TryForge(RelicDefinition relic)
        {
            if (!AtOpenStation(RoomKind.Forge) || State.StationUsed || !Relics.CanUpgrade(relic)) return false;
            int cost = Mathf.Max(1, relic.upgradePrice);
            if (Marks < cost) return Decline("Insufficient marks");
            if (!Relics.TryUpgrade(relic)) return false;
            Spend(cost);
            State.StationUsed = true;
            RelicsUpgraded++;
            ScheduleCheckpoint();
            view.ApplyState(State);
            CloseStation();
            Announce(relic.title + "+");
            StationFeedback(World.upgrade, relic.Accent);
            return true;
        }

        private bool Decline(string reason)
        {
            Announce(reason);
            effects.Play(World.decline, 1f, 0.45f, 0.15f);
            return false;
        }

        private void StationFeedback(AudioClip cue, Color color)
        {
            Vector2 pt = Current.Template.reward + Vector2.up;
            effects.RewardBurst(pt, color);
            effects.Play(cue, 1f, 0.65f);
            Combat.AshboundCombatVfx.ExpandingRing(pt, color, 0.5f, 2.3f, 0.32f);
            Combat.AshboundCombatVfx.BurstSparks(pt, color, 12, 1.8f, 5.2f, 1.15f, 0.36f, Vector2.up, 0.6f, -1.5f);
            Visuals.CombatLightPool.SpawnBurst(pt, color, 2.1f, 0.5f, 5.2f, 0.34f, 1.35f);
        }

        public void DebugSetMarks(int amount)
        {
            if (Debug.isDebugBuild && !Ended) Marks = Mathf.Clamp(amount, 0, 9999);
        }

        public bool DebugResetStation()
        {
            if (!Debug.isDebugBuild || !StationInReach() || Current.Kind == RoomKind.Merchant) return false;
            State.StationUsed = false;
            view.ApplyState(State);
            return true;
        }
    }
}
