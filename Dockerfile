# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY OrderProcessing.sln ./
COPY src/OrderProcessing.SharedKernel/ src/OrderProcessing.SharedKernel/
COPY src/OrderProcessing.Domain/ src/OrderProcessing.Domain/
COPY src/OrderProcessing.Application/ src/OrderProcessing.Application/
COPY src/OrderProcessing.Persistence/ src/OrderProcessing.Persistence/
COPY src/OrderProcessing.Infrastructure/ src/OrderProcessing.Infrastructure/
COPY src/OrderProcessing.Api/ src/OrderProcessing.Api/

RUN dotnet restore src/OrderProcessing.Api/OrderProcessing.Api.csproj
RUN dotnet publish src/OrderProcessing.Api/OrderProcessing.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "OrderProcessing.Api.dll"]
