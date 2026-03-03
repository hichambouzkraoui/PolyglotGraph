using System;
using Amazon.Lambda.Core;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace GreetingLambda;

public class Function
{
    public GreetingResponse FunctionHandler(GreetingRequest request, ILambdaContext context)
    {
        context.Logger.LogInformation($"👋 Lambda: Greeting function called with name: {request.Name}");
        
        var greeting = $"Hello, {request.Name}! Welcome from AWS Lambda.";
        
        context.Logger.LogInformation($"✅ Lambda: Generated greeting: {greeting}");
        
        return new GreetingResponse
        {
            Message = greeting,
            Timestamp = DateTime.UtcNow
        };
    }
}

public class GreetingRequest
{
    public string Name { get; set; } = string.Empty;
}

public class GreetingResponse
{
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
