using UnityEngine;

public static class AdAudioController
{
    private static int _pauseDepth;
    private static bool _previousPause;
    private static float _previousVolume = 1f;

    public static void PauseGameAudioForAd()
    {
        if (_pauseDepth == 0)
        {
            _previousPause = AudioListener.pause;
            _previousVolume = AudioListener.volume;
            AudioListener.pause = true;
            AudioListener.volume = 0f;
            YandexSdkBridge.NotifyAdStarted();
        }

        _pauseDepth++;
    }

    public static void ResumeGameAudioAfterAd()
    {
        if (_pauseDepth <= 0)
        {
            _pauseDepth = 0;
            return;
        }

        _pauseDepth--;
        if (_pauseDepth > 0) return;

        AudioListener.pause = _previousPause;
        AudioListener.volume = _previousVolume;
        YandexSdkBridge.NotifyAdFinished();
    }
}
