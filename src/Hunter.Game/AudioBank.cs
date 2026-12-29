using Hunter.Sim;
using Microsoft.Xna.Framework.Audio;

namespace Hunter.Game;

/// <summary>Procedural synth SFX and looping synth music track with independent volume/toggle controls.</summary>
public sealed class AudioBank : IDisposable
{
    readonly SoundEffect? _assaultRifleShot;
    readonly SoundEffect? _hunterHit;
    readonly SoundEffect? _enemyHit;
    readonly SoundEffect? _enemyKill;
    readonly SoundEffect? _musicEffect;
    readonly SoundEffectInstance? _musicInstance;

    float _sfxVolume = 0.8f;
    float _musicVolume = 0.45f;
    bool _musicEnabled = true;

    public float SfxVolume
    {
        get => _sfxVolume;
        set => _sfxVolume = Math.Clamp(value, 0f, 1f);
    }

    public float MusicVolume
    {
        get => _musicVolume;
        set
        {
            _musicVolume = Math.Clamp(value, 0f, 1f);
            if (_musicInstance != null) _musicInstance.Volume = _musicEnabled ? _musicVolume : 0f;
        }
    }

    public bool MusicEnabled
    {
        get => _musicEnabled;
        set
        {
            _musicEnabled = value;
            if (_musicInstance == null) return;
            if (_musicEnabled)
            {
                _musicInstance.Volume = _musicVolume;
                if (_musicInstance.State != SoundState.Playing) _musicInstance.Play();
            }
            else
            {
                _musicInstance.Pause();
            }
        }
    }

    public AudioBank()
    {
        _assaultRifleShot = TryCreate(SynthWave.CreateAssaultRifleShot());
        _hunterHit = TryCreate(SynthWave.CreateHunterHit());
        _enemyHit = TryCreate(SynthWave.CreateEnemyHit());
        _enemyKill = TryCreate(SynthWave.CreateEnemyKill());
        _musicEffect = TryCreate(SynthWave.CreateMusicLoop());
        if (_musicEffect != null)
        {
            _musicInstance = _musicEffect.CreateInstance();
            _musicInstance.IsLooped = true;
            _musicInstance.Volume = _musicEnabled ? _musicVolume : 0f;
            if (_musicEnabled) _musicInstance.Play();
        }
    }

    public void PlayShot(float pitch, float volume) =>
        _assaultRifleShot?.Play(Math.Clamp(volume * _sfxVolume, 0f, 1f), Math.Clamp(pitch, -1f, 1f), 0f);

    public void PlayHunterHit() => _hunterHit?.Play(_sfxVolume, 0f, 0f);
    public void PlayEnemyHit() => _enemyHit?.Play(_sfxVolume * 0.7f, 0f, 0f);
    public void PlayEnemyKill() => _enemyKill?.Play(_sfxVolume * 0.9f, 0f, 0f);

    static SoundEffect? TryCreate(byte[] pcm)
    {
        try
        {
            return new SoundEffect(pcm, SynthWave.SampleRate, AudioChannels.Mono);
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        _musicInstance?.Dispose();
        _musicEffect?.Dispose();
        _assaultRifleShot?.Dispose();
        _hunterHit?.Dispose();
        _enemyHit?.Dispose();
        _enemyKill?.Dispose();
    }
}
