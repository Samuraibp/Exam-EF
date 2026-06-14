using System;
using System.Collections.Generic;

namespace BookStore;

public partial class Promotion
{
    public int PromotionId { get; set; }

    public string PromotionName { get; set; } = null!;

    public decimal DiscountPercent { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public virtual ICollection<PromotionBook> PromotionBooks { get; set; } = new List<PromotionBook>();
}
