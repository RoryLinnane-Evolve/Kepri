using System;
using System.Collections.Generic;

namespace Kepri.Domain.DBModels;


public partial class UserRole
{
    public Guid UserId { get; set; }

    public long RoleId { get; set; }

    public virtual Role Role { get; set; } = null!;
}
