@echo off
echo Starting GraphQL Mesh POC...
echo.

echo Starting C# server on port 5000...
start "C# Server" cmd /k "cd csharp-server && dotnet run"

timeout /t 3 /nobreak >nul

echo Starting JavaScript server on port 4000...
start "JS Server" cmd /k "cd js-server && npm start"

timeout /t 2 /nobreak >nul

echo Starting Mesh gateway on port 3000...
start "Mesh Gateway" cmd /k "cd mesh-gateway && npm start"

echo.
echo All servers started in separate windows!
echo Open http://localhost:3000/graphql to test
echo.
echo Close the command windows to stop the servers
