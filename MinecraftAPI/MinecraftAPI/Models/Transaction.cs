using System;
using System.Collections.Generic;

namespace MinecraftAPI.Models;

public partial class Transaction
{
    public int TId { get; set; }

    public int IId { get; set; }

    public int PId { get; set; }

    public DateTime Time { get; set; }

    public int Value { get; set; }

    public virtual Item IIdNavigation { get; set; } = null!;

    public virtual Play PIdNavigation { get; set; } = null!;
}
