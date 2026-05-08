using UnityEngine;

// Inimigo de teste — implanta IDamageable e exibe o dano no Console.
// Adicione este componente em qualquer GameObject com Collider.
public class DummyEnemy : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;
    private float _hp;

    private void Awake() => _hp = maxHealth;

    public void TakeDamage(float amount, PayloadPartSO payload = null)
    {
        _hp -= amount;
        _hp  = Mathf.Clamp(_hp, 0f, maxHealth);

        string payloadName = payload != null ? payload.partName : "sem payload";
        Debug.Log($"[DummyEnemy] {name} — dano recebido: {amount:F2} ({payloadName}) " +
                  $"| HP: {_hp:F1}/{maxHealth}");

        if (_hp <= 0f)
            Debug.Log($"[DummyEnemy] {name} foi eliminado!");
    }

    // Exibe a barra de vida no Game View (apenas para debug visual)
    private void OnGUI()
    {
        if (Camera.main == null) return;
        Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.5f);
        if (screenPos.z < 0) return;

        float ratio  = _hp / maxHealth;
        float barW   = 80f;
        float barH   = 10f;
        float x      = screenPos.x - barW * 0.5f;
        float y      = Screen.height - screenPos.y;

        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(x - 1, y - 1, barW + 2, barH + 2), Texture2D.whiteTexture);
        GUI.color = Color.Lerp(Color.red, Color.green, ratio);
        GUI.DrawTexture(new Rect(x, y, barW * ratio, barH), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(x, y - 14, barW, 14), $"{_hp:F0}/{maxHealth}");
    }
}
