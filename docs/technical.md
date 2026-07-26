# Catálogo de Produtos — Documentação Técnica

- **Repositório**: [caiohomem/uni-catalog-demo-svc](https://github.com/caiohomem/uni-catalog-demo-svc)
- **Branch**: `main`

## Arquitetura

Serviço único ASP.NET Core Minimal API (`net10.0`), sem persistência externa
nesta versão — o catálogo vive em memória (`ProductCatalog`, singleton),
reiniciado com dados de seed a cada arranque. Não há autenticação nesta
versão de demonstração.

## Dependências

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

## Modelo de dados

`Product`:

| Campo          | Tipo     | Notas                                   |
|----------------|----------|------------------------------------------|
| Id             | Guid     | gerado no servidor                       |
| Name           | string   |                                            |
| Category       | enum     | Electronics, Groceries, HomeAndGarden, Apparel |
| Price          | decimal  | preço base, sem desconto                 |
| StockQuantity  | int      |                                            |
| IsActive       | bool     |                                            |

## Endpoints

| Método | Rota                          | Descrição                          |
|--------|-------------------------------|-------------------------------------|
| GET    | `/api/products`               | lista produtos visíveis             |
| GET    | `/api/products/{id}`          | obtém um produto por id             |
| POST   | `/api/products`                | cria um produto                     |
| POST   | `/api/products/{id}/discount` | calcula preço com desconto aplicado |

`POST /api/products/{id}/discount` não persiste o desconto — devolve o preço
calculado (`OriginalPrice`, `DiscountedPrice`) para o chamador decidir o que
fazer com ele. Taxas fora do intervalo permitido devolvem `400 Bad Request`.

## Validação de preço

`POST /api/products` valida `price` no servidor via `PriceValidator` antes de
criar o produto (`ProductCatalog.Create` também aplica a mesma validação,
lançando `ArgumentOutOfRangeException` se chamado diretamente).

Regra de contrato para `POST /api/products`:
- `price` deve ser maior ou igual a zero.
- Quando `price < 0`, a API devolve `400 Bad Request` com `V1ErrorResponse`
  e erro com `code = PRICE_NEGATIVE`, `properties.field = Price` e mensagem
  canónica `Preco nao pode ser negativo`.

Exemplo:

```json
{
  "operationId": "a1b2c3d4e5f6...",
  "errors": [
    {
      "code": "PRICE_NEGATIVE",
      "message": "Preco nao pode ser negativo",
      "type": 0,
      "properties": { "field": "Price" }
    }
  ]
}
```

A rejeição é registada em log com o preço recebido e o `X-Correlation-Id` do
pedido, quando presente.

## Testes

`test/CatalogDemo.Tests` cobre: a regra de desconto máximo, a exclusão de
produtos sem stock da listagem pública (`ProductCatalogTests.cs`), a
validação de preço isoladamente (`PriceValidatorTests.cs`) e o contrato HTTP
completo do endpoint de criação (`ApiIntegrationTests.cs`).
