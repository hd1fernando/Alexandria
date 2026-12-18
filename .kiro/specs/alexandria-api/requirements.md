# Requirements Document

## Introduction

Alexandria é uma API REST para uma livraria virtual, construída com .NET 11 e arquitetura em 3 camadas. Este documento especifica os requisitos para a estrutura inicial do projeto, incluindo a configuração da aplicação, infraestrutura Docker, e foundation para futuras funcionalidades.

O objetivo é estabelecer uma base sólida e bem organizada que permita o desenvolvimento incremental de funcionalidades de uma livraria virtual.

## Glossary

- **Alexandria**: Nome do projeto da API REST para livraria virtual
- **API REST**: Interface de programação de aplicações que segue os princípios REST (Representational State Transfer)
- **EF Core**: Entity Framework Core, ORM (Object-Relational Mapper) oficial da Microsoft para .NET
- **Npgsql**: Provedor de dados PostgreSQL para .NET e EF Core
- **FluentMigrator**: Framework de migrations para .NET que permite gerenciar mudanças de schema de banco de dados
- **Alpine Linux**: Distribuição Linux leve usada como base para containers Docker
- **docker-compose**: Ferramenta para definir e executar aplicações Docker multi-container

## Requirements

### Requirement 1: Estrutura do Projeto

**User Story**: Como desenvolvedor, quero uma estrutura de projeto organizada em 3 camadas para separar responsabilidades e facilitar a manutenção.

#### Acceptance Criteria

1.1 THE system SHALL criar um projeto .NET 11 do tipo Web API com nome "Alexandria".

1.2 THE system SHALL organizar o código em 3 camadas separadas por pastas:
- **Controllers**: Camada de apresentação com endpoints HTTP
- **Services**: Camada de lógica de negócio
- **Data**: Camada de acesso a dados (DbContext, Entities, Repositories)

1.3 THE system SHALL incluir uma pasta "Migrations" para FluentMigrator.

1.4 THE system SHALL incluir uma pasta "Models" para DTOs e request/response models.

1.5 THE system SHALL incluir uma pasta "Configuration" para configurações da aplicação.

---

### Requirement 2: Configuração do Entity Framework Core

**User Story**: Como desenvolvedor, quero o EF Core configurado para PostgreSQL para persistir dados de forma eficiente.

#### Acceptance Criteria

2.1 THE system SHALL incluir o pacote Npgsql.EntityFrameworkCore.PostgreSQL na versão compatível com .NET 11.

2.2 THE system SHALL criar um DbContext chamado "AlexandriaDbContext" na camada Data.

2.3 THE system SHALL configurar a connection string em appsettings.json com placeholder para variáveis de ambiente.

2.4 THE system SHALL registrar o DbContext no container de DI com connection string configurável.

---

### Requirement 3: Configuração do FluentMigrator

**User Story**: Como desenvolvedor, quero o FluentMigrator configurado para gerenciar migrations do banco de dados de forma versionada.

#### Acceptance Criteria

3.1 THE system SHALL incluir os pacotes FluentMigrator e FluentMigrator.Postgres.

3.2 THE system SHALL criar uma migration inicial de exemplo (CreateSchemaInfoTable) para validar a configuração.

3.3 THE system SHALL configurar o runner do FluentMigrator para PostgreSQL.

3.4 THE system SHALL criar uma classe de configuração para executar migrations na inicialização (opcional via configuração).

---

### Requirement 4: Infraestrutura Docker

**User Story**: Como desenvolvedor, quero a aplicação containerizada com Docker para facilitar o deploy e garantir consistência entre ambientes.

#### Acceptance Criteria

4.1 THE system SHALL criar um Dockerfile multi-stage baseado em Alpine Linux.

4.2 THE system SHALL expor a porta 8080 para a aplicação no container.

4.3 THE system SHALL otimizar o tamanho da imagem final usando técnicas de build multi-stage.

4.4 THE system SHALL criar um docker-compose.yml com os serviços:
- **api**: Aplicação Alexandria
- **postgres**: Banco de dados PostgreSQL versão 16 (Alpine)

4.5 THE system SHALL configurar healthcheck para o serviço postgres no docker-compose.

4.6 THE system SHALL configurar variáveis de ambiente para conexão com banco no docker-compose.

4.7 THE system SHALL configurar volumes para persistência de dados do PostgreSQL.

---

### Requirement 5: Configuração da Aplicação

**User Story**: Como desenvolvedor, quero a aplicação configurada com boas práticas para logging, tratamento de erros e documentação.

#### Acceptance Criteria

5.1 THE system SHALL configurar logging básico usando o logger nativo do .NET.

5.2 THE system SHALL configurar middleware de tratamento de exceções global.

5.3 THE system SHALL configurar Swagger/OpenAPI para documentação da API.

5.4 THE system SHALL criar um controller de health check na rota "/health".

5.5 THE system SHALL criar um endpoint raiz "/" que retorna informações básicas da API.

---

### Requirement 6: Arquivos de Configuração

**User Story**: Como desenvolvedor, quero arquivos de configuração organizados para diferentes ambientes.

#### Acceptance Criteria

6.1 THE system SHALL criar appsettings.json com configurações padrão.

6.2 THE system SHALL criar appsettings.Development.json com configurações de desenvolvimento.

6.3 THE system SHALL criar um arquivo .dockerignore para otimizar builds.

6.4 THE system SHALL criar um arquivo .gitignore adequado para projetos .NET.
