using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Awaken.TG.Main.AudioSystem;
using BepInEx.Logging;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace Keenan.TGFoA.BetterMovementAddon
{
    internal sealed class SlideAudioRuntime : IDisposable
    {
        private const float InitializationRetrySeconds = 0.25f;
        private const float InitializationWarningDelaySeconds = 10f;

        private sealed class SurfaceAudioSet
        {
            internal readonly List<Sound> Loops = new List<Sound>();
            internal readonly List<Sound> Starts = new List<Sound>();
            internal readonly List<Sound> Stops = new List<Sound>();
        }

        private sealed class LoopVoice
        {
            internal string Surface;
            internal Channel Channel;
            internal float Fade;
            internal bool FadingOut;
            internal float DiagnosticAt;
            internal bool DiagnosticReported;
        }

        private static readonly Dictionary<string, string> FolderBySurface =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "FTS_Grass", "grass" },
                { "FTS_Gravel", "gravel" },
                { "FTS_Ground", "ground" },
                { "FTS_Mud", "mud" },
                { "FTS_Puddle", "puddle" },
                { "FTS_Snow", "snow" },
                { "FTS_Stone", "stone" },
                { "FTS_Sand", "sand" },
                { "FTS_Wood", "wood" },
                { "FTS_Cloth", "cloth" },
                { "FTS_Metal", "metal" }
            };

        private readonly BetterMovementAddonPlugin _plugin;
        private readonly ManualLogSource _logger;
        private readonly string _audioRoot;
        private readonly Dictionary<string, SurfaceAudioSet> _sets =
            new Dictionary<string, SurfaceAudioSet>(StringComparer.Ordinal);
        private readonly List<Sound> _ownedSounds = new List<Sound>();
        private readonly List<LoopVoice> _loopVoices = new List<LoopVoice>();
        private readonly System.Random _random = new System.Random();

        private ChannelGroup _channelGroup;
        private Bus _sfxBus;
        private readonly SlideSfxRoute _sfxRoute = new SlideSfxRoute();
        private bool _initialized;
        private bool _initializationFailed;
        private bool _initializationStarted;
        private bool _initializationWarningLogged;
        private bool _disposed;
        private float _initializationStartedAt;
        private float _nextInitializationAttemptAt;
        private string _currentSurface;
        private string _requestedSurface;
        private float _nextRouteAttemptAt;
        private float _nextLoopAttemptAt;
        private Vector3 _lastPosition;
        private int _playbackWarnings;
        private int _playbackDiagnostics;

        internal SlideAudioRuntime(
            BetterMovementAddonPlugin plugin,
            ManualLogSource logger,
            string pluginLocation)
        {
            _plugin = plugin;
            _logger = logger;
            string pluginDirectory = Path.GetDirectoryName(pluginLocation)
                ?? AppContext.BaseDirectory;
            _audioRoot = Path.Combine(pluginDirectory, "audio", "slide");
        }

        internal void TryInitialize()
        {
            if (_disposed || _initialized || _initializationFailed)
            {
                return;
            }
            if (!RuntimeManager.IsInitialized)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (!_initializationStarted)
            {
                _initializationStarted = true;
                _initializationStartedAt = now;
            }
            if (now < _nextInitializationAttemptAt)
            {
                return;
            }
            _nextInitializationAttemptAt = now + InitializationRetrySeconds;

            try
            {
                if (!TryResolveSfxChannelGroup())
                {
                    if (!_initializationWarningLogged
                        && now - _initializationStartedAt
                            >= InitializationWarningDelaySeconds)
                    {
                        _initializationWarningLogged = true;
                        _logger.LogWarning(
                            "The game's SFX bus is not ready; slide audio is waiting and will keep retrying.");
                    }
                    return;
                }
                LoadSurfaceAudio();
                _initialized = true;
                _logger.LogInfo(
                    "Loaded "
                    + _ownedSounds.Count
                    + " slide WAV(s) across "
                    + _sets.Count
                    + " terrain surface(s) from '"
                    + _audioRoot
                    + "'.");
            }
            catch (Exception exception)
            {
                _initializationFailed = true;
                _logger.LogError(
                    "Slide audio initialization failed: "
                    + exception.GetBaseException().Message);
            }
        }

        internal void SwitchSurface(string requestedSurface, Vector3 position)
        {
            if (!_initialized || _disposed || string.IsNullOrWhiteSpace(requestedSurface))
            {
                return;
            }

            string surface = ResolvePlayableSurface(requestedSurface);
            _requestedSurface = surface;
            if (!TryResolveSfxChannelGroup() || Time.unscaledTime < _nextLoopAttemptAt)
            {
                return;
            }
            if (surface == null || string.Equals(surface, _currentSurface, StringComparison.Ordinal))
            {
                return;
            }

            _lastPosition = position;
            MarkAllLoopsForFadeOut();
            SurfaceAudioSet set = _sets[surface];
            PlayOneShot(set.Starts, position, _plugin.Volume);

            bool loopStarted = false;
            Sound loopSound;
            if (TrySelect(set.Loops, out loopSound))
            {
                Channel channel;
                if (TryPlaySound(loopSound, true, position, 0f, 1f, out channel))
                {
                    loopStarted = true;
                    _loopVoices.Add(new LoopVoice
                    {
                        Surface = surface,
                        Channel = channel,
                        Fade = _plugin.CrossfadeSeconds <= 0f ? 1f : 0f,
                        FadingOut = false,
                        DiagnosticAt = Time.unscaledTime + 0.1f
                    });
                }
            }

            _currentSurface = loopStarted ? surface : null;
            _nextLoopAttemptAt = loopStarted ? 0f : Time.unscaledTime + InitializationRetrySeconds;
            if (_plugin.DiagnosticsEnabled)
            {
                _logger.LogInfo(
                    "Slide surface changed from "
                    + requestedSurface
                    + " to playable set "
                    + surface
                    + "; loopStarted=" + loopStarted + ".");
            }
        }

        internal void EndSlide(Vector3 position)
        {
            _lastPosition = position;
            _requestedSurface = null;
            if (_initialized
                && _currentSurface != null
                && _sets.TryGetValue(_currentSurface, out SurfaceAudioSet set))
            {
                PlayOneShot(set.Stops, position, _plugin.Volume);
            }

            _currentSurface = null;
            MarkAllLoopsForFadeOut();
        }

        internal void Update(
            Vector3 position,
            Vector3 velocity,
            float horizontalSpeed,
            bool paused)
        {
            if (!_initialized || _disposed)
            {
                return;
            }

            _lastPosition = position;
            if (!TryResolveSfxChannelGroup())
            {
                return;
            }
            if (!paused && _requestedSurface != null && _currentSurface == null)
            {
                SwitchSurface(_requestedSurface, position);
            }
            float speedT = Mathf.InverseLerp(3f, 12f, horizontalSpeed);
            float volumeScale = Mathf.Lerp(
                _plugin.MinimumSpeedVolumeScale,
                1f,
                speedT);
            float pitchOffset = _plugin.PitchBySpeed;
            float pitch = Mathf.Lerp(1f - pitchOffset, 1f + pitchOffset, speedT);
            float targetVolume = paused ? 0f : _plugin.Volume * volumeScale;
            float crossfade = _plugin.CrossfadeSeconds;
            float fadeStep = crossfade <= 0f
                ? 1f
                : Time.unscaledDeltaTime / crossfade;

            VECTOR fmodPosition = ToFmodVector(position);
            VECTOR fmodVelocity = ToFmodVector(velocity);
            for (int index = _loopVoices.Count - 1; index >= 0; index--)
            {
                LoopVoice voice = _loopVoices[index];
                bool playing = false;
                RESULT result = voice.Channel.hasHandle()
                    ? voice.Channel.isPlaying(out playing)
                    : RESULT.ERR_INVALID_HANDLE;
                if (result != RESULT.OK || !playing)
                {
                    if (!voice.FadingOut)
                    {
                        _currentSurface = null;
                    }
                    _loopVoices.RemoveAt(index);
                    continue;
                }

                voice.Fade = voice.FadingOut
                    ? Mathf.Max(0f, voice.Fade - fadeStep)
                    : Mathf.Min(1f, voice.Fade + fadeStep);
                result = voice.Channel.set3DAttributes(ref fmodPosition, ref fmodVelocity);
                if (result == RESULT.OK)
                {
                    result = voice.Channel.set3DMinMaxDistance(
                        _plugin.MinimumDistance,
                        _plugin.MaximumDistance);
                }
                if (result == RESULT.OK)
                {
                    result = voice.Channel.setPitch(Mathf.Max(0.01f, pitch));
                }
                if (result == RESULT.OK)
                {
                    result = voice.Channel.setVolume(targetVolume * voice.Fade);
                }
                if (result != RESULT.OK)
                {
                    voice.Channel.stop();
                    if (!voice.FadingOut)
                    {
                        _currentSurface = null;
                        _nextLoopAttemptAt = Time.unscaledTime + InitializationRetrySeconds;
                    }
                    _loopVoices.RemoveAt(index);
                    WarnPlayback("FMOD lost a slide channel; retrying playback: " + result + ".");
                    continue;
                }
                LogPlaybackDiagnostic(voice, position);

                if (voice.FadingOut && voice.Fade <= 0f)
                {
                    voice.Channel.stop();
                    _loopVoices.RemoveAt(index);
                }
            }
        }

        private void LogPlaybackDiagnostic(LoopVoice voice, Vector3 position)
        {
            if (!_plugin.DiagnosticsEnabled || voice.DiagnosticReported
                || _playbackDiagnostics >= 32 || Time.unscaledTime < voice.DiagnosticAt)
            {
                return;
            }

            // Observe after the mixer has had time to process the start command.
            // These queries do not change the game's mixer or listener state.
            voice.DiagnosticReported = true;
            _playbackDiagnostics++;
            bool playing, virtualVoice, paused, muted, busPaused, busMuted;
            float volume, audibility, busVolume, busFinalVolume, groupVolume;
            bool groupPaused, groupMuted;
            RESULT playingResult = voice.Channel.isPlaying(out playing);
            RESULT virtualResult = voice.Channel.isVirtual(out virtualVoice);
            RESULT pausedResult = voice.Channel.getPaused(out paused);
            RESULT muteResult = voice.Channel.getMute(out muted);
            RESULT volumeResult = voice.Channel.getVolume(out volume);
            RESULT audibilityResult = voice.Channel.getAudibility(out audibility);
            RESULT busVolumeResult = _sfxBus.getVolume(out busVolume, out busFinalVolume);
            RESULT busPausedResult = _sfxBus.getPaused(out busPaused);
            RESULT busMuteResult = _sfxBus.getMute(out busMuted);
            RESULT groupVolumeResult = _channelGroup.getVolume(out groupVolume);
            RESULT groupPausedResult = _channelGroup.getPaused(out groupPaused);
            RESULT groupMuteResult = _channelGroup.getMute(out groupMuted);
            VECTOR listener, velocity, forward, up;
            RESULT listenerResult = RuntimeManager.CoreSystem.get3DListenerAttributes(
                0, out listener, out velocity, out forward, out up);
            float distance = listenerResult == RESULT.OK
                ? Vector3.Distance(position, new Vector3(listener.x, listener.y, listener.z))
                : float.NaN;
            _logger.LogInfo(string.Format(CultureInfo.InvariantCulture,
                "Slide playback: surface={0}; playing={1}/{2}; virtual={3}/{4}; "
                + "paused={5}/{6}; mute={7}/{8}; volume={9:F3}/{10}; audibility={11:F4}/{12}; "
                + "SFXvolume={13:F3},final={14:F3}/{15}; SFXpaused={16}/{17}; SFXmute={18}/{19}; "
                + "groupVolume={20:F3}/{21}; groupPaused={22}/{23}; groupMute={24}/{25}; "
                + "listenerDistance={26:F2}/{27}; maxDistance={28:F2}; fade={29:F2}; fadingOut={30}.",
                voice.Surface, playing, playingResult, virtualVoice, virtualResult,
                paused, pausedResult, muted, muteResult, volume, volumeResult,
                audibility, audibilityResult, busVolume, busFinalVolume, busVolumeResult,
                busPaused, busPausedResult, busMuted, busMuteResult,
                groupVolume, groupVolumeResult, groupPaused, groupPausedResult,
                groupMuted, groupMuteResult, distance, listenerResult,
                _plugin.MaximumDistance, voice.Fade, voice.FadingOut));
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopLoopVoices();
            _requestedSurface = null;

            for (int index = 0; index < _ownedSounds.Count; index++)
            {
                Sound sound = _ownedSounds[index];
                if (sound.hasHandle())
                {
                    sound.release();
                }
            }
            _ownedSounds.Clear();
            _sets.Clear();
            _sfxRoute.Dispose();
            _sfxBus = default(Bus);
            _channelGroup = default(ChannelGroup);
        }

        private void StopLoopVoices()
        {
            for (int index = 0; index < _loopVoices.Count; index++)
            {
                Channel channel = _loopVoices[index].Channel;
                if (channel.hasHandle())
                {
                    channel.stop();
                }
            }
            _loopVoices.Clear();
            _currentSurface = null;
        }

        private bool TryResolveSfxChannelGroup()
        {
            if (Time.unscaledTime < _nextRouteAttemptAt)
            {
                return false;
            }
            Bus sfxBus;
            if (!BusGroup.SFX.TryGetBus(out sfxBus))
            {
                sfxBus = default(Bus);
            }
            ChannelGroup group;
            bool ready = _sfxRoute.TryResolve(sfxBus, out group);
            if (_channelGroup.handle != group.handle || _sfxBus.handle != sfxBus.handle)
            {
                if (_channelGroup.hasHandle() && _initialized)
                {
                    WarnPlayback("The slide SFX route changed or became unavailable; recovering playback.");
                }
                StopLoopVoices();
            }
            _sfxBus = sfxBus;
            _channelGroup = group;
            _nextRouteAttemptAt = ready ? 0f : Time.unscaledTime + InitializationRetrySeconds;
            return ready;
        }

        private void LoadSurfaceAudio()
        {
            if (!Directory.Exists(_audioRoot))
            {
                throw new DirectoryNotFoundException(
                    "Slide audio root does not exist: " + _audioRoot);
            }

            foreach (KeyValuePair<string, string> mapping in FolderBySurface)
            {
                string folder = Path.Combine(_audioRoot, mapping.Value);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                SurfaceAudioSet set = new SurfaceAudioSet();
                string[] paths = Directory.EnumerateFiles(
                        folder,
                        "*.wav",
                        SearchOption.TopDirectoryOnly)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                for (int index = 0; index < paths.Length; index++)
                {
                    string path = paths[index];
                    string fileName = Path.GetFileNameWithoutExtension(path);
                    bool start = fileName.IndexOf("_start_", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool stop = fileName.IndexOf("_stop_", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool loop = fileName.IndexOf("_loop_", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!start && !stop && !loop)
                    {
                        _logger.LogWarning(
                            "Ignoring slide WAV without _loop_, _start_, or _stop_ in its name: "
                            + path);
                        continue;
                    }

                    Sound sound;
                    if (!TryCreateSound(path, loop, out sound))
                    {
                        continue;
                    }

                    _ownedSounds.Add(sound);
                    if (start)
                    {
                        set.Starts.Add(sound);
                    }
                    else if (stop)
                    {
                        set.Stops.Add(sound);
                    }
                    else
                    {
                        set.Loops.Add(sound);
                    }
                }

                if (set.Loops.Count > 0)
                {
                    _sets[mapping.Key] = set;
                }
                else if (paths.Length > 0)
                {
                    _logger.LogWarning(
                        "Slide surface folder has no playable _loop_ WAV: " + folder);
                }
            }

            if (_sets.Count == 0)
            {
                throw new InvalidDataException(
                    "No slide surface folder contains a playable _loop_ WAV.");
            }
        }

        private bool TryCreateSound(string path, bool loop, out Sound sound)
        {
            MODE mode = MODE.DEFAULT
                | MODE._3D
                | MODE._3D_WORLDRELATIVE
                | MODE._3D_LINEARROLLOFF
                | MODE.CREATESAMPLE
                | (loop ? MODE.LOOP_NORMAL : MODE.LOOP_OFF);
            RESULT result = RuntimeManager.CoreSystem.createSound(path, mode, out sound);
            if (result == RESULT.OK && sound.hasHandle())
            {
                return true;
            }

            _logger.LogWarning(
                "FMOD could not load slide WAV '"
                + path
                + "': "
                + result
                + ".");
            sound = default(Sound);
            return false;
        }

        private string ResolvePlayableSurface(string requestedSurface)
        {
            if (_sets.ContainsKey(requestedSurface))
            {
                return requestedSurface;
            }
            if (_sets.ContainsKey("FTS_Ground"))
            {
                if (_plugin.DiagnosticsEnabled)
                {
                    _logger.LogInfo(
                        "No slide audio set is available for "
                        + requestedSurface
                        + "; using FTS_Ground.");
                }
                return "FTS_Ground";
            }
            return null;
        }

        private void MarkAllLoopsForFadeOut()
        {
            for (int index = 0; index < _loopVoices.Count; index++)
            {
                _loopVoices[index].FadingOut = true;
            }
        }

        private void PlayOneShot(List<Sound> sounds, Vector3 position, float volume)
        {
            Sound sound;
            if (!TrySelect(sounds, out sound))
            {
                return;
            }

            Channel ignored;
            TryPlaySound(sound, false, position, volume, 1f, out ignored);
        }

        private bool TryPlaySound(
            Sound sound,
            bool looping,
            Vector3 position,
            float volume,
            float pitch,
            out Channel channel)
        {
            channel = default(Channel);
            if (!TryResolveSfxChannelGroup())
            {
                return false;
            }
            RESULT playResult = RuntimeManager.CoreSystem.playSound(
                sound,
                _channelGroup,
                true,
                out channel);
            if (playResult != RESULT.OK || !channel.hasHandle())
            {
                WarnPlayback(
                    "FMOD could not start "
                    + (looping ? "looping" : "one-shot")
                    + " slide audio: "
                    + playResult
                    + ".");
                return false;
            }

            VECTOR fmodPosition = ToFmodVector(position);
            VECTOR fmodVelocity = ToFmodVector(Vector3.zero);
            RESULT result = channel.set3DAttributes(ref fmodPosition, ref fmodVelocity);
            if (result == RESULT.OK)
            {
                result = channel.set3DMinMaxDistance(
                    _plugin.MinimumDistance,
                    _plugin.MaximumDistance);
            }
            if (result == RESULT.OK)
            {
                result = channel.setVolume(Mathf.Clamp01(volume));
            }
            if (result == RESULT.OK)
            {
                result = channel.setPitch(Mathf.Max(0.01f, pitch));
            }
            if (result == RESULT.OK)
            {
                result = channel.setPaused(false);
            }
            if (result == RESULT.OK)
            {
                return true;
            }

            channel.stop();
            WarnPlayback("FMOD could not configure slide audio: " + result + ".");
            channel = default(Channel);
            return false;
        }

        private bool TrySelect(List<Sound> sounds, out Sound sound)
        {
            if (sounds == null || sounds.Count == 0)
            {
                sound = default(Sound);
                return false;
            }

            sound = sounds[_random.Next(sounds.Count)];
            return true;
        }

        private static VECTOR ToFmodVector(Vector3 vector)
        {
            return new VECTOR
            {
                x = vector.x,
                y = vector.y,
                z = vector.z
            };
        }

        private void WarnPlayback(string message)
        {
            if (_playbackWarnings >= 5)
            {
                return;
            }

            _playbackWarnings++;
            _logger.LogWarning(message);
            if (_playbackWarnings == 5)
            {
                _logger.LogWarning(
                    "Further slide-audio playback warnings are suppressed for this session.");
            }
        }
    }
}
