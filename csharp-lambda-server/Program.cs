using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using CSharpLambdaServer;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<LambdaRegistry>();
builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors();
app.MapControllers();

Console.WriteLine("🚀 C# Lambda Server starting...");
Console.WriteLine("📍 Listening for Lambda invocations from AppSync Simulator");

app.Run("http://localhost:5000");
