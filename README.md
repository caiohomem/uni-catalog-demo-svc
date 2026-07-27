# uni-catalog-demo-svc

Repositório de demonstração — API de catálogo de produtos + frontend Next.js,
usado para demonstrar o Engineering Agent
(Refinement → Discovery → Design → Planning → Approval → Execution) contra um
domínio simples e reconhecível.

Ver [docs/functional.md](docs/functional.md) e
[docs/technical.md](docs/technical.md).

## Estrutura

| Pasta | Conteúdo |
|-------|----------|
| `src/CatalogDemo.Api` | Minimal API ASP.NET Core |
| `test/CatalogDemo.Tests` | Testes da API |
| `frontend/` | UI Next.js (único `package.json` npm) |
| `docs/` | Documentação para ingestão / Discovery |

Não existe `package.json` na raiz. Builds npm usam sempre `--prefix frontend`.

## Comandos

```bash
# API
dotnet test test/CatalogDemo.Tests
dotnet run --project src/CatalogDemo.Api

# Frontend (a partir da raiz do repo)
npm --prefix frontend ci
npm --prefix frontend run build
npm --prefix frontend run dev
```
