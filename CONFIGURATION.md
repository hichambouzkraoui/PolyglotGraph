# Lambda Configuration Guide

This document explains how to configure Lambda functions in the AppSync Lambda Router.

## Overview

The system uses JSON configuration files to define Lambda functions, their types, and locations. This makes it easy to add, remove, or modify Lambda functions without changing code.

## Configuration Files

### 1. AppSync Simulator Configuration

**Location:** `appsync-simulator/lambdas.config.json`

**Purpose:** Tells the AppSync Simulator where to find Lambda functions and how to execute them.

**Example:**
```json
{
  "lambdas": [
    {
      "name": "js-greeting",
      "type": "javascript",
      "path": "../lambdas/js-greeting",
      "handler": "index.js"
    },
    {
      "name": "dotnet-books",
      "type": "dotnet",
      "path": "../lambdas/dotnet-books",
      "assembly": "dotnet-books.dll"
    }
  ]
}
```

**Fields:**

| Field | Required | Description | Example |
|-------|----------|-------------|---------|
| `name` | Yes | Unique Lambda function name | `"js-greeting"` |
| `type` | Yes | Lambda runtime type | `"javascript"` or `"dotnet"` |
| `path` | Yes | Relative path to Lambda directory | `"../lambdas/js-greeting"` |
| `handler` | JavaScript only | Handler file name | `"index.js"` |
| `assembly` | .NET only | DLL file name | `"dotnet-books.dll"` |

### 2. C# Lambda Server Configuration

**Location:** `csharp-lambda-server/lambdas.config.json`

**Purpose:** Tells the C# Lambda Server where to find compiled .NET Lambda DLLs.

**Example:**
```json
{
  "lambdas": [
    {
      "name": "dotnet-books",
      "type": "dotnet",
      "path": "../lambdas/dotnet-books",
      "assembly": "dotnet-books.dll",
      "buildConfiguration": "Debug",
      "targetFramework": "net8.0"
    }
  ]
}
```

**Fields:**

| Field | Required | Description | Example |
|-------|----------|-------------|---------|
| `name` | Yes | Lambda function name (must match AppSync config) | `"dotnet-books"` |
| `type` | Yes | Must be `"dotnet"` | `"dotnet"` |
| `path` | Yes | Relative path to Lambda project directory | `"../lambdas/dotnet-books"` |
| `assembly` | Yes | DLL file name | `"dotnet-books.dll"` |
| `buildConfiguration` | Yes | Build configuration | `"Debug"` or `"Release"` |
| `targetFramework` | Yes | .NET target framework | `"net8.0"` |

**DLL Path Construction:**

The server constructs the full DLL path as:
```
{path}/bin/{buildConfiguration}/{targetFramework}/{assembly}
```

Example:
```
../lambdas/dotnet-books/bin/Debug/net8.0/dotnet-books.dll
```

## How It Works

### Startup Flow

1. **AppSync Simulator starts:**
   - Reads `appsync-simulator/lambdas.config.json`
   - Logs all configured Lambdas
   - Creates Lambda invoker function that routes based on type

2. **C# Lambda Server starts:**
   - Waits for first Lambda invocation
   - On first request, reads `csharp-lambda-server/lambdas.config.json`
   - Discovers and loads all configured .NET Lambda DLLs
   - Caches loaded assemblies for subsequent requests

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

2. Add to `appsync-simulator/lambdas.config.json`:
```json
{
  "name": "js-myfunction",
  "type": "javascript",
  "path": "../lambdas/js-myfunction",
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

4. Add to `appsync-simulator/lambdas.config.json`:
```json
{
  "name": "dotnet-myfunction",
  "type": "dotnet",
  "path": "../lambdas/dotnet-myfunction",
  "assembly": "dotnet-myfunction.dll"
}
```

5. Add to `csharp-lambda-server/lambdas.config.json`:
```json
{
  "name": "dotnet-myfunction",
  "type": "dotnet",
  "path": "../lambdas/dotnet-myfunction",
  "assembly": "dotnet-myfunction.dll",
  "buildConfiguration": "Debug",
  "targetFramework": "net8.0"
}
```

6. Update GraphQL schema, resolvers, and VTL templates

## Configuration Best Practices

1. **Consistent Naming:** Use the same `name` in both configuration files for .NET Lambdas
2. **Relative Paths:** Use relative paths from the config file location
3. **Build Configuration:** Match `buildConfiguration` with your actual build (Debug/Release)
4. **Version Control:** Commit configuration files to version control
5. **Documentation:** Document Lambda purpose and parameters in comments

## Troubleshooting

### Lambda Not Found

**Error:** `Lambda function 'xyz' not found in configuration`

**Solution:** Check that the Lambda name in your data source matches the `name` field in `lambdas.config.json`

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
