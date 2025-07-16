namespace Kepri.API.Models.Tables.PVPlant;
public class PVPlantAnalyticsRequest
{
    public string Id { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string IpAddress { get; set; } = default!;
    public string PlantCodes { get; set; } = default!;
}