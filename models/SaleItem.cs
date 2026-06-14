using System;
using System.Collections.Generic;

namespace BookStore;

public partial class SaleItem
{
    public int SaleItemId { get; set; }

    public int SaleId { get; set; }

    public int BookId { get; set; }

    public int Quantity { get; set; }

    public decimal PriceAtSale { get; set; }

    public virtual Book Book { get; set; } = null!;

    public virtual Sale Sale { get; set; } = null!;
}
