# AquaPulse — Normas de utilização do Git

Estado: decisões GIT-01 a GIT-12 aprovadas em discussão. As configurações do GitHub ainda não foram verificadas ou aplicadas.

## GIT-01 — Estratégia de branches

GitHub Flow: `main` é a única branch permanente, sem `develop`. Trabalhar em branches temporárias, integrar por Pull Request e manter a `main` estável, compilável e testada. Integrar código não equivale a publicar em produção. A simplicidade é adequada a um projeto com um único programador.

## GIT-02 — Nomenclatura

Uma branch por RF, identificada pelo identificador do requisito, salvo indicação explícita em contrário. Não agrupar vários RF sem autorização. Não utilizar GitHub Issues como mecanismo de gestão. Nomes em inglês, minúsculas, kebab-case, sem espaços ou acentos. Formato de implementação: `feature/rf-<identificador>-<description>` (exemplo: `feature/rf-001-user-registration`; identificador ilustrativo).

| Prefixo | Finalidade | Exemplo |
|---|---|---|
| feature/ | Funcionalidades | feature/rf-001-user-registration |
| fix/ | Correções | fix/login-validation |
| refactor/ | Refatoração | refactor/user-service |
| docs/ | Documentação | docs/git-workflow |
| test/ | Testes | test/authentication |
| chore/ | Manutenção | chore/update-dependencies |
| security/ | Segurança | security/update-dotnet |
| hotfix/ | Correções urgentes | hotfix/authentication-error |

## GIT-03 — Ciclo de vida

1. Verificar o estado local e atualizar a `main` (sem descartar alterações).
2. Criar a branch a partir da `main` atualizada, após autorização de implementação.
3. Implementar todas as tarefas do RF na mesma branch.
4. Validar código, testes e critérios de aceitação.
5. Obter autorizações para commits, push e criação da PR.
6. O administrador revê e faz o merge manualmente.
7. Confirmar a integração e eliminar a branch local e remota.

Trabalhar num RF de cada vez, salvo autorização explícita. Exemplo de início, após verificações e autorização:

```bash
git switch main
git pull --ff-only origin main
git switch -c feature/rf-001-user-registration
```

## GIT-04 — Commits

Conventional Commits: `<type>(<scope>): <description>`; scope opcional. Inglês, imperativo, descrição objetiva, inicial minúscula, sem ponto final. Corpo adicional quando necessário. Tipos: `feat`, `fix`, `refactor`, `docs`, `test`, `chore`, `style`, `perf`, `build`, `ci`, `revert`.

Exemplos: `feat(auth): implement user registration`, `docs: update git workflow`.

Cada commit deve representar uma unidade lógica coerente. Analisar diff, executar validações aplicáveis, apresentar resumo, resultados, limitações e mensagem proposta. Aguardar validação do código e aprovação explícita de cada commit. Excluir alterações alheias, segredos e ficheiros temporários. Não alterar histórico sem autorização. Commit e push são operações distintas.

## GIT-05 — Gestão dos RF

O documento de RF é simultaneamente a referência formal de implementação e o registo do progresso. Atualizar durante o desenvolvimento, não apenas no final. Não utilizar Issues ou Projects como mecanismo adicional.

| Estado | Momento |
|---|---|
| Pendente | Trabalho não iniciado |
| Em análise | Análise e esclarecimento |
| Em implementação | Desenvolvimento autorizado |
| Em validação | Implementação terminada, a aguardar validação |
| Em revisão | Implementação submetida a revisão |
| Concluído | Implementação validada e aprovada; estado atualizado na branch antes do merge |
| Bloqueado | Impedimento à continuação |

Antes de implementar: ler RF, analisar código e arquitetura, identificar dependências e impactos, esclarecer todas as dúvidas, decompor tarefas, definir critérios de aceitação, apresentar plano e obter autorização. Nunca assumir decisões funcionais, técnicas ou arquiteturais; apresentar alternativas e aguardar decisão. Se surgir nova ambiguidade, suspender o trabalho afetado. Não alterar âmbito sem autorização. A aprovação do RF não autoriza automaticamente a implementação técnica.

O estado Concluído deve constar na própria branch do RF e nos commits da PR antes do merge manual. Após o merge, código e documentação ficam integrados conjuntamente na main, sem commits adicionais diretos. Distinguir RF pronto para integração de RF efetivamente integrado. Se a revisão identificar trabalho adicional, atualizar o estado de acordo com o progresso real.

## GIT-06 — Pull Requests

Uma PR por RF por defeito. Criar após implementação, critérios de aceitação satisfeitos, testes executados, documentação atualizada (incluindo o estado Concluído após validação e aprovação) e commits aprovados, sempre com autorização explícita. Título segundo Conventional Commits, com identificador do RF quando aplicável. Utilizar o [template aprovado](../.github/pull_request_template.md). Exemplo: `feat(auth): implement RF-001 user registration`.

Push e criação/alteração de PR requerem autorizações próprias. O merge é exclusivamente manual pelo administrador nesta fase.

## GIT-07 — Revisão

Agente e utilizador podem rever código, executar testes e propor correções. Apenas o utilizador aprova finalmente e integra. Não exigir aprovações formais adicionais no GitHub.

