namespace FMOD
{
    public enum RESULT { OK, ERR_INTERNAL, ERR_INVALID_HANDLE, ERR_ALREADY_LOCKED }
    [Flags] public enum MODE { DEFAULT = 0, _2D = 1, CREATESAMPLE = 2 }
    public enum TIMEUNIT { PCM }
    public struct Sound
    {
        internal AudioFixture.SoundState State;
        public bool hasHandle() { return State != null && !State.Released; }
        public RESULT getLength(out uint length, TIMEUNIT unit)
        {
            if (State.ThrowMetadata) throw new InvalidOperationException("metadata fixture");
            length = State.Length;
            return State.MetadataResult;
        }
        public RESULT release() { State.Released = true; State.ReleaseCalls++; return RESULT.OK; }
    }
    public struct ChannelGroup
    {
        internal bool Valid;
        public bool hasHandle() { return Valid; }
    }
    public struct Channel
    {
        public RESULT setVolume(float value) { AudioFixture.Native.Volume = value; return RESULT.OK; }
        public RESULT setPitch(float value) { AudioFixture.Native.Pitch = value; return RESULT.OK; }
        public RESULT setPaused(bool value) { AudioFixture.Native.Paused = value; return RESULT.OK; }
    }
    public sealed class System
    {
        public RESULT createSound(string path, MODE mode, out Sound sound)
        {
            AudioFixture.Native.Creates++;
            AudioFixture.Native.LastMode = mode;
            AudioFixture.SoundState state = AudioFixture.Native.NextSound;
            sound = new Sound { State = state };
            return AudioFixture.Native.CreateResult;
        }
        public RESULT playSound(Sound sound, ChannelGroup group, bool paused, out Channel channel)
        {
            AudioFixture.Native.Plays++;
            AudioFixture.Native.InitiallyPaused = paused;
            AudioFixture.Native.RoutedToSfx = group.Valid;
            channel = new Channel();
            return AudioFixture.Native.PlayResult;
        }
    }
}

namespace FMOD.Studio
{
    public struct Bus
    {
        public bool isValid() { return AudioFixture.Native.BusAvailable; }
        public FMOD.RESULT getChannelGroup(out FMOD.ChannelGroup group)
        {
            group = new FMOD.ChannelGroup { Valid = AudioFixture.Native.GroupAvailable };
            return group.Valid ? FMOD.RESULT.OK : FMOD.RESULT.ERR_INTERNAL;
        }
        public FMOD.RESULT lockChannelGroup()
        {
            AudioFixture.Native.Locks++;
            AudioFixture.Native.GroupAvailable = true;
            return AudioFixture.Native.LockResult;
        }
        public FMOD.RESULT unlockChannelGroup() { AudioFixture.Native.Unlocks++; return FMOD.RESULT.OK; }
    }
}

namespace FMODUnity
{
    public static class RuntimeManager
    {
        private static readonly FMOD.System Core = new FMOD.System();
        public static bool IsInitialized { get { return AudioFixture.Native.Initialized; } }
        public static FMOD.System CoreSystem
        {
            get
            {
                AudioFixture.Native.CoreAccesses++;
                if (!IsInitialized) AudioFixture.Native.ForcedInitializations++;
                AudioFixture.Native.Initialized = true;
                return Core;
            }
        }
    }
    public static class StudioListener
    {
        public static int ListenerCount { get { return AudioFixture.Native.Listeners; } }
    }
}

