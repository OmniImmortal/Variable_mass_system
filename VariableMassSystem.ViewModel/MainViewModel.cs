using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VariableMassSystem.Model;

namespace VariableMassSystem.ViewModel;

public partial class MainViewModel : ViewModelBase
{
    public const string WeatherRocketPreset = "Метеорологическая ракета";
    public const string LaunchVehicleStagePreset = "Ступень РН";

    public IReadOnlyList<string> Presets { get; } =
    [
        WeatherRocketPreset,
        LaunchVehicleStagePreset
    ];

    public IReadOnlyList<string> ThrustModeLabels { get; } =
    [
        "Фиксированный угол",
        "По направлению скорости"
    ];

    public ObservableCollection<string> ValidationErrors { get; } = [];

    [ObservableProperty]
    private string _selectedPreset = WeatherRocketPreset;

    [ObservableProperty]
    private string _m0 = "500";

    [ObservableProperty]
    private string _mDry = "200";

    [ObservableProperty]
    private string _massFlowRate = "5";

    [ObservableProperty]
    private string _exhaustVelocity = "2200";

    [ObservableProperty]
    private string _launchAngleDeg = "80";

    [ObservableProperty]
    private string _timeStep = "0.02";

    [ObservableProperty]
    private string _g = "9.81";

    [ObservableProperty]
    private string _dragCoefficient = "0.45";

    [ObservableProperty]
    private string _crossSectionArea = "0.5";

    [ObservableProperty]
    private string _airDensity = "1.225";

    [ObservableProperty]
    private string _maxTime = "3600";

    [ObservableProperty]
    private ThrustMode _thrustMode = ThrustMode.FixedAngle;

    [ObservableProperty]
    private int _selectedThrustModeIndex;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private RocketParameters? _validatedParameters;

    [ObservableProperty]
    private SimulationResult? _simulationResult;

    [ObservableProperty]
    private bool _isRunning;

    public string BurnoutSummary => SimulationResult?.BurnoutPoint is { } point
        ? $"Выгорание: t = {point.T:F2} с, h = {point.Y:F2} м"
        : "Выгорание: —";

    public string ApogeeSummary => SimulationResult?.ApogeePoint is { } point
        ? $"Апогей: t = {point.T:F2} с, h = {point.Y:F2} м"
        : "Апогей: —";

    public string FlightEndSummary => SimulationResult?.EndReason switch
    {
        EndReason.Impact => "Завершение: падение",
        EndReason.MaxTimeReached => "Завершение: предел времени",
        _ => "Завершение: —"
    };

    public bool CanEditParameters => !IsRunning;

    public MainViewModel()
    {
        ApplyPreset(WeatherRocketPreset);
        RefreshValidation();
    }

    partial void OnSelectedPresetChanged(string value)
    {
        if (value is WeatherRocketPreset or LaunchVehicleStagePreset)
        {
            ApplyPreset(value);
        }
    }

    partial void OnM0Changed(string value) => RefreshValidation();
    partial void OnMDryChanged(string value) => RefreshValidation();
    partial void OnMassFlowRateChanged(string value) => RefreshValidation();
    partial void OnExhaustVelocityChanged(string value) => RefreshValidation();
    partial void OnLaunchAngleDegChanged(string value) => RefreshValidation();
    partial void OnTimeStepChanged(string value) => RefreshValidation();
    partial void OnGChanged(string value) => RefreshValidation();
    partial void OnDragCoefficientChanged(string value) => RefreshValidation();
    partial void OnCrossSectionAreaChanged(string value) => RefreshValidation();
    partial void OnAirDensityChanged(string value) => RefreshValidation();
    partial void OnMaxTimeChanged(string value) => RefreshValidation();

    partial void OnThrustModeChanged(ThrustMode value)
    {
        SelectedThrustModeIndex = (int)value;
        RefreshValidation();
    }

    partial void OnSelectedThrustModeIndexChanged(int value)
    {
        if (value >= 0 && value < ThrustModeLabels.Count)
        {
            ThrustMode = (ThrustMode)value;
        }
    }

    partial void OnIsRunningChanged(bool value)
    {
        OnPropertyChanged(nameof(CanEditParameters));
        LaunchCommand.NotifyCanExecuteChanged();
    }

    partial void OnSimulationResultChanged(SimulationResult? value)
    {
        OnPropertyChanged(nameof(BurnoutSummary));
        OnPropertyChanged(nameof(ApogeeSummary));
        OnPropertyChanged(nameof(FlightEndSummary));
    }

