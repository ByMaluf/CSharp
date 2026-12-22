# Aula 223 — Dockerfile: construção da imagem da API .NET 8

> Objetivo: compreender como empacotar o CashFlow em uma imagem Docker, desde a seleção do SDK até a publicação dos assemblies.
>
> Fonte: transcrição de aproximadamente 15min43s, com conteúdo inteligível até 14:14. O trecho restante contém apenas pontuação. As instruções finais de runtime são complementos técnicos, não uma reprodução confirmada do vídeo. Os exemplos não foram executados.
>
> Pré-requisitos: [Aula 220 — Deploy](220_Introducao_Deploy_CashFlow_Azure_Producao_AppSettings_CI_CD_Pipelines_Docker.md) e [Aula 222 — Parallel Jobs](222_Azure_DevOps_Free_Tier_Parallel_Jobs_Filas_Concorrencia_1800_Minutos_Licenciamento.md).

## 1. O objetivo do Dockerfile

Até aqui a API executava no ambiente de desenvolvimento. Para distribuí-la de maneira repetível, precisamos descrever as dependências e os passos que produzem uma imagem executável. O Dockerfile é um arquivo declarativo de instruções interpretadas pelo mecanismo de build do Docker. Não é um script PowerShell nem um programa C#.

## 2. Dockerfile, imagem e contêiner

| Conceito | Responsabilidade |
|---|---|
| Dockerfile | Receita de construção |
| Imagem | Artefato empacotado, composto por camadas e metadados |
| Contêiner | Instância criada a partir da imagem |
| Registry | Armazenamento e distribuição de imagens |
| Build context | Conjunto de arquivos disponíveis para a construção |

A imagem não é uma máquina virtual completa. Contêineres Linux compartilham o kernel do ambiente Linux que os hospeda, com isolamento de processos e recursos. No Windows, Docker Desktop pode fornecer esse ambiente por virtualização.

## 3. Criando o arquivo

O professor cria um arquivo chamado exatamente Dockerfile na raiz do projeto, sem extensão. VS Code e Notepad++ são alternativas. No Notepad++, selecionar todos os tipos de arquivo evita salvar Dockerfile.txt. No Linux, a capitalização do nome importa.

Estrutura simplificada, conforme a organização descrita na aula:

```text
CashFlow/
├── Dockerfile
└── src/
    ├── CashFlow.Api/
    │   └── CashFlow.Api.csproj
    ├── CashFlow.Application/
    └── outros projetos referenciados/
```

Os nomes e caminhos devem ser conferidos no código real; a transcrição é fonética.

## 4. Reconstrução do trecho apresentado

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build-env
WORKDIR /app

COPY src/ .
WORKDIR /app/CashFlow.Api

RUN dotnet restore
RUN dotnet publish -c Release -o /app/out
```

A referência oficial do SDK foi reconstruída a partir da descrição, pois o endereço colado pelo professor não aparece literalmente na transcrição. O trecho termina na publicação dos arquivos. Ele ainda não define explicitamente como iniciar a API em um contêiner.

## 5. FROM: reutilizando uma imagem base

FROM inicia um estágio de build a partir de uma imagem. A Microsoft fornece imagens oficiais no Microsoft Container Registry (MCR).

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build-env
```

- mcr.microsoft.com: registry.
- dotnet/sdk: repositório da imagem.
- 8.0: tag da versão.
- AS build-env: nome do estágio.

A tag 8.0 pode receber atualizações de manutenção; não é um identificador imutável. Um digest identifica o conteúdo específico de um manifesto ou índice. Fixar um digest aumenta a repetibilidade, mas exige política de atualização de segurança.

## 6. SDK versus runtime

| Imagem | Conteúdo principal | Uso |
|---|---|---|
| dotnet/sdk | SDK, compiladores, CLI, runtimes | Restore, build, test, publish |
| dotnet/aspnet | Runtime .NET e ASP.NET Core | Executar APIs framework-dependent |
| dotnet/runtime | Runtime .NET | Executar aplicações sem dependência do framework ASP.NET Core |
| dotnet/runtime-deps | Dependências nativas | Cenários self-contained compatíveis |

A imagem SDK não contém apenas o SDK: inclui ferramentas, bibliotecas e componentes do sistema necessários. Usar a imagem ASP.NET para executar a aplicação reduz o conteúdo desnecessário na imagem final.

## 7. AS: alias do estágio

