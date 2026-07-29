# VELO - LoudApi

VELO e um projeto de estudo e portfolio que combina um frontend estatico com uma API em ASP.NET Core Minimal API. A proposta visual e uma arena editorial sobre Counter-Strike 2, enquanto o backend implementa um fluxo real de usuarios com cadastro, login, JWT, rotas protegidas e persistencia com SQL Server.

O objetivo do projeto nao e ser uma copia de um produto pronto, mas mostrar evolucao pratica em C#/.NET: organizar camadas, validar entradas, proteger endpoints, trabalhar com banco de dados, escrever testes de integracao e conectar a API a uma interface real.

## Visao Rapida Para Entrevistadores

- **Backend:** ASP.NET Core (.NET 10) com Minimal API.
- **Frontend:** HTML, CSS e JavaScript sem framework, servido pelo proprio backend.
- **Banco:** SQL Server com Entity Framework Core e migrations.
- **Autenticacao:** cadastro, login, hash de senha e JWT Bearer.
- **Autorizacao:** rotas protegidas com `RequireAuthorization()` e policy `AdminOnly`.
- **Testes:** xUnit com `WebApplicationFactory`, EF InMemory para testes e testes estruturais do frontend em PowerShell.
- **Tema:** experiencia visual de CS2 com login obrigatorio antes de navegar pela pagina.

## Como Eu Explicaria Este Projeto

"Eu criei uma aplicacao full stack simples para praticar backend com .NET. O frontend e uma pagina estatica com tema de CS2, mas o login e real: o usuario se cadastra, a senha e salva com hash, o backend gera um JWT e o frontend usa esse token para manter a sessao. Eu separei a API em endpoints, services, DTOs, model e DbContext para deixar o codigo mais organizado. Tambem escrevi testes de integracao para garantir que cadastro, login, CORS e a rota `/api/auth/me` funcionam."

Essa explicacao e boa porque mostra:

- o que o projeto faz;
- quais tecnologias voce usou;
- qual problema voce resolveu;
- que voce entende o fluxo entre frontend, backend e banco;
- que voce se preocupou com teste e seguranca basica.

## Funcionalidades

- Login obrigatorio ao abrir a pagina.
- Cadastro de usuario pelo modal de `Sign up`.
- Login pelo modal de `Login`.
- Logout com `Sign out`, limpando a sessao local e recarregando a pagina.
- Nome do usuario logado exibido ao lado da marca `VELO`.
- Token JWT salvo no navegador para manter a sessao local.
- Rota `/api/auth/me` para recuperar o usuario autenticado.
- CRUD basico de usuarios no backend.
- Rotas de criacao, edicao e exclusao protegidas por autorizacao.
- Swagger disponivel em ambiente de desenvolvimento.

## Arquitetura

O projeto segue uma separacao simples de responsabilidades:

```text
frontend/
  index.html
  visual/styles/
  visual/scripts/
  tests/

src/LoudApi.Api/
  Program.cs
  Endpoints/
  Services/
  Data/
  Models/
  Dtos/
  Responses/

tests/LoudApi.Api.Tests/
  ApplicationSmokeTests.cs
  UsersApiTests.cs
```

### Fluxo Principal

```text
Frontend
  -> POST /api/auth/register
  -> POST /api/auth/login
  <- recebe JWT
  -> GET /api/auth/me com Bearer token
  <- recebe dados do usuario logado
```

### Camadas Do Backend

- **Endpoints:** recebem requests HTTP e retornam `Results`.
- **Services:** concentram regras de negocio, cadastro, login, hash de senha e geracao de token.
- **Data:** contem o `AppDbContext` e migrations do Entity Framework Core.
- **Models:** representam entidades persistidas no banco.
- **Dtos:** definem os contratos de entrada e saida da API.
- **Responses:** padronizam respostas como erros e paginacao.

## Endpoints Principais

### Auth

```http
POST /api/auth/register
POST /api/auth/login
GET  /api/auth/me
```

### Users

```http
GET    /api/users
GET    /api/users/{id}
POST   /api/users
PUT    /api/users/{id}
DELETE /api/users/{id}
```

Algumas rotas exigem autenticacao via JWT. A exclusao usa a policy `AdminOnly`.

## Requisitos

- .NET 10 SDK.
- SQL Server ou SQL Server Express.
- PowerShell para testes estruturais do frontend.
- Node.js apenas se quiser rodar os testes JavaScript existentes.

## Configuracao Local

