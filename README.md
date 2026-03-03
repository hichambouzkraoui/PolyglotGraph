# AppSync Lambda Router

A proof-of-concept demonstrating polyglot Lambda functions (JavaScript and C#) using AWS AppSync Simulator with custom routing.

## Architecture

```
┌─────────────────────────────────┐
│  AppSync Simulator (Port 20002) │
│  Main Entry Point               │
└────────┬────────────────────────┘
         │
    ┌────┴────┐
    │         │
    ▼         ▼
┌────────┐  ┌──────────────────┐
│   JS   │  │  C# Lambda       │
│Lambda  │  │  Server (5000)   │
│Direct  │  │  Executes C#     │
│Invoke  │  │  Lambda DLLs     │
└────────┘  └──────────────────┘
```

## Project Structure

```
/lambdas                           # Lambda functions
  /js-greeting                    # JavaScript Lambda
  /dotnet-books                   # C# Lambda
/appsync-simulator                 # AppSync Simulator setup
  /mapping-templates               # VTL mapping templates
    Query.books.request.vtl
    Query.books.response.vtl
    Query.book.request.vtl
    Query.book.response.vtl
    Query.greeting.request.vtl
    Query.greeting.response.vtl
  lambdas.config.json              # Lambda configuration
  server.js                        # Main server file
/csharp-lambda-server              # C# Lambda executor (ASP.NET Core)
  lambdas.config.json              # C# Lambda configuration
/schema                            # GraphQL schema
```

## Features

- **AWS AppSync Simulator**: Authentic AppSync experience with VTL templates
- **Configuration-Driven**: Lambda locations and types defined in `lambdas.config.json`
- **JavaScript Lambdas**: Executed directly by the simulator using dynamic imports
- **C# Lambdas**: Forwarded to ASP.NET Core server which loads and executes Lambda DLLs
- **Unified Schema**: Single GraphQL schema for all resolvers
- **Dynamic Discovery**: Lambdas are discovered from configuration on startup/first request
- **VTL Templates**: Request/response mapping templates just like real AppSync

## Quick Start

### 1. Build C# Lambdas
```bash
cd lambdas/dotnet-books
dotnet build
cd ../..
```

### 2. Install Dependencies
```bash
cd appsync-simulator
npm install
cd ..
```

### 3. Start Servers

Terminal 1 - C# Lambda Server:
```bash
cd csharp-lambda-server
dotnet run
```

Terminal 2 - AppSync Simulator:
```bash
cd appsync-simulator
npm start
```

### 4. Test

Use curl to test the endpoints:

```bash
# JavaScript Lambda (direct execution)
curl -X POST http://localhost:20002/graphql \
  -H "Content-Type: application/json" \
  -H "x-api-key: da2-fakeApiId123456" \
  -d '{"query": "{ greeting(name: \"Alice\") }"}'

# C# Lambda (via C# Lambda Server)
curl -X POST http://localhost:20002/graphql \
  -H "Content-Type: application/json" \
  -H "x-api-key: da2-fakeApiId123456" \
  -d '{"query": "{ books { id title price } }"}'

# C# Lambda with argument
curl -X POST http://localhost:20002/graphql \
  -H "Content-Type: application/json" \
  -H "x-api-key: da2-fakeApiId123456" \
  -d '{"query": "{ book(id: 2) { id title price } }"}'
```

## How It Works

1. All GraphQL requests go to the AppSync Simulator (port 20002)
2. AppSync Simulator processes VTL request templates
3. Lambda data sources check the configuration (`lambdas.config.json`) to determine Lambda type
4. Based on type:
   - **JavaScript**: Execute directly using dynamic import from configured path
   - **.NET**: Forward to C# Lambda Server (port 5000)
5. C# Lambda Server:
   - Loads its own `lambdas.config.json` on first request
   - Discovers and loads Lambda DLLs from configured paths
   - Routes requests to appropriate handler methods based on field name
6. VTL response templates process the Lambda results
7. Results flow back through the simulator to the client

## Lambda Configuration

Both the AppSync Simulator and C# Lambda Server use `lambdas.config.json` files to define Lambda functions.

For detailed configuration documentation, see [CONFIGURATION.md](CONFIGURATION.md).

### Quick Reference

**AppSync Simulator** (`appsync-simulator/lambdas.config.json`):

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
- `name`: Lambda function name (used in data sources)
- `type`: Either `javascript` or `dotnet`
- `path`: Relative path to Lambda directory
- `handler`: (JavaScript only) Handler file name
- `assembly`: (.NET only) DLL file name

**C# Lambda Server** (`csharp-lambda-server/lambdas.config.json`):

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

**Additional Fields:**
- `buildConfiguration`: Build configuration (Debug/Release)
- `targetFramework`: Target framework (e.g., net8.0)

The server uses these to construct the path: `{path}/bin/{buildConfiguration}/{targetFramework}/{assembly}`

## VTL Templates

The project uses Velocity Template Language (VTL) for request/response mapping, stored in `appsync-simulator/mapping-templates/`. This matches real AppSync behavior:

**Request Template** (`Query.books.request.vtl`):
```vtl
{
  "version": "2018-05-29",
  "operation": "Invoke",
  "payload": {
    "field": "books",
    "arguments": $utils.toJson($context.arguments)
  }
}
```

**Response Template** (`Query.books.response.vtl`):
```vtl
#if($context.result.books)
  $utils.toJson($context.result.books)
#elseif($context.result.Books)
  $utils.toJson($context.result.Books)
#else
  $utils.toJson($context.result)
#end
```

Each resolver has its own request and response VTL template file.

## Adding New Lambdas

### JavaScript Lambda

1. Create folder: `lambdas/js-yourname/`
2. Add `index.js` with handler:
```javascript
exports.handler = async (event) => {
  const { field, arguments: args } = event;
  // Your logic here
  return result;
};
```
3. Update `appsync-simulator/lambdas.config.json`:
```json
{
  "name": "js-yourname",
  "type": "javascript",
  "path": "../lambdas/js-yourname",
  "handler": "index.js"
}
```
4. Update schema in `schema/schema.graphql`
5. Add data source and resolver in `appsync-simulator/server.js`
6. Create VTL mapping templates in `appsync-simulator/mapping-templates/`
7. Update the `mappingTemplates` array in `server.js`

### C# Lambda

1. Create folder: `lambdas/dotnet-yourname/`
2. Create .NET project:
```bash
cd lambdas/dotnet-yourname
dotnet new classlib
dotnet add package Amazon.Lambda.Core
```
3. Add Function.cs with handler methods following the pattern:
```csharp
public class Function
{
    public YourResponse YourHandler(YourRequest request, ILambdaContext context)
    {
        // Your logic here
        return response;
    }
}
```
4. Build: `dotnet build`
5. Update `appsync-simulator/lambdas.config.json`:
```json
{
  "name": "dotnet-yourname",
  "type": "dotnet",
  "path": "../lambdas/dotnet-yourname",
  "assembly": "dotnet-yourname.dll"
}
```
6. Update `csharp-lambda-server/lambdas.config.json`:
```json
{
  "name": "dotnet-yourname",
  "type": "dotnet",
  "path": "../lambdas/dotnet-yourname",
  "assembly": "dotnet-yourname.dll",
  "buildConfiguration": "Debug",
  "targetFramework": "net8.0"
}
```
7. Update schema in `schema/schema.graphql`
8. Add data source and resolver in `appsync-simulator/server.js`
9. Create VTL mapping templates in `appsync-simulator/mapping-templates/`
10. Update the `mappingTemplates` array in `server.js`

## Technologies

- **amplify-appsync-simulator**: AWS AppSync local simulator
- **ASP.NET Core**: C# Lambda execution server
- **Node.js**: JavaScript Lambda runtime
- **.NET 8**: C# Lambda runtime
- **Axios**: HTTP client for routing to C# server
- **VTL**: Velocity Template Language for request/response mapping

## Notes

- The AppSync Simulator uses API_KEY authentication (set to `da2-fakeApiId123456`)
- WebSocket subscriptions are available on port 20003
- C# Lambda discovery happens lazily on first invocation
- The simulator provides a full AppSync-compatible GraphQL endpoint
