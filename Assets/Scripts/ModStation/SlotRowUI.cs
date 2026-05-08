using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SlotRowUI : MonoBehaviour
{
    public SlotIdentifier Slot { get; private set; }
    public event Action<SlotIdentifier, WeaponPartSO> OnSelectionChanged;

    private List<WeaponPartSO> _parts;
    private Dropdown _dropdown;

    private static readonly Dictionary<SlotIdentifier, string> _slotNames = new Dictionary<SlotIdentifier, string>
    {
        { SlotIdentifier.Stock,      "Coronha"       },
        { SlotIdentifier.Sight,      "Mira"          },
        { SlotIdentifier.Trigger,    "Gatilho"       },
        { SlotIdentifier.Payload,    "Carga"         },
        { SlotIdentifier.Magazine,   "Pente"         },
        { SlotIdentifier.Barrel,     "Cano"          },
        { SlotIdentifier.Dynamic,    "Dinâmico"      },
        { SlotIdentifier.Cooling,    "Resfriamento"  },
        { SlotIdentifier.Propulsion, "Propulsão"     },
        { SlotIdentifier.Hull,       "Casco"         },
        { SlotIdentifier.Detonator,  "Detonador"     },
        { SlotIdentifier.Dispersion, "Dispersão"     },
    };

    public void Initialize(SlotIdentifier slot, List<WeaponPartSO> availableParts, WeaponPartSO currentPart)
    {
        Slot = slot;
        _parts = availableParts;
        BuildUI(currentPart);
    }

    public WeaponPartSO GetSelectedPart()
    {
        if (_dropdown == null) return null;
        int idx = _dropdown.value - 1;
        return (idx >= 0 && idx < _parts.Count) ? _parts[idx] : null;
    }

    private void BuildUI(WeaponPartSO currentPart)
    {
        var rt = GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0f, 30f);

        var layout = gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 8f;
        layout.padding = new RectOffset(4, 4, 2, 2);

        // Label
        var labelGO = new GameObject("Label", typeof(RectTransform));
        labelGO.transform.SetParent(transform, false);
        var labelLE = labelGO.AddComponent<LayoutElement>();
        labelLE.preferredWidth = 110f;
        labelLE.flexibleWidth = 0f;
        var labelText = labelGO.AddComponent<Text>();
        labelText.text = _slotNames.TryGetValue(Slot, out var name) ? name : Slot.ToString();
        labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelText.fontSize = 13;
        labelText.color = Color.white;
        labelText.alignment = TextAnchor.MiddleLeft;

        // Dropdown container
        var ddGO = new GameObject("Dropdown", typeof(RectTransform));
        ddGO.transform.SetParent(transform, false);
        var ddLE = ddGO.AddComponent<LayoutElement>();
        ddLE.flexibleWidth = 1f;
        ddLE.preferredHeight = 26f;

        var ddImage = ddGO.AddComponent<Image>();
        ddImage.color = new Color(0.2f, 0.2f, 0.2f, 1f);

        _dropdown = ddGO.AddComponent<Dropdown>();

        // Template (required by Dropdown)
        var templateGO = new GameObject("Template", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
        templateGO.transform.SetParent(ddGO.transform, false);
        var templateRT = templateGO.GetComponent<RectTransform>();
        templateRT.anchorMin = new Vector2(0f, 0f);
        templateRT.anchorMax = new Vector2(1f, 0f);
        templateRT.pivot     = new Vector2(0.5f, 1f);
        templateRT.sizeDelta = new Vector2(0f, 150f);
        templateGO.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 1f);
        templateGO.SetActive(false);

        var viewportGO = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewportGO.transform.SetParent(templateGO.transform, false);
        var vpRT = viewportGO.GetComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one;
        vpRT.sizeDelta = new Vector2(-18f, 0f); vpRT.offsetMin = Vector2.zero;
        viewportGO.GetComponent<Mask>().showMaskGraphic = false;
        viewportGO.GetComponent<Image>().color = new Color(1,1,1,0.01f);

        var contentGO = new GameObject("Content", typeof(RectTransform));
        contentGO.transform.SetParent(viewportGO.transform, false);
        var contentRT = contentGO.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0f, 1f); contentRT.anchorMax = new Vector2(1f, 1f);
        contentRT.pivot     = new Vector2(0.5f, 1f);
        contentRT.sizeDelta = new Vector2(0f, 28f);
        var contentVLG = contentGO.AddComponent<VerticalLayoutGroup>();
        contentVLG.childControlHeight = true; contentVLG.childControlWidth = true;
        var csf = contentGO.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var itemGO = new GameObject("Item", typeof(RectTransform), typeof(Toggle));
        itemGO.transform.SetParent(contentGO.transform, false);
        var itemRT = itemGO.GetComponent<RectTransform>();
        itemRT.sizeDelta = new Vector2(0f, 28f);
        var itemBg = new GameObject("Item Background", typeof(RectTransform), typeof(Image));
        itemBg.transform.SetParent(itemGO.transform, false);
        var itemBgRT = itemBg.GetComponent<RectTransform>();
        itemBgRT.anchorMin = Vector2.zero; itemBgRT.anchorMax = Vector2.one; itemBgRT.sizeDelta = Vector2.zero;
        itemBg.GetComponent<Image>().color = new Color(0.2f, 0.5f, 0.8f, 0.8f);
        var itemCheck = new GameObject("Item Checkmark", typeof(RectTransform), typeof(Image));
        itemCheck.transform.SetParent(itemGO.transform, false);
        var itemLabelGO = new GameObject("Item Label", typeof(RectTransform), typeof(Text));
        itemLabelGO.transform.SetParent(itemGO.transform, false);
        var itemLabelRT = itemLabelGO.GetComponent<RectTransform>();
        itemLabelRT.anchorMin = Vector2.zero; itemLabelRT.anchorMax = Vector2.one;
        itemLabelRT.offsetMin = new Vector2(20f, 1f); itemLabelRT.offsetMax = new Vector2(-10f, -2f);
        var itemLabel = itemLabelGO.GetComponent<Text>();
        itemLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        itemLabel.fontSize = 12;
        itemLabel.color = Color.white;
        itemLabel.alignment = TextAnchor.MiddleLeft;

        var toggle = itemGO.GetComponent<Toggle>();
        toggle.targetGraphic = itemBg.GetComponent<Image>();
        toggle.graphic = itemCheck.GetComponent<Image>();

        var scrollRect = templateGO.GetComponent<ScrollRect>();
        scrollRect.content = contentRT;
        scrollRect.viewport = vpRT;
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        var scrollbarGO = new GameObject("Scrollbar", typeof(RectTransform), typeof(Scrollbar), typeof(Image));
        scrollbarGO.transform.SetParent(templateGO.transform, false);
        var sbRT = scrollbarGO.GetComponent<RectTransform>();
        sbRT.anchorMin = new Vector2(1f, 0f); sbRT.anchorMax = Vector2.one;
        sbRT.offsetMin = new Vector2(-18f, 0f); sbRT.offsetMax = Vector2.zero;
        var sbHandle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        sbHandle.transform.SetParent(scrollbarGO.transform, false);
        var sbHandleRT = sbHandle.GetComponent<RectTransform>();
        sbHandleRT.sizeDelta = Vector2.zero;
        var sb = scrollbarGO.GetComponent<Scrollbar>();
        sb.handleRect = sbHandleRT;
        sb.direction = Scrollbar.Direction.BottomToTop;
        scrollRect.verticalScrollbar = sb;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scrollRect.verticalScrollbarSpacing = -3f;

        // Caption text for the dropdown button
        var captionGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
        captionGO.transform.SetParent(ddGO.transform, false);
        var captionRT = captionGO.GetComponent<RectTransform>();
        captionRT.anchorMin = Vector2.zero; captionRT.anchorMax = Vector2.one;
        captionRT.offsetMin = new Vector2(10f, 2f); captionRT.offsetMax = new Vector2(-28f, -2f);
        var captionText = captionGO.GetComponent<Text>();
        captionText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        captionText.fontSize = 12;
        captionText.color = Color.white;
        captionText.alignment = TextAnchor.MiddleLeft;

        // Arrow
        var arrowGO = new GameObject("Arrow", typeof(RectTransform), typeof(Text));
        arrowGO.transform.SetParent(ddGO.transform, false);
        var arrowRT = arrowGO.GetComponent<RectTransform>();
        arrowRT.anchorMin = new Vector2(1f, 0f); arrowRT.anchorMax = Vector2.one;
        arrowRT.offsetMin = new Vector2(-28f, 0f); arrowRT.offsetMax = Vector2.zero;
        var arrowText = arrowGO.GetComponent<Text>();
        arrowText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        arrowText.text = "▼";
        arrowText.fontSize = 11;
        arrowText.color = Color.white;
        arrowText.alignment = TextAnchor.MiddleCenter;

        _dropdown.template = templateRT;
        _dropdown.captionText = captionText;
        _dropdown.itemText = itemLabel;
        _dropdown.targetGraphic = ddImage;

        // Populate options
        var options = new List<Dropdown.OptionData> { new Dropdown.OptionData("— Nenhum —") };
        foreach (var part in _parts)
            options.Add(new Dropdown.OptionData(part != null ? part.name : "???"));
        _dropdown.AddOptions(options);

        // Pre-select current part
        int selected = 0;
        if (currentPart != null)
        {
            int idx = _parts.IndexOf(currentPart);
            if (idx >= 0) selected = idx + 1;
        }
        _dropdown.SetValueWithoutNotify(selected);

        _dropdown.onValueChanged.AddListener(OnDropdownChanged);
    }

    private void OnDropdownChanged(int index)
    {
        WeaponPartSO part = (index > 0 && index - 1 < _parts.Count) ? _parts[index - 1] : null;
        OnSelectionChanged?.Invoke(Slot, part);
    }
}