O projeto usa SQL Server por padrao. A connection string fica em:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=ApiUsersDb;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False"
}
```

Para desenvolvimento local, configure a chave JWT fora do Git. No PowerShell:

```powershell
$env:Jwt__Key="sua-chave-local-com-tamanho-suficiente-para-hmac"
```

Essa chave nao deve ser commitada no `appsettings.json`.

## Banco De Dados

Com o SQL Server rodando, aplique as migrations:

```powershell
dotnet ef database update --project src/LoudApi.Api/LoudApi.Api.csproj
```

Se aparecer erro de SSPI ou autenticacao Windows, o problema esta na configuracao local do SQL Server/Windows Authentication, nao necessariamente no codigo da API.

## Rodar Localmente

```powershell
dotnet restore LoudApi.slnx
$env:Jwt__Key="sua-chave-local-com-tamanho-suficiente-para-hmac"
dotnet run --project src/LoudApi.Api/LoudApi.Api.csproj
```

Depois abra:

```text
http://localhost:5152
```

Swagger em desenvolvimento:

```text
http://localhost:5152/swagger
```

## Build E Testes

```powershell
dotnet build LoudApi.slnx
dotnet test tests/LoudApi.Api.Tests/LoudApi.Api.Tests.csproj
```

Testes estruturais do frontend:

```powershell
powershell -ExecutionPolicy Bypass -File frontend/tests/auth-gate-structure.tests.ps1
powershell -ExecutionPolicy Bypass -File frontend/visual/tests/home-animation.test.ps1
```

## Decisoes Tecnicas

- **Minimal API:** escolhida para manter o projeto direto e facil de entender.
- **Services separados:** evitam colocar regra de negocio diretamente nos endpoints.
- **DTOs:** impedem expor a entidade inteira, principalmente `PasswordHash`.
- **PasswordHasher:** evita salvar senha em texto puro.
- **JWT:** permite proteger rotas e identificar o usuario logado.
- **EF Core:** simplifica acesso ao SQL Server e versionamento do banco com migrations.
- **Testes de integracao:** validam a API funcionando como uma aplicacao real.

## Pontos Que Eu Ainda Melhoraria

- Trocar `localStorage` por cookie HTTP-only em um ambiente de producao.
- Criar refresh token ou estrategia melhor de expiracao de sessao.
- Melhorar validacoes com Data Annotations ou FluentValidation.
- Separar features por modulo conforme o projeto crescer.
- Criar uma area real de usuario logado, alem de apenas liberar a pagina.
- Adicionar seed de usuario admin para testar a policy `AdminOnly`.
- Configurar secrets de forma mais formal com `dotnet user-secrets`.

## Status Do Projeto

Este projeto esta em desenvolvimento e foi feito para portfolio/aprendizado. Ele ja demonstra um fluxo real de autenticacao e persistencia, mas ainda nao deve ser tratado como pronto para producao sem ajustes de seguranca, deploy, secrets e observabilidade.

---

# VELO - LoudApi (English Version)

VELO is a study and portfolio project that combines a static frontend with an ASP.NET Core Minimal API. The visual concept is a Counter-Strike 2 editorial arena, while the backend implements a real user flow with registration, login, JWT, protected routes, and SQL Server persistence.

The goal is not to present this as a finished commercial product. The goal is to show practical growth in C#/.NET: organizing layers, validating input, protecting endpoints, working with a database, writing integration tests, and connecting an API to a real interface.

## Quick Overview For Interviewers

- **Backend:** ASP.NET Core (.NET 10) with Minimal API.
- **Frontend:** HTML, CSS, and JavaScript without a framework, served by the backend.
- **Database:** SQL Server with Entity Framework Core and migrations.
- **Authentication:** user registration, login, password hashing, and JWT Bearer.
- **Authorization:** protected routes with `RequireAuthorization()` and an `AdminOnly` policy.
- **Tests:** xUnit with `WebApplicationFactory`, EF InMemory for tests, and frontend structural tests in PowerShell.
- **Theme:** CS2 visual experience with required login before navigating the page.

## How I Would Explain This Project

"I built a simple full stack application to practice backend development with .NET. The frontend is a static page with a CS2 theme, but the login flow is real: the user registers, the password is saved as a hash, the backend generates a JWT, and the frontend uses that token to keep the user session. I separated the API into endpoints, services, DTOs, models, and DbContext to keep the code organized. I also wrote integration tests to verify registration, login, CORS, and the `/api/auth/me` route."

This explanation works well because it shows:

- what the project does;
- which technologies were used;
- what problem was solved;
- that I understand the flow between frontend, backend, and database;
- that I cared about tests and basic security.

## Features

- Required login when opening the page.
- User registration through the `Sign up` modal.
- Login through the `Login` modal.
- Logout with `Sign out`, clearing the local session and reloading the page.
- Logged-in user's name displayed beside the `VELO` brand.
- JWT saved in the browser to keep the local session.
- `/api/auth/me` route to retrieve the authenticated user.
- Basic user CRUD in the backend.
- Create, update, and delete routes protected by authorization.
- Swagger available in development.

## Architecture

The project follows a simple separation of responsibilities:

```text
frontend/
  index.html
  visual/styles/
  visual/scripts/
  tests/

