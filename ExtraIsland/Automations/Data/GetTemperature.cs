using SuperAutoIsland.Interface.Services.Automations;

namespace ExtraIsland.Automations.Data;

public class GetTemperatureBlock : DataBlockBase {
    internal static Func<decimal?> Reader { get; set; } = static () => null;

    public override string Id { get => "extraIsland.data.getTemperature"; }
    public override string Name { get => "获取当前气温"; }
    public override (string,string) Icon { get => ("获取当前气温","\uF1B4"); }
    public override string Tooltip { get => "读取 ClassIsland 当前实况气温（°C），无有效数据时返回 NaN。"; }
    public override string DataOutput { get => "Number"; }
    public override Type SettingsType { get => typeof(GetTemperatureBlock); }

    public override Task<object> Handler(object? data) =>
        Task.FromResult<object>(Reader() is { } celsius ? (double)celsius : double.NaN);
}
