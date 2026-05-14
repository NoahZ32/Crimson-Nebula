using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Player Level")]
    public int level = 1;
    public int experience = 0;
    public int expToNextLevel = 100;

    [Header("Core Stats")]
    public PlayerStat maxHealth = new PlayerStat("Health", 100f, 20f);
    public PlayerStat speed = new PlayerStat("Speed", 60f, 5f);
    public PlayerStat acceleration = new PlayerStat("Acceleration", 30f, 2f);
    public PlayerStat pitchYaw = new PlayerStat("PitchYaw", 90f, 5f);
    public PlayerStat roll = new PlayerStat("Roll", 120f, 5f);

    [Header("Health")]
    public float currentHealth;

    [Header("Invulnerability")]
    public float invulnerabilityDuration = 1f;
    private float invulnEndTime;

    public bool IsInvulnerable => Time.time < invulnEndTime;

    void Awake()
    {
        currentHealth = maxHealth.currentValue;
    }

    public void TakeDamage(float dmg)
    {
        if (IsInvulnerable) return;

        currentHealth -= dmg;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth.currentValue);

        invulnEndTime = Time.time + invulnerabilityDuration;

        DamagePopup.Create(transform.position, Mathf.RoundToInt(dmg));

        if (currentHealth <= 0f)
            Die();
    }

    private void Die()
    {
        ShipExplosionHandler explosion =
            GetComponent<ShipExplosionHandler>();

        if (explosion != null)
            explosion.ExplodeAndDestroyShip();
        else
            Destroy(gameObject);
    }
}
