using System;
using System.Collections.Generic;

namespace MinecraftAPI.Models;

public partial class RecipeDetail
{
    public int RdId { get; set; }

    public int RId { get; set; }

    public int RcId { get; set; }

    public int Quantity { get; set; }

    public virtual Resource RIdNavigation { get; set; } = null!;

    public virtual Recipe Rc { get; set; } = null!;
}
