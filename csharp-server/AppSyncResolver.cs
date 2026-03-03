using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HotChocolate.Resolvers;

namespace CSharpServer;

public class AppSyncResolverConfig
{
    public List<ResolverMapping> Resolvers { get; set; } = new();
}

public class ResolverMapping
{
    public string TypeName { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public string Runtime { get; set; } = string.Empty;
    public string DataSource { get; set; } = string.Empty;
    public string? LambdaName { get; set; }
    public string? Handler { get; set; }
    public RequestMapping? RequestMapping { get; set; }
    public ResponseMapping? ResponseMapping { get; set; }
}

public class RequestMapping
{
    public string Version { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public Dictionary<string, string>? PayloadMapping { get; set; }
}

public class ResponseMapping
{
    public string? ExtractPath { get; set; }
}

public class AppSyncResolverBuilder
{
    private readonly LambdaRegistry _lambdaRegistry;
    private readonly AppSyncResolverConfig _config;

    public AppSyncResolverBuilder(LambdaRegistry lambdaRegistry)
    {
        _lambdaRegistry = lambdaRegistry;
        
        var configPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "appsync-resolvers.json");
        
        if (!File.Exists(configPath))
        {
            Console.WriteLine($"⚠️  AppSync config not found: {configPath}");
            _config = new AppSyncResolverConfig();
            return;
        }

        try
        {
            var json = File.ReadAllText(configPath);
            _config = JsonSerializer.Deserialize<AppSyncResolverConfig>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new AppSyncResolverConfig();
            
            // Filter resolvers for dotnet runtime
            _config.Resolvers = _config.Resolvers
                .Where(r => r.Runtime == "dotnet")
                .ToList();
            
            Console.WriteLine($"📋 AppSync Resolver: Loaded {_config.Resolvers.Count} .NET resolver mappings");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error loading AppSync config: {ex.Message}");
            _config = new AppSyncResolverConfig();
        }
    }

    public object? ResolveField(IResolverContext context)
    {
        var typeName = context.Selection.Field.DeclaringType.Name;
        var fieldName = context.Selection.Field.Name;

        var mapping = _config.Resolvers.FirstOrDefault(r => 
            r.TypeName == typeName && r.FieldName == fieldName);

        if (mapping == null)
        {
            Console.WriteLine($"⚠️  No resolver mapping found for {typeName}.{fieldName}");
            return null;
        }

        Console.WriteLine($"🔀 AppSync Resolver: {typeName}.{fieldName} → {mapping.DataSource}");

        try
        {
            if (mapping.DataSource == "LambdaDataSource")
            {
                return InvokeLambda(mapping, context);
            }
            else if (mapping.DataSource == "LocalDataSource")
            {
                return InvokeLocalHandler(mapping, context);
            }
            else
            {
                Console.WriteLine($"❌ Unknown data source: {mapping.DataSource}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error in resolver {typeName}.{fieldName}: {ex.Message}");
            throw;
        }
    }

    private object? InvokeLambda(ResolverMapping mapping, IResolverContext context)
    {
        if (string.IsNullOrEmpty(mapping.LambdaName))
        {
            throw new InvalidOperationException("LambdaName is required for LambdaDataSource");
        }

        Console.WriteLine($"🚀 Invoking Lambda: {mapping.LambdaName}");

