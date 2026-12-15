using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class MenuVideoBackground : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public RawImage rawImage;
    public VideoClip videoClip;

    void Awake()
    {
        if (rawImage == null)
        {
            rawImage = GetComponent<RawImage>();
        }

        if (videoPlayer == null)
        {
            videoPlayer = GetComponent<VideoPlayer>();
        }
        if (videoPlayer == null)
        {
            videoPlayer = gameObject.AddComponent<VideoPlayer>();
        }

        // Setup Video Source
        if (videoClip != null)
        {
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = videoClip;
        }
        else
        {
            string videoPath = Path.Combine(Application.dataPath, "Videos", "Background.mp4");
            if (File.Exists(videoPath))
            {
                videoPlayer.source = VideoSource.Url;
                videoPlayer.url = videoPath;
            }
        }

        // Render to texture
        RenderTexture rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
        rt.name = "MenuBackgroundRT";
        rt.Create();

        videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoPlayer.targetTexture = rt;
        videoPlayer.isLooping = true;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.None; // Mute video audio
        videoPlayer.playOnAwake = true;

        if (rawImage != null)
        {
            rawImage.texture = rt;
            rawImage.color = Color.white;
        }

        videoPlayer.Play();
    }
}
