---
name: implement-issue
description: Implementa uma issue do GitHub da Alexandria de ponta a ponta quando o usuário pedir para implementar uma issue, seguindo AGENTS.md, com testes, commit único na main, push e comentário na issue.
---

# Implementar issue do GitHub — Alexandria

Execute uma única issue por execução. Se o usuário não informar o número da issue, peça antes de começar.

## 1. Pré-voo

1. Leia `AGENTS.md` e, quando a issue tocar a estrutura inicial ou requisitos relacionados, consulte `.kiro/specs/alexandria-api/` e o `README.md`. Não edite esses arquivos sem pedido explícito.
2. Verifique a árvore de trabalho com `git status --porcelain`. Se houver qualquer alteração, pare e reporte; não use stash, reset ou clean.
3. Confirme a branch com `git rev-parse --abbrev-ref HEAD`. Se não for `main` e a árvore estiver limpa, execute `git switch main`; se houver qualquer impedimento, pare e reporte.
4. Sincronize com `git fetch origin main` e `git pull --ff-only origin main`. Se o pull falhar ou divergir, pare e reporte; não faça merge, rebase ou force-push.
5. Leia a issue com:

   ```bash
   gh issue view <N> --json number,title,body,state,labels,comments,url
   ```

   Se o comando falhar, pare e reporte o erro. Se a issue não estiver `OPEN`, pare e pergunte se deve prosseguir mesmo assim.

## 2. Análise

- Extraia todos os requisitos, restrições, contratos de entrada/saída, status HTTP e casos de borda da issue e dos comentários.
- Mapeie a implementação para as camadas do `AGENTS.md`: entidade, mapper, migration FluentMigrator, repositório, service, DTOs de request/response, controller, registro no DI e testes de integração.
- Use o endpoint de autores existente como referência de estilo e padrão arquitetural.
- Se houver ambiguidade que altere contrato da API, regra de negócio, formato de campo ou comportamento de erro, pare e faça perguntas objetivas antes de editar.
- Quando for possível seguir com uma premissa segura, prossiga e registre a premissa no comentário final da issue.
- Requisitos explícitos da issue prevalecem sobre convenções gerais do projeto quando houver conflito claro; se o conflito não for claro, pergunte.

## 3. Implementação

Siga o checklist do `AGENTS.md`:

- Crie/ajuste a entidade em `src/Alexandria/Data/Entities/` e o mapper dedicado em `src/Alexandria/Data/Mappers/` implementando `IEntityTypeConfiguration<T>`.
- Se houver mudança de schema, capture o timestamp UTC atual com `date -u +%Y%m%d%H%M%S` e crie uma nova migration em `src/Alexandria/Migrations/` com nome `YYYYMMDDHHMMSS_Descricao.cs` e `[Migration(timestamp, "descrição em português")]`, implementando `Up()` e `Down()`.
- Nunca edite migrations já aplicadas; crie uma nova migration.
- Crie/atualize interface e implementação de repositório em `src/Alexandria/Data/Repositories/`, acessando entidades via `_dbContext.Set<T>()` e mantendo métodos assíncronos com `CancellationToken`.
- Crie/atualize interface e service em `src/Alexandria/Services/<Recurso>/`.
- Crie/atualize DTOs em `src/Alexandria/Models/` com DataAnnotations e mensagens descritivas.
- Crie/atualize o controller em `src/Alexandria/Controllers/`, usando rota plural, endpoints assíncronos com `CancellationToken` e respostas envelopadas em `ApiResponse<T>`.
- Registre novas dependências no DI como `Scoped` em `src/Alexandria/Program.cs`.
- Use `DateTimeOffset.UtcNow` para timestamps e `timestamp with time zone` no PostgreSQL.
- Garanta que todas as restrições sejam validadas na camada correta. Falhas de validação devem retornar `400` com JSON contendo erros (como `errors`), inclusive para regras de negócio como unicidade; não deixe esses casos virarem `500` no middleware.
- Se o projeto usar identificadores/colunas em PascalCase entre aspas, mantenha o padrão existente.
- Não adicione pacotes NuGet sem necessidade explícita; se forem indispensáveis, pare e pergunte.
- Não altere arquivos fora do escopo da issue; não adicione comentários desnecessários.

