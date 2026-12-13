# AquaPulse — Guia de desenvolvimento

Estado: normas DEV-01 a DEV-05 e processo de desenvolvimento aprovados. Aplicar de forma proporcional à complexidade do RF, sem dispensar validações ou autorizações.

## 1. Normas de programação

### DEV-01 — Convenções de código

Código, identificadores, comentários, logs, mensagens de exceção, nomes na base de dados, commits e PR em inglês. Documentação técnica e funcional em português de Portugal. O idioma da interface é independente do idioma do código.

| Elemento | Convenção |
|---|---|
| Tipos, métodos, propriedades, constantes e namespaces | PascalCase |
| Interfaces | Prefixo I |
| Variáveis locais e parâmetros | camelCase |
| Campos privados | _camelCase |
| Métodos assíncronos | Sufixo Async, respeitando contratos existentes |

Quatro espaços, sem tabs; chavetas Allman e obrigatórias em condicionais e ciclos. Usar `var` quando o tipo é evidente. Preferir file-scoped namespaces; Nullable Reference Types ativado. Um tipo principal por ficheiro, com nome correspondente. Evitar abreviaturas desnecessárias; remover imports não usados, código morto e código comentado. Comentários explicam a motivação, não o óbvio. Documentação XML quando acrescenta valor, não obrigatoriamente em todos os membros. Aplicar `.editorconfig` na raiz; regras não automatizáveis continuam obrigatórias. A ativação de Nullable Reference Types deve ser verificada nos projetos, pois não é garantida pelo EditorConfig.

### DEV-02 — Boas práticas

- Clean Code, SOLID, KISS, DRY, YAGNI e DDD: responsabilidades claras, evitar duplicação de conhecimento e regras, abstrações prematuras e complexidade sem necessidade. Preferir composição quando adequada; evitar booleanos que alterem significativamente o comportamento, magic numbers e abreviaturas. Não impor limites artificiais de linhas; privilegiar legibilidade.
- Interfaces apenas para contratos relevantes, fronteiras arquiteturais ou necessidades de substituição. Padrões e novas dependências exigem justificação e aprovação.
- Usar async/await em I/O; propagar CancellationToken quando suportado; evitar `.Result` e `.Wait()`; não tornar métodos assíncronos sem necessidade.
- DI nativa do .NET, preferencialmente por construtor; evitar Service Locator; respeitar lifetimes Singleton, Scoped e Transient.
- Dapper: SQL na Infrastructure, parametrizar valores externos, selecionar colunas explicitamente em vez de `SELECT *`, utilizar transações quando a consistência o exigir. Não colocar lógica de negócio na persistência.
- Refatorar apenas com justificação; respeitar âmbito aprovado; não alterar código apenas por preferência de estilo. Refatorações fora do âmbito exigem autorização.
- Funcionalidades modernas de C# quando melhoram clareza: primary constructors, records para DTOs/value objects quando adequados, pattern matching, LINQ (considerar desempenho), collection expressions, extension methods quando úteis e global usings moderados. Usar sealed quando não se prevê herança; evitar null-forgiving (`!`) salvo justificação; reflection apenas com necessidade justificada.

### DEV-03 — Validação, erros e logging

| Camada | Validação |
|---|---|
| WebAssembly | Formulários e feedback imediato |
| API | Pedidos HTTP, validadores FastEndpoints |
| Application | Condições de execução dos casos de utilização |
| Domain | Invariantes e regras de negócio |
| Infrastructure | Execução das operações de infraestrutura |
| Base de dados | Integridade através de constraints |

Validação no cliente não substitui a do servidor. Evitar duplicar a implementação de regras de negócio. Erros esperados (validação, negócio, inexistência, conflito) devem ter resultados explícitos; não usar exceções como fluxo normal. A implementação concreta de resultados (por exemplo Result<T>) permanece por decidir quando necessária. Exceções são adequadas para falhas técnicas, inesperadas e proteção de invariantes quando necessário.

API: Problem Details (RFC 9457), códigos HTTP adequados: 400 pedido inválido; 401 não autenticado; 403 sem permissões; 404 recurso inexistente; 409 conflito; 422 pedido válido incompatível com regra de negócio; 500 erro inesperado. Centralizar tratamento de exceções inesperadas; não expor stack traces ou detalhes internos em QA/produção. Não ignorar exceções; capturar apenas para tratar ou acrescentar contexto; preservar stack trace ao relançar e evitar logging duplicado.

Logging estruturado com `ILogger<T>` e templates de mensagem (por exemplo `"Water meter {MeterId} was registered successfully."`), não interpolação de strings. Níveis: Trace para diagnóstico detalhado, Debug para desenvolvimento, Information para operações relevantes, Warning para anomalias, Error para falhas, Critical para falhas graves. Mensagens em inglês, sem segredos ou dados sensíveis. Mensagens ao utilizador compreensíveis. Serilog e plataformas externas apenas mediante necessidade e aprovação.

### DEV-04 — Testes e qualidade

Testes unitários prioritários para regras de negócio; integração quando aplicável a endpoints, persistência e componentes; testes de componentes Blazor e E2E quando justificados; validação manual dos RF.

Ferramentas aprovadas para utilização quando necessárias, sem instalação antecipada e com autorização de introdução: xUnit, NSubstitute, Testcontainers (PostgreSQL), bUnit (Blazor), Playwright (E2E). Organização simples: `tests/AquaPulse.UnitTests/` e `tests/AquaPulse.IntegrationTests/`, com projetos adicionais apenas quando necessários. Não criar um projeto de testes por projeto da solução por defeito.

