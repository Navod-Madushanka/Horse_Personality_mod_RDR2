using System;
using System.Collections.Generic;
using HorsePersonalities.Core.Behavior;
using HorsePersonalities.Core.Breeds;
using HorsePersonalities.Core.GameApi;
using HorsePersonalities.Core.Identity;
using HorsePersonalities.Core.Logging;
using HorsePersonalities.Core.Rolling;
using HorsePersonalities.Core.Settings;
using HorsePersonalities.Core.Tracking;
using PedAttribute = HorsePersonalities.Core.GameApi.PedAttribute;

namespace HorsePersonalities.Game
{
    /// <summary>
    /// Phases 6, 7 and 7b in game: reads what the horse is doing and what is around it, asks Core (BehaviorBrain, QuirkBrain,
    /// CareReactor, BreakingDirector, BondPace) and plays the answer through the adapter. Every behavior is logged with its
    /// cause (rule 9). All of it is held in missions and cutscenes, except breaking.
    /// </summary>
    public sealed class BehaviorRunner
    {
        private const string Log = "Behavior";
        private const float NearDistance = 15f;
        private const int BreakingActive = 6; // eTamingState ATS_BREAKING_ACTIVE
        private const double FeedItemWindow = 5.0;
        private const double CalmAfterSpookWindow = 30.0;
        private static readonly uint InteractionBegin = Core.Hashing.Joaat.Hash("Interaction_Begin");
        private static readonly uint InteractionComplete = Core.Hashing.Joaat.Hash("Interaction_Complete");
        private static readonly uint InteractionCancel = Core.Hashing.Joaat.Hash("Interaction_Cancel");
        private static readonly uint InteractionBrush = Core.Hashing.Joaat.Hash("Interaction_Brush");
        private static readonly uint InteractionFood = Core.Hashing.Joaat.Hash("Interaction_Food");

        private readonly IGameApi _game;
        private readonly BreedCatalog _catalog;
        private readonly ModSettings _settings;
        private readonly HorseRegistry _registry;
        private readonly ILog _log;
        private readonly BehaviorTuning _t;
        private readonly BehaviorBrain _brain;
        private readonly QuirkBrain _quirks;
        private readonly CareReactor _care;
        private readonly SignatureBrain _signatures;
        private readonly CooldownBook _cooldowns;
        private readonly ThreatMemory _threats;
        private readonly PushDetector _push;
        private readonly LingerTracker _linger;
        private readonly PaceGate _pace;
        private bool _wantedNow;
        private readonly Tiredness _tiredness;
        private readonly AdmirationBrain _admire;
        private readonly IntervalGateSeconds _admireGate = new IntervalGateSeconds(1.0);
        private double _lastAdmireCheck = -1;
        private string _lastAdmireWhy;
        private const string AdmireSpeechParams = "speech_params_force_normal"; // guess until trigger 67 passes
        private readonly Dictionary<int, BreakingDirector> _breaking = new Dictionary<int, BreakingDirector>();
        private readonly TrustTracker _trust;
        // Trust level-ups waiting for you to be with the horse (Build plan: Trust level-up reaction).
        private readonly Dictionary<int, (HorseRecord Record, int Level, double Until)> _trustPending = new Dictionary<int, (HorseRecord, int, double)>();
        private readonly Dictionary<uint, int[]> _trustScale = new Dictionary<uint, int[]>();
        private readonly Dictionary<int, double> _stillSeconds = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _lastSpook = new Dictionary<int, double>();
        private readonly Dictionary<int, uint> _interactionType = new Dictionary<int, uint>();
        private readonly List<(double Due, string What, Action Run)> _scheduled = new List<(double, string, Action)>();
        private readonly IntervalGateSeconds _scan = new IntervalGateSeconds(0.5);
        private readonly Random _random = new Random();
        private string _lastHold;
        private bool _shotThisWindow, _explosionThisWindow;
        private int _explosionBy;
        private double _lastNow = -1;
        private double _now;
        private uint _lastItemRemoved;
        private double _lastItemRemovedAt = double.NegativeInfinity;
        private double _lastPlayerDistance = -1;
        private ScanResult _lastScan;
        private bool _wasAiming;
        private bool _townChecked, _townValue;

        /// <summary>The town check, asked once per 250 ms check however many habits need it.</summary>
        private bool InTown(int horse)
        {
            if (!_townChecked) { _townValue = _game.IsInTown(horse); _townChecked = true; }
            return _townValue;
        }
        private int _lastMounted;
        private double _walkSeconds;
        private double _lastGallopAt = double.NegativeInfinity;
        private double _gallopSeconds, _lastGallopSeconds;
        private readonly Dictionary<int, double> _grudgeUntil = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _soothedAt = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _strictUntil = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _bribedUntil = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _minutesSinceTreat = new Dictionary<int, double>();
        private readonly Queue<(double At, double Heading)> _headings = new Queue<(double, double)>();
        // Phase 8: experience counting.
        private readonly Dictionary<int, double> _lastGunfightAt = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _lastPredatorEncounterAt = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _lastSensedAt = new Dictionary<int, double>();
        private int _windHorse;
        private double _windStart = -1;
        private readonly Dictionary<int, (int Count, double At)> _brushStreak = new Dictionary<int, (int, double)>();
        private readonly Dictionary<int, double> _lastSprintAt = new Dictionary<int, double>();
        private readonly Dictionary<int, double> _minutesSinceSave = new Dictionary<int, double>();
        private bool _wasSprinting;
        private bool _spurWasDown;
        private readonly Queue<double> _spurPresses = new Queue<double>();
        private double _lastDangerAt = double.NegativeInfinity;
        private float _unhurriedRatio;
        private readonly HashSet<int> _silent = new HashSet<int>();
        private double _aimSeconds;
        private double _playerFiredAt = double.NegativeInfinity;
        private int _lazyHorse;
        private float _lazyRatio;
        /// <summary>Hill sigh placeholder until trigger 51-54 picks the best sigh sound.</summary>
        private const string SighSound = "SNORT";

        private struct ScanResult
        {
            public int NewPredator, PasserBy, NpcBehind;
            public bool OtherHorseNear;
            // Phase 7b
            public int TownPerson, StrangerClose, CreepTarget, EnemiesInCombat;
            public int OtherHorse, HogtiedPerson, GuardTarget;
            public int NearEnemy, LowerTierHorse, Crowd, HorseAhead, Challenger, RushingPerson;
            public int SensedPredator, CuriousTarget, CrowdPerson;
        }

        public BehaviorRunner(IGameApi game, BreedCatalog catalog, ModSettings settings, HorseRegistry registry, ILog log)
        {
            _game = game;
            _catalog = catalog;
            _settings = settings;
            _registry = registry;
            _log = log;
            _t = catalog.Behavior;
            Func<double> rng = () => _random.NextDouble();
            _brain = new BehaviorBrain(_t, settings, rng);
            _quirks = new QuirkBrain(_t, rng);
            _care = new CareReactor(_t, rng);
            _signatures = new SignatureBrain(_t, rng);
            _cooldowns = new CooldownBook(_t, settings.QuirkCooldownSeconds);
            _threats = new ThreatMemory(_t);
            _push = new PushDetector(_t);
            _linger = new LingerTracker(_t);
            _escort = new EscortPlanner(_t);
            _pace = new PaceGate(_t);
            _tiredness = new Tiredness(_t);
            _admire = new AdmirationBrain(_t, rng);
            _trust = new TrustTracker(new BondPace(_t, catalog.Roller));
        }

        // ---- Every frame: events only show in the frame they happen ----

        /// <summary>Horses the game announced as hitched (EVENT_HITCH_ANIMAL) and that you have not mounted since.</summary>
        private readonly HashSet<int> _hitched = new HashSet<int>();
        private readonly Dictionary<int, double> _followedAt = new Dictionary<int, double>();
        // When you last got off or hitched each horse: it stays put for Stay minutes after that.
        private readonly Dictionary<int, double> _leftAt = new Dictionary<int, double>();
        private readonly EscortPlanner _escort;
        private double _dangerCheckedAt = double.NegativeInfinity;
        private bool _dangerNear;

