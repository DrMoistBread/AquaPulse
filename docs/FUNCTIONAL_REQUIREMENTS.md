# AquaPulse — Requisitos funcionais e critérios de aceitação

Versão 1.1 · 3 de dezembro de 2026 · Estado: especificação proposta para implementação e validação.

Fonte: [roadmap do produto e backend](FEATURE_ROADMAP.md). Este documento decompõe onze áreas (segurança, autenticação/autorização, backend, seis áreas funcionais existentes, desktop e mobile) em exatamente três requisitos por área: 33 requisitos. Os critérios descrevem comportamento esperado; não constituem prova de implementação. A cache, os perfis heurísticos e outras capacidades existentes devem ser reutilizados e sujeitos a testes de regressão, sem assumir que já satisfazem esta especificação.

## Convenções e integridade dos dados

- Cada critério tem identificador próprio para ligação a casos de teste. Um requisito só está concluído quando todos os seus critérios têm evidência de aprovação.
- Instantes são persistidos de forma inequívoca (UTC e zona/offset quando necessário) e apresentados em Atlantic/Madeira. Dias e meses de orçamento seguem essa zona. Testar mudança de dia, mês e hora legal; horas repetidas distinguem-se pelo offset e horas inexistentes não são inventadas.
- Valores ausentes mantêm-se null; zero é um valor válido. Rejeitar NaN/infinito. Guardar unidades, coordenadas, instante previsto/observado, origem e instante de obtenção, sem confundir estes tempos.
- Escritas e reservas são atómicas: falhas não deixam registos parciais. Comparações e junções usam identidade e timestamp, nunca apenas a posição no array. As operações de observação não consomem APIs.
- Testes usam relógio controlado, fornecedores simulados, contadores de chamadas e persistência isolada. Não consumir créditos reais para testar falhas, limites ou concorrência. A revogação real da chave tem verificação operacional separada, sem divulgar segredos.
- Marés são uma referência partilhada do Funchal, separada dos dados horários; não inferir corrente local ou estofo só a partir de preia/baixa-mar. Adequação prevista não é garantia de segurança.

## Decisões de especificação a confirmar antes dos respetivos testes

Os valores de limites pessoais, duração mínima das janelas, setores dos spots, limiares de alteração e orçamentos são configuração explícita, não valores universais. Os números usados nos critérios são fixtures de teste. Antes de ativar cada função devem existir valores configurados e documentados; a ausência de orçamento ou regra de custo impede chamadas pagas.

As interpretações propostas para os três dias lunares, a ordem das janelas e a escolha exclusiva entre metros/categoria tornam os testes determinísticos; devem ser validadas na revisão funcional. A tabela Beaufort, a fonte do calendário lunar, a precisão das coordenadas, os limites de novas coordenadas e as regras de cobrança da conta são decisões de implementação a documentar. Não se alteram silenciosamente para fazer passar testes.

A versão desktop e a versão mobile são, nesta fase, apresentações da mesma aplicação web responsiva, com o mesmo backend e regras. A prioridade confirmada é entregar e validar a web responsiva. Como evolução desta versão, avaliar instalação no ecrã principal e abertura em janela própria através de uma PWA, sujeita às capacidades do browser e dispositivo; esta possibilidade ainda não constitui requisito implementado nem garante funcionamento offline. Uma app dedicada iOS/Android e widgets nativos só serão reavaliados numa fase futura, em função da adesão e utilidade demonstradas. Aplicações nativas e funcionamento offline não estão incluídos no âmbito atual. O desktop privilegia planeamento detalhado e o telemóvel consulta rápida; ambas as apresentações devem identificar dados ausentes e desatualizados.

## Segurança antes da partilha

### RF-SEG-01 — Credenciais protegidas e substituição da chave exposta

**Estado: Concluído no checkout local — 13 de dezembro de 2026.** O administrador aprovou o fecho com a evidência da publicação local. A chave anterior foi revogada, a nova foi validada num pedido de marés através do backend e o comportamento sem chave foi verificado localmente. Como ainda não existe uma instância alojada, a verificação da configuração do segredo, dos artefactos publicados, dos logs e das respostas no primeiro deploy fica como condição obrigatória antes de partilhar a aplicação. O fecho foi registado no `master` local conforme a exceção aprovada para este checkout.

**Progresso em 12 de dezembro de 2026 — parcial, não aceite:** a chave foi removida do frontend e movida para configuração local do servidor excluída do Git e da publicação. O cliente pede marés ao endpoint local; erros e respostas do fornecedor são filtrados. Neste checkout não existem commits ou remoto e o ficheiro público com a chave não estava no índice. Isso não comprova ausência de exposição por execução ou partilha anterior. A substituição/revogação continua a ser uma decisão operacional do proprietário; CA-SEG-01-01 não está concluído. A configuração definitiva de alojamento e verificação em ambiente publicado continuam pendentes. Verificação local: cliente/servidor compilados e publicados; pesquisa da chave nos 166 ficheiros publicados sem ocorrências; 60 casos de teste aprovados numa execução sequencial dentro do processo (Fact/InlineData), pois o runner habitual foi bloqueado ao abrir sockets. A chamada real não foi executada: resolução DNS de api.stormglass.io indisponível neste ambiente. Não marcar o requisito como concluído no TickTick.

**Validação em 13 de dezembro de 2026 — parcial:** o administrador confirmou a revogação da chave anterior e configurou a nova no servidor local. A compilação e os 64 testes automatizados passaram. Um único pedido de marés através do backend, sem cache inicial, recebeu uma resposta de erro do Stormglass. O backend devolveu HTTP 503 sem expor a nova chave. O código HTTP do fornecedor ficou por determinar. A tentativa do dia ficou registada e não foi criada cache. O CA-SEG-01-01 continua pendente até um teste bem-sucedido com a nova chave. A validação no ambiente de alojamento também está pendente.

**Diagnóstico em 13 de dezembro de 2026:** autorizado pelo administrador no checkout local em `master`, enquanto não existe um repositório remoto nem uma branch `main`. Em caso de erro HTTP do Stormglass, o backend regista o código numérico do fornecedor e devolve o HTTP 503 genérico ao cliente. Os 67 testes passaram, incluindo respostas simuladas 401, 429 e 500. Esta validação não realizou pedidos reais. A nova chave continua por validar.

