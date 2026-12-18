# Aula 221 — Azure DevOps: organizações, agentes e Parallel Jobs

> **Objetivo:** preparar a organização do CashFlow para a futura automação de build, testes e deploy.
>
> **Pré-requisito:** [Aula 220 — Introdução ao deploy](220_Introducao_Deploy_CashFlow_Azure_Producao_AppSettings_CI_CD_Pipelines_Docker.md).
>
> **Fonte:** transcrição da aula, aproximadamente 17 minutos. Os exemplos YAML, distinções de arquitetura e recomendações de segurança abaixo são complementos didáticos, não implementações executadas pelo professor. A interface e as condições comerciais podem mudar.

## 1. Por que criar a conta agora?

O módulo de publicação depende de uma infraestrutura capaz de executar tarefas automaticamente. O professor antecipa a criação da organização e a solicitação de capacidade hospedada porque a aprovação pode demorar. Nesta aula não se cria o projeto CashFlow nem se executa um pipeline: prepara-se o ambiente.

## 2. Azure e Azure DevOps não são a mesma coisa

| Plataforma | Finalidade | Exemplo |
|---|---|---|
| Microsoft Azure | Infraestrutura e serviços de nuvem | App Service, máquinas virtuais, bancos |
| Azure DevOps | Gerenciamento do ciclo de desenvolvimento | Repositórios, tarefas, pipelines |

É possível usar Azure DevOps para publicar em servidores locais, AWS ou outras plataformas. Também é possível publicar no Azure sem Azure DevOps. Uma assinatura Azure não é requisito geral para criar uma organização DevOps, embora possa ser necessária para contratar capacidade adicional ou provisionar recursos de destino.

## 3. DevOps como prática e como produto

DevOps é uma abordagem sociotécnica que aproxima desenvolvimento e operações, com colaboração, automação, feedback e responsabilidade compartilhada. Azure DevOps é um produto que oferece ferramentas para apoiar essa abordagem. Instalar a ferramenta não significa automaticamente adotar DevOps.

## 4. Serviços disponíveis

| Serviço | Responsabilidade |
|---|---|
| Azure Repos | Versionamento Git e colaboração por pull requests |
| Azure Boards | Work items, backlog, planejamento e acompanhamento |
| Azure Pipelines | Automação de build, testes e entrega |
| Azure Test Plans | Gerenciamento de testes manuais e exploratórios |
| Azure Artifacts | Feeds de pacotes, como NuGet |

Os três primeiros são particularmente relevantes para a introdução da aula. Test Plans e Artifacts são complementos para situar a plataforma.

## 5. Azure Repos e GitHub

Git é o sistema de controle de versão. GitHub e Azure Repos hospedam repositórios Git e oferecem serviços de colaboração. Um pipeline Azure pode consumir código do GitHub; não é necessário migrar o código apenas para usar Pipelines. A autorização da integração deve ser limitada aos repositórios necessários.

## 6. Criando a conta

1. Acesse https://azure.microsoft.com/products/devops/ ou https://dev.azure.com/.
2. Inicie o cadastro gratuito.
3. Utilize uma conta Microsoft ou a opção de autenticação GitHub, quando disponível.
4. Complete as informações solicitadas e a verificação humana.
5. Escolha o nome da organização e a região de armazenamento.
6. Aguarde o provisionamento.

O professor utiliza uma conta Outlook temporária e seleciona Estados Unidos. Isso não constitui requisito técnico do CashFlow. Para uma empresa, prefira identidade corporativa administrada e região adequada aos requisitos de dados.

## 7. Organização

A organização é o contêiner administrativo de projetos no Azure DevOps Services. Seu nome integra a URL, por exemplo:

```text
https://dev.azure.com/minha-organizacao/
```

Uma identidade pode participar de várias organizações. Uma organização pode conter vários projetos, usuários, políticas, pools e capacidade de execução.

## 8. Organização versus projeto versus repositório

```text
Organização
├── Projeto CashFlow
│   ├── Repositório da API
│   ├── Boards
│   └── Pipelines
└── Outro projeto
    ├── Repositórios
    └── Pipelines
```

Um projeto não é sinônimo de repositório: pode conter vários. O professor adia a criação do projeto nesta aula.

