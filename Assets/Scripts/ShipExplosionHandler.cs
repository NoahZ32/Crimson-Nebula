using UnityEngine;
using System.Collections;

public class ShipExplosionHandler : MonoBehaviour
{
    [Tooltip("Explosion prefab with a ParticleSystem")]
    public GameObject explosionPrefab;

    public void ExplodeAndDestroyShip()
    {
        Debug.Log("EXPLOSION SPAWNED!");
        if (!explosionPrefab)
        {
            Debug.LogError("Explosion prefab NOT assigned!");
            Destroy(gameObject);
            return;
        }

        // Spawn explosion at ship center
        GameObject explosion =
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);

        ParticleSystem ps = explosion.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            ps.Play();
            Destroy(explosion, ps.main.duration + ps.main.startLifetime.constantMax);
        }

        // Delay ship destruction by one frame so explosion can render
        StartCoroutine(DestroyNextFrame());
    }

    private IEnumerator DestroyNextFrame()
    {
        yield return null; // wait ONE frame
        Destroy(gameObject);
    }
}
