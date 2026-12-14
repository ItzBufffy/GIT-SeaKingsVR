using UnityEngine;

public class OceanMusicTrigger : MonoBehaviour
{
    [Header("Audio Settings")]
    public AudioSource oceanMusicSource;
    public float maxVolume = 0.5f;
    public float fadeSpeed = 1.5f;

    private bool isInSea = false;

    void Update()
    {
        if (oceanMusicSource == null) return;

        if (isInSea)
        {
            if (!oceanMusicSource.isPlaying)
            {
                oceanMusicSource.Play();
            }

            oceanMusicSource.volume = Mathf.MoveTowards(oceanMusicSource.volume, maxVolume, fadeSpeed * Time.deltaTime);
        }
        else
        {
            oceanMusicSource.volume = Mathf.MoveTowards(oceanMusicSource.volume, 0f, fadeSpeed * Time.deltaTime);

            if (oceanMusicSource.volume <= 0.01f && oceanMusicSource.isPlaying)
            {
                oceanMusicSource.Pause();
            }
        }
    }

    public void SetInSea(bool state)
    {
        isInSea = state;
    }
}
