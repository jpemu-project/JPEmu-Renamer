// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace JPEmuRenamer.Ui;

/// <summary>
/// 中身の幅を親に求めない枠。一覧（VirtualizingStackPanel）は、行が一度でも広い幅を求めると、
/// 窓を狭めたあともその幅で並べ続け、行が右へはみ出す。行の中身をこれで包み、いつも一覧の幅に合わせる
/// </summary>
public sealed class FollowWidth : Decorator
{
    protected override Size MeasureOverride(Size constraint) => new(0, base.MeasureOverride(constraint).Height);
}

/// <summary>
/// ボタンを横に並べ、幅いっぱいに分ける。全部が入るなら同じ幅、入らないボタンがあれば、文字の長さに合わせて分ける
/// （それでも足りない分は、中身の ShrinkToFit が文字を縮める）
/// </summary>
public sealed class FitRow : Panel
{
    private double[] needs = [];

    /// <summary>それぞれの幅。needs は、縮めないときに要る幅</summary>
    public static double[] Split(double width, double[] needs)
    {
        double same = width / Math.Max(1, needs.Length), sum = needs.Sum();
        return needs.All(n => n + 2 <= same) || sum <= 0 ? needs.Select(_ => same).ToArray() : needs.Select(n => width * n / sum).ToArray();
    }

    protected override Size MeasureOverride(Size available)
    {
        var all = InternalChildren.Cast<UIElement>().ToList();
        foreach (var c in all) c.Measure(new Size(double.PositiveInfinity, available.Height));
        needs = all.Select(c => c.DesiredSize.Width).ToArray();
        if (double.IsInfinity(available.Width)) return new Size(needs.Sum(), all.Select(c => c.DesiredSize.Height).DefaultIfEmpty().Max());
        var widths = Split(available.Width, needs);
        for (int i = 0; i < all.Count; i++) all[i].Measure(new Size(widths[i], available.Height));
        return new Size(Math.Min(available.Width, needs.Sum()), all.Select(c => c.DesiredSize.Height).DefaultIfEmpty().Max());
    }

    protected override Size ArrangeOverride(Size size)
    {
        var widths = Split(size.Width, needs);
        double x = 0;
        for (int i = 0; i < widths.Length; x += widths[i++]) InternalChildren[i].Arrange(new Rect(x, 0, widths[i], size.Height));
        return size;
    }
}

/// <summary>
/// ShrinkToFit の中に置く文字。縮めた文字は、もらった幅いっぱいの大きさを返すので、文字や太さが変わっても大きさが同じに見え、
/// 親は測り直さない（前の文字に合わせた縮み方と幅が残る）。変わったことを、ShrinkToFit と FitRow に知らせる
/// </summary>
public sealed class FitText : TextBlock
{
    static FitText()
    {
        // 元の値と動きはそのまま引き継がれ、知らせる処理だけが足される
        foreach (var p in new[] { TextProperty, FontFamilyProperty, FontSizeProperty, FontWeightProperty })
            p.OverrideMetadata(typeof(FitText), new FrameworkPropertyMetadata((d, _) => Tell(d)));
    }

    private static void Tell(DependencyObject text)
    {
        // 親をたどるのは、ボタン1つの中から FitRow まで
        var p = VisualTreeHelper.GetParent(text);
        for (int i = 0; p != null && i < 8; i++, p = VisualTreeHelper.GetParent(p))
        {
            if (p is ShrinkToFit s) s.InvalidateMeasure();
            if (p is FitRow r) { r.InvalidateMeasure(); return; }
        }
    }
}

/// <summary>
/// 中身（文字）が幅に入りきらないときだけ、入る大きさまで縮める。MinScale より小さくはしない
/// （それでも入らなければ、中身の「…」や折り返しに任せる）。フォントや文字サイズが変わっても、その場で決め直す
/// </summary>
public sealed class ShrinkToFit : Decorator
{
    public double MinScale { get; set; } = 0.7;

    /// <summary>幅は整数に丸められるので、ぴったりだと足りずに「…」になる。その分の余裕</summary>
    private const double Slack = 2;

    private double scale = 1;

    protected override Size MeasureOverride(Size constraint)
    {
        if (Child == null) return new Size();
        Child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var need = Child.DesiredSize.Width;
        scale = need + Slack > constraint.Width ? Math.Clamp(constraint.Width / (need + Slack), MinScale, 1) : 1;
        Child.Measure(new Size(constraint.Width / scale, constraint.Height / scale));
        return new Size(Math.Min(constraint.Width, Child.DesiredSize.Width * scale), Child.DesiredSize.Height * scale);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (Child == null) return arrangeSize;
        Child.RenderTransform = scale < 1 ? new ScaleTransform(scale, scale) : Transform.Identity;
        // 幅の丸めで1ピクセル足りず、最後の文字の端が切れることがあるので、中身が求めた幅は必ず渡す
        Child.Arrange(new Rect(0, 0, Math.Max(arrangeSize.Width / scale, Child.DesiredSize.Width), arrangeSize.Height / scale));
        return arrangeSize;
    }
}
