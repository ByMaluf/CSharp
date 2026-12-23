# Aula 230 — Azure DevOps: Projects, Azure Repos, branches e Secure Files

> Fonte: transcrição de 12min07s. Continuação da [Aula 229](229_AppSettings_Production_Release_Environment_ConnectionString_JWT_TLS_Secrets_Docker.md). Objetivo: preparar o projeto CashFlow para CI/CD. A aula demonstra a criação do projeto, importação Git, criação de develop e upload de configuração secreta. Não demonstra execução de pipeline. Exemplos complementares não executados.

## 1. Contexto arquitetural

Azure DevOps gerencia o ciclo de desenvolvimento; Azure Portal administra infraestrutura de nuvem. O código, tarefas e pipelines ficam no primeiro; ACR, MySQL e futura hospedagem ficam no segundo. Uma integração autorizada será necessária para publicar e implantar imagens.

## 2. Organização, projeto e repositório

| Escopo | Responsabilidade |
|---|---|
| Organização | Políticas globais, usuários, capacidade de pipelines |
| Projeto | Colaboração, equipes, boards, pipelines e repositórios |
| Repositório | Código, commits, branches e tags Git |
| Branch | Referência móvel para um commit |

Uma organização pode conter vários projetos e um projeto pode conter vários repositórios. Não confundir projeto Azure DevOps com projeto .csproj.

## 3. Visibilidade pública e privada

O professor observa que a criação de projetos públicos está desabilitada. Na interface demonstrada, acessa Organization Settings > Policies, habilita Allow public projects, salva e retorna à criação. Essa configuração permite escolher a visibilidade; não torna todos os projetos públicos automaticamente. A disponibilidade da opção pode variar conforme políticas, organização e mudanças do produto.

## 4. Segurança da visibilidade

Projeto público permite leitura anônima de conteúdo disponibilizado publicamente, não apenas a quem recebeu o link. Pode ser descoberto e indexado. Projeto privado não significa acesso exclusivo ao criador: membros autorizados e administradores podem acessar conforme permissões. Tornar público um projeto exige revisar histórico Git, documentação, work items, logs e artefatos expostos.

## 5. Permissões de colaboração

Convidar alguém não concede automaticamente escrita irrestrita. Grupos, nível de acesso, permissões de repositório e branch policies determinam ações possíveis. Readers, Contributors e Project Administrators representam papéis distintos. Aplique menor privilégio e revise permissões efetivas, incluindo herança.

## 6. Criação demonstrada

O professor cria o projeto CashFlow, público, sem descrição. A página inicial passa a apresentar o projeto. Não é necessário torná-lo público para implementar CI/CD. Para código corporativo, a escolha usual é privado, conforme política institucional.

## 7. Organization Settings versus Project Settings

| Organização | Projeto |
|---|---|
| Políticas de visibilidade | Configurações de equipes |
| Usuários e políticas globais | Repositórios e permissões locais |
| Capacidade de parallel jobs | Service connections e pipelines |
| Agent pools organizacionais | Acesso do projeto a pools |

A localização exata de opções pode variar. Antes de alterar uma configuração, confirme o escopo para evitar impactos em outros projetos.

## 8. Serviços apresentados

Boards gerencia work items e acompanhamento de tarefas; Repos hospeda Git; Pipelines orquestra build, testes e deploy. GitHub e Azure Repos implementam Git, mas suas funcionalidades de colaboração e autorização são específicas de cada plataforma.

## 9. Importação do GitHub

No Azure Repos vazio, o professor seleciona Import repository, copia a URL do repositório público GitHub e inicia a importação. O histórico, pastas, código e README aparecem no destino. A única branch observada inicialmente é master.

## 10. Importar não é sincronizar

A importação copia objetos e referências Git suportados naquele momento. Não cria sincronização bidirecional contínua. Commits posteriores no GitHub não aparecem automaticamente no Azure Repos e vice-versa. Issues, pull requests, configurações de proteção, secrets e workflows executáveis da plataforma não são migrados como metadados Git. Arquivos YAML versionados podem ser copiados como arquivos, mas não ativam automaticamente serviços equivalentes.

```mermaid
flowchart LR
 G[GitHub] -->|Importação pontual| A[Azure Repos]
 A --> P[Azure Pipelines]
```

## 11. Autenticação de repositório privado

A aula sugere usuário e senha. Para GitHub.com, a senha normal da conta não é aceita para autenticação Git por HTTPS. Use credencial suportada, como token de acesso com escopo mínimo e validade limitada, conforme o mecanismo de importação. Não insira tokens em URLs versionadas, logs ou exemplos públicos. Revogue credenciais temporárias quando não forem mais necessárias.

## 12. Remotes Git

Exemplo complementar, com URLs fictícias:

```bash
git remote -v
git remote add azure https://dev.azure.com/ORGANIZACAO/CashFlow/_git/CashFlow
git fetch azure
git branch -r
```

