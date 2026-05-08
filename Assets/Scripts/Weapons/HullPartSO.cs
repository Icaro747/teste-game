using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Hull")]
public class HullPartSO : WeaponPartSO
{
    public enum HullType { Impact, Rubber, SuperRubber, Burr }

    public HullType hullType;
    public int      maxBounces;    // SuperRubber: quantas vezes ricocheteía
    public float    stickDuration; // Burr: segundos grudado antes de cair (0 = permanente)
}
