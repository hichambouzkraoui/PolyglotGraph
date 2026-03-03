using System.Collections.Generic;
using HotChocolate.Resolvers;

namespace CSharpServer;

// GraphQL DTO - matches schema, no business logic
public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public float Price { get; set; }
}

public class Query
{
    private readonly AppSyncResolverBuilder _resolverBuilder;

    public Query(AppSyncResolverBuilder resolverBuilder)
    {
        _resolverBuilder = resolverBuilder;
    }

    // All methods delegate to AppSync-style resolver
    public List<Book> GetBooks(IResolverContext context)
    {
        return (List<Book>)_resolverBuilder.ResolveField(context)!;
    }

    public Book? GetBook(int id, IResolverContext context)
    {
        return (Book?)_resolverBuilder.ResolveField(context);
    }

    public string GetGreeting(string name, IResolverContext context)
    {
        return (string)_resolverBuilder.ResolveField(context)!;
    }

    public List<string> GetRegisteredLambdas(IResolverContext context)
    {
        return (List<string>)_resolverBuilder.ResolveField(context)!;
    }
}