        public void OnEvents(IReadOnlyList<GameEvent> events)
        {
            int player = _game.PlayerPed;
            foreach (GameEvent e in events)
            {
                if (e.Hash == GameEvents.ShotFired.Hash || e.Hash == GameEvents.ShotFiredWhizzedBy.Hash) _shotThisWindow = true;
                else if (e.Hash == GameEvents.EntityExplosion.Hash)
                {
                    _explosionThisWindow = true;
                    _explosionBy = e.Data.Length > 0 ? (int)e.Data[0] : 0;
                }
                else if (e.Hash == GameEvents.PedWhistle.Hash && _game.IsWhistlePressed) OnWhistle();
                else if (e.Hash == GameEvents.EntityDamaged.Hash && e.Data.Length >= 1 && e.Data[0] != 0 && _game.GetMount(player) == (int)e.Data[0]) OnHurt((int)e.Data[0]);
                else if (e.Hash == GameEvents.InventoryItemRemoved.Hash && e.Data.Length >= 1)
                {
                    _lastItemRemoved = unchecked((uint)e.Data[0]);
                    _lastItemRemovedAt = _now;
                }
                else if (e.Hash == GameEvents.HitchAnimal.Hash || e.Hash == GameEvents.HitchingPost.Hash)
                {
                    // Hitching leaves no flag to read, but the game announces it. The data layout is a guess, so it is logged,
                    // and the horse is taken to be the saddle horse (the one you hitch).
                    int saddle = _game.GetSaddleHorse();
                    string name = e.Hash == GameEvents.HitchAnimal.Hash ? "EVENT_HITCH_ANIMAL" : "EVENT_HITCHING_POST";
                    _log.Info(Log, $"Hitch: {name} fired (data: {(e.Data.Length == 0 ? "none" : string.Join(", ", e.Data))}); saddle horse {saddle}");
                    if (e.Hash == GameEvents.HitchAnimal.Hash && saddle != 0 && _game.GetMount(player) == 0) { _hitched.Add(saddle); _leftAt[saddle] = _now; }
                }
                else if (e.Hash == GameEvents.PedAnimalInteraction.Hash && e.Data.Length >= 3 && e.Data[0] == player)
                    OnInteraction((int)e.Data[1], unchecked((uint)e.Data[2]));
                else if (e.Hash == GameEvents.CalmPed.Hash && e.Data.Length >= 4 && e.Data[0] == player)
                {
                    int horse = (int)e.Data[1];
                    // Racer: any calming gives stamina back (it runs until its stamina ends, calming refills it).
                    if (_lastHold == null && TryRecord(horse, out HorseRecord racer, out _) && racer.Personality.Has(Signature.Racer) && _settings.RacerCalmRefill && _t.RacerCalmStamina > 0)
                    {
                        _game.AddStamina(horse, _t.RacerCalmStamina);
                        _log.Info(Log, $"{racer.Id}: Racer: calming gives back {_t.RacerCalmStamina} stamina");
                    }
                    // Needs soothing: any calming settles it, not only a full one (the game reports "fully calmed" rarely).
                    if (_lastHold == null) _soothedAt[horse] = _now;
                    if (e.Data[3] != 0 && _lastSpook.TryGetValue(horse, out double at) && _now - at <= CalmAfterSpookWindow) Care(horse, CareKind.Calm, 0);
                }
            }
        }


        /// <summary>
        /// Following you on foot (Build plan: Following you on foot is regulated, Dec 14, 2026). The horse stays where you left
        /// it for Stay minutes; then Guard dog horses follow close and War horse and Shadow horses keep their distance, coming
        /// to your side only when a predator or someone fighting you is near. A hitched horse never follows.
        /// </summary>
        private void Escort(int horse, int player, Personality p, double dist, double now)
        {
            EscortStyle style = EscortPlanner.StyleOf(p);
            if (!_leftAt.TryGetValue(horse, out double left)) _leftAt[horse] = left = now;
            bool following = _followedAt.TryGetValue(horse, out double last) && now - last <= _t.BodyguardFollowRefresh * 2;
            if (following && now - last < _t.BodyguardFollowRefresh) return;   // told recently: let it walk
            bool danger = style == EscortStyle.Distant && now - left >= _t.StayMinutes * 60 && DangerNear(player);
            EscortOrder order = _escort.Decide(style, _hitched.Contains(horse), now - left, dist, danger, following);
            switch (order)
            {
                case EscortOrder.Stop:
                    _game.ClearTasks(horse);
                    _followedAt.Remove(horse);
                    break;
                case EscortOrder.FollowClose:
                case EscortOrder.FollowDistant:
                    float behind = (float)(order == EscortOrder.FollowClose ? _t.GuardFollowDistance : _t.BodyguardNearDistance);
                    if (!following) _log.Info(Log, $"Horse {horse}: follows you ({(danger ? "danger near you" : order == EscortOrder.FollowClose ? "Guard dog, close" : "bodyguard, keeping its distance")}, {dist:0} m)");
                    _followedAt[horse] = now;
                    _game.FollowEntity(horse, player, behind, (int)(_t.BodyguardFollowRefresh * 2000));
                    break;
            }
        }

        /// <summary>A predator, or someone fighting you, within Escort danger range of you.</summary>
        private bool DangerNear(int player)
        {
            if (_now - _dangerCheckedAt < 1.0) return _dangerNear;   // the scan runs at most once a second
            _dangerCheckedAt = _now;
            _dangerNear = ScanDanger(player);
            return _dangerNear;
        }

        private bool ScanDanger(int player)
        {
            foreach (int ped in _game.PedsNear(player, (float)_t.EscortDangerRange))
            {
                if (ped == player || _game.IsDead(ped)) continue;
                if (_catalog.IsPredator(_game.GetModel(ped)) || (_game.IsHuman(ped) && _game.IsPedInCombatWith(ped, player))) return true;
            }
            return false;
        }

        /// <summary>Selective hearing: you whistled for your last horse while it's off on its own.</summary>
        private void OnWhistle()
        {
            int player = _game.PlayerPed;
            if (_lastHold != null || _game.GetMount(player) != 0) return;
            int horse = _game.GetLastMount(player);
            if (!TryRecord(horse, out HorseRecord record, out _)) return;
            Decision d = _signatures.OnWhistle(horse, record.Personality, false, _cooldowns, _now);
            if (d.IsNone) return;
            _log.Info(Log, $"{record.Id}: {d.Action} ({d.Cause})");
            Play(horse, d.Action, 0);
        }

        /// <summary>Grudge: the horse you ride was hurt (trigger 60 checks the damage event fires on a crash).</summary>
        private void OnHurt(int horse)
        {
            if (_lastHold != null || !TryRecord(horse, out HorseRecord record, out _)) return;
            bool already = (_grudgeUntil.TryGetValue(horse, out double until) && _now < until)
                || (_strictUntil.TryGetValue(horse, out double strictUntil) && _now < strictUntil);
            Decision d = _signatures.OnHurt(horse, record.Personality, _cooldowns, _now);
            if (d.IsNone) return;
            if (record.Personality.Has(Signature.Grudge)) _grudgeUntil[horse] = _now + _t.GrudgeSeconds;
            if (record.Personality.Has(Signature.Strict)) _strictUntil[horse] = _now + _t.StrictSeconds;
            if (already) return; // one sulk at a time: a second knock just makes it longer
            _log.Info(Log, $"{record.Id}: {d.Action} ({d.Cause})");
            Play(horse, d.Action, d.Action == BehaviorAction.Stare ? _game.PlayerPed : 0);
        }

        /// <summary>Jealous: the saddle horse sees you with another horse.</summary>
        private void CheckJealous(int other, string what)
        {
            int saddle = _game.GetSaddleHorse();
            if (saddle == 0 || saddle == other || !_game.Exists(saddle) || !TryRecord(saddle, out HorseRecord record, out _)) return;
            Decision d = _signatures.OnRival(saddle, record.Personality, _game.DistanceBetween(saddle, other), what, _cooldowns, _now);
            if (d.IsNone) return;
            _log.Info(Log, $"{record.Id}: {d.Action} ({d.Cause})");
            Play(saddle, d.Action, other);
        }

        /// <summary>Phase 1: a pat, brush or feed sends Interaction_Begin, its own type, then Complete and Cancel together.</summary>
        private void OnInteraction(int horse, uint type)
        {
            if (type == InteractionBegin || type == InteractionCancel) return;
            if (type != InteractionComplete)
            {
                _interactionType[horse] = type;
                if (type == InteractionBrush) BrushStarted(horse);
                return;
            }
            if (!_interactionType.TryGetValue(horse, out uint done)) return;
            _interactionType.Remove(horse);
            if (done == GameEvents.PatHash) Care(horse, CareKind.Pat, 0);
            else if (done == InteractionBrush) Care(horse, CareKind.Brush, 0);
            else if (done == InteractionFood) Care(horse, CareKind.Feed, _now - _lastItemRemovedAt <= FeedItemWindow ? _lastItemRemoved : 0u);
        }

