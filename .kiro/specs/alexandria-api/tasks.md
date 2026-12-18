# Implementation Plan: Alexandria API - Estrutura Inicial

## Overview

Este documento define as tarefas de implementação para criar a estrutura inicial da API Alexandria, uma livraria virtual em .NET 11 com arquitetura em 3 camadas, PostgreSQL, EF Core, FluentMigrator e Docker.

## Tasks

### 1. Criar estrutura do projeto .NET

- [x] 1.1 Criar solution Alexandria.sln
- [x] 1.2 Criar projeto Web API com nome Alexandria
- [x] 1.3 Configurar target framework para .NET 11
- [x] 1.4 Criar estrutura de pastas (Controllers, Services, Data, Migrations, Models, Configuration, Extensions, Middleware)

_Requirements: 1.1, 1.2, 1.3, 1.4, 1.5_

---

### 2. Configurar Entity Framework Core

- [x] 2.1 Adicionar pacote Npgsql.EntityFrameworkCore.PostgreSQL
- [x] 2.2 Criar AlexandriaDbContext na camada Data
- [x] 2.3 Configurar connection string em appsettings.json
- [x] 2.4 Registrar DbContext no container de DI em Program.cs

_Requirements: 2.1, 2.2, 2.3, 2.4_

---

### 3. Configurar FluentMigrator

- [x] 3.1 Adicionar pacotes FluentMigrator e FluentMigrator.Postgres
- [x] 3.2 Criar migration inicial de exemplo
- [x] 3.3 Configurar runner do FluentMigrator
- [x] 3.4 Criar classe de configuração para executar migrations

_Requirements: 3.1, 3.2, 3.3, 3.4_

---

### 4. Criar infraestrutura Docker

- [x] 4.1 Criar Dockerfile multi-stage com Alpine
- [x] 4.2 Configurar porta 8080
- [x] 4.3 Otimizar layers do Dockerfile
- [x] 4.4 Criar docker-compose.yml com serviços api e postgres
- [x] 4.5 Configurar healthcheck para postgres
- [x] 4.6 Configurar variáveis de ambiente
- [x] 4.7 Configurar volumes para persistência

_Requirements: 4.1, 4.2, 4.3, 4.4, 4.5, 4.6, 4.7_

---

### 5. Configurar aplicação

- [x] 5.1 Configurar logging básico
- [x] 5.2 Criar middleware de tratamento de exceções
- [x] 5.3 Configurar Swagger/OpenAPI
- [x] 5.4 Criar HealthController
- [x] 5.5 Criar endpoint raiz com informações da API

_Requirements: 5.1, 5.2, 5.3, 5.4, 5.5_

---

### 6. Criar arquivos de configuração

- [x] 6.1 Criar appsettings.json
- [x] 6.2 Criar appsettings.Development.json
- [x] 6.3 Criar .dockerignore
- [x] 6.4 Criar .gitignore

_Requirements: 6.1, 6.2, 6.3, 6.4_

---

## Notes

### Ordem de Execução

As tarefas devem ser executadas na ordem definida pelo grafo de dependências. Cada wave representa um conjunto de tarefas que podem ser executadas em paralelo.

### Checkpoints

1. **Checkpoint 1** (Após Wave 0): Estrutura de pastas criada e projeto compila
2. **Checkpoint 2** (Após Wave 1): DbContext e FluentMigrator configurados
3. **Checkpoint 3** (Após Wave 2): API executa localmente com health check funcionando
4. **Checkpoint 4** (Após Wave 3): Docker compose executa API + PostgreSQL com sucesso

---

## Task Dependency Graph

```json
{
  "waves": [
    { "id": 0, "tasks": ["1.1", "1.2", "1.3", "1.4"] },
    { "id": 1, "tasks": ["2.1", "2.2", "2.3", "2.4", "3.1", "3.2", "3.3", "3.4", "6.1", "6.2", "6.3", "6.4"] },
    { "id": 2, "tasks": ["5.1", "5.2", "5.3", "5.4", "5.5"] },
    { "id": 3, "tasks": ["4.1", "4.2", "4.3", "4.4", "4.5", "4.6", "4.7"] }
  ]
}
```
