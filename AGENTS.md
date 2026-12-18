# AGENTS.md — Guia de desenvolvimento da Alexandria

## Visão geral

Alexandria é uma API REST para uma livraria virtual, construída em **.NET 10 (LTS)** com **ASP.NET Core**, **PostgreSQL 16**, **Entity Framework Core + Npgsql**, **FluentMigrator**, **Swashbuckle (OpenAPI/Swagger)** e **Docker (Alpine)**.

> Nota: as specs originais em `.kiro/specs/alexandria-api/` mencionam .NET 11, mas o SDK 11 ainda não está disponível. O projeto usa `net10.0`.

## Comandos essenciais

```bash
# Restaurar dependências
dotnet restore Alexandria.sln

# Compilar
dotnet build Alexandria.sln

# Verificar formatação e estilo sem alterar arquivos
dotnet format Alexandria.sln --verify-no-changes

# Rodar todos os testes (requer Docker)
dotnet test Alexandria.sln

# Rodar testes com detalhes
dotnet test --verbosity normal

# Rodar apenas uma classe/método de teste
dotnet test --filter "FullyQualifiedName~AuthorTest"
dotnet test --filter "FullyQualifiedName~AuthorTest.Create_WithValidData_ShouldReturnOkAndPersistAuthor"

# Rodar API localmente
dotnet run --project src/Alexandria

# Docker
docker compose up -d --build
docker compose logs -f api
docker compose down
```

Em desenvolvimento, a API fica em `http://localhost:8080` e o Swagger em `/swagger`.

## Estrutura do projeto

```
Alexandria.sln
Directory.Build.props
Dockerfile
docker-compose.yml
src/
└── Alexandria/
    ├── Controllers/          # Endpoints HTTP
    ├── Services/
    │   └── Authors/          # Interfaces e implementações de serviços
    ├── Data/
    │   ├── Entities/         # Entidades de domínio/persistência
    │   ├── Mappers/          # Mapeamentos EF Core (IEntityTypeConfiguration)
    │   ├── Repositories/     # Interfaces e implementações de repositórios
    │   └── AlexandriaDbContext.cs
    ├── Migrations/           # Migrations FluentMigrator
    ├── Models/               # DTOs de request/response e ApiResponse<T>
    ├── Configuration/        # Configurações (ex.: DatabaseConfig)
    ├── Extensions/           # Extension methods
    ├── Middleware/           # Middlewares (ex.: ExceptionHandlingMiddleware)
    ├── Properties/
    ├── Program.cs
    └── appsettings*.json
tests/
└── integration/
    └── Alexandria.IntegrationTest/
        ├── Configurations/
        └── Controllers/
```

## Regras de arquitetura por camada

### Controllers
- Um controller por recurso (`AuthorController`, futuramente `BookController`, `CategoryController`).
- Usar `[ApiController]`, `[Route("api/<recurso-plural>")]` e `ControllerBase`.
- Endpoints assíncronos com `CancellationToken`.
- Não conter lógica de negócio nem acesso direto ao `DbContext`.
- Retornar `IActionResult`/`ActionResult` e envelopes com `ApiResponse<T>`.
- `POST` de criação retorna `200 OK` conforme requisitos das issues; validações inválidas retornam `400` automaticamente via DataAnnotations.

### Models (DTOs)
- DTOs de entrada/saída ficam em `Models/`; não expor entidades do domínio na API.
- Validações de entrada com DataAnnotations: `[Required]`, `[EmailAddress]`, `[MaxLength]` etc., com `ErrorMessage` descritiva.
- Não duplicar regras de negócio no controller; validações de formato/obrigatoriedade ficam no DTO.

### Services
- Uma pasta por recurso em `Services/<Recurso>/`, com interface `I<Recurso>Service` e implementação `<Recurso>Service`.
- Concentrar lógica de negócio e orquestração.
- Gerar timestamps em UTC (`DateTimeOffset.UtcNow`).
- Registrar dependências no container DI em `Program.cs`.

