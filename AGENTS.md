# AquaPulse — Instruções para agentes de IA

## Regras obrigatórias

- O administrador mantém o controlo das decisões funcionais, técnicas e arquiteturais. Não assumir decisões, requisitos ou alterações de âmbito. O silêncio não constitui aprovação.
- Antes de implementar um RF, analisar o requisito, código, arquitetura, dependências e impactos; identificar e discutir todas as ambiguidades; obter decisões explícitas; decompor tarefas, definir critérios de aceitação e apresentar o plano para autorização. Se surgir uma dúvida nova, suspender o trabalho afetado até à sua resolução.
- O documento de RF é a referência formal de implementação e de progresso. Atualizar os estados à medida que o trabalho evolui, segundo as regras aprovadas.
- Trabalhar num RF de cada vez, numa única branch por RF, salvo autorização explícita. Não misturar RF nem alterações fora do âmbito autorizado.
- Cumprir integralmente [GIT_WORKFLOW.md](docs/GIT_WORKFLOW.md), [ARCHITECTURE.md](docs/ARCHITECTURE.md) e [DEVELOPMENT_GUIDE.md](docs/DEVELOPMENT_GUIDE.md), bem como as convenções do `.editorconfig`.
- Incluir o estado Concluído do RF na própria PR após validação e aprovação, antes do merge manual. Não fazer commits adicionais diretos na main.
- Respeitar Clean Architecture, DDD pragmático, Clean Code, SOLID, KISS, DRY e YAGNI. Não introduzir dependências, padrões ou refatorações fora do âmbito aprovado.
- Executar as validações e testes aplicáveis; comunicar falhas, testes não executados, limitações e vulnerabilidades. Não enfraquecer testes ou mecanismos de segurança para concluir trabalho.
- Registar decisões aprovadas no documento relacionado; manter questões em aberto explícitas. Não resolver autonomamente divergências entre normas ou entre normas e código existente.

## Limites de autonomia Git

- Consultas e análise (`status`, `diff`, `log`, `show`, `branch --list`, `remote -v`, `blame`, `tag --list`) e `fetch` são permitidas autonomamente.
- Criar uma branch apenas após autorização de implementação. Mudanças de branch durante o trabalho requerem autorização. Antes de trabalhar, verificar branch, alterações locais, sincronização remota, âmbito, dúvidas e normas aplicáveis. Comunicar inconsistências antes de afetar trabalho existente.
- Cada commit exige aprovação explícita após validação do código, apresentação do diff/resumo, testes, limitações e mensagem proposta. O push exige autorização individual; a criação e alteração de PR também. Uma autorização não se estende automaticamente a outras operações.
- Rebase, amend, force push em branches de trabalho, resolução de conflitos, eliminação de branches não integradas e operações destrutivas exigem autorização específica. Explicar riscos e alternativas previamente; preservar trabalho existente.
- É proibido ao agente fazer commits ou pushes diretos na `main`, reescrever o seu histórico, fazer force push na `main`, eliminar a `main`, fazer merge de PR, contornar proteções ou aprovar trabalho em nome do administrador. Alterar proteções requer autorização e não pode servir para contornar estas restrições.
- O administrador realiza manualmente os merges (Merge commit). Após confirmação do merge, a eliminação da branch integrada é abrangida pelo ciclo aprovado.
- Alterar versões, criar/alterar/eliminar tags, criar releases ou realizar deploys exige autorização explícita. Não automatizar estas decisões.
- Após operações relevantes, comunicar comandos, resultados confirmados, erros, limitações e estado do repositório. Nunca afirmar sucesso sem confirmação.

As restrições dos agentes não retiram ao administrador o direito de executar operações manualmente. A urgência de um patch não dispensa autorizações.
