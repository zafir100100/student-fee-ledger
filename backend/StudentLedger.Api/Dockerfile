FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY StudentLedger.Api/StudentLedger.Api.csproj StudentLedger.Api/
RUN dotnet restore StudentLedger.Api/StudentLedger.Api.csproj
COPY StudentLedger.Api/ StudentLedger.Api/
RUN dotnet publish StudentLedger.Api/StudentLedger.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl tzdata \
    && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "StudentLedger.Api.dll"]
