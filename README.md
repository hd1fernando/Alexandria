# Alexandria

API REST para uma livraria virtual, desenvolvida em **.NET 10 (ASP.NET Core)** com **PostgreSQL 16**, **Entity Framework Core**, **FluentMigrator** e **Docker**.

> O projeto usa .NET 10 (LTS), pois o SDK 11 ainda não está disponível.

## Stack

- **.NET 10 / ASP.NET Core** — Web API
- **PostgreSQL 16** — Banco de dados
- **Entity Framework Core + Npgsql** — ORM e acesso a dados
- **FluentMigrator** — Controle de migrations
- **Swashbuckle (Swagger/OpenAPI)** — Documentação da API
- **xUnit + Testcontainers** — Testes de integração
- **Docker / Docker Compose** — Ambiente containerizado

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/) com Docker Compose (para API containerizada e testes de integração)

## Estrutura do projeto

```
Alexandria/
├── src/
│   └── Alexandria/
│       ├── Controllers/          # Endpoints HTTP
│       ├── Services/             # Lógica de negócio (ex.: Services/Authors)
│       ├── Data/
│       │   ├── Entities/         # Entidades
│       │   ├── Mappers/          # Mapeamentos EF Core (IEntityTypeConfiguration)
│       │   ├── Repositories/     # Repositórios
│       │   └── AlexandriaDbContext.cs
│       ├── Migrations/           # Migrations FluentMigrator
│       ├── Models/               # DTOs e ApiResponse<T>
│       ├── Configuration/        # Configuração de banco
│       ├── Extensions/
│       ├── Middleware/           # Tratamento global de exceções
│       └── Program.cs
├── tests/
│   └── integration/
│       └── Alexandria.IntegrationTest/
├── Dockerfile
├── docker-compose.yml
├── Directory.Build.props
├── .editorconfig
└── AGENTS.md
```

## Como rodar com Docker

```bash
docker compose up -d --build
```

A API ficará disponível em `http://localhost:8080`:

- Swagger UI: `http://localhost:8080/swagger`
- Health check: `http://localhost:8080/health`
- Endpoint raiz: `http://localhost:8080/`

Comandos úteis:

```bash
docker compose logs -f api
docker compose down
```

## Como rodar localmente

1. Suba o PostgreSQL do compose (ou um PostgreSQL local acessível em `localhost:5432`):

```bash
docker compose up -d postgres
```

2. Execute a API:

```bash
dotnet run --project src/Alexandria
```

Em `appsettings.Development.json` a conexão padrão aponta para `localhost` e as migrations são executadas no startup.

## Configuração

Variáveis de ambiente usadas no `docker-compose.yml`:

| Variável | Descrição | Exemplo |
|----------|-----------|---------|
| `ASPNETCORE_ENVIRONMENT` | Ambiente da aplicação | `Development` |
| `ASPNETCORE_URLS` | URL de escuta | `http://+:8080` |
| `POSTGRES_HOST` | Host do PostgreSQL | `postgres` |
| `POSTGRES_DB` | Nome do banco | `alexandria` |
| `POSTGRES_USER` | Usuário do banco | `alexandria_user` |
| `POSTGRES_PASSWORD` | Senha do banco | `alexandria_pass` |
| `ConnectionStrings__DefaultConnection` | Connection string completa | `Host=postgres;Database=alexandria;Username=alexandria_user;Password=alexandria_pass` |
| `Database__RunMigrationsOnStartup` | Executa migrations no startup | `true` |

Também é possível usar placeholders `${VAR}` na connection string em `appsettings.json`, substituídos por `DatabaseConfig.GetConnectionString`.

## Migrations

As migrations são gerenciadas pelo **FluentMigrator** e executadas automaticamente quando `Database:RunMigrationsOnStartup` está habilitado (padrão em Development).

Cada migration usa um timestamp UTC de 14 dígitos (`date -u +%Y%m%d%H%M%S`) como versão e no nome do arquivo, além de uma descrição em português no atributo `[Migration(versao, "descrição")]`.

Migrations atuais:

| Versão | Classe | Descrição |
|--------|--------|-----------|
| `20261218201835` | `InitialSetup` | Cria a tabela `MigrationLog` |
| `20261218201836` | `CreateAuthorsTable` | Cria a tabela `Authors` |

## Endpoints

### `GET /`

Retorna informações básicas da API.

```json
{
  "name": "Alexandria API",
  "version": "1.0.0",
  "timestamp": "2026-12-18T19:37:25.6024676Z"
}
```

### `GET /health`

Retorna o status de saúde da aplicação.

```json
{
  "status": "healthy",
  "timestamp": "2026-12-18T19:37:25.6131722Z"
}
```

### `POST /api/authors`

Cria um novo autor.

**Request:**

```json
{
  "name": "Clarice Lispector",
  "email": "clarice@example.com",
  "description": "Escritora brasileira."
}
```

**Validações:**

- `name`: obrigatório
- `email`: obrigatório e em formato válido
- `description`: obrigatório e com no máximo 400 caracteres

**Resposta de sucesso (`200 OK`):**

```json
{
  "success": true,
  "data": {
    "id": 1,
    "name": "Clarice Lispector",
    "email": "clarice@example.com",
    "description": "Escritora brasileira.",
    "registeredAt": "2026-12-18T19:47:15.349472+00:00"
  },
  "message": "Author created successfully",
  "timestamp": "2026-12-18T19:47:15.838095Z"
}
```

**Erro de validação (`400 Bad Request`):**

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Email": ["Email must be in a valid format"]
  }
}
```

## Testes

Os testes de integração usam **xUnit**, `WebApplicationFactory<Program>` e **Testcontainers.PostgreSql** (container PostgreSQL 16 isolado por execução). É necessário ter Docker em execução.

```bash
# Todos os testes
dotnet test Alexandria.sln

# Com detalhes
dotnet test --verbosity normal

# Apenas uma classe
dotnet test --filter "FullyQualifiedName~AuthorTest"

# Verificar formatação/estilo
dotnet format Alexandria.sln --verify-no-changes
```

## Convenções e contribuição

As regras de arquitetura, código, testes, Docker e commits estão documentadas em [AGENTS.md](AGENTS.md).
