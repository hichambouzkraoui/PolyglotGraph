# Lambda Configuration Guide

This document explains how to configure Lambda functions in the AppSync Lambda Router using the shared configuration file.

## Overview

The system uses a single JSON configuration file (`lambdas.config.json`) at the project root to define all Lambda functions. Both the AppSync Simulator and C# Lambda Server read from this shared configuration, ensuring consistency across the entire system.

## Configuration File

### Location

**Path:** `lambdas.config.json` (project root)

Both servers resolve paths relative to the project root, making the configuration portable and consistent.

### Structure
### Structure

```json
{
  "lambdas": [
    {
      "name": "js-greeting",
      "type": "javascript",
      "path": "lambdas/js-greeting",
      "handler": "index.js"
    },
    {
      "name": "dotnet-books",
      "type": "dotnet",
      "path": "lambdas/dotnet-books",
      "assembly": "dotnet-books.dll",
      "buildConfiguration": "Debug",
      "targetFramework": "net8.0"
    }
  ]
}
```

### Fields

| Field | Required | Applies To | Description | Example |
|-------|----------|------------|-------------|---------|
| `name` | Yes | All | Unique Lambda function name | `"js-greeting"` |
| `type` | Yes | All | Lambda runtime type | `"javascript"` or `"dotnet"` |
| `path` | Yes | All | Relative path from project root to Lambda directory | `"lambdas/js-greeting"` |
| `handler` | JavaScript only | JavaScript | Handler file name | `"index.js"` |
| `assembly` | .NET only | .NET | DLL file name | `"dotnet-books.dll"` |
| `buildConfiguration` | .NET only | .NET | Build configuration | `"Debug"` or `"Release"` |
| `targetFramework` | .NET only | .NET | Target framework | `"net8.0"` |

### Path Resolution

**AppSync Simulator:**
- Reads: `<project-root>/lambdas.config.json`
- Resolves Lambda paths: `<project-root>/{path}/{handler}`
- Example: `<project-root>/lambdas/js-greeting/index.js`

**C# Lambda Server:**
- Reads: `<project-root>/lambdas.config.json`
- Resolves DLL paths: `<project-root>/{path}/bin/{buildConfiguration}/{targetFramework}/{assembly}`
- Example: `<project-root>/lambdas/dotnet-books/bin/Debug/net8.0/dotnet-books.dll`

## How It Works

### Startup Flow

1. **AppSync Simulator starts:**
   - Reads `<project-root>/lambdas.config.json`
   - Logs all configured Lambdas
   - Creates Lambda invoker function that routes based on type

2. **C# Lambda Server starts:**
   - Waits for first Lambda invocation
   - On first request, reads `<project-root>/lambdas.config.json`
   - Discovers and loads all configured .NET Lambda DLLs
   - Caches loaded assemblies for subsequent requests

### Configuration Benefits

- **Single Source of Truth**: One configuration file for all Lambda definitions
- **Consistency**: Both servers use the same configuration
- **Simplicity**: No need to maintain separate configs
- **Easy Updates**: Add/remove Lambdas in one place
- **Version Control**: Single file to track in git

### Request Flow

1. GraphQL request arrives at AppSync Simulator
2. Resolver triggers Lambda data source
3. Lambda invoker checks configuration for Lambda type:
   - **JavaScript:** Dynamically imports and executes handler from configured path
   - **.NET:** Forwards request to C# Lambda Server via HTTP
4. C# Lambda Server (if .NET):
   - Looks up Lambda in registry
   - Invokes appropriate handler method
   - Returns result
5. Response flows back through VTL templates to client

## Adding a New Lambda

### JavaScript Lambda

1. Create Lambda directory and handler:
```bash
mkdir -p lambdas/js-myfunction
cat > lambdas/js-myfunction/index.js << 'EOF'
exports.handler = async (event) => {
  const { field, arguments: args } = event;
  return `Hello from ${args.name}!`;
};
EOF
```

2. Add to `lambdas.config.json` (project root):
```json
{
  "name": "js-myfunction",
  "type": "javascript",
  "path": "lambdas/js-myfunction",
  "handler": "index.js"
}
```

3. Update GraphQL schema, resolvers, and VTL templates

### .NET Lambda

1. Create Lambda project:
```bash
cd lambdas
dotnet new classlib -n dotnet-myfunction
cd dotnet-myfunction
dotnet add package Amazon.Lambda.Core
```

2. Implement Function.cs:
```csharp
using Amazon.Lambda.Core;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace DotNetMyFunction;

public class Function
{
    public MyResponse MyHandler(MyRequest request, ILambdaContext context)
    {
        return new MyResponse { Message = $"Hello from {request.Name}!" };
    }
}

public class MyRequest { public string Name { get; set; } = ""; }
public class MyResponse { public string Message { get; set; } = ""; }
```

3. Build:
```bash
dotnet build
```

4. Add to `lambdas.config.json` (project root):
```json
{
  "name": "dotnet-myfunction",
  "type": "dotnet",
  "path": "lambdas/dotnet-myfunction",
  "assembly": "dotnet-myfunction.dll",
  "buildConfiguration": "Debug",
  "targetFramework": "net8.0"
}
```

5. Update GraphQL schema, resolvers, and VTL templates

## Configuration Best Practices

1. **Consistent Naming:** Use descriptive, unique names for each Lambda
2. **Relative Paths:** Always use paths relative to project root (no `..` needed)
3. **Build Configuration:** Match `buildConfiguration` with your actual build (Debug/Release)
4. **Version Control:** Commit `lambdas.config.json` to version control
5. **Documentation:** Document Lambda purpose and parameters in code comments
6. **Single Source:** Keep all Lambda definitions in the root config file

## Troubleshooting

### Lambda Not Found

**Error:** `Lambda function 'xyz' not found in configuration`

**Solution:** Check that the Lambda name in your data source matches the `name` field in `lambdas.config.json` (project root)

### DLL Not Found (C# Lambda)

**Error:** `DLL not found: /path/to/lambda.dll`

**Solution:** 
- Verify the Lambda has been built: `cd lambdas/your-lambda && dotnet build`
- Check `buildConfiguration` and `targetFramework` match your build
- Verify the `assembly` name matches the actual DLL file name

### Wrong Lambda Type

**Error:** `Unknown Lambda type: xyz`

**Solution:** Ensure `type` is either `"javascript"` or `"dotnet"` (lowercase)

### Configuration Not Loading

**Solution:**
- Check JSON syntax is valid
- Ensure configuration file is in the correct location
- Check file permissions
- Restart the server after configuration changes

## Environment-Specific Configuration

You can maintain different configurations for different environments:

```bash
# Development
cp lambdas.config.dev.json lambdas.config.json

# Production
cp lambdas.config.prod.json lambdas.config.json
```

Or use environment variables to switch configurations:

```javascript
const configFile = process.env.LAMBDA_CONFIG || 'lambdas.config.json';
const lambdaConfig = JSON.parse(readFileSync(configFile, 'utf-8'));
```
