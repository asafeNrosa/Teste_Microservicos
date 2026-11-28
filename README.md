# Notas e Produtos: microsserviços com .NET 10 e Angular 21

[![CI](https://github.com/asafeNrosa/Teste_Microservicos/actions/workflows/ci.yml/badge.svg)](https://github.com/asafeNrosa/Teste_Microservicos/actions/workflows/ci.yml)

Sistema de emissão de notas com controle de estoque, dividido em microsserviços. Você cadastra produtos, monta uma nota, fecha a nota (o estoque é baixado) e imprime o PDF.

O projeto nasceu como um teste técnico e depois passou por uma revisão completa: foram encontrados e corrigidos 23 problemas, de regra de negócio a segurança. Hoje ele sobe com um único comando e é testado automaticamente a cada alteração.

---

## Testar em 5 minutos

Você só precisa do **[Docker Desktop](https://www.docker.com/products/docker-desktop/)** instalado e aberto. Não é preciso instalar .NET, Node nem SQL Server.

**1. Baixe o projeto**

```bash
git clone https://github.com/asafeNrosa/Teste_Microservicos.git
cd Teste_Microservicos
```

**2. Crie o arquivo de configuração** (os valores padrão já funcionam)

```bash
cp .env.example .env        # Linux, Mac ou Git Bash
copy .env.example .env      # Windows (Prompt de Comando)
```

**3. Suba o sistema**

```bash
docker compose up --build
```

Na primeira vez leva alguns minutos: o Docker baixa o SQL Server e compila os serviços. O banco é criado sozinho.

**4. Abra http://localhost:4200** e entre com:

| Usuário | Senha |
| --- | --- |
| `admin` | `admin123` |

**5. Roteiro sugerido (cerca de 2 minutos)**

1. **Produtos:** cadastre dois produtos, por exemplo um com saldo 10 e outro com saldo 3.
2. **Pedido:** clique em *Nova nota* e inclua os dois produtos. Tente colocar uma quantidade maior que o saldo e veja que o sistema bloqueia.
3. Clique em **Fechar nota**.
4. **Notas:** clique em *Imprimir PDF* para baixar a nota. Pode imprimir quantas vezes quiser.
5. Volte em **Produtos** e confira que o estoque baixou.

Para encerrar, use `Ctrl + C` no terminal, ou `docker compose down`. Para apagar também os dados, use `docker compose down -v`.

<details>
<summary>Deu algum problema?</summary>

- **"port is already allocated":** outro programa já usa a porta 1433, 5000 ou 4200. No Windows, a 1433 costuma ser um SQL Server instalado: pare o serviço dele ou troque `"1433:1433"` por `"1434:1433"` no `docker-compose.yml`.
- **"Não foi possível conectar ao servidor" na tela de login:** os serviços ainda estão iniciando. Aguarde uns 30 segundos e tente de novo.
- **Testar só a API, sem o front:** o Gateway fica em http://localhost:5000. Faça `POST /auth/login` com `{"username":"admin","password":"admin123"}` e use o token retornado no cabeçalho `Authorization: Bearer <token>`.

</details>

---

## Telas

| Pedido | Notas |
| --- | --- |
| ![Montagem de um pedido](docs/imagens/pedido.png) | ![Lista de notas com itens](docs/imagens/notas.png) |
| **Produtos** | **Início** |
| ![Cadastro de produtos](docs/imagens/produtos.png) | ![Tela inicial](docs/imagens/inicio.png) |

As capturas foram geradas automaticamente pelo teste de interface (Playwright), com o sistema rodando no Docker. Veja também um [exemplo de nota em PDF](docs/imagens/exemplo-nota.pdf).

---

## Como o projeto foi feito

### Versão original (abril de 2026)

Desenvolvi a primeira versão como um teste técnico: uma API de produtos, uma de notas e uma de impressão em ASP.NET Core, um Gateway com Ocelot e um front em Angular. Ela atendia ao "caminho feliz", mas tinha limitações que eu ainda não sabia enxergar:

- rodava só no Windows, com SQL Server Express e autenticação do Windows;
- não exigia login (o código de autenticação existia, mas estava desligado);
- não tinha testes automatizados que funcionassem;
- e, como a revisão mostrou, a regra principal estava quebrada: **fechar uma nota não baixava o estoque.**

### Revisão (novembro de 2026)

Com apoio de IA (Claude) na análise e na implementação, a revisão seguiu quatro etapas:

1. **Análise:** li o código de todos os serviços e rodei o front no navegador. O resultado foi um relatório com 23 problemas, cada um com a evidência.
2. **Plano de correção:** montei um guia passo a passo, com o porquê de cada mudança, para estudar e conseguir explicar cada decisão.
3. **Reconstrução:** corrigi back-end, front-end e infraestrutura, mantendo a arquitetura original de microsserviços.
4. **Verificação contínua:** a cada push, o GitHub Actions compila tudo, roda os testes e sobe o sistema completo no Docker para testar o fluxo de ponta a ponta.

## O que foi alterado e por quê

### Regra de negócio

| Problema na versão original | O que foi feito | Por quê |
| --- | --- | --- |
| Fechar a nota não baixava o estoque: o item não guardava o `ProdutoId`, e o AutoMapper o deixava em 0 sem avisar | O item passou a guardar o `ProdutoId`, e o AutoMapper foi trocado por mapeamento escrito à mão | Um campo esquecido no mapeamento manual fica visível no código e é coberto por teste. A versão do AutoMapper também tinha vulnerabilidades conhecidas |
| O PDF saía sem a descrição dos produtos | O item guarda o código e a descrição do momento da venda | Nota fiscal é documento histórico: não pode mudar se o produto for editado ou excluído depois |
| Um `GET` de impressão fechava a nota e baixava o estoque; reimprimir dava erro | Fechar virou `POST /notas/{id}/fechar`; a impressão só lê a nota | Pelo padrão HTTP, `GET` não deve alterar dados. Agora reimprimir é seguro |
| Se a baixa de um item falhasse no meio, o estoque ficava inconsistente | Compensação: o que já foi baixado é devolvido e a nota volta a ficar aberta | A operação envolve dois bancos, e não existe uma transação única que cubra os dois |
| Dava para incluir item em nota fechada, repetir produto e passar do saldo somando linhas | Regras de inclusão no servidor: só nota aberta, produto repetido soma na mesma linha, saldo conferido pelo total | Regra de negócio precisa estar no back-end, onde não dá para burlar |

### Dados e concorrência

| Problema na versão original | O que foi feito | Por quê |
| --- | --- | --- |
| Duas vendas simultâneas podiam consumir o mesmo saldo | Baixa atômica: `UPDATE ... WHERE Saldo >= @qtd` | O banco confere e subtrai num único comando. Um teste dispara 5 baixas em paralelo para provar |
| O número da nota era "maior + 1", e repetia com acessos simultâneos | `SEQUENCE` do SQL Server | O banco garante um número único sem corrida entre requisições |
| A mesma nota podia ser fechada duas vezes ao mesmo tempo | O fechamento começa com um `UPDATE` condicional (só se estiver aberta) | Só uma requisição consegue "reservar" o fechamento |
| Excluir produto apagava o registro | Exclusão lógica (campo `Ativo`) com filtro global | Notas antigas continuam íntegras, e o código pode ser reutilizado |
| Produto novo ficava com data `0001-01-01`; o cliente podia enviar `Id` e datas | DTOs separados de entrada e saída | O cliente não decide campos que são do servidor (evita *overposting*) |

### Segurança e qualidade

| Problema na versão original | O que foi feito | Por quê |
| --- | --- | --- |
| Nenhuma rota exigia login; usuário e senha `123456` estavam no código | JWT emitido pelo Gateway e validado em cada API; segredos em variáveis de ambiente | Defesa em profundidade: cada API se protege, mesmo se acessada sem passar pelo Gateway |
| Sem validação: quantidade zero ou negativa, saldo negativo, qualquer texto como status | Validação nos DTOs, status como `enum`, restrição de saldo no banco | Dados ruins são barrados na entrada, com mensagens claras |
| Erros devolviam mensagens internas do servidor ao cliente | Tratador global com **ProblemDetails** (RFC 9457) | O cliente recebe uma mensagem útil; o detalhe técnico fica só no log |
| Pacotes com vulnerabilidade conhecida, e muitos pacotes sem uso | Pacotes atualizados e limpos; o CI falha se surgir pacote vulnerável | Menos superfície de ataque e build mais rápido |
| Rodava só no Windows com SQL Express | Docker Compose com SQL Server, APIs, Gateway e front | Qualquer pessoa sobe o projeto com um comando |
| Sem testes automatizados que funcionassem | 28 testes de integração com SQL Server real (Testcontainers), testes do Angular e testes ponta a ponta com Playwright no GitHub Actions | O bug principal passou despercebido justamente por falta de teste |

### Front-end

| Problema na versão original | O que foi feito |
| --- | --- |
| Tabela de produtos com colunas desalinhadas, formulário sem modal, exclusão sem confirmação | Telas refeitas com modal, validação e confirmação |
| Erros silenciosos ou mensagem genérica ("Erro interno") | Interceptador que mostra a mensagem enviada pelo back-end |
| Sem login | Tela de login, token anexado automaticamente e rotas protegidas |
| Cada visita ao pedido criava uma nota vazia; não dava para ver os itens nem fechar a nota | Pedido continua a nota aberta, mostra os itens e o saldo disponível e tem o botão *Fechar nota* |
| Ícones não apareciam, código morto e tipos `any` | Bootstrap Icons instalado, código limpo e tipado, telas carregadas sob demanda |

---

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

Cada API tem o próprio banco (*database per service*). Só o Gateway e o front ficam expostos; as APIs se comunicam pela rede interna do Docker.

## Tecnologias

**Back-end:** .NET 10, ASP.NET Core, Entity Framework Core 10, SQL Server 2022, Ocelot, JWT, QuestPDF, Swagger
**Front-end:** Angular 21 (signals, componentes standalone, lazy loading), Bootstrap 5, Bootstrap Icons
**Qualidade:** xUnit, Testcontainers, Vitest, Playwright, GitHub Actions
**Infra:** Docker, Docker Compose, Nginx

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

## Testes

| Camada | Comando | O que cobre |
| --- | --- | --- |
| Back-end | `cd backend && dotnet test` | 28 testes de integração com SQL Server real em container: concorrência, compensação, numeração, validação e autenticação |
| Front-end | `cd frontend && npm test` | Interceptadores (token e erros), guarda de rota e serviços HTTP |
| Sistema completo | `bash e2e/api.sh` e `cd e2e && npm install && node ui.mjs` | Com o `docker compose up` rodando: o fluxo inteiro pela API e pela interface no navegador |

## Desenvolvimento local (sem Docker nas APIs)

Requer o SDK do .NET 10 e o Node 22.

```bash
docker compose up -d sqlserver               # só o banco
dotnet run --project backend/ProdutosApi     # porta 5159 (Swagger em /swagger)
dotnet run --project backend/NotasApi        # porta 5019
dotnet run --project backend/ImpressaoApi    # porta 5191
dotnet run --project backend/Gateway         # porta 5000
cd frontend && npm install && npm start      # porta 4200
```

Em desenvolvimento, as connection strings, a chave JWT e o usuário vêm do `appsettings.Development.json` de cada projeto, com valores próprios para desenvolvimento. No Docker e em produção, tudo vem de variáveis de ambiente.

## Limitações conhecidas e próximos passos

- A compensação é síncrona. Se o serviço de produtos cair durante uma compensação, o caso fica registrado em log como inconsistência. O próximo passo seria mensageria com o padrão *outbox*.
- Existe um único usuário, definido por configuração. O próximo passo seria um cadastro de usuários com senha em hash.
- O token fica no `sessionStorage` do navegador. Em produção, um cookie `httpOnly` é mais seguro.

## Autor

**Asafe Nogueira Rosa**, estudante de Análise e Desenvolvimento de Sistemas, em transição de carreira para o desenvolvimento back-end com .NET.
[GitHub](https://github.com/asafeNrosa)