        try
        {
            // Build request from payload mapping
            object request;
            var requestType = _lambdaRegistry.GetRequestType(mapping.LambdaName);
            
            Console.WriteLine($"📦 Request type: {requestType?.Name ?? "null"}");
            
            if (mapping.RequestMapping?.PayloadMapping != null && requestType != null)
            {
                // Create typed request with payload mapping
                request = Activator.CreateInstance(requestType)!;
                
                foreach (var (key, value) in mapping.RequestMapping.PayloadMapping)
                {
                    // Parse $context.arguments.xxx
                    if (value.StartsWith("$context.arguments."))
                    {
                        var argName = value.Replace("$context.arguments.", "");
                        var argValue = context.ArgumentValue<object>(argName);
                        requestType.GetProperty(key)?.SetValue(request, argValue);
                        Console.WriteLine($"  Mapped {key} = {argValue}");
                    }
                }
            }
            else if (requestType != null)
            {
                // Create empty typed request
                request = Activator.CreateInstance(requestType)!;
                Console.WriteLine($"  Created empty request of type {requestType.Name}");
            }
            else
            {
                // Fallback to anonymous object
                request = new { };
                Console.WriteLine($"  Using anonymous object request");
            }

            // Invoke Lambda
            var response = _lambdaRegistry.InvokeFunction(mapping.LambdaName, request);

            if (response == null)
            {
                Console.WriteLine("❌ Lambda returned null");
                return null;
            }

            Console.WriteLine($"📥 Lambda response type: {response.GetType().Name}");

            // Apply response mapping
            if (mapping.ResponseMapping?.ExtractPath != null)
            {
                var json = JsonSerializer.Serialize(response);
                Console.WriteLine($"📄 Response JSON: {json}");
                
                var doc = JsonDocument.Parse(json);
                
                if (doc.RootElement.TryGetProperty(mapping.ResponseMapping.ExtractPath, out var extracted))
                {
                    Console.WriteLine($"✂️  Extracted path '{mapping.ResponseMapping.ExtractPath}'");
                    // Convert to appropriate type based on field return type
                    var returnType = context.Selection.Field.Type;
                    var result = ConvertJsonElement(extracted, returnType.ToString());
                    Console.WriteLine($"✅ Converted to type: {result?.GetType().Name ?? "null"}");
                    return result;
                }
                else
                {
                    Console.WriteLine($"⚠️  Could not find property '{mapping.ResponseMapping.ExtractPath}' in response");
                }
            }

            return response;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Exception in InvokeLambda: {ex.Message}");
            Console.WriteLine($"   Stack trace: {ex.StackTrace}");
            throw;
        }
    }

    private object? InvokeLocalHandler(ResolverMapping mapping, IResolverContext context)
    {
        if (string.IsNullOrEmpty(mapping.Handler))
        {
            throw new InvalidOperationException("Handler is required for LocalDataSource");
        }

        Console.WriteLine($"📍 Invoking local handler: {mapping.Handler}");

        // Handle specific local methods
        if (mapping.Handler == "GetRegisteredLambdas")
        {
            var functions = _lambdaRegistry.GetRegisteredFunctions()
                .Where(name => _lambdaRegistry.GetFunctionType(name) == "dotnet")
                .ToList();
            Console.WriteLine($"✅ Found {functions.Count} .NET Lambda functions");
            return functions;
        }

        throw new InvalidOperationException($"Unknown local handler: {mapping.Handler}");
    }

    private object? ConvertJsonElement(JsonElement element, string? targetType)
    {
        if (string.IsNullOrEmpty(targetType))
        {
            Console.WriteLine("⚠️  Target type is null or empty");
            return element.ToString();
        }

        Console.WriteLine($"🔄 Converting to target type: {targetType}");

        // Handle list types
        if (targetType.Contains("ListType") || targetType.Contains("List"))
        {
            var list = new List<Book>();
            
            if (element.ValueKind != JsonValueKind.Array)
            {
                Console.WriteLine($"⚠️  Expected array but got {element.ValueKind}");
                return list;
            }

            foreach (var item in element.EnumerateArray())
            {
                try
                {
                    list.Add(new Book
                    {
                        Id = item.GetProperty("Id").GetInt32(),
                        Title = item.GetProperty("Title").GetString() ?? "",
                        Price = (float)item.GetProperty("Price").GetDecimal()
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️  Error converting book item: {ex.Message}");
                }
            }
            
            Console.WriteLine($"✅ Converted {list.Count} books");
            return list;
        }

        // Handle single Book type
        if (targetType.Contains("Book"))
        {
            if (element.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            try
            {
                return new Book
                {
                    Id = element.GetProperty("Id").GetInt32(),
                    Title = element.GetProperty("Title").GetString() ?? "",
                    Price = (float)element.GetProperty("Price").GetDecimal()
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️  Error converting book: {ex.Message}");
                return null;
            }
        }

        // Handle string type
        if (targetType.Contains("String"))
        {
            return element.GetString();
        }

        return element.ToString();
    }
}
