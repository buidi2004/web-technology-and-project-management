# Multi-stage production Dockerfile for Internship.Api (.NET 10)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution/project metadata first for optimal layer caching
COPY global.json Directory.Build.props ./
COPY src/Internship.Domain/Internship.Domain.csproj src/Internship.Domain/
COPY src/Internship.Application/Internship.Application.csproj src/Internship.Application/
COPY src/Internship.Infrastructure/Internship.Infrastructure.csproj src/Internship.Infrastructure/
COPY src/Internship.Api/Internship.Api.csproj src/Internship.Api/

RUN dotnet restore src/Internship.Api/Internship.Api.csproj

# Copy source and publish framework-dependent Release build
COPY src/ src/
RUN dotnet publish src/Internship.Api/Internship.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Persistent runtime folder for uploads / local blockchain ledger
RUN mkdir -p /app/App_Data/uploads

COPY --from=build /app/publish ./

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://0.0.0.0:5000 \
    DOTNET_EnableDiagnostics=0

EXPOSE 5000
ENTRYPOINT ["dotnet", "Internship.Api.dll"]
