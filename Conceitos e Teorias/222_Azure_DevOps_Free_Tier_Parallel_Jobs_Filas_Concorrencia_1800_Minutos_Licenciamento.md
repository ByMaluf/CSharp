# Aula 222 — Azure DevOps: Free Tier, Parallel Jobs, filas e limites mensais

> **Fonte:** transcrição da aula (5min42s).
> **Objetivo:** compreender a concessão de capacidade hospedada, a concorrência de jobs e o consumo da franquia mensal.
> **Pré-requisito:** [Aula 221 — Azure DevOps e agentes](221_Azure_DevOps_Organizacoes_Repos_Boards_Pipelines_Microsoft_Hosted_Self_Hosted_Parallel_Jobs.md).
> Os valores apresentados correspondem à concessão demonstrada na aula. Exemplos adicionais são didáticos; não houve execução de pipelines nem verificação em tempo real de preços e condições comerciais.

## 1. Contexto: aprovação da solicitação

Na aula anterior, o professor solicitou a concessão gratuita para executar jobs em máquinas da Microsoft. Nesta aula, retorna dois dias úteis depois e confirma a liberação. O formulário indicava dois a três dias úteis. Experiências anteriores mais rápidas não constituem garantia de prazo.

## 2. A confirmação não depende de e-mail

O professor não recebeu a mensagem de confirmação que esperava. Identificou a mudança diretamente no portal. A ausência de e-mail, portanto, não demonstra que a solicitação esteja pendente.

Caminho:

1. Acessar a organização em https://dev.azure.com/.
2. Abrir Organization settings.
3. Localizar Pipelines → Parallel jobs.
4. Conferir a categoria de projetos privados e Microsoft-hosted.
5. Verificar a capacidade concedida.

A interface pode variar conforme idioma e versão.

## 3. Antes e depois da concessão

| Informação | Antes | Depois |
|---|---|---|
| Microsoft-hosted para projetos privados | Zero vagas | Uma vaga gratuita |
| Capacidade mensal gratuita | Sem concessão | Até 1.800 minutos |
| Possibilidade de iniciar jobs hospedados | Não, sem capacidade alternativa | Sim, observados os limites |

O termo Free Tier significa modalidade gratuita. A concessão é capacidade de execução, não autorização irrestrita de acesso aos repositórios ou aos recursos de deploy.

## 4. Duas dimensões independentes

A tela mostra uma vaga de parallel job e 1.800 minutos por mês. São limites diferentes:

- Concorrência: quantos jobs elegíveis podem executar simultaneamente.
- Franquia: quanto tempo de execução hospedada pode ser consumido no período mensal.

Uma vaga não significa um único pipeline cadastrado. A franquia não significa que um job possa durar 1.800 minutos ininterruptos.

## 5. Pipeline, run, stage, job e step

| Conceito | Definição |
|---|---|
| Pipeline | Definição do fluxo automatizado |
| Run | Instância de execução da definição |
| Stage | Agrupamento lógico de jobs |
| Job | Unidade de trabalho agendada para execução |
| Step | Instrução dentro de um job |
| Task | Step reutilizável fornecido pela plataforma ou extensão |
| Agent | Componente que executa um job |
| Parallel job | Capacidade licenciada de concorrência |

```text
Pipeline (definição)
└── Run (execução)
    ├── Stage Build
    │   └── Job Compile
    │       ├── Step Restore
    │       └── Step Build
    └── Stage Test
        └── Job Tests
            └── Step Test
```

A definição pode ser executada muitas vezes, originando runs distintos.

## 6. O que significa uma vaga de Parallel Job?

Significa que, na categoria de capacidade considerada, apenas um job pode ocupar a vaga por vez. A organização pode ter várias definições e várias runs pendentes.

A explicação do professor de que apenas um pipeline executa por vez é válida como aproximação quando cada pipeline possui um único job que usa essa mesma capacidade. Não é uma regra geral para pipelines com múltiplos jobs, aprovações, dependências ou pools distintos.