### Data
- Entidades em `Data/Entities/`.
- Interfaces `I<Recurso>Repository` e implementações em `Data/Repositories/`.
- Acesso a dados somente via repositórios, com métodos assíncronos e `CancellationToken`.
- Identificadores no PostgreSQL mantêm PascalCase entre aspas (ex.: tabela `"Authors"`, colunas `"Id"`, `"Name"`).
- Timestamps UTC devem usar `timestamp with time zone` (`timestamptz`) no banco e `DateTimeOffset` no código.

### Mappers
- Cada entidade deve ter um mapper próprio em `Data/Mappers/<Entidade>Mapper.cs` (ex.: `AuthorMapper.cs`).
- Os mappers devem implementar `IEntityTypeConfiguration<T>` e configurar o modelo em `Configure(EntityTypeBuilder<T> builder)`.
- Configurar explicitamente no mapper tabela, chave, propriedades, obrigatoriedade, tamanhos e tipos; não colocar mapeamentos inline no `AlexandriaDbContext`.
- `AlexandriaDbContext` não deve declarar `DbSet<T>`; em `OnModelCreating`, deve apenas chamar `modelBuilder.ApplyConfigurationsFromAssembly(typeof(AlexandriaDbContext).Assembly)` para descobrir os mappers do assembly.
- Repositórios devem acessar entidades via `_dbContext.Set<T>()`.

### Migrations
- Usar **somente FluentMigrator** (não usar EF Core Migrations).
- Antes de criar uma migration, capturar o timestamp UTC atual do sistema via bash:
  ```bash
  date -u +%Y%m%d%H%M%S
  ```
- Usar exatamente o valor capturado (14 dígitos) no nome do arquivo e no primeiro argumento de `[Migration]`: `Migrations/YYYYMMDDHHMMSS_Descricao.cs`.
- O segundo argumento de `[Migration]` é obrigatório e deve conter, em português, a descrição do que a migration faz:
  ```csharp
  [Migration(20261218201835, "Cria a tabela MigrationLog")]
  public class InitialSetup : Migration
  ```
- Nunca reutilizar o timestamp de exemplo; gerar um novo via bash para cada migration.
- Sempre implementar `Up()` e `Down()`.
- Manter nomes de tabelas/colunas/tipos alinhados ao mapeamento do `AlexandriaDbContext`.
- Não editar migrations já aplicadas; criar uma nova migration. Exceção apenas para renumeração explícita acordada em fase inicial, seguida de recriação dos bancos locais.
- Execução automática no startup é controlada por `Database:RunMigrationsOnStartup` (habilitada em `appsettings.Development.json`).

### Configuration, Extensions e Middleware
- `Configuration/` centraliza configuração de infraestrutura (ex.: `DatabaseConfig`).
- `DatabaseConfig.GetConnectionString` substitui placeholders `${VAR}` por variáveis de ambiente.
- `Middleware/ExceptionHandlingMiddleware` captura exceções não tratadas e retorna JSON padronizado; não colocar regras de negócio em middlewares.
- Não hardcodar credenciais ou segredos; usar variáveis de ambiente/connection strings.

### DI e Program.cs
- Registrar repositórios e serviços como `Scoped`.
- `public partial class Program { }` é necessário para os testes de integração com `WebApplicationFactory<Program>`.
- Se um arquivo de build na raiz (ex.: `Directory.Build.props` ou futuros `Directory.Build.targets`/`NuGet.config`) for usado, copiá-lo no `Dockerfile` antes do `dotnet restore`.

## Convenções de código

