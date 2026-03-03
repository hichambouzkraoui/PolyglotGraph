const { handler } = require('./index');

// Test the Lambda function locally
async function test() {
    console.log('Testing JavaScript Lambda function...\n');
    
    const event = { Name: 'Alice' };
    const context = {
        functionName: 'greeting-js',
        requestId: 'test-request-id'
    };
    
    try {
        const result = await handler(event, context);
        console.log('\nResult:', JSON.stringify(result, null, 2));
    } catch (error) {
        console.error('Error:', error);
    }
}

test();
