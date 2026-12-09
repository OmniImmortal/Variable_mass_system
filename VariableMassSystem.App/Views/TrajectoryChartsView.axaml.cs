using System;
using System.ComponentModel;
using Avalonia.Controls;
using ScottPlot.Avalonia;
using VariableMassSystem.App.Charts;
using VariableMassSystem.Model;
using VariableMassSystem.ViewModel;

namespace VariableMassSystem.App.Views;

public partial class TrajectoryChartsView : UserControl
{
    private MainViewModel? _viewModel;

    public TrajectoryChartsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        AttachedToVisualTree += (_, _) => RenderCharts();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = DataContext as MainViewModel;
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        RenderCharts();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SimulationResult))
        {
            RenderCharts();
        }
    }

    private void RenderCharts()
    {
        var result = _viewModel?.SimulationResult;
        TrajectoryChartRenderer.RenderTrajectory(TrajectoryPlot, result);
        TrajectoryChartRenderer.RenderTimeSeries(
            HorizontalPositionPlot, result, point => point.X, "Координата x(t)", "x, м");
        TrajectoryChartRenderer.RenderTimeSeries(
            VerticalPositionPlot, result, point => point.Y, "Координата y(t)", "y, м");
        TrajectoryChartRenderer.RenderTimeSeries(
            SpeedPlot, result, point => point.Speed, "Модуль скорости |v|(t)", "|v|, м/с");
        TrajectoryChartRenderer.RenderTimeSeries(
            AccelerationPlot, result, point => point.Acceleration, "Модуль ускорения |a|(t)", "|a|, м/с²");
        TrajectoryChartRenderer.RenderTimeSeries(
            MassPlot, result, point => point.Mass, "Масса m(t)", "m, кг");
    }
}
