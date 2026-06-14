using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace BookStore;

internal class Program
{
    private static IConfiguration _configuration = null!;
    private static string _connectionString = null!;
    private static User? _currentUser;

    static void Main(string[] args)
    {
        InitializeConfiguration();

        if (!Login())
            return;

        MainMenu();
    }


    private static void InitializeConfiguration()
    {
        _configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .Build();

        _connectionString =
            _configuration.GetConnectionString("DefaultConnection")!;
    }

    private static SqlConnection GetConnection()
        => new SqlConnection(_connectionString);


    private static bool Login()
    {
        Console.Clear();

        Console.Write("Login: ");
        string login = Console.ReadLine()!;

        Console.Write("Password: ");
        string password = Console.ReadLine()!;

        using var db = GetConnection();

        var user = db.QueryFirstOrDefault<User>(
            "SELECT * FROM Users WHERE Login = @login",
            new { login });

        if (user == null || user.PasswordHash != password)
        {
            Console.WriteLine("Invalid login");
            Console.ReadKey();
            return false;
        }

        _currentUser = user;

        Console.WriteLine($"Welcome {_currentUser.FullName}");
        Console.ReadKey();
        return true;
    }


    private static void MainMenu()
    {
        while (true)
        {
            Console.Clear();

            Console.WriteLine($"User: {_currentUser?.FullName}\n");

            Console.WriteLine("1. Show books");
            Console.WriteLine("2. Add book");
            Console.WriteLine("3. Delete book");
            Console.WriteLine("4. Edit book");
            Console.WriteLine("5. Search book");
            Console.WriteLine("6. Sell book");
            Console.WriteLine("7. Write off");
            Console.WriteLine("8. Reserve book");
            Console.WriteLine("9. New books");
            Console.WriteLine("10. Popular books");
            Console.WriteLine("11. Promotions");
            Console.WriteLine("12. Popular authors");
            Console.WriteLine("13. Popular genres");
            Console.WriteLine("14. Reservations list");
            Console.WriteLine("15. Set sequel");
            Console.WriteLine("0. Exit");

            switch (Console.ReadLine())
            {
                case "1": ShowBooks(); break;
                case "2": AddBook(); break;
                case "3": DeleteBook(); break;
                case "4": EditBook(); break;
                case "5": SearchBook(); break;
                case "6": SellBook(); break;
                case "7": WriteOffBook(); break;
                case "8": ReserveBook(); break;
                case "9": ShowNewBooks(); break;
                case "10": ShowPopularBooks(); break;
                case "11": AddBookToPromotion(); break;
                case "12": ShowPopularAuthors(); break;
                case "13": ShowPopularGenres(); break;
                case "14": ShowReservations(); break;
                case "15": SetBookSequel(); break;
                case "0": return;
            }
        }
    }


