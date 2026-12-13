# AquaPulse — Arquitetura

Estado: aprovado. Este documento define a arquitetura pretendida; não certifica a conformidade da solução existente.

## Princípios e tecnologias

- Clean Architecture, Clean Code, DDD pragmático, SOLID e KISS.
- Frontend: Blazor WebAssembly. Backend: ASP.NET Core e FastEndpoints.
- Persistência relacional, quando necessária: PostgreSQL, Dapper e Npgsql (driver de acesso a PostgreSQL). Não introduzir uma base de dados antecipadamente.

## Responsabilidades e dependências

| Projeto | Responsabilidade | Referências diretas permitidas a outras camadas |
|---|---|---|
| Domain | Entidades, value objects, invariantes e regras de negócio | Nenhuma |
| Application | Casos de utilização, coordenação e contratos necessários | Domain |
| Infrastructure | Persistência, implementação de contratos e integrações externas | Application, Domain |
| API | Endpoints HTTP, validação de pedidos, contratos HTTP e configuração da DI | Application, Infrastructure |
| WebAssembly | Interface com o utilizador; comunicação HTTP com a API | Application, quando justificado |

As referências indicadas são permissões, não obrigatoriedades. A ligação HTTP à API e a ligação da Infrastructure à base de dados não são referências entre projetos .NET.

O Domain não conhece infraestrutura, API ou frontend. A Application não depende da Infrastructure. Os endpoints têm responsabilidades específicas e delegam a lógica de negócio. Queries SQL e persistência pertencem à Infrastructure.

## Execução no WebAssembly

O frontend pode referenciar diretamente a Application quando existe uma necessidade concreta, mas não deve referenciar ou utilizar diretamente o modelo de Domain. Cálculos, simulações e validações independentes de persistência podem ser executados localmente através da Application, se adequados à exposição ao cliente. Não executar no browser operações de acesso à base de dados, transações, autorização efetiva ou integrações protegidas.

Uma referência à Application pode incluir transitivamente assemblies de Domain no browser. A ausência de referência direta não constitui uma barreira de segurança. Não colocar segredos nem lógica que exija confidencialidade em código distribuído ao cliente. O backend é a autoridade final: reaplica as regras relevantes, valida os dados e verifica identidade e permissões. A execução local não substitui estas verificações.

Não criar projetos adicionais de partilha sem necessidade concreta e aprovação. A eventual evolução para PWA não implica implementação antecipada de capacidades offline.

## DDD e organização

Utilizar entidades, value objects, aggregates, repositories, domain services e eventos de domínio quando acrescentarem valor e forem adequados ao problema. Não impor todos os padrões DDD. Utilizar FastEndpoints para separar operações HTTP; organizar os endpoints por funcionalidade quando aplicável, sem concentrar regras de negócio nos endpoints. A organização concreta deve respeitar a solução existente e o plano aprovado.

Não introduzir CQRS, Mediator, Event Sourcing, microserviços, Unit of Work, repositories genéricos, factories ou outras abstrações por defeito. Discutir a necessidade e obter aprovação antes da introdução. As decisões funcionais e arquiteturais específicas são tomadas na análise de cada RF e registadas no documento relacionado.

Qualquer divergência da arquitetura existente deve ser comunicada e discutida antes de alterações; não refatorar automaticamente.

Consultar [DEVELOPMENT_GUIDE.md](DEVELOPMENT_GUIDE.md), [GIT_WORKFLOW.md](GIT_WORKFLOW.md) e [AGENTS.md](../AGENTS.md).