**Verificação local sem chamadas ao Stormglass em 13 de dezembro de 2026:** os 67 testes passaram. A pesquisa exata da nova chave encontrou zero ocorrências nos 19 ficheiros do índice Git, nos 70 ficheiros locais pesquisados pelo Git e nos 206 artefactos de uma publicação local, incluindo a descompressão das variantes gzip e Brotli. A publicação excluiu `appsettings.Local.json`. Sem chave, essa publicação devolveu HTTP 503 em `/api/tides` sem registar tentativa. Os testes simulados confirmam zero chamadas ao fornecedor nesse cenário e a apresentação parcial no frontend. A comparação exata com a chave anterior depende da evidência de 12 de dezembro. Este checkout não tem histórico Git disponível. A validação real da nova chave e a verificação no ambiente de alojamento continuam pendentes.

**Teste direto em 13 de dezembro de 2026 às 13:57 (Madeira):** o administrador obteve HTTP 200 do endpoint de extremos de maré com a nova chave. A resposta continha 38 eventos, com cobertura de 13 a 22 de dezembro, e indicava `cost: 1` e `requestCount: 1`. O CA-SEG-01-01 continua pendente até confirmar o sucesso através do backend. Nenhum pedido adicional foi efetuado pelo agente.

**Teste controlado pelo backend em 13 de dezembro de 2026:** com autorização explícita, foi preservado o marcador da tentativa anterior e efetuado um único novo pedido real, sem cache inicial. O backend devolveu HTTP 200 com 35 eventos de maré e gravou a cache e o novo marcador. A nova chave estava ausente dos logs e da resposta. Juntamente com a confirmação da revogação da chave anterior, este teste satisfaz o CA-SEG-01-01. O RF permanece em validação parcial até à verificação no ambiente de alojamento e à aprovação do administrador.

**Validação no browser em 13 de dezembro de 2026 às 14:04 (Madeira):** após limpar apenas o registo local da tentativa falhada e recarregar a aplicação, o administrador confirmou que o frontend apresentou as marés obtidas nesse dia, em vez das marés guardadas de 12 de dezembro. Weather e Ocean continuaram a apresentar os dados carregados às 13:27. Esta verificação confirma o percurso local do backend ao frontend após a recuperação do serviço de marés.

O sistema deve utilizar credenciais apenas no servidor e permitir a substituição da chave Stormglass exposta, sem a distribuir aos clientes.

**Critérios de aceitação**

- **CA-SEG-01-01:** Após a substituição, a chave anterior está revogada no fornecedor e um teste controlado do backend confirma a nova credencial; a evidência não contém valores secretos.
- **CA-SEG-01-02:** Uma pesquisa nos ficheiros versionados, histórico disponível e artefactos publicados não encontra a chave exposta nem a nova; logs e respostas de sucesso e erro também não as contêm.
- **CA-SEG-01-03:** Sem segredo configurado, o serviço devolve indisponibilidade para a fonte afetada, sem enviar pedidos nem impedir a apresentação de outras fontes disponíveis.

### RF-SEG-02 — Autenticação e autorização de acesso

O backend deve autenticar os utilizadores autorizados e verificar a autorização antes de servir dados protegidos ou executar operações que possam consumir APIs. Este requisito integra e verifica ponta a ponta os fluxos detalhados em RF-AUT-01 a RF-AUT-03.

**Critérios de aceitação**

- **CA-SEG-02-01:** Pedidos sem sessão ou com sessão expirada recebem 401 e provocam zero chamadas aos fornecedores, incluindo em cache miss.
- **CA-SEG-02-02:** Um utilizador autenticado sem permissão recebe 403; não consegue ler ou alterar dados privados de outro utilizador por mudança do identificador.
- **CA-SEG-02-03:** Após terminar a sessão, a credencial de sessão deixa de permitir operações protegidas; o acesso partilhado usa HTTPS e cookies de sessão, quando usados, são Secure e HttpOnly.

### RF-SEG-03 — Validação de pedidos e controlo de abuso

O backend deve aceitar apenas operações AquaPulse previstas, validar entradas e aplicar limites de pedidos antes de aceder aos fornecedores.

**Critérios de aceitação**

- **CA-SEG-03-01:** Latitude fora de [-90,90], longitude fora de [-180,180], números não finitos e identificadores inválidos são rejeitados sem alteração de dados ou chamada externa.
- **CA-SEG-03-02:** Pedidos com URL de fornecedor, credenciais, variáveis não autorizadas ou tentativa de force-refresh são rejeitados; não existe proxy de URL arbitrário.
- **CA-SEG-03-03:** Com limite de teste de 10 pedidos por utilizador/minuto, o 11.º recebe 429 sem acesso externo; trocar de sessão não contorna a identidade, e novas coordenadas estão sujeitas a um limite global configurável.

## Autenticação e autorização

### RF-AUT-01 — Gerir admissão e revogação de utilizadores

**Estado: Concluído — 17 de dezembro de 2026.** O administrador aprovou a implementação e a validação faseada na branch `feature/rf-aut-01-user-admission`. A integração na `main` depende do merge manual da PR.

**Validação local em 17 de dezembro de 2026.** Compilação sem erros nem avisos. Passaram os 75 testes da solução. A auditoria NuGet das novas dependências diretas e transitivas não produziu alertas. A publicação Release local excluiu a configuração local, os registos de admissão e a auditoria. No browser, `/admin` e `/invite` sem sessão pediram autenticação. Os estados com acesso foram testados com renderização de componentes e clientes HTTP, sem login real.

- **CA-AUT-01-01.** `AdmissionStoreTests` verifica a inicialização única por configuração e a recusa de atores desconhecidos. `AdmissionApiTests` verifica a recusa de pedidos anónimos, sem proteção CSRF e de operações administrativas por utilizadores comuns.
- **CA-AUT-01-02.** Testes de email errado e não verificado, expiração às 24 horas, cancelamento, reemissão, concorrência e reutilização. Os novos convites usam o email verificado. Os convites locais anteriores continuam vinculados ao emissor e identificador originais e não aparecem na listagem por email.
- **CA-AUT-01-03.** Dois clientes HTTP independentes receberam 403 no primeiro pedido protegido após a suspensão. A reativação preserva a conta e não revalida sessões anteriores. Verificados ator, alvo, instante, ausência do código na auditoria e preservação do estado perante falha de escrita. As alterações só afetam os dados de admissão. A validação com observações reais e sessões em dispositivos físicos permanece pendente.

**Integração no RF-AUT-02.** O servidor espera uma identidade autenticada com `iss`, `sub` e `access_version` vinculada à sessão no momento da emissão. A aceitação exige ainda `email` e `email_verified` verdadeiro. A suspensão incrementa a versão. As identidades simuladas existem apenas nos testes. Repetir a validação de desktop e mobile com autenticação real. A restrição local da API mantém-se. O ambiente local indicou que as chaves de Data Protection não têm cifragem em repouso.