## 7. Concorrência não exige início no mesmo instante

Dois jobs são concorrentes quando seus intervalos de execução se sobrepõem, mesmo que tenham começado em horários diferentes.

Exemplo: A começa às 10h00 e termina às 10h10. B começa às 10h05 e termina às 10h15. Há cinco minutos de sobreposição. Não é necessário que ambos comecem exatamente no mesmo instante.

Com uma vaga hospedada, esses dois jobs não podem ocupar simultaneamente a mesma capacidade.

## 8. Fila de execução

Quando um job elegível não encontra capacidade disponível, ele aguarda. Ao liberar a vaga, o agendador pode iniciar outro job elegível.

Exemplo idealizado com uma vaga:

```text
Minutos   0         10        20        30
Job A     [=========]
Job B     aguardando[=========]
Job C     aguardando----------[=========]
```

A ordem real pode depender de dependências, disponibilidade, demandas e políticas do serviço. Não se deve assumir FIFO estrito nem usar a fila como mecanismo de sincronização de aplicações.

## 9. Sucesso e falha liberam capacidade

Quando um job termina com sucesso ou falha, sua vaga deixa de estar ocupada após a finalização. Cancelamentos também podem liberar capacidade após o encerramento efetivo. Isso não significa que jobs dependentes de um job com falha executarão: suas condições determinam o comportamento.

Um job de outra run, independente e elegível, pode iniciar mesmo que o anterior tenha falhado.

## 10. Uma run não reserva necessariamente a vaga até o fim

Considere a run A com Build e Deploy, e uma aprovação manual entre eles. Após Build terminar, a run pode permanecer aguardando aprovação sem ocupar um agente hospedado. Enquanto isso, o job de Build da run B pode executar.

Assim, duas runs podem estar em andamento no mesmo período, embora apenas um job hospedado esteja efetivamente executando.

## 11. Exemplo YAML: pipeline de um job

```yaml
trigger:
- main

pool:
  vmImage: ubuntu-latest

steps:
- script: dotnet restore
  displayName: Restaurar dependências
- script: dotnet build --configuration Release --no-restore
  displayName: Compilar
- script: dotnet test --configuration Release --no-build
  displayName: Testar
```

O Azure Pipelines admite um job implícito. Os três steps não consomem três vagas simultâneas: pertencem ao mesmo job. Pressupõe SDK compatível e solution localizável.

## 12. Exemplo YAML: jobs independentes

```yaml
trigger: none

pool:
  vmImage: ubuntu-latest

jobs:
- job: JobA
  steps:
  - script: echo "Executando A"

- job: JobB
  steps:
  - script: echo "Executando B"
```

Os jobs são independentes. Com duas vagas e agentes disponíveis, podem executar em paralelo. Com uma vaga, um aguarda enquanto o outro executa. A ordem textual não é uma dependência.

## 13. Dependências explícitas

```yaml
jobs:
- job: Build
  steps:
  - script: echo "Build"

- job: Deploy
  dependsOn: Build
  steps:
  - script: echo "Deploy"
```

Mesmo que existam várias vagas, Deploy depende de Build e, por padrão, do seu sucesso. O exemplo demonstra agendamento, não um deploy real. Em um fluxo real, publique e recupere artefatos entre jobs conforme necessário, pois agentes hospedados não compartilham automaticamente o mesmo disco.

## 14. O significado de 1.800 minutos por mês

A franquia observada equivale a 30 horas mensais de execução hospedada:

```text
1.800 / 60 = 30 horas
```

O consumo é acumulado pelas execuções elegíveis na organização, não separado para cada definição ou desenvolvedor. O tempo de espera na fila não deve ser confundido com tempo de execução em agente.

## 15. Exemplo apresentado pelo professor

