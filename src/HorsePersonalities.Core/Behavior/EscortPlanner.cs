using System;
using HorsePersonalities.Core.Breeds;
using HorsePersonalities.Core.Rolling;

namespace HorsePersonalities.Core.Behavior
{
    /// <summary>How a horse follows you on foot (Build plan: Following you on foot is regulated, Dec 14, 2026).</summary>
    public enum EscortStyle { None, Close, Distant }

    /// <summary>What the horse should do this check.</summary>
    public enum EscortOrder { Nothing, Stop, FollowClose, FollowDistant }

    /// <summary>
    /// Following you on foot (Navod, Dec 14, 2026: a Grullo Dun walked into a cleared O'Driscoll camp and died in the campfire).
    /// The horse stays where you left it for Stay minutes; then Guard dog horses follow close, and War horse and Shadow horses
    /// keep their distance and only come to your side when a predator or someone fighting you is near.
    /// </summary>
    public sealed class EscortPlanner
    {
        private readonly BehaviorTuning _t;

        public EscortPlanner(BehaviorTuning tuning) { _t = tuning ?? throw new ArgumentNullException(nameof(tuning)); }

        public static EscortStyle StyleOf(Personality p)
        {
            if (p == null) return EscortStyle.None;
            if (p.Has(Signature.GuardDog)) return EscortStyle.Close;
            if (p.Has(Signature.WarHorse) || System.Linq.Enumerable.Contains(p.Quirks, Quirk.Shadow)) return EscortStyle.Distant;
            return EscortStyle.None;
        }

        /// <param name="secondsSinceLeft">Seconds since you got off it or hitched it.</param>
        /// <param name="distance">You from the horse (m).</param>
        /// <param name="danger">A predator, or someone fighting you, within Escort danger range of you.</param>
        /// <param name="following">The horse is following you now (so a distant bodyguard knows when to stop).</param>
        public EscortOrder Decide(EscortStyle style, bool hitched, double secondsSinceLeft, double distance, bool danger, bool following)
        {
            if (style == EscortStyle.None || hitched) return following ? EscortOrder.Stop : EscortOrder.Nothing;
            if (secondsSinceLeft < _t.StayMinutes * 60) return EscortOrder.Nothing;   // it stays where you left it
            if (distance > _t.BodyguardFollowRange) return following ? EscortOrder.Stop : EscortOrder.Nothing;
            if (style == EscortStyle.Close || danger)
                return distance > _t.GuardFollowDistance + 1 ? EscortOrder.FollowClose : EscortOrder.Nothing;
            // A distant bodyguard: stands while you're within the far distance, walks up to the near distance, then stops.
            if (distance > _t.BodyguardFarDistance) return EscortOrder.FollowDistant;
            if (following && distance <= _t.BodyguardNearDistance) return EscortOrder.Stop;
            return EscortOrder.Nothing;
        }
    }
}