**Operação local.** O administrador inicial usa `Access:AdminIssuer` e `Access:AdminSubject`. A validade padrão de `Access:InvitationLifetime` é de 24 horas. O ficheiro `App_Data/access/admissions.json` é a fonte de verdade para estado e auditoria atómicos. O Serilog emite uma cópia em `audit.jsonl` após a gravação. Uma falha nessa emissão pode deixar a cópia incompleta.

**Decisões aprovadas em 17 de dezembro de 2026**

- **D01 — Identidade.** O convidado poderá usar o Google ou criar uma conta com email sem depender de uma conta Google. Ambos os percursos exigem convite.
- **D02 — Destinatário.** A aceitação exige que o email verificado corresponda ao endereço convidado. No percurso Google, após a aceitação, a conta fica associada ao par `issuer` e `subject` da identidade validada.
- **D03 — Entrega.** O administrador copia o link do convite e partilha-o manualmente.
- **D04 — Validade.** Os convites têm validade de 24 horas, configurada no servidor.
- **D05 — Gestão.** O administrador pode consultar utilizadores e respetivos estados, criar convites, consultar os pendentes, cancelá-los ou reemiti-los, suspender e reativar utilizadores e revogar definitivamente o acesso sem eliminar os dados pessoais existentes.
- **D06 — Administração.** Neste RF existe apenas um administrador inicial, definido por configuração operacional e sem possibilidade de se suspender a si próprio. A gestão de outros administradores fica para uma fase futura.
- **D07 — Persistência.** Manter os dados de admissão em JSON no MVP.
- **D08 — Interface administrativa.** Disponibilizar uma interface simples e responsiva para as operações da D05, com criação de convites por endereço de email, botão para copiar o link e confirmação de ações sensíveis. A consulta do histórico de auditoria, a pesquisa e os filtros ficam fora do MVP.
- **D09 — Auditoria.** Usar Serilog através de `ILogger<T>` para o registo estruturado em JSON da criação do administrador inicial, criação, cancelamento, reemissão e aceitação de convites, suspensão, reativação e revogação definitiva de acessos. Cada evento identifica a ação, o responsável, o destinatário e o instante UTC. Excluir tokens, códigos de convite, credenciais e dados sensíveis. No MVP não haverá interface de consulta nem eliminação automática de registos.
- **D10 — Evolução arquitetural incremental.** Criar `AquaPulse.Domain` para entidades e regras de negócio, `AquaPulse.Application` para casos de utilização e contratos e `AquaPulse.Infrastructure` para persistência JSON isolada por contratos, Serilog e integrações externas. Manter `AquaPulse.Server` como API com FastEndpoints nos novos endpoints e configuração de dependências, `AquaPulse` como frontend Blazor WebAssembly e `AquaPulse.Tests` para testes unitários e de integração. Gravar cada alteração de acesso e o respetivo evento de auditoria na mesma operação atómica e emitir o evento através do Serilog. Limitar a migração ao RF-AUT-01 e preservar as restantes funcionalidades.

- **D11 — Validação faseada.** No RF-AUT-01, verificar a admissão em cada pedido protegido. Para o CA-AUT-01-03, aceitar como evidência da invalidação a rejeição do pedido protegido seguinte em cada uma de duas sessões de teste independentes do mesmo utilizador suspenso. No RF-AUT-02, integrar a autenticação real com o Google, implementar a gestão completa das sessões e repetir obrigatoriamente a validação com sessões reais em desktop e mobile.

- **D12 — Email e password.** O convidado pode criar uma conta com email e password, confirmar o endereço por email e recuperar a password por email.

- **D13 — Associação de métodos de autenticação.** Para associar o Google ou definir uma password na conta existente, o utilizador tem de se autenticar primeiro pelo método original. A coincidência de emails verificados não autoriza a associação automática. A associação preserva a mesma conta, permissões e dados.

- **D14 — Divisão de responsabilidades.** O RF-AUT-01 abrange gestão de utilizadores e convites, suspensão e revogação, auditoria com Serilog, interface administrativa e validação com identidades simuladas exclusivamente nos testes. Mantém a persistência de admissão em JSON. A autenticação real e a gestão de sessões pertencem ao RF-AUT-02.

**Decisões adiadas para a análise do RF-AUT-02.** Tecnologia de gestão de credenciais, respetiva persistência e serviço de envio de emails. A escolha de JSON para a admissão não determina o armazenamento de credenciais.

**Progresso em 12 de dezembro de 2026 — parcial:** serviço local de admissão com administrador inicial, convites e suspensão auditada. Quatro testes verificam as regras e a persistência. Faltam a integração com identidades verificadas, as operações administrativas autenticadas e a validação da suspensão em sessões reais. A aplicação continua restrita ao desenvolvimento local.

O administrador deve admitir utilizadores por convite e suspender ou revogar o acesso, sem registo público aberto.

**Critérios de aceitação**

- **CA-AUT-01-01:** O primeiro administrador é criado por configuração operacional controlada; um visitante não consegue atribuir-se esse papel nem criar contas sem convite.
- **CA-AUT-01-02:** Um convite está associado ao destinatário, tem validade configurada e uso único; convite expirado, reutilizado ou aceite por identidade diferente não cria acesso.
- **CA-AUT-01-03:** Suspender um utilizador invalida todas as suas sessões no pedido protegido seguinte, em desktop e mobile, sem eliminar observações; a ação regista ator, alvo e instante sem tokens ou segredos.

### RF-AUT-02 — Iniciar, terminar e recuperar acesso à sessão

O utilizador admitido deve iniciar sessão através de um fornecedor de identidade e regressar à operação pretendida, com sessões independentes por dispositivo e expiração imposta no servidor.

**Critérios de aceitação**

- **CA-AUT-02-01:** Uma identidade autenticada pelo fornecedor, mas não admitida ou suspensa no AquaPulse, não obtém acesso; um retorno de autenticação inválido ou manipulado é rejeitado sem criar sessão.
- **CA-AUT-02-02:** Com validade de teste de 30 minutos, a sessão expirada é rejeitada no pedido seguinte; a interface solicita nova autenticação sem submeter silenciosamente alterações pendentes.
- **CA-AUT-02-03:** Terminar sessão num dispositivo invalida essa sessão no servidor e limpa dados pessoais apresentados e guardados nesse browser; não termina a sessão independente do outro dispositivo. Depois de voltar a entrar, o utilizador retoma spot/dia se ainda autorizados, sem novas chamadas externas com cache fresca.

### RF-AUT-03 — Aplicar papéis e propriedade dos dados

O backend deve aplicar os papéis administrador e utilizador em cada operação. Previsões partilhadas são acessíveis aos admitidos; configurações pessoais e observações pertencem ao respetivo utilizador.

