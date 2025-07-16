using System;
using System.Collections.Generic;

namespace Kepri.Domain.DBModels.Quartz;

public partial class QrtzLock
{
    public string SchedName { get; set; } = null!;

    public string LockName { get; set; } = null!;
}
