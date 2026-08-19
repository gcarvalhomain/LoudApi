# VELO / LoudApi

API de autenticação e gestão de utilizadores em C#/.NET, integrada a uma interface web estática.

O projeto foi criado para praticar desenvolvimento backend com ASP.NET Core Minimal APIs, autenticação JWT, autorização baseada em roles, persistência com Entity Framework Core e testes de integração.

> **Nota sobre o frontend:** o conceito visual e a implementação da interface tiveram apoio de ferramentas de IA. Minha contribuição concentrou-se no backend, na adaptação da API de utilizadores, na integração entre interface e API, na autenticação, na persistência e nos testes.

## Visão geral

O frontend representa uma página editorial sobre Counter-Strike 2 e funciona como interface para demonstrar fluxos reais de utilizadores:

- registo de utilizador;
- início e encerramento de sessão;
- identificação do utilizador autenticado;
- autenticação com JWT armazenado em cookie HttpOnly;
- autorização de operações administrativas;
- persistência de dados em SQL Server;
- tratamento de erros e validação de entradas.

O frontend é servido como conteúdo estático pela própria aplicação ASP.NET Core. As chamadas são realizadas para endpoints relativos, como `/api/auth/login` e `/api/auth/me`.

## Tecnologias

### Backend

- C# e .NET 10;
- ASP.NET Core Minimal APIs;
- Entity Framework Core;
- SQL Server;
- JWT Bearer;
- autorização baseada em roles;
- Swagger e OpenAPI.

### Qualidade

- xUnit;
- `WebApplicationFactory`;
- EF Core InMemory nos testes;
- testes de integração dos fluxos de autenticação e autorização.

## Arquitetura

```mermaid
flowchart TD
    A[Frontend estático] --> B[ASP.NET Core Minimal API]
    B --> C[Entity Framework Core]
    C --> D[SQL Server]
```

O backend está organizado por responsabilidades:

```text
src/LoudApi.Api/
  Data/          DbContext e migrations
  Dtos/          Contratos de entrada e saída
  Endpoints/     Rotas de autenticação e utilizadores
  Models/        Entidades persistidas
  Responses/     Respostas padronizadas
  Services/      Regras de negócio e acesso a dados

frontend/
  index.html
  market.html
  teams.html
  tournament.html
  visual/        Estilos, scripts e recursos visuais
  tests/         Testes estruturais da interface

tests/LoudApi.Api.Tests/
  ApplicationSmokeTests.cs
  UsersApiTests.cs
```

## Fluxo de autenticação

```mermaid
sequenceDiagram
    participant U as Utilizador
    participant F as Interface web
    participant A as API
    participant D as SQL Server
    U->>F: Registo ou login
    F->>A: Pedido HTTP
    A->>D: Valida ou persiste dados
    D-->>A: Resultado
    A-->>F: Cookie HttpOnly e resposta
    F->>A: GET /api/auth/me
    A-->>F: Utilizador autenticado
```

No login, a API gera um JWT e envia o token num cookie HttpOnly. O navegador utiliza esse cookie nas chamadas seguintes sem expor o token diretamente ao JavaScript da página.

## Endpoints principais

### Autenticação

| Método | Endpoint | Descrição | Autorização |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Regista um utilizador | Pública |
| `POST` | `/api/auth/login` | Autentica e cria a sessão | Pública |
| `POST` | `/api/auth/logout` | Encerra a sessão | Pública |
| `GET` | `/api/auth/me` | Obtém o utilizador autenticado | Autenticado |

### Utilizadores

| Método | Endpoint | Descrição | Autorização |
| --- | --- | --- | --- |
| `GET` | `/api/users` | Lista utilizadores com paginação, pesquisa e ordenação | Admin |
| `GET` | `/api/users/{id}` | Obtém um utilizador pelo ID | Admin |
| `POST` | `/api/users` | Cria um utilizador | Admin |
| `PUT` | `/api/users/{id}` | Atualiza um utilizador | Admin |
| `DELETE` | `/api/users/{id}` | Remove um utilizador | Admin |