O nome build-env permite referenciar o resultado daquele estágio posteriormente. Não é o nome do contêiner nem a tag da imagem final.

```dockerfile
COPY --from=build-env /app/out .
```

Essa instrução, apresentada aqui como complemento, copia arquivos de outro estágio em vez de buscá-los no contexto local.

## 8. WORKDIR: diretório de trabalho

```dockerfile
WORKDIR /app
```

Define o diretório de trabalho para instruções subsequentes como RUN, CMD, ENTRYPOINT e destinos relativos de COPY e ADD. Se não existir, será criado. Se existir, será selecionado.

É semelhante a criar uma pasta e entrar nela, mas não equivale a executar um comando cd isolado em um RUN. O WORKDIR persiste como configuração do estágio.

## 9. Caminhos absolutos e relativos

/app começa na raiz do filesystem Linux. Um caminho relativo é resolvido a partir do WORKDIR vigente, quando aplicável.

```dockerfile
WORKDIR /app
WORKDIR CashFlow.Api
```

Resultado: /app/CashFlow.Api. O professor prefere o caminho absoluto para explicitar o destino.

Atenção: WORKDIR pode criar uma pasta inexistente por erro de digitação. Isso não comprova que o projeto foi copiado corretamente.

## 10. COPY: origem e destino

```dockerfile
COPY src/ .
```

A origem src/ é relativa à raiz do contexto de build. O destino . é relativo ao WORKDIR, portanto /app. O conteúdo da pasta src é copiado, não uma pasta adicional chamada src.

```text
Contexto local                     Estágio build-env
src/CashFlow.Api/        →         /app/CashFlow.Api/
src/CashFlow.Application/ →        /app/CashFlow.Application/
```

A operação não copia arquivos de volta para o host.

## 11. Build context não é a localização do Dockerfile

```sh
docker build -t cashflow-api:estudo .
```

O ponto final define o contexto como o diretório atual. Por padrão, Docker procura Dockerfile na raiz desse contexto. É possível indicar outro arquivo:

```sh
docker build -f deploy/Dockerfile -t cashflow-api:estudo .
```

Nesse caso, COPY src/ continua buscando src na raiz do contexto, não dentro de deploy. Não se pode usar COPY para acessar arbitrariamente arquivos fora do contexto.

## 12. Por que copiar todos os projetos de src?

A API referencia outras camadas por ProjectReference. Copiar apenas CashFlow.Api pode deixar ausentes projetos de domínio, aplicação ou infraestrutura. A compilação depende do grafo de referências.

Se existirem Directory.Build.props, Directory.Packages.props, NuGet.Config ou global.json fora de src, o Dockerfile simplificado pode não reproduzir corretamente o build. Esses arquivos precisam ser considerados conforme a estrutura real.

## 13. Selecionando o projeto de entrada

```dockerfile
WORKDIR /app/CashFlow.Api
```

O projeto API é o ponto de entrada da aplicação web. A partir dessa pasta, a CLI pode localizar o .csproj quando há um único projeto apropriado. Também é possível indicar explicitamente o arquivo:

```sh
dotnet restore CashFlow.Api.csproj
```

Em Linux, CashFlow.Api e cashflow.api são caminhos distintos.

## 14. RUN: execução durante a construção

```dockerfile
RUN dotnet restore
```

RUN executa um comando no ambiente do estágio durante o build e incorpora o resultado relevante ao filesystem da imagem. Não é executado a cada inicialização de um contêiner.

Na forma shell, o comando passa pelo shell padrão da imagem. Na forma exec, os argumentos são especificados em JSON. Um código de saída diferente de zero normalmente interrompe o build.

## 15. dotnet restore

Restore resolve as dependências NuGet e referências entre projetos. Pode reutilizar pacotes já presentes no cache. Produz informações de resolução, incluindo obj/project.assets.json. Não equivale à compilação da API.

PackageReference descreve dependências de pacotes; ProjectReference descreve dependências de outros projetos. O restore percorre o grafo necessário para o projeto selecionado.

## 16. dotnet publish

```dockerfile
RUN dotnet publish -c Release -o /app/out
```

| Argumento | Significado |
|---|---|
| publish | Preparar a aplicação para distribuição |
| -c Release | Configuração de compilação |
| -o /app/out | Diretório de saída absoluto |

O SDK compila e reúne os arquivos necessários ao modo de publicação. Por padrão, publish pode executar restore implicitamente. Após restore explícito, pode-se utilizar --no-restore, desde que as dependências restauradas correspondam à publicação.