Verificar requisitos e critérios de aceitação, decisões técnicas, arquitetura, normas de programação, legibilidade, segurança, tratamento de erros, âmbito, regressões, compilação, testes, documentação, estado do RF e ausência de dúvidas pendentes. Corrigir problemas na mesma branch e PR, respeitando autorizações, sem introduzir trabalho alheio. O estado Concluído é incluído na PR após validação e aprovação; a integração efetiva do RF só ocorre após confirmação do merge.

## GIT-08 — Merge e rebase

Utilizar `Create a merge commit`, preservando os commits originais e o contexto de integração. Não utilizar squash ou rebase and merge como estratégias habituais. Merge exclusivamente manual pelo administrador. Rebase de branches de trabalho e resolução de conflitos requerem autorização; não descartar alterações locais.

## GIT-09 — Proteções

Configuração pretendida (a verificar no GitHub): exigir PR, restringir push direto, force push e eliminação da main; zero aprovações formais obrigatórias; exigir resolução de conversas; exigir verificações CI quando definidas e implementadas; não exigir histórico linear nem commits assinados; permitir merge commit e desativar squash/rebase merge; permitir exceções ao administrador.

O administrador conserva a capacidade de efetuar operações quando entender necessário. Os agentes não podem fazer commit/push direto, force push, reescrever ou eliminar a main, fazer merge de PR ou contornar proteções. Não alterar proteções sem autorização. Se o agente usar credenciais de administrador, as regras do GitHub poderão não distinguir os dois intervenientes.

Em branches de trabalho, commit, push, rebase, amend, force push, resolução de conflitos e descarte de alterações requerem autorização. Eliminar branches integradas após confirmação do merge; eliminar branches não integradas apenas com autorização. Operações destrutivas como `git reset --hard`, `git clean -fd`, `git push --force`, `git commit --amend`, `git branch -D` e `git restore .` nunca são autónomas: explicar finalidade, riscos, consequências e alternativas antes de pedir autorização. As proibições na main mantêm-se.

## GIT-10 — Versões, tags e releases

Semantic Versioning (MAJOR.MINOR.PATCH), decidido manualmente no contexto de deploy para QA ou produção. Em versões estáveis: MAJOR para incompatibilidades, MINOR para funcionalidades compatíveis, PATCH para correções compatíveis. Não incrementar automaticamente por RF ou PR. Usar tags anotadas com prefixo `v`; exemplo ilustrativo `git tag -a v0.1.0 -m "Release v0.1.0"`. Não assumir a versão atual. Alterações de versão, tags, releases e deploys exigem autorização explícita. A distinção QA/produção e promoção de versões será decidida em CI/CD.

## GIT-11 — Correções urgentes e segurança

Utilizar fix/, security/ ou hotfix/ conforme a finalidade. Identificar problema, gravidade, impacto e alternativas; aprovar solução; criar branch independente a partir da main atualizada; implementar exclusivamente a correção; validar; obter autorizações de commit, push e PR; merge manual; decidir eventual versão e deploy.

Mediante autorização, suspender o RF em curso, preservar todo o trabalho, aplicar correção independente e, após merge, sincronizar a branch do RF com a main antes de retomar. Não assumir o mecanismo de sincronização se houver dúvida. Não corrigir silenciosamente problemas externos ao âmbito, atualizar dependências sem aprovação, misturar patches e funcionalidades ou descartar trabalho. Documentar impacto e limitações. A urgência não elimina aprovações.

## GIT-12 — Autonomia de agentes de IA

### Operações autónomas

`git status`, `git diff`, `git log`, `git show`, `git branch --list`, `git remote -v`, `git fetch`, `git blame`, `git tag --list`. Fetch atualiza referências locais, não integra código nem altera ficheiros de trabalho.

### Operações autorizadas individualmente

Criação de branch (abrangida pela autorização de implementação), mudança de branch durante o trabalho, cada commit após validação, push, criação/alteração de PR, rebase, resolução de conflitos após discussão, amend, force push em branch de trabalho, alteração de versão, criação/alteração/eliminação de tags, releases, deploy, eliminação de branch não integrada e operações destrutivas. A autorização limita-se à operação e âmbito aprovados. Eliminação de branch integrada após confirmação do merge está abrangida pelo ciclo aprovado.

### Operações proibidas

Commit ou push direto na main, force push na main, reescrita do histórico da main, merge de PR, eliminação da main, contornar proteções e aprovar o próprio trabalho em nome do utilizador. O administrador mantém as suas permissões.

### Verificações e transparência

Antes da implementação verificar branch, estado local, alterações não submetidas, sincronização, RF e âmbito, dúvidas e normas aplicáveis. Comunicar inconsistências antes de afetar o trabalho existente. Após operações relevantes reportar comandos, resultados, erros, limitações e estado confirmado. Não alegar sucesso sem confirmação. Consultar também [AGENTS.md](../AGENTS.md).

## Questões pendentes — não assumir soluções

- Distinção entre versões QA e produção; promoção da mesma versão; verificações CI obrigatórias: discutir em CI/CD.
- Configuração efetiva e disponibilidade das proteções no GitHub: verificar quando existir repositório.
- Eventual autorização conjunta de commit e push: confirmar; até lá manter aprovação individual de push conforme GIT-12.

## Preparação inicial

A criação direta destes documentos foi autorizada como exceção pontual, antes da inicialização do Git. Não autoriza inicialização, commits, configuração remota ou alterações às proteções.
