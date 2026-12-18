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

    internal static Func<decimal?> CreateReader(
        IServiceProvider services, IWeatherService weather, ILogger<Register> logger) {
        // In ClassIsland 2.1.1.1 IWeatherService reports readiness, but only the host's
        // public SettingsService.Settings.LastWeatherInfo exposes the snapshot. Resolve
        // that one host-only path once; read its current snapshot on each evaluation.
        var serviceType = weather.GetType().Assembly.GetType("ClassIsland.Services.SettingsService");
        var settings = serviceType?.GetProperty("Settings");
        var snapshot = settings?.PropertyType.GetProperty("LastWeatherInfo");
        if (serviceType == null || services.GetService(serviceType) is not { } service ||
            settings == null || snapshot?.PropertyType != typeof(WeatherInfo)) {
            logger.LogWarning("无法读取 ClassIsland 的天气快照，气温规则与气温数据块将不可用。");
            return static () => null;
        }

        return () => weather.IsWeatherRefreshed &&
                     settings.GetValue(service) is { } currentSettings &&
                     snapshot.GetValue(currentSettings) is WeatherInfo info &&
                     TryParseCelsius(info.Current?.Temperature, out var celsius)
            ? celsius
            : null;
    }

    internal static RuleRegistryInfo.HandleDelegate CreateHandler(Func<decimal?> readCelsius) =>
        raw => raw is TemperatureConfig config && !config.IsEmpty && !config.IsReversed &&
               readCelsius() is { } celsius && config.Matches(celsius);

    internal static bool TryParseCelsius(ValueUnitPair? reading, out decimal celsius) {
        celsius = default;
        return reading?.Unit?.Trim() is ("℃" or "°C" or "C") &&
               decimal.TryParse(reading.Value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                   CultureInfo.InvariantCulture, out celsius);
    }
}

public partial class TemperatureConfig : ObservableObject {
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsEmpty), nameof(IsReversed))]
    private decimal? _minimum;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsEmpty), nameof(IsReversed))]
    private decimal? _maximum;

    [JsonIgnore] public bool IsEmpty => Minimum == null && Maximum == null;
    [JsonIgnore] public bool IsReversed => Minimum > Maximum;

    internal bool Matches(decimal celsius) =>
        (Minimum == null || celsius >= Minimum) && (Maximum == null || celsius <= Maximum);

    internal bool Matches(ValueUnitPair? reading) =>
        Temperature.TryParseCelsius(reading, out var celsius) && Matches(celsius);
}