## 9. Configurações da organização

Em Organization settings, podem ser administrados nome, descrição, usuários, extensões, configurações de repositórios e capacidade de execução. Project settings tem escopo mais restrito. Antes de alterar uma configuração, verifique qual nível está sendo administrado.

## 10. Usuários, permissões e acesso

Adicionar uma identidade à organização não concede automaticamente acesso irrestrito a todos os projetos privados. A autorização depende de grupos, permissões, associação ao projeto e nível de acesso. A aula destaca a diferença de escopo; tecnicamente, associação à organização e autorização efetiva são conceitos distintos.

Princípio do menor privilégio: conceda somente o acesso necessário para executar a atividade. Não torne todo desenvolvedor administrador da organização.

## 11. Personal Access Token (PAT)

Um PAT é uma credencial para autenticar operações compatíveis com Azure DevOps, como integrações e acesso a APIs. Não é a senha da conta e não é necessário para toda operação. Prefira identidades de serviço ou mecanismos de autenticação modernos quando suportados. Limite escopos, validade e armazenamento; nunca versione tokens no Git. Nenhum PAT é criado nesta aula.

## 12. Extensões

O Marketplace disponibiliza extensões para ampliar a plataforma. Elas podem adicionar tarefas de pipeline, integrações e recursos de interface. Antes de instalar, avalie fornecedor, permissões, manutenção e política corporativa. Extensões executáveis podem participar da cadeia de suprimentos do software.

## 13. Branch padrão: main versus master

O professor altera a configuração de nome inicial para master por preferência pessoal. Ambos são nomes de branches Git, sem diferença intrínseca de funcionamento. A configuração de nome inicial para novos repositórios não renomeia automaticamente branches existentes. Triggers, políticas e referências precisam acompanhar qualquer renomeação.

## 14. O que é um pipeline?

Pipeline é uma definição de fluxo automatizado. Exemplo conceitual:

```text
Commit → Restore → Build → Test → Publish → Deploy
```

Restore recupera dependências; build compila; test verifica comportamento; publish prepara arquivos distribuíveis; deploy publica em um ambiente. Nem todo pipeline contém todas essas etapas.

## 15. Hierarquia do Azure Pipelines

```text
Pipeline
└── Stage
    └── Job
        └── Step (task ou script)
```

Um pipeline pode conter vários stages, cada stage vários jobs e cada job vários steps. YAML também permite omitir níveis explícitos quando a estrutura é simples. Steps de um job normalmente executam em sequência; jobs independentes podem executar simultaneamente se houver capacidade. Stages também podem ter dependências configuradas. A descrição sequencial da aula é uma simplificação introdutória.

## 16. O que é um agente?

Agente é o componente que recebe um job e executa seus steps em uma máquina. Ele precisa de ferramentas, acesso à rede, permissões e recursos adequados. O serviço Azure DevOps agenda e acompanha a execução; o agente realiza o trabalho.

```text
Azure DevOps (orquestração)
       ↓ job
Agente (execução)
       ↓ logs e resultado
Azure DevOps
```

O agente não é necessariamente o servidor onde a aplicação ficará hospedada.

## 17. Microsoft-hosted Agent

É um agente executado em infraestrutura administrada pela Microsoft. Em jobs hospedados convencionais, uma máquina virtual nova é disponibilizada para cada job, com uma imagem de ferramentas preinstaladas. Ao final, o ambiente é descartado. Isso reduz manutenção e dependência da máquina pessoal, mas exige atenção a imagens, limites, conectividade e persistência de artefatos.

## 18. Self-hosted Agent

É um agente instalado e administrado pelo usuário ou empresa. Pode estar em um PC, servidor dedicado, máquina virtual ou infraestrutura de nuvem própria. Não significa necessariamente on-premises.

A máquina deve permanecer disponível durante o job. A equipe é responsável por atualizações, SDKs, espaço em disco, segurança e isolamento. O ambiente pode manter arquivos entre execuções, o que permite cache mas também introduz risco de resíduos e dependências implícitas.

## 19. Comparação dos agentes

