using Microsoft.AspNetCore.Mvc;

namespace hypermedia_lab.Controllers;

[ApiController]
[Route("books")]
public class BooksController : ControllerBase
{
    private static readonly List<Book> Books = new()
    {
        new Book { Id = 1, Title = "Der Grüffelo", AuthorId = 1, Price = 12.99m },
        new Book { Id = 2, Title = "Die kleine Raupe Nimmersatt", AuthorId = 2, Price = 9.99m },
        new Book { Id = 3, Title = "Petermännchen", AuthorId = 1, Price = 14.99m },
        new Book { Id = 4, Title = "Max und Moritz", AuthorId = 3, Price = 7.99m },
        new Book { Id = 5, Title = "Der Struwwelpeter", AuthorId = 3, Price = 8.99m }
    };

    private static readonly List<Author> Authors = new()
    {
        new Author { Id = 1, Name = "Julia Donaldson", BirthDate = "1948-09-16" },
        new Author { Id = 2, Name = "Eric Carle", BirthDate = "1929-06-25" },
        new Author { Id = 3, Name = "Wilhelm Busch", BirthDate = "1832-01-15" }
    };

    private const string BaseUrl = "http://localhost:3005";

    [HttpGet]
    public IActionResult GetBooks([FromQuery] int page = 1, [FromQuery] int limit = 10, [FromQuery] string? embed = null)
    {
        var totalItems = Books.Count;
        var totalPages = (int)Math.Ceiling((double)totalItems / limit);
        var offset = (page - 1) * limit;
        
        var pagedBooks = Books.Skip(offset).Take(limit).ToList();
        var data = pagedBooks.Select(AddBookLinks).ToList();
        
        if (embed == "author")
        {
            data = data.Select(book =>
            {
                var author = Authors.FirstOrDefault(a => a.Id == book.AuthorId);
                if (author != null)
                {
                    var result = AddBookLinks(book);
                    result.Embedded = new { author = AddAuthorLinks(author) };
                    return result;
                }
                return AddBookLinks(book);
            }).ToList();
        }
        
        var links = new Dictionary<string, object>
        {
            ["self"] = new { href = $"{BaseUrl}/books?page={page}&limit={limit}" },
            ["first"] = new { href = $"{BaseUrl}/books?page=1&limit={limit}" },
            ["last"] = new { href = $"{BaseUrl}/books?page={totalPages}&limit={limit}" }
        };
        
        if (page > 1)
            links["previous"] = new { href = $"{BaseUrl}/books?page={page - 1}&limit={limit}" };
        
        if (page < totalPages)
            links["next"] = new { href = $"{BaseUrl}/books?page={page + 1}&limit={limit}" };
        
        return Ok(new
        {
            data,
            meta = new { page, limit, totalItems, totalPages },
            _links = links
        });
    }

    [HttpGet("{id}")]
    public IActionResult GetBook(int id, [FromQuery] string? embed = null)
    {
        var book = Books.FirstOrDefault(b => b.Id == id);
        if (book == null)
            return NotFound(new { error = "Not Found", message = "Book not found" });
        
        var response = AddBookLinks(book);
        
        if (embed == "author")
        {
            var author = Authors.FirstOrDefault(a => a.Id == book.AuthorId);
            if (author != null)
            {
                response.Embedded = new { author = AddAuthorLinks(author) };
            }
        }
        
        return Ok(response);
    }

    [HttpPost]
    public IActionResult CreateBook([FromBody] CreateBookRequest request)
    {
        var newBook = new Book
        {
            Id = Books.Max(b => b.Id) + 1,
            Title = request.Title ?? "Unknown",
            AuthorId = request.AuthorId ?? 1,
            Price = request.Price ?? 0.00m
        };
        
        Books.Add(newBook);
        
        Response.StatusCode = 201;
        Response.Headers.Location = $"{BaseUrl}/books/{newBook.Id}";
        
        return Ok(AddBookLinks(newBook));
    }

    [HttpPut("{id}")]
    public IActionResult UpdateBook(int id, [FromBody] UpdateBookRequest request)
    {
        var index = Books.FindIndex(b => b.Id == id);
        if (index == -1)
            return NotFound(new { error = "Not Found" });
        
        var book = Books[index];
        if (request.Title != null) book.Title = request.Title;
        if (request.AuthorId != null) book.AuthorId = request.AuthorId;
        if (request.Price != null) book.Price = request.Price.Value;
        
        Books[index] = book;
        
        return Ok(AddBookLinks(book));
    }

    [HttpDelete("{id}")]
    public IActionResult DeleteBook(int id)
    {
        var index = Books.FindIndex(b => b.Id == id);
        if (index == -1)
            return NotFound(new { error = "Not Found" });
        
        Books.RemoveAt(index);
        
        return NoContent();
    }

    private BookResponse AddBookLinks(Book book)
    {
        var links = new Dictionary<string, object>
        {
            ["self"] = new { href = $"{BaseUrl}/books/{book.Id}" },
            ["collection"] = new { href = $"{BaseUrl}/books" },
            ["update"] = new { href = $"{BaseUrl}/books/{book.Id}", method = "PUT" },
            ["delete"] = new { href = $"{BaseUrl}/books/{book.Id}", method = "DELETE" }
        };
        
        if (book.AuthorId.HasValue)
            links["author"] = new { href = $"{BaseUrl}/authors/{book.AuthorId.Value}" };
        
        return new BookResponse
        {
            Id = book.Id,
            Title = book.Title,
            AuthorId = book.AuthorId,
            Price = book.Price,
            _links = links
        };
    }

    private AuthorResponse AddAuthorLinks(Author author)
    {
        return new AuthorResponse
        {
            Id = author.Id,
            Name = author.Name,
            BirthDate = author.BirthDate,
            _links = new Dictionary<string, object>
            {
                ["self"] = new { href = $"{BaseUrl}/authors/{author.Id}" },
                ["collection"] = new { href = $"{BaseUrl}/authors" }
            }
        };
    }
}

public class Book
{
    public int Id { get; set; }
    public string? Title { get; set; }
    public int? AuthorId { get; set; }
    public decimal? Price { get; set; }
}

public class BookResponse
{
    public int Id { get; set; }
    public string? Title { get; set; }
    public int? AuthorId { get; set; }
    public decimal? Price { get; set; }
    public Dictionary<string, object> _links { get; set; } = new();
    public object? Embedded { get; set; }
}

public class Author
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? BirthDate { get; set; }
}

public class AuthorResponse
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? BirthDate { get; set; }
    public Dictionary<string, object> _links { get; set; } = new();
}

public class CreateBookRequest
{
    public string? Title { get; set; }
    public int? AuthorId { get; set; }
    public decimal? Price { get; set; }
}

public class UpdateBookRequest
{
    public string? Title { get; set; }
    public int? AuthorId { get; set; }
    public decimal? Price { get; set; }
}
