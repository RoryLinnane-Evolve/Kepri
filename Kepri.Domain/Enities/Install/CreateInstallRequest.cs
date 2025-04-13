namespace Kepri.Domain.Entities;

public class CreateInstallRequest
{
    public string InstallerId { get; set; } = default!;
    public string CustomerId { get; set; } = default!;
}
