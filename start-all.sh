#!/bin/bash

echo "Starting GraphQL Mesh POC..."
echo ""

# Start C# server
echo "Starting C# server on port 5000..."
cd csharp-server
dotnet run &
CSHARP_PID=$!
cd ..

# Wait a bit for C# server to start
sleep 3

# Start JavaScript server
echo "Starting JavaScript server on port 4000..."
cd js-server
npm start &
JS_PID=$!
cd ..

# Wait a bit for JS server to start
sleep 2

# Start Mesh gateway
echo "Starting Mesh gateway on port 3000..."
cd mesh-gateway
npm start &
MESH_PID=$!
cd ..

echo ""
echo "All servers started!"
echo "C# Server PID: $CSHARP_PID"
echo "JS Server PID: $JS_PID"
echo "Mesh Gateway PID: $MESH_PID"
echo ""
echo "Open http://localhost:3000/graphql to test"
echo ""
echo "Press Ctrl+C to stop all servers"

# Wait for Ctrl+C
trap "kill $CSHARP_PID $JS_PID $MESH_PID; exit" INT
wait
