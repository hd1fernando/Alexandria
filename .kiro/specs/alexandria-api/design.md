# Design Document

## Overview

Este documento descreve o design técnico da estrutura inicial da API Alexandria, uma livraria virtual construída com .NET 11, arquitetura em 3 camadas, PostgreSQL, Entity Framework Core, FluentMigrator e Docker.

## Key Decisions

| Decisão | Justificativa |
|---------|---------------|
| Single Project com pastas | Simplicidade inicial, facilita onboarding, separação lógica de responsabilidades |
| FluentMigrator ao invés de EF Core Migrations | Controle fino sobre scripts SQL, independência do ORM, melhor integração com CI/CD |
| Alpine Linux como base Docker | Imagem leve (~50MB vs ~200MB), menor superfície de ataque |
| docker-compose para desenvolvimento | Facilita setup local, orquestração de dependências |
| Swagger por padrão | Documentação automática, facilita testes e onboarding |

## Architecture

### High-Level Architecture

```mermaid
flowchart TB
    subgraph Docker["Docker Environment"]
        subgraph API["Alexandria API (.NET 11)"]
            C[Controllers]
            S[Services]
            D[Data Layer]
        end
        
        subgraph DB["PostgreSQL 16"]
            P[(Database)]
            M[Schema Migrations]
        end
    end
    
    Client -->|HTTP REST| C
    C --> S
    S --> D
    D -->|EF Core/Npgsql| P
    D -->|FluentMigrator| M
```

### Project Structure

```
Alexandria/
├── src/
│   └── Alexandria/
│       ├── Controllers/          # Camada de Apresentação
│       │   ├── HealthController.cs
│       │   └── RootController.cs
│       │
│       ├── Services/             # Camada de Negócio
│       │   └── (vazio - preparado para expansão)
│       │
│       ├── Data/                 # Camada de Acesso a Dados
│       │   ├── AlexandriaDbContext.cs
│       │   ├── Entities/
│       │   │   └── (vazio - preparado para expansão)
│       │   └── Repositories/
│       │       └── (vazio - preparado para expansão)
│       │
│       ├── Migrations/           # FluentMigrator
│       │   └── [Timestamp]_InitialSetup.cs
│       │
│       ├── Models/               # DTOs e Request/Response
│       │   └── ApiResponse.cs
│       │
│       ├── Configuration/        # Configurações
│       │   └── DatabaseConfig.cs
│       │
│       ├── Extensions/           # Extension Methods
│       │   └── ServiceCollectionExtensions.cs
│       │
│       ├── Middleware/           # Custom Middleware
│       │   └── ExceptionHandlingMiddleware.cs
│       │
│       ├── Program.cs
│       ├── appsettings.json
│       └── appsettings.Development.json
│
├── Alexandria.sln
├── Dockerfile
├── docker-compose.yml
├── .dockerignore
└── .gitignore
```

## Components and Interfaces

### 1. Controllers Layer

#### HealthController
Responsável por expor endpoint de health check para monitoramento.

```csharp
[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Check() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
}
```

#### RootController
Endpoint raiz que retorna informações da API.

```csharp
[ApiController]
[Route("")]
public class RootController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { name = "Alexandria API", version = "1.0.0" });
}
```

### 2. Services Layer

Preparada para expansão futura. Interface base sugerida:

```csharp
// Preparado para implementação futura
public interface IService { }
```

### 3. Data Layer

#### AlexandriaDbContext
Contexto principal do Entity Framework Core.

```csharp
public class AlexandriaDbContext : DbContext
{
    public AlexandriaDbContext(DbContextOptions<AlexandriaDbContext> options) : base(options) { }
    
    // DbSets serão adicionados conforme entidades forem criadas
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Configurações futuras de entidades
    }
}
```

### 4. Migrations (FluentMigrator)

#### Migration Base
Classe base para migrations do projeto.

```csharp
[Migration(20240101000000)]
public class InitialSetup : Migration
{
    public override void Up()
    {
        // Migration de exemplo para validar configuração
        // Será expandida conforme entidades forem criadas
    }

    public override void Down()
    {
        // Rollback
    }
}
```

### 5. Middleware

#### ExceptionHandlingMiddleware
Middleware global para tratamento de exceções.

```csharp
public class ExceptionHandlingMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }
}
```