namespace AudioFixture
{
    internal sealed class SoundState
    {
        internal uint Length = 44100;
        internal FMOD.RESULT MetadataResult = FMOD.RESULT.OK;
        internal bool ThrowMetadata, Released;
        internal int ReleaseCalls;
    }
    internal static class Time { internal static float unscaledTime; }
    internal enum BusGroup { SFX }
    internal static class BusAccess
    {
        internal static bool TryGetBus(this BusGroup busGroup, out FMOD.Studio.Bus bus)
        { bus = new FMOD.Studio.Bus(); return Native.BusAvailable; }
    }
    internal static class Native
    {
        internal static SoundState NextSound;
        internal static FMOD.RESULT CreateResult, PlayResult, LockResult;
        internal static int Creates, Plays, Locks, Unlocks;
        internal static int CoreAccesses, ForcedInitializations, Listeners;
        internal static bool Initialized;
        internal static bool BusAvailable, GroupAvailable, InitiallyPaused, RoutedToSfx, Paused;
        internal static float Volume, Pitch;
        internal static FMOD.MODE LastMode;
        internal static void Reset()
        {
            NextSound = new SoundState();
            CreateResult = PlayResult = LockResult = FMOD.RESULT.OK;
            Creates = Plays = Locks = Unlocks = 0;
            CoreAccesses = ForcedInitializations = 0;
            Initialized = true;
            Listeners = 1;
            BusAvailable = GroupAvailable = true;
            InitiallyPaused = RoutedToSfx = Paused = false;
            Volume = Pitch = 0;
            Time.unscaledTime = 10;
        }
    }
    internal sealed class Config<T>
    {
        internal T Value;
        internal Config(T value) { Value = value; }
    }
    internal sealed class LogSink
    {
        internal readonly List<string> Warnings = new List<string>();
        internal void LogWarning(string message) { Warnings.Add(message); }
    }
}

namespace KillingBlowMastery
{
    using AudioFixture;

    internal partial class RewardAudioRuntime
    {
        internal readonly bool UnityAudioDisabled = true;
        private const string FinisherSoundModeOff = "Off";
        private readonly Config<float> _rewardSoundCooldownSeconds = new Config<float>(2);
        private readonly Config<float> _rewardSoundVolume = new Config<float>(0.65f);
        private readonly Config<bool> _avoidRecentSoundRepeats = new Config<bool>(true);
        private readonly Config<int> _recentSoundMemory = new Config<int>(2);
        private readonly Config<float> _randomPitchSemitones = new Config<float>(0.35f);
        private readonly LogSink Log = new LogSink();
        private string Mode = "WeaponSpecific";
        private string[] Pools = { "missing", "blade" };
        private string GetFinisherSoundMode() { return Mode; }
        private void EnsureRewardSoundLoadStarted() { }
        private string[] GetRewardSoundPools(string mode, object proficiency, object item, object damage, object target) { return Pools; }
        private float GetRangeVolumeMultiplier(object target) { return 0.4f; }
        private void LogDiagnostic(string message) { }

        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }

        internal static void TestLoadingAndDisposal()
        {
            Native.Reset();
            var runtime = new RewardAudioRuntime();
            var state = Native.NextSound;
            IEnumerator load = runtime.LoadRewardSounds(new[] {
                new RewardSoundFile { PoolName = "blade", Path = "valid.wav" },
                new RewardSoundFile { PoolName = "soulslike", Path = "VALID.wav" } });
            Check(load.MoveNext() && runtime.CountRewardSoundClips() == 1, "First valid FMOD sound must enter its pool with Unity audio disabled.");
            Check(load.MoveNext() && runtime.CountRewardSoundClips() == 2, "Pool loading must yield between files and allow shared paths in distinct pools.");
            Check(!load.MoveNext() && Native.Creates == 1, "Shared sound paths must reuse one native handle.");
            Check(Native.LastMode == (FMOD.MODE.DEFAULT | FMOD.MODE._2D | FMOD.MODE.CREATESAMPLE), "Preserve nonlooping 2D sample load flags.");
            runtime.ReleaseFmodRewardSounds();
            runtime.ReleaseFmodRewardSounds();
            Check(state.ReleaseCalls == 1 && runtime.CountRewardSoundClips() == 0 && runtime._fmodSoundsByPath.Count == 0, "Unload must release each cached sound once and clear pool readiness.");
            Native.NextSound = new SoundState();
            runtime.LoadRewardSound(new RewardSoundFile { PoolName = "blade", Path = "valid.wav" });
            Check(Native.Creates == 2 && runtime.CountRewardSoundClips() == 1, "Reload after cleanup must create a fresh native sound instead of reusing a released handle.");
            runtime.ReleaseFmodRewardSounds();
            Check(Native.NextSound.ReleaseCalls == 1, "Reloaded handles must remain owned by the cache.");
        }

