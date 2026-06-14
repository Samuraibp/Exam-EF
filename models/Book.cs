using System;
using System.Collections.Generic;

namespace BookStore;

public partial class Book
{
    public int BookId { get; set; }

    public string Title { get; set; } = null!;

    public int AuthorId { get; set; }

    public int PublisherId { get; set; }

    public int GenreId { get; set; }

    public int PageCount { get; set; }

    public int PublishYear { get; set; }

    public decimal CostPrice { get; set; }

    public decimal SalePrice { get; set; }

    public int QuantityInStock { get; set; }

    public int? ParentBookId { get; set; }

    public DateTime DateAdded { get; set; }

    public virtual Author Author { get; set; } = null!;

    public virtual Genre Genre { get; set; } = null!;

    public bool IsDeleted { get; set; }

    public virtual ICollection<Book> InverseParentBook { get; set; } = new List<Book>();

    public virtual Book? ParentBook { get; set; }

    public virtual ICollection<PromotionBook> PromotionBooks { get; set; } = new List<PromotionBook>();

    public virtual Publisher Publisher { get; set; } = null!;

    public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    public virtual ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();

    public virtual ICollection<WriteOff> WriteOffs { get; set; } = new List<WriteOff>();
}
