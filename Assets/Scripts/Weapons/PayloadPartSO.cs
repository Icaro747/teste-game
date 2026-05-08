using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Payload")]
public class PayloadPartSO : WeaponPartSO
{
    public enum PayloadType { Slug, Tesla, Health, Pyro, TheJuice }
    public PayloadType type;
    public float dotDamagePerSecond;
    public float healValue;
    public float buffDamageBonus;
    public float chainRadius;
    public float shieldDamageMultiplier;
}