        /// <summary>Brush excitement (coat signature): reacts as the brushing starts, not after.</summary>
        private void BrushStarted(int horse)
        {
            if (_lastHold != null || !TryRecord(horse, out HorseRecord record, out _)) return;
            var (first, second, cause) = _care.BrushStarted(record.Personality);
            if (cause.Length == 0) return;
            _log.Info(Log, $"{record.Id}: brush started: {(first == BehaviorAction.None ? "nothing" : first + " + " + second)} ({cause})");
            if (first == BehaviorAction.None) return;
            Play(horse, first, 0);
            Schedule(1.0, "brush excitement", () => Play(horse, second, 0));
        }

        /// <summary>The coat design the horse was rolled with (Phase 7b), or null: older rolls and test presets have none.</summary>
        private Coat CoatOf(Personality p, HorseDescription d) =>
            p.Archetype != null && _catalog.TryGetCoat(d.ModelName, out Coat c) ? c : null;

        private DemeanorTraits DemeanorOf(Personality p, HorseDescription d) => CoatOf(p, d)?.Demeanor ?? d.Breed.DemeanorTraits;

        private void Care(int horse, CareKind kind, uint item)
        {
            if (_lastHold != null || !TryRecord(horse, out HorseRecord record, out HorseDescription d)) return;
            if (kind != CareKind.Calm) CheckJealous(horse, kind == CareKind.Pat ? "patted" : kind == CareKind.Brush ? "brushed" : "fed");
            if (kind == CareKind.Pat || kind == CareKind.Calm) _soothedAt[horse] = _now; // Needs soothing
            bool sulking = _grudgeUntil.TryGetValue(horse, out double grudge) && _now < grudge;
            if (sulking && kind == CareKind.Feed)
            {
                _grudgeUntil.Remove(horse);
                sulking = false;
                _log.Info(Log, $"{record.Id}: Grudge: forgiven for a treat");
            }
            // Brushings in a row: each within Brush streak seconds of the last, with no pat, treat or calming between.
            int streak = 1;
            if (kind == CareKind.Brush)
            {
                if (_brushStreak.TryGetValue(horse, out var bs) && _now - bs.At <= _t.BrushStreakSeconds) streak = bs.Count + 1;
                _brushStreak[horse] = (streak, _now);
            }
            else _brushStreak.Remove(horse);
            var (first, second, cause) = _care.React(record.Personality, DemeanorOf(record.Personality, d), kind, d.FeatureBond, item,
                CoatOf(record.Personality, d), _catalog.TreatName(item), sulking,
                record.Personality.Has(Signature.CrowdShy) && _game.GetClosestHumanPed(horse, (float)_t.CrowdShyStrangerRange, _game.PlayerPed) != 0,
                streak);
            // Bribable: a treat it loves buys a couple of minutes of sprinting uphill.
            string fed = _catalog.TreatName(item);
            Coat coatFed = CoatOf(record.Personality, d);
            // Treat tantrum: a treat it loves ends it; so does one the mod can't name yet (no item code in treats.csv).
            if (kind == CareKind.Feed && record.Personality.Has(Signature.TreatTantrum)
                && (fed == null || coatFed == null || System.Linq.Enumerable.Any(coatFed.LovesTreats, t => string.Equals(t, fed, StringComparison.OrdinalIgnoreCase))))
                _minutesSinceTreat[horse] = 0;
            if (kind == CareKind.Feed && record.Personality.Has(Signature.Bribable) && fed != null && coatFed != null
                && System.Linq.Enumerable.Any(coatFed.LovesTreats, t => string.Equals(t, fed, StringComparison.OrdinalIgnoreCase)))
            {
                _bribedUntil[horse] = _now + _t.BribeSeconds;
                _log.Info(Log, $"{record.Id}: Bribable: {fed} buys {_t.BribeSeconds:0} s of hill sprinting");
            }
            _log.Info(Log, $"{record.Id}: after {kind}: {(first == BehaviorAction.None ? "no reaction" : first + (second == BehaviorAction.None ? "" : " + " + second))} ({cause})");
            if (first == BehaviorAction.None) return;
            Schedule(_t.ReactionDelaySeconds, "care reaction", () => Play(horse, first, 0));
            if (second != BehaviorAction.None) Schedule(_t.ReactionDelaySeconds + 1.2, "care reaction", () => Play(horse, second, 0));
        }

        // ---- Every 250 ms ----

