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
        _db     = db;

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
        _pending[SlotIdentifier.Stock]      = loadout.stock;
        _pending[SlotIdentifier.Sight]      = loadout.sight;
        _pending[SlotIdentifier.Trigger]    = loadout.trigger;
        _pending[SlotIdentifier.Payload]    = loadout.payload;
        _pending[SlotIdentifier.Magazine]   = loadout.magazine;
        _pending[SlotIdentifier.Barrel]     = loadout.barrel;
        _pending[SlotIdentifier.Dynamic]    = loadout.dynamic;
        _pending[SlotIdentifier.Cooling]    = loadout.cooling;
        _pending[SlotIdentifier.Propulsion] = loadout.propulsion;
        _pending[SlotIdentifier.Hull]       = loadout.hull;
        _pending[SlotIdentifier.Detonator]  = loadout.detonator;
        _pending[SlotIdentifier.Dispersion] = loadout.dispersion;
    }

    private void PopulateSlots()
    {
        // Remove old rows
        foreach (var row in _activeRows)
            if (row != null) Destroy(row.gameObject);
        _activeRows.Clear();

        var chassis = _weapon.Loadout.chassis;
        var slots   = WeaponPartDatabaseSO.GetSlotsForChassis(chassis);

        foreach (var slot in slots)
        {
            var parts   = _db.GetPartsForSlot(slot, chassis);
            var current = _pending.TryGetValue(slot, out var p) ? p : null;

            var rowGO = new GameObject("SlotRow_" + slot, typeof(RectTransform));
            rowGO.transform.SetParent(_slotsContainer, false);

            var row = rowGO.AddComponent<SlotRowUI>();
            row.Initialize(slot, parts, current);
            row.OnSelectionChanged += OnSlotChanged;
            _activeRows.Add(row);
        }
    }

    private void OnSlotChanged(SlotIdentifier slot, WeaponPartSO part)
    {
        _pending[slot] = part;
        RefreshStatsPreview();
    }

    private void RefreshStatsPreview()
    {
        if (_statsPreview == null || _weapon == null) return;
        _statsPreview.Refresh(_weapon.Stats, BuildPreviewStats());
    }

    private WeaponStats BuildPreviewStats()
    {
        var loadout = _weapon.Loadout;

        // Temporarily backup original parts
        var backup = new Dictionary<SlotIdentifier, WeaponPartSO>();
        backup[SlotIdentifier.Stock]      = loadout.stock;
        backup[SlotIdentifier.Sight]      = loadout.sight;
        backup[SlotIdentifier.Trigger]    = loadout.trigger;
        backup[SlotIdentifier.Payload]    = loadout.payload;
        backup[SlotIdentifier.Magazine]   = loadout.magazine;
        backup[SlotIdentifier.Barrel]     = loadout.barrel;
        backup[SlotIdentifier.Dynamic]    = loadout.dynamic;
        backup[SlotIdentifier.Cooling]    = loadout.cooling;
        backup[SlotIdentifier.Propulsion] = loadout.propulsion;
        backup[SlotIdentifier.Hull]       = loadout.hull;
        backup[SlotIdentifier.Detonator]  = loadout.detonator;
        backup[SlotIdentifier.Dispersion] = loadout.dispersion;

        // Write pending
        WritePendingToLoadout(loadout);
        var preview = loadout.ComputeFinalStats();

        // Restore
        loadout.stock      = (StockPartSO)backup[SlotIdentifier.Stock];
        loadout.sight      = (SightPartSO)backup[SlotIdentifier.Sight];
        loadout.trigger    = (TriggerPartSO)backup[SlotIdentifier.Trigger];
        loadout.payload    = (PayloadPartSO)backup[SlotIdentifier.Payload];
        loadout.magazine   = (MagazinePartSO)backup[SlotIdentifier.Magazine];
        loadout.barrel     = (BarrelPartSO)backup[SlotIdentifier.Barrel];
        loadout.dynamic    = (DynamicPartSO)backup[SlotIdentifier.Dynamic];
        loadout.cooling    = (CoolingPartSO)backup[SlotIdentifier.Cooling];
        loadout.propulsion = (PropulsionPartSO)backup[SlotIdentifier.Propulsion];
        loadout.hull       = (HullPartSO)backup[SlotIdentifier.Hull];
        loadout.detonator  = (DetonatorPartSO)backup[SlotIdentifier.Detonator];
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
        loadout.stock      = (StockPartSO)     GetPendingOrNull(SlotIdentifier.Stock);
        loadout.sight      = (SightPartSO)     GetPendingOrNull(SlotIdentifier.Sight);
        loadout.trigger    = (TriggerPartSO)   GetPendingOrNull(SlotIdentifier.Trigger);
        loadout.payload    = (PayloadPartSO)   GetPendingOrNull(SlotIdentifier.Payload);
        loadout.magazine   = (MagazinePartSO)  GetPendingOrNull(SlotIdentifier.Magazine);
        loadout.barrel     = (BarrelPartSO)    GetPendingOrNull(SlotIdentifier.Barrel);
        loadout.dynamic    = (DynamicPartSO)   GetPendingOrNull(SlotIdentifier.Dynamic);
        loadout.cooling    = (CoolingPartSO)   GetPendingOrNull(SlotIdentifier.Cooling);
        loadout.propulsion = (PropulsionPartSO)GetPendingOrNull(SlotIdentifier.Propulsion);
        loadout.hull       = (HullPartSO)      GetPendingOrNull(SlotIdentifier.Hull);
        loadout.detonator  = (DetonatorPartSO) GetPendingOrNull(SlotIdentifier.Detonator);
        loadout.dispersion = (DispersionPartSO)GetPendingOrNull(SlotIdentifier.Dispersion);
    }

    private WeaponPartSO GetPendingOrNull(SlotIdentifier slot)
        => _pending.TryGetValue(slot, out var p) ? p : null;

    // -------------------------------------------------------------------------
    // UGUI Construction
    // -------------------------------------------------------------------------

    private void BuildPanel()
    {
        // Canvas
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 10;
        gameObject.AddComponent<CanvasScaler>();
        gameObject.AddComponent<GraphicRaycaster>();

        // EventSystem (ensure one exists)
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // Root panel
        _root = CreatePanel("ModPanel_Root", _canvas.transform, new Vector2(960f, 600f));
        _root.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 0.95f);

        var rootRT = _root.GetComponent<RectTransform>();
        rootRT.anchorMin = new Vector2(0.5f, 0.5f);
        rootRT.anchorMax = new Vector2(0.5f, 0.5f);
        rootRT.pivot     = new Vector2(0.5f, 0.5f);
        rootRT.anchoredPosition = Vector2.zero;

        var rootVLG = _root.AddComponent<VerticalLayoutGroup>();
        rootVLG.childForceExpandWidth  = true;
        rootVLG.childForceExpandHeight = false;
        rootVLG.padding = new RectOffset(10, 10, 10, 10);
        rootVLG.spacing = 6f;

        var rootCSF = _root.AddComponent<ContentSizeFitter>();
        rootCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Title bar
        BuildTitleBar(_root.transform);

        // Content area (slots left, stats right)
        BuildContentArea(_root.transform);

        // Footer
        BuildFooter(_root.transform);

        _root.SetActive(false);
    }

    private void BuildTitleBar(Transform parent)
    {
        var bar = new GameObject("TitleBar", typeof(RectTransform));
        bar.transform.SetParent(parent, false);
        var barLE = bar.AddComponent<LayoutElement>();
        barLE.preferredHeight = 36f;
        barLE.flexibleWidth   = 1f;

        var barImg = bar.AddComponent<Image>();
        barImg.color = new Color(0.05f, 0.05f, 0.15f, 1f);

        var titleGO = new GameObject("TitleText", typeof(RectTransform));
        titleGO.transform.SetParent(bar.transform, false);
        var titleRT = titleGO.GetComponent<RectTransform>();
        titleRT.anchorMin = Vector2.zero;
        titleRT.anchorMax = Vector2.one;
        titleRT.offsetMin = new Vector2(12f, 0f);
        titleRT.offsetMax = Vector2.zero;
        var t = titleGO.AddComponent<Text>();
        t.text      = "MODIFICAR ARMA";
        t.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize  = 16;
        t.fontStyle = FontStyle.Bold;
        t.color     = Color.white;
        t.alignment = TextAnchor.MiddleLeft;
    }

    private void BuildContentArea(Transform parent)
    {
        var area = new GameObject("ContentArea", typeof(RectTransform));
        area.transform.SetParent(parent, false);
        var areaLE = area.AddComponent<LayoutElement>();
        areaLE.preferredHeight = 430f;
        areaLE.flexibleWidth   = 1f;

        var areaHLG = area.AddComponent<HorizontalLayoutGroup>();
        areaHLG.childForceExpandHeight = true;
        areaHLG.childForceExpandWidth  = false;
        areaHLG.spacing = 8f;

        // Slots panel (left, ~55%)
        var slotsPanel = new GameObject("SlotsPanel", typeof(RectTransform));
        slotsPanel.transform.SetParent(area.transform, false);
        var slotsLE = slotsPanel.AddComponent<LayoutElement>();
        slotsLE.flexibleWidth  = 55f;
        slotsLE.flexibleHeight = 1f;
        var slotsImg = slotsPanel.AddComponent<Image>();
        slotsImg.color = new Color(0.1f, 0.1f, 0.12f, 1f);

        // ScrollRect wrapper for slots
        var scrollGO = new GameObject("SlotsScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
        scrollGO.transform.SetParent(slotsPanel.transform, false);
        scrollGO.GetComponent<Image>().color = Color.clear;
        var scrollRT = scrollGO.GetComponent<RectTransform>();
        scrollRT.anchorMin = Vector2.zero; scrollRT.anchorMax = Vector2.one; scrollRT.sizeDelta = Vector2.zero;

        var vpGO = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        vpGO.transform.SetParent(scrollGO.transform, false);
        vpGO.GetComponent<Mask>().showMaskGraphic = false;
        vpGO.GetComponent<Image>().color = new Color(1,1,1,0.01f);
        var vpRT = vpGO.GetComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one; vpRT.sizeDelta = Vector2.zero;

        var contentGO = new GameObject("Content", typeof(RectTransform));
        contentGO.transform.SetParent(vpGO.transform, false);
        _slotsContainer = contentGO.transform;
        var contentRT = contentGO.GetComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0f, 1f); contentRT.anchorMax = new Vector2(1f, 1f);
        contentRT.pivot = new Vector2(0.5f, 1f);
        contentRT.sizeDelta = Vector2.zero;
        var contentVLG = contentGO.AddComponent<VerticalLayoutGroup>();
        contentVLG.childForceExpandWidth  = true;
        contentVLG.childForceExpandHeight = false;
        contentVLG.spacing = 4f;
        contentVLG.padding = new RectOffset(6, 6, 6, 6);
        var csf = contentGO.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var sr = scrollGO.GetComponent<ScrollRect>();
        sr.content  = contentRT;
        sr.viewport = vpRT;
        sr.horizontal = false;
        sr.movementType = ScrollRect.MovementType.Clamped;

        // Stats panel (right, ~45%)
        var statsPanel = new GameObject("StatsPanel", typeof(RectTransform));
        statsPanel.transform.SetParent(area.transform, false);
        var statsLE = statsPanel.AddComponent<LayoutElement>();
        statsLE.flexibleWidth  = 45f;
        statsLE.flexibleHeight = 1f;
        statsPanel.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.12f, 1f);

        // Stats title
        var statsTitleGO = new GameObject("StatsTitle", typeof(RectTransform));
        statsTitleGO.transform.SetParent(statsPanel.transform, false);
        var statsTitleRT = statsTitleGO.GetComponent<RectTransform>();
        statsTitleRT.anchorMin = new Vector2(0f, 1f); statsTitleRT.anchorMax = new Vector2(1f, 1f);
        statsTitleRT.pivot = new Vector2(0.5f, 1f);
        statsTitleRT.sizeDelta = new Vector2(0f, 28f);
        var statsTitleT = statsTitleGO.AddComponent<Text>();
        statsTitleT.text      = "ATRIBUTOS";
        statsTitleT.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        statsTitleT.fontSize  = 13;
        statsTitleT.fontStyle = FontStyle.Bold;
        statsTitleT.color     = new Color(0.7f, 0.7f, 1f);
        statsTitleT.alignment = TextAnchor.MiddleCenter;

        // StatsPreviewUI
        var statsPreviewGO = new GameObject("StatsPreview", typeof(RectTransform));
        statsPreviewGO.transform.SetParent(statsPanel.transform, false);
        var statsPreviewRT = statsPreviewGO.GetComponent<RectTransform>();
        statsPreviewRT.anchorMin = new Vector2(0f, 0f);
        statsPreviewRT.anchorMax = new Vector2(1f, 1f);
        statsPreviewRT.offsetMin = new Vector2(0f, 0f);
        statsPreviewRT.offsetMax = new Vector2(0f, -28f);

        _statsPreview = statsPreviewGO.AddComponent<StatsPreviewUI>();
        _statsPreview.Build(statsPreviewRT);
    }

    private void BuildFooter(Transform parent)
    {
        var footer = new GameObject("Footer", typeof(RectTransform));
        footer.transform.SetParent(parent, false);
        var footerLE = footer.AddComponent<LayoutElement>();
        footerLE.preferredHeight = 44f;
        footerLE.flexibleWidth   = 1f;

        var footerHLG = footer.AddComponent<HorizontalLayoutGroup>();
        footerHLG.childForceExpandHeight = false;
        footerHLG.childForceExpandWidth  = false;
        footerHLG.padding  = new RectOffset(10, 10, 6, 6);
        footerHLG.spacing  = 10f;
        footerHLG.childAlignment = TextAnchor.MiddleRight;

        CreateButton(footer.transform, "Cancelar", new Color(0.3f, 0.1f, 0.1f, 1f), Close);
        CreateButton(footer.transform, "Concluir",  new Color(0.1f, 0.4f, 0.15f, 1f), OnConcluirClicked);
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
        le.preferredWidth  = 120f;
        le.preferredHeight = 32f;

        var img = go.AddComponent<Image>();
        img.color = color;

        var btn = go.AddComponent<Button>();
        var cb  = new ColorBlock
        {
            normalColor      = color,
            highlightedColor = Color.Lerp(color, Color.white, 0.25f),
            pressedColor     = Color.Lerp(color, Color.black, 0.2f),
            selectedColor    = color,
            disabledColor    = Color.gray,
            colorMultiplier  = 1f,
            fadeDuration     = 0.1f
        };
        btn.colors        = cb;
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(go.transform, false);
        var tRT = textGO.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one; tRT.sizeDelta = Vector2.zero;
        var t = textGO.AddComponent<Text>();
        t.text      = label;
        t.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize  = 14;
        t.fontStyle = FontStyle.Bold;
        t.color     = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
    }
}