## 17. O que existe na saída?

Uma publicação framework-dependent normalmente contém o assembly principal, assemblies dependentes, arquivos .deps.json e .runtimeconfig.json, configurações e outros recursos de conteúdo. O conjunto exato depende do projeto.

O CashFlow também possui recursos para relatórios PDF e Excel. Fontes incorporadas ao assembly e imagens copiadas para a saída precisam estar disponíveis conforme sua configuração de build. Não basta verificar a presença da DLL principal.

## 18. Release não significa Production

Release é uma configuração de compilação. Production é um ambiente de execução ASP.NET Core. Uma aplicação compilada em Release pode executar em Test ou Development. Consulte a Aula 220 para a precedência dos provedores de configuração.

## 19. Diferenças de caminhos entre Windows e Linux

O professor tenta reproduzir publish no terminal Windows e observa que /app/out não representa o mesmo destino que no contêiner Linux. No Windows, caminhos iniciados por uma barra podem ser interpretados em relação à raiz da unidade atual; caminhos UNC possuem outras regras.

Para um teste local, use uma saída relativa explícita:

```powershell
dotnet publish -c Release -o ./out
```

Dentro do Dockerfile Linux, mantenha /app/out. O trecho final da demonstração local não está inteligível na transcrição; nenhum resultado dessa execução é afirmado aqui.

## 20. Multi-stage build — complemento técnico

O alias build-env indica a preparação de um estágio reutilizável. Um segundo estágio pode conter apenas o runtime e os arquivos publicados.

```mermaid
flowchart LR
    A[Contexto src] --> B[SDK .NET 8]
    B --> C[Restore e Publish]
    C --> D[/app/out]
    D -->|COPY --from| E[ASP.NET Runtime]
    E --> F[Imagem final]
    F --> G[Contêiner]
```

A imagem final não herda automaticamente o filesystem do estágio SDK. Somente os arquivos explicitamente copiados e os elementos da sua própria imagem base estarão disponíveis.

## 21. Dockerfile completo ilustrativo

