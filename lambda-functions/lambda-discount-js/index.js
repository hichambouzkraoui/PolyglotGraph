/**
 * AWS Lambda handler for discount calculation (JavaScript)
 * @param {Object} event - Lambda event object
 * @param {Object} context - Lambda context object
 * @returns {Object} Response object
 */
exports.handler = async (event, context) => {
    console.log('💰 Discount Lambda: Calculating discount');
    console.log('Event:', JSON.stringify(event));
    
    const bookId = event.bookId || event.BookId;
    
    // Random discount between 10% and 30%
    const discountPercent = Math.floor(Math.random() * 21) + 10;
    const discount = discountPercent / 100;
    
    console.log(`✅ Discount Lambda: Book ${bookId} gets ${discountPercent}% discount`);
    
    return {
        statusCode: 200,
        discount: discount,
        discountPercent: discountPercent,
        bookId: bookId
    };
};
