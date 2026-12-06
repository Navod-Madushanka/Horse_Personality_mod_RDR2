using System;
using System.Collections.Generic;

namespace HorsePersonalities.Core.Behavior
{
    /// <summary>The pace caps that each get their own long cooldown (Build plan: Pace caps stay rare, Dec 6, 2026).</summary>
    public enum PaceCapKind { Tired, Hill, Town, Strict }

    /// <summary>
    /// Keeps the habits that slow a horse down rare (Navod, Dec 6, 2026: a horse that won't run felt useless). A cap
    /// episode starts when its habit wants it and the cooldown is over; it ends when the habit no longer wants it (or,
    /// except for Tired, after Pace cap max seconds), and then the same cap waits Pace cap cooldown before it can start again.
    /// </summary>
    public sealed class PaceGate
    {
        private readonly BehaviorTuning _t;
        private readonly Dictionary<(int, PaceCapKind), double> _since = new Dictionary<(int, PaceCapKind), double>();
        private readonly Dictionary<(int, PaceCapKind), double> _cooldownUntil = new Dictionary<(int, PaceCapKind), double>();

        public PaceGate(BehaviorTuning tuning) { _t = tuning ?? throw new ArgumentNullException(nameof(tuning)); }

        /// <summary>Whether the cap applies now. <paramref name="wanted"/>: the habit's own condition holds this check.</summary>
        /// <param name="started">True on the check an episode starts (for a log line or a snort).</param>
        public bool Allow(int horse, PaceCapKind kind, bool wanted, double now, out bool started)
        {
            started = false;
            var key = (horse, kind);
            if (_since.TryGetValue(key, out double since))
            {
                bool tooLong = kind != PaceCapKind.Tired && now - since >= _t.PaceCapMaxSeconds;
                if (wanted && !tooLong) return true;
                _since.Remove(key);
                _cooldownUntil[key] = now + _t.PaceCapCooldown;
                return false;
            }
            if (!wanted) return false;
            if (_cooldownUntil.TryGetValue(key, out double until) && now < until) return false;
            _since[key] = now;
            started = true;
            return true;
        }

        public bool Active(int horse, PaceCapKind kind) => _since.ContainsKey((horse, kind));

        /// <summary>The cap ended less than Pace cap cooldown ago, so it can't start yet.</summary>
        public bool CoolingDown(int horse, PaceCapKind kind, double now) =>
            !Active(horse, kind) && _cooldownUntil.TryGetValue((horse, kind), out double until) && now < until;
    }

    /// <summary>
    /// Lazy pace and Unhurried (Dec 6, 2026): the horse runs until its stamina is low, then sulks until it has rested.
    /// Returns whether the horse wants its tired cap this check; <see cref="PaceGate"/> decides whether it may.
    /// </summary>
    public sealed class Tiredness
    {
        private readonly BehaviorTuning _t;
        private readonly Dictionary<int, double> _tiredSince = new Dictionary<int, double>();

        public Tiredness(BehaviorTuning tuning) { _t = tuning ?? throw new ArgumentNullException(nameof(tuning)); }

        /// <param name="stamina">The stamina bar, 0 to 1 (_GET_PED_STAMINA_NORMALIZED); a value below 0 means unknown.</param>
        /// <param name="mayStart">False while the Tired cap is cooling down: the horse may run itself dry without a sulk.</param>
        public bool Wants(int horse, bool mounted, double stamina, bool mayStart, double now)
        {
            if (_tiredSince.TryGetValue(horse, out double since))
            {
                // Rested: the bar is back up AND the rest time has passed, so a pat or calm that refills the bar can't end it early.
                if (stamina >= _t.RestedStamina && now - since >= _t.TiredRestSeconds) { _tiredSince.Remove(horse); return false; }
                return true;
            }
            if (mounted && mayStart && stamina >= 0 && stamina <= _t.TiredStamina) { _tiredSince[horse] = now; return true; }
            return false;
        }
    }
}