        internal static void TestStartupReadiness()
        {
            Native.Reset();
            Native.Initialized = false;
            Native.Listeners = 0;
            var runtime = new RewardAudioRuntime();
            IEnumerator load = runtime.LoadRewardSounds(new[] {
                new RewardSoundFile { PoolName = "blade", Path = "first.wav" },
                new RewardSoundFile { PoolName = "blade", Path = "second.wav" } });
            Check(load.MoveNext() && load.MoveNext(), "Absent runtime must defer loading across frames.");
            runtime.LoadRewardSound(new RewardSoundFile { PoolName = "blade", Path = "direct.wav" });
            runtime.PlayAwardSound(1, null, null, null, null);
            FMOD.ChannelGroup group;
            Check(!runtime.TryGetRewardSfxChannelGroup(out group), "Mixer access must wait for readiness.");
            Check(Native.CoreAccesses == 0 && Native.ForcedInitializations == 0 && Native.Creates == 0, "KBM must never create the game's audio runtime during startup.");
            Native.Initialized = true;
            Check(load.MoveNext() && Native.Creates == 0, "An initialized runtime without a listener is not ready.");
            Native.Listeners = 1;
            Check(load.MoveNext() && Native.Creates == 1, "Listener registration must allow the first sound to load.");
            Native.Listeners = 0;
            int accesses = Native.CoreAccesses;
            Check(load.MoveNext() && Native.Creates == 1, "Listener loss between files must suspend loading without skipping a file.");
            Check(!runtime.TryPlayFmodRewardSound(new RewardSoundSelection { PoolName = "blade", Path = "first.wav" }, 1), "Cached sound playback must also wait for a listener.");
            runtime.PlayAwardSound(1, null, null, null, null);
            Check(Native.CoreAccesses == accesses && Native.Plays == 0, "Unready playback must not touch FMOD even with cached sounds.");
            Native.Listeners = 1;
            Native.NextSound = new SoundState();
            Check(load.MoveNext() && !load.MoveNext() && runtime.CountRewardSoundClips() == 2, "Loading must resume and finish each file exactly once.");
            runtime.PlayAwardSound(1, null, null, null, null);
            Check(Native.Plays == 1, "Skipped unready rewards must not consume the playback cooldown.");
            Native.Initialized = false;
            accesses = Native.CoreAccesses;
            Check(!runtime.TryPlayFmodRewardSound(new RewardSoundSelection { PoolName = "blade", Path = "first.wav" }, 1), "Runtime loss must block cached playback.");
            Check(Native.CoreAccesses == accesses, "Cached playback must not recreate a lost runtime.");
            runtime.ReleaseFmodRewardSounds();

            Native.Reset();
            Native.Initialized = false;
            runtime = new RewardAudioRuntime();
            load = runtime.LoadRewardSounds(new[] { new RewardSoundFile { PoolName = "blade", Path = "cancel.wav" } });
            Check(load.MoveNext(), "Shutdown fixture must be waiting.");
            runtime._rewardAudioStopping = true;
            runtime.ReleaseFmodRewardSounds();
            Native.Initialized = true;
            Check(!load.MoveNext() && Native.CoreAccesses == 0, "Teardown while waiting must prevent later loading.");
        }

        internal static void TestInvalidAudio()
        {
            for (int scenario = 0; scenario < 5; scenario++)
            {
                Native.Reset();
                var runtime = new RewardAudioRuntime();
                var state = Native.NextSound;
                if (scenario == 0) Native.CreateResult = FMOD.RESULT.ERR_INTERNAL;
                if (scenario == 1) state.MetadataResult = FMOD.RESULT.ERR_INVALID_HANDLE;
                if (scenario == 2) state.Length = 0;
                if (scenario == 3) state.ThrowMetadata = true;
                if (scenario == 4) Native.NextSound = null;
                runtime.LoadRewardSound(new RewardSoundFile { PoolName = "blade", Path = "invalid.wav" });
                Check(runtime.CountRewardSoundClips() == 0 && runtime._fmodSoundsByPath.Count == 0, "Invalid/empty/unreadable native audio must never enter pools or cache.");
                Check(runtime.Log.Warnings.Count == 1 && runtime.Log.Warnings[0].Contains("invalid.wav"), "Load failures must identify the failing file.");
                Check(scenario == 4 || state.ReleaseCalls == 1, "Every allocated failed-load sound must be released.");
                Native.NextSound = new SoundState();
                Native.CreateResult = FMOD.RESULT.OK;
                runtime.LoadRewardSound(new RewardSoundFile { PoolName = "blade", Path = "invalid.wav" });
                Check(runtime.CountRewardSoundClips() == 1, "A failed load must not leave a poisoned cache entry when the path becomes valid.");
                runtime.ReleaseFmodRewardSounds();
            }
        }

