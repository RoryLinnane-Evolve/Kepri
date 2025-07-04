using System;

namespace Kepri.Infrastructure.GeoApify;

public interface IGeoApifyService
{
    public Task<string> GetLocationDescription(double? latitude, double? longitude);
}
