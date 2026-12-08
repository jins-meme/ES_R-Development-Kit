using System.Drawing.Drawing2D;

namespace MEME_Academic_Sample.UI;

/// <summary>
/// メガネ(ES_R)の電池残量。角丸の枠の中に電池の絵(5 目盛り)と数字を描く(Android の BatteryIcon・iOS の BatteryChip と同じ役)。
/// 残量はデータパケットに乗ってくる 0〜5 で、0 は充電中(電池の絵に稲妻を重ね、数字は出さない)。
/// 計測を始めるまでは分からない(-1 = "?")。
/// </summary>
public sealed class BatteryChip : Control
{
    /// <summary>目盛りの数(残量の最大値)</summary>
    public const int Steps = 5;

    /// <summary>充電中を表す残量</summary>
    public const int ChargingLevel = 0;

    /// <summary>この大きさ(96 DPI)を基準に描く。フォームの拡大で Size が変わったら同じ比で大きくする</summary>
    private const float BaseHeight = 22f;

    /// <summary>稲妻の形(幅 1 × 高さ 1 の箱の中の座標)</summary>
    private static readonly PointF[] Bolt =
    [
        new(0.62f, 0f), new(0.12f, 0.58f), new(0.46f, 0.58f), new(0.36f, 1f), new(0.88f, 0.40f), new(0.54f, 0.40f),
    ];

    /// <summary>マウスを載せたときの説明。"?" の意味(計測を始めるまで分からない)もここで伝える</summary>
    private readonly ToolTip toolTip = new();

    private int _level = -1;

    public BatteryChip()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor,
            true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        UpdateToolTipText();
    }

    /// <summary>0〜<see cref="Steps"/>(0 は充電中)。分からなければ -1(範囲外の値も -1 として出す)</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Level
    {
        get => _level;
        set
        {
            var v = value is >= 0 and <= Steps ? value : -1;
            if (v == _level)
            {
                return;
            }

            _level = v;
            UpdateToolTipText();
            Invalidate();
        }
    }

    private bool IsCharging => _level == ChargingLevel;

    /// <summary>出している状態("?"・"charging"・数字)。自己テストも見る</summary>
    [System.ComponentModel.Browsable(false)]
    public string LevelText => _level switch
    {
        < 0 => "?",
        ChargingLevel => "charging",
        _ => _level.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    private void UpdateToolTipText()
    {
        AccessibleName = _level switch
        {
            < 0 => "Glasses battery: shown while measuring",
            ChargingLevel => "Glasses battery: charging",
            _ => $"Glasses battery: {_level} / {Steps}",
        };
        toolTip.SetToolTip(this, AccessibleName);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var back = Parent?.BackColor ?? SystemColors.Control;
        g.Clear(back);
        var s = Height / BaseHeight;
        var ink = _level >= 0 ? ForeColor : SystemColors.GrayText;

        // 外の角丸の枠(ボタンと同じ線)
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = UiTheme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), UiTheme.CornerRadius * s))
        using (var pen = new Pen(UiTheme.Border))
        {
            g.DrawPath(pen, path);
        }

        // 電池の絵: 本体(枠 1 + 余白 1 + 目盛り 3 × 5 + すき間 1 × 4 + 余白 1 + 枠 1 = 23)と右の出っ張り。
        // 細い線がにじまないよう、位置は整数の画素に丸めてアンチエイリアスを切って描く
        g.SmoothingMode = SmoothingMode.None;
        int P(float v) => (int)Math.Round(v * s);
        var line = Math.Max(1, P(1));
        var seg = Math.Max(2, P(3));
        var gap = Math.Max(1, P(1));
        var pad = Math.Max(1, P(1));
        var segH = Math.Max(4, P(6));
        var nubW = Math.Max(2, P(2));
        var bodyW = line * 2 + pad * 2 + seg * Steps + gap * (Steps - 1);
        var bodyH = line * 2 + pad * 2 + segH;
        // 充電中は数字を出さないので、電池の絵を枠の真ん中に置く
        var x0 = IsCharging ? (Width - bodyW - nubW) / 2 : P(7);
        var y0 = (Height - bodyH) / 2;

        using (var brush = new SolidBrush(ink))
        {
            // 本体の枠(4 辺を塗る。DrawRectangle は太さ 1 以外で外へはみ出すため)
            g.FillRectangle(brush, x0, y0, bodyW, line);
            g.FillRectangle(brush, x0, y0 + bodyH - line, bodyW, line);
            g.FillRectangle(brush, x0, y0, line, bodyH);
            g.FillRectangle(brush, x0 + bodyW - line, y0, line, bodyH);

            var nubH = Math.Max(2, bodyH / 2 - line);
            g.FillRectangle(brush, x0 + bodyW, y0 + (bodyH - nubH) / 2, nubW, nubH);

            for (var k = 0; k < Math.Max(_level, 0); k++)
            {
                g.FillRectangle(brush, x0 + line + pad + k * (seg + gap), y0 + line + pad, seg, segH);
            }

            if (IsCharging)
            {
                // 稲妻は本体の上下に少しはみ出させて大きく見せ、枠と重なる所は背景の色の縁で切る
                var h = bodyH + P(6);
                var w = h * 0.62f;
                var box = new RectangleF(x0 + (bodyW - w) / 2f, y0 + (bodyH - h) / 2f, w, h);
                using var bolt = new GraphicsPath();
                bolt.AddPolygon(Bolt.Select(p => new PointF(box.Left + p.X * box.Width, box.Top + p.Y * box.Height)).ToArray());
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var halo = new Pen(back, Math.Max(2f, 2.5f * s)) { LineJoin = LineJoin.Round })
                {
                    g.DrawPath(halo, bolt);
                }

                g.FillPath(brush, bolt);
                return;
            }
        }

        // 数字(分からなければ "?")。電池の絵の右、残りの幅の中央
        var textLeft = x0 + bodyW + nubW + P(3);
        var textRect = new Rectangle(textLeft, 0, Math.Max(1, Width - textLeft - P(4)), Height);
        TextRenderer.DrawText(g, LevelText, Font, textRect, ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