- **Namespaces:** file-scoped (`namespace Alexandria.Controllers;`).
- **Nomes:**Classes/métodos/propriedades em `PascalCase`; parâmetros e variáveis locais em `camelCase`; campos privados `_camelCase`; interfaces com prefixo `I`; métodos assíncronos com sufixo `Async`.
- **Tipos:** `Nullable` e `ImplicitUsings` habilitados globalmente via `Directory.Build.props`.
- **Formatação:** regras aplicadas por `.editorconfig`; chaves em estilo Allman, 4 espaços para C#, UTF-8, LF.
- **Tratamento de erros:** não engolir exceções; usar o middleware global para erros não tratados.
- **Comentários:** preferir código autoexplicativo; usar comentários/XML docs apenas quando agregarem contexto relevante.
- **Segurança:** nunca logar ou commitar segredos, tokens, senhas ou connection strings sensíveis.

## Testes

- Projeto: `tests/integration/Alexandria.IntegrationTest/`.
- Stack: **xUnit**, `WebApplicationFactory<Program>`, **Testcontainers.PostgreSql** (`postgres:16-alpine`).
- Cada execução usa um container PostgreSQL isolado e roda as migrations no startup; nunca apontar testes para o banco de desenvolvimento.
- Docker é obrigatório para rodar os testes.
- Nomenclatura: `Metodo_Cenario_Resultado` (ex.: `Create_WithInvalidData_ShouldReturnBadRequest`).
- Toda nova funcionalidade deve cobrir:
  - cenário de sucesso (status esperado, contrato de resposta e persistência);
  - cada restrição/validação relevante retornando `400` com JSON de erros;
  - caso de borda importante (ex.: limite de tamanho).

## Docker e execução

- `Dockerfile` multi-stage Alpine: build com SDK .NET 10 e runtime `aspnet:10.0-alpine`, execução como usuário não-root, porta `8080`.
- `docker-compose.yml` define `api` (porta `8080`) e `postgres` (`postgres:16-alpine`, healthcheck, volume `postgres_data`).
- Variáveis principais: `POSTGRES_HOST`, `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `ConnectionStrings__DefaultConnection`, `Database__RunMigrationsOnStartup`.
- Para ajustes locais de portas/ambiente, usar `docker-compose.override.yml` (ignorado pelo Git) em vez de alterar o compose versionado.
- Validação mínima após mudanças: `docker compose up -d --build`, healthcheck `GET /health` retornando `200` e smoke test dos endpoints alterados.

## Checklist para adicionar uma funcionalidade

1. Criar/ajustar entidade em `Data/Entities`.
2. Criar/atualizar `Data/Mappers/<Entidade>Mapper.cs` herdando `IEntityTypeConfiguration<T>`; não adicionar `DbSet` nem mapeamento inline no `AlexandriaDbContext` (os mappers são descobertos via `ApplyConfigurationsFromAssembly`).
3. Capturar o timestamp UTC via `date -u +%Y%m%d%H%M%S`, criar a migration FluentMigrator com `[Migration(timestamp, "descrição")]` (`Up`/`Down`) e validar a aplicação no startup.
4. Criar interface e implementação do repositório.
5. Criar interface e implementação do service.
6. Criar DTOs com validações em `Models`.
7. Criar/atualizar controller com rota e retorno padronizado.
8. Registrar dependências no DI em `Program.cs`.
9. Adicionar testes de integração (sucesso, validações e persistência).
10. Rodar `dotnet build`, `dotnet format --verify-no-changes`, `dotnet test` e validar via Docker.

## Git e issues

- Commits seguem o formato **gitmoji**:

```text
<emoji> <tipo>: <descrição curta>

- <detalhes opcionais>
```

- Exemplos:
  - `🚀 feat: implement Create Author endpoint`
  - `🐛 fix: correct migration execution scope`
  - `📝 docs: add project rules to AGENTS.md`
  - `♻️ refactor: reorganize author layer`
  - `✅ test: add validation integration tests`
  - `⬆️ upgrade: update .NET packages`
  - `🔧 chore: configure CI workflow`

- Não fechar issues automaticamente sem solicitação explícita do mantenedor.
