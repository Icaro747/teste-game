using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class StatsPreviewUI : MonoBehaviour
{
    private struct StatRow
    {
        public string Label;
        public bool LowerIsBetter;
        public Text CurrentText;
        public Text ProposedText;
        public Text DeltaText;
    }

    private readonly List<StatRow> _rows = new List<StatRow>();
    private bool _built;

    public void Build(RectTransform parent)
    {
        if (_built) return;
        _built = true;

        var rt = GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;

        var vlg = gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.spacing = 4f;
        vlg.padding = new RectOffset(12, 12, 8, 10);

        AddColumnHeader();

        AddGroup("Combate");
        AddRow("Dano", false);
        AddRow("Alcance", false);
        AddRow("Cadencia", false);
        AddRow("Pente", false);
        AddRow("Recarga", true);
        AddRow("Calor", false);

        AddGroup("Precisao");
        AddRow("Spread Hip", true);
        AddRow("Spread Mira", true);
        AddRow("Spread Mov", true);
        AddRow("Bloom/Tiro", true);
        AddRow("Rec Bloom", false);

        AddGroup("Recuo");
        AddRow("Recuo", true);
        AddRow("Ctrl Recuo", false);
        AddRow("Rec Recuo", false);

        AddGroup("Manuseio");
        AddRow("Estabilidade", false);
        AddRow("Vel. Mira", false);
    }

    public void Refresh(WeaponStats current, WeaponStats proposed)
    {
        if (_rows.Count == 0) return;

        SetRow(0, current.damage, proposed.damage, false);
        SetRow(1, current.range, proposed.range, false);
        SetRow(2, current.fireRate, proposed.fireRate, false);
        SetRow(3, current.magazineSize, proposed.magazineSize, false);
        SetRow(4, current.reloadTime, proposed.reloadTime, true);
        SetRow(5, current.heatCapacity, proposed.heatCapacity, false);
        SetRow(6, current.hipSpread, proposed.hipSpread, true);
        SetRow(7, current.adsSpread, proposed.adsSpread, true);
        SetRow(8, current.moveSpreadPenalty, proposed.moveSpreadPenalty, true);
        SetRow(9, current.spreadPerShot, proposed.spreadPerShot, true);
        SetRow(10, current.spreadRecovery, proposed.spreadRecovery, false);
        SetRow(11, current.recoilStrength, proposed.recoilStrength, true);
        SetRow(12, current.recoilControl, proposed.recoilControl, false);
        SetRow(13, current.recoilRecovery, proposed.recoilRecovery, false);
        SetRow(14, current.stability, proposed.stability, false);
        SetRow(15, current.adsSpeed, proposed.adsSpeed, false);
    }

    private void AddColumnHeader()
    {
        var go = CreateRowContainer("Header", 24f, 4f);
        CreateText(go.transform, "Atributo", new Color(0.65f, 0.65f, 0.72f), 128f, TextAnchor.MiddleLeft, 13, FontStyle.Bold, true);
        CreateText(go.transform, "Atual", new Color(0.65f, 0.65f, 0.72f), 62f, TextAnchor.MiddleCenter, 13, FontStyle.Bold, false);
        CreateText(go.transform, "Novo", new Color(0.65f, 0.65f, 0.72f), 62f, TextAnchor.MiddleCenter, 13, FontStyle.Bold, false);
        CreateText(go.transform, "Dif.", new Color(0.65f, 0.65f, 0.72f), 62f, TextAnchor.MiddleCenter, 13, FontStyle.Bold, false);
    }

    private void AddGroup(string label)
    {
        var go = new GameObject("Group_" + label, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 26f;
        le.flexibleWidth = 1f;

        var bg = go.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.07f, 0.10f, 1f);

        var textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(go.transform, false);
        var tRT = textGO.GetComponent<RectTransform>();
        tRT.anchorMin = Vector2.zero;
        tRT.anchorMax = Vector2.one;
        tRT.offsetMin = new Vector2(8f, 0f);
        tRT.offsetMax = new Vector2(-8f, 0f);

        var t = textGO.AddComponent<Text>();
        t.text = label.ToUpperInvariant();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 13;
        t.fontStyle = FontStyle.Bold;
        t.color = new Color(0.74f, 0.74f, 1f, 1f);
        t.alignment = TextAnchor.MiddleLeft;
    }

    private void AddRow(string label, bool lowerIsBetter)
    {
        var go = CreateRowContainer("Row_" + label, 24f, 4f);

        CreateText(go.transform, label, Color.white, 128f, TextAnchor.MiddleLeft, 13, FontStyle.Normal, true);
        var curT = CreateText(go.transform, "-", Color.white, 62f, TextAnchor.MiddleCenter, 13, FontStyle.Normal, false);
        var propT = CreateText(go.transform, "-", Color.white, 62f, TextAnchor.MiddleCenter, 13, FontStyle.Bold, false);
        var deltaT = CreateText(go.transform, "-", new Color(0.72f, 0.72f, 0.76f), 62f, TextAnchor.MiddleCenter, 13, FontStyle.Bold, false);

        _rows.Add(new StatRow
        {
            Label = label,
            LowerIsBetter = lowerIsBetter,
            CurrentText = curT,
            ProposedText = propT,
            DeltaText = deltaT,
        });
    }

    private GameObject CreateRowContainer(string name, float height, float spacing)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = height;
        le.flexibleWidth = 1f;

        var hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = false;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = spacing;

        return go;
    }

    private void SetRow(int index, float current, float proposed, bool lowerIsBetter)
    {
        if (index >= _rows.Count) return;

        var row = _rows[index];
        float diff = proposed - current;
        Color color = GetColor(current, proposed, lowerIsBetter);

        row.CurrentText.text = Format(current);
        row.ProposedText.text = Format(proposed);
        row.DeltaText.text = FormatDelta(diff);

        row.ProposedText.color = color;
        row.DeltaText.color = color;
    }

    private static string Format(float v)
        => Mathf.Abs(v) < 10f ? v.ToString("F2") : v.ToString("F1");

    private static string FormatDelta(float v)
    {
        if (Mathf.Abs(v) < 0.001f) return "-";
        string sign = v > 0f ? "+" : "";
        return sign + Format(v);
    }

    private static Color GetColor(float current, float proposed, bool lowerIsBetter)
    {
        const float threshold = 0.001f;
        float diff = proposed - current;
        if (Mathf.Abs(diff) < threshold) return new Color(0.72f, 0.72f, 0.76f);

        bool improved = lowerIsBetter ? (diff < 0f) : (diff > 0f);
        return improved ? new Color(0.30f, 1f, 0.35f) : new Color(1f, 0.35f, 0.35f);
    }

    private static Text CreateText(
        Transform parent,
        string content,
        Color color,
        float width,
        TextAnchor anchor,
        int fontSize,
        FontStyle fontStyle,
        bool flexible)
    {
        var go = new GameObject("T", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.flexibleWidth = flexible ? 1f : 0f;

        var t = go.AddComponent<Text>();
        t.text = content;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = fontSize;
        t.fontStyle = fontStyle;
        t.color = color;
        t.alignment = anchor;

        return t;
    }
}