        /// <summary>The horse you ride, or your last horse if it is close by.</summary>
        public void Update(int mount, double nowSeconds)
        {
            _now = nowSeconds;
            double dt = _lastNow < 0 ? 0.25 : Math.Min(1.0, nowSeconds - _lastNow);
            _lastNow = nowSeconds;
            RunScheduled();
            _townChecked = false; // Phase 9: the map-zone lookup runs at most once per check
            bool shot = _shotThisWindow, explosion = _explosionThisWindow;
            _shotThisWindow = _explosionThisWindow = false;

            int player = _game.PlayerPed;
            bool mounted = mount != 0;
            int horse = mounted ? mount : _game.GetLastMount(player);
            _lazyHorse = 0;
            if (horse == 0 || !_game.Exists(horse) || _game.IsDead(horse)) return;
            bool justMounted = mounted && horse != _lastMounted;
            if (!mounted && _lastMounted == horse) _leftAt[horse] = nowSeconds;   // you just got off: it stays first
            _lastMounted = mounted ? horse : 0;
            double playerDistance = mounted ? 0 : _game.DistanceBetween(horse, player);
            bool near = !mounted && playerDistance <= NearDistance;
            if (!TryRecord(horse, out HorseRecord record, out HorseDescription d)) return;
            Personality p = record.Personality;
            // Far away, only Escape artist and Wanderlust are watched (they need you gone).
            bool far = !mounted && !near;
            if (far) _lastPlayerDistance = -1;
            if (!mounted && _lastHold == null && _settings.HorsesFollowYou && SignatureBrain.KeepsFollowing(p)) Escort(horse, player, p, playerDistance, nowSeconds);
            else if (mounted) _hitched.Remove(horse);
            if (far && !SignatureBrain.WatchedFar(p)) return;

            // Hard and Unbreakable wild horses while you break them. Not held by the mission guard: no mission breaks horses.
            if (mounted && p.Origin == HorseOrigin.Wild && p.Breaking != BreakingDifficulty.Normal)
            {
                if (!_breaking.TryGetValue(horse, out BreakingDirector director)) _breaking[horse] = director = new BreakingDirector(_t);
                if (director.Update(p.Breaking, _game.GetTamingState(horse) == BreakingActive, dt, out string why))
                {
                    _game.HorseAction(horse, 2); // throw rider (Phase 1: works)
                    _log.Info(Log, $"{record.Id}: ThrowRider ({why})");
                    return;
                }
            }

            string hold = MissionGuard.Holds(new GuardSignals
            {
                MissionFlag = _game.IsMissionActive,
                LetterBox = _game.HasLetterBox,
                AnimSceneCamera = _game.IsAnimSceneCamActive,
                GameplayCameraRendering = _game.IsGameplayCamRendering,
                PlayerControlOn = _game.IsPlayerControlOn,
            }, _settings.DisableDuringMissions);
            if (hold != _lastHold)
            {
                _log.Info(Log, hold == null ? "Behaviors back on." : $"Behaviors held: {hold}.");
                _lastHold = hold;
            }
            if (hold != null) { _push.Reset(); _wasAiming = false; _aimSeconds = 0; return; }
            if (p.Has(Signature.SilentStealth)) _silent.Add(horse); else _silent.Remove(horse);
            if (justMounted)
            {
                CheckJealous(horse, "rode");
            }

            double speed = _game.GetSpeed(horse);
            bool wantedNow = mounted && _game.IsPlayerWanted;
            if (wantedNow != _wantedNow) _log.Info(Log, wantedNow ? "The law is after you: no slowdowns until it's over." : "No longer wanted: slowdowns back on.");
            _wantedNow = wantedNow;
            bool walkingNow = mounted && speed >= _t.StandingStillSpeed && speed < _t.WalkSpeed;
            _walkSeconds = walkingNow ? _walkSeconds + dt : 0;
            if (mounted && speed >= _t.GallopSpeed)
            {
                _lastGallopAt = nowSeconds;
                _gallopSeconds += dt;
                _lastGallopSeconds = _gallopSeconds;
            }
            else _gallopSeconds = 0;
            double still = speed < _t.StandingStillSpeed ? (_stillSeconds.TryGetValue(horse, out double st) ? st : 0) + dt : 0;
            _stillSeconds[horse] = still;
            bool walkedAway = !mounted && _lastPlayerDistance >= 0 && _lastPlayerDistance < _t.ShadowTriggerDistance && playerDistance >= _t.ShadowTriggerDistance;
            _lastPlayerDistance = mounted || far ? -1 : playerDistance;
            if (!far) TrustReaction(horse, player, record, d, mounted, playerDistance, nowSeconds);
            if (far)
            {
                if (p.Has(Signature.GuardDog) && _scan.Due(nowSeconds)) _lastScan = Scan(horse, player, p, nowSeconds, d.Breed);
                var away = new SignatureSituation { PlayerDistance = playerDistance, StandingStillSeconds = still, GameHour = _game.GameHour, BondLevel = d.FeatureBond,
                    GuardTarget = _lastScan.GuardTarget };
                Decision gone = _signatures.Decide(horse, p, away, dt, _cooldowns, nowSeconds);
                if (!gone.IsNone) { Play(horse, gone.Action, 0); _log.Info(Log, $"{record.Id}: {gone.Action} ({gone.Cause})"); }
                return;
            }
            if (_settings.NpcCompliments) Admire(horse, player, record, d, mounted, speed, playerDistance, nowSeconds);
            if (_scan.Due(nowSeconds)) _lastScan = Scan(horse, player, p, nowSeconds, d.Breed);
            else _lastScan.NewPredator = 0; // a predator counts once, in the scan that found it
            CountExperience(horse, record, mounted, speed, dt, shot || explosion, _lastScan.NewPredator != 0, nowSeconds);
            Core.Skills.SkillSet skills = _catalog.Skills != null ? Core.Skills.SkillSet.From(record.Experience, d.Breed.Learning, _catalog.Skills) : default;
            double bonus = _catalog.Skills?.SkillCourageBonus ?? 0;

            // ---- Phase 6: threats, pushes, random spooks, kicks ----
            var s = new HorseSituation
            {
                Mounted = mounted,
                PlayerNear = near,
                SpeedMs = speed,
                GameHour = _game.GameHour,
                BondLevel = d.FeatureBond,
                InTown = p.Has(Signature.CityLover) && InTown(horse),
                InFight = _lastScan.EnemiesInCombat > 0,
                Wanted = _wantedNow,
                GunfireSkillCourage = skills.Gunfire * bonus,
                PredatorSkillCourage = skills.Predators * bonus,
                Pushed = _push.Update(dt, mounted, speed, _game.GetCoreValue(horse, AttributeCore.Stamina), mounted && _game.IsSprintPressed),
            };
            if (!mounted)
            {
                var (behind, side) = Vec3.BehindAndSide(_game.GetPosition(horse), _game.GetForward(horse), _game.GetPosition(player));
                s.PlayerLingeredBehind = _linger.Update(dt, false, behind, side);
            }
            else _linger.Update(dt, true, 0, 0);

            if (explosion && _threats.IsNew(horse, "explosion", nowSeconds)) { s.Threat = Threat.Explosion; s.ThreatEntity = _explosionBy; }
            else if (_lastScan.NewPredator != 0) { s.Threat = Threat.Predator; s.ThreatEntity = _lastScan.NewPredator; }
            else if (shot)
            {
                bool rider = _game.IsPedShooting(player);
                if (rider) _playerFiredAt = nowSeconds;
                if (_threats.IsNew(horse, rider ? "rider gunfire" : "gunfire", nowSeconds)) s.Threat = rider ? Threat.RiderGunfire : Threat.Gunfire;
            }

            if (s.Threat != Threat.None || shot || explosion || _lastScan.EnemiesInCombat > 0) _lastDangerAt = nowSeconds;
            Decision decision = _brain.Decide(horse, p, s, dt, _cooldowns, nowSeconds);

            // ---- Phase 7: quirks and demeanor, when nothing bigger happened ----
            if (decision.IsNone)
            {
                var q = new QuirkSituation
                {
                    Mounted = mounted,
                    PlayerNear = near,
                    PlayerDistance = playerDistance,
                    StandingStillSeconds = still,
                    OtherHorseNear = _lastScan.OtherHorseNear,
                    PasserBy = _lastScan.PasserBy,
                    NpcBehind = _lastScan.NpcBehind,
                    PlayerWalkedAway = walkedAway,
                    DirtRank = DemeanorOf(p, d).Fussy > 0 ? _game.ReadAttribute(horse, PedAttribute.Dirtiness).Rank : 0,
                };
                decision = _quirks.Decide(horse, p, DemeanorOf(p, d), q, dt, _cooldowns, nowSeconds);
            }

            // ---- Phase 7b: coat signatures ----
            bool aiming = mounted && (p.Has(Signature.DramaticRear) || p.Has(Signature.BoredBuck)) && _game.IsPlayerAiming;
            bool startedAiming = aiming && !_wasAiming;
            _wasAiming = aiming;
            _aimSeconds = aiming ? _aimSeconds + dt : 0;
            bool spurring = mounted && _game.IsSprintPressed;
            bool wanted = mounted && _wantedNow;
            bool bribedNow = _bribedUntil.TryGetValue(horse, out double bribedTill) && nowSeconds < bribedTill;
            // Pace caps (Build plan: Pace caps stay rare, Dec 6, 2026): each is an episode with a long cooldown after it.
            bool slow = _settings.SlowHorsesTire && SignatureBrain.SlowRunner(p);
            double stamina = slow && mounted ? _game.GetStaminaNormalized(horse) : -1;
            bool wantsTired = slow && _tiredness.Wants(horse, mounted, stamina, !_pace.CoolingDown(horse, PaceCapKind.Tired, nowSeconds), nowSeconds);
            bool tired = _pace.Allow(horse, PaceCapKind.Tired, wantsTired, nowSeconds, out bool tiredStarted);
            if (tiredStarted)
            {
                Vocal(horse, "SNORT");
                _log.Info(Log, $"{record.Id}: tired (stamina {stamina:0.00}): {(p.Has(Signature.Unhurried) ? "Unhurried" : "Lazy pace")} sulks at a trot until it has rested");
            }
            bool strictSulk = p.Has(Signature.Strict) && mounted && _strictUntil.TryGetValue(horse, out double strict) && nowSeconds < strict;
            double? hurry = _signatures.StrictCap(p, mounted, spurring, _pace.Allow(horse, PaceCapKind.Strict, strictSulk, nowSeconds, out _));
            double climb = p.Has(Signature.HillSigh) || p.Has(Signature.DownhillSnob) || p.Has(Signature.HillCrawler) || p.Has(Signature.Balker) || p.Has(Signature.CliffNerves) ? _game.GetVelocity(horse).Z : 0;
            bool bribedHill = _bribedUntil.TryGetValue(horse, out double bribe) && nowSeconds < bribe;
            bool wantsHill = _signatures.HillCap(p, mounted, climb, bribedHill).HasValue;
            double? crawl = _pace.Allow(horse, PaceCapKind.Hill, wantsHill, nowSeconds, out bool hillStarted) ? _t.HillCrawlRatio : (double?)null;
            if (hillStarted) _log.Info(Log, $"{record.Id}: Hill crawler: walks this climb (then not again for {_t.PaceCapCooldown / 60:0} min)");
            bool wantsTown = p.Has(Signature.TownDawdler) && mounted && _signatures.TownCap(p, mounted, InTown(horse)).HasValue;
            double? dawdle = _pace.Allow(horse, PaceCapKind.Town, wantsTown, nowSeconds, out bool townStarted) ? _t.TownDawdleRatio : (double?)null;
            if (townStarted) _log.Info(Log, $"{record.Id}: Town dawdler: dawdles in town for up to {_t.PaceCapMaxSeconds:0} s");
            double? tiredWalk = tired ? _signatures.TiredCap(p, mounted, false, true, nowSeconds - _lastDangerAt, bribedNow) : null;
            double? tiredTrot = tired ? _signatures.TiredCap(p, mounted, true, true, nowSeconds - _lastDangerAt, bribedNow) : null;
            _lazyRatio = dawdle.HasValue ? (float)dawdle.Value : crawl.HasValue ? (float)crawl.Value : tiredWalk.HasValue ? (float)tiredWalk.Value : 0f;
            _unhurriedRatio = dawdle.HasValue ? (float)dawdle.Value : crawl.HasValue ? (float)crawl.Value : tiredTrot.HasValue ? (float)tiredTrot.Value : hurry.HasValue ? (float)hurry.Value : 0f;
            // Pushed hard: a gradual slowdown from a gallop to the wind down ratio, held a few seconds, then released.
            if (_windStart >= 0 && (!mounted || _windHorse != horse || nowSeconds - _windStart >= _t.WindDownSeconds + _t.WindDownHoldSeconds)) _windStart = -1;
            if (_windStart >= 0)
            {
                double f = Math.Min(1.0, (nowSeconds - _windStart) / _t.WindDownSeconds);
                float wind = (float)(3.0 + (_t.WindDownRatio - 3.0) * f);
                _lazyRatio = _lazyRatio > 0 ? Math.Min(_lazyRatio, wind) : wind;
                _unhurriedRatio = _unhurriedRatio > 0 ? Math.Min(_unhurriedRatio, wind) : wind;
            }
            // The law is after you: none of the mod's slowdowns apply (Dec 16, 2026).
            if (wanted)
            {
                if (_lazyRatio > 0 || _unhurriedRatio > 0 || _windStart >= 0) _log.Debug(Log, $"{record.Id}: wanted, so no slowdown");
                _lazyRatio = _unhurriedRatio = 0;
                _windStart = -1;
            }
            if (_lazyRatio > 0 || _unhurriedRatio > 0) _lazyHorse = horse;
            if (decision.IsNone && p.Signatures.Count > 0)
            {
                bool town = (p.Has(Signature.TownDisdain) || p.Has(Signature.CountryBumpkin)) && InTown(horse);
                var sig = new SignatureSituation
                {
                    Mounted = mounted,
                    PlayerNear = near,
                    PlayerDistance = playerDistance,
                    SpeedMs = speed,
                    StandingStillSeconds = still,
                    GameHour = s.GameHour,
                    BondLevel = d.FeatureBond,
                    InTown = town,
                    TownPerson = town && p.Has(Signature.TownDisdain) ? _lastScan.TownPerson : 0,
                    StartedAiming = startedAiming,
                    EnemiesInCombat = _lastScan.EnemiesInCombat,
                    PlayerFiredRecently = nowSeconds - _playerFiredAt < 30,
                    ClimbSpeed = climb,
                    SecondsSinceDanger = nowSeconds - _lastDangerAt,
                    SoothedSinceDanger = _soothedAt.TryGetValue(horse, out double soothed) && soothed >= _lastDangerAt,
                    SensedPredator = _lastScan.SensedPredator,
                    CuriousTarget = _lastScan.CuriousTarget,
                    CrowdPerson = _lastScan.CrowdPerson,
                    RecentSpurPresses = SpurPresses(mounted && p.Has(Signature.SpurSnob), nowSeconds),
                    MinutesSinceTreat = TreatClock(horse, mounted && p.Has(Signature.TreatTantrum), dt),
                    TurnedDegrees = TurnClock(horse, mounted && p.Has(Signature.TurnGrumble), nowSeconds),
                    GallopingSeconds = _gallopSeconds,
                    Wanted = _wantedNow,
                    InWater = (p.Has(Signature.WaterSigh) || p.Has(Signature.Balker)) && mounted && _game.IsInWater(horse),
                    DirtRank = p.Has(Signature.MudTantrum) ? _game.ReadAttribute(horse, PedAttribute.Dirtiness).Rank : 0,
                    StrangerClose = _lastScan.StrangerClose,
                    CreepTarget = _lastScan.CreepTarget,
                    AimingSeconds = _aimSeconds,
                    OtherHorse = _lastScan.OtherHorse,
                    HogtiedPerson = _lastScan.HogtiedPerson,
                    GuardTarget = _lastScan.GuardTarget,
                    WalkingSeconds = _walkSeconds,
                    NearEnemy = _lastScan.NearEnemy,
                    LowerTierHorse = _lastScan.LowerTierHorse,
                    JustStoppedFromGallop = mounted && still > 0 && nowSeconds - _lastGallopAt <= 3,
                    Crowd = _lastScan.Crowd,
                    HorseAhead = _lastScan.HorseAhead,
                    Challenger = _lastScan.Challenger,
                    RushingPerson = _lastScan.RushingPerson,
                    SecondsSinceGallop = mounted && speed >= _t.GallopSpeed ? 0 : nowSeconds - _lastGallopAt,
                    LastGallopSeconds = _lastGallopSeconds,
                };
                decision = _signatures.Decide(horse, p, sig, dt, _cooldowns, nowSeconds);
            }
            if (decision.IsNone) return;

            if (decision.Group == BehaviorGroup.Spook) _lastSpook[horse] = nowSeconds;
            int target = decision.Target != 0 ? decision.Target : s.ThreatEntity != 0 ? s.ThreatEntity : player;
            Play(horse, decision.Action, target);
            _log.Info(Log, $"{record.Id}: {decision.Action} ({decision.Cause})");
        }

