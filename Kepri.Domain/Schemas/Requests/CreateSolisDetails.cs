using System;

namespace Kepri.Domain.Schemas.Requests;

public class CreateSolisDetails
{
    public string SolisApiKey { get; set; } = null!;
    public string SolisApiSecret { get; set; } = null!;
    public bool IsNull()
    {
        return string.IsNullOrEmpty(SolisApiKey) || string.IsNullOrEmpty(SolisApiSecret);
    }
}
