
using UnityEngine;

public class ExitPortal : MonoBehaviour
{
    public AudioSource source;
    public AudioClip portalSound;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            source.PlayOneShot(portalSound);
        }
    }
}