Usar Arrange, Act, Assert; nomes `MethodName_Scenario_ExpectedResult`. Sem percentagem mínima de cobertura: testar regras e invariantes, casos de utilização relevantes, sucesso, erros, limites, operações críticas de persistência e regressões quando possível.

Antes da integração: solução compila sem erros, sem novos warnings injustificados, testes existentes e novos testes aplicáveis executados com sucesso. Não eliminar, desativar ou alterar testes para fazer passar a implementação. Alterações de comportamento que exijam mudanças de testes devem ser justificadas e aprovadas. Reportar falhas e testes não executados; não alegar validação inexistente.

### DEV-05 — Segurança

- Nunca guardar credenciais, passwords, tokens ou API keys no código, Git, exemplos, testes, documentação ou logs. Usar .NET User Secrets localmente para configurações do servidor; variáveis de ambiente ou mecanismos seguros em QA/produção. Configuração por ambiente; nenhum segredo no WebAssembly.
- Validar pedidos, identidade e permissões no backend; menor privilégio, HTTPS em QA/produção, CORS limitado às origens necessárias, respostas e logs sem informação sensível desnecessária. Não expor detalhes internos de exceções.
- Dependências necessárias, aprovadas, mantidas e suportadas; verificar vulnerabilidades conhecidas, usar .NET suportado; analisar impacto antes de atualizar. Seguir o fluxo de patches do Git.
- PostgreSQL apenas através do backend; credenciais externas ao código, privilégios mínimos, queries parametrizadas com Dapper, constraints e transações quando aplicáveis. Minimizar recolha e armazenamento de dados pessoais.
- Agentes não podem enfraquecer segurança, contornar autenticação/autorização para passar testes, alterar permissões sem aprovação, corrigir vulnerabilidades fora do âmbito ou ocultar problemas. Comunicar qualquer vulnerabilidade identificada.
- Decisões adiadas: autenticação, autorização, tokens/sessões e auditoria nos RF aplicáveis; rate limiting quando necessário; segredos em produção no CI/CD; backups e recuperação na introdução da persistência.

## 2. Processo de desenvolvimento

O documento de RF é a referência formal de implementação e de progresso. Trabalhar sequencialmente, uma branch por RF salvo autorização explícita. Não utilizar GitHub Issues como mecanismo adicional.

### Ciclo de um RF

1. Analisar especificação, código existente, dependências e impactos; atualizar o estado para Em análise.
2. Identificar e discutir todas as ambiguidades e decisões em aberto antes de implementar. Não assumir decisões; apresentar alternativas e aguardar aprovação.
3. Apresentar plano proporcional à complexidade: objetivo, âmbito, projetos afetados, decisões, alterações previstas, tarefas quando necessário, testes e critérios de aceitação. Não é necessário um documento independente para cada plano.
4. Obter autorização explícita para implementar; criar branch segundo o fluxo Git e atualizar o estado para Em implementação.
5. Implementar código e testes no âmbito aprovado, atualizando a documentação ao longo do trabalho.
6. Passar a Em validação quando a implementação terminar; compilar, testar e validar critérios. Apresentar diff/resumo, resultados, limitações e mensagens de commit propostas para validação do utilizador.
7. Submeter a revisão (Em revisão); obter aprovação individual para commits e push. Quando o RF estiver validado e aprovado, atualizar para Concluído na própria branch e incluir esse estado na PR. A criação e alteração da PR requerem autorização explícita.
8. O administrador efetua o merge manual. Confirmar integração e seguir o ciclo de eliminação da branch. Não criar commit direto na main para atualizar o RF.

Os estados Pendente, Em análise, Em implementação, Em validação, Em revisão, Concluído e Bloqueado seguem o [GIT_WORKFLOW.md](GIT_WORKFLOW.md). Concluído na branch significa pronto para integração; na main representa progresso efetivamente integrado. Se surgir trabalho adicional, refletir o estado real na documentação.

### Registo de decisões e dúvidas

Decisões funcionais no próprio RF; arquiteturais em [ARCHITECTURE.md](ARCHITECTURE.md); normas e processo neste guia; Git em [GIT_WORKFLOW.md](GIT_WORKFLOW.md). Questões em aberto no RF ou documento relacionado. Não criar estrutura ADR independente nesta fase. O silêncio não equivale a aprovação.

### Definition of Done

Antes da integração:

- [ ] Critérios de aceitação satisfeitos e sem dúvidas ou decisões pendentes.
- [ ] Código conforme arquitetura, normas e âmbito aprovado.
- [ ] Compilação bem-sucedida e testes aplicáveis executados com sucesso; sem regressões conhecidas.
- [ ] Documentação atualizada e código validado pelo utilizador.
- [ ] Estado Concluído incluído nos commits da PR, com autorizações Git obtidas.

Conclusão efetiva: merge manual confirmado na main, com código e documentação integrados conjuntamente.

### Alterações e bloqueios

Suspender o trabalho afetado perante novas dúvidas ou decisões; discutir alternativas e obter aprovação. Novas dependências e refatorações fora do âmbito exigem justificação e autorização. Comunicar erros fora do RF sem os corrigir autonomamente. Alterações de requisitos exigem aprovação e atualização da especificação. Vulnerabilidades seguem o processo Git de segurança. Se não for possível continuar, atualizar o RF para Bloqueado e comunicar a causa. Preservar trabalho existente.

## Questões pendentes

CI/CD, ambientes, verificações automáticas obrigatórias, promoção de versões e gestão de segredos em produção serão discutidos quando necessários. A autorização individual de push mantém-se até eventual decisão explícita em contrário. A configuração efetiva das proteções GitHub permanece por verificar. Não presumir soluções.

Consultar também [AGENTS.md](../AGENTS.md).
