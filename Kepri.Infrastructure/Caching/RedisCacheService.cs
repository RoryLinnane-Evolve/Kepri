using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using NuGet.Protocol;

namespace Kepri.Infrastructure.Caching;

public class RedisCacheService : IRedisCacheService
{
    private readonly IDistributedCache? _cache;
    public RedisCacheService(IDistributedCache cache)
    {
        _cache = cache;
    }
    public T? GetData<T>(string key)
    {
        var data = _cache?.GetString(key);
        if (data is null)
            return default(T);
        return JsonSerializer.Deserialize<T>(data)!;
    }

    public void SetData<T>(string key, T data)
    {
        try{
            var options = new DistributedCacheEntryOptions()
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
            };
            
            _cache?.SetString(key, data.ToJson(), options);
        }catch(Exception ex){
            Console.WriteLine($"Could not cache data of type {data!.GetType().ToString()} {ex.Message}");
        }
    }
}