| Critério | Microsoft-hosted | Self-hosted |
|---|---|---|
| Administração | Microsoft | Equipe responsável |
| Ambiente | Normalmente descartável por job | Pode persistir |
| Ferramentas | Imagem disponibilizada | Instalação própria |
| Rede interna | Requer conectividade apropriada | Pode executar dentro da rede |
| Disponibilidade | Serviço hospedado | Depende da infraestrutura própria |
| Personalização | Limitada pela imagem e execução | Maior controle |
| Custos | Capacidade e franquias do serviço | Infraestrutura, manutenção e capacidade |

O professor prefere Microsoft-hosted para não manter seu computador ligado. Um servidor self-hosted dedicado também resolve essa dependência.

## 20. Azure DevOps Services versus Server

Azure DevOps Services é a oferta SaaS usada na aula. Azure DevOps Server é instalado e administrado pela organização. No Server, normalmente utilizam-se agentes próprios; não se deve presumir que a franquia hospedada ou o formulário de concessão do Services se aplique ao Server. O mecanismo de execução é semelhante, mas disponibilidade de funcionalidades, autenticação e licenciamento dependem da versão e implantação.

## 21. Agent pool

Pool é um agrupamento lógico de agentes elegíveis para receber jobs. O pipeline seleciona o pool; o agendador encontra um agente disponível e compatível com as demandas. Ter cinco agentes registrados não significa necessariamente poder executar cinco jobs simultâneos.

## 22. Parallel Jobs

Parallel job representa capacidade de execução concorrente, não quantidade de pipelines cadastrados, nem quantidade de steps. A capacidade é compartilhada na organização conforme as categorias e regras aplicáveis.

Exemplo: três jobs independentes, cada um com duração de dez minutos, e apenas uma vaga disponível. Em condições ideais, os jobs executam um por vez, levando cerca de trinta minutos. Com três vagas e três agentes elegíveis, podem terminar em aproximadamente dez minutos. Dependências, filas e preparação do ambiente podem alterar esses tempos.

## 23. Agentes versus capacidade

| Agentes disponíveis | Vagas simultâneas | Máximo teórico de jobs concorrentes |
|---:|---:|---:|
| 1 | 3 | 1 |
| 3 | 1 | 1 |
| 3 | 3 | 3 |

É necessário satisfazer tanto a disponibilidade de agentes quanto a capacidade autorizada. Um agente convencional executa um job por vez.

## 24. Projetos públicos e privados

Projetos públicos permitem visibilidade pública dos recursos que a plataforma expõe. Projetos privados restringem acesso a identidades autorizadas. Visibilidade não é equivalente a capacidade de execução. Na tela da aula, o professor observa:

| Categoria | Microsoft-hosted | Self-hosted |
|---|---:|---:|
| Público | 0 | Unlimited |
| Privado | 0 | 1 |

Esses são os valores observados naquela organização, não uma tabela universal de licenciamento vigente. Unlimited não elimina limitações físicas dos agentes.

## 25. Por que aparece zero?

A organização demonstrada não possui capacidade hospedada concedida. O professor explica que a Microsoft adotou restrições para reduzir abusos de recursos computacionais. Criar um pipeline não basta: sem vaga hospedada autorizada, o job não consegue iniciar nesse tipo de infraestrutura. Um agente self-hosted elegível é uma alternativa, desde que haja capacidade correspondente.

## 26. Solicitação de capacidade gratuita

Caminho apresentado: Organization settings → Pipelines → Parallel jobs.

A aula mostra um formulário de solicitação de concessão gratuita. São informados nome, e-mail da conta, nome da organização e visibilidade do projeto. O professor escolhe privado para o CashFlow e envia o formulário.

Referência oficial para localizar o procedimento e formulário: https://learn.microsoft.com/azure/devops/pipelines/licensing/concurrent-jobs

A URL exata do formulário não foi pronunciada na transcrição. Consulte a documentação oficial em vez de inferir o endereço exibido no vídeo.

## 27. Projetos públicos também podem ser elegíveis

A afirmação de que projetos públicos não recebem capacidade hospedada salvo quando são muito conhecidos é excessivamente categórica. Existem critérios próprios para concessões a projetos públicos/open source. Popularidade não é uma condição universal. A escolha de privado é a decisão do professor para este projeto, não uma exigência geral para executar pipelines hospedados.

## 28. Prazo e confirmação

