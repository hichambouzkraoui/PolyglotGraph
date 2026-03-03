/**
 * AWS Lambda handler for greeting function (JavaScript)
 * @param {Object} event - Lambda event object
 * @param {Object} context - Lambda context object
 * @returns {Object} Response object
 */
exports.handler = async (event, context) => {
    console.log('👋 JS Lambda: Greeting function called');
    console.log('Event:', JSON.stringify(event));
    
    const name = event.Name || event.name || 'Guest';
    
    const greeting = `Hello, ${name}! Welcome from JavaScript AWS Lambda.`;
    
    console.log(`✅ JS Lambda: Generated greeting: ${greeting}`);
    
    return {
        statusCode: 200,
        message: greeting,
        timestamp: new Date().toISOString(),
        runtime: 'Node.js'
    };
};
