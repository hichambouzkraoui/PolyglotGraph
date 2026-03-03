import { AmplifyAppSyncSimulator } from 'amplify-appsync-simulator';
import { readFileSync } from 'fs';
import { fileURLToPath } from 'url';
import { dirname, resolve } from 'path';
import axios from 'axios';

const __filename = fileURLToPath(import.meta.url);
const __dirname = dirname(__filename);

// Load schema
const schemaPath = resolve(__dirname, '../schema/schema.graphql');
const schema = readFileSync(schemaPath, 'utf-8');

// Load Lambda configuration
const lambdaConfigPath = resolve(__dirname, '../lambdas.config.json');
const lambdaConfig = JSON.parse(readFileSync(lambdaConfigPath, 'utf-8'));

console.log('📋 Loaded Lambda configuration from:', lambdaConfigPath);
lambdaConfig.lambdas.forEach(lambda => {
  console.log(`  - ${lambda.name} (${lambda.type}): ${lambda.path}`);
});

// Load mapping templates
const loadMappingTemplate = (filename) => {
  const path = resolve(__dirname, 'mapping-templates', filename);
  return {
    path: filename,
    content: readFileSync(path, 'utf-8')
  };
};

const mappingTemplates = [
  loadMappingTemplate('Query.books.request.vtl'),
  loadMappingTemplate('Query.books.response.vtl'),
  loadMappingTemplate('Query.book.request.vtl'),
  loadMappingTemplate('Query.book.response.vtl'),
  loadMappingTemplate('Query.greeting.request.vtl'),
  loadMappingTemplate('Query.greeting.response.vtl')
];

// Custom Lambda invoker
const lambdaInvoker = async (functionName, payload) => {
  console.log(`🚀 AppSync: Invoking Lambda: ${functionName}`);
  console.log(`📦 Payload:`, JSON.stringify(payload, null, 2));

  // Find Lambda configuration
  const lambdaDef = lambdaConfig.lambdas.find(l => l.name === functionName);
  
  if (!lambdaDef) {
    throw new Error(`Lambda function '${functionName}' not found in configuration`);
  }

  // Route based on Lambda type
  if (lambdaDef.type === 'dotnet') {
    console.log(`🔀 Routing to C# Lambda Server`);
    
    try {
      // Forward to C# Lambda Server
      const response = await axios.post('http://localhost:5000/lambda', {
        functionName,
        payload
      });
      
      console.log(`✅ Received from C# Lambda Server:`, response.data);
      return response.data;
    } catch (error) {
      console.error(`❌ Error calling C# Lambda Server:`, error.message);
      throw error;
    }
  } else if (lambdaDef.type === 'javascript') {
    // JavaScript Lambda - execute directly
    console.log(`⚡ Executing JavaScript Lambda directly`);
    
    try {
      const lambdaPath = resolve(__dirname, '..', lambdaDef.path, lambdaDef.handler);
      const lambda = await import(`file://${lambdaPath}`);
      
      const result = await lambda.handler(payload);
      console.log(`✅ JS Lambda result:`, result);
      return result;
    } catch (error) {
      console.error(`❌ Error executing JS Lambda:`, error.message);
      throw error;
    }
  } else {
    throw new Error(`Unknown Lambda type: ${lambdaDef.type}`);
  }
};

// Initialize AppSync Simulator
console.log('Initializing AppSync Simulator...');
const simulator = new AmplifyAppSyncSimulator({
  port: 20002,
  wsPort: 20003
});

console.log('Calling simulator.init()...');
await simulator.init({
  appSync: {
    name: 'PolyglotGraphAPI',
    defaultAuthenticationType: {
      authenticationType: 'API_KEY'
    },
    apiKey: 'da2-fakeApiId123456',
    additionalAuthenticationProviders: []
  },
  schema: {
    content: schema
  },
  mappingTemplates,
  dataSources: [
    {
      type: 'AWS_LAMBDA',
      name: 'BooksLambda',
      invoke: async (payload) => {
        return await lambdaInvoker('dotnet-books', payload);
      }
    },
    {
      type: 'AWS_LAMBDA',
      name: 'GreetingLambda',
      invoke: async (payload) => {
        return await lambdaInvoker('js-greeting', payload);
      }
    }
  ],
  resolvers: [
    {
      kind: 'UNIT',
      typeName: 'Query',
      fieldName: 'books',
      dataSourceName: 'BooksLambda',
      requestMappingTemplateLocation: 'Query.books.request.vtl',
      responseMappingTemplateLocation: 'Query.books.response.vtl'
    },
    {
      kind: 'UNIT',
      typeName: 'Query',
      fieldName: 'book',
      dataSourceName: 'BooksLambda',
      requestMappingTemplateLocation: 'Query.book.request.vtl',
      responseMappingTemplateLocation: 'Query.book.response.vtl'
    },
    {
      kind: 'UNIT',
      typeName: 'Query',
      fieldName: 'greeting',
      dataSourceName: 'GreetingLambda',
      requestMappingTemplateLocation: 'Query.greeting.request.vtl',
      responseMappingTemplateLocation: 'Query.greeting.response.vtl'
    }
  ],
  functions: []
});

console.log('Calling simulator.start()...');
await simulator.start();
console.log('Simulator started successfully!');

console.log('\n🚀 AppSync Simulator running!');
console.log(`📊 GraphQL endpoint: ${simulator.url}`);
console.log(`📡 WebSocket endpoint: ws://localhost:20003`);
console.log('\nArchitecture:');
console.log('  - JavaScript Lambdas: Executed directly');
console.log('  - C# Lambdas: Routed to HotChocolate server (port 5000)\n');