        /// <summary>
        /// Phase 8: what this horse lives through, for a permanent horse: minutes ridden and galloping, sprints, gunfights
        /// (at most one per Gunfight gap) and predators. Held in missions with everything else (the caller returns first).
        /// Saved on each gunfight or predator, and every Save every ridden minutes of riding (rule 7: events, not frames).
        /// </summary>
        private void CountExperience(int horse, HorseRecord record, bool mounted, double speed, double dt, bool gunfire, bool predator, double now)
        {
            Core.Skills.SkillTuning st = _catalog.Skills;
            if (st == null || record.Status != PersonalityStatus.Permanent) { _wasSprinting = false; return; }
            double k = _settings.ExperienceSpeed;
            if (k <= 0) return;
            Core.Skills.Experience e = record.Experience;
            if (mounted)
            {
                double minutes = dt / 60.0 * k;
                e.RiddenMinutes += minutes;
                if (speed >= _t.GallopSpeed) e.GallopMinutes += minutes;
                double since = (_minutesSinceSave.TryGetValue(horse, out double m) ? m : 0) + minutes;
                if (since >= st.SaveEveryRiddenMinutes) { _registry.ExperienceChanged(record); since = 0; }
                _minutesSinceSave[horse] = since;

                bool sprinting = _game.IsSprintPressed;
                if (sprinting && !_wasSprinting && speed < _t.GallopSpeed
                    && (!_lastSprintAt.TryGetValue(horse, out double ls) || now - ls >= st.SprintGapSeconds))
                {
                    e.Sprints += k;
                    _lastSprintAt[horse] = now;
                }
                _wasSprinting = sprinting;
            }
            else _wasSprinting = false;
            if (gunfire && (!_lastGunfightAt.TryGetValue(horse, out double lg) || now - lg >= st.GunfightGapSeconds))
            {
                e.Gunfights += k;
                _lastGunfightAt[horse] = now;
                _registry.ExperienceChanged(record);
                _log.Info(Log, $"{record.Id}: gunfight counted ({e.Gunfights:0.#} so far)");
            }
            // A pack is one encounter: each wolf still judges the horse's fear on its own, but the experience counts once
            // per Predator gap (seven wolves in ten seconds had filled a horse's whole predator skill).
            if (predator && (!_lastPredatorEncounterAt.TryGetValue(horse, out double lp) || now - lp >= st.PredatorGapSeconds))
            {
                e.Predators += k;
                _lastPredatorEncounterAt[horse] = now;
                _registry.ExperienceChanged(record);
                _log.Info(Log, $"{record.Id}: predator encounter counted ({e.Predators:0.#} so far)");
            }
        }

        /// <summary>Turn grumble: how far the horse's heading has swung over the last Turn grumble seconds (0 to 180).</summary>
        /// <summary>
        /// Phase 8b: a person near a clean, fit, bond-4 horse glances at it and says the game's own compliment. Checked once a
        /// second; the people scan only runs when the horse qualifies and the cooldown is over.
        /// </summary>
        private void Admire(int horse, int player, HorseRecord record, HorseDescription d, bool mounted, double speed, double playerDistance, double now)
        {
            if (!_admireGate.Due(now)) return;
            double dt = _lastAdmireCheck < 0 ? 1 : Math.Min(5, now - _lastAdmireCheck);
            _lastAdmireCheck = now;
            if (!_admire.Ready(now)) return;
            var s = new AdmirationSituation { BondLevel = d.FeatureBond, Mounted = mounted, Speed = speed, PlayerDistance = playerDistance };
            if (s.BondLevel >= _t.AdmireBond)
            {
                s.HealthCore = _game.GetCoreValue(horse, AttributeCore.Health);
                s.StaminaCore = _game.GetCoreValue(horse, AttributeCore.Stamina);
                s.DirtRank = _game.ReadAttribute(horse, PedAttribute.Dirtiness).Rank;
            }
            string why = _admire.WhyNotAdmired(s);
            if (why != _lastAdmireWhy)
            {
                _log.Debug(Log, why == null ? $"{record.Id}: admired (bond 4, clean, fit)." : $"{record.Id}: not admired ({why}).");
                _lastAdmireWhy = why;
            }
            if (why != null || !_admire.OnShow(s)) return;

            var people = new List<Admirer>();
            foreach (int ped in _game.PedsNear(horse, (float)_t.AdmireRange))
            {
                if (ped == player || ped == horse || !_game.IsHuman(ped) || _game.IsDead(ped)) continue;
                people.Add(new Admirer
                {
                    Ped = ped,
                    Distance = _game.DistanceBetween(horse, ped),
                    HasNiceHorse = _game.HasSpeechLine(ped, AdmirationBrain.NiceHorse),
                    HasGoodCondition = _game.HasSpeechLine(ped, AdmirationBrain.GoodCondition),
                    Speaking = _game.IsSpeaking(ped),
                    Unfriendly = _game.IsPedInCombatWith(ped, player) || _game.IsHogtied(ped),
                });
            }
            var (admirer, line) = _admire.Pick(s, people, now, dt);
            if (admirer == 0) return;
            _game.LookAtEntity(admirer, horse, 3000);
            Schedule(0.6, "compliment", () =>
            {
                if (!_game.Exists(admirer) || _game.IsDead(admirer)) return;
                bool said = _game.Say(admirer, line, AdmireSpeechParams, player);
                _log.Info(Log, $"{record.Id}: complimented by person {admirer} ({line}{(said ? "" : ", the game said no")}).");
            });
        }