src/LoudApi.Api/
  Program.cs
  Endpoints/
  Services/
  Data/
  Models/
  Dtos/
  Responses/

tests/LoudApi.Api.Tests/
  ApplicationSmokeTests.cs
  UsersApiTests.cs
```

### Main Flow

```text
Frontend
  -> POST /api/auth/register
  -> POST /api/auth/login
  <- receives JWT
  -> GET /api/auth/me with Bearer token
  <- receives logged-in user data
```

### Backend Layers

- **Endpoints:** receive HTTP requests and return `Results`.
- **Services:** contain business rules, registration, login, password hashing, and token generation.
- **Data:** contains `AppDbContext` and Entity Framework Core migrations.
- **Models:** represent entities persisted in the database.
- **Dtos:** define API input and output contracts.
- **Responses:** standardize responses such as errors and pagination.

## Main Endpoints

### Auth

```http
POST /api/auth/register
POST /api/auth/login
GET  /api/auth/me
```

### Users

```http
GET    /api/users
GET    /api/users/{id}
POST   /api/users
PUT    /api/users/{id}
DELETE /api/users/{id}
```

Some routes require JWT authentication. User deletion uses the `AdminOnly` policy.

## Requirements

- .NET 10 SDK.
- SQL Server or SQL Server Express.
- PowerShell for frontend structural tests.
- Node.js only if you want to run the existing JavaScript tests.

## Local Configuration

The project uses SQL Server by default. The connection string is:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=ApiUsersDb;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False"
}
```

For local development, configure the JWT key outside Git. In PowerShell:

```powershell
$env:Jwt__Key="your-local-key-with-enough-length-for-hmac"
```

This key must not be committed to `appsettings.json`.

## Database

With SQL Server running, apply the migrations:

```powershell
dotnet ef database update --project src/LoudApi.Api/LoudApi.Api.csproj
```

If an SSPI or Windows Authentication error appears, the issue is related to the local SQL Server/Windows Authentication setup, not necessarily to the API code.

## Run Locally

```powershell
dotnet restore LoudApi.slnx
$env:Jwt__Key="your-local-key-with-enough-length-for-hmac"
dotnet run --project src/LoudApi.Api/LoudApi.Api.csproj
```

Then open:

```text
http://localhost:5152
```

Swagger in development:

```text
http://localhost:5152/swagger
```

## Build And Tests

```powershell
dotnet build LoudApi.slnx
dotnet test tests/LoudApi.Api.Tests/LoudApi.Api.Tests.csproj
```

Frontend structural tests:

```powershell
powershell -ExecutionPolicy Bypass -File frontend/tests/auth-gate-structure.tests.ps1
powershell -ExecutionPolicy Bypass -File frontend/visual/tests/home-animation.test.ps1
```

## Technical Decisions

- **Minimal API:** chosen to keep the project direct and easy to understand.
- **Separated services:** avoid placing business rules directly inside endpoints.
- **DTOs:** prevent exposing the full entity, especially `PasswordHash`.
- **PasswordHasher:** avoids storing plain text passwords.
- **JWT:** protects routes and identifies the logged-in user.
- **EF Core:** simplifies SQL Server access and database versioning with migrations.
- **Integration tests:** validate the API as a real running application.

## What I Would Improve Next

- Replace `localStorage` with HTTP-only cookies in a production environment.
- Add refresh tokens or a better session expiration strategy.
- Improve validation with Data Annotations or FluentValidation.
- Organize the backend by feature modules as the project grows.
- Create a real logged-in user area, beyond just unlocking the page.
- Add an admin seed user to test the `AdminOnly` policy.
- Configure secrets more formally with `dotnet user-secrets`.

## Project Status

This project is under development and was built for portfolio and learning purposes. It already demonstrates a real authentication and persistence flow, but it should not be treated as production-ready without security, deployment, secrets, and observability improvements.
