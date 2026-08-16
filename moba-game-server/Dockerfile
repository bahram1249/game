FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish moba-game-server/src/Moba.Server/Moba.Server.csproj -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /out/ .
COPY --from=build /src/content /app/content
EXPOSE 7777
ENTRYPOINT ["dotnet", "Moba.Server.dll"]