| Pipeline | Duração por execução | Execuções | Consumo |
|---|---:|---:|---:|
| A | 10 min | 3 | 30 min |
| B | 20 min | 1 | 20 min |
| Total | | 4 | 50 min |

Saldo teórico: 1.800 - 50 = 1.750 minutos.

Percentual consumido: 50 / 1.800 × 100 ≈ 2,78%.

O cálculo pressupõe pipelines de um job ou durações que já representam o consumo total de jobs.

## 16. Fórmula geral

Consumo mensal = soma das durações contabilizadas de todos os jobs elegíveis.

Para jobs de duração constante, consumo = duração × número de execuções. Para durações variáveis, some cada execução individualmente.

Exemplo: 60 builds de 12 minutos e 20 testes de 15 minutos:

- Builds: 720 minutos.
- Testes: 300 minutos.
- Total: 1.020 minutos.
- Saldo: 780 minutos.

## 17. Tempo de execução versus tempo decorrido

Dois jobs independentes de dez minutos, executados simultaneamente, podem terminar em dez minutos de relógio, mas representam vinte minutos de execução agregada. Com uma vaga, os mesmos jobs podem levar vinte minutos de relógio e consumir vinte minutos de execução.

A comparação é conceitual: a cobrança efetiva depende da modalidade contratada e das regras aplicáveis. A modalidade gratuita demonstrada possui apenas uma vaga.

## 18. Quantas execuções cabem na franquia?

| Consumo por run | Runs completas teóricas |
|---:|---:|
| 5 min | 360 |
| 10 min | 180 |
| 15 min | 120 |
| 20 min | 90 |
| 30 min | 60 |
| 60 min | 30 |

Fórmula: parte inteira de 1.800 dividido pelo consumo por run. A tabela assume que não há outros jobs consumindo a franquia e que a duração permanece constante.

## 19. Simulação de rotina de desenvolvimento

Uma equipe realiza dez execuções diárias de oito minutos durante 22 dias úteis:

```text
10 × 8 × 22 = 1.760 minutos
Saldo = 40 minutos
```

Uma franquia suficiente para um projeto pequeno pode se tornar insuficiente quando a frequência de commits, a quantidade de projetos ou a duração dos testes aumenta.

## 20. Jobs com falha também consomem recursos

Uma compilação que falha após cinco minutos já utilizou infraestrutura. O fato de a execução não produzir um artefato válido não torna o tempo utilizado gratuito em relação à franquia. Reexecuções também devem ser consideradas no planejamento.

## 21. Limite mensal versus timeout individual

A franquia mensal e a duração máxima de um job são restrições diferentes. A documentação tradicional da modalidade gratuita Microsoft-hosted para projetos privados também prevê limite de duração por job, normalmente 60 minutos. Esse valor é um complemento técnico e não foi apresentado na transcrição; confirme a regra vigente na documentação oficial.

Configurar timeoutInMinutes não permite ultrapassar limites impostos pelo serviço ou pela modalidade de capacidade.

## 22. E quando a franquia acaba?

O professor apresenta duas opções: contratar capacidade adicional ou esperar a renovação mensal. Tecnicamente, a oferta paga costuma ser contratada por parallel job, não como simples compra avulsa de minutos. A modalidade paga hospedada pode remover a franquia mensal e possuir outros limites de duração. Verifique condições vigentes antes de contratar.

Uma terceira alternativa arquitetural é utilizar agentes self-hosted, desde que exista capacidade própria disponível e infraestrutura adequada. Isso não aumenta a franquia Microsoft-hosted; utiliza outra categoria de execução.

## 23. Capacidade por organização

A concessão não pertence exclusivamente ao CashFlow. Outros projetos privados da mesma organização que utilizem a mesma capacidade hospedada podem disputar a vaga e consumir a franquia. A capacidade de projetos públicos e a de self-hosted devem ser analisadas separadamente.

## 24. Relação com Azure DevOps Server

