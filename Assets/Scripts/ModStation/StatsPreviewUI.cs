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
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        vlg.spacing = 2f;
        vlg.padding = new RectOffset(4, 4, 4, 4);

        AddHeader();
        AddRow("Dano",          false);
        AddRow("Alcance",       false);
        AddRow("Cadência",      false);
        AddRow("Pente",         false);
        AddRow("Recarga",       true);
        AddRow("Calor",         false);
        AddRow("Spread Hip",    true);
        AddRow("Spread Mira",   true);
        AddRow("Spread Mov",    true);
        AddRow("Bloom/Tiro",    true);
        AddRow("Rec Bloom",     false);
        AddRow("Recuo",         true);
        AddRow("Ctrl Recuo",    false);
        AddRow("Rec Recuo",     false);
        AddRow("Estabilidade",  false);
        AddRow("Vel. Mira",     false);
    }

    public void Refresh(WeaponStats current, WeaponStats proposed)
    {
        if (_rows.Count == 0) return;

        SetRow(0,  current.damage,            proposed.damage,            false);
        SetRow(1,  current.range,             proposed.range,             false);
        SetRow(2,  current.fireRate,          proposed.fireRate,          false);
        SetRow(3,  current.magazineSize,      proposed.magazineSize,      false);
        SetRow(4,  current.reloadTime,        proposed.reloadTime,        true);
        SetRow(5,  current.heatCapacity,      proposed.heatCapacity,      false);
        SetRow(6,  current.hipSpread,         proposed.hipSpread,         true);
        SetRow(7,  current.adsSpread,         proposed.adsSpread,         true);
        SetRow(8,  current.moveSpreadPenalty, proposed.moveSpreadPenalty, true);
        SetRow(9,  current.spreadPerShot,     proposed.spreadPerShot,     true);
        SetRow(10, current.spreadRecovery,    proposed.spreadRecovery,    false);
        SetRow(11, current.recoilStrength,    proposed.recoilStrength,    true);
        SetRow(12, current.recoilControl,     proposed.recoilControl,     false);
        SetRow(13, current.recoilRecovery,    proposed.recoilRecovery,    false);
        SetRow(14, current.stability,         proposed.stability,         false);
        SetRow(15, current.adsSpeed,          proposed.adsSpeed,          false);
    }

    private void AddHeader()
    {
        var go = new GameObject("Header", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 20f);
        var hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.childForceExpandWidth  = true;
        hlg.childForceExpandHeight = false;
        hlg.spacing = 4f;

        CreateText(go.transform, "Stat",     Color.gray,  120f, TextAnchor.MiddleLeft);
        CreateText(go.transform, "Atual",    Color.gray,  60f,  TextAnchor.MiddleCenter);
        CreateText(go.transform, "Proposto", Color.gray,  60f,  TextAnchor.MiddleCenter);
    }

    private void AddRow(string label, bool lowerIsBetter)
    {
        var go = new GameObject("Row_" + label, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 18f);
        var hlg = go.AddComponent<HorizontalLayoutGroup>();
        hlg.childForceExpandWidth  = true;
        hlg.childForceExpandHeight = false;
        hlg.spacing = 4f;

        CreateText(go.transform, label, Color.white, 120f, TextAnchor.MiddleLeft);
        var curT  = CreateText(go.transform, "—", Color.white, 60f, TextAnchor.MiddleCenter);
        var propT = CreateText(go.transform, "—", Color.white, 60f, TextAnchor.MiddleCenter);

        _rows.Add(new StatRow { Label = label, LowerIsBetter = lowerIsBetter, CurrentText = curT, ProposedText = propT });
    }

    private void SetRow(int index, float current, float proposed, bool lowerIsBetter)
    {
        if (index >= _rows.Count) return;
        var row = _rows[index];
        row.CurrentText.text  = Format(current);
        row.ProposedText.text = Format(proposed);
        row.ProposedText.color = GetColor(current, proposed, lowerIsBetter);
    }

    private static string Format(float v) => v < 10f ? v.ToString("F2") : v.ToString("F1");

    private static Color GetColor(float current, float proposed, bool lowerIsBetter)
    {
        const float threshold = 0.001f;
        float diff = proposed - current;
        if (Mathf.Abs(diff) < threshold) return Color.white;
        bool improved = lowerIsBetter ? (diff < 0f) : (diff > 0f);
        return improved ? new Color(0.3f, 1f, 0.3f) : new Color(1f, 0.35f, 0.35f);
    }

    private static Text CreateText(Transform parent, string content, Color color, float width, TextAnchor anchor)
    {
        var go = new GameObject("T", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.flexibleWidth  = anchor == TextAnchor.MiddleLeft ? 1f : 0f;
        var t = go.AddComponent<Text>();
        t.text      = content;
        t.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize  = 11;
        t.color     = color;
        t.alignment = anchor;
        return t;
    }
}
