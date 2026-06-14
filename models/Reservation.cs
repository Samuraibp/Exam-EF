using System;
using System.Collections.Generic;

namespace BookStore;

public partial class Reservation
{
    public int ReservationId { get; set; }

    public int CustomerId { get; set; }

    public int BookId { get; set; }

    public int Quantity { get; set; }

    public DateTime ReservationDate { get; set; }

    public DateTime ExpirationDate { get; set; }

    public string Status { get; set; } = null!;

    public virtual Book Book { get; set; } = null!;

    public virtual Customer Customer { get; set; } = null!;
}