## Funcionalidades implementadas

- hash seguro de palavra-passe com `PasswordHasher`;
- geração e validação de JWT;
- sessão por cookie HttpOnly;
- policy `AdminOnly` para operações administrativas;
- CRUD de utilizadores;
- paginação com limite máximo por página;
- pesquisa e ordenação de utilizadores;
- validação de entradas;
- prevenção de e-mails duplicados;
- respostas HTTP padronizadas;
- resposta `503 Service Unavailable` quando a base de dados não está disponível;
- CORS configurável;
- Swagger disponível em ambiente de desenvolvimento.

## Requisitos

- .NET 10 SDK;
- SQL Server ou SQL Server Express;
- Entity Framework Core CLI para aplicar migrations.

## Configuração local

### 1. Clonar o repositório

```bash
git clone https://github.com/gcarvalhomain/LoudApi.git
cd LoudApi
```

### 2. Restaurar as dependências

```bash
dotnet restore LoudApi.slnx
```

### 3. Configurar a chave JWT

Não grave a chave JWT no `appsettings.json`. Para desenvolvimento local, utilize User Secrets:

```bash
dotnet user-secrets set "Jwt:Key" "uma-chave-local-segura-com-pelo-menos-32-caracteres" --project src/LoudApi.Api/LoudApi.Api.csproj
```

### 4. Configurar a base de dados

Por padrão, o projeto utiliza SQL Server Express:

```text
Server=localhost\SQLEXPRESS;Database=ApiUsersDb;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False
```

Se necessário, altere `ConnectionStrings:DefaultConnection` com User Secrets ou configuração de ambiente.

### 5. Aplicar as migrations

Caso ainda não tenha a ferramenta do Entity Framework:

```bash
dotnet tool install --global dotnet-ef
```

Depois, atualize a base de dados:

```bash
dotnet ef database update --project src/LoudApi.Api/LoudApi.Api.csproj
```

### 6. Executar a aplicação

```bash
dotnet run --project src/LoudApi.Api/LoudApi.Api.csproj
```

A interface fica disponível em:

```text
http://localhost:5152
```

O Swagger fica disponível em desenvolvimento:

```text
http://localhost:5152/swagger
```

## Build e testes

Executar o build da solução:

```bash
dotnet build LoudApi.slnx
```

Executar os testes de integração:

```bash
dotnet test tests/LoudApi.Api.Tests/LoudApi.Api.Tests.csproj
```

Os testes verificam, entre outros comportamentos:

- disponibilidade da página inicial;
- registo e normalização de utilizadores;
- proteção do `PasswordHash` nas respostas;
- rejeição de e-mails duplicados;
- tratamento de indisponibilidade da base de dados;
- configuração de CORS;
- criação e utilização do cookie HttpOnly;
- proteção das rotas administrativas;
- validação das configurações JWT.

## Decisões técnicas

- **Minimal APIs:** mantêm os endpoints diretos e adequados ao tamanho do projeto.
- **DTOs:** evitam expor entidades e dados sensíveis nas respostas.
- **Services:** concentram autenticação, regras de negócio e acesso a dados.
- **Cookie HttpOnly:** reduz a exposição do token ao JavaScript da página.
- **Policy AdminOnly:** centraliza a autorização das operações administrativas.
- **Testes de integração:** validam a API em funcionamento, não apenas métodos isolados.

## Limitações e próximos passos

Este é um projeto de estudo e portfólio. Ainda não deve ser tratado como uma aplicação pronta para produção.

Melhorias planeadas:

- ampliar as validações de entrada;
- implementar uma estratégia de refresh token;
- adicionar observabilidade e logs estruturados;
- configurar CI/CD;
- publicar a aplicação num ambiente de demonstração;
- criar uma gestão inicial segura para o utilizador administrador.

## Licença

Distribuído sob a licença MIT. Consulte o arquivo `LICENSE` para mais informações.
