# PolyglotGraph - GraphQL Mesh POC Summary

## Architecture Overview

A proof of concept demonstrating how to combine C# and JavaScript resolvers using GraphQL Mesh with AWS AppSync-style configuration.

### Components

1. **Lambda Functions** (`lambda-functions/`) - Business logic
   - `lambda-books` (.NET) - Book data management
   - `lambda-greeting` (.NET) - Greeting service
   - `lambda-greeting-js` (JavaScript) - JS greeting service
   - `lambda-discount-js` (JavaScript) - Discount calculation

2. **C# GraphQL Server** (port 5000) - Routes to .NET Lambdas
   - Pure routing layer with AppSync-style resolvers
   - No business logic

3. **JavaScript GraphQL Server** (port 4000) - Routes to JS Lambdas
   - Pure routing layer with AppSync-style resolvers
   - No business logic

4. **Mesh Gateway** (port 3000) - Unified endpoint
   - Combines both servers
   - Single GraphQL endpoint

### Global Configuration Files

All configuration is centralized at the root level:

- **`lambdas.json`** - Lambda function definitions
- **`appsync-resolvers.json`** - Resolver mappings with runtime filtering
- **`schema.graphql`** - Unified GraphQL schema

### Key Features

- **Configuration-Driven**: All resolvers defined declaratively
- **Runtime Filtering**: Each server filters resolvers by runtime (dotnet/javascript)
- **AppSync-Style**: Follows AWS AppSync resolver patterns
- **Polyglot**: Seamlessly combines .NET and JavaScript
- **Decoupled**: Business logic in Lambdas, servers are pure routing

### Build & Run

```bash
# Build Lambda functions
cd lambda-functions/lambda-books && dotnet build && cd ../..
cd lambda-functions/lambda-greeting && dotnet build && cd ../..

# Install dependencies
cd js-server && npm install && cd ..
cd mesh-gateway && npm install && cd ..

# Start servers (3 terminals)
cd csharp-server && dotnet run
cd js-server && npm start
cd mesh-gateway && npm start
```

### Test Queries

```graphql
# Books from .NET Lambda
query {
  books {
    id
    title
    price
  }
}

# Greeting from .NET Lambda
query {
  greeting(name: "Alice")
}

# Discount from JavaScript Lambda
query {
  discount(bookId: 1)
}

# Greeting from JavaScript Lambda
query {
  greetingJs(name: "Bob")
}
```

### Architecture Benefits

1. **Separation of Concerns**: Business logic separate from GraphQL routing
2. **Technology Flexibility**: Use best language for each service
3. **Centralized Configuration**: Single source of truth
4. **Scalability**: Lambda functions can scale independently
5. **Maintainability**: Clear boundaries between components