O formulário exibido informa dois a três dias úteis. O professor relata experiências anteriores de aprovação em até um dia útil, algumas no mesmo dia. Isso não é garantia de prazo. O envio foi confirmado na aula; a aprovação não foi demonstrada. Após receber confirmação, consulte novamente Parallel jobs e verifique a capacidade efetiva.

## 29. Exemplo complementar: seleção de agente no YAML

Microsoft-hosted:

```yaml
pool:
  vmImage: ubuntu-latest

steps:
- script: dotnet --info
  displayName: Verificar SDK
```

Self-hosted:

```yaml
pool:
  name: MeuPool

steps:
- script: dotnet --info
  displayName: Verificar SDK
```

O primeiro solicita uma imagem hospedada; o segundo seleciona um pool próprio existente. São exemplos independentes, não o pipeline final do CashFlow. Para builds reproduzíveis, controle a versão do SDK e considere fixar a imagem quando apropriado.

## 30. Exemplo complementar: CI de uma API .NET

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
  displayName: Executar testes
```

Pressupõe uma solution localizável no diretório de trabalho e SDK compatível. O trigger precisa corresponder à branch real. Não há deploy neste exemplo. Não foi executado ou validado no ambiente CashFlow.

## 31. CI, entrega contínua e implantação contínua

CI integra mudanças frequentemente com verificações automatizadas. Continuous Delivery mantém versões aptas para publicação, podendo exigir aprovação. Continuous Deployment automatiza também a implantação das mudanças aprovadas pelas verificações. A capacidade do agente permite executar esses processos, mas não define por si só a estratégia.

## 32. Segurança e conectividade

Um agente pode executar código do repositório. Em self-hosted, isso pode expor arquivos, credenciais e rede interna se houver permissões excessivas. Use contas de serviço restritas, pools separados por confiança, proteção de branches e gerenciamento seguro de segredos. Não execute código não confiável em agentes privilegiados. Para deploy, a conectividade com o destino deve ser planejada independentemente do tipo de agente.

## 33. Diagnóstico de problemas

| Sintoma | Verificação |
|---|---|
| Job hospedado não inicia | Capacidade em Parallel jobs |
| Job próprio permanece em fila | Pool, agente online, capacidade e demands |
| SDK não encontrado | Imagem ou instalação do SDK |
| Pipeline não dispara | Trigger, branch e políticas |
| Deploy não acessa destino | Rede, DNS, firewall e credenciais |

Não confunda ausência de capacidade com erro de compilação: o primeiro impede o início do job; o segundo ocorre durante a execução.

## 34. Exercícios de fixação

1. Uma organização possui quatro agentes próprios e uma vaga de execução. Quantos jobs podem executar simultaneamente? **Um**, assumindo a mesma categoria de capacidade.
2. É necessário hospedar o código no Azure Repos para usar Azure Pipelines? **Não**, GitHub também pode ser integrado.
3. Desligar o computador pessoal interrompe um job Microsoft-hosted? **Não**, se ele já está sendo executado na infraestrutura hospedada.
4. Um projeto privado exige necessariamente agente próprio? **Não**.
5. Enviar o formulário garante aprovação? **Não**.
6. Qual a diferença entre agente e destino de deploy? **O agente executa as instruções; o destino hospeda a aplicação.**

## 35. Resumo mental

Organização contém projetos. Projetos contêm recursos como repositórios e pipelines. Pipelines definem jobs e steps. Pools agrupam agentes. Agentes executam jobs. Parallel jobs limitam a concorrência autorizada. O destino de deploy é independente da máquina executora.

## 36. Referências para aprofundamento

- [Azure DevOps](https://learn.microsoft.com/azure/devops/user-guide/what-is-azure-devops)
- [Agentes do Azure Pipelines](https://learn.microsoft.com/azure/devops/pipelines/agents/agents)
- [Parallel jobs](https://learn.microsoft.com/azure/devops/pipelines/licensing/concurrent-jobs)
- [Jobs](https://learn.microsoft.com/azure/devops/pipelines/process/phases)
- [Stages](https://learn.microsoft.com/azure/devops/pipelines/process/stages)

As referências são indicações de documentação oficial para consulta; não houve verificação ao vivo de preços, franquias ou formulário nesta elaboração.