**Critérios de aceitação**

- **CA-AUT-03-01:** Um utilizador pode consultar previsões e gerir os seus dados; não pode gerir convites, papéis, contas ou orçamentos. Chamadas diretas a essas operações recebem 403, independentemente de a interface ocultar botões.
- **CA-AUT-03-02:** Alterar identificadores em leitura, escrita, exportação ou importação não permite aceder aos dados de outro utilizador; respostas não expõem conteúdo privado e não ocorrem alterações parciais. O papel administrador não concede leitura implícita de observações privadas.
- **CA-AUT-03-03:** O servidor ignora papéis/proprietários fornecidos pelo cliente, atribui a propriedade a partir da sessão e rejeita ações por defeito sem permissão explícita. Alterações de papel aplicam-se no pedido seguinte e ficam auditadas; operações mutáveis autenticadas por cookie exigem proteção CSRF válida.

## Backend, cache partilhada e créditos

### RF-API-01 — Integrações centralizadas e contrato de dados

O backend deve executar todas as integrações meteorológicas, marítimas e de marés e devolver dados validados, com unidades, localização, timestamps e estado por fonte.

**Critérios de aceitação**

- **CA-API-01-01:** Num percurso completo do browser, apenas o backend contacta Open-Meteo e Stormglass; mudar de dia e percorrer horas geram zero chamadas aos fornecedores.
- **CA-API-01-02:** Uma resposta com JSON inválido, datas duplicadas/desordenadas ou coordenadas incompatíveis não substitui a última cache válida; campos numéricos ausentes continuam null e são apresentados como —.
- **CA-API-01-03:** Uma falha meteorológica não elimina dados marítimos ou marés válidos; resultados de um local anterior não aparecem após mudar de local, e cada fonte conserva o seu instante de obtenção.

### RF-API-02 — Cache persistente partilhada e atualização por necessidade

O backend deve partilhar previsões por fornecedor, coordenadas validadas, variáveis e janela temporal, persistindo snapshots e coordenando atualizações concorrentes.

**Critérios de aceitação**

- **CA-API-02-01:** Com cache vazia e 20 pedidos simultâneos para a mesma chave, existe uma única atualização por fonte; utilizadores e sessões diferentes recebem o mesmo snapshot. Um reinício reutiliza a cache persistida.
- **CA-API-02-02:** Um snapshot semanal obtido no dia Madeira preenche também hoje/amanhã; antes de três horas não há nova chamada. Depois de três horas, uma atualização de dois dias preserva os restantes dias por timestamp; na mudança de dia, a atualização semanal volta a preencher ambas as janelas.
- **CA-API-02-03:** Renomear um spot não invalida a cache; coordenadas diferentes não se misturam. A precisão das coordenadas é documentada e não é alterada por arredondamento silencioso.
- **CA-API-02-04:** Uma falha permite apenas fallback dentro dos limites documentados: previsões até 36 horas; marés até dois dias e com eventos de hoje. Fora desses limites apresenta indisponível. Open-Meteo mantém timeout de 12 s por tentativa, máximo de duas tentativas elegíveis, cooldown de 15 min ou pelo menos uma hora para rate limit, respeitando Retry-After; falhas permanentes/JSON inválido não são repetidos.

### RF-API-03 — Orçamento global e proteção Stormglass

O backend deve reservar atomicamente tentativas e créditos antes de cada chamada, com limites globais persistentes e contabilização conservadora por fornecedor.

**Critérios de aceitação**

- **CA-API-03-01:** Para toda a aplicação, são permitidas até três tentativas automáticas Stormglass por ciclo de atualização, apenas quando há procura de marés. Com 20 pedidos concorrentes, incluindo processos distintos sobre a mesma persistência, há no máximo uma chamada em curso e cada tentativa é reservada atomicamente antes do envio. Após falha transitória, a próxima tentativa automática só é elegível após pelo menos 15 minutos e respeita um eventual `Retry-After` mais longo. Após três falhas, ou imediatamente após rejeição da credencial, as tentativas seguintes são exclusivamente manuais e iniciadas pelo administrador. O reinício do processo e a mudança de dia na Madeira não reativam as tentativas automáticas do ciclo.
- **CA-API-03-02:** O backend regista a atualização bem-sucedida ao gravar em cache uma resposta válida de marés. Durante as 24 horas seguintes à gravação, serve essa cache e faz zero chamadas Stormglass, incluindo tentativas manuais. Uma nova sessão, spot, atualização da página ou mudança de dia não encurta essa janela. Ao expirar, uma nova consulta pode iniciar outro ciclo de atualização, sujeito ao orçamento.
- **CA-API-03-03:** Orçamentos diário/mensal esgotados, reserva cuja estimativa excede o saldo, ou ledger indisponível bloqueiam a chamada. Todas as tentativas, automáticas ou manuais, incluindo as repetições Open-Meteo, passam pelo controlo de orçamento e ficam registadas mesmo quando falham. O consumo de créditos é contabilizado separadamente e nunca se assume automaticamente um crédito por pedido.
- **CA-API-03-04:** O painel autorizado distingue pedidos HTTP, créditos confirmados, estimativas e saldo reservado; limites e regras de cobrança da conta são configurados antes de ativar o fornecedor. Marés partilhadas são identificadas como referência Funchal.

## Exposição e abrigo dos spots

### RF-SPOT-01 — Registar características do spot

O utilizador deve guardar orientação costeira, setores de exposição à ondulação, abrigo conhecido e notas de entrada/saída para cada spot.

**Critérios de aceitação**

- **CA-SPOT-01-01:** Guardar e reabrir um spot preserva os campos e a associação ao identificador; campos opcionais ausentes mantêm-se desconhecidos.
- **CA-SPOT-01-02:** Setores usam graus [0,360), com origem e convenção documentadas; um setor 350°–10° atravessa o norte e inclui 0°, sem incluir 180°.
- **CA-SPOT-01-03:** Entradas inválidas não substituem o registo anterior; cancelar não grava e alterar apenas metadados gera zero chamadas externas.

### RF-SPOT-02 — Avaliar exposição ao vento e à ondulação

O sistema deve relacionar as direções previstas com os setores do spot e apresentar o efeito estimado de exposição ou abrigo, incluindo o período da ondulação.

**Critérios de aceitação**

- **CA-SPOT-02-01:** Com um setor exposto 350°–10°, uma direção de origem de 0° é classificada dentro e 180° fora, usando a mesma convenção de direção dos dados normalizados.
- **CA-SPOT-02-02:** Altura, direção e período utilizados na interpretação são visíveis; dois casos com igual altura e períodos diferentes mostram os períodos e a regra aplicada.
- **CA-SPOT-02-03:** Sem direção, período ou configuração necessários a uma regra, esse resultado fica desconhecido; não é deduzido abrigo nem emitida confirmação de segurança.