Um remote é uma referência configurada para outro repositório. Adicionar remote não sincroniza automaticamente. Defina uma fonte de verdade para evitar divergências e conflitos. Não execute push em destinos reais sem verificar branch e autorização.

## 13. O que é uma branch?

Uma branch Git é uma referência móvel a um commit. Criar develop a partir de master faz ambas apontarem inicialmente para o mesmo commit; não duplica fisicamente todo o repositório. Novos commits podem avançar uma referência independentemente da outra.

```mermaid
flowchart LR
 A[Commit A] --> B[Commit B]
 B --> C[Commit C]
 M[master] -.-> B
 D[develop] -.-> C
```

## 14. Criação de develop

O professor usa Repos > Branches ou o seletor de branches, seleciona New branch, informa develop e escolhe master como base. Após a criação, ambas são exibidas. Equivalente conceitual em Git local, após clonar o repositório correto:

```bash
git switch master
git pull --ff-only
git switch -c develop
git push -u origin develop
```

Pressupõe origin apontando para o Azure Repos e ausência de develop local/remota. Não foi executado.

## 15. Estratégia de branches do curso

develop recebe desenvolvimento e correções; master recebe alterações consideradas prontas após testes. O professor pretende disparar pipeline de publicação e deploy após merge em master. Trata-se de estratégia simplificada inspirada em GitFlow, não GitFlow completo.

## 16. GitFlow, GitHub Flow e trunk-based development

| Estratégia | Característica |
|---|---|
| GitFlow | Branches duradouras main/master e develop, além de feature, release e hotfix |
| GitHub Flow | Branches curtas e PR para branch principal |
| Trunk-based | Integração frequente em trunk, branches curtas quando utilizadas |
| Curso | develop e master, promoção por merge |

Não existe estratégia universalmente melhor. Frequência de entrega, tamanho do time, automação e exigências de governança orientam a escolha.

## 17. Feature branches e pull requests

Em equipes, uma melhoria pode nascer em feature/relatorio a partir de develop e retornar por PR. PR é uma proposta de integração, com revisão, comentários e validações. Merge é a operação Git que integra históricos. Não são sinônimos.

```mermaid
flowchart LR
 F[feature/relatorio] -->|PR e testes| D[develop]
 D -->|PR de promoção| M[master]
 M -->|Trigger CI/CD| P[Pipeline]
 P -->|Imagem| R[ACR]
 R --> H[Produção]
```

O curso ainda não criou feature branches, PRs ou políticas; o diagrama inclui recomendações.

## 18. Branch policies

Proteja branches relevantes com revisores mínimos, build validation, resolução de comentários e controle de bypass, conforme necessidade. No Azure Repos Git, a validação automática de PR por YAML é normalmente configurada por branch policy de build validation, não pelo gatilho YAML pr utilizado em outros provedores. Permissões de bypass precisam ser controladas.

## 19. Master não é necessariamente produção

A afirmação de que master é cópia exata da versão em produção descreve uma intenção. Pipeline pode falhar, aguardar aprovação ou sofrer rollback. O estado real deve ser rastreado por commit, build, digest da imagem e registro de deployment. A branch representa código, não o estado completo da infraestrutura, banco e configuração.

## 20. CI, Continuous Delivery e Continuous Deployment

CI integra mudanças frequentemente e valida por build/testes. Continuous Delivery mantém alterações prontas para entrega, podendo exigir aprovação. Continuous Deployment automatiza a implantação de mudanças aprovadas pelos controles automatizados. A aula anuncia esses conceitos, mas não implementa pipelines.

Exemplo ilustrativo de trigger de CI:

```yaml
trigger:
  branches:
    include:
    - master
```

O trigger apenas inicia a execução configurada; não realiza deploy por si só.

## 21. Library e Secure Files

O professor acessa Pipelines > Library > Secure files, seleciona o botão de adição, Browse, escolhe appsettings.Production.json e confirma upload. Depois exclui sua cópia local. Secure Files é um recurso protegido para arquivos usados por pipelines, como certificados e configurações sensíveis. Não confundir com Variable Groups, que armazenam pares chave-valor.

## 22. O que Secure Files protege?

Protege armazenamento e acesso controlado dentro do Azure DevOps. A interface não oferece edição ou visualização direta do conteúdo como editor de texto. Pipelines autorizados podem baixar e ler o arquivo; portanto, não é um cofre que impede todo acesso ao conteúdo. Controle também quem pode editar YAML, executar pipelines, administrar agentes e aprovar recursos.

## 23. DownloadSecureFile@1

Exemplo complementar, não executado:

```yaml
steps:
- task: DownloadSecureFile@1
  name: productionConfig
  inputs:
    secureFile: 'appsettings.Production.json'
- bash: |
    test -s "$CONFIG_PATH"
  displayName: Verificar presença do arquivo
  env:
    CONFIG_PATH: $(productionConfig.secureFilePath)
```

