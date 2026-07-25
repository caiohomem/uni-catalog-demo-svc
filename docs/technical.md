# Catálogo de Produtos — Documentação Técnica

## Arquitetura

Serviço único ASP.NET Core Minimal API (`net10.0`), sem persistência externa
nesta versão — o catálogo vive em memória (`ProductCatalog`, singleton),
reiniciado com dados de seed a cada arranque. Não há autenticação nesta
versão de demonstração.

```
src/CatalogDemo.Api/
├── Program.cs              # endpoints
├── Models/
│   ├── Product.cs
│   └── Category.cs
└── Services/
    └── ProductCatalog.cs   # regras de negócio + estado em memória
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

## Testes

`test/CatalogDemo.Tests` cobre a regra de desconto máximo e a exclusão de
produtos sem stock da listagem pública (`ProductCatalogTests.cs`).
