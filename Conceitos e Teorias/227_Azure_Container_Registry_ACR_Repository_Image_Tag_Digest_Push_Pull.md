# Aula 227 — Azure Container Registry (ACR)

> Fonte: transcrição de 4min51s. Continuação da [Aula 226](226_Azure_Portal_Subscriptions_Billing_Cost_Management_Budgets_Resource_Groups_Ambientes.md).
> Objetivo: criar o registry privado que armazenará as imagens Docker do CashFlow. A aula demonstra o provisionamento do ACR Basic, mas não realiza build, push, pull ou integração efetiva com o pipeline. Os exemplos adicionais são complementos didáticos não executados.

## 1. Por que precisamos de um registry?

O Dockerfile descreve como construir a imagem da API. Após o build, a imagem precisa ser distribuída ao ambiente que executará a aplicação. Um registry centraliza esse armazenamento e permite que agentes CI/CD publiquem imagens e que serviços de hospedagem as recuperem.

## 2. Construir, distribuir e executar

| Operação | Componente | Resultado |
|---|---|---|
| Build | Docker / BuildKit | Imagem construída |
| Push | Cliente Docker e registry | Imagem publicada |
| Pull | Cliente ou plataforma de hospedagem | Imagem recuperada |
| Run | Runtime de contêiner | Processo da API em execução |

Criar um registry não inicia a API nem constrói imagens automaticamente.

## 3. Fluxo pretendido do CashFlow

```mermaid
flowchart LR
 A[Git: código e Dockerfile] --> B[Azure Pipelines]
 B --> C[Build e testes]
 C --> D[Docker build]
 D -->|Push| E[Azure Container Registry]
 E -->|Pull| F[Hospedagem da API]
 F --> G[MySQL]
```

A hospedagem e o banco ainda não foram provisionados nesta aula. O fluxo é conceitual.

## 4. O que é Azure Container Registry?

ACR é um serviço gerenciado Azure para armazenamento e distribuição de imagens de contêiner e outros artefatos compatíveis com OCI. Pode ser usado com Docker e outras ferramentas compatíveis. É diferente do Azure Container Instances, Container Apps ou App Service, que podem executar aplicações.

## 5. Registry, Repository, Image, Tag e Digest

| Termo | Definição |
|---|---|
| Registry | Serviço que armazena e distribui artefatos |
| Repository | Coleção de manifestos identificada por um nome |
| Image | Artefato que contém filesystem em camadas e configuração |
| Tag | Referência legível para um manifesto ou índice |
| Digest | Identificador criptográfico do conteúdo referenciado |
| Container | Instância executável criada a partir da imagem |

Repository no ACR não é um repositório Git: armazena artefatos, não histórico de código-fonte.

## 6. Anatomia de uma referência

Exemplo fictício:

```text
meucashflowlab.azurecr.io/cashflow-api:1.0.0
|______________________| |__________| |___|
       Login server       Repository   Tag
```

O login server deve ser copiado da página Overview do registry real. Não presuma que o nome transcrito seja o endereço efetivamente atribuído. O exemplo usa o formato convencional; configurações de DNS podem produzir nomes diferentes.

## 7. Manifestos e camadas

Uma imagem é descrita por um manifesto que referencia a configuração e as camadas por digest. Um índice OCI pode referenciar manifestos de diferentes plataformas, como linux/amd64 e linux/arm64. Camadas idênticas podem ser reutilizadas, reduzindo transferências e armazenamento redundante.

```mermaid
flowchart TD
 T[Tag 1.0.0] --> M[Manifesto]
 M --> C[Configuração]
 M --> L1[Camada base]
 M --> L2[Camada runtime]
 M --> L3[Artefatos da API]
```

## 8. As três vantagens apresentadas pelo professor

- Segurança: acesso controlado às imagens.
- Histórico: possibilidade de acompanhar versões e datas.
- Integração: publicação automatizada pelo Azure DevOps.

Essas vantagens dependem de configuração adequada. O registry não garante por si só retenção de todas as versões, ausência de vulnerabilidades ou integração automática.

## 9. Segurança: autenticação e autorização

Autenticação identifica o usuário ou workload. Autorização determina quais operações pode realizar. Convidar alguém para o tenant Azure não concede automaticamente acesso ao conteúdo do ACR. É necessário atribuir permissões apropriadas e permitir conectividade de rede.

O endpoint pode ser acessível pela internet e ainda exigir autenticação. Acesso público de rede não equivale a acesso anônimo às imagens.

## 10. Control plane versus data plane

O control plane permite administrar o recurso Azure, como consultar ou alterar configurações. O data plane permite operações sobre artefatos, como push e pull. Uma permissão administrativa não deve ser confundida com autorização para acessar imagens. O conjunto efetivo depende das funções e do modo de permissões configurado no registry.

## 11. Identidades e menor privilégio

| Ator | Necessidade |
|---|---|
| Pipeline de build | Publicar imagens |
| Hospedagem | Recuperar imagens |
| Desenvolvedor | Consultar ou publicar conforme atribuição |
| Administrador | Gerenciar configuração e acesso |

