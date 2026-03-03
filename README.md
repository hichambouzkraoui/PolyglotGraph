# GraphQL Mesh POC: C# + JavaScript Resolvers

A simple proof of concept showing how to combine C# (Hot Chocolate) and JavaScript (GraphQL Yoga) resolvers using GraphQL Mesh.

## What This Does

- **C# GraphQL Server** (port 5000): Routes queries to .NET Lambda functions
- **JavaScript GraphQL Server** (port 4000): Routes queries to JavaScript Lambda functions
- **Mesh Gateway** (port 3000): Combines both servers into one unified endpoint
- **Lambda Functions**: All business logic lives in Lambda functions (books, greeting, discount)

## Quick Start

### 1. Build Lambda Functions

```bash
# Build .NET Lambda functions
cd lambda-functions/lambda-books
dotnet build
cd ../lambda-greeting
dotnet build
cd ../..
```

### 2. Install Dependencies

```bash
# C# Server
cd csharp-server
dotnet restore
cd ..

# JavaScript Server
cd js-server
npm install
cd ..

# Mesh Gateway
cd mesh-gateway
npm install
cd ..
```

### 3. Start All Servers

**Option A: Manual (3 separate terminals)**

Terminal 1:
```bash
cd csharp-server
dotnet run
```

Terminal 2:
```bash
cd js-server
npm start
```

Terminal 3:
```bash
cd mesh-gateway
npm start
```

**Option B: Using start script**

```bash
# macOS/Linux
chmod +x start-all.sh
./start-all.sh

# Windows
start-all.bat
```

### 3. Test It

Open http://localhost:3000/graphql in your browser.

**Query routed to C# server:**
```graphql
query {
  books {
    id
    title
    price
  }
}
```

**Query routed to JavaScript server:**
```graphql
query {
  discount(bookId: 1)
}
```

**Query routed to C# server (.NET Lambda):**
```graphql
query {
  greeting(name: "Alice")
}
```

**Query routed to JavaScript server (JavaScript Lambda):**
```graphql
query {
  greetingJs(name: "Bob")
}
```

**List all registered Lambda functions:**
```graphql
query {
  registeredLambdas
}
```

**Query both servers in one request:**
```graphql
query {
  books {
    id
    title
    price
  }
  discount(bookId: 1)
}
```

## How It Works

GraphQL Mesh discovers each server's schema through introspection and merges them:

1. Mesh introspects both servers to get their schemas
2. Custom resolvers in `resolvers.js` explicitly route queries:
   - **`books` / `book` / `greeting`** → Calls C# Server (greeting invokes Lambda internally)
   - **`discount`** → Calls JavaScript Server
3. The unified schema at the gateway provides a clean API

## Adding New Lambda Functions

## Configuration Files

The project uses three global configuration files at the root level:

### lambdas.json
Defines all Lambda functions with their type (dotnet/javascript) and paths:
```json
{
  "lambdas": [
    {
      "name": "books-get-all",
      "type": "dotnet",
      "path": "lambda-functions/lambda-books/bin/Debug/net8.0/lambda-books.dll",
      "handler": "BooksLambda.Function::GetBooksHandler"
    }
  ]
}
```

### appsync-resolvers.json
Defines AppSync-style resolver mappings for all GraphQL fields:
```json
{
  "resolvers": [
    {
      "typeName": "Query",
      "fieldName": "books",
      "runtime": "dotnet",
      "dataSource": "LambdaDataSource",
      "lambdaName": "books-get-all",
      "requestMapping": { ... },
      "responseMapping": { ... }
    }
  ]
}
```

### schema.graphql
Unified GraphQL schema for the entire API

Both C# and JavaScript servers read from these global configurations and filter by their respective runtime.

### Adding a .NET Lambda:

1. Create a new project in `lambda-functions/`:
```bash
cd lambda-functions
mkdir my-new-lambda
cd my-new-lambda
dotnet new classlib
dotnet add package Amazon.Lambda.Core
dotnet add package Amazon.Lambda.Serialization.SystemTextJson
```

2. Create a class with a `FunctionHandler` method
3. Build the project: `dotnet build`
4. Add entry to `lambdas.json` (root level) with type `"dotnet"`
5. Restart the C# server

### Adding a JavaScript Lambda:

1. Create a JavaScript file in `lambda-functions/my-js-lambda/index.js`:
```javascript
exports.handler = async (event, context) => {
    const name = event.Name || event.name || 'Guest';
    return {
        message: `Hello from JS Lambda, ${name}!`,
        timestamp: new Date().toISOString()
    };
};
```

2. Add entry to `lambdas.json` (root level) with type `"javascript"`
3. Restart the C# server

The Lambda Registry reads the global configuration file at startup and loads all configured Lambda functions. Both C# and JavaScript servers can reference the same config.

## Architecture

```
┌─────────────────┐
│  Mesh Gateway   │  Port 3000 (Combined endpoint)
│   (GraphQL)     │  Implements schema.graphql
└────────┬────────┘
         │
    ┌────┴────┐
    │         │
┌───▼──┐  ┌──▼───┐
│  C#  │  │  JS  │
│ 5000 │  │ 4000 │
└──┬───┘  └──────┘
   │
   └─ Hosts Lambda Function
```

## Unified Schema

The root `schema.graphql` file defines the complete API with automatic routing:
- `books` / `book` queries → C# Server
- `discount` query → JavaScript Server

## Sample Books

- The Great Gatsby - $12.99
- 1984 - $15.99
- To Kill a Mockingbird - $14.50

Each query will show different discounted prices (random 10-30% off).
