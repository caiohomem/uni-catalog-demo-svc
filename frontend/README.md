# Frontend (Next.js + TypeScript)

Este diretório contém um scaffold **isolado** de frontend com **Next.js + TypeScript** para uso local/demo.

> Escopo desta tarefa: sem integração com backend, sem proxy e sem configuração de endpoints.

## Requisitos mínimos

- **Node.js >= 20.0.0** (recomendado usar versão LTS mais recente)
- **npm >= 10**

## Como usar localmente

No diretório `frontend`:

```bash
npm install
npm run dev
```

Depois abra `http://localhost:3000` no navegador.

## Gerar build de produção

Ainda no diretório `frontend`:

```bash
npm run build
```

## Observações de segurança

- Não commitar segredos/credenciais.
- Arquivos `.env` e `node_modules` já estão no `.gitignore`.

## Observações de fluxo

- O orchestrator da plataforma é responsável por branch/PR/publicação; este diretório inclui apenas o scaffold solicitado.
- Deploy/observability de produção **não** fazem parte deste scaffold.
