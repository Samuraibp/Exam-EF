using System;
using System.Collections.Generic;

namespace BookStore;

public partial class PromotionBook
{
    public int PromotionBookId { get; set; }

    public int PromotionId { get; set; }

    public int BookId { get; set; }

    public virtual Book Book { get; set; } = null!;

    public virtual Promotion Promotion { get; set; } = null!;
}
