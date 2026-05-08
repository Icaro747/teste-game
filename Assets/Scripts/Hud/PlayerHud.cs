using UnityEngine;

[DisallowMultipleComponent]
public class PlayerHud : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponController weaponController;
    [SerializeField] private CrosshairHud crosshairHud;

    [Header("Discovery")]
    [SerializeField] private bool autoFindWeaponController = true;
    [SerializeField] private float weaponSearchInterval = 0.5f;

    private bool hasLastArmedState;
    private bool lastArmedState;
    private float nextWeaponSearchTime;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        UpdateHudState(force: true);
    }

    private void Update()
    {
        TryResolveWeaponController();

        UpdateHudState(force: false);
    }

    public void SetCrosshairVisible(bool visible)
    {
        if (crosshairHud != null)
            crosshairHud.gameObject.SetActive(visible);
    }

    public void SetWeaponController(WeaponController controller)
    {
        weaponController = controller;
        UpdateHudState(force: true);
    }

    public void SetCrosshairHud(CrosshairHud hud)
    {
        crosshairHud = hud;
        crosshairHud?.Refresh();
        UpdateHudState(force: true);
    }

    private void ResolveReferences()
    {
        if (crosshairHud == null)
            crosshairHud = GetComponentInChildren<CrosshairHud>(true);

        TryResolveWeaponController();
    }

    private void TryResolveWeaponController()
    {
        if (weaponController != null || !autoFindWeaponController)
            return;

        if (Time.unscaledTime < nextWeaponSearchTime)
            return;

        nextWeaponSearchTime = Time.unscaledTime + Mathf.Max(0.1f, weaponSearchInterval);
        weaponController = FindAnyObjectByType<WeaponController>();
    }

    private void UpdateHudState(bool force)
    {
        if (crosshairHud == null)
            return;

        bool isArmed = weaponController != null && weaponController.isActiveAndEnabled;
        if (!force && hasLastArmedState && isArmed == lastArmedState)
            return;

        crosshairHud.SetArmed(isArmed);
        lastArmedState = isArmed;
        hasLastArmedState = true;
    }
}
