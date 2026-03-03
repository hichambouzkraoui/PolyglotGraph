using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Amazon.Lambda.Core;

namespace CSharpServer;

public class LambdaRegistry
{
    private readonly Dictionary<string, ILambdaFunction> _functions = new();

    public LambdaRegistry()
    {
        Console.WriteLine("🔍 Lambda Registry: Loading Lambda configuration...");
        LoadLambdasFromConfig();
    }

    private void LoadLambdasFromConfig()
    {
        var configPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "lambdas.json");
        
        if (!File.Exists(configPath))
        {
            Console.WriteLine($"⚠️  Lambda configuration not found: {configPath}");
            return;
        }

        try
        {
            var json = File.ReadAllText(configPath);
            var config = JsonSerializer.Deserialize<LambdaConfig>(json, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            });

            if (config?.Lambdas == null)
            {
                Console.WriteLine("⚠️  No lambdas found in configuration");
                return;
            }

            foreach (var lambdaConfig in config.Lambdas)
            {
                try
                {
                    ILambdaFunction? function = lambdaConfig.Type.ToLower() switch
                    {
                        "dotnet" => LoadDotNetLambda(lambdaConfig),
                        "javascript" => LoadJavaScriptLambda(lambdaConfig),
                        _ => throw new InvalidOperationException($"Unsupported lambda type: {lambdaConfig.Type}")
                    };

                    if (function != null)
                    {
                        _functions[lambdaConfig.Name] = function;
                        Console.WriteLine($"✅ Registered {lambdaConfig.Type} Lambda: {lambdaConfig.Name}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Error loading Lambda '{lambdaConfig.Name}': {ex.Message}");
                }
            }

            Console.WriteLine($"📦 Total Lambda functions registered: {_functions.Count}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error reading Lambda configuration: {ex.Message}");
        }
    }

    private ILambdaFunction? LoadDotNetLambda(LambdaConfigEntry config)
    {
        var resolvedPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", config.Path));
        
        if (!File.Exists(resolvedPath))
        {
            Console.WriteLine($"⚠️  DLL not found: {resolvedPath}");
            return null;
        }

        var assembly = Assembly.LoadFrom(resolvedPath);
        
        // Parse handler: "Namespace.ClassName::MethodName"
        var handlerParts = config.Handler.Split("::");
        if (handlerParts.Length != 2)
        {
            throw new InvalidOperationException($"Invalid handler format: {config.Handler}");
        }

        var typeName = handlerParts[0];
        var methodName = handlerParts[1];

        var functionType = assembly.GetType(typeName);
        if (functionType == null)
        {
            throw new InvalidOperationException($"Type not found: {typeName}");
        }

        var handlerMethod = functionType.GetMethod(methodName);
        if (handlerMethod == null)
        {
            throw new InvalidOperationException($"Method not found: {methodName}");
        }

        var functionInstance = Activator.CreateInstance(functionType);
        if (functionInstance == null)
        {
            throw new InvalidOperationException($"Could not create instance of {typeName}");
        }

        return new DotNetLambdaFunction
        {
            Name = config.Name,
            Instance = functionInstance,
            HandlerMethod = handlerMethod,
            RequestType = handlerMethod.GetParameters()[0].ParameterType,
            ResponseType = handlerMethod.ReturnType
        };
    }

    private ILambdaFunction? LoadJavaScriptLambda(LambdaConfigEntry config)
    {
        var resolvedPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", config.Path));
        
        if (!File.Exists(resolvedPath))
        {
            Console.WriteLine($"⚠️  JavaScript file not found: {resolvedPath}");
            return null;
        }

        return new JavaScriptLambdaFunction
        {
            Name = config.Name,
            ScriptPath = resolvedPath,
            Handler = config.Handler
        };
    }

    public object? InvokeFunction(string functionName, object request)
    {
        if (!_functions.TryGetValue(functionName, out var function))
        {
            throw new InvalidOperationException($"Lambda function '{functionName}' not found");
        }

        Console.WriteLine($"🚀 Invoking Lambda: {functionName} ({function.GetType().Name})");
        var result = function.Invoke(request);
        Console.WriteLine($"✅ Lambda {functionName} completed");
        
        return result;
    }

    public Type? GetRequestType(string functionName)
    {
        if (!_functions.TryGetValue(functionName, out var function))
        {
            throw new InvalidOperationException($"Lambda function '{functionName}' not found");
        }

        if (function is DotNetLambdaFunction dotnetFunc)
        {
            return dotnetFunc.RequestType;
        }

        return null; // JavaScript lambdas don't have strongly-typed requests
    }

    public IEnumerable<string> GetRegisteredFunctions() => _functions.Keys;

    public bool HasFunction(string functionName) => _functions.ContainsKey(functionName);

    public string GetFunctionType(string functionName)
    {
        if (!_functions.TryGetValue(functionName, out var function))
        {
            return "unknown";
        }

        return function switch
        {
            DotNetLambdaFunction => "dotnet",
            JavaScriptLambdaFunction => "javascript",
            _ => "unknown"
        };
    }
}

// Configuration classes
public class LambdaConfig
{
    public List<LambdaConfigEntry> Lambdas { get; set; } = new();
}

public class LambdaConfigEntry
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Handler { get; set; } = string.Empty;
}

// Lambda function interfaces and implementations
public interface ILambdaFunction
{
    string Name { get; }
    object? Invoke(object request);
}

public class DotNetLambdaFunction : ILambdaFunction
{
    public string Name { get; set; } = string.Empty;
    public object Instance { get; set; } = null!;
    public MethodInfo HandlerMethod { get; set; } = null!;
    public Type RequestType { get; set; } = null!;
    public Type ResponseType { get; set; } = null!;

    public object? Invoke(object request)
    {
        var context = new MockLambdaContext { FunctionName = Name };
        return HandlerMethod.Invoke(Instance, new[] { request, context });
    }
}

public class JavaScriptLambdaFunction : ILambdaFunction
{
    public string Name { get; set; } = string.Empty;
    public string ScriptPath { get; set; } = string.Empty;
    public string Handler { get; set; } = string.Empty;

    public object? Invoke(object request)
    {
        // For now, return a placeholder
        // In a real implementation, you would use a JavaScript engine like Jint or call Node.js
        Console.WriteLine($"⚠️  JavaScript Lambda execution not yet implemented for {Name}");
        return new { message = $"JavaScript Lambda '{Name}' called (not yet implemented)" };
    }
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
