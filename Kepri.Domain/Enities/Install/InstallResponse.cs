namespace Kepri.Domain.Entities;
public  class InstallResponse
{
    public string Id { get; set; } = default!;
    public string InstallerId { get; set; } = default!;
    public string CustomerId { get; set; } = default!;
    public DateTime? CreatedAt { get; set; }
    public bool Licensed { get; set; }
    public DateTime? ExpiryDate { get; set; }

}