### RF-SPOT-03 — Explicar a avaliação do spot

O sistema deve mostrar os dados e pressupostos que determinaram a avaliação do spot selecionado, com referência à previsão utilizada.

**Critérios de aceitação**

- **CA-SPOT-03-01:** A explicação identifica spot, hora prevista, fonte/obtenção, orientação e fatores efetivamente avaliados; coincide com os valores mostrados no detalhe.
- **CA-SPOT-03-02:** Alterar a exposição recalcula a avaliação sobre o mesmo snapshot sem chamada externa; trocar de spot elimina imediatamente a explicação anterior.
- **CA-SPOT-03-03:** Abrigo é identificado como estimativa; configuração incompleta e dados desatualizados são visíveis e não produzem conclusão favorável confiante.

## Perfis de atividade e limites pessoais

### RF-PERF-01 — Gerir perfis e limites

O utilizador deve escolher pesca de costa, pesca de barco ou caça submarina e guardar limites pessoais de vento, rajadas, altura/período de ondulação e corrente.

**Critérios de aceitação**

- **CA-PERF-01-01:** Guardar limites num perfil e alternar entre atividades preserva valores independentes e apresenta as unidades de cada campo.
- **CA-PERF-01-02:** Valores negativos, não finitos ou intervalos invertidos são rejeitados sem gravação parcial; cancelar conserva a versão anterior.
- **CA-PERF-01-03:** Campos sem dados mantêm-se desconhecidos; mudar perfil ou limites recalcula a avaliação sem pedidos aos fornecedores.

### RF-PERF-02 — Avaliar fatores e bloqueios críticos

O sistema deve avaliar cada fator face aos limites do perfil, distinguindo cumprido, não cumprido e desconhecido, sem diluir uma violação crítica numa média.

**Critérios de aceitação**

- **CA-PERF-02-01:** Um fator crítico acima do máximo configurado impede uma classificação global favorável, mesmo com todos os restantes fatores favoráveis.
- **CA-PERF-02-02:** Um valor exatamente no máximo é aceite quando o limite é inclusivo; o valor imediatamente acima é rejeitado e o fator responsável é identificado.
- **CA-PERF-02-03:** Um fator essencial ausente ou desatualizado torna a avaliação inconclusiva; ausência de fator opcional não é convertida em zero nem em condição favorável.

### RF-PERF-03 — Aplicar preferências pessoais de pesca

O sistema deve avaliar as preferências de direção por spot, força Beaufort 3–7, pressão inferior a 1010 hPa e três dias anteriores à Lua nova/cheia, mantendo-as distintas dos limites críticos.

**Critérios de aceitação**

- **CA-PERF-03-01:** Forças Beaufort inteiras 3 e 7 cumprem a preferência; 2 e 8 não. A tabela de conversão de velocidade para Beaufort é documentada e os limiares têm testes de fronteira; a direção favorável é específica do spot.
- **CA-PERF-03-02:** 1009,9 hPa cumpre e 1010 hPa não cumpre. Pressão ausente fica desconhecida; a variável é adicionada ao pedido meteorológico normal e partilhado, sem pedido exclusivo adicional.
- **CA-PERF-03-03:** Proposta de interpretação para validação: cumprem os três dias de calendário Madeira anteriores à data do evento lunar; o próprio dia e o quarto anterior não cumprem. O cálculo identifica o evento e a data usados.
- **CA-PERF-03-04:** Cada preferência apresenta o seu resultado; estas preferências não alteram automaticamente os limites de caça submarina nem anulam bloqueios críticos.

## Melhores janelas horárias

### RF-JAN-01 — Classificar horas para a atividade

O sistema deve classificar as horas do dia selecionado usando os limites do perfil, a exposição do spot e os snapshots já disponíveis.

**Critérios de aceitação**

- **CA-JAN-01-01:** Séries meteorológicas e marítimas com índices diferentes são unidas por timestamp e coordenadas, nunca pela posição no array.
- **CA-JAN-01-02:** Uma hora com fator essencial ausente, inválido ou desatualizado fica inconclusiva; uma violação crítica fica desfavorável.
- **CA-JAN-01-03:** Alterar dia, spot ou perfil atualiza a classificação com a referência correta; classificar horas não gera pedidos adicionais aos fornecedores.

### RF-JAN-02 — Agrupar horas favoráveis em janelas

O sistema deve agrupar horas consecutivas favoráveis e apresentar as janelas que atingem a duração mínima escolhida.

**Critérios de aceitação**

- **CA-JAN-02-01:** Para horas favoráveis 06, 07, 09 e 10 e mínimo de duas horas, apresenta [06:00,08:00) e [09:00,11:00); a hora 08 desfavorável impede a união.
- **CA-JAN-02-02:** Uma lacuna de timestamp ou hora inconclusiva interrompe a janela; uma janela com duração exatamente igual ao mínimo é incluída, e uma menor é excluída.
- **CA-JAN-02-03:** Sem janelas elegíveis, apresenta esse resultado sem inventar alternativa favorável. Com várias janelas, ordena por duração decrescente e, em empate, início crescente; o utilizador vê todas as elegíveis.

### RF-JAN-03 — Explicar e consultar janelas

O utilizador deve consultar cada janela, os fatores favoráveis e as restrições, com ligação às horas que suportam o resultado.

**Critérios de aceitação**

- **CA-JAN-03-01:** Início, fim, atividade, spot e principais fatores apresentados correspondem às horas e à versão dos dados usados no cálculo.
- **CA-JAN-03-02:** Abrir uma janela mostra as mesmas leituras da tabela horária, sem novo pedido externo; um recálculo não mistura versões de snapshots.
- **CA-JAN-03-03:** A apresentação identifica adequação prevista, data de obtenção e incerteza; uma hora crítica fora da janela pode ser explicada sem ser incluída como favorável.

## Visibilidade atmosférica e subaquática

### RF-VIS-01 — Distinguir tipos de visibilidade

O sistema deve identificar explicitamente a visibilidade do fornecedor meteorológico como atmosférica e separá-la de observações subaquáticas.

**Critérios de aceitação**

- **CA-VIS-01-01:** Todas as leituras e detalhes da previsão usam a designação visibilidade atmosférica e unidade explícita; a conversão metros/quilómetros mantém o valor equivalente.
- **CA-VIS-01-02:** Uma previsão atmosférica de 10 km não preenche nenhum campo de visibilidade subaquática.
- **CA-VIS-01-03:** Sem observação subaquática, apresenta desconhecida mesmo quando a visibilidade atmosférica está disponível; exportações usam campos distintos.

