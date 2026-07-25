# Catálogo de Produtos — Documentação Funcional

## Objetivo

O serviço `uni-catalog-demo-svc` expõe o catálogo de produtos vendidos na
plataforma: consulta, criação e aplicação de descontos promocionais.

## Categorias

O catálogo organiza produtos em cinco categorias: Electronics, Groceries,
HomeAndGarden, Apparel e Seasonal (produtos sazonais, geridos pela equipa de
marketing em campanhas pontuais).

## Regras de negócio

- **Desconto máximo**: nenhum desconto aplicado via `POST
  /api/products/{id}/discount` pode exceder **30%** do preço base. Pedidos
  acima do limite devem ser rejeitados.
- **Produtos sem stock**: produtos com `StockQuantity = 0` deixam de ser
  vendáveis, mas continuam visíveis no catálogo público com uma indicação de
  "esgotado", para não penalizar o posicionamento em pesquisa.
- **Produtos inativos**: um produto marcado como inativo (`IsActive = false`)
  nunca aparece no catálogo público, independentemente do stock.

- **Preço não pode ser negativo**: a criação de produto rejeita `price < 0`
  com um erro claro e legível, identificando o campo em causa. Não é permitido
  criar um produto com preço negativo em nenhuma circunstância.

## Casos de uso

1. **Consultar catálogo** — qualquer utilizador pode listar os produtos
   disponíveis via `GET /api/products`.
2. **Criar produto** — a equipa de operações cria produtos via `POST
   /api/products`, indicando nome, categoria, preço e stock inicial. Um preço
   negativo é rejeitado com `400 Bad Request` antes de qualquer escrita.
3. **Aplicar desconto promocional** — a equipa de marketing aplica um
   desconto pontual a um produto via `POST /api/products/{id}/discount`,
   respeitando o limite máximo de 30%.

## Fora de âmbito (nesta versão)

- Gestão de imagens de produto.
- Integração com o motor de pagamentos.
- Descontos por escalão de quantidade.
