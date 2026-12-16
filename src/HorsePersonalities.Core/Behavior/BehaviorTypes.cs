using System;

namespace HorsePersonalities.Core.Behavior
{
    /// <summary>What scared the horse this check, strongest first when there are several.</summary>
    public enum Threat { None, RiderGunfire, Gunfire, Predator, Explosion }

    /// <summary>
    /// What the horse does. Only behaviors that passed Phase 1 (docs/phase-reports/phase-1-results.md):
    /// sounds, look-at, agitate, rear (horse action 1), quick stop (3), skid (8), throw rider (2), bolt (flee), kick (combat task).
    /// </summary>
    public enum BehaviorAction
    {
        None, Snort, LookAtThreat, Agitate, Rear, QuickStop, Skid, ThrowRider, Bolt, Kick,
        // Phase 7: quirks, care reactions, demeanor (also from Phase 1 results).
        Call, Content, Follow, Wander, KickNpc, LookAt,
        // Phase 7b: coat signatures. Unhitch, Graze, Brawl, Creep, Stare and Sigh need Phase 7b's DevTools triggers 43-54.
        Unhitch, Graze, Brawl, Creep, Stare, Sigh, Snub,
        // Fox Trotter coats: Roam (wander freely, trigger 40), SnackStop (quick stop, then graze ridden, trigger 46).
        Roam, SnackStop,
        // Mustang coats: SquareUp (agitate + glare at a horse or person), Ignore (clear the come-to-you, nose the ground), Jealous (call + stamp).
        SquareUp, Ignore, JealousCall,
        // Thoroughbred coats: Fret (call + stamp), Beg (nicker + look at you).
        Fret, Beg,
        // American Paint coats: StareAtNothing (look at an empty spot, trigger 62).
        StareAtNothing,
        // Appaloosa coats: SideStep (a short step away from someone).
        SideStep,
        // Kentucky Saddler coats: BailOut (throw the rider, then trot away from the threat).
        BailOut,
        // Standing-still restlessness (Restless, Impatient): a snort and a few glances about, not the agitated state.
        Fidget,
        // Pushed hard (a long sprint, spurring when tired): a snort, then a gradual slowdown to a walk instead of a buck.
        WindDown,
    }

    [Flags]
    public enum PushKind { None = 0, LowStaminaSpur = 1, LongSprint = 2, HardStop = 4 }

    /// <summary>Cooldown groups (Behavior tab: Spook, Buck, Kick, Tell cooldowns).</summary>
    public enum BehaviorGroup { Spook, Buck, Kick, Tell, Quirk, Signature, Standing }

    /// <summary>One check's view of a horse, built by the game layer every 250 ms.</summary>
    public struct HorseSituation
    {
        /// <summary>The player is riding this horse.</summary>
        public bool Mounted;
        /// <summary>Not ridden, but the player is close by (the behaviors are meant to be seen).</summary>
        public bool PlayerNear;
        public double SpeedMs;
        public int GameHour;
        public int BondLevel;
        public Threat Threat;
        /// <summary>The threat's handle when it has one (a predator), for look-at and bolting away; 0 otherwise.</summary>
        public int ThreatEntity;
        public PushKind Pushed;
        /// <summary>The player has stood behind the horse for the kick linger time (one episode, reported once).</summary>
        public bool PlayerLingeredBehind;
        /// <summary>Phase 7b: the horse is in a town (City lover).</summary>
        public bool InTown;
        /// <summary>Someone nearby is fighting you (War horse: never spooks then).</summary>
        public bool InFight;
        /// <summary>The law is after you (Dec 16, 2026): no mod slowdowns, so a push is only a snort.</summary>
        public bool Wanted;
        /// <summary>Phase 8: Courage the horse's gunfire skill adds against gunfire and explosions.</summary>
        public double GunfireSkillCourage;
        /// <summary>Phase 8: Courage the horse's predator skill adds against predators.</summary>
        public double PredatorSkillCourage;
    }

    /// <summary>A behavior to play, with the reason for the log (rule 9: the trait, the roll and the cooldown).</summary>
    public struct Decision
    {
        public BehaviorAction Action;
        public BehaviorGroup Group;
        public string Cause;
        /// <summary>Who the behavior is aimed at (look at, kick an NPC), when not the threat or the player; 0 otherwise.</summary>
        public int Target;

        public bool IsNone => Action == BehaviorAction.None;
        public static readonly Decision None = new Decision { Action = BehaviorAction.None, Cause = "" };
        public override string ToString() => IsNone ? "none" : $"{Action} ({Cause})";
    }
}
