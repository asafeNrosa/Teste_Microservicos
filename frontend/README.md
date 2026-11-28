# Front-end (Angular 21)

Instruções completas no [README principal](../README.md).

```bash
npm install
npm start        # http://localhost:4200 (espera o Gateway em http://localhost:5000)
npm test         # testes unitários (Vitest)
npm run build    # build de produção em dist/
```

Estrutura:

- `src/app/core`: modelos, serviços HTTP, autenticação, interceptadores e guarda de rota
- `src/app/pages`: telas (login, início, produtos, pedido, notas), carregadas sob demanda
- `src/app/shared`: componentes reutilizáveis (avisos)
