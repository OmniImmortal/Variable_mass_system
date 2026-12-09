using VariableMassSystem.Model;
using VariableMassSystem.ViewModel;

namespace VariableMassSystem.ViewModel.Tests;

public class MainViewModelTests
{
    [Fact]
    public void Constructor_LoadsValidWeatherRocketPreset()
    {
        var viewModel = new MainViewModel();

        Assert.Equal(MainViewModel.WeatherRocketPreset, viewModel.SelectedPreset);
        Assert.NotNull(viewModel.ValidatedParameters);
        Assert.Empty(viewModel.ValidationErrors);
        Assert.True(viewModel.LaunchCommand.CanExecute(null));
        Assert.True(viewModel.CanEditParameters);
    }

    [Fact]
    public void SelectingLaunchVehiclePreset_LoadsValidParameters()
    {
        var viewModel = new MainViewModel
        {
            SelectedPreset = MainViewModel.LaunchVehicleStagePreset
        };

        Assert.Equal(20000, viewModel.ValidatedParameters!.M0);
        Assert.Equal(5000, viewModel.ValidatedParameters.MDry);
        Assert.Empty(viewModel.ValidationErrors);
        Assert.True(viewModel.LaunchCommand.CanExecute(null));
    }

    [Fact]
    public void InvalidPhysicalParameters_DisableLaunchAndExposeValidationErrors()
    {
        var viewModel = new MainViewModel
        {
            M0 = "100",
            MDry = "200",
            LaunchAngleDeg = "0"
        };

        Assert.Null(viewModel.ValidatedParameters);
        Assert.False(viewModel.LaunchCommand.CanExecute(null));
        Assert.Contains(viewModel.ValidationErrors, error => error.Contains("M0"));
        Assert.Contains(viewModel.ValidationErrors, error => error.Contains("Угол"));
    }

    [Fact]
    public void InvalidNumericText_IsReportedForEachField()
    {
        var viewModel = new MainViewModel
        {
            M0 = "не число",
            TimeStep = "?"
        };

        Assert.Null(viewModel.ValidatedParameters);
        Assert.Contains(viewModel.ValidationErrors, error => error.Contains(nameof(RocketParameters.M0)));
        Assert.Contains(viewModel.ValidationErrors, error => error.Contains(nameof(RocketParameters.TimeStep)));
        Assert.False(viewModel.LaunchCommand.CanExecute(null));
    }

    [Fact]
    public void InsufficientThrust_ShowsModelErrorAndBlocksLaunch()
    {
        var viewModel = new MainViewModel
        {
            ExhaustVelocity = "100"
        };

        Assert.Null(viewModel.ValidatedParameters);
        Assert.Contains(RocketParameters.InsufficientThrustMessage, viewModel.ValidationErrors);
        Assert.False(viewModel.LaunchCommand.CanExecute(null));
    }

    [Fact]
    public void ZeroGravity_AllowsValidParametersWithInsufficientVerticalThrust()
    {
        var viewModel = new MainViewModel
        {
            G = "0",
            ExhaustVelocity = "1",
            LaunchAngleDeg = "10"
        };

        Assert.NotNull(viewModel.ValidatedParameters);
        Assert.True(viewModel.LaunchCommand.CanExecute(null));
        Assert.Empty(viewModel.ValidationErrors);
    }

    [Fact]
    public void Reset_RestoresDefaultPresetAndParameters()
    {
        var viewModel = new MainViewModel
        {
            SelectedPreset = MainViewModel.LaunchVehicleStagePreset,
            M0 = "1",
            G = "0"
        };

        viewModel.ResetCommand.Execute(null);

        Assert.Equal(MainViewModel.WeatherRocketPreset, viewModel.SelectedPreset);
        Assert.Equal(500, viewModel.ValidatedParameters!.M0);
        Assert.Equal(200, viewModel.ValidatedParameters.MDry);
        Assert.Empty(viewModel.ValidationErrors);
    }

    [Fact]
    public void ThrustMode_IsCopiedIntoValidatedParameters()
    {
        var viewModel = new MainViewModel { ThrustMode = ThrustMode.VelocityAligned };

        Assert.Equal(ThrustMode.VelocityAligned, viewModel.ValidatedParameters!.ThrustMode);
        Assert.Equal(1, viewModel.SelectedThrustModeIndex);
    }

    [Fact]
    public void SelectingThrustModeOption_UpdatesSimulationParameters()
    {
        var viewModel = new MainViewModel { SelectedThrustModeIndex = 1 };

        Assert.Equal(ThrustMode.VelocityAligned, viewModel.ThrustMode);
        Assert.Equal(ThrustMode.VelocityAligned, viewModel.ValidatedParameters!.ThrustMode);
    }

    [Fact]
    public async Task LaunchCommand_RunsSimulationAndPublishesResult()
    {
        var viewModel = new MainViewModel { MaxTime = "1" };

        await viewModel.LaunchCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.SimulationResult);
        Assert.Equal(EndReason.MaxTimeReached, viewModel.SimulationResult!.EndReason);
        Assert.Equal(1, viewModel.SimulationResult.FlightTime);
        Assert.Equal("Расчёт завершён.", viewModel.StatusMessage);
        Assert.Equal("Завершение: предел времени", viewModel.FlightEndSummary);
        Assert.Equal("Выгорание: —", viewModel.BurnoutSummary);
        Assert.False(viewModel.IsRunning);
        Assert.True(viewModel.CanEditParameters);
    }

    [Fact]
    public async Task LaunchCommand_UpdatesBurnoutSummaryWhenFuelBurnsOut()
    {
        var viewModel = new MainViewModel { MaxTime = "60.1" };

        await viewModel.LaunchCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.SimulationResult!.BurnoutPoint);
        Assert.StartsWith("Выгорание: t = ", viewModel.BurnoutSummary);
    }

    [Fact]
    public async Task Reset_ClearsPreviousSimulationResult()
    {
        var viewModel = new MainViewModel { MaxTime = "1" };
        await viewModel.LaunchCommand.ExecuteAsync(null);

        viewModel.ResetCommand.Execute(null);

        Assert.Null(viewModel.SimulationResult);
        Assert.Equal(string.Empty, viewModel.StatusMessage);
    }
}
