using System;
using System.Text.Json.Serialization;

namespace Kepri.Infrastructure.GeoApify;

public class GeoLocationResponse
{
    [JsonPropertyName("features")]
    public List<Feature> Features { get; set; } = default!;
}

public class Feature
{
    [JsonPropertyName("properties")]
    public Properties Properties { get; set; } = default!;
}

public class Properties
{
    [JsonPropertyName("city")]
    public string City { get; set; } = default!;

    [JsonPropertyName("formatted")]
    public string FormattedAddress { get; set; } = default!;
}
