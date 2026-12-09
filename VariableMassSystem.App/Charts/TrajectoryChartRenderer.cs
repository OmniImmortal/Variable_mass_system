using System;
using System.Collections.Generic;
using System.Linq;
using ScottPlot;
using ScottPlot.Avalonia;
using VariableMassSystem.Model;

namespace VariableMassSystem.App.Charts;

internal static class TrajectoryChartRenderer
{
    public static void RenderTrajectory(AvaPlot control, SimulationResult? result)
    {
        var plot = control.Plot;
        plot.Clear();
        plot.Title("Траектория y(x)");
        plot.XLabel("x, м");
        plot.YLabel("y, м");
        AddZeroAxes(plot);

        if (result is { Points.Count: > 0 })
        {
            var points = result.Points;
            var x = points.Select(point => point.X).ToArray();
            var y = points.Select(point => point.Y).ToArray();
            var trajectory = plot.Add.Scatter(x, y);
            trajectory.LegendText = "Траектория";

            if (result.BurnoutPoint is { } burnout)
            {
                var marker = plot.Add.Scatter(new[] { burnout.X }, new[] { burnout.Y });
                marker.LegendText = "Выгорание";
                marker.LineWidth = 0;
                marker.MarkerSize = 8;
            }

            if (result.ApogeePoint is { } apogee)
            {
                var marker = plot.Add.Scatter(new[] { apogee.X }, new[] { apogee.Y });
                marker.LegendText = "Апогей";
                marker.LineWidth = 0;
                marker.MarkerSize = 8;
            }

            AddForceVectors(plot, points);
            plot.ShowLegend();
            plot.Axes.AutoScale();
            AdjustLimits(plot);
        }

        control.Refresh();
    }

    public static void RenderTimeSeries(
        AvaPlot control,
        SimulationResult? result,
        Func<TrajectoryPoint, double> selector,
        string title,
        string yLabel)
    {
        var plot = control.Plot;
        plot.Clear();
        plot.Title(title);
        plot.XLabel("Время, с");
        plot.YLabel(yLabel);
        AddZeroAxes(plot);

        if (result is { Points.Count: > 0 })
        {
            var points = result.Points;
            var times = points.Select(point => point.T).ToArray();
            var values = points.Select(selector).ToArray();
            plot.Add.Scatter(times, values);

            if (result.BurnoutPoint is { } burnout)
            {
                plot.Add.VerticalLine(burnout.T).Text = "Выгорание";
            }

            if (result.ApogeePoint is { } apogee)
            {
                plot.Add.VerticalLine(apogee.T).Text = "Апогей";
            }

            plot.Axes.AutoScale();
            AdjustLimits(plot);
        }

        control.Refresh();
    }

    /// <summary>
    /// «Крестовина»: жирные чёрные линии X = 0 и Y = 0.
    /// </summary>
    private static void AddZeroAxes(Plot plot)
    {
        var zeroX = plot.Add.VerticalLine(0);
        zeroX.LineColor = Colors.Black;
        zeroX.LineWidth = 2;

        var zeroY = plot.Add.HorizontalLine(0);
        zeroY.LineColor = Colors.Black;
        zeroY.LineWidth = 2;
    }

    /// <summary>
    /// Гарантирует, что ноль попадает в кадр (крестовина видна), и защищает от
    /// выроженных диапазонов: при вертикальном старте x ~ 1e-11, и без этой защиты
    /// ось схлопывается в точку, а все деления подписываются как "0".
    /// </summary>
    private static void AdjustLimits(Plot plot)
    {
        var limits = plot.Axes.GetLimits();
        var (left, right) = EnsureSpan(Math.Min(limits.Left, 0), Math.Max(limits.Right, 0));
        var (bottom, top) = EnsureSpan(Math.Min(limits.Bottom, 0), Math.Max(limits.Top, 0));

        var xPad = (right - left) * 0.02;
        var yPad = (top - bottom) * 0.02;
        plot.Axes.SetLimits(left - xPad, right + xPad, bottom - yPad, top + yPad);
    }

    private static (double Min, double Max) EnsureSpan(double min, double max)
    {
        const double minSpan = 1e-6;
        if (max - min > minSpan)
        {
            return (min, max);
        }

        // Диапазон выродился (все значения практически совпадают): рисуем осмысленное окно.
        var center = (min + max) / 2;
        if (Math.Abs(center) <= 1)
        {
            return (-1, 1);
        }

        var half = Math.Abs(center) * 0.5;
        return (center - half, center + half);
    }

    private static void AddForceVectors(Plot plot, IReadOnlyList<TrajectoryPoint> points)
    {
        if (points.Count < 2)
        {
            return;
        }

        var maxExtent = Math.Max(
            points.Max(point => point.X) - points.Min(point => point.X),
            points.Max(point => point.Y) - points.Min(point => point.Y));
        if (maxExtent <= 0)
        {
            return;
        }

        var vectorLength = maxExtent * 0.045;
        var stride = Math.Max(1, points.Count / 16);

        // Пороги отсечения: микро-векторы (числовой шум при вертикальном старте,
        // нулевая скорость в апогее) не рисуются и не растягивают оси.
        var maxSpeed = points.Max(point => point.Speed);
        var maxThrust = points.Max(point => Magnitude(point.ThrustX, point.ThrustY));
        var maxDrag = points.Max(point => Magnitude(point.DragX, point.DragY));

        for (var index = stride; index < points.Count; index += stride)
        {
            var point = points[index];
            AddArrow(plot, point, point.Vx, point.Vy, vectorLength, Colors.Blue, maxSpeed * 1e-6);
            AddArrow(plot, point, point.ThrustX, point.ThrustY, vectorLength, Colors.Red, maxThrust * 1e-6);
            AddArrow(plot, point, point.DragX, point.DragY, vectorLength, Colors.Green, maxDrag * 1e-6);
        }
    }

    private static void AddArrow(
        Plot plot,
        TrajectoryPoint point,
        double vectorX,
        double vectorY,
        double length,
        Color color,
        double minMagnitude)
    {
        var magnitude = Magnitude(vectorX, vectorY);
        if (magnitude <= minMagnitude)
        {
            return;
        }

        var arrow = plot.Add.Arrow(
            point.X,
            point.Y,
            point.X + vectorX / magnitude * length,
            point.Y + vectorY / magnitude * length);
        arrow.ArrowLineColor = color;
        arrow.ArrowFillColor = color;
    }

    private static double Magnitude(double x, double y) => Math.Sqrt(x * x + y * y);
}