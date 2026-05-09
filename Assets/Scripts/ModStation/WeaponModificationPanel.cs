using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class WeaponModificationPanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerCharacterInput playerInput;
    [SerializeField] private PlayerHud playerHud;

    private WeaponController _weapon;
    private WeaponPartDatabaseSO _db;

    private Canvas _canvas;
    private GameObject _root;
    private Transform _slotsContainer;
    private StatsPreviewUI _statsPreview;
    private Text _detailSlotText;
    private Text _detailNameText;
    private Text _detailDescriptionText;
    private SlotRowUI _focusedRow;

    private readonly List<SlotRowUI> _activeRows = new List<SlotRowUI>();
    private readonly Dictionary<SlotIdentifier, WeaponPartSO> _pending = new Dictionary<SlotIdentifier, WeaponPartSO>();

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        BuildPanel();
    }

    private void Update()
    {
        if (!IsOpen) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    public void Open(WeaponController weapon, WeaponPartDatabaseSO db)
    {
        _weapon = weapon;
        _db = db;

        CopyLoadoutToPending();
        PopulateSlots();
        RefreshStatsPreview();

        var loadout = _weapon.Loadout;
        var titleText = _root.transform.Find("TitleBar/TitleText")?.GetComponent<Text>();
        if (titleText != null)
            titleText.text = $"MODIFICAR ARMA  |  {loadout.chassis.ToString().ToUpper()}";

        _root.SetActive(true);
        IsOpen = true;

        playerInput?.SetInputBlocked(true);
        playerHud?.SetCrosshairVisible(false);
    }

    public void Close()
    {
        _root.SetActive(false);
        IsOpen = false;

        playerInput?.SetInputBlocked(false);
        playerHud?.SetCrosshairVisible(true);
    }

    private void CopyLoadoutToPending()
    {
        _pending.Clear();
        var loadout = _weapon.Loadout;
        _pending[SlotIdentifier.Stock] = loadout.stock;
        _pending[SlotIdentifier.Sight] = loadout.sight;
        _pending[SlotIdentifier.Trigger] = loadout.trigger;
        _pending[SlotIdentifier.Payload] = loadout.payload;
        _pending[SlotIdentifier.Magazine] = loadout.magazine;
        _pending[SlotIdentifier.Barrel] = loadout.barrel;
        _pending[SlotIdentifier.Dynamic] = loadout.dynamic;
        _pending[SlotIdentifier.Cooling] = loadout.cooling;
        _pending[SlotIdentifier.Propulsion] = loadout.propulsion;
        _pending[SlotIdentifier.Hull] = loadout.hull;
        _pending[SlotIdentifier.Detonator] = loadout.detonator;
        _pending[SlotIdentifier.Dispersion] = loadout.dispersion;
    }

    private void PopulateSlots()
    {
        foreach (var row in _activeRows)
            if (row != null) Destroy(row.gameObject);

        _activeRows.Clear();
        _focusedRow = null;

        var chassis = _weapon.Loadout.chassis;
        var slots = WeaponPartDatabaseSO.GetSlotsForChassis(chassis);

        foreach (var slot in slots)
        {
            var parts = _db.GetPartsForSlot(slot, chassis);
            var current = _pending.TryGetValue(slot, out var p) ? p : null;

            var rowGO = new GameObject("SlotRow_" + slot, typeof(RectTransform));
            rowGO.transform.SetParent(_slotsContainer, false);

            var row = rowGO.AddComponent<SlotRowUI>();
            row.Initialize(slot, parts, current);
            row.OnFocused += FocusRow;
            row.OnSelectionChanged += OnSlotChanged;
            _activeRows.Add(row);
        }

        if (_activeRows.Count > 0)
            FocusRow(_activeRows[0]);
        else
            UpdatePartDetail(null, null, "Nenhum slot disponivel");
    }

    private void FocusRow(SlotRowUI row)
    {
        if (row == null) return;

        _focusedRow = row;
        foreach (var activeRow in _activeRows)
            activeRow.SetFocused(activeRow == row);

        UpdatePartDetail(row.GetSlotLabel(), row.SelectedPart, "Nenhuma peca equipada neste slot.");
    }

    private void OnSlotChanged(SlotIdentifier slot, WeaponPartSO part)
    {
        _pending[slot] = part;
        RefreshStatsPreview();

        if (_focusedRow != null && _focusedRow.Slot == slot)
            UpdatePartDetail(_focusedRow.GetSlotLabel(), part, "Nenhuma peca equipada neste slot.");
    }

    private void RefreshStatsPreview()
    {
        if (_statsPreview == null || _weapon == null) return;
        _statsPreview.Refresh(_weapon.Stats, BuildPreviewStats());
    }

    private WeaponStats BuildPreviewStats()
    {
        var loadout = _weapon.Loadout;

        var backup = new Dictionary<SlotIdentifier, WeaponPartSO>();
        backup[SlotIdentifier.Stock] = loadout.stock;
        backup[SlotIdentifier.Sight] = loadout.sight;
        backup[SlotIdentifier.Trigger] = loadout.trigger;
        backup[SlotIdentifier.Payload] = loadout.payload;
        backup[SlotIdentifier.Magazine] = loadout.magazine;
        backup[SlotIdentifier.Barrel] = loadout.barrel;
        backup[SlotIdentifier.Dynamic] = loadout.dynamic;
        backup[SlotIdentifier.Cooling] = loadout.cooling;
        backup[SlotIdentifier.Propulsion] = loadout.propulsion;
        backup[SlotIdentifier.Hull] = loadout.hull;
        backup[SlotIdentifier.Detonator] = loadout.detonator;
        backup[SlotIdentifier.Dispersion] = loadout.dispersion;

        WritePendingToLoadout(loadout);
        var preview = loadout.ComputeFinalStats();

        loadout.stock = (StockPartSO)backup[SlotIdentifier.Stock];
        loadout.sight = (SightPartSO)backup[SlotIdentifier.Sight];
        loadout.trigger = (TriggerPartSO)backup[SlotIdentifier.Trigger];
        loadout.payload = (PayloadPartSO)backup[SlotIdentifier.Payload];
        loadout.magazine = (MagazinePartSO)backup[SlotIdentifier.Magazine];
        loadout.barrel = (BarrelPartSO)backup[SlotIdentifier.Barrel];
        loadout.dynamic = (DynamicPartSO)backup[SlotIdentifier.Dynamic];
        loadout.cooling = (CoolingPartSO)backup[SlotIdentifier.Cooling];
        loadout.propulsion = (PropulsionPartSO)backup[SlotIdentifier.Propulsion];
        loadout.hull = (HullPartSO)backup[SlotIdentifier.Hull];
        loadout.detonator = (DetonatorPartSO)backup[SlotIdentifier.Detonator];
        loadout.dispersion = (DispersionPartSO)backup[SlotIdentifier.Dispersion];

        return preview;
    }

    private void OnConcluirClicked()
    {
        WritePendingToLoadout(_weapon.Loadout);
        _weapon.InitializeFromLoadout();
        Close();
    }

    private void WritePendingToLoadout(WeaponLoadoutSO loadout)
    {
        loadout.stock = (StockPartSO)GetPendingOrNull(SlotIdentifier.Stock);
        loadout.sight = (SightPartSO)GetPendingOrNull(SlotIdentifier.Sight);
        loadout.trigger = (TriggerPartSO)GetPendingOrNull(SlotIdentifier.Trigger);
        loadout.payload = (PayloadPartSO)GetPendingOrNull(SlotIdentifier.Payload);
        loadout.magazine = (MagazinePartSO)GetPendingOrNull(SlotIdentifier.Magazine);
        loadout.barrel = (BarrelPartSO)GetPendingOrNull(SlotIdentifier.Barrel);
        loadout.dynamic = (DynamicPartSO)GetPendingOrNull(SlotIdentifier.Dynamic);
        loadout.cooling = (CoolingPartSO)GetPendingOrNull(SlotIdentifier.Cooling);
        loadout.propulsion = (PropulsionPartSO)GetPendingOrNull(SlotIdentifier.Propulsion);
        loadout.hull = (HullPartSO)GetPendingOrNull(SlotIdentifier.Hull);
        loadout.detonator = (DetonatorPartSO)GetPendingOrNull(SlotIdentifier.Detonator);
        loadout.dispersion = (DispersionPartSO)GetPendingOrNull(SlotIdentifier.Dispersion);
    }

    private WeaponPartSO GetPendingOrNull(SlotIdentifier slot)
        => _pending.TryGetValue(slot, out var p) ? p : null;

    private void UpdatePartDetail(string slotLabel, WeaponPartSO part, string emptyMessage)
    {
        if (_detailSlotText == null || _detailNameText == null || _detailDescriptionText == null)
            return;

        _detailSlotText.text = string.IsNullOrWhiteSpace(slotLabel) ? "PECA SELECIONADA" : slotLabel.ToUpperInvariant();

        if (part == null)
        {
            _detailNameText.text = "Nenhuma peca equipada";
            _detailDescriptionText.text = emptyMessage;
            return;
        }

        _detailNameText.text = GetPartLabel(part);
        _detailDescriptionText.text = string.IsNullOrWhiteSpace(part.description)
            ? "Esta peca ainda nao possui descricao cadastrada."
            : part.description;
    }

    private static string GetPartLabel(WeaponPartSO part)
    {
        if (part == null) return "Nenhuma peca equipada";
        return !string.IsNullOrWhiteSpace(part.partName) ? part.partName : part.name;
    }

    // -------------------------------------------------------------------------
    // UGUI Construction
    // -------------------------------------------------------------------------

    private void BuildPanel()
    {
        var canvasGO = new GameObject("WeaponModificationCanvas", typeof(RectTransform));
        canvasGO.transform.SetParent(transform, false);

        _canvas = canvasGO.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 100;
        _canvas.pixelPerfect = true;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;
        scaler.referencePixelsPerUnit = 100f;

        canvasGO.AddComponent<GraphicRaycaster>();

        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        _root = CreatePanel("ModPanel_Root", _canvas.transform, new Vector2(1240f, 910f));
        _root.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.10f, 0.96f);

        var rootRT = _root.GetComponent<RectTransform>();
        rootRT.anchorMin = new Vector2(0.5f, 0.5f);
        rootRT.anchorMax = new Vector2(0.5f, 0.5f);
        rootRT.pivot = new Vector2(0.5f, 0.5f);
        rootRT.anchoredPosition = Vector2.zero;

        var rootVLG = _root.AddComponent<VerticalLayoutGroup>();
        rootVLG.childForceExpandWidth = true;
        rootVLG.childForceExpandHeight = false;
        rootVLG.padding = new RectOffset(12, 12, 12, 12);
        rootVLG.spacing = 8f;

        var rootCSF = _root.AddComponent<ContentSizeFitter>();
        rootCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        BuildTitleBar(_root.transform);
        BuildContentArea(_root.transform);
        BuildFooter(_root.transform);

        _root.SetActive(false);
    }

    private void BuildTitleBar(Transform parent)
    {
        var bar = new GameObject("TitleBar", typeof(RectTransform));
        bar.transform.SetParent(parent, false);
        var barLE = bar.AddComponent<LayoutElement>();
        barLE.preferredHeight = 46f;
        barLE.flexibleWidth = 1f;

        var barImg = bar.AddComponent<Image>();
        barImg.color = new Color(0.05f, 0.05f, 0.15f, 1f);

        var titleGO = new GameObject("TitleText", typeof(RectTransform));
        titleGO.transform.SetParent(bar.transform, false);
        var titleRT = titleGO.GetComponent<RectTransform>();
        titleRT.anchorMin = Vector2.zero;
        titleRT.anchorMax = Vector2.one;
        titleRT.offsetMin = new Vector2(14f, 0f);
        titleRT.offsetMax = new Vector2(-14f, 0f);

        var t = titleGO.AddComponent<Text>();
        t.text = "MODIFICAR ARMA";
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 21;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleLeft;
    }

    private void BuildContentArea(Transform parent)
    {
        var area = new GameObject("ContentArea", typeof(RectTransform));
        area.transform.SetParent(parent, false);
        var areaLE = area.AddComponent<LayoutElement>();
        areaLE.preferredHeight = 770f;
        areaLE.flexibleWidth = 1f;

        var areaHLG = area.AddComponent<HorizontalLayoutGroup>();
        areaHLG.childForceExpandHeight = true;
        areaHLG.childForceExpandWidth = false;
        areaHLG.spacing = 10f;

        BuildSlotsPanel(area.transform);
        BuildInfoPanel(area.transform);
    }

    private void BuildSlotsPanel(Transform parent)
    {
        var slotsPanel = new GameObject("SlotsPanel", typeof(RectTransform));
        slotsPanel.transform.SetParent(parent, false);
        var slotsLE = slotsPanel.AddComponent<LayoutElement>();
        slotsLE.flexibleWidth = 1f;
        slotsLE.flexibleHeight = 1f;
        slotsPanel.AddComponent<Image>().color = new Color(0.095f, 0.095f, 0.115f, 1f);

        var panelVLG = slotsPanel.AddComponent<VerticalLayoutGroup>();
        panelVLG.childForceExpandWidth = true;
        panelVLG.childForceExpandHeight = false;
        panelVLG.padding = new RectOffset(10, 10, 10, 10);
        panelVLG.spacing = 8f;

        CreatePanelTitle(slotsPanel.transform, "PECAS DA ARMA");

        var slotsContainerGO = new GameObject("SlotsContainer", typeof(RectTransform));
        slotsContainerGO.transform.SetParent(slotsPanel.transform, false);
        _slotsContainer = slotsContainerGO.transform;

        var slotsContainerLE = slotsContainerGO.AddComponent<LayoutElement>();
        slotsContainerLE.flexibleWidth = 1f;
        slotsContainerLE.flexibleHeight = 1f;

        var vlg = slotsContainerGO.AddComponent<VerticalLayoutGroup>();
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.spacing = 6f;
        vlg.padding = new RectOffset(0, 0, 0, 0);
    }

    private void BuildInfoPanel(Transform parent)
    {
        var infoPanel = new GameObject("InfoPanel", typeof(RectTransform));
        infoPanel.transform.SetParent(parent, false);
        var infoLE = infoPanel.AddComponent<LayoutElement>();
        infoLE.minWidth = 620f;
        infoLE.preferredWidth = 620f;
        infoLE.flexibleWidth = 0f;
        infoLE.flexibleHeight = 1f;

        var infoVLG = infoPanel.AddComponent<VerticalLayoutGroup>();
        infoVLG.childForceExpandWidth = true;
        infoVLG.childForceExpandHeight = false;
        infoVLG.spacing = 10f;

        BuildPartDetailPanel(infoPanel.transform);
        BuildStatsPanel(infoPanel.transform);
    }

    private void BuildPartDetailPanel(Transform parent)
    {
        var detailPanel = new GameObject("PartDetailPanel", typeof(RectTransform));
        detailPanel.transform.SetParent(parent, false);
        var detailLE = detailPanel.AddComponent<LayoutElement>();
        detailLE.preferredHeight = 142f;
        detailLE.flexibleWidth = 1f;
        detailPanel.AddComponent<Image>().color = new Color(0.10f, 0.10f, 0.13f, 1f);

        var vlg = detailPanel.AddComponent<VerticalLayoutGroup>();
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.padding = new RectOffset(14, 14, 12, 12);
        vlg.spacing = 6f;

        _detailSlotText = CreateText(detailPanel.transform, "PECA SELECIONADA", new Color(0.74f, 0.74f, 1f), 20f, 13, FontStyle.Bold, TextAnchor.MiddleLeft);
        _detailNameText = CreateText(detailPanel.transform, "Nenhuma peca equipada", Color.white, 32f, 18, FontStyle.Bold, TextAnchor.MiddleLeft);
        _detailDescriptionText = CreateText(detailPanel.transform, "Selecione um slot para ver os detalhes da peca.", new Color(0.84f, 0.84f, 0.88f), 56f, 14, FontStyle.Normal, TextAnchor.UpperLeft);
        _detailDescriptionText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _detailDescriptionText.verticalOverflow = VerticalWrapMode.Truncate;
    }

    private void BuildStatsPanel(Transform parent)
    {
        var statsPanel = new GameObject("StatsPanel", typeof(RectTransform));
        statsPanel.transform.SetParent(parent, false);
        var statsLE = statsPanel.AddComponent<LayoutElement>();
        statsLE.preferredHeight = 618f;
        statsLE.flexibleWidth = 1f;
        statsPanel.AddComponent<Image>().color = new Color(0.10f, 0.10f, 0.12f, 1f);

        var statsVLG = statsPanel.AddComponent<VerticalLayoutGroup>();
        statsVLG.childForceExpandWidth = true;
        statsVLG.childForceExpandHeight = false;
        statsVLG.padding = new RectOffset(0, 0, 10, 0);
        statsVLG.spacing = 4f;

        CreatePanelTitle(statsPanel.transform, "ATRIBUTOS");

        var statsPreviewGO = new GameObject("StatsPreview", typeof(RectTransform));
        statsPreviewGO.transform.SetParent(statsPanel.transform, false);
        var statsPreviewLE = statsPreviewGO.AddComponent<LayoutElement>();
        statsPreviewLE.flexibleWidth = 1f;
        statsPreviewLE.flexibleHeight = 1f;

        var statsPreviewRT = statsPreviewGO.GetComponent<RectTransform>();
        _statsPreview = statsPreviewGO.AddComponent<StatsPreviewUI>();
        _statsPreview.Build(statsPreviewRT);
    }

    private void BuildFooter(Transform parent)
    {
        var footer = new GameObject("Footer", typeof(RectTransform));
        footer.transform.SetParent(parent, false);
        var footerLE = footer.AddComponent<LayoutElement>();
        footerLE.preferredHeight = 54f;
        footerLE.flexibleWidth = 1f;

        var footerHLG = footer.AddComponent<HorizontalLayoutGroup>();
        footerHLG.childForceExpandHeight = false;
        footerHLG.childForceExpandWidth = false;
        footerHLG.padding = new RectOffset(10, 6, 5, 5);
        footerHLG.spacing = 10f;
        footerHLG.childAlignment = TextAnchor.MiddleRight;

        CreateButton(footer.transform, "Cancelar", new Color(0.30f, 0.10f, 0.10f, 1f), Close);
        CreateButton(footer.transform, "Concluir", new Color(0.10f, 0.40f, 0.15f, 1f), OnConcluirClicked);
    }

    private static void CreatePanelTitle(Transform parent, string label)
    {
        var titleGO = new GameObject("PanelTitle_" + label, typeof(RectTransform));
        titleGO.transform.SetParent(parent, false);
        var le = titleGO.AddComponent<LayoutElement>();
        le.preferredHeight = 28f;
        le.flexibleWidth = 1f;

        var t = titleGO.AddComponent<Text>();
        t.text = label;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 16;
        t.fontStyle = FontStyle.Bold;
        t.color = new Color(0.74f, 0.74f, 1f, 1f);
        t.alignment = TextAnchor.MiddleLeft;
    }

    private static Text CreateText(Transform parent, string content, Color color, float height, int fontSize, FontStyle style, TextAnchor anchor)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth = 1f;

        var t = go.AddComponent<Text>();
        t.text = content;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = anchor;

        return t;
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        go.AddComponent<Image>();
        return go;
    }

    private static void CreateButton(Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject("Btn_" + label, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = 150f;
        le.preferredHeight = 40f;

        var img = go.AddComponent<Image>();
        img.color = color;

        var btn = go.AddComponent<Button>();
        var cb = new ColorBlock
        {
            normalColor = color,
            highlightedColor = Color.Lerp(color, Color.white, 0.25f),
            pressedColor = Color.Lerp(color, Color.black, 0.2f),
            selectedColor = color,
            disabledColor = Color.gray,
            colorMultiplier = 1f,
            fadeDuration = 0.1f
        };
        btn.colors = cb;
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(go.transform, false);
        var tRT = textGO.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero;
        tRT.anchorMax = Vector2.one;
        tRT.sizeDelta = Vector2.zero;

        var t = textGO.AddComponent<Text>();
        t.text = label;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 16;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
    }
}
