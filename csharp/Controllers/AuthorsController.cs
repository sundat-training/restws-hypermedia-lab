using Microsoft.AspNetCore.Mvc;

namespace hypermedia_lab.Controllers;

[ApiController]
[Route("authors")]
public class AuthorsController : ControllerBase
{
    private static readonly List<Author> Authors = new()
    {
        new Author { Id = 1, Name = "Julia Donaldson", BirthDate = "1948-09-16" },
        new Author { Id = 2, Name = "Eric Carle", BirthDate = "1929-06-25" },
        new Author { Id = 3, Name = "Wilhelm Busch", BirthDate = "1832-01-15" }
    };

    private static readonly List<Book> Books = new()
    {
        new Book { Id = 1, Title = "Der Grüffelo", AuthorId = 1, Price = 12.99m },
        new Book { Id = 2, Title = "Die kleine Raupe Nimmersatt", AuthorId = 2, Price = 9.99m },
        new Book { Id = 3, Title = "Petermännchen", AuthorId = 1, Price = 14.99m },
        new Book { Id = 4, Title = "Max und Moritz", AuthorId = 3, Price = 7.99m },
        new Book { Id = 5, Title = "Der Struwwelpeter", AuthorId = 3, Price = 8.99m }
    };

    private const string BaseUrl = "http://localhost:3005";

    [HttpGet]
    public IActionResult GetAuthors()
    {
        var data = Authors.Select(AddAuthorLinks).ToList();
        return Ok(new
        {
            data,
            _links = new Dictionary<string, object>
            {
                ["self"] = new { href = $"{BaseUrl}/authors" }
            }
        });
    }

    [HttpGet("{id}")]
    public IActionResult GetAuthor(int id)
    {
        var author = Authors.FirstOrDefault(a => a.Id == id);
        if (author == null)
            return NotFound(new { error = "Not Found" });
        
        var response = AddAuthorLinks(author);
        response.Embedded = new
        {
            books = Books.Where(b => b.AuthorId == id).Select(b => new
            {
                id = b.Id,
                title = b.Title,
                price = b.Price,
                _links = new Dictionary<string, object>
                {
                    ["self"] = new { href = $"{BaseUrl}/books/{b.Id}" },
                    ["collection"] = new { href = $"{BaseUrl}/books" }
                }
            }).ToList()
        };
        
        return Ok(response);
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

public class Author
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? BirthDate { get; set; }
}

public class Book
{
    public int Id { get; set; }
    public string? Title { get; set; }
    public int? AuthorId { get; set; }
    public decimal? Price { get; set; }
}

public class AuthorResponse
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? BirthDate { get; set; }
    public Dictionary<string, object> _links { get; set; } = new();
    public object? Embedded { get; set; }
}