        /// <summary>
        /// Build plan, Trust level-up reaction: once a horse reaches a new trust level, it turns to look at you and reacts in
        /// character the next time you ride it or stand within range (behaviors not held), or the reaction is dropped.
        /// </summary>
        private void TrustReaction(int horse, int player, HorseRecord record, HorseDescription d, bool mounted, double playerDistance, double now)
        {
            if (!_trustPending.TryGetValue(horse, out var pending)) return;
            if (!ReferenceEquals(pending.Record, record)) { _trustPending.Remove(horse); return; }
            if (now > pending.Until)
            {
                _trustPending.Remove(horse);
                _log.Debug(Log, $"{record.Id}: trust {pending.Level} reaction dropped (you weren't with the horse within {_t.TrustReactionWaitMinutes:0} min).");
                return;
            }
            if (!mounted && playerDistance > _t.TrustReactionRange) return;
            _trustPending.Remove(horse);
            var (first, second, cause) = _care.TrustLevelUp(record.Personality, DemeanorOf(record.Personality, d), pending.Level);
            Play(horse, BehaviorAction.LookAt, player);
            if (first != BehaviorAction.None) Schedule(0.5, "trust reaction", () => Play(horse, first, player));
            if (second != BehaviorAction.None) Schedule(1.8, "trust reaction", () => Play(horse, second, player));
            _log.Info(Log, $"{record.Id}: trust level-up reaction ({cause}).");
        }

        private double TurnClock(int horse, bool watching, double now)
        {
            if (!watching) { _headings.Clear(); return 0; }
            Vec3 f = _game.GetForward(horse);
            double heading = Math.Atan2(f.Y, f.X) * 180 / Math.PI;
            _headings.Enqueue((now, heading));
            while (_headings.Count > 0 && now - _headings.Peek().At > _t.TurnGrumbleSeconds) _headings.Dequeue();
            double most = 0;
            foreach (var (_, h) in _headings)
            {
                double d = Math.Abs(heading - h) % 360;
                most = Math.Max(most, d > 180 ? 360 - d : d);
            }
            return most;
        }

        /// <summary>Treat tantrum: minutes ridden since its last treat (this session).</summary>
        private double TreatClock(int horse, bool ticking, double dt)
        {
            double m = _minutesSinceTreat.TryGetValue(horse, out double v) ? v : 0;
            if (ticking) _minutesSinceTreat[horse] = m += dt / 60.0;
            return m;
        }

        /// <summary>Spur snob: sprint presses (rising edges) in the last Spur spam seconds. Read every 250 ms, so a very fast double tap counts once.</summary>
        private int SpurPresses(bool watch, double now)
        {
            if (!watch) { _spurPresses.Clear(); _spurWasDown = false; return 0; }
            bool down = _game.IsSprintPressed;
            if (down && !_spurWasDown) _spurPresses.Enqueue(now);
            _spurWasDown = down;
            while (_spurPresses.Count > 0 && now - _spurPresses.Peek() > _t.SpurSpamSeconds) _spurPresses.Dequeue();
            return _spurPresses.Count;
        }

        /// <summary>One look at the peds around the horse every 0.5 s: predators, people passing, someone behind it, other horses.</summary>
        private ScanResult Scan(int horse, int player, Personality p, double now, Breed own)
        {
            _threats.Forget(now);
            var r = new ScanResult();
            bool snakeDrama = p.Has(Signature.SnakeDrama);
            double snakeRange = _t.PredatorRange * (snakeDrama ? _t.SnakeRangeMultiplier : 1);
            float range = (float)Math.Max(Math.Max(_t.PredatorRange, snakeRange), (float)_t.NosyRange);
            bool fights = p.Has(Signature.Prankster) || p.Has(Signature.Unhurried) || p.Has(Signature.WarHorse) || p.Has(Signature.NeedsSoothing);
            if (fights) range = Math.Max(range, (float)_t.PranksterEnemyRange);
            if (p.Has(Signature.ShortKing) || p.Has(Signature.Snob)) range = Math.Max(range, (float)_t.ShortKingRange);
            if (p.Has(Signature.Showboat)) range = Math.Max(range, (float)_t.ShowboatRange);
            if (p.Has(Signature.MustLead)) range = Math.Max(range, (float)_t.MustLeadRange);
            if (p.Has(Signature.Racer)) range = Math.Max(range, (float)_t.RacerRange);
            if (p.Has(Signature.SixthSense)) range = Math.Max(range, (float)_t.SixthSenseRange);
            if (p.Has(Signature.Curious)) range = Math.Max(range, (float)_t.CuriousRange);
            Vec3 me = _game.GetPosition(player);
            if (p.Has(Signature.CampCreeper)) range = Math.Max(range, (float)_t.CreeperRange);
            Vec3 at = _game.GetPosition(horse), forward = _game.GetForward(horse);
            foreach (int ped in _game.PedsNear(horse, range))
            {
                if (ped == player || _game.IsDead(ped)) continue;
                uint model = _game.GetModel(ped);
                double dist = (_game.GetPosition(ped) - at).Length;
                if (_catalog.IsPredator(model))
                {
                    double reach = _catalog.IsSnake(model) ? snakeRange : _t.PredatorRange;
                    if (dist <= reach && _threats.IsNew(horse, "predator " + ped, now) && r.NewPredator == 0) r.NewPredator = ped;
                    else if (p.Has(Signature.SixthSense) && dist > reach && dist <= _t.SixthSenseRange && r.SensedPredator == 0
                        && _threats.IsNew(horse, "sensed " + ped, now)
                        // A pack is one warning: every animal is marked as sensed above, but only the first one within the
                        // gap gets the snort (five wolves had made five snorts a quarter of a second apart).
                        && (!_lastSensedAt.TryGetValue(horse, out double ls) || now - ls >= _t.SixthSenseGapSeconds))
                    {
                        r.SensedPredator = ped;
                        _lastSensedAt[horse] = now;
                    }
                    if (p.Has(Signature.Curious) && dist <= _t.CuriousRange && r.CuriousTarget == 0) r.CuriousTarget = ped;
                    continue;
                }
                bool human = _game.IsHuman(ped);
                if (human)
                {
                    if (r.TownPerson == 0 && dist <= _t.TownDisdainRange && p.Has(Signature.TownDisdain)) r.TownPerson = ped;
                    if (r.StrangerClose == 0 && dist <= _t.SoulStareRange && p.Has(Signature.SoulStare)) r.StrangerClose = ped;
                    if (r.CreepTarget == 0 && dist <= _t.CreeperRange && p.Has(Signature.CampCreeper)) r.CreepTarget = ped;
                    if (dist <= _t.PranksterEnemyRange && fights && _game.IsPedInCombatWith(ped, player))
                    {
                        r.EnemiesInCombat++;
                        if (r.NearEnemy == 0 && dist <= _t.WarHorseRange && p.Has(Signature.WarHorse)) r.NearEnemy = ped;
                    }
                    if (dist <= _t.ShowboatRange && p.Has(Signature.Showboat)) r.Crowd++;
                    if (r.HogtiedPerson == 0 && dist <= _t.BountyStomperRange && p.Has(Signature.BountyStomper) && _game.IsHogtied(ped)) r.HogtiedPerson = ped;
                    if (r.GuardTarget == 0 && dist <= _t.GuardRange && p.Has(Signature.GuardDog)) r.GuardTarget = ped;
                    if (r.CrowdPerson == 0 && dist <= _t.CrowdShyRange && p.Has(Signature.CrowdShy)) r.CrowdPerson = ped;
                    if (r.RushingPerson == 0 && p.Has(Signature.StrangerDanger))
                    {
                        Vec3 at2 = _game.GetPosition(ped), toMe = me - at2;
                        double gap = toMe.Length;
                        if (gap <= _t.StrangerDangerRange && gap > 0.1)
                        {
                            Vec3 v = _game.GetVelocity(ped);
                            double closing = (v.X * toMe.X + v.Y * toMe.Y) / gap;
                            if (closing >= _t.StrangerDangerSpeed) r.RushingPerson = ped;
                        }
                    }
                }
                else if (_catalog.IsKnownModel(model))
                {
                    if (r.OtherHorse == 0 && p.Has(Signature.ShortKing) && dist <= _t.ShortKingRange) r.OtherHorse = ped;
                    if (r.LowerTierHorse == 0 && p.Has(Signature.Snob) && dist <= _t.ShortKingRange
                        && _catalog.TryGetBreedByModel(model, out Breed other) && other.Tier <= own.Tier && other.Name != own.Name) r.LowerTierHorse = ped;
                    if (r.Challenger == 0 && p.Has(Signature.Racer) && dist <= _t.RacerRange && _game.GetSpeed(ped) >= _t.WalkSpeed) r.Challenger = ped;
                    if (r.HorseAhead == 0 && p.Has(Signature.MustLead) && dist <= _t.MustLeadRange)
                    {
                        var (behindIt, sideIt) = Vec3.BehindAndSide(at, forward, _game.GetPosition(ped));
                        if (behindIt < -1.0 && Math.Abs(sideIt) <= 4.0 && _game.GetSpeed(ped) >= _t.WalkSpeed) r.HorseAhead = ped;
                    }
                }
                if (!human && _catalog.IsKnownModel(model) && dist <= _t.NosyRange) r.OtherHorseNear = true;
                if (dist <= _t.NosyRange && r.PasserBy == 0 && (human || _catalog.IsKnownModel(model))) r.PasserBy = ped;
                bool dog = !human && _catalog.IsDog(model);
                if (!human && !dog) continue;
                var (behind, side) = Vec3.BehindAndSide(at, forward, _game.GetPosition(ped));
                // Kicker: a person or a dog right behind it (Navod, Nov 28: dogs too).
                if (r.NpcBehind == 0 && behind > 0.3 && behind <= _t.KickBehindDistance && Math.Abs(side) <= 1.0) r.NpcBehind = ped;
            }
            return r;
        }

        private bool TryRecord(int horse, out HorseRecord record, out HorseDescription d)
        {
            record = null;
            d = default;
            if (horse == 0 || !_game.Exists(horse)) return false;
            d = HorseDescriber.Describe(_game, _catalog, horse);
            if (d.Breed == null) return false;
            record = _registry.Find(horse, new HorseFingerprint(d.ModelName, d.IsMale));
            if (record == null) return false;
            d.TrustLevel = TrustLevel(horse, record);
            return true;
        }

        /// <summary>
        /// The horse's trust level (1-4), or 0 when it has none: a temporary personality, trust not started yet, or a model
        /// whose bond thresholds the game doesn't give (the caller then uses the game's bond level).
        /// </summary>
        public int TrustLevel(int horse, HorseRecord record)
        {
            if (record == null || record.Status != PersonalityStatus.Permanent || !record.Trust.HasValue) return 0;
            int[] needed = TrustScale(horse);
            return needed != null ? TrustLevels.Level(record.Trust.Value, needed) : 0;
        }

        /// <summary>The bond XP the game needs for levels 2, 3 and 4 of this horse's model, read once per model.</summary>
        private int[] TrustScale(int horse)
        {
            uint model = _game.GetModel(horse);
            if (_trustScale.TryGetValue(model, out int[] needed)) return needed;
            int l2 = _game.BondPointsForRank(horse, 2), l3 = _game.BondPointsForRank(horse, 3), l4 = _game.BondPointsForRank(horse, 4);
            needed = TrustLevels.Valid(l2, l3, l4);
            _trustScale[model] = needed;
            if (needed != null) _log.Debug(Log, $"Trust scale for model 0x{model:X8}: level 2 at {l2}, 3 at {l3}, 4 at {l4} bond XP.");
            else _log.Warn(Log, $"Model 0x{model:X8}: the game gave no usable bond thresholds ({l2}, {l3}, {l4}); its features use the game's bond level.");
            return needed;
        }

        private void Play(int horse, BehaviorAction action, int target)
        {
            int player = _game.PlayerPed;
            switch (action)
            {
                case BehaviorAction.Snort: Vocal(horse, "SNORT"); break;
                case BehaviorAction.Call: Vocal(horse, "CALL"); break;
                case BehaviorAction.Content: Vocal(horse, "CONTENT"); break;
                case BehaviorAction.LookAt: _game.LookAtEntity(horse, target, 3000); break;
                case BehaviorAction.LookAtThreat:
                    _game.LookAtEntity(horse, target, 3000);
                    Vocal(horse, "AGITATED");
                    break;
                case BehaviorAction.Agitate:
                    _game.HorseAgitate(horse, false);
                    Vocal(horse, "SNORT");
                    break;
                case BehaviorAction.Rear: _game.HorseAction(horse, 1); break;
                case BehaviorAction.QuickStop: _game.HorseAction(horse, 3); break;
                case BehaviorAction.Skid: _game.HorseAction(horse, 8); break;
                case BehaviorAction.ThrowRider: _game.HorseAction(horse, 2); break;
                case BehaviorAction.Bolt:
                    _game.FleeFrom(horse, target, 30f, 4000);
                    Schedule(4.5, "end bolt", () => _game.ClearTasks(horse));
                    break;
                case BehaviorAction.Kick:
                    _game.Combat(horse, player);
                    Schedule(1.5, "end kick", () => _game.ClearTasks(horse));
                    break;
                case BehaviorAction.KickNpc:
                    _game.Combat(horse, target);
                    Schedule(1.5, "end kick", () => _game.ClearTasks(horse));
                    break;
                case BehaviorAction.Follow:
                    _game.FollowEntity(horse, player, 2.0f, (int)(_t.ShadowFollowSeconds * 1000));
                    break;
                // ---- Phase 7b ----
                case BehaviorAction.Snub:
                    Vocal(horse, "SNORT");
                    if (target != 0 && target != player) _game.LookAtEntity(horse, target, 3000);
                    break;
                case BehaviorAction.Sigh: Vocal(horse, SighSound); break;
                case BehaviorAction.Stare: _game.LookAtEntity(horse, target, (int)(_t.SoulStareSeconds * 1000)); break;
                case BehaviorAction.Brawl:
                    _game.Combat(horse, target);
                    Schedule(_t.BrawlSeconds, "end brawl", () => _game.ClearTasks(horse));
                    break;
                case BehaviorAction.Creep:
                    _game.FollowEntity(horse, target, 1.5f, (int)(_t.CreeperSeconds * 1000));
                    Schedule(_t.CreeperSeconds, "end creep", () => _game.ClearTasks(horse));
                    break;
                case BehaviorAction.Graze:
                    // Trigger 46 checks the grazing scenario plays with a rider on.
                    _game.StartScenario(horse, "WORLD_ANIMAL_HORSE_GRAZING", (int)(_t.GrazerSeconds * 1000), "WORLD_ANIMAL_HORSE_GRAZING");
                    break;
                case BehaviorAction.Unhitch:
                    _game.Unhitch(horse);
                    Schedule(1.0, "wander off", () => _game.WanderNearby(horse, 15f));
                    Schedule(1.0 + _t.WanderSeconds, "end wander", () => _game.ClearTasks(horse));
                    break;
                case BehaviorAction.Roam:
                    _game.WanderFreely(horse);
                    Schedule(_t.WanderlustSeconds, "end roam", () => _game.ClearTasks(horse));
                    break;
                case BehaviorAction.SnackStop:
                    _game.HorseAction(horse, 3); // quick stop
                    Schedule(1.0, "snack", () => _game.StartScenario(horse, "WORLD_ANIMAL_HORSE_GRAZING", (int)(_t.SnackSeconds * 1000), "WORLD_ANIMAL_HORSE_GRAZING"));
                    break;
                case BehaviorAction.SquareUp:
                    _game.HorseAgitate(horse, false);
                    Vocal(horse, "SNORT");
                    if (target != 0) _game.LookAtEntity(horse, target, 4000);
                    break;
                case BehaviorAction.Fret:
                case BehaviorAction.JealousCall:
                    Vocal(horse, "CALL");
                    _game.HorseAgitate(horse, false);
                    if (target != 0) _game.LookAtEntity(horse, target, 4000);
                    break;
                case BehaviorAction.WindDown:
                    Vocal(horse, "SNORT");
                    _windHorse = horse;
                    _windStart = _now;
                    break;
                case BehaviorAction.Fidget:
                {
                    // Restlessness without the agitated state: a snort, then a glance off to one side and back to the other.
                    Vocal(horse, "SNORT");
                    Vec3 at = _game.GetPosition(horse), f = _game.GetForward(horse);
                    double side = _random.NextDouble() < 0.5 ? -1 : 1;
                    Vec3 SpotAt(double s) => new Vec3((float)(at.X + 4 * f.X - s * 4 * f.Y), (float)(at.Y + 4 * f.Y + s * 4 * f.X), at.Z + 1.5f);
                    _game.LookAtPoint(horse, SpotAt(side), 1600);
                    Schedule(1.8, "fidget glance", () => _game.LookAtPoint(horse, SpotAt(-side), 1600));
                    break;
                }
                case BehaviorAction.StareAtNothing:
                {
                    // Trigger 62: a spot about 6 m away, off to one side, where there is nothing to see.
                    Vec3 at = _game.GetPosition(horse), f = _game.GetForward(horse);
                    double side = _random.NextDouble() < 0.5 ? -1 : 1;
                    var spot = new Vec3((float)(at.X + 4 * f.X - side * 4 * f.Y), (float)(at.Y + 4 * f.Y + side * 4 * f.X), at.Z + 1.5f);
                    _game.LookAtPoint(horse, spot, (int)(_t.NightStareSeconds * 1000));
                    break;
                }
                case BehaviorAction.BailOut:
                    _game.HorseAction(horse, 2); // throw rider (Phase 1: works)
                    if (target != 0 && target != player) Schedule(1.2, "bail out", () => _game.FleeFrom(horse, target, 25f, 4000));
                    Schedule(5.5, "end bail out", () => _game.ClearTasks(horse));
                    break;
                case BehaviorAction.SideStep:
                    // A step or two away (the tested flee task, short and slow).
                    _game.FleeFrom(horse, target, 3f, 1500);
                    Schedule(1.8, "end side-step", () => _game.ClearTasks(horse));
                    break;
                case BehaviorAction.Beg:
                    Vocal(horse, "CONTENT");
                    _game.LookAtEntity(horse, player, 3000);
                    break;
                case BehaviorAction.Ignore:
                    // Trigger 57: after the game starts its come-to-you, cancel it and nose the ground.
                    Schedule(1.5, "ignore whistle", () =>
                    {
                        _game.ClearTasks(horse);
                        _game.StartScenario(horse, "WORLD_ANIMAL_HORSE_GRAZING", (int)(_t.SelectiveHearingSeconds * 1000), "WORLD_ANIMAL_HORSE_GRAZING");
                    });
                    break;
                case BehaviorAction.Wander:
                    // Phase 1 trigger 41: wander, then graze with the grazing animation named.
                    _game.WanderNearby(horse, 15f);
                    Schedule(_t.WanderSeconds, "graze", () =>
                    {
                        _game.ClearTasks(horse);
                        _game.StartScenario(horse, "WORLD_ANIMAL_HORSE_GRAZING", (int)(_t.GrazeSeconds * 1000), "WORLD_ANIMAL_HORSE_GRAZING");
                    });
                    break;
            }
        }

