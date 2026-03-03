using Microsoft.AspNetCore.Mvc;
using System;
using System.Text.Json;

namespace CSharpLambdaServer;

[ApiController]
[Route("[controller]")]
public class LambdaController : ControllerBase
{
    private readonly LambdaRegistry _lambdaRegistry;

    public LambdaController(LambdaRegistry lambdaRegistry)
    {
        _lambdaRegistry = lambdaRegistry;
    }

    [HttpPost]
    public IActionResult InvokeLambda([FromBody] LambdaInvocationRequest request)
    {
        Console.WriteLine($"📨 Received Lambda invocation: {request.FunctionName}");
        Console.WriteLine($"📦 Payload: {JsonSerializer.Serialize(request.Payload)}");

        try
        {
            var result = _lambdaRegistry.InvokeLambda(request.FunctionName, request.Payload);
            
            Console.WriteLine($"✅ Lambda executed successfully");
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error executing Lambda: {ex.Message}");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}

public class LambdaInvocationRequest
{
    public string FunctionName { get; set; } = string.Empty;
    public JsonElement Payload { get; set; }
}
