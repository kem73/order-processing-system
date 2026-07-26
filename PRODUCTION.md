# Production Deployment Guide

## Required environment variables / secrets

| Setting | Description |
|---------|-------------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string |
| `ConnectionStrings__Redis` | Redis connection string |
| `Jwt__Secret` | Minimum 32 characters — **never commit** |
| `Jwt__Issuer` / `Jwt__Audience` | Token validation |
| `PaymentGateway__Provider` | Must be `Deterministic` or a real provider — **not** `Simulated` |
| `Cors__AllowAnyOrigin` | Must be `false` in production |
| `Cors__AllowedOrigins__0` | Your frontend origin(s) |

## Startup checks

The API validates on boot:

- JWT secret length and issuer/audience presence
- Connection string exists
- Production rejects `PaymentGateway:Provider=Simulated`
- Production rejects `Cors:AllowAnyOrigin=true`

## Health probes

| Endpoint | Purpose |
|----------|---------|
| `GET /health/live` | Liveness — process is running |
| `GET /health/ready` | Readiness — PostgreSQL, Redis, RabbitMQ healthy |
| `GET /health` | All checks |

## Security defaults

- Public registration always creates **Customer** role
- Admin user creation: `POST /api/v1/auth/users` (AdminOnly)
- Permission policies: `CanManageInventory`, `CanProcessRefunds`
- Rate limiting: 200 req/min per authenticated user, 60 req/min per IP
- Hangfire dashboard: Admin role required
- Payment idempotency: pass `idempotencyKey` on `POST /payments/process`

## Payment gateway

| Provider | Use case |
|----------|----------|
| `Simulated` | Local development only (random success/failure) |
| `Deterministic` | Production default until Stripe/Adyen is integrated |

To integrate Stripe: implement `IPaymentGateway` and register in `PaymentGatewayFactory`.

## Deploy

```bash
dotnet publish src/OrderProcessing.Api -c Release -o ./publish
docker compose -f docker-compose.yml up -d --build
```

Set `ASPNETCORE_ENVIRONMENT=Production` and override secrets via environment or a secrets manager.