Pressupõe arquivo cadastrado e pipeline autorizado. A task disponibiliza secureFilePath como variável de saída e remove o arquivo baixado ao final do job, inclusive em falhas ou cancelamentos normais. A task é executada no início do stage conforme comportamento documentado. Cópias feitas pelo pipeline não recebem automaticamente a mesma limpeza. Nunca use cat ou echo para exibir segredos em logs.

## 24. Autorização e checks

Secure Files permite controlar acesso por funções de Library, permissões de pipeline e approvals/checks quando disponíveis. Autorize apenas pipelines necessários. Evite acesso aberto a todos os pipelines. Revisar código YAML é essencial: uma alteração maliciosa pode ler ou copiar o arquivo depois do download.

## 25. Atualização e recuperação

O professor explica que seria possível usar um pipeline especial para recuperar conteúdo e substituir o arquivo. Não é recomendado imprimir segredos em logs para isso. Secure Files não permite editar o conteúdo in-place; a substituição requer novo upload ou exclusão e recriação conforme fluxo adotado. Planeje a atualização das referências e permissões. Mantenha a fonte de verdade em cofre autorizado, com recuperação e rotação controladas. Excluir a única cópia local sem estratégia de recuperação pode dificultar manutenção.

## 26. Secure Files e Docker

Armazenar o JSON em Secure Files não torna seguro incorporá-lo à imagem Docker. Se o pipeline copiar o arquivo para o contexto e o publish o incluir, o segredo pode aparecer na imagem, camadas, cache ou artefatos. A abordagem recomendada é construir imagem sem segredos e injetar configuração em runtime, por exemplo por variáveis protegidas ou Azure Key Vault quando suportado.

## 27. Modelo de ameaça

| Risco | Controle |
|---|---|
| Projeto público com segredo histórico | Auditoria, rotação e revisão de exposição |
| YAML alterado para extrair arquivo | Revisão, branch policies, autorização restrita |
| Agente persistente com cópias residuais | Isolamento e limpeza de workspace |
| Segredo em logs | Não imprimir conteúdo; não confiar só em masking |
| Segredo na imagem | Injeção em runtime e revisão do Dockerfile |
| Perda da única cópia | Cofre e recuperação controlada |

## 28. Diagnóstico

Importação falha: conferir URL, credenciais, permissões e disponibilidade. Branch não aparece: conferir remote, fetch e projeto. Secure File não autorizado: conferir permissões do recurso e pipeline. Deploy não acompanha master: conferir execução, aprovação, imagem e registro de implantação.

## 29. Estado do curso

| Item | Estado |
|---|---|
| Projeto CashFlow público | Criado pelo professor |
| Azure Repos | Importado do GitHub |
| master e develop | Existentes |
| appsettings.Production.json | Enviado a Secure Files |
| Branch policies | Não demonstradas |
| Service connection | Não demonstrada |
| Pipeline CI/CD | Ainda não criado |
| Hospedagem e deploy | Ainda não demonstrados |

## 30. Exercícios comentados

1. Projeto público permite escrita anônima? **Não**, escrita depende de autorização.
2. Projeto privado só pode ser visto pelo criador? **Não**, membros autorizados também podem acessar.
3. Habilitar projetos públicos altera todos os existentes? **Não.**
4. Importar GitHub sincroniza alterações futuras? **Não.**
5. A senha normal GitHub serve para Git HTTPS? **Não**, utilize credencial suportada.
6. Criar branch duplica todos os arquivos fisicamente? **Não**, cria referência a commit.
7. Duas branches caracterizam GitFlow completo? **Não.**
8. PR e merge são sinônimos? **Não.**
9. master garante versão implantada? **Não**, verifique deployment.
10. Trigger YAML sozinho realiza deploy? **Não.**
11. Secure Files impede pipeline autorizado de ler conteúdo? **Não.**
12. A limpeza da task remove todas as cópias feitas manualmente? **Não.**
13. É seguro imprimir o JSON para recuperá-lo? **Não.**
14. Secure Files protege automaticamente segredos incorporados à imagem? **Não.**
15. O professor executou pipeline nesta aula? **Não**, preparou os recursos.

## 31. Referências e síntese

- [Azure DevOps projects](https://learn.microsoft.com/azure/devops/organizations/projects/create-project)
- [Importar repositório Git](https://learn.microsoft.com/azure/devops/repos/git/import-git-repository)
- [Branch policies](https://learn.microsoft.com/azure/devops/repos/git/branch-policies)
- [Secure Files](https://learn.microsoft.com/azure/devops/pipelines/library/secure-files)
- [DownloadSecureFile@1](https://learn.microsoft.com/azure/devops/pipelines/tasks/reference/download-secure-file-v1)
- [Git branches](https://git-scm.com/book/en/v2/Git-Branching-Branches-in-a-Nutshell)

Organização define governança, projeto organiza colaboração, Git controla versões e Secure Files fornece arquivos a pipelines autorizados. Referências indicadas para aprofundamento, não consultadas ao vivo. Exemplos não executados. Nenhum projeto Azure DevOps, branch do CashFlow, arquivo secreto ou pipeline real foi criado pelo autor destas notas.
