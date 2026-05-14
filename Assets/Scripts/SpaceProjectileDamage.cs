using UnityEngine;

/// <summary>
/// Carried by SpaceInterceptor projectiles.
/// Deals damage to the player ship on contact, then destroys itself.
/// </summary>
public class SpaceProjectileDamage : MonoBehaviour
{
    public float damage = 8f;

    void OnTriggerEnter(Collider other)
    {
        ApplyDamage(other.gameObject);
    }

    void OnCollisionEnter(Collision col)
    {
        ApplyDamage(col.gameObject);
        Destroy(gameObject);
    }

    private void ApplyDamage(GameObject hit)
    {
        PlayerStats stats = hit.GetComponent<PlayerStats>()
                         ?? hit.GetComponentInParent<PlayerStats>();
        if (stats != null)
        {
            stats.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
