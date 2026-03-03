import { createYoga, createSchema } from 'graphql-yoga';
import { createServer } from 'http';
import { readFileSync } from 'fs';
import { buildResolvers } from './appsync-resolver.js';

const typeDefs = readFileSync('../schema.graphql', 'utf-8');

// Build resolvers from AppSync-style configuration
const resolvers = buildResolvers();

const yoga = createYoga({
  schema: createSchema({ typeDefs, resolvers }),
  cors: {
    origin: '*',
    credentials: true
  }
});

const server = createServer(yoga);

server.listen(4000, () => {
  console.log('JavaScript GraphQL server running on http://localhost:4000/graphql');
  console.log('Using AppSync-style resolver mappings');
});
