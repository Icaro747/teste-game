using UnityEngine;
using UnityEngine.InputSystem;

// Script de teste simples — conecta Input do mouse ao WeaponController.
// Adicione no mesmo GameObject que tem o WeaponController.
//   Clique esquerdo mantido = disparo
//   R = recarregar manualmente
[RequireComponent(typeof(WeaponController))]
public class WeaponInputTest : MonoBehaviour
{
    private WeaponController _weapon;

    private void Awake() => _weapon = GetComponent<WeaponController>();

    private void Update()
    {
        bool held    = Mouse.current.leftButton.isPressed;
        bool pressed = Mouse.current.leftButton.wasPressedThisFrame;

        _weapon.TryFire(held, pressed);

        if (Keyboard.current.rKey.wasPressedThisFrame)
            _weapon.TryReload();
    }

    private void OnGUI()
    {
        GUI.color = Color.white;
        GUI.Label(new Rect(10, 10, 300, 20), $"Ammo : {_weapon.AmmoRatio * 100:F0}%");
        GUI.Label(new Rect(10, 30, 300, 20), $"Calor: {_weapon.HeatRatio  * 100:F0}%");
        GUI.Label(new Rect(10, 50, 300, 20), _weapon.IsReloading ? "RECARREGANDO..." : "");
        GUI.Label(new Rect(10, 70, 300, 20), "[LMB] Atirar   [R] Recarregar");
    }
}
