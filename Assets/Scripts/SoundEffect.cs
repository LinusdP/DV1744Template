using UnityEngine;

/// <summary>En enkel effekt som kan anropas från kod eller ett UnityEvent.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class SoundEffect : MonoBehaviour
{
    [SerializeField] private AudioClip clip;
    [Tooltip("Ljudets källa och licens. Referensen gör att texten följer med vid prefabexport.")]
    [SerializeField] private TextAsset credits;

    private AudioSource audioSource;

    private void Reset()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
    }

    public void Play()
    {
        if (clip == null) return;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        audioSource.PlayOneShot(clip);
    }
}