O seguinte exemplo completa o trecho disponível com uma configuração convencional. Não é a versão final confirmada do professor.

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build-env
WORKDIR /app
COPY src/ .
WORKDIR /app/CashFlow.Api
RUN dotnet restore
RUN dotnet publish -c Release -o /app/out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build-env /app/out/ .
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "CashFlow.Api.dll"]
```

Pressupõe imagens Linux oficiais .NET 8, usuário app disponível, nome de assembly padrão e ausência de requisitos especiais de escrita. Confira o nome real do assembly, dependências nativas, fontes, permissões e configurações antes de usar. O exemplo não foi compilado.

## 22. ENTRYPOINT versus RUN

| Instrução | Momento |
|---|---|
| RUN | Construção da imagem |
| ENTRYPOINT | Inicialização do contêiner |
| CMD | Comando padrão ou argumentos padrão do ENTRYPOINT |

ENTRYPOINT na forma exec evita um shell intermediário desnecessário e permite que o processo dotnet receba sinais de encerramento diretamente. A API deve permanecer em execução como processo principal.

## 23. Portas e EXPOSE

EXPOSE documenta a porta esperada, mas não publica a porta no host. As imagens ASP.NET Core .NET 8 adotam normalmente 8080 como porta HTTP padrão. Configurações explícitas da aplicação podem sobrescrever esse comportamento.

```sh
docker run --rm -p 127.0.0.1:8080:8080 cashflow-api:estudo
```

O primeiro 8080 é a porta do host, o segundo é a porta do contêiner. O endereço 127.0.0.1 restringe o acesso ao host local. A API precisa escutar na interface apropriada dentro do contêiner.

## 24. .dockerignore e proteção de segredos

Exemplo inicial:

```text
.git
**/bin
**/obj
**/appsettings.Development.json
**/appsettings.Test.json
**/appsettings.Production.local.json
**/.env
```

O .dockerignore reduz o contexto e evita cópias indesejadas. Ajuste as exclusões às necessidades do projeto. Não inclua senhas, chaves JWT ou credenciais NuGet em arquivos versionados, ARG ou ENV do Dockerfile. Segredos de build podem usar mounts do BuildKit; segredos de runtime devem ser fornecidos pela hospedagem com acesso restrito.

Excluir um segredo do estágio final não torna seguro tê-lo copiado para um estágio anterior, cache ou registro de build.

## 25. Cache de camadas e otimização

O exemplo copia todo src antes do restore. Uma alteração em um arquivo C# pode invalidar a etapa COPY e as etapas posteriores, mesmo que os pacotes não tenham mudado.

Uma otimização possível consiste em copiar primeiro os arquivos de projeto e configurações de dependências, executar restore, copiar o restante e publicar. Preserve a estrutura relativa de ProjectReference. Não invente a lista de csproj: obtenha-a da solução real. O cache de pacotes NuGet também pode ser otimizado com mounts de cache do BuildKit.

## 26. Build local e inspeção

```sh
docker build -t cashflow-api:estudo .
docker image inspect cashflow-api:estudo
docker image ls cashflow-api
```

Para inspecionar apenas o estágio de compilação:

```sh
docker build --target build-env -t cashflow-build:estudo .
docker run --rm --entrypoint ls cashflow-build:estudo /app/out
```

Esses comandos são sugestões de laboratório, não resultados observados. A execução da API real requer configuração válida do banco e JWT. Não use credenciais de produção no laboratório.

## 27. Integração com Azure Pipelines

O agente executará a construção a partir do código versionado. O Dockerfile descreve a imagem; o YAML do pipeline descreve a automação. O pipeline deve executar testes e condicionar a publicação da imagem ao sucesso das verificações. Construir uma imagem não equivale a enviá-la ao registry ou implantá-la.

## 28. Diagnóstico

| Sintoma | Causa possível |
|---|---|
| COPY failed | Contexto incorreto ou arquivo excluído |
| MSB1003 | Diretório sem projeto ou solution |
| ProjectReference não encontrado | Camada ausente ou caminho incorreto |
| NU1301 | Feed NuGet inacessível |
| Framework não encontrado | Runtime incompatível |
| DLL não encontrada | Nome do assembly ou destino COPY incorreto |
| API inacessível | Porta, binding ou falha de inicialização |
| Permission denied | Usuário sem acesso ao arquivo ou diretório |

## 29. Exercícios comentados

1. Por que usar SDK no primeiro estágio? **Porque restore e compilação exigem ferramentas do SDK.**
2. COPY src/ . cria /app/src? **Não; copia o conteúdo para /app no exemplo.**
3. WORKDIR inexistente gera necessariamente erro? **Não; pode criar a pasta.**
4. RUN dotnet publish executa toda vez que o contêiner inicia? **Não; ocorre no build.**
5. Release determina o ambiente Production? **Não; são conceitos independentes.**
6. EXPOSE abre uma porta no host? **Não; o mapeamento é uma configuração de execução.**
7. Por que COPY --from? **Para transferir os artefatos publicados de um estágio para outro.**
8. Alterar um .cs pode invalidar restore no exemplo? **Sim, porque COPY de todo src antecede restore.**
9. A imagem final precisa conter o SDK? **Não, para publicação framework-dependent compatível basta o runtime adequado.**
10. Dockerfile em deploy/ torna src relativo a deploy/? **Não; a origem é relativa ao contexto de build.**

## 30. Síntese e referências

FROM seleciona a base; WORKDIR define o diretório; COPY transfere arquivos; RUN executa operações de construção; restore resolve dependências; publish produz os artefatos. Um segundo estágio com runtime e ENTRYPOINT completa a estratégia convencional de execução.

- [Dockerfile reference](https://docs.docker.com/reference/dockerfile/)
- [Build context](https://docs.docker.com/build/concepts/context/)
- [Multi-stage builds](https://docs.docker.com/build/building/multi-stage/)
- [Imagens .NET](https://learn.microsoft.com/dotnet/core/docker/container-images)
- [dotnet restore](https://learn.microsoft.com/dotnet/core/tools/dotnet-restore)
- [dotnet publish](https://learn.microsoft.com/dotnet/core/tools/dotnet-publish)
- [Mudança de porta padrão no .NET 8](https://learn.microsoft.com/dotnet/core/compatibility/containers/8.0/aspnet-port)
- [Build secrets](https://docs.docker.com/build/building/secrets/)

Referências indicadas para aprofundamento, sem consulta ao vivo nesta elaboração. Nenhuma imagem foi construída e nenhum recurso Azure foi criado. O trecho ausente da transcrição deve ser confrontado com o vídeo antes de considerar o exemplo completo como reprodução fiel.
