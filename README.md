# Notas e Produtos: microsserviços com .NET 10 e Angular 21

[![CI](https://github.com/asafeNrosa/Teste_Microservicos/actions/workflows/ci.yml/badge.svg)](https://github.com/asafeNrosa/Teste_Microservicos/actions/workflows/ci.yml)

Sistema de emissão de notas com controle de estoque, dividido em microsserviços. Você cadastra produtos, monta uma nota, fecha a nota (o estoque é baixado) e imprime o PDF.

O projeto começou como um teste técnico e passou por uma revisão completa: foram encontrados e corrigidos 23 problemas, de regra de negócio a segurança, e tudo agora roda com um comando e é verificado automaticamente a cada push.

## Telas

| Pedido | Notas |
| --- | --- |
| ![Montagem de um pedido](docs/imagens/pedido.png) | ![Lista de notas com itens](docs/imagens/notas.png) |
| **Produtos** | **Início** |
| ![Cadastro de produtos](docs/imagens/produtos.png) | ![Tela inicial](docs/imagens/inicio.png) |

As capturas foram geradas automaticamente pelo teste de interface (Playwright) com o sistema rodando no Docker. Veja também um [exemplo de nota em PDF](docs/imagens/exemplo-nota.pdf).

## Arquitetura

```mermaid
flowchart LR
    F[Front Angular<br/>:4200] -->|JWT| G[Gateway Ocelot<br/>:5000]
    G --> P[ProdutosApi]
    G --> N[NotasApi]
    G --> I[ImpressaoApi]
    N -->|valida produto<br/>baixa e repõe saldo| P
    I -->|lê a nota fechada| N
    P --- PDB[(ProdutosDb)]
    N --- NDB[(NotasDb)]
    I --- IDB[(ImpressaoDb)]
```

| Serviço | Responsabilidade |
| --- | --- |
| **Gateway** | Porta de entrada única (Ocelot). Emite o token JWT no login e roteia `/produtos`, `/notas` e `/impressao`. |
| **ProdutosApi** | Cadastro de produtos e saldo. Baixa de estoque atômica e exclusão lógica. |
| **NotasApi** | Notas e itens. Fecha a nota baixando o estoque item a item, com compensação se algo falhar. |
| **ImpressaoApi** | Gera o PDF (QuestPDF) de notas fechadas e guarda o histórico de impressões. |
| **Shared** | Código comum às APIs: autenticação JWT, erros padronizados e repasse do token entre serviços. |

Cada API tem seu próprio banco (*database per service*). Só o Gateway e o front ficam expostos; as APIs se falam pela rede interna do Docker.

## Tecnologias

**Back-end:** .NET 10, ASP.NET Core, Entity Framework Core 10, SQL Server 2022, Ocelot, JWT, QuestPDF, Swagger
**Front-end:** Angular 21 (signals, componentes standalone, lazy loading), Bootstrap 5, Bootstrap Icons
**Qualidade:** xUnit, Testcontainers (SQL Server real nos testes), Vitest, Playwright, GitHub Actions
**Infra:** Docker, Docker Compose, Nginx

## Como rodar

Pré-requisito: [Docker](https://www.docker.com/) com o Docker Compose.

```bash
cp .env.example .env      # ajuste as senhas se quiser
docker compose up --build
```

Depois de subir (a primeira vez demora alguns minutos):

- Front: http://localhost:4200, com o usuário e a senha definidos no `.env` (padrão `admin` / `admin123`)
- Gateway: http://localhost:5000

O banco é criado e as migrations são aplicadas automaticamente na inicialização.

### Desenvolvimento local (sem Docker nas APIs)

```bash
docker compose up -d sqlserver               # só o banco
dotnet run --project backend/ProdutosApi     # porta 5159 (Swagger em /swagger)
dotnet run --project backend/NotasApi        # porta 5019
dotnet run --project backend/ImpressaoApi    # porta 5191
dotnet run --project backend/Gateway         # porta 5000
cd frontend && npm install && npm start      # porta 4200
```

Em desenvolvimento, as connection strings, a chave JWT e o usuário vêm do `appsettings.Development.json` de cada projeto, com valores próprios para desenvolvimento. Em produção, tudo vem de variáveis de ambiente.

## Testes

| Camada | Comando | O que cobre |
| --- | --- | --- |
| Back-end | `cd backend && dotnet test` | 28 testes de integração com SQL Server real em container: concorrência na baixa de estoque, fechamento com compensação, numeração por SEQUENCE, validação, autenticação |
| Front-end | `cd frontend && npm test` | Interceptadores (token e erros), guarda de rota, serviços HTTP |
| Sistema completo | `bash e2e/api.sh` e `cd e2e && npm install && node ui.mjs` | Com o `docker compose up` rodando: o fluxo inteiro pela API e pela interface no navegador |

O GitHub Actions roda tudo isso a cada push: build, testes, auditoria de pacotes com vulnerabilidade conhecida e o sistema completo subindo no Docker Compose.

## Endpoints (via Gateway)

| Método | Rota | Descrição |
| --- | --- | --- |
| POST | `/auth/login` | Retorna o token JWT |
| GET, POST | `/produtos` | Lista e cadastra produtos |
| GET, PUT, DELETE | `/produtos/{id}` | Consulta, edita e exclui (exclusão lógica, somente Admin) |
| PUT | `/produtos/{id}/baixar-saldo` e `/repor-saldo` | Movimentação de estoque (usada pela NotasApi) |
| GET, POST | `/notas` | Lista e cria notas |
| GET | `/notas/{id}` | Consulta uma nota |
| PUT | `/notas/{id}/adicionar-item` | Inclui produto (soma se já estiver na nota) |
| DELETE | `/notas/{id}/itens/{itemId}` | Remove item de nota aberta |
| POST | `/notas/{id}/fechar` | Fecha a nota e baixa o estoque |
| GET | `/impressao/{notaId}/pdf` | PDF da nota fechada (pode reimprimir) |
| GET | `/impressao` | Histórico de impressões |

Os erros seguem o padrão **ProblemDetails** (RFC 9457), com mensagens em português que o front exibe direto.

## Decisões técnicas

Os pontos que mais aprendi corrigindo:

- **Fechar a nota envolve dois bancos.** Não existe transação que cubra os dois. A nota é marcada como fechada com um `UPDATE` condicional (o que impede fechar duas vezes ao mesmo tempo), o estoque é baixado item a item e, se algum item falhar, o que já foi baixado é devolvido (compensação) e a nota volta a ficar aberta.
- **Baixa de estoque atômica.** `UPDATE ... SET Saldo = Saldo - @qtd WHERE Id = @id AND Saldo >= @qtd`: duas vendas simultâneas nunca consomem o mesmo saldo. Há um teste que dispara 5 baixas em paralelo para provar isso.
- **Imprimir não altera nada.** Antes, um `GET` de impressão fechava a nota e baixava o estoque. Agora fechar é um `POST` próprio, e a impressão só lê a nota fechada, então reimprimir é seguro.
- **A nota guarda um retrato do produto.** O item salva `ProdutoId`, código e descrição do momento da venda. A nota fiscal não muda se o produto for editado ou excluído depois.
- **Número da nota por SEQUENCE do SQL Server**, em vez de "maior número + 1", que gerava números repetidos com requisições simultâneas.
- **Mapeamento explícito no lugar do AutoMapper.** A causa do bug principal (o estoque nunca baixava) era um campo que o AutoMapper deixava em 0 sem avisar. A versão usada também tinha vulnerabilidades conhecidas.
- **Segurança:** JWT emitido pelo Gateway e validado em cada API (defesa em profundidade), segredos fora do código, validação de entrada nos DTOs, DTOs separados de entrada e saída (evitam *overposting*) e erros sem detalhes internos.

## Limitações conhecidas

- A compensação é síncrona: se o serviço de produtos cair no meio de uma compensação, o caso é registrado em log como inconsistência. Em produção, o próximo passo seria mensageria com o padrão *outbox*.
- Há um único usuário, definido por configuração. Um cadastro de usuários com senha em hash seria o próximo passo.
- O token fica no `sessionStorage` do navegador. Em produção, um cookie `httpOnly` é mais seguro.

## Autor

**Asafe Nogueira Rosa**, estudante de Análise e Desenvolvimento de Sistemas, focado em desenvolvimento back-end com .NET.
[GitHub](https://github.com/asafeNrosa)