## 4. Testes

Adicione/atualize testes de integração em `tests/integration/Alexandria.IntegrationTest/Controllers/`:

- cobrir o cenário de sucesso com status esperado, contrato de resposta e persistência no banco;
- cobrir cada restrição/validação relevante retornando `400` com JSON de erros;
- cobrir casos de borda importantes (limites de tamanho, unicidade, datas, existência de recursos) e `404` quando exigido pela issue;
- usar dados únicos por teste/cenário, pois os testes de uma mesma classe compartilham o banco do fixture;
- seguir a nomenclatura `Metodo_Cenario_Resultado`.

## 5. Validação

Execute, corrigindo e repetindo até passar:

```bash
dotnet build Alexandria.sln
dotnet format Alexandria.sln --verify-no-changes
dotnet test Alexandria.sln --verbosity normal
```

- Se a verificação de formatação falhar, formate apenas os arquivos C# alterados com `dotnet format Alexandria.sln --include <arquivos>` e rode a verificação novamente.
- `dotnet test` exige Docker; se o Docker estiver indisponível, pare e reporte sem commitar nem fazer push.
- Se a issue alterar endpoints, valide o fluxo Docker conforme o `AGENTS.md`: execute `docker compose up -d --build`, verifique `GET http://localhost:8080/health` com `curl` e faça smoke test dos endpoints alterados. Não execute `docker compose down` sem necessidade; informe se a stack ficou em execução.
- Se qualquer validação falhar e não for corrigível com segurança, pare e reporte; nunca commite com build, formatação ou testes falhando.

Antes de commitar, revise `git status --short`, `git diff --check` e o diff completo. Confirme que não há segredos, arquivos de ambiente, `bin/`, `obj/`, mudanças não intencionais ou edição de migrations existentes.

## 6. Commit e push

1. Adicione somente os arquivos intencionais, preferencialmente por caminho explícito com `git add <caminhos>`.
2. Crie exatamente um commit direto na `main`, com gitmoji, no formato:

   ```text
   <gitmoji> <tipo>: <resumo curto> #<N>
   ```

   Exemplo: `🚀 feat: implement create book endpoint #4`.

   Escolha o tipo conforme a natureza da issue (`feat` para feature, `fix` para bug, `docs` para documentação, `test`, `refactor`, `chore` etc.).
3. Não use `Closes`, `Fixes`, `Resolves` ou variantes no título, corpo ou comentário; apenas `#<N>` (e `Refs #<N>` se precisar no corpo) para manter a issue aberta.
4. Execute `git push origin main`. Se o push for rejeitado, pare e reporte; nunca use force-push, rebase ou merge para contornar.

## 7. Comentário na issue

Somente após o push bem-sucedido, comente na issue:

```bash
gh issue comment <N> --body "<resumo em inglês>"
```

O comentário deve ser conciso, em inglês, contendo:

- resumo das mudanças implementadas;
- validações executadas e resultados;
- SHA do commit e indicação de que foi enviado para `main`;
- premissas ou riscos relevantes, se houver;
- nenhuma palavra de fechamento e nenhuma menção a fechar a issue.

Se o comentário falhar, reporte que o push foi concluído mas o comentário não; não feche a issue.

## 8. Relatório final

Responda ao usuário em português, de forma concisa, com:

- número e título da issue;
- resumo das alterações por camada/arquivo;
- testes e validações executados;
- SHA do commit e resultado do push para `main`;
- status do comentário na issue;
- premissas, riscos ou bloqueios remanescentes.

## Casos especiais

- **Issue somente de documentação:** pule migration/testes/Docker se não houver mudança de código; revise o conteúdo, faça um commit `📝 docs: ... #<N>`, push e comente.
- **Múltiplas issues no pedido:** processe apenas uma; peça para dividir ou escolha a primeira somente se o usuário confirmar.
- **Issue já fechada:** pare e confirme antes de implementar.
