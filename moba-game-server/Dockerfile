FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore Moba.slnx && dotnet build Moba.slnx -c Release --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /src/src/Moba.Server/bin/Release/net10.0/publish/ .
COPY --from=build /src/content /app/content
ENTRYPOINT ["dotnet", "Moba.Server.dll"]