### 6. Configuration

#### DatabaseConfig
Configuração centralizada de banco de dados.

```csharp
public static class DatabaseConfig
{
    public static string GetConnectionString(IConfiguration configuration)
    {
        return configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string not found");
    }
}
```

## Data Models

### Connection String Configuration

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=${POSTGRES_HOST};Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}"
  }
}
```

### ApiResponse Model

Modelo padrão para respostas da API.

```csharp
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Message { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
```

## Docker Configuration

### Dockerfile (Multi-stage)

```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:11 AS build
WORKDIR /src
COPY ["src/Alexandria/Alexandria.csproj", "Alexandria/"]
RUN dotnet restore "Alexandria/Alexandria.csproj"
COPY src/Alexandria/. .
WORKDIR "/src/Alexandria"
RUN dotnet publish -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:11-alpine AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Alexandria.dll"]
```

### docker-compose.yml

```yaml
version: '3.8'

services:
  api:
    build:
      context: .
      dockerfile: Dockerfile
    ports:
      - "8080:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - POSTGRES_HOST=postgres
      - POSTGRES_DB=alexandria
      - POSTGRES_USER=alexandria_user
      - POSTGRES_PASSWORD=alexandria_pass
    depends_on:
      postgres:
        condition: service_healthy
    networks:
      - alexandria-network

  postgres:
    image: postgres:16-alpine
    environment:
      - POSTGRES_DB=alexandria
      - POSTGRES_USER=alexandria_user
      - POSTGRES_PASSWORD=alexandria_pass
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U alexandria_user -d alexandria"]
      interval: 5s
      timeout: 5s
      retries: 5
    networks:
      - alexandria-network

volumes:
  postgres_data:

networks:
  alexandria-network:
    driver: bridge
```

## Error Handling

### Global Exception Handling

Todas as exceções não tratadas serão capturadas pelo middleware global e retornadas no formato:

```json
{
  "success": false,
  "message": "An error occurred while processing your request",
  "timestamp": "2024-01-01T00:00:00Z"
}
```

### HTTP Status Codes

| Código | Cenário |
|--------|---------|
| 200 | Sucesso |
| 201 | Recurso criado |
| 400 | Erro de validação |
| 404 | Recurso não encontrado |
| 500 | Erro interno do servidor |

## Testing Strategy

A estratégia de testes será definida quando as primeiras funcionalidades forem implementadas. A estrutura inicial prepara o terreno para:

- **Unit Tests**: Testes de serviços e lógica de negócio
- **Integration Tests**: Testes de endpoints e integração com banco
- **Architecture Tests**: Validação da estrutura em camadas

Para a estrutura inicial (scaffolding), os testes serão minimalistas, focando em verificar:
- API inicia corretamente
- Endpoints de health check funcionam
- Conexão com banco de dados é estabelecida

## Dependencies

### NuGet Packages

| Pacote | Versão | Propósito |
|--------|--------|-----------|
| Microsoft.EntityFrameworkCore | 11.x | ORM base |
| Npgsql.EntityFrameworkCore.PostgreSQL | 11.x | Provider PostgreSQL para EF Core |
| FluentMigrator | 6.x | Framework de migrations |
| FluentMigrator.Postgres | 6.x | Provider PostgreSQL para FluentMigrator |
| Swashbuckle.AspNetCore | 7.x | Swagger/OpenAPI |

### Docker Images

| Imagem | Versão | Propósito |
|--------|--------|-----------|
| mcr.microsoft.com/dotnet/sdk | 11 | Build |
| mcr.microsoft.com/dotnet/aspnet | 11-alpine | Runtime |
| postgres | 16-alpine | Banco de dados |

## Correctness Properties

Para a estrutura inicial de scaffolding, não se aplicam property-based tests, pois o escopo é infraestrutural (configuração, Docker, arquivos). A validação será feita através de:

1. **Build Verification**: O projeto deve compilar sem erros
2. **Docker Build**: A imagem deve ser construída com sucesso
3. **Container Startup**: O container deve iniciar e responder no endpoint /health
4. **Database Connection**: A conexão com PostgreSQL deve ser estabelecida

Validações mais robustas serão definidas quando funcionalidades de negócio forem implementadas.

**Validates: Requirements 1-6 (estrutura e configuração)**