No modo RBAC tradicional, AcrPush e AcrPull são exemplos de funções de publicação e leitura. Registries configurados para permissões de repositório com ABAC utilizam funções específicas, como Container Registry Repository Writer e Reader. Confira o modo real antes de atribuir funções. Evite habilitar a conta administrativa compartilhada como solução padrão.

## 12. Histórico de versões: tags

Exemplos de tags: 1.0.0, 1.1.0, build-42, sha-a1b2c3d e latest. O ACR não inventa automaticamente uma estratégia de versionamento. O pipeline precisa definir as tags e associá-las aos artefatos.

Uma tag pode ser movida para outro manifesto. latest não significa necessariamente a versão mais recente por data; é apenas um nome convencional e mutável.

## 13. Digest e imutabilidade

Uma referência por digest tem a forma:

```text
meucashflowlab.azurecr.io/cashflow-api@sha256:<digest-real>
```

O digest identifica conteúdo específico. Fixá-lo em um deploy melhora rastreabilidade e repetibilidade. Isso não garante que o conteúdo continuará disponível: exclusão e políticas de retenção podem removê-lo. Tags podem ser protegidas contra alterações conforme recursos e configuração disponíveis.

## 14. Rastreabilidade e rollback

Registre commit Git, identificador do build, tag e digest. Exemplo fictício: commit a1b2c3d, build 42, tag build-42. Em caso de falha, uma imagem anterior preservada pode ser implantada novamente. Rollback da imagem não reverte automaticamente migrations, dados ou configurações externas.

## 15. Planos Basic, Standard e Premium

| SKU | Uso típico |
|---|---|
| Basic | Laboratórios e workloads menores |
| Standard | Necessidades intermediárias de capacidade e throughput |
| Premium | Necessidades avançadas de escala, rede e distribuição |

Os planos diferem em capacidade, limites e funcionalidades. Recursos como Private Link e geo-replicação dependem do SKU e das condições do serviço. Basic é a escolha demonstrada pelo professor; não significa gratuito. Valores e limites atuais não foram consultados.

## 16. Provisionamento pelo portal

A sequência demonstrada:
1. Acessar https://portal.azure.com/.
2. Pesquisar Container Registries.
3. Selecionar Create.
4. Escolher a assinatura do CashFlow.
5. Selecionar o resource group production.
6. Informar o nome do registry.
7. Manter a localização padrão apresentada.
8. Escolher Basic.
9. Selecionar Review + Create e confirmar Create.
10. Aguardar o deployment e atualizar a lista.

## 17. Configurações efetivamente demonstradas

| Campo | Valor |
|---|---|
| Subscription | Assinatura do CashFlow criada anteriormente |
| Resource group | production |
| Registry name | API CashFlow, conforme narração fonética |
| Location | Padrão do portal, região não identificada |
| SKU | Basic |
| Deployment | Concluído com sucesso pelo professor |

O nome literal e o login server não aparecem de maneira inequívoca na transcrição. Nomes convencionais de ACR exigem caracteres alfanuméricos e unicidade global, normalmente entre 5 e 50 caracteres. Não use espaços no nome efetivo.

## 18. Review + Create

A validação verifica requisitos de configuração antes de solicitar o provisionamento. Um indicador verde não comprova que a API foi implantada ou que o pipeline possui acesso. O deployment observado refere-se à criação do recurso ACR, não ao deploy do CashFlow.

## 19. Repositories no portal

Após a criação, o professor abre a área Repositories, onde serão exibidos os repositórios e artefatos publicados. Um registry recém-criado pode estar vazio. Em um fluxo Docker comum, o primeiro push autorizado cria o repository correspondente. Não há push demonstrado nesta aula.

## 20. Laboratório complementar: autenticação

Pré-requisitos: Azure CLI, Docker funcionando, registry existente, conectividade e permissões. Exemplo Bash com nome fictício:

```bash
ACR=meucashflowlab
az login
az account show --output table
LOGIN_SERVER=$(az acr show --name "$ACR" --query loginServer -o tsv)
az acr login --name "$ACR"
```

Confira a assinatura selecionada. az acr login utiliza a identidade autenticada para obter acesso ao registry; não concede permissões ausentes. Não coloque senhas no código ou em logs.

## 21. Build e tag

Na raiz do contexto que contém o Dockerfile das aulas 223 e 224:

```bash
docker build -t cashflow-api:1.0.0 .
docker tag cashflow-api:1.0.0 "$LOGIN_SERVER/cashflow-api:1.0.0"
```

docker tag cria uma referência adicional à imagem local; não reconstrói nem publica a imagem. O build pressupõe estrutura e dependências corretas do CashFlow.

## 22. Push e pull

```bash
docker push "$LOGIN_SERVER/cashflow-api:1.0.0"
docker pull "$LOGIN_SERVER/cashflow-api:1.0.0"
```

Push transfere conteúdo necessário ao registry e publica o manifesto associado à tag. Pull recupera o conteúdo necessário para uso local. Nenhum deles inicia automaticamente o processo da API.

