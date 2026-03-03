import { readFileSync } from 'fs';
import { resolve, dirname } from 'path';
import { fileURLToPath } from 'url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = dirname(__filename);

// Load Lambda configuration
const configPath = resolve(__dirname, '..', 'lambdas.json');
let lambdaConfig;

try {
  const configContent = readFileSync(configPath, 'utf-8');
  lambdaConfig = JSON.parse(configContent);
  console.log(`📋 Lambda Invoker: Loaded configuration with ${lambdaConfig.lambdas.length} lambdas`);
} catch (error) {
  console.error('❌ Lambda Invoker: Error loading configuration:', error.message);
  lambdaConfig = { lambdas: [] };
}

/**
 * Invoke a Lambda function by name (AppSync-style)
 * @param {string} lambdaName - Name of the Lambda function
 * @param {Object} context - AppSync-style context object
 * @returns {Promise<Object>} Lambda response
 */
export async function invokeLambda(lambdaName, context) {
  const lambda = lambdaConfig.lambdas.find(l => l.name === lambdaName);
  
  if (!lambda) {
    throw new Error(`Lambda function '${lambdaName}' not found in configuration`);
  }

  if (lambda.type !== 'javascript') {
    throw new Error(`Lambda '${lambdaName}' is not a JavaScript Lambda (type: ${lambda.type})`);
  }

  console.log(`🚀 Invoking Lambda: ${lambdaName}`);
  console.log(`📦 Context:`, JSON.stringify(context, null, 2));
  
  // Resolve the Lambda script path
  const scriptPath = resolve(__dirname, '..', lambda.path);
  
  try {
    // Dynamically import the Lambda module
    const lambdaModule = await import(`file://${scriptPath}`);
    
    // Get the handler function
    const handler = lambdaModule[lambda.handler] || lambdaModule.handler;
    
    if (!handler || typeof handler !== 'function') {
      throw new Error(`Handler '${lambda.handler}' not found or not a function in ${scriptPath}`);
    }

    // Create AppSync-style event from context
    const event = {
      ...context.arguments,
      field: context.info.fieldName,
      source: context.source,
      identity: context.identity
    };

    // Create a mock Lambda context
    const lambdaContext = {
      functionName: lambdaName,
      functionVersion: '1.0',
      invokedFunctionArn: `arn:aws:lambda:us-east-1:123456789012:function:${lambdaName}`,
      memoryLimitInMB: 128,
      awsRequestId: generateRequestId(),
      logGroupName: `/aws/lambda/${lambdaName}`,
      logStreamName: new Date().toISOString().split('T')[0] + '/[$LATEST]',
      getRemainingTimeInMillis: () => 300000
    };

    // Invoke the handler
    const result = await handler(event, lambdaContext);
    
    console.log(`✅ Lambda ${lambdaName} completed successfully`);
    return result;
  } catch (error) {
    console.error(`❌ Error invoking Lambda ${lambdaName}:`, error.message);
    throw error;
  }
}

/**
 * Get list of registered Lambda functions
 * @returns {Array<string>} Array of Lambda names
 */
export function getRegisteredLambdas() {
  return lambdaConfig.lambdas
    .filter(l => l.type === 'javascript')
    .map(l => l.name);
}

function generateRequestId() {
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function(c) {
    const r = Math.random() * 16 | 0;
    const v = c === 'x' ? r : (r & 0x3 | 0x8);
    return v.toString(16);
  });
}
