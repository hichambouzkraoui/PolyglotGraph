export const resolvers = {
  Query: {
    // Route to C# server
    books: async (root, args, context, info) => {
      console.log('📚 Routing books query to C# server');
      console.log('Context keys:', Object.keys(context));
      
      try {
        const result = await context.CSharpBooks.Query.books({ 
          root, 
          args, 
          context, 
          info 
        });
        console.log('✅ Books result:', result);
        return result;
      } catch (error) {
        console.error('❌ Error calling C# books:', error);
        throw error;
      }
    },
    
    // Route to C# server
    book: async (root, args, context, info) => {
      console.log('📖 Routing book query to C# server with args:', args);
      
      try {
        const result = await context.CSharpBooks.Query.book({ 
          root, 
          args, 
          context, 
          info 
        });
        console.log('✅ Book result:', result);
        return result;
      } catch (error) {
        console.error('❌ Error calling C# book:', error);
        throw error;
      }
    },
    
    // Route to C# server (Lambda function)
    greeting: async (root, args, context, info) => {
      console.log('👋 Routing greeting query to C# server (.NET Lambda) with args:', args);
      
      try {
        const result = await context.CSharpBooks.Query.greeting({ 
          root, 
          args, 
          context, 
          info 
        });
        console.log('✅ Greeting result:', result);
        return result;
      } catch (error) {
        console.error('❌ Error calling C# greeting:', error);
        throw error;
      }
    },
    
    // Route to C# server (list registered Lambdas)
    registeredLambdas: async (root, args, context, info) => {
      console.log('📋 Routing registeredLambdas query to C# server');
      
      try {
        const result = await context.CSharpBooks.Query.registeredLambdas({ 
          root, 
          args, 
          context, 
          info 
        });
        console.log('✅ Registered Lambdas:', result);
        return result;
      } catch (error) {
        console.error('❌ Error calling C# registeredLambdas:', error);
        throw error;
      }
    },
    
    // Route to JavaScript server
    discount: async (root, args, context, info) => {
      console.log('💰 Routing discount query to JavaScript server with args:', args);
      console.log('Context keys:', Object.keys(context));
      
      try {
        const result = await context.JavaScriptDiscounts.Query.discount({ 
          root, 
          args, 
          context, 
          info 
        });
        console.log('✅ Discount result:', result);
        return result;
      } catch (error) {
        console.error('❌ Error calling JS discount:', error);
        throw error;
      }
    },
    
    // Route to JavaScript server (JavaScript Lambda function)
    greetingJs: async (root, args, context, info) => {
      console.log('👋 Routing greetingJs query to JavaScript server (JS Lambda) with args:', args);
      
      try {
        const result = await context.JavaScriptDiscounts.Query.greetingJs({ 
          root, 
          args, 
          context, 
          info 
        });
        console.log('✅ GreetingJs result:', result);
        return result;
      } catch (error) {
        console.error('❌ Error calling JS greetingJs:', error);
        throw error;
      }
    }
  }
};
