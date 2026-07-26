## Build

```bash
dotnet build OrderProcessing.sln
```

## Run tests

```bash
dotnet test OrderProcessing.sln
```

## Create migration

```bash
dotnet ef migrations add InitialCreate \
  --project src/OrderProcessing.Persistence \
  --startup-project src/OrderProcessing.Api
```

## Apply migrations

```bash
dotnet ef database update \
  --project src/OrderProcessing.Persistence \
  --startup-project src/OrderProcessing.Api
```

## Docker

```bash
docker compose up -d --build
```

API: http://localhost:8080  
Swagger: http://localhost:8080/swagger  
Hangfire: http://localhost:8080/hangfire  
RabbitMQ Management: http://localhost:15672  
Seq Logs: http://localhost:5341

## Default users

| Email | Password | Role |
|-------|----------|------|
| admin@orderprocessing.com | Admin@12345 | Admin |
| warehouse@orderprocessing.com | Warehouse@12345 | WarehouseManager |
| customer@orderprocessing.com | Customer@12345 | Customer |
| support@orderprocessing.com | Support@12345 | SupportAgent |
