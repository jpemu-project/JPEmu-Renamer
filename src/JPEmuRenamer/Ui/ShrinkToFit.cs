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
        Child.Arrange(new Rect(0, 0, arrangeSize.Width / scale, arrangeSize.Height / scale));
        return arrangeSize;
    }
}
