using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class ModificationStation : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private WeaponPartDatabaseSO partDatabase;
    [SerializeField] private WeaponModificationPanel modPanel;
    [SerializeField] private string promptText = "Pressione [E] para modificar arma";
    [SerializeField] private string playerTag = "Player";

    private PlayerCharacterInput _playerInput;
    private WeaponController     _playerWeapon;
    private bool                 _playerInRange;
    private Text                 _promptLabel;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;

        if (modPanel == null)
            modPanel = FindAnyObjectByType<WeaponModificationPanel>();

        BuildWorldPrompt();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        _playerInput  = other.GetComponentInParent<PlayerCharacterInput>() ?? other.GetComponent<PlayerCharacterInput>();
        _playerWeapon = other.GetComponentInParent<WeaponController>()     ?? other.GetComponent<WeaponController>();

        if (_playerInput == null)
            _playerInput = FindAnyObjectByType<PlayerCharacterInput>();
        if (_playerWeapon == null)
            _playerWeapon = FindAnyObjectByType<WeaponController>();

        _playerInRange = true;
        ShowPrompt(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        _playerInRange = false;
        ShowPrompt(false);

        if (modPanel != null && modPanel.IsOpen)
            modPanel.Close();
    }

    public void TryInteract()
    {
        if (!_playerInRange) return;
        if (modPanel != null && modPanel.IsOpen) return;
        if (_playerWeapon == null || partDatabase == null) return;

        ShowPrompt(false);
        modPanel.Open(_playerWeapon, partDatabase);
    }

    private void ShowPrompt(bool visible)
    {
        if (_promptLabel != null)
            _promptLabel.transform.parent.gameObject.SetActive(visible);
    }

    // Builds a world-space canvas child that floats above the station
    private void BuildWorldPrompt()
    {
        var canvasGO = new GameObject("PromptCanvas");
        canvasGO.transform.SetParent(transform, false);
        canvasGO.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        canvasGO.transform.localScale    = Vector3.one * 0.01f;

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var canvasRT = canvasGO.GetComponent<RectTransform>();
        canvasRT.sizeDelta = new Vector2(300f, 50f);

        // Background pill
        var bgGO = new GameObject("Background", typeof(RectTransform));
        bgGO.transform.SetParent(canvasGO.transform, false);
        var bgRT = bgGO.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one; bgRT.sizeDelta = Vector2.zero;
        var bgImg = bgGO.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.7f);

        // Label
        var labelGO = new GameObject("Label", typeof(RectTransform));
        labelGO.transform.SetParent(canvasGO.transform, false);
        var labelRT = labelGO.GetComponent<RectTransform>();
        labelRT.anchorMin = Vector2.zero; labelRT.anchorMax = Vector2.one;
        labelRT.offsetMin = new Vector2(8f, 2f); labelRT.offsetMax = new Vector2(-8f, -2f);
        _promptLabel = labelGO.AddComponent<Text>();
        _promptLabel.text      = promptText;
        _promptLabel.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _promptLabel.fontSize  = 18;
        _promptLabel.color     = Color.yellow;
        _promptLabel.alignment = TextAnchor.MiddleCenter;

        // Face camera via LookAt each frame
        canvasGO.AddComponent<FaceCamera>();

        canvasGO.SetActive(false);
    }
}
