using System;
using System.Collections.Generic;

namespace KepriAPI.Models.DB;

public partial class UserRole
{
    public Guid UserId { get; set; }

    public long? RoleId { get; set; }

    public virtual Role? Role { get; set; }
}