        internal static void TestPlaybackAndSelection()
        {
            Native.Reset();
            var runtime = new RewardAudioRuntime();
            var first = Native.NextSound;
            runtime.LoadRewardSound(new RewardSoundFile { PoolName = "blade", Path = "first.wav" });
            Native.NextSound = new SoundState();
            runtime.LoadRewardSound(new RewardSoundFile { PoolName = "blade", Path = "second.wav" });
            runtime.PlayAwardSound(1, null, null, null, null);
            Check(Native.Plays == 1, "A valid FMOD sound must play even when Unity audio is disabled.");
            Check(Native.RoutedToSfx && Native.InitiallyPaused && !Native.Paused, "Playback must begin paused, use the SFX group, and unpause after settings.");
            Check(Math.Abs(Native.Volume - 0.26f) < 0.0001f && Native.Pitch >= Math.Pow(2, -0.35 / 12) && Native.Pitch <= Math.Pow(2, 0.35 / 12), "Preserve range-scaled volume and semitone pitch bounds.");
            Check(Native.Creates == 2 && Native.Locks == 0, "Playback must reuse loaded handles and the available mixer group.");
            string played = runtime._recentRewardSoundPathsByPool["blade"].Peek();
            Check(runtime.PickRewardSound(runtime.Pools).Path != played, "Recent-history exclusion and missing-pool fallback must still work.");
            Time.unscaledTime = 11;
            runtime.PlayAwardSound(1, null, null, null, null);
            Check(Native.Plays == 1, "Cooldown must suppress early playback.");
            Time.unscaledTime = 13;
            Native.PlayResult = FMOD.RESULT.ERR_INTERNAL;
            runtime.PlayAwardSound(1, null, null, null, null);
            Check(Native.Plays == 2 && runtime._recentRewardSoundPathsByPool["blade"].Count == 1, "Failed native playback must not enter repeat history.");
            runtime.Mode = "Off";
            Time.unscaledTime = 20;
            runtime.PlayAwardSound(1, null, null, null, null);
            Check(Native.Plays == 2, "Off must suppress playback.");
            runtime.ReleaseFmodRewardSounds();
            Check(first.ReleaseCalls == 1 && Native.NextSound.ReleaseCalls == 1, "Unload must release every distinct cached sample.");
        }

        internal static void TestMixerOwnership()
        {
            for (int scenario = 0; scenario < 3; scenario++)
            {
                Native.Reset();
                var runtime = new RewardAudioRuntime();
                runtime.LoadRewardSound(new RewardSoundFile { PoolName = "blade", Path = "valid.wav" });
                Native.BusAvailable = scenario != 0;
                Native.GroupAvailable = false;
                if (scenario == 2) Native.LockResult = FMOD.RESULT.ERR_ALREADY_LOCKED;
                runtime.PlayAwardSound(1, null, null, null, null);
                Check(Native.Plays == (scenario == 0 ? 0 : 1), "An unavailable SFX bus must skip playback; owned and borrowed groups must play.");
                runtime.ReleaseFmodRewardSounds();
                Check(Native.Unlocks == (scenario == 1 ? 1 : 0), "Only a bus lock acquired by this plugin may be released.");
            }
        }
    }

    public static class RewardAudioTests
    {
        public static void Run()
        {
            RewardAudioRuntime.TestLoadingAndDisposal();
            RewardAudioRuntime.TestStartupReadiness();
            RewardAudioRuntime.TestInvalidAudio();
            RewardAudioRuntime.TestPlaybackAndSelection();
            RewardAudioRuntime.TestMixerOwnership();
            Console.WriteLine("Killing Blow Mastery executable audio regressions passed (startup readiness, listener/runtime loss, teardown, loading, invalid audio, disposal, pool fallback, repeat history, cooldown, volume, pitch, and mixer ownership).");
        }
    }
}
