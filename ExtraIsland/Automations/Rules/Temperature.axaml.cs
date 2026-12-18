using System.Globalization;
using System.Text.Json.Serialization;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Models.Ruleset;
using ClassIsland.Core.Models.Weather;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;

namespace ExtraIsland.Automations.Rules;

public partial class Temperature : RuleSettingsControlBase<TemperatureConfig> {
    internal const string RuleId = "extraIsland.rule.temperature";

    public Temperature() {
        InitializeComponent();
    }

    internal static RuleRegistryInfo.HandleDelegate CreateHandler(
        IServiceProvider services, IWeatherService weather, ILogger<Register> logger) {
        // In ClassIsland 2.1.1.1 IWeatherService reports readiness, but only the host's
        // public SettingsService.Settings.LastWeatherInfo exposes the snapshot. Resolve
        // that one host-only path once; read its current snapshot on each evaluation.
        var serviceType = weather.GetType().Assembly.GetType("ClassIsland.Services.SettingsService");
        var settings = serviceType?.GetProperty("Settings");
        var snapshot = settings?.PropertyType.GetProperty("LastWeatherInfo");
        if (serviceType == null || services.GetService(serviceType) is not { } service ||
            settings == null || snapshot?.PropertyType != typeof(WeatherInfo)) {
            logger.LogWarning("无法读取 ClassIsland 的天气快照，气温规则将不匹配。");
            return _ => false;
        }

        return raw => raw is TemperatureConfig config && !config.IsEmpty && !config.IsReversed &&
                      weather.IsWeatherRefreshed && settings.GetValue(service) is { } currentSettings &&
                      snapshot.GetValue(currentSettings) is WeatherInfo info &&
                      config.Matches(info.Current?.Temperature);
    }
}

public partial class TemperatureConfig : ObservableObject {
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsEmpty), nameof(IsReversed))]
    private decimal? _minimum;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsEmpty), nameof(IsReversed))]
    private decimal? _maximum;

    [JsonIgnore] public bool IsEmpty => Minimum == null && Maximum == null;
    [JsonIgnore] public bool IsReversed => Minimum > Maximum;

    internal bool Matches(ValueUnitPair? reading) {
        if (reading?.Unit?.Trim() is not ("℃" or "°C" or "C") ||
            !decimal.TryParse(reading.Value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var celsius))
            return false;

        return (Minimum == null || celsius >= Minimum) && (Maximum == null || celsius <= Maximum);
    }
}
