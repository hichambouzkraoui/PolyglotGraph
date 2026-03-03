using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using CSharpServer;

var builder = WebApplication.CreateBuilder(args);

// Register Lambda Registry and AppSync Resolver Builder as singletons
builder.Services.AddSingleton<LambdaRegistry>();
builder.Services.AddSingleton<AppSyncResolverBuilder>();

builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors();
app.MapGraphQL();

Console.WriteLine("🚀 C# GraphQL Server starting with AppSync-style resolvers...");

app.Run("http://localhost:5000");
