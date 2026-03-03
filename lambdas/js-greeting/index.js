/**
 * JavaScript Lambda - Greeting
 * Executed directly by AppSync Simulator
 */
exports.handler = async (event) => {
    console.log('👋 JS Lambda: Greeting called');
    console.log('Event:', JSON.stringify(event, null, 2));
    
    const name = event.arguments?.name || event.name || 'Guest';
    const greeting = `Hello, ${name}! This is a JavaScript Lambda.`;
    
    console.log(`✅ JS Lambda: Returning greeting`);
    
    return greeting;
};
