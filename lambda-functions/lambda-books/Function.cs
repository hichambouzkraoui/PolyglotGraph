using System;
using System.Collections.Generic;
using System.Linq;
using Amazon.Lambda.Core;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace BooksLambda;

public class Function
{
    private static readonly List<Book> Books = new()
    {
        new Book { Id = 1, Title = "The Great Gatsby", Price = 12.99m },
        new Book { Id = 2, Title = "1984", Price = 15.99m },
        new Book { Id = 3, Title = "To Kill a Mockingbird", Price = 14.50m }
    };

    public GetBooksResponse GetBooksHandler(GetBooksRequest request, ILambdaContext context)
    {
        context.Logger.LogInformation("📚 Books Lambda: Getting all books");
        context.Logger.LogInformation($"✅ Books Lambda: Returning {Books.Count} books");
        
        return new GetBooksResponse
        {
            Books = Books
        };
    }

    public GetBookResponse GetBookHandler(GetBookRequest request, ILambdaContext context)
    {
        context.Logger.LogInformation($"📖 Books Lambda: Getting book with id {request.Id}");
        
        var book = Books.FirstOrDefault(b => b.Id == request.Id);
        
        if (book != null)
        {
            context.Logger.LogInformation($"✅ Books Lambda: Found book '{book.Title}'");
        }
        else
        {
            context.Logger.LogInformation($"❌ Books Lambda: Book not found");
        }
        
        return new GetBookResponse
        {
            Book = book
        };
    }
}

public class GetBooksRequest
{
    // Empty request for getting all books
}

public class GetBooksResponse
{
    public List<Book> Books { get; set; } = new();
}

public class GetBookRequest
{
    public int Id { get; set; }
}

public class GetBookResponse
{
    public Book? Book { get; set; }
}
