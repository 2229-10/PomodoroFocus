using Microsoft.UI.Xaml.Media;
using PomodoroFocus.Models;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace PomodoroFocus.Services;

/// <summary>使用 MediaPlayer 播放内置提示音。</summary>
public sealed class SoundService : IDisposable
{
    private readonly MediaPlayer _player = new();

    public SoundService()
    {
        _player.AudioCategory = MediaPlayerAudioCategory.Alerts;
    }

    public void Play(RingtoneType ringtone, int volume)
    {
        try
        {
            var file = ringtone switch
            {
                RingtoneType.Bell => "Assets/Sounds/bell.wav",
                RingtoneType.Digital => "Assets/Sounds/digital.wav",
                _ => "Assets/Sounds/chime.wav"
            };

            _player.Volume = Math.Clamp(volume, 0, 100) / 100d;
            _player.Source = MediaSource.CreateFromUri(new Uri("ms-appx:///" + file));
            _player.Play();
        }
        catch
        {
            // 音频播放失败不应影响计时流程
        }
    }

    public void Dispose() => _player.Dispose();
}
