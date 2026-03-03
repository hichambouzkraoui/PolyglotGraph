using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Amazon.Lambda.Core;

namespace CSharpLambdaServer;

public class LambdaConfig
{
    public List<LambdaDefinition> Lambdas { get; set; } = new();
}

public class LambdaDefinition
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Assembly { get; set; } = string.Empty;
    public string BuildConfiguration { get; set; } = "Debug";
    public string TargetFramework { get; set; } = "net8.0";
}

public class LambdaRegistry
{
    private readonly Dictionary<string, LambdaInfo> _lambdas = new();
    private readonly LambdaConfig _config;

    public LambdaRegistry()
    {
        _config = LoadConfiguration();
        LoadLambdas();
    }

    private LambdaConfig LoadConfiguration()
    {
        var configPath = Path.Combine(Directory.GetCurrentDirectory(), "../lambdas.config.json");
        
        if (!File.Exists(configPath))
        {
            Console.WriteLine($"⚠️  Configuration file not found: {configPath}");
            return new LambdaConfig();
        }

        var json = File.ReadAllText(configPath);
        var config = JsonSerializer.Deserialize<LambdaConfig>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Console.WriteLine($"📋 Loaded Lambda configuration from: {configPath}");
        return config ?? new LambdaConfig();
    }

    private void LoadLambdas()
    {
        Console.WriteLine("🔍 Discovering C# Lambda functions...");

        var dotnetLambdas = _config.Lambdas.Where(l => l.Type == "dotnet");

        foreach (var lambdaDef in dotnetLambdas)
        {
            Console.WriteLine($"📦 Loading Lambda: {lambdaDef.Name}");

            try
            {
                // Resolve the Lambda path relative to project root
                var projectRoot = Path.Combine(Directory.GetCurrentDirectory(), "..");
                var lambdaPath = Path.Combine(projectRoot, lambdaDef.Path);
                var binPath = Path.Combine(lambdaPath, "bin", lambdaDef.BuildConfiguration, lambdaDef.TargetFramework);
                var dllPath = Path.Combine(binPath, lambdaDef.Assembly);

                if (!File.Exists(dllPath))
                {
                    Console.WriteLine($"⚠️  DLL not found: {dllPath}");
                    continue;
                }

                Console.WriteLine($"📚 Loading assembly: {dllPath}");

                // Load the assembly
                var assembly = Assembly.LoadFrom(dllPath);
                
                // Find the Function class
                var functionType = assembly.GetTypes()
                    .FirstOrDefault(t => t.Name == "Function");

                if (functionType == null)
                {
                    Console.WriteLine($"⚠️  No Function class found in assembly");
                    continue;
                }

                // Create instance
                var instance = Activator.CreateInstance(functionType);

                _lambdas[lambdaDef.Name] = new LambdaInfo
                {
                    Name = lambdaDef.Name,
                    Instance = instance!,
                    Type = functionType,
                    Path = lambdaPath
                };

                Console.WriteLine($"✅ Registered Lambda: {lambdaDef.Name}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error loading Lambda {lambdaDef.Name}: {ex.Message}");
            }
        }

        Console.WriteLine($"📦 Total C# Lambdas registered: {_lambdas.Count}");
    }

    public object? InvokeLambda(string functionName, JsonElement payload)
    {
        if (!_lambdas.TryGetValue(functionName, out var lambdaInfo))
        {
            throw new InvalidOperationException($"Lambda function '{functionName}' not found");
        }

        Console.WriteLine($"🚀 Invoking Lambda: {functionName}");

        // Extract field name from payload
        var field = payload.GetProperty("field").GetString();
        Console.WriteLine($"📍 Field: {field}");

        // Find the appropriate handler method
        var handlerMethod = FindHandlerMethod(lambdaInfo.Type, field);
        
        if (handlerMethod == null)
        {
            throw new InvalidOperationException($"No handler found for field '{field}' in {functionName}");
        }

        // Get request type and create instance
        var requestType = handlerMethod.GetParameters()[0].ParameterType;
        var request = CreateRequest(requestType, payload);

        // Create mock Lambda context
        var context = new MockLambdaContext { FunctionName = functionName };

        // Invoke handler
        var result = handlerMethod.Invoke(lambdaInfo.Instance, new[] { request, context });

        Console.WriteLine($"✅ Lambda {functionName} completed");
        
        return result;
    }

    private MethodInfo? FindHandlerMethod(Type functionType, string? field)
    {
        // Try to find method by field name convention
        var methodName = field switch
        {
            "books" => "GetBooksHandler",
            "book" => "GetBookHandler",
            _ => null
        };

        if (methodName != null)
        {
            return functionType.GetMethod(methodName);
        }

        // Fallback: find any method with Handler suffix
        return functionType.GetMethods()
            .FirstOrDefault(m => m.Name.EndsWith("Handler"));
    }

    private object CreateRequest(Type requestType, JsonElement payload)
    {
        var request = Activator.CreateInstance(requestType)!;

        // Try to get arguments from payload
        if (payload.TryGetProperty("arguments", out var arguments))
        {
            // Map arguments to request properties
            foreach (var prop in requestType.GetProperties())
            {
                var argName = char.ToLower(prop.Name[0]) + prop.Name.Substring(1);
                
                if (arguments.TryGetProperty(argName, out var value))
                {
                    var convertedValue = JsonSerializer.Deserialize(value.GetRawText(), prop.PropertyType);
                    prop.SetValue(request, convertedValue);
                }
            }
        }

        return request;
    }
}

public class LambdaInfo
{
    public string Name { get; set; } = string.Empty;
    public object Instance { get; set; } = null!;
    public Type Type { get; set; } = null!;
    public string Path { get; set; } = string.Empty;
}

public class MockLambdaContext : ILambdaContext
{
    public string AwsRequestId => Guid.NewGuid().ToString();
    public IClientContext ClientContext => null!;
    public string FunctionName { get; set; } = "UnknownFunction";
    public string FunctionVersion => "1.0";
    public ICognitoIdentity Identity => null!;
    public string InvokedFunctionArn => $"arn:aws:lambda:us-east-1:123456789012:function:{FunctionName}";
    public ILambdaLogger Logger => new ConsoleLogger();
    public string LogGroupName => $"/aws/lambda/{FunctionName}";
    public string LogStreamName => DateTime.UtcNow.ToString("yyyy/MM/dd/[$LATEST]");
    public int MemoryLimitInMB => 128;
    public TimeSpan RemainingTime => TimeSpan.FromMinutes(5);
}

public class ConsoleLogger : ILambdaLogger
{
    public void Log(string message) => Console.Write(message);
    public void LogLine(string message) => Console.WriteLine(message);
}
