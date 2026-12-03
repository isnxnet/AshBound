using Ashbound.Relics;
using Ashbound.Visuals;
using UnityEngine;

namespace Ashbound.Combat
{
    /// <summary>
    /// Bridges Player CombatHealth damage dealt and RelicInventory upgrades to pooled AshboundCombatVfx bursts.
    /// Zero alteration to combat timings, hitboxes, or damage math.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatVfxHooks : MonoBehaviour
    {
        [SerializeField] private PrisonEnvironmentStyle environmentStyle;

        private CombatHealth health;
        private RelicInventory relics;
        private int lastRelicCount;

        public void Configure(PrisonEnvironmentStyle style)
        {
            environmentStyle = style;
            AshboundCombatVfx.Ensure(style);
        }

        private void Awake()
        {
            health = GetComponent<CombatHealth>();
            relics = GetComponent<RelicInventory>();
            if (environmentStyle != null) AshboundCombatVfx.Ensure(environmentStyle);
            if (health != null) health.DamageDealt += OnDamageDealt;
            if (relics != null) relics.Activated += OnRelicActivated;
        }

        private void OnDestroy()
        {
            if (health != null) health.DamageDealt -= OnDamageDealt;
            if (relics != null) relics.Activated -= OnRelicActivated;
        }

        private void Update()
        {
            if (relics == null) return;
            if (relics.Items.Count > lastRelicCount)
            {
                var latest = relics.Items[relics.Items.Count - 1];
                if (latest?.Definition != null && latest.Definition.id == "iron-soul")
                    AshboundCombatVfx.SpawnRelicVfx("iron-soul", transform.position, Vector2.up, latest.IsUpgraded);
            }
            lastRelicCount = relics.Items.Count;
        }

        private void OnDamageDealt(DamageReceipt receipt) => AshboundCombatVfx.SpawnCombatImpact(receipt);

        private void OnRelicActivated(RelicSlot slot)
        {
            if (slot?.Definition == null) return;
            // Additional subtle light/spark polish if Iron Soul or others fire outside RelicEffects hooks
            if (slot.Definition.id == "iron-soul")
                AshboundCombatVfx.SpawnRelicVfx("iron-soul", transform.position, Vector2.up, slot.IsUpgraded);
        }
    }
}
