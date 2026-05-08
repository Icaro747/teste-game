using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Sight")]
public class SightPartSO : WeaponPartSO
{
    public float zoomMultiplier;
    public bool  showHealthBars;
    public bool  xRayVision;
    public bool  laserGuidance;
    public bool  remoteControl;
}
