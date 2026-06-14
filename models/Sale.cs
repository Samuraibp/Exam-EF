using System;
using System.Collections.Generic;

namespace BookStore;

public partial class Sale
{
    public int SaleId { get; set; }

    public int? CustomerId { get; set; }

    public int UserId { get; set; }

    public DateTime SaleDate { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();

    public virtual User User { get; set; } = null!;
}
