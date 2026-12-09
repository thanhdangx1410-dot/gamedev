using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ShooterGame
{
    public class MainMenuVideoBackground : MonoBehaviour
    {
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private RawImage targetRawImage;
        [SerializeField] private AspectRatioFitter aspectFitter;

        private void Start()
        {
            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted += OnVideoPrepared;
                SyncVolume();
                if (!videoPlayer.isPrepared)
                {
                    videoPlayer.Prepare();
                }
                else
                {
                    OnVideoPrepared(videoPlayer);
                }
            }

            if (GameSettingsManager.Instance != null)
            {
                GameSettingsManager.Instance.OnSettingsChanged += SyncVolume;
            }
        }

        private void OnDestroy()
        {
            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted -= OnVideoPrepared;
            }
            if (GameSettingsManager.Instance != null)
            {
                GameSettingsManager.Instance.OnSettingsChanged -= SyncVolume;
            }
        }

        private void OnVideoPrepared(VideoPlayer vp)
        {
            if (aspectFitter != null && vp.width > 0 && vp.height > 0)
            {
                aspectFitter.aspectRatio = (float)vp.width / vp.height;
            }
            if (targetRawImage != null && vp.targetTexture != null)
            {
                targetRawImage.texture = vp.targetTexture;
            }
            vp.Play();
        }

        private void SyncVolume()
        {
            if (videoPlayer == null) return;
            float vol = GameSettingsManager.Instance != null ? GameSettingsManager.Instance.MasterVolume : 1.0f;
            if (videoPlayer.audioTrackCount > 0)
            {
                videoPlayer.SetDirectAudioVolume(0, vol);
            }
        }
    }
}
