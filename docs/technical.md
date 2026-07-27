# Catálogo de Produtos — Documentação Técnica

- **Repositório**: [caiohomem/uni-catalog-demo-svc](https://github.com/caiohomem/uni-catalog-demo-svc)
- **Branch**: `main`

## Layout do repositório (monorepo)

Este repositório **não** tem `package.json` na raiz. Contém duas raízes de
pacote independentes:

```
uni-catalog-demo-svc/
├── CatalogDemo.slnx              # solução .NET (API + testes)
├── docs/                         # documentação funcional e técnica (esta pasta)
├── src/CatalogDemo.Api/          # ASP.NET Core Minimal API
├── test/CatalogDemo.Tests/       # testes xUnit da API
└── frontend/                     # Next.js + TypeScript (UI do catálogo)
    ├── package.json              # ÚNICO package.json npm deste repo
    └── src/
```

| Área | Caminho | Stack | Validação determinística |
|------|---------|-------|---------------------------|
| API | `src/CatalogDemo.Api` | ASP.NET Core `net10.0` | `dotnet test test/CatalogDemo.Tests` |
| Frontend | `frontend/` | Next.js 16 + React 19 + TypeScript | `npm --prefix frontend ci` e `npm --prefix frontend run build` |

Scripts npm disponíveis em `frontend/package.json`: `dev`, `build`, `start`,
`lint`. **Não existe script `test`.** Por isso:

- correcto: `npm --prefix frontend run build`
- correcto (opcional): `npm --prefix frontend run lint`
- **incorrecto**: `npm --prefix frontend test` / `npm test` → `Missing script: "test"`

### Instruções para o Engineering Agent (Plan / Validation Gate)

O Validation Gate corre **sempre na raiz do sandbox** do repositório. Por isso:

- **Nunca** uses `npm run build`, `npm test` ou `npm --prefix frontend test` —
  na raiz não há `package.json`; no frontend não há script `test`.
- Para tarefas só de API: `dotnet test test/CatalogDemo.Tests`
  (opcionalmente `dotnet build CatalogDemo.slnx`).
- Para tarefas de frontend (ou API+frontend):  
  `npm --prefix frontend ci` e `npm --prefix frontend run build`.
- Para um plano que altere API e UI no mesmo repositório, declara **ambos** os
  conjuntos de comandos em `validationCommands` (dotnet + npm `--prefix` …
  `run build`).
- Não uses `cd frontend && …` — o gate não executa shell; só `dotnet` / `npm` /
  `npx` / `pnpm` com argumentos separados.
- Só declares scripts npm que existam em `frontend/package.json`.

## Arquitetura

- **API**: serviço ASP.NET Core Minimal API (`net10.0`), sem persistência
  externa nesta versão — o catálogo vive em memória (`ProductCatalog`,
  singleton), reiniciado com dados de seed a cada arranque. Não há autenticação
  nesta versão de demonstração.
- **Frontend**: aplicação Next.js (App Router) em `frontend/`, destinada a
  consumir a API (`/api/products`, criação, descontos). A UI do catálogo vive
  sob rotas como `/products`. A API e o frontend são deployáveis em separado,
  mas partilham este repositório.

## Dependências

### API

`src/CatalogDemo.Api/CatalogDemo.Api.csproj`:

| Pacote                          | Versão   |
|----------------------------------|----------|
| Microsoft.AspNetCore.OpenApi     | 10.0.2   |

`test/CatalogDemo.Tests/CatalogDemo.Tests.csproj`:

| Pacote                          | Versão   |
|----------------------------------|----------|
| Microsoft.AspNetCore.Mvc.Testing | 10.0.2   |
| Microsoft.NET.Test.Sdk           | 17.14.1  |
| xunit                            | 2.9.3    |
| xunit.runner.visualstudio        | 3.1.4    |
| coverlet.collector               | 6.0.4    |

```
src/CatalogDemo.Api/
├── Program.cs              # endpoints
├── Models/
│   ├── Product.cs
│   └── Category.cs
└── Services/
    ├── ProductCatalog.cs   # regras de negócio + estado em memória
    └── PriceValidator.cs   # validação de preço (price >= 0)
```

### Frontend

`frontend/package.json` (principais):

| Pacote     | Versão   |
|------------|----------|
| next       | 16.x     |
| react      | 19.x     |
| typescript | 5.x      |
| tailwindcss| 4.x      |

```
frontend/
├── package.json
├── src/app/           # App Router (ex.: page.tsx, products/)
├── src/components/    # UI do catálogo
└── src/lib/           # clientes HTTP / tipos
```

## Modelo de dados

`Product`:

| Campo          | Tipo     | Notas                                   |
|----------------|----------|------------------------------------------|
| Id             | Guid     | gerado no servidor                       |
| Name           | string   |                                            |
| Category       | enum     | Electronics, Groceries, HomeAndGarden, Apparel, Seasonal |
| Price          | decimal  | preço base, sem desconto                 |
| StockQuantity  | int      |                                            |
| IsActive       | bool     |                                            |

## Endpoints

| Método | Rota                          | Descrição                          |
|--------|-------------------------------|-------------------------------------|
| GET    | `/api/products`               | lista produtos visíveis             |
| GET    | `/api/products/{id}`          | obtém um produto por id             |
| POST   | `/api/products`               | cria um produto                     |
| POST   | `/api/products/{id}/discount` | calcula preço com desconto aplicado |

`POST /api/products/{id}/discount` não persiste o desconto — devolve o preço
calculado (`OriginalPrice`, `DiscountedPrice`) para o chamador decidir o que
fazer com ele. Taxas fora do intervalo permitido devolvem `400 Bad Request`.

## Validação de preço

`POST /api/products` valida `price` no servidor via `PriceValidator` antes de
criar o produto (`ProductCatalog.Create` também aplica a mesma validação,
lançando `ArgumentOutOfRangeException` se chamado diretamente). Um preço
negativo devolve `400 Bad Request` com um corpo `V1ErrorResponse`:

```json
{
  "operationId": "a1b2c3d4e5f6...",
  "errors": [
    {
      "code": "PRICE_NEGATIVE",
      "message": "preço não pode ser negativo",
      "type": 0,
      "properties": { "field": "Price" }
    }
  ]
}
```

A rejeição é registada em log com o preço recebido e o `X-Correlation-Id` do
pedido, quando presente.

## Testes e builds locais

API:

```bash
dotnet test test/CatalogDemo.Tests
dotnet run --project src/CatalogDemo.Api
```

# Frontend (a partir da raiz do repo, com `--prefix`, ou dentro de
`frontend/`):

```bash
npm --prefix frontend ci
npm --prefix frontend run build
# opcional: npm --prefix frontend run lint
# NÃO existe: npm --prefix frontend test
npm --prefix frontend run dev
```
