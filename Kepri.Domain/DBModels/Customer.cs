using System;
using System.Collections.Generic;

namespace Kepri.Domain.DBModels;


public partial class Customer
{
    public Guid Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? Name { get; set; }
}