    static void ShowBooks()
    {
        using var db = GetConnection();

        var books = db.Query(@"
            SELECT 
                b.BookId,
                b.Title,
                a.FullName AS Author,
                g.GenreName AS Genre,
                p.PublisherName AS Publisher,
                b.SalePrice,
                b.QuantityInStock -
                    ISNULL((
                        SELECT SUM(r.Quantity)
                        FROM Reservations r
                        WHERE r.BookId = b.BookId AND r.Status='Active'
                    ),0) AS AvailableStock
            FROM Books b
            JOIN Authors a ON a.AuthorId=b.AuthorId
            JOIN Genres g ON g.GenreId=b.GenreId
            JOIN Publishers p ON p.PublisherId=b.PublisherId
            WHERE b.IsDeleted = 0
            ORDER BY b.DateAdded DESC");

        foreach (var b in books)
        {
            Console.WriteLine($"{b.BookId} | {b.Title} | {b.Author} | {b.Genre} | {b.SalePrice} | Available:{b.AvailableStock}");
        }

        Console.ReadKey();
    }


    static void AddBook()
    {
        using var db = GetConnection();
        db.Open();

        Book book = new();

        Console.Write("Title: ");
        book.Title = Console.ReadLine()!;

        book.AuthorId = GetOrCreateId(db, "Authors", "FullName");
        book.PublisherId = GetOrCreateId(db, "Publishers", "PublisherName");
        book.GenreId = GetOrCreateId(db, "Genres", "GenreName");

        Console.Write("Pages: ");
        book.PageCount = int.Parse(Console.ReadLine()!);

        Console.Write("Year: ");
        book.PublishYear = int.Parse(Console.ReadLine()!);

        Console.Write("Cost: ");
        book.CostPrice = decimal.Parse(Console.ReadLine()!);

        Console.Write("Price: ");
        book.SalePrice = decimal.Parse(Console.ReadLine()!);

        Console.Write("Quantity: ");
        book.QuantityInStock = int.Parse(Console.ReadLine()!);

        book.DateAdded = DateTime.Now;
        book.IsDeleted = false;


        db.Execute(@"
            INSERT INTO Books
            (Title, AuthorId, PublisherId, GenreId, PageCount, PublishYear,
             CostPrice, SalePrice, QuantityInStock, DateAdded, IsDeleted)
            VALUES
            (@Title,@AuthorId,@PublisherId,@GenreId,@PageCount,@PublishYear,
             @CostPrice,@SalePrice,@QuantityInStock,@DateAdded,@IsDeleted)", book);

        Console.WriteLine("Added");
        Console.ReadKey();
    }

    static int GetOrCreateId(SqlConnection db, string table, string column)
    {
        Console.Write($"{table}: ");
        string name = Console.ReadLine()!;

        string idColumn = table.Substring(0, table.Length - 1) + "Id";

        var id = db.QuerySingleOrDefault<int>(
            $"SELECT {idColumn} FROM {table} WHERE {column}=@name",
            new { name });

        if (id != 0) return id;

        return db.QuerySingle<int>(
            $"INSERT INTO {table} ({column}) OUTPUT INSERTED.{idColumn} VALUES (@name)",
            new { name });
    }


    static void DeleteBook()
    {
        using var db = GetConnection();

        Console.Write("ID: ");
        int id = int.Parse(Console.ReadLine()!);

        db.Execute(@"
            UPDATE Books
            SET IsDeleted = 1
            WHERE BookId = @id", new { id });

        Console.WriteLine("Deleted (soft)");
        Console.ReadKey();
    }


    static void EditBook()
    {
        using var db = GetConnection();

        Console.Write("BookId: ");
        int id = int.Parse(Console.ReadLine()!);

        var book = db.QueryFirstOrDefault<Book>(@"
        SELECT * FROM Books
        WHERE BookId=@id AND IsDeleted=0",
            new { id });

        if (book == null)
        {
            Console.WriteLine("Book not found");
            Console.ReadKey();
            return;
        }

        Console.WriteLine($"Editing: {book.Title}");

        Console.Write($"Title ({book.Title}): ");
        var title = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(title))
            book.Title = title;

        Console.Write($"Price ({book.SalePrice}): ");
        var price = Console.ReadLine();
        if (decimal.TryParse(price, out var p))
            book.SalePrice = p;

        Console.Write($"Quantity ({book.QuantityInStock}): ");
        var qty = Console.ReadLine();
        if (int.TryParse(qty, out var q))
            book.QuantityInStock = q;

        Console.Write("Change genre? (y/n): ");
        if (Console.ReadLine()!.ToLower() == "y")
            book.GenreId = GetOrCreateId(db, "Genres", "GenreName");

        Console.Write("Change author? (y/n): ");
        if (Console.ReadLine()!.ToLower() == "y")
            book.AuthorId = GetOrCreateId(db, "Authors", "FullName");

        db.Execute(@"
        UPDATE Books
        SET Title=@Title,
            SalePrice=@SalePrice,
            QuantityInStock=@QuantityInStock,
            GenreId=@GenreId,
            AuthorId=@AuthorId
        WHERE BookId=@BookId", book);

        Console.WriteLine("Updated");
        Console.ReadKey();
    }


    static void SearchBook()
    {
        using var db = GetConnection();

        Console.Write("Search (title/author/genre): ");
        string input = Console.ReadLine()!;

        var books = db.Query(@"
        SELECT 
            b.BookId,
            b.Title,
            a.FullName AS Author,
            g.GenreName AS Genre
        FROM Books b
        JOIN Authors a ON a.AuthorId = b.AuthorId
        JOIN Genres g ON g.GenreId = b.GenreId
        WHERE b.IsDeleted = 0
          AND (
                b.Title LIKE '%' + @input + '%'
                OR a.FullName LIKE '%' + @input + '%'
                OR g.GenreName LIKE '%' + @input + '%'
          )",
            new { input });

        foreach (var b in books)
        {
            Console.WriteLine($"{b.BookId} | {b.Title} | {b.Author} | {b.Genre}");
        }

        Console.ReadKey();
    }


    static void SellBook()
    {
        using var db = GetConnection();
        db.Open();

        Console.Write("BookId: ");
        int id = int.Parse(Console.ReadLine()!);

        Console.Write("Qty: ");
        int qty = int.Parse(Console.ReadLine()!);

        var book = db.QueryFirstOrDefault<Book>(
            "SELECT * FROM Books WHERE BookId=@id AND IsDeleted=0",
            new { id });

        int reserved = db.QuerySingle<int>(@"
            SELECT ISNULL(SUM(Quantity),0)
            FROM Reservations
            WHERE BookId=@id AND Status='Active'",
            new { id });

        if (book == null || (book.QuantityInStock - reserved) < qty)
        {
            Console.WriteLine("Not enough stock");
            return;
        }

        db.Execute(@"
            UPDATE Books
            SET QuantityInStock = QuantityInStock - @qty
            WHERE BookId=@id",
            new { qty, id });

        Console.WriteLine("Sold");
        Console.ReadKey();
    }


    static void ReserveBook()
    {
        using var db = GetConnection();

        Console.Write("CustomerId: ");
        int customerId = int.Parse(Console.ReadLine()!);

        Console.Write("BookId: ");
        int bookId = int.Parse(Console.ReadLine()!);

        Console.Write("Qty: ");
        int qty = int.Parse(Console.ReadLine()!);

        var book = db.QueryFirstOrDefault<Book>(
            "SELECT * FROM Books WHERE BookId=@bookId AND IsDeleted=0",
            new { bookId });

        if (book == null) return;

        int reserved = db.QuerySingle<int>(@"
            SELECT ISNULL(SUM(Quantity),0)
            FROM Reservations
            WHERE BookId=@bookId AND Status='Active'",
            new { bookId });

        if ((book.QuantityInStock - reserved) < qty)
        {
            Console.WriteLine("Not enough stock");
            return;
        }

        db.Execute(@"
            INSERT INTO Reservations
            (CustomerId, BookId, Quantity, ReservationDate, ExpirationDate, Status)
            VALUES
            (@CustomerId,@BookId,@Quantity,@ReservationDate,@ExpirationDate,'Active')",
            new
            {
                CustomerId = customerId,
                BookId = bookId,
                Quantity = qty,
                ReservationDate = DateTime.Now,
                ExpirationDate = DateTime.Now.AddDays(3)
            });

        Console.WriteLine("Reserved");
        Console.ReadKey();
    }


    static void WriteOffBook()
    {
        using var db = GetConnection();

        Console.Write("BookId: ");
        int bookId = int.Parse(Console.ReadLine()!);

        Console.Write("Qty: ");
        int qty = int.Parse(Console.ReadLine()!);

        Console.Write("Reason: ");
        string reason = Console.ReadLine()!;

        var book = db.QueryFirstOrDefault<Book>(
            "SELECT * FROM Books WHERE BookId=@bookId AND IsDeleted=0",
            new { bookId });

        if (book == null)
        {
            Console.WriteLine("Book not found");
            return;
        }

        db.Execute(@"
        INSERT INTO WriteOffs
        (BookId, Quantity, Reason, WriteOffDate, UserId)
        VALUES
        (@BookId, @Quantity, @Reason, GETDATE(), @UserId)",
            new
            {
                BookId = bookId,
                Quantity = qty,
                Reason = reason,
                UserId = _currentUser!.UserId
            });

        
        db.Execute(@"
        UPDATE Books
        SET QuantityInStock = QuantityInStock - @qty
        WHERE BookId = @bookId",
            new { qty, bookId });

        Console.WriteLine("Written off");
        Console.ReadKey();
    }
    static void ShowNewBooks()
    {
        using var db = GetConnection();

        var books = db.Query(@"
        SELECT TOP 10 * FROM Books
        WHERE IsDeleted = 0
        ORDER BY DateAdded DESC");

        foreach (var b in books)
            Console.WriteLine($"{b.BookId} | {b.Title}");

        Console.ReadKey();
    }
    static void ShowPopularBooks()
    {
        using var db = GetConnection();

        var books = db.Query(@"
        SELECT TOP 10 b.Title, SUM(si.Quantity) AS Sold
        FROM SaleItems si
        JOIN Books b ON b.BookId = si.BookId
        GROUP BY b.Title
        ORDER BY Sold DESC");

        foreach (var b in books)
            Console.WriteLine($"{b.Title} - {b.Sold}");

        Console.ReadKey();
    }
    static void AddBookToPromotion()
    {
        using var db = GetConnection();

        Console.Write("BookId: ");
        int bookId = int.Parse(Console.ReadLine()!);

        Console.Write("Promotion name: ");
        string name = Console.ReadLine()!;

        Console.Write("Discount %: ");
        decimal discount = decimal.Parse(Console.ReadLine()!);

        int promoId = db.QuerySingle<int>(@"
        INSERT INTO Promotions (PromotionName, DiscountPercent, StartDate, EndDate)
        OUTPUT INSERTED.PromotionId
        VALUES (@name, @discount, GETDATE(), DATEADD(day,7,GETDATE()))",
            new { name, discount });

        db.Execute(@"
        INSERT INTO PromotionBooks (PromotionId, BookId)
        VALUES (@promoId, @bookId)",
            new { promoId, bookId });

        Console.WriteLine("Promotion added");
        Console.ReadKey();
    }
    static void ShowPopularAuthors()
    {
        using var db = GetConnection();

        var result = db.Query(@"
        SELECT a.FullName, SUM(si.Quantity) AS Sold
        FROM SaleItems si
        JOIN Books b ON b.BookId = si.BookId
        JOIN Authors a ON a.AuthorId = b.AuthorId
        GROUP BY a.FullName
        ORDER BY Sold DESC");

        foreach (var r in result)
            Console.WriteLine($"{r.FullName} - {r.Sold}");

        Console.ReadKey();
    }
    static void ShowPopularGenres()
    {
        using var db = GetConnection();

        var result = db.Query(@"
        SELECT g.GenreName, SUM(si.Quantity) AS Sold
        FROM SaleItems si
        JOIN Books b ON b.BookId = si.BookId
        JOIN Genres g ON g.GenreId = b.GenreId
        GROUP BY g.GenreName
        ORDER BY Sold DESC");

        foreach (var r in result)
            Console.WriteLine($"{r.GenreName} - {r.Sold}");

        Console.ReadKey();
    }
    static void ShowReservations()
    {
        using var db = GetConnection();

        var list = db.Query(@"
        SELECT r.ReservationId, b.Title, r.Quantity, r.Status
        FROM Reservations r
        JOIN Books b ON b.BookId = r.BookId");

        foreach (var r in list)
            Console.WriteLine($"{r.ReservationId} | {r.Title} | {r.Quantity} | {r.Status}");

        Console.ReadKey();
    }
    static void SetBookSequel()
    {
        using var db = GetConnection();

        Console.Write("BookId: ");
        int bookId = int.Parse(Console.ReadLine()!);

        Console.Write("ParentBookId: ");
        int parentId = int.Parse(Console.ReadLine()!);

        db.Execute(@"
        UPDATE Books
        SET ParentBookId = @parentId
        WHERE BookId = @bookId",
            new { bookId, parentId });

        Console.WriteLine("Sequel set");
        Console.ReadKey();
    }
}