using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Launches spinning energy discs that travel to max range then automatically return.
/// Each disc hits enemies on both the outbound and return pass.
///
/// Multi-disc: when discCount > 1 (via the Dual Disc upgrade), all disc slots fire
/// simultaneously — disc 0 travels in the player's forward direction, additional discs
/// aim toward the next-nearest available enemies. All discs must return before the
/// weapon can fire again.
///
/// Return speed automatically compensates for player movement so the disc always
/// catches up even when sprinting away.
///
/// Weapon-specific upgrades:
///   Razor Edge   — damage multiplier
///   Long Throw   — max throw range
///   Hyperspin    — outbound travel speed
///   Quick Return — return travel speed
///   Dual Disc    — fires a second disc simultaneously toward the next nearest enemy
/// </summary>
public class BoomerangDisc : WeaponBase
{
    // -------------------------------------------------------------------------
    // Stats
    // -------------------------------------------------------------------------

    [Tooltip("Maximum distance the disc travels before turning back.")]
    public float maxRange    = 18f;

    [Tooltip("Speed of the disc on the outbound pass (units/sec).")]
    public float discSpeed   = 16f;

    [Tooltip("Base return speed (units/sec). Player movement speed is added on top so the disc always catches up.")]
    public float returnSpeed = 14f;

    [Tooltip("Maximum number of discs that can be in flight simultaneously. Increased by Dual Disc upgrade.")]
    public int discCount = 1;

    // -------------------------------------------------------------------------
    // Per-disc state
    // -------------------------------------------------------------------------

    private class DiscState
    {
        public GameObject          disc;
        public Vector3             direction;
        public Vector3             origin;
        public bool                returning;
        public HashSet<EnemyBase>  hitOutbound = new HashSet<EnemyBase>();
        public HashSet<EnemyBase>  hitReturn   = new HashSet<EnemyBase>();
    }

    private readonly List<DiscState> _active = new List<DiscState>();
    private CharacterController      _cc;

    // -------------------------------------------------------------------------
    // WeaponBase overrides
    // -------------------------------------------------------------------------

    protected override void OnWeaponStart()
    {
        weaponName        = "Boomerang Disc";
        weaponDescription = "Spinning disc travels out and returns, hitting enemies twice.";
        rateOfFire        = 0.6f;
        damage            = 1.5f;

        _cc = GetComponent<CharacterController>();
    }

    protected override bool TryFire()
    {
        // Only fire when all disc slots are empty
        if (_active.Count > 0) return false;

        for (int i = 0; i < discCount; i++)
        {
            DiscState state = new DiscState
            {
                origin    = transform.position + Vector3.up,
                direction = GetDiscDirection(i),
                returning = false
            };
            state.disc = CreateDisc();
            state.disc.transform.position = state.origin;
            _active.Add(state);
        }
        SoundManager.Play(SoundEvent.BoomerangThrow);
        return true;
    }

    protected override void WeaponUpdate()
    {
        // Player horizontal speed added to return so the disc always closes the gap
        float playerSpeed = _cc != null
            ? new Vector3(_cc.velocity.x, 0f, _cc.velocity.z).magnitude
            : 0f;

        for (int i = _active.Count - 1; i >= 0; i--)
        {
            DiscState s = _active[i];
            if (s.disc == null) { _active.RemoveAt(i); continue; }

            s.disc.transform.Rotate(Vector3.up, 720f * Time.deltaTime, Space.Self);

            if (s.returning)
            {
                Vector3 toPlayer = (transform.position + Vector3.up) - s.disc.transform.position;
                if (toPlayer.magnitude < 0.7f)
                {
                    SoundManager.Play(SoundEvent.BoomerangReturn);
                    Destroy(s.disc);
                    _active.RemoveAt(i);
                    continue;
                }

                float effectiveReturn = returnSpeed + playerSpeed;
                s.disc.transform.position += toPlayer.normalized * effectiveReturn * Time.deltaTime;
                CheckHits(s, s.hitReturn);
            }
            else
            {
                s.disc.transform.position += s.direction * discSpeed * Time.deltaTime;
                CheckHits(s, s.hitOutbound);

                if (Vector3.Distance(s.disc.transform.position, s.origin) >= maxRange * projectileSize)
                    s.returning = true;
            }
        }
    }

    void OnDestroy()
    {
        foreach (DiscState s in _active)
            if (s.disc != null) Destroy(s.disc);
    }

    public override List<LevelUpChoice> GetUpgrades() => new List<LevelUpChoice>
    {
        new LevelUpChoice { weaponContext = weaponName, displayName = "Razor Edge",  description = "Sharpened disc deals more damage each pass.",            bonusLabel = "+0.4 Dmg Mult",    apply = () => damage       += 0.4f },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Long Throw",  description = "Disc travels further before returning.",                 bonusLabel = "+6 Throw Range",   apply = () => maxRange     += 6f   },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Hyperspin",   description = "Disc moves faster on the outbound pass.",                bonusLabel = "+5 Throw Speed",   apply = () => discSpeed    += 5f   },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Quick Return",description = "Disc returns faster.",                                   bonusLabel = "+5 Return Speed",  apply = () => returnSpeed  += 5f   },
        new LevelUpChoice { weaponContext = weaponName, displayName = "Dual Disc",   description = "Throws a second disc at the next nearest enemy.",        bonusLabel = "+1 Disc",          apply = () => discCount    += 1    },
    };

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    /// <summary>
    /// Returns the throw direction for the given disc index.
    /// Index 0 = player forward; subsequent indices aim at the nearest enemies
    /// (sorted by distance) that aren't already covered by a previous disc.
    /// Falls back to an angular spread if no enemies are available.
    /// </summary>
    private Vector3 GetDiscDirection(int discIndex)
    {
        Vector3 forward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
        if (discIndex == 0) return forward;

        EnemyBase[] all = FindObjectsOfType<EnemyBase>();
        System.Array.Sort(all, (a, b) =>
            (a.transform.position - transform.position).sqrMagnitude
                .CompareTo((b.transform.position - transform.position).sqrMagnitude));

        // Skip enemies already targeted by earlier discs (index 0 = forward, so start from index 1)
        int targetIndex = discIndex;  // discIndex-th nearest enemy
        if (targetIndex < all.Length)
        {
            Vector3 toEnemy = all[targetIndex].transform.position - transform.position;
            toEnemy.y = 0f;
            if (toEnemy != Vector3.zero)
                return toEnemy.normalized;
        }

        // Fallback: evenly spaced angle from forward
        return Quaternion.Euler(0f, 45f * discIndex, 0f) * forward;
    }

    private void CheckHits(DiscState s, HashSet<EnemyBase> hitSet)
    {
        Collider[] cols = Physics.OverlapSphere(s.disc.transform.position, 1.3f * projectileSize);
        foreach (Collider c in cols)
        {
            EnemyBase e = c.GetComponent<EnemyBase>();
            if (e == null || hitSet.Contains(e)) continue;

            float dmg = CalcDamage();
            e.TakeDamage(dmg);
            DamagePopup.Create(e.transform.position + Vector3.up, Mathf.RoundToInt(dmg));
            hitSet.Add(e);
        }
    }

    private GameObject CreateDisc()
    {
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "BoomerangDisc";
        disc.transform.localScale = new Vector3(1.4f, 0.07f, 1.4f) * projectileSize;

        Destroy(disc.GetComponent<Collider>());

        Renderer r = disc.GetComponent<Renderer>();
        if (r != null)
        {
            Color    yellow = new Color(1f, 0.85f, 0.1f);
            Material mat    = GameAssets.CreatePrimitiveMaterial(yellow);
            if (mat != null)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", yellow * 2f);
                r.material = mat;
            }
        }
        return disc;
    }
}
