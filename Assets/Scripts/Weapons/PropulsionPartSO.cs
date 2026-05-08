using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Propulsion")]
public class PropulsionPartSO : WeaponPartSO
{
    public enum PropulsionType
    {
        Rocket, Lobbed, Agile, Corkscrew,
        Turbo, SuperSlow, Mortar, Scuttle, SuperScuttle
    }
    public PropulsionType propType;
    public float projectileSpeed;
}