    [RelayCommand]
    private void Reset()
    {
        SelectedPreset = WeatherRocketPreset;
        if (SelectedPreset == WeatherRocketPreset)
        {
            ApplyPreset(WeatherRocketPreset);
        }

        StatusMessage = string.Empty;
        SimulationResult = null;
        RefreshValidation();
    }

    [RelayCommand(CanExecute = nameof(CanLaunch))]
    private async Task LaunchAsync()
    {
        var parameters = ValidatedParameters;
        if (parameters is null)
        {
            RefreshValidation();
            return;
        }

        IsRunning = true;
        StatusMessage = "Выполняется расчёт...";
        try
        {
            SimulationResult = await Task.Run(
                () => new RocketSimulator().Simulate(parameters));
            StatusMessage = "Расчёт завершён.";
        }
        catch (Exception exception) when (
            exception is ArgumentException or ArithmeticException or InvalidOperationException)
        {
            SimulationResult = null;
            StatusMessage = $"Ошибка расчёта: {exception.Message}";
        }
        finally
        {
            IsRunning = false;
        }
    }

    private bool CanLaunch() => ValidatedParameters is not null && !IsRunning;

    private void ApplyPreset(string preset)
    {
        if (preset == WeatherRocketPreset)
        {
            M0 = "500";
            MDry = "200";
            MassFlowRate = "5";
            ExhaustVelocity = "2200";
            LaunchAngleDeg = "80";
            TimeStep = "0.02";
        }
        else
        {
            M0 = "20000";
            MDry = "5000";
            MassFlowRate = "100";
            ExhaustVelocity = "2800";
            LaunchAngleDeg = "85";
            TimeStep = "0.02";
        }

        G = "9.81";
        DragCoefficient = "0.45";
        CrossSectionArea = "0.5";
        AirDensity = "1.225";
        MaxTime = "3600";
        ThrustMode = ThrustMode.FixedAngle;
    }

    private void RefreshValidation()
    {
        ValidationErrors.Clear();
        ValidatedParameters = null;
        SimulationResult = null;

        var isValid = true;
        isValid &= TryParse(M0, nameof(M0), out var m0);
        isValid &= TryParse(MDry, nameof(MDry), out var mDry);
        isValid &= TryParse(MassFlowRate, nameof(MassFlowRate), out var massFlowRate);
        isValid &= TryParse(ExhaustVelocity, nameof(ExhaustVelocity), out var exhaustVelocity);
        isValid &= TryParse(LaunchAngleDeg, nameof(LaunchAngleDeg), out var launchAngleDeg);
        isValid &= TryParse(TimeStep, nameof(TimeStep), out var timeStep);
        isValid &= TryParse(G, nameof(G), out var gravity);
        isValid &= TryParse(DragCoefficient, nameof(DragCoefficient), out var dragCoefficient);
        isValid &= TryParse(CrossSectionArea, nameof(CrossSectionArea), out var crossSectionArea);
        isValid &= TryParse(AirDensity, nameof(AirDensity), out var airDensity);
        isValid &= TryParse(MaxTime, nameof(MaxTime), out var maxTime);
        if (!isValid)
        {
            StatusMessage = ValidationErrors.Count == 1
                ? ValidationErrors[0]
                : "Исправьте ошибки ввода параметров.";
            LaunchCommand.NotifyCanExecuteChanged();
            return;
        }

        var parameters = new RocketParameters
        {
            M0 = m0,
            MDry = mDry,
            MassFlowRate = massFlowRate,
            ExhaustVelocity = exhaustVelocity,
            LaunchAngleDeg = launchAngleDeg,
            TimeStep = timeStep,
            G = gravity,
            DragCoefficient = dragCoefficient,
            CrossSectionArea = crossSectionArea,
            AirDensity = airDensity,
            MaxTime = maxTime,
            ThrustMode = ThrustMode
        };

        foreach (var error in parameters.Validate())
        {
            ValidationErrors.Add(error);
        }

        if (ValidationErrors.Count == 0)
        {
            ValidatedParameters = parameters;
            StatusMessage = string.Empty;
        }
        else
        {
            StatusMessage = string.Join(Environment.NewLine, ValidationErrors);
        }

        LaunchCommand.NotifyCanExecuteChanged();
    }

    private bool TryParse(string text, string parameterName, out double value)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) ||
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        ValidationErrors.Add($"Параметр {parameterName}: введите число.");
        return false;
    }
}
