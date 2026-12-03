# MedicalDentaire

Web ERP for B2B distribution of medical and dental products (Morocco): catalogue with barcodes, multi-warehouse stock with lots / expiry / serial numbers, purchasing and scan-based goods receipt, sales (quote → order → delivery → invoice → credit note), payments, cash register, PDF documents in French and Arabic. Multi-tenant from day one.

| Part | Stack |
|---|---|
| `backend/` | .NET 10, ASP.NET Core Minimal APIs, EF Core + PostgreSQL, Identity + JWT, FluentValidation, Serilog, QuestPDF |
| `frontend/` | Next.js 16 (App Router), TypeScript strict, Tailwind CSS v4, shadcn/ui, TanStack Query/Table, React Hook Form + Zod, next-intl (fr/ar/en, RTL) |
| `docs/` | Architecture, data model, roadmap, design system, progress |

## Local development

Development runs against the PostgreSQL dev database on the VPS, through an SSH tunnel (no local Docker needed).

1. **Tunnel** (keep it open):
   ```bash
   ssh -N -L 15432:localhost:5432 <vps-host>
   ```
2. **Backend secrets** (stored outside the repo with `dotnet user-secrets`):
   ```bash
   cd backend
   dotnet user-secrets --project src/MedicalDentaire.Api set "ConnectionStrings:Default" "Host=localhost;Port=15432;Database=medicaldentaire_dev;Username=medicaldentaire_dev;Password=<password>"
   dotnet user-secrets --project src/MedicalDentaire.Api set "Jwt:Secret" "<at least 32 random characters>"
   ```
   The DbTool and the integration tests share the same secrets.
3. **Database**:
   ```bash
   dotnet tool restore
   dotnet run --project tools/MedicalDentaire.DbTool -- seed   # applies migrations + demo data
   ```
4. **Run**:
   ```bash
   dotnet run --project src/MedicalDentaire.Api --launch-profile http   # http://localhost:5080 (API docs: /scalar)
   cd ../frontend && pnpm install && pnpm dev                          # http://localhost:3000
   ```
   The web app proxies `/api/*` to the API (`API_URL`, default `http://localhost:5080`).

Demo accounts (dev database only) are listed in `backend/src/MedicalDentaire.Infrastructure/Persistence/Seeding/DemoSeeder.cs`.

## Tests

```bash
cd backend && dotnet test --solution MedicalDentaire.slnx   # unit + integration (throwaway schema in the dev DB)
cd frontend && pnpm typecheck && pnpm check:messages && pnpm test:e2e
```

## Deployment

`docker-compose.dev.yml` (development only) builds and runs postgres, a one-shot migration job, the API and the web app. Copy `.env.example` to `.env` and fill in the secrets. Recette / production: `docker-compose.prod.yml` and `docs/DEPLOY.md`.
