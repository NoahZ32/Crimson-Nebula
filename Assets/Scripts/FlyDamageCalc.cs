using UnityEngine;

public class FlyDamage : MonoBehaviour
{
    public float damageAmount = 25f;
    public float hitCooldown = 1f;

    private float lastHitTime = -999f;

    void OnCollisionStay(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Player")) return;

        if (Time.time - lastHitTime < hitCooldown) return;

        PlayerStats stats = collision.gameObject.GetComponent<PlayerStats>();
        if (stats == null || stats.IsInvulnerable) return;

        stats.TakeDamage(damageAmount);
        lastHitTime = Time.time;
    }
}