A concessão discutida pertence ao Azure DevOps Services. Em uma instalação on-premises de Azure DevOps Server, o modelo de agentes e licenciamento é diferente. Não se deve aplicar automaticamente o limite de 1.800 minutos ao servidor próprio.

## 25. Estratégias de eficiência

- Evitar builds redundantes e triggers duplicados.
- Usar filtros de paths quando adequados.
- Avaliar cache de dependências.
- Medir duração dos testes e etapas de build.
- Cancelar runs obsoletas quando a estratégia permitir.
- Separar CI de deploy conforme requisitos de aprovação.
- Não remover testes essenciais apenas para economizar minutos.

O objetivo é reduzir desperdício sem comprometer qualidade ou segurança.

## 26. Diagnóstico: job em fila ou bloqueado

| Situação | Verificação |
|---|---|
| Nenhum job hospedado inicia | Concessão e capacidade disponível |
| Job aguarda enquanto outro executa | Concorrência da categoria |
| Job aguarda aprovação | Checks e dependências |
| Job não encontra agente | Pool, demandas e disponibilidade |
| Franquia esgotada | Uso mensal e modalidade |
| Job interrompido por duração | Timeout e limite do serviço |

Nem todo estado de espera significa falta de parallel jobs. Consulte o motivo apresentado pela plataforma.

## 27. Exercícios de fixação

**1. Uma organização possui uma vaga hospedada e dez pipelines cadastrados. Isso é permitido?** Sim. A vaga limita jobs concorrentes, não a quantidade de definições.

**2. Três runs de um job de 12 minutos consomem quanto?** 36 minutos, supondo duração integral contabilizada.

**3. Um job falha. A vaga fica bloqueada para sempre?** Não. Após finalização, outro job elegível pode utilizar a vaga.

**4. Duas runs podem estar em andamento com uma vaga?** Sim, por exemplo quando uma aguarda aprovação e a outra executa um job.

**5. Com 1.800 minutos e jobs de 25 minutos, quantos cabem?** 72, na ausência de outros consumos.

**6. A ausência de e-mail prova que a concessão não ocorreu?** Não. Consulte Parallel jobs.

**7. Ter três agentes próprios garante três jobs simultâneos?** Não. Também é necessário possuir capacidade correspondente.

## 28. Glossário

| Termo | Significado |
|---|---|
| Free Tier | Modalidade gratuita |
| Grant | Concessão de capacidade |
| Queue | Fila de execução |
| Concurrency | Sobreposição temporal de execuções |
| Quota | Limite de consumo |
| Timeout | Limite de duração |
| Microsoft-hosted | Infraestrutura administrada pela Microsoft |
| Self-hosted | Infraestrutura administrada pela equipe |
| Pipeline run | Instância de execução do pipeline |

## 29. Resumo mental

```text
Concessão gratuita
├── 1 vaga hospedada → concorrência de jobs
└── 1.800 min/mês → consumo agregado
    ├── jobs bem-sucedidos
    ├── jobs com falha
    └── reexecuções
```

Uma vaga controla quantos jobs executam simultaneamente. A franquia controla quanto tempo pode ser consumido durante o mês. São restrições independentes. Uma run pode conter vários jobs e períodos de espera.

## 30. Referências oficiais para aprofundamento

- [Parallel jobs e licenciamento](https://learn.microsoft.com/azure/devops/pipelines/licensing/concurrent-jobs)
- [Jobs e dependências](https://learn.microsoft.com/azure/devops/pipelines/process/phases)
- [Microsoft-hosted agents](https://learn.microsoft.com/azure/devops/pipelines/agents/hosted)
- [Agentes do Azure Pipelines](https://learn.microsoft.com/azure/devops/pipelines/agents/agents)

A aula demonstra a aprovação e explica a franquia. Não implementa um pipeline do CashFlow. Os exemplos YAML e simulações são complementos didáticos não executados. As referências são fornecidas para consulta, sem validação ao vivo das condições comerciais.