### RF-VIS-02 — Registar visibilidade subaquática observada

O utilizador deve adicionar a uma observação uma estimativa subaquática em metros ou categoria qualitativa, indicando o contexto e instante reais.

**Critérios de aceitação**

- **CA-VIS-02-01:** Uma estimativa válida fica associada ao spot, instante e contexto da observação, sem transformar o instante de gravação em instante observado.
- **CA-VIS-02-02:** Valor negativo, não finito ou combinação ambígua de metros e categoria é rejeitado sem gravação parcial; o utilizador escolhe um dos dois formatos.
- **CA-VIS-02-03:** É possível guardar observação sem visibilidade ou com visibilidade desconhecida; não se infere um valor por estar em terra, e guardar não chama fornecedores.

### RF-VIS-03 — Consultar origem e incerteza da visibilidade

O sistema deve apresentar observações subaquáticas com origem, contexto e tempo, sem as promover a previsão ou medição validada.

**Critérios de aceitação**

- **CA-VIS-03-01:** Uma observação antiga conserva a sua data e contexto e não surge como leitura atual nem substitui automaticamente outra observação.
- **CA-VIS-03-02:** Estimativas manuais são identificadas como tal; observações contraditórias mantêm-se separadas e não são agregadas numa precisão inexistente.
- **CA-VIS-03-03:** Sem fonte validada adicional, não é gerada previsão numérica subaquática a partir de vento, ondas ou visibilidade atmosférica.

## Observações do mar e diário opcional

### RF-OBS-01 — Registar observações a qualquer momento

O utilizador deve registar spot, instante observado, contexto e notas opcionais, sem exigir saída de pesca, permitindo vários registos por dia.

**Critérios de aceitação**

- **CA-OBS-01-01:** É possível guardar dois registos do mesmo spot no mesmo dia com identificadores distintos, sem atividade, duração ou notas obrigatórias.
- **CA-OBS-01-02:** O instante observado começa em agora e pode ser anterior; o instante de gravação é independente. Datas inválidas ou futuras são rejeitadas sem gravação parcial.
- **CA-OBS-01-03:** Guardar uma observação sem previsão disponível continua possível, identifica ausência de comparação e não desencadeia pedidos aos fornecedores.

### RF-OBS-02 — Preservar comparação com a previsão original

O sistema deve associar a classificação melhor/igual/pior a um snapshot imutável e compacto da previsão correspondente ao spot e instante observados, quando disponível.

**Critérios de aceitação**

- **CA-OBS-02-01:** O snapshot contém coordenadas, timestamps previstos, valores/unidades, origem, instantes de obtenção e estado de frescura; atualizar a previsão não altera esse registo.
- **CA-OBS-02-02:** Para observação retroativa sem snapshot retido correspondente, apresenta previsão original indisponível e não usa a previsão atual como substituta.
- **CA-OBS-02-03:** A comparação refere condições do mar, não capturas; sem correspondência válida não aceita classificação relativa à previsão, mas conserva notas e observação sem chamadas externas.

### RF-OBS-03 — Consultar, exportar e complementar observações

O utilizador deve consultar o histórico, exportar/importar observações e snapshots e acrescentar detalhes opcionais de atividade e duração.

**Critérios de aceitação**

- **CA-OBS-03-01:** Exportar e importar num armazenamento vazio preserva identificadores, instantes/fusos, valores null, unidades, contexto e snapshot; reimportar o mesmo identificador/conteúdo não duplica registos.
- **CA-OBS-03-02:** Um ficheiro inválido ou com o mesmo identificador e conteúdo divergente é rejeitado com explicação, mantendo os registos anteriores sem alterações parciais.
- **CA-OBS-03-03:** Adicionar atividade e duração não altera o instante observado ou snapshot; duração negativa é rejeitada. O histórico apresenta contagens por spot e melhor/igual/pior, separa registos sem comparação e nunca recalibra pontuações automaticamente.

## Alterações entre previsões

### RF-ALT-01 — Reter a versão anterior comparável

O backend deve conservar uma versão anterior compacta quando uma atualização normal substitui previsões, mantendo identidade e proveniência.

**Critérios de aceitação**

- **CA-ALT-01-01:** Uma atualização válida conserva os valores anteriores e instantes de obtenção por fonte, coordenadas e timestamps previstos; uma resposta inválida não substitui a versão atual ou anterior.
- **CA-ALT-01-02:** Uma atualização de dois dias não apaga a versão semanal dos restantes dias nem cria uma comparação entre localizações ou variáveis diferentes.
- **CA-ALT-01-03:** Reiniciar o serviço preserva as duas versões retidas; reler dados frescos não cria nova versão nem novo pedido externo.

### RF-ALT-02 — Detetar diferenças significativas

O sistema deve comparar valores equivalentes por hora e destacar diferenças que atinjam limiares explícitos por variável.

**Critérios de aceitação**

- **CA-ALT-02-01:** Com limiar configurado de 0,3 m, diferenças absolutas de 0,2 m não são destacadas e de 0,3 m são; o limiar e a unidade estão disponíveis para consulta.
- **CA-ALT-02-02:** A comparação une coordenadas, variável, unidade e timestamp, convertendo unidades compatíveis; nunca compara média diária com valor horário ou arrays por índice.
- **CA-ALT-02-03:** Sem valor válido numa das versões, indica comparação indisponível para esse fator, sem assumir zero ou tendência; variáveis direcionais usam diferença circular, por exemplo 350° para 10° corresponde a 20°.

### RF-ALT-03 — Apresentar evolução e respetivas evidências

O utilizador deve consultar período afetado, valores anteriores/atuais e instantes de obtenção, distinguindo alteração numérica de melhoria para o perfil.

**Critérios de aceitação**

- **CA-ALT-03-01:** Cada aviso identifica spot, período, variável, unidade, ambos os valores e ambos os instantes de obtenção; o detalhe coincide com as versões retidas.
- **CA-ALT-03-02:** Sem diferença que atinja os limiares, não há aviso significativo; consultar ou dispensar avisos gera zero chamadas aos fornecedores.
- **CA-ALT-03-03:** Melhoria/deterioração usa o mesmo perfil e regras sobre ambas as versões; sem dados suficientes mostra apenas a diferença numérica, sem concluir melhoria global.

## Versão desktop — planeamento

### RF-DESK-01 — Planear com vista detalhada

O utilizador deve explorar spot, dia e perfil numa vista desktop que permita consultar previsão diária e horária, fatores e janelas disponíveis sem perder o contexto selecionado.

**Critérios de aceitação**