        /// <summary>Every frame: Lazy pace caps the horse's pace while you aren't spurring (the cap lasts one frame).</summary>
        public void EveryFrame(int mount)
        {
            if (_lazyHorse == 0 || mount != _lazyHorse || _lastHold != null) return;
            float ratio = _game.IsSprintPressed ? _unhurriedRatio : _lazyRatio; // Unhurried caps the spur; Lazy pace the rest
            if (ratio > 0) _game.SetMaxMoveBlendRatio(_lazyHorse, ratio);
        }

        /// <summary>A sound from the horse, unless it is a Silent stealth horse and you are sneaking.</summary>
        private void Vocal(int horse, string sound)
        {
            if (_silent.Contains(horse) && _game.IsPlayerSneaking) return;
            _game.PlayVocalization(horse, sound);
        }

        private void Schedule(double inSeconds, string what, Action run) => _scheduled.Add((_now + inSeconds, what, run));

        private void RunScheduled()
        {
            for (int i = _scheduled.Count - 1; i >= 0; i--)
            {
                if (_now < _scheduled[i].Due) continue;
                var item = _scheduled[i];
                _scheduled.RemoveAt(i);
                try { item.Run(); }
                catch (Exception ex) { _log.Error(Log, $"Scheduled {item.What} failed", ex); }
            }
        }

        /// <summary>
        /// Every second, for the horse you ride and your saddle horse (Build plan: Trust): each rise in the game's bond XP is
        /// scaled by the horse's pace (Bond affinity, slower to level 4 for good and prized horses, Hard wild horses) and
        /// added to its trust. The game's bond XP is never written.
        /// </summary>
        public void UpdateBonding(int horse)
        {
            if (!TryRecord(horse, out HorseRecord record, out _) || record.Status != PersonalityStatus.Permanent) return;
            AttributeReading bond = _game.ReadAttribute(horse, PedAttribute.Bonding);
            TrustUpdate u = _trust.Update(horse, record, bond.Points, TrustScale(horse));
            switch (u.Kind)
            {
                case TrustUpdateKind.None: return;
                case TrustUpdateKind.Started:
                    _log.Info(Log, $"{record.Id}: trust starts at {record.Trust:0} (the game's bond XP; bond {bond.Rank}), trust level {u.Level}.");
                    break;
                case TrustUpdateKind.GameRestored:
                    _log.Debug(Log, $"{record.Id}: bond XP {bond.Points - u.BondChange} -> {bond.Points} (the game put its own value back); trust stays {record.Trust:0.#}.");
                    break;
                case TrustUpdateKind.FromOutside:
                    _log.Info(Log, $"{record.Id}: bond XP jumped +{u.BondChange} (set from outside: a trainer or DevTools); trust +{u.Added:0} to {record.Trust:0}, level {u.Level}.");
                    break;
                default:
                    _log.Debug(Log, $"{record.Id}: bond XP +{u.BondChange} x{u.Multiplier:0.00} -> trust +{u.Added:0.##} = {record.Trust:0.#} (trust {u.Level}, bond {bond.Rank})");
                    break;
            }
            if (u.Level != u.LevelBefore && u.Kind != TrustUpdateKind.Started)
                _log.Info(Log, $"{record.Id}: trust level {u.LevelBefore} -> {u.Level} ({record.Trust:0} points; the game's bond is {bond.Rank}).");
            if (u.Save) _registry.TrustChanged(record);
            // A rise to a new level (not trust starting, not the game restoring its value) earns a reaction, once.
            if (u.Level > u.LevelBefore && u.LevelBefore > 0 && (u.Kind == TrustUpdateKind.Gained || u.Kind == TrustUpdateKind.FromOutside))
                _trustPending[horse] = (record, u.Level, _game.GameTimeMs / 1000.0 + _t.TrustReactionWaitMinutes * 60);
        }

        /// <summary>
        /// Test mode (TestTrustKey): the horse's next trust level, 1 -> 2 -> 3 -> 4 -> 1. Going up queues the level-up
        /// reaction like a real rise. Returns the text for the subtitle.
        /// </summary>
        public string StepTrustForTest(int horse)
        {
            if (!TryRecord(horse, out HorseRecord record, out _)) return "Test trust: this horse has no personality.";
            if (record.Status != PersonalityStatus.Permanent) return "Test trust: saddle this horse first (only your own horses have trust).";
            int[] needed = TrustScale(horse);
            if (needed == null) return "Test trust: the game gives no bond thresholds for this model.";
            int current = TrustLevel(horse, record);
            int next = current >= 4 ? 1 : Math.Max(1, current) + 1;
            AttributeReading bond = _game.ReadAttribute(horse, PedAttribute.Bonding);
            TrustUpdate u = _trust.SetLevel(horse, record, next, bond.Points, needed);
            if (u.Kind != TrustUpdateKind.SetForTest) return "Test trust: could not set it.";
            _registry.TrustChanged(record);
            _log.Info(Log, $"{record.Id}: test trust level {u.LevelBefore} -> {u.Level} ({record.Trust:0} points; the game's bond is {bond.Rank}).");
            if (u.Level > u.LevelBefore && u.LevelBefore > 0)
                _trustPending[horse] = (record, u.Level, _game.GameTimeMs / 1000.0 + _t.TrustReactionWaitMinutes * 60);
            else _trustPending.Remove(horse);
            return $"Test trust: level {u.LevelBefore} -> {u.Level}" + (u.Level > u.LevelBefore ? " (watch for the reaction)" : "");
        }
    }

    /// <summary>An interval on the runner's own clock (seconds).</summary>
    internal sealed class IntervalGateSeconds
    {
        private readonly double _period;
        private double _last = double.NegativeInfinity;
        public IntervalGateSeconds(double period) { _period = period; }
        public bool Due(double now)
        {
            if (now - _last < _period) return false;
            _last = now;
            return true;
        }
    }
}
