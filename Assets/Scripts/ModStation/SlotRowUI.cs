using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SlotRowUI : MonoBehaviour
{
    public SlotIdentifier Slot { get; private set; }
    public WeaponPartSO SelectedPart => GetSelectedPart();

    public event Action<SlotIdentifier, WeaponPartSO> OnSelectionChanged;
    public event Action<SlotRowUI> OnFocused;

    private List<WeaponPartSO> _parts;
    private int _currentIndex; // -1 = Nenhum, 0..N-1 = indice em _parts
    private Image _rowBackground;
    private Image _partNameBackground;
    private Text _slotLabelText;
    private Text _partNameText;
    private Button _prevBtn;
    private Button _nextBtn;
    private bool _focused;

    private static readonly Dictionary<SlotIdentifier, string> _slotNames = new Dictionary<SlotIdentifier, string>
    {
        { SlotIdentifier.Stock,      "Coronha"      },
        { SlotIdentifier.Sight,      "Mira"         },
        { SlotIdentifier.Trigger,    "Gatilho"      },
        { SlotIdentifier.Payload,    "Carga"        },
        { SlotIdentifier.Magazine,   "Pente"        },
        { SlotIdentifier.Barrel,     "Cano"         },
        { SlotIdentifier.Dynamic,    "Dinamico"     },
        { SlotIdentifier.Cooling,    "Resfriamento" },
        { SlotIdentifier.Propulsion, "Propulsao"    },
        { SlotIdentifier.Hull,       "Casco"        },
        { SlotIdentifier.Detonator,  "Detonador"    },
        { SlotIdentifier.Dispersion, "Dispersao"    },
    };

    public void Initialize(SlotIdentifier slot, List<WeaponPartSO> availableParts, WeaponPartSO currentPart)
    {
        Slot = slot;
        _parts = availableParts ?? new List<WeaponPartSO>();

        _currentIndex = -1;
        if (currentPart != null)
        {
            int idx = _parts.IndexOf(currentPart);
            if (idx >= 0) _currentIndex = idx;
        }

        BuildUI();
        UpdateDisplay();
    }

    public WeaponPartSO GetSelectedPart()
        => (_currentIndex >= 0 && _currentIndex < _parts.Count) ? _parts[_currentIndex] : null;

    public string GetSlotLabel()
        => _slotNames.TryGetValue(Slot, out var name) ? name : Slot.ToString();

    public void SetFocused(bool focused)
    {
        _focused = focused;
        RefreshColors();
    }

    private void BuildUI()
    {
        var rt = GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, 54f);

        _rowBackground = gameObject.AddComponent<Image>();

        var rowButton = gameObject.AddComponent<Button>();
        rowButton.targetGraphic = _rowBackground;
        rowButton.onClick.AddListener(() => OnFocused?.Invoke(this));
        rowButton.colors = new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = Color.white,
            pressedColor = Color.white,
            selectedColor = Color.white,
            disabledColor = Color.white,
            colorMultiplier = 1f,
            fadeDuration = 0.08f,
        };

        var hlg = gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 8f;
        hlg.padding = new RectOffset(8, 8, 6, 6);

        var labelGO = new GameObject("Label", typeof(RectTransform));
        labelGO.transform.SetParent(transform, false);
        var labelLE = labelGO.AddComponent<LayoutElement>();
        labelLE.preferredWidth = 118f;
        labelLE.flexibleWidth = 0f;
        _slotLabelText = labelGO.AddComponent<Text>();
        _slotLabelText.text = GetSlotLabel();
        _slotLabelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _slotLabelText.fontSize = 16;
        _slotLabelText.fontStyle = FontStyle.Bold;
        _slotLabelText.color = Color.white;
        _slotLabelText.alignment = TextAnchor.MiddleLeft;

        _prevBtn = CreateArrowButton(transform, "<", 42f);
        _prevBtn.onClick.AddListener(OnPrevClicked);

        var nameGO = new GameObject("PartName", typeof(RectTransform));
        nameGO.transform.SetParent(transform, false);
        var nameLE = nameGO.AddComponent<LayoutElement>();
        nameLE.flexibleWidth = 1f;
        nameLE.preferredHeight = 42f;
        _partNameBackground = nameGO.AddComponent<Image>();

        var nameTextGO = new GameObject("Text", typeof(RectTransform));
        nameTextGO.transform.SetParent(nameGO.transform, false);
        var nameTextRT = nameTextGO.GetComponent<RectTransform>();
        nameTextRT.anchorMin = Vector2.zero;
        nameTextRT.anchorMax = Vector2.one;
        nameTextRT.offsetMin = new Vector2(8f, 0f);
        nameTextRT.offsetMax = new Vector2(-8f, 0f);
        _partNameText = nameTextGO.AddComponent<Text>();
        _partNameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _partNameText.fontSize = 15;
        _partNameText.color = Color.white;
        _partNameText.alignment = TextAnchor.MiddleLeft;

        _nextBtn = CreateArrowButton(transform, ">", 42f);
        _nextBtn.onClick.AddListener(OnNextClicked);

        RefreshColors();
    }

    private void OnPrevClicked()
    {
        if (_parts.Count == 0) return;
        OnFocused?.Invoke(this);
        _currentIndex--;
        if (_currentIndex < -1) _currentIndex = _parts.Count - 1;
        UpdateDisplay();
        OnSelectionChanged?.Invoke(Slot, GetSelectedPart());
    }

    private void OnNextClicked()
    {
        if (_parts.Count == 0) return;
        OnFocused?.Invoke(this);
        _currentIndex++;
        if (_currentIndex >= _parts.Count) _currentIndex = -1;
        UpdateDisplay();
        OnSelectionChanged?.Invoke(Slot, GetSelectedPart());
    }

    private void UpdateDisplay()
    {
        bool empty = _parts.Count == 0;
        _prevBtn.interactable = !empty;
        _nextBtn.interactable = !empty;
        _partNameText.text = (empty || _currentIndex == -1) ? "Nenhum" : GetPartLabel(_parts[_currentIndex]);
    }

    private void RefreshColors()
    {
        if (_rowBackground != null)
            _rowBackground.color = _focused ? new Color(0.16f, 0.18f, 0.26f, 1f) : new Color(0.10f, 0.10f, 0.12f, 1f);

        if (_partNameBackground != null)
            _partNameBackground.color = _focused ? new Color(0.21f, 0.22f, 0.31f, 1f) : new Color(0.15f, 0.15f, 0.18f, 1f);

        if (_slotLabelText != null)
            _slotLabelText.color = _focused ? new Color(0.78f, 0.78f, 1f, 1f) : Color.white;
    }

    private static string GetPartLabel(WeaponPartSO part)
    {
        if (part == null) return "???";
        return !string.IsNullOrWhiteSpace(part.partName) ? part.partName : part.name;
    }

    private static Button CreateArrowButton(Transform parent, string symbol, float width)
    {
        var go = new GameObject("Btn_" + symbol, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.preferredHeight = 42f;

        var normal = new Color(0.18f, 0.18f, 0.22f, 1.00f);
        var hover = new Color(0.30f, 0.30f, 0.38f, 1.00f);
        var press = new Color(0.10f, 0.10f, 0.14f, 1.00f);
        var disabled = new Color(0.12f, 0.12f, 0.14f, 0.50f);

        var img = go.AddComponent<Image>();
        img.color = normal;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = new ColorBlock
        {
            normalColor = normal,
            highlightedColor = hover,
            pressedColor = press,
            selectedColor = normal,
            disabledColor = disabled,
            colorMultiplier = 1f,
            fadeDuration = 0.08f,
        };

        var textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(go.transform, false);
        var tRT = textGO.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero;
        tRT.anchorMax = Vector2.one;
        tRT.sizeDelta = Vector2.zero;
        var t = textGO.AddComponent<Text>();
        t.text = symbol;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 18;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;

        return btn;
    }
}