- **CA-DESK-01-01:** Em viewports de 1280×720 e 1920×1080, a seleção de spot/dia/perfil, a tabela horária e o acesso ao detalhe estão utilizáveis sem sobreposição ou corte de controlos; o scroll horizontal fica confinado à tabela quando necessário.
- **CA-DESK-01-02:** Selecionar uma janela identifica o período e as mesmas leituras da tabela para spot/dia/perfil ativos; mudar qualquer seleção não conserva uma recomendação do contexto anterior.
- **CA-DESK-01-03:** Todas as seleções e abertura de detalhes são operáveis por teclado, com foco visível e nomes acessíveis; navegar pelos dados já carregados não gera pedidos aos fornecedores.

### RF-DESK-02 — Configurar planeamento no desktop

O utilizador deve editar características dos spots e limites pessoais no desktop com validação e controlo de gravação.

**Critérios de aceitação**

- **CA-DESK-02-01:** O formulário apresenta valores atuais, unidades e erros por campo; uma entrada inválida conserva a versão guardada e permite corrigir sem perder os restantes campos.
- **CA-DESK-02-02:** Cancelar não altera dados; guardar com sucesso atualiza o contexto e recalcula a avaliação com dados existentes, sem pedidos externos por alteração apenas de regras.
- **CA-DESK-02-03:** Após erro de rede, o formulário mantém alterações pendentes e não mostra sucesso; repetir a gravação não duplica o registo nem sobrescreve silenciosamente uma versão entretanto alterada.

### RF-DESK-03 — Retomar contexto e preferências entre dispositivos

O sistema deve guardar no backend o contexto de planeamento (spot, dia e perfil) e configurações pessoais por utilizador, para os retomar num dispositivo autenticado diferente.

**Critérios de aceitação**

- **CA-DESK-03-01:** Guardar contexto e configurações no desktop e abrir o mobile com a mesma conta recupera os valores confirmados, sem copiar tokens entre dispositivos; outra conta não recebe esses dados.
- **CA-DESK-03-02:** Duas alterações concorrentes ao mesmo registo usam versão: a segunda escrita baseada numa versão antiga recebe conflito e não substitui a primeira. A interface permite recarregar e reaplicar conscientemente a alteração.
- **CA-DESK-03-03:** Se o dia guardado estiver fora da previsão disponível, a interface seleciona hoje e explica o ajuste; se o spot não estiver autorizado, usa um spot permitido. Recuperar contexto não ignora cache ou orçamento e identifica falhas de sincronização.

## Versão mobile — consulta rápida

### RF-MOB-01 — Consultar resumo móvel do spot

O utilizador deve consultar rapidamente no telemóvel o spot/dia ativos, fatores essenciais, adequação e frescura por fonte, com acesso ao detalhe.

**Critérios de aceitação**

- **CA-MOB-01-01:** Em viewports de 360×800 e 390×844, o resumo identifica spot e dia e apresenta vento, ondulação, estado da avaliação e obtenção/estado por fonte antes da tabela detalhada; não existe scroll horizontal da página.
- **CA-MOB-01-02:** Trocar de spot ou dia limpa imediatamente dados do contexto anterior; respostas atrasadas não substituem o contexto atual e todos os campos apresentados pertencem à seleção visível.
- **CA-MOB-01-03:** Dados ausentes aparecem como — e dados antigos são rotulados; o resumo nunca apresenta uma avaliação favorável quando os fatores essenciais são desconhecidos ou desatualizados.

### RF-MOB-02 — Explorar detalhe com interação tátil

O utilizador deve selecionar dia, consultar horas e abrir fatores/janelas no mobile através de controlos táteis acessíveis.

**Critérios de aceitação**

- **CA-MOB-02-01:** Controlos principais têm alvo mínimo de 44×44 CSS px e rótulo acessível; selecionar dia e abrir/fechar detalhe funciona por toque e por teclado, sem depender de hover.
- **CA-MOB-02-02:** A tabela horária permite scroll interno mantendo associação entre hora e leitura, sem deslocar horizontalmente a página; a rotação do ecrã conserva spot/dia/perfil.
- **CA-MOB-02-03:** Abrir detalhes e alternar horas/dias reutiliza snapshots carregados; as leituras, unidades e avaliações coincidem com o desktop para a mesma versão de dados e configuração.

### RF-MOB-03 — Validar frescura e atualizar sem gastar créditos adicionais

O utilizador deve ver o estado da consulta no mobile e pedir atualização sujeita às mesmas políticas centrais, incluindo após interrupção de ligação.

**Critérios de aceitação**

- **CA-MOB-03-01:** Com cache fresca, tocar repetidamente em atualizar não faz chamadas aos fornecedores nem cria pedidos concorrentes duplicados; mostra quando os dados foram obtidos e que foram reutilizados.
- **CA-MOB-03-02:** Sem rede, a interface informa que não foi possível validar atualizações e só conserva dados já disponíveis em memória com identificação de frescura; não apresenta sucesso nem promete disponibilidade offline após recarregar.
- **CA-MOB-03-03:** Regressar ao mobile após expiração de sessão exige autenticação antes de recuperar dados protegidos; com orçamento esgotado ou fonte em falha apresenta cache permitida/indisponibilidade, sem contornar Stormglass e sem apagar outras fontes válidas.

## Estratégia de verificação

Usar testes unitários para fronteiras, setores, perfis, Lua e diferenças; testes de integração para persistência, validação, autenticação, quotas e concorrência; e testes de interface para proveniência, labels e isolamento após mudança de spot. O orçamento deve ser testado também após uma falha entre reserva e envio e entre envio e gravação do resultado. A reserva conservadora nunca é devolvida automaticamente se houver dúvida sobre o consumo.

Para autenticação, testar convites inválidos/expirados, suspensão com sessões abertas em dois dispositivos, escalada de papéis, CSRF e acesso direto a dados de outro utilizador. Para desktop/mobile, executar os percursos nos viewports especificados, por teclado/toque e com rede interrompida, incluindo conflitos de gravação e igualdade de snapshots entre dispositivos. A matriz inicial de browsers é Chrome e Firefox no desktop, Safari iOS e Chrome Android no mobile; documentar as versões usadas em cada execução.

Para dados horários, incluir séries incompletas, ordem inválida, timestamps repetidos, mudança de hora legal e respostas atrasadas. Para importação, verificar igualdade dos dados exportados e ausência de alterações parciais. Guardar resultados por CA, versão do código, configuração e fixture, sem segredos.

## Dependências e ordem de implementação

