using UnityEngine;

public class HandSurfaceAudio : MonoBehaviour
{
    public AudioSource handAudioSource;
    public AudioClip[] grassHitClips;
    public float minCooldown = 0.12f;
    private float lastHitTime;

    void OnCollisionEnter(Collision collision)
    {
        if (Time.time - lastHitTime < minCooldown) return;

        if (collision.gameObject.CompareTag("Grass") || collision.gameObject.layer == 0)
        {
            PlayRandomGrassHit();
            lastHitTime = Time.time;
        }
    }

    public void PlayRandomGrassHit()
    {
        if (grassHitClips == null || grassHitClips.Length == 0 || handAudioSource == null) return;

        AudioClip clip = grassHitClips[Random.Range(0, grassHitClips.Length)];
        handAudioSource.pitch = Random.Range(0.9f, 1.1f);
        handAudioSource.PlayOneShot(clip, 0.7f);
    }
}
