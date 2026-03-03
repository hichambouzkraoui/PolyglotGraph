import { readFileSync } from 'fs';
import { resolve, dirname } from 'path';
import { fileURLToPath } from 'url';
import { invokeLambda } from './lambda-invoker.js';

const __filename = fileURLToPath(import.meta.url);
const __dirname = dirname(__filename);

// Load AppSync-style resolver configuration (global)
const configPath = resolve(__dirname, '..', 'appsync-resolvers.json');
let resolverConfig;

try {
  const configContent = readFileSync(configPath, 'utf-8');
  resolverConfig = JSON.parse(configContent);
  console.log(`📋 AppSync Resolver: Loaded configuration with ${resolverConfig.resolvers.length} total resolvers`);
} catch (error) {
  console.error('❌ AppSync Resolver: Error loading configuration:', error.message);
  resolverConfig = { resolvers: [] };
}

/**
 * Build GraphQL resolvers from AppSync-style configuration
 * @returns {Object} GraphQL resolvers object
 */
export function buildResolvers() {
  const resolvers = {};

  // Filter resolvers for JavaScript runtime
  const jsResolvers = resolverConfig.resolvers.filter(r => r.runtime === 'javascript');

  for (const resolverMapping of jsResolvers) {
    const { typeName, fieldName, lambdaName, responseMapping } = resolverMapping;

    // Initialize type if not exists
    if (!resolvers[typeName]) {
      resolvers[typeName] = {};
    }

    // Create resolver function
    resolvers[typeName][fieldName] = async (source, args, context, info) => {
      console.log(`🔀 AppSync Resolver: ${typeName}.${fieldName} → Lambda: ${lambdaName}`);

      try {
        // Build AppSync-style context
        const appsyncContext = {
          arguments: args,
          source: source,
          info: {
            fieldName: fieldName,
            parentTypeName: typeName,
            variables: context.variables || {}
          },
          identity: {
            sourceIp: ['127.0.0.1'],
            userAgent: 'GraphQL-Client'
          }
        };

        // Invoke Lambda with AppSync context
        const result = await invokeLambda(lambdaName, appsyncContext);

        // Apply response mapping
        if (responseMapping && responseMapping.extractPath) {
          const path = responseMapping.extractPath;
          const extractedValue = extractFromPath(result, path);
          console.log(`✅ AppSync Resolver: Extracted '${path}' = ${extractedValue}`);
          return extractedValue;
        }

        console.log(`✅ AppSync Resolver: Returning full result`);
        return result;
      } catch (error) {
        console.error(`❌ AppSync Resolver: Error in ${typeName}.${fieldName}:`, error.message);
        throw error;
      }
    };

    console.log(`✅ Registered resolver: ${typeName}.${fieldName} → ${lambdaName}`);
  }

  return resolvers;
}

/**
 * Extract value from nested object path
 * @param {Object} obj - Source object
 * @param {string} path - Dot-notation path (e.g., "data.user.name")
 * @returns {*} Extracted value
 */
function extractFromPath(obj, path) {
  if (!path) return obj;
  
  const keys = path.split('.');
  let result = obj;
  
  for (const key of keys) {
    if (result && typeof result === 'object' && key in result) {
      result = result[key];
    } else {
      return undefined;
    }
  }
  
  return result;
}