Estado inicial de planeamento: nenhum requisito novo deste documento foi formalmente aceite. “Disponível” significa que pode iniciar implementação; “bloqueado” significa que precisa de pré-requisitos aceites. Trabalho parcial existente não desbloqueia automaticamente uma linha. Atualizar esta tabela quando os critérios forem aprovados.

**Gate G0:** os nove requisitos SEG/AUT/API têm de estar aceites antes de iniciar as funcionalidades de produto ou partilhar a aplicação. É uma dependência de prioridade/entrega, adicional às dependências técnicas da tabela. SEG-01 pode começar pela revogação e remoção imediatas; a ligação à nova configuração do servidor é verificada na integração com API-01, sem criar dependência circular.

| Requisito | Dependências técnicas diretas | Gate | Estado inicial / bloqueado por |
|---|---|---|---|
| RF-SEG-01 | Nenhuma | Fundação | Concluído no checkout local |
| RF-SEG-02 | RF-AUT-03 | Fundação | Bloqueado: RF-AUT-03 |
| RF-SEG-03 | RF-SEG-02 | Fundação | Bloqueado: RF-SEG-02 |
| RF-AUT-01 | Nenhuma | Fundação | Concluído |
| RF-AUT-02 | RF-AUT-01 | Fundação | Pendente |
| RF-AUT-03 | RF-AUT-01, RF-AUT-02 | Fundação | Bloqueado: RF-AUT-02 |
| RF-API-01 | RF-SEG-01, RF-SEG-02, RF-SEG-03 | Fundação | Bloqueado: RF-SEG-01, RF-SEG-02, RF-SEG-03 |
| RF-API-02 | RF-API-01 | Fundação | Bloqueado: RF-API-01 |
| RF-API-03 | RF-API-02 | Fundação | Bloqueado: RF-API-02 |
| RF-SPOT-01 | Nenhuma | G0 | Bloqueado: G0 |
| RF-SPOT-02 | RF-SPOT-01, RF-API-02 | G0 | Bloqueado: RF-SPOT-01, RF-API-02, G0 |
| RF-SPOT-03 | RF-SPOT-02 | G0 | Bloqueado: RF-SPOT-02, G0 |
| RF-PERF-01 | Nenhuma | G0 | Bloqueado: G0 |
| RF-PERF-02 | RF-PERF-01, RF-API-02 | G0 | Bloqueado: RF-PERF-01, RF-API-02, G0 |
| RF-PERF-03 | RF-PERF-02, RF-SPOT-01, RF-API-01 | G0 | Bloqueado: RF-PERF-02, RF-SPOT-01, RF-API-01, G0 |
| RF-JAN-01 | RF-SPOT-02, RF-PERF-02, RF-PERF-03 | G0 | Bloqueado: RF-SPOT-02, RF-PERF-02, RF-PERF-03, G0 |
| RF-JAN-02 | RF-JAN-01 | G0 | Bloqueado: RF-JAN-01, G0 |
| RF-JAN-03 | RF-JAN-02, RF-SPOT-03 | G0 | Bloqueado: RF-JAN-02, RF-SPOT-03, G0 |
| RF-VIS-01 | RF-API-01 | G0 | Bloqueado: RF-API-01, G0 |
| RF-VIS-02 | RF-OBS-01 | G0 | Bloqueado: RF-OBS-01, G0 |
| RF-VIS-03 | RF-VIS-01, RF-VIS-02 | G0 | Bloqueado: RF-VIS-01, RF-VIS-02, G0 |
| RF-OBS-01 | RF-SPOT-01 | G0 | Bloqueado: RF-SPOT-01, G0 |
| RF-OBS-02 | RF-OBS-01, RF-API-02 | G0 | Bloqueado: RF-OBS-01, RF-API-02, G0 |
| RF-OBS-03 | RF-OBS-02, RF-VIS-02 | G0 | Bloqueado: RF-OBS-02, RF-VIS-02, G0 |
| RF-ALT-01 | RF-API-02 | G0 | Bloqueado: RF-API-02, G0 |
| RF-ALT-02 | RF-ALT-01 | G0 | Bloqueado: RF-ALT-01, G0 |
| RF-ALT-03 | RF-ALT-02, RF-PERF-02 | G0 | Bloqueado: RF-ALT-02, RF-PERF-02, G0 |
| RF-DESK-01 | RF-JAN-03, RF-SPOT-03, RF-PERF-03 | G0 | Bloqueado: RF-JAN-03, RF-SPOT-03, RF-PERF-03, G0 |
| RF-DESK-02 | RF-SPOT-01, RF-PERF-01, RF-DESK-03 | G0 | Bloqueado: RF-SPOT-01, RF-PERF-01, RF-DESK-03, G0 |
| RF-DESK-03 | RF-AUT-03, RF-API-02, RF-SPOT-01, RF-PERF-01 | G0 | Bloqueado: RF-AUT-03, RF-API-02, RF-SPOT-01, RF-PERF-01, G0 |
| RF-MOB-01 | RF-API-02, RF-PERF-02, RF-DESK-03 | G0 | Bloqueado: RF-API-02, RF-PERF-02, RF-DESK-03, G0 |
| RF-MOB-02 | RF-MOB-01, RF-JAN-03 | G0 | Bloqueado: RF-MOB-01, RF-JAN-03, G0 |
| RF-MOB-03 | RF-MOB-01, RF-API-03, RF-AUT-02 | G0 | Bloqueado: RF-MOB-01, RF-API-03, RF-AUT-02, G0 |

### Sequência sugerida sem dependências circulares

1. SEG-01 e AUT-01; depois AUT-02, AUT-03, SEG-02 e SEG-03, respeitando a tabela.
2. API-01; depois API-02 e API-03. Validar o gate G0 e só então permitir partilha.
3. SPOT-01 e PERF-01; depois SPOT-02, SPOT-03, PERF-02 e PERF-03, respeitando a tabela.
4. DESK-03 e MOB-01 podem iniciar após os seus pré-requisitos; JAN-01, JAN-02 e JAN-03 permitem completar DESK-01 e MOB-02. DESK-02 depende de DESK-03; MOB-03 depende de MOB-01. A continuidade entre dispositivos é validada com autenticação em ambos.
5. VIS-01 e OBS-01; depois VIS-02 e OBS-02; finalmente VIS-03 e OBS-03.
6. ALT-01, ALT-02 e ALT-03. Tecnicamente ALT-01 pode iniciar após G0; fica nesta posição por prioridade de produto.

As dependências são requisitos de conclusão, não uma obrigação de executar tudo em série: linhas independentes podem avançar na mesma fase após G0. Os resumos e detalhes opcionais do diário estão incluídos em OBS-03; a arquitetura de backend está detalhada em API-01–03, sem criar requisitos duplicados.