## 23. Inspeção de repositórios

```bash
az acr repository list --name "$ACR" --output table
az acr repository show-tags --name "$ACR" --repository cashflow-api --output table
```

Esses comandos são complementos não executados. As permissões necessárias podem variar com o modo de autorização. Não confunda a lista de tags com uma lista completa de manifestos: podem existir manifestos sem tag.

## 24. Integração com Azure Pipelines

O professor anuncia que o pipeline poderá enviar a imagem ao ACR. Uma abordagem possível é configurar uma Docker Registry service connection autorizada e utilizar a task Docker@2.

```yaml
steps:
- task: Docker@2
  displayName: Build e push da API
  inputs:
    command: buildAndPush
    containerRegistry: 'acr-cashflow-connection'
    repository: 'cashflow-api'
    Dockerfile: '$(Build.SourcesDirectory)/Dockerfile'
    buildContext: '$(Build.SourcesDirectory)'
    tags: |
      $(Build.BuildId)
```

Exemplo ilustrativo de uma etapa, não pipeline completo. Pressupõe checkout, agente compatível, testes anteriores bem-sucedidos, Dockerfile na raiz e service connection existente. Prefira identidade federada quando suportada. Não há conexão criada nesta aula.

## 25. Publicação não é deploy

O pipeline pode publicar a imagem sem alterar a aplicação em execução. Para atualizar a API, a hospedagem precisa receber uma nova referência ou executar um mecanismo configurado de atualização. Webhooks, pipelines de release e configurações de hospedagem são possibilidades; nenhuma foi escolhida nesta aula.

## 26. Segurança da cadeia de fornecimento

Use imagens base confiáveis e atualizadas, testes, análise de vulnerabilidades, controle de permissões e rastreabilidade. Assinaturas e atestações podem complementar a verificação de procedência. Um registry privado não torna uma imagem automaticamente segura. Nunca incorpore connection strings ou chaves JWT às camadas da imagem.

## 27. Retenção e custos

Armazenamento de imagens antigas pode aumentar consumo. Defina retenção conforme necessidades de auditoria e rollback. Excluir uma tag não equivale necessariamente a excluir o manifesto e todas as camadas. Uma exclusão de manifesto pode afetar várias tags. Não remova artefatos ainda usados por ambientes ativos. O SKU Basic pode gerar cobrança mesmo sem pushes frequentes.

## 28. Diagnóstico

| Sintoma | Investigar |
|---|---|
| Unauthorized | Autenticação, token e permissões |
| Denied | Funções, escopo e modo de autorização |
| Manifest unknown | Repository, tag ou digest incorreto |
| DNS ou timeout | Login server, firewall, rede |
| Nome indisponível | Unicidade e regras de nomenclatura |
| Imagem publicada, API antiga | Configuração de deploy e referência em execução |

## 29. Estado do curso

| Componente | Estado demonstrado |
|---|---|
| Dockerfile | Criado nas aulas anteriores |
| Subscription | Renomeada |
| Resource group production | Criado |
| ACR Basic | Criado |
| Imagens publicadas | Não demonstradas |
| Service connection | Não demonstrada |
| Banco e hospedagem | Ainda não provisionados |

## 30. Exercícios comentados

1. ACR executa a API? **Não**, armazena e distribui artefatos.
2. Repository ACR é Git? **Não**, contém manifestos e referências de artefatos.
3. Tag latest garante versão mais recente? **Não**, é uma referência mutável.
4. Digest identifica conteúdo? **Sim**, por hash criptográfico.
5. Convidar usuário ao tenant concede pull? **Não**, exige autorização apropriada.
6. docker tag publica a imagem? **Não**, cria referência local.
7. docker push inicia o contêiner? **Não.**
8. Basic é necessariamente gratuito? **Não.**
9. Criar ACR integra automaticamente Azure DevOps? **Não**, exige configuração.
10. Rollback de imagem reverte banco? **Não automaticamente.**
11. Registry privado garante ausência de vulnerabilidades? **Não.**
12. O professor publicou uma imagem nesta aula? **Não**, apenas provisionou o registry.

## 31. Referências e síntese

- [Introdução ao ACR](https://learn.microsoft.com/azure/container-registry/container-registry-intro)
- [SKUs do ACR](https://learn.microsoft.com/azure/container-registry/container-registry-skus)
- [Conceitos de registry](https://learn.microsoft.com/azure/container-registry/container-registry-concepts)
- [Autenticação](https://learn.microsoft.com/azure/container-registry/container-registry-authentication)
- [Task Docker@2](https://learn.microsoft.com/azure/devops/pipelines/tasks/reference/docker-v2)
- [Docker image tag](https://docs.docker.com/reference/cli/docker/image/tag/)

Dockerfile constrói, ACR distribui e hospedagem executa. Tags organizam versões, digests identificam conteúdo e permissões controlam acesso. Referências para aprofundamento, não consultadas ao vivo. Nenhum recurso Azure foi criado, nenhum comando foi executado e nenhum pipeline real foi modificado durante a elaboração.
