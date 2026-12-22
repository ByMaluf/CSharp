# Aula 224 — Dockerfile: Multi-stage Build, Runtime, ENTRYPOINT e Production

> Fonte: transcrição de 11min47s. Continuação da [Aula 223](223_Dockerfile_DotNet8_FROM_WORKDIR_COPY_RUN_Restore_Publish_MultiStage_Build.md).
> Objetivo: concluir a imagem executável do CashFlow .NET 8, compreender a inicialização do processo e distinguir configuração de compilação de ambiente de execução.
> Os comandos são reconstruídos da narração; exemplos adicionais não foram executados nesta elaboração.

## 1. Continuação do Dockerfile

Na aula anterior, o estágio SDK restaurou dependências e publicou a API em /app/out. Agora o professor adiciona um segundo FROM, copia os artefatos publicados e define o comando de inicialização. A demonstração de execução da DLL ocorre no terminal local, não em um contêiner.

## 2. Dockerfile completo reconstruído

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build-env
WORKDIR /app
COPY src/ .
WORKDIR /app/CashFlow.Api
RUN dotnet restore
RUN dotnet publish -c Release -o /app/out

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build-env /app/out .
ENTRYPOINT ["dotnet", "CashFlow.Api.dll"]
```

A narração transcreve foneticamente os nomes do registry, da tag e dos diretórios. A reconstrução usa a nomenclatura oficial e os caminhos estabelecidos na aula anterior. Diferentemente do exemplo complementar da Aula 223, não acrescenta USER, EXPOSE ou --no-restore à versão atribuída ao professor.

## 3. O que significa um segundo FROM?

Cada FROM inicia um novo estágio. O segundo estágio tem sua própria imagem base e filesystem. Ele não continua automaticamente o filesystem do estágio anterior. É possível usar vários estágios em um Dockerfile, mas normalmente o resultado exportado por docker build é o estágio final, não duas imagens independentes publicadas em um registry.

## 4. Multi-stage Build

```mermaid
flowchart TD
 A[Código fonte] --> B[SDK 8.0: build-env]
 B --> C[Restore]
 C --> D[Publish Release]
 D --> E[Artefatos /app/out]
 F[ASP.NET Runtime 8.0] --> G[Estágio final /app]
 E -->|COPY --from=build-env| G
 G --> H[Imagem final]
 H --> I[Contêiner: dotnet CashFlow.Api.dll]
```

O objetivo é separar ferramentas de construção das dependências de execução. Isso tende a reduzir tamanho, tempo de transferência e superfície de ataque, embora não garanta segurança por si só.

## 5. SDK versus ASP.NET Runtime

| Componente | SDK | ASP.NET Runtime |
|---|---|---|
| CLI dotnet | Sim | Sim, para execução |
| Compiladores e ferramentas de build | Sim | Não como SDK completo |
| Runtime .NET | Sim | Sim |
| Framework compartilhado ASP.NET Core | Sim | Sim |
| Uso | Restore, build, test, publish | Executar API publicada |

A imagem runtime não é vazia: contém componentes do sistema e frameworks necessários. A aplicação framework-dependent precisa de um runtime compatível. Uma publicação self-contained segue requisitos diferentes.

## 6. WORKDIR no segundo estágio

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
```

O diretório de trabalho é definido novamente porque o estágio começou de outra base. O /app do build e o /app final são caminhos em filesystems distintos. A instrução cria o diretório se necessário.

## 7. COPY --from

```dockerfile
COPY --from=build-env /app/out .
```

--from identifica o estágio de origem. /app/out é resolvido a partir da raiz do filesystem desse estágio; o ponto de destino é resolvido a partir do WORKDIR do estágio atual. O conteúdo publicado é copiado para /app.

| Origem | Destino |
|---|---|
| build-env:/app/out/CashFlow.Api.dll | final:/app/CashFlow.Api.dll |
| build-env:/app/out/CashFlow.Api.deps.json | final:/app/CashFlow.Api.deps.json |
| build-env:/app/out/CashFlow.Api.runtimeconfig.json | final:/app/CashFlow.Api.runtimeconfig.json |

Os arquivos são ilustrativos; o conteúdo real depende do projeto. Não se copiam automaticamente os fontes, caches NuGet e compiladores.

## 8. Alias e resolução de estágio

AS build-env atribui um nome ao estágio. O nome é arbitrário, mas precisa corresponder à referência posterior. Também é possível referenciar estágios por índice, porém nomes são mais legíveis e resistentes à reorganização. COPY --from também pode referenciar uma imagem externa; neste caso refere-se ao estágio local.

## 9. Artefatos de publicação

O publish produz o assembly principal, dependências, metadados de resolução e configurações e recursos necessários conforme o projeto. DLL não significa necessariamente biblioteca sem ponto de entrada: uma aplicação .NET pode ser executada por dotnet mesmo quando seu assembly tem extensão .dll. Recursos PDF, fontes e imagens precisam ser incluídos conforme as propriedades do projeto.

## 10. ENTRYPOINT

```dockerfile
ENTRYPOINT ["dotnet", "CashFlow.Api.dll"]
```

Define o executável e seu argumento inicial na configuração da imagem. Quando o contêiner inicia, o runtime executa o comando equivalente a:

```sh
dotnet CashFlow.Api.dll
```

O primeiro elemento é o executável; o segundo é um argumento. A forma JSON exige aspas duplas. O nome do assembly precisa corresponder ao arquivo real e à capitalização Linux.

## 11. Build time versus runtime

| Instrução | Momento | Efeito |
|---|---|---|
| RUN dotnet restore | Build | Resolve dependências |
| RUN dotnet publish | Build | Produz artefatos |
| COPY --from | Build | Transfere artefatos |
| ENTRYPOINT | Inicialização | Define o processo executado |

ENTRYPOINT não executa a API durante docker build. Sem comando adequado, o contêiner não iniciará a API automaticamente; o comportamento exato depende do ENTRYPOINT e CMD herdados da base.

## 12. Forma exec versus shell

```dockerfile
ENTRYPOINT ["dotnet", "CashFlow.Api.dll"]
```

A forma exec não introduz automaticamente um shell intermediário. Isso favorece a entrega de sinais ao processo principal. A forma shell, ENTRYPOINT dotnet CashFlow.Api.dll, passa pelo shell e pode exigir tratamento adicional de sinais. Expansão de variáveis do shell não acontece automaticamente na forma exec.

## 13. ENTRYPOINT e CMD

ENTRYPOINT define o comando principal; CMD pode fornecer argumentos padrão. Exemplo independente:

```dockerfile
ENTRYPOINT ["dotnet", "CashFlow.Api.dll"]
CMD ["--urls", "http://0.0.0.0:8080"]
```

Argumentos após o nome da imagem em docker run substituem CMD, mantendo ENTRYPOINT. A opção --entrypoint permite substituir o executável. Não é necessário adicionar CMD ao exemplo da aula.

## 14. Ciclo de vida do contêiner

A API ASP.NET Core mantém um host ativo, normalmente com Kestrel atendendo requisições. O processo principal permanece em primeiro plano. Quando termina, o contêiner para. Um contêiner parado ainda existe até ser removido. Docker stop solicita encerramento gracioso e pode forçar a parada após o timeout. Não se deve iniciar a API em background e deixar o processo principal terminar.

## 15. Demonstração local do professor

O professor executa dotnet CashFlow.Api.dll a partir dos arquivos publicados. Após disponibilizar configuração Production com a conexão local, observa a API em execução, ambiente Production, porta 5000 e verificação de migrations sem pendências. Isso demonstra a execução dos artefatos publicados no host, não valida a imagem Docker, a rede do contêiner ou o deploy Azure.

## 16. Correção: Release não determina Production

Release é uma configuração MSBuild de compilação. Production é um ambiente do host ASP.NET Core. A escolha de um não implica a escolha do outro.

| Compilação | Ambiente | Possível? |
|---|---|---|
| Debug | Development | Sim |
| Release | Production | Sim |
| Release | Development | Sim |
| Debug | Production | Sim |

Sem ambiente explicitamente configurado, ASP.NET Core normalmente assume Production. A execução direta da DLL geralmente não aplica o perfil de launchSettings.json usado por ferramentas de desenvolvimento.

## 17. Selecionando o ambiente

Variáveis relevantes: DOTNET_ENVIRONMENT e ASPNETCORE_ENVIRONMENT. Com WebApplication.CreateBuilder, DOTNET_ENVIRONMENT tem precedência sobre ASPNETCORE_ENVIRONMENT quando ambas são definidas; outros modelos de hosting podem diferir. Evite definições conflitantes.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet CashFlow.Api.dll
```

Exemplo de execução Docker:

```sh
docker run --rm -e ASPNETCORE_ENVIRONMENT=Production cashflow-api:estudo
```

O exemplo pressupõe ausência de outra configuração de ambiente conflitante.

## 18. appsettings.Production.json

Na configuração padrão, appsettings.json é carregado e complementado por appsettings.{Environment}.json. Variáveis de ambiente e argumentos de linha de comando podem sobrescrever valores. O arquivo específico de ambiente normalmente é opcional: sua ausência não causa necessariamente falha de inicialização. O problema pode ser a ausência de configurações obrigatórias da aplicação, como conexão ou chave JWT.

O professor copia appsettings.Development.json para appsettings.Production.json para um teste local. Isso não deve ser interpretado como recomendação de versionar credenciais de desenvolvimento ou produção.

## 19. Configuração segura

Exemplo de configuração sem segredos:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": ""
  }
}
```

O nome DefaultConnection é ilustrativo; utilize a chave real do CashFlow. Em variáveis de ambiente, dois underscores representam a separação hierárquica, por exemplo ConnectionStrings__DefaultConnection. Em produção, injete valores por configuração protegida da hospedagem ou cofre de segredos. Não inclua credenciais no Dockerfile, nas camadas ou no Git. Variáveis de ambiente também exigem proteção de acesso ao processo e à infraestrutura.

## 20. Banco local versus banco no contêiner

localhost dentro do contêiner aponta para o próprio contêiner, não para o host Windows. Se o MySQL estiver no host, Docker Desktop oferece normalmente host.docker.internal. Se estiver em outro contêiner na mesma rede Docker, utilize o nome do serviço. Em Azure, use o endereço e as regras de rede do banco provisionado. Nunca presuma que a connection string local funcionará sem ajustes.

## 21. Porta 5000 versus 8080

A porta 5000 observada na aula pertence à execução local. Imagens ASP.NET oficiais .NET 8 normalmente configuram a porta HTTP 8080. O binding real depende da configuração do Kestrel e do host.

```sh
docker run --rm -p 127.0.0.1:8080:8080 cashflow-api:estudo
```

O primeiro número é a porta do host; o segundo, a do contêiner. A API deve escutar em uma interface acessível dentro do contêiner. EXPOSE é metadado e não publica portas. HTTPS requer configuração própria ou terminação TLS na infraestrutura.

## 22. Swagger em Production

O professor mostra a condição equivalente a:

```csharp
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
```

Se o ambiente for Production, esse bloco não executa. A ausência da interface Swagger não significa que a API esteja parada. A exposição de documentação em produção é uma decisão de segurança e operação; desabilitar Swagger não substitui autenticação e autorização dos endpoints.

## 23. Como verificar a API sem Swagger?

Use logs, status do contêiner e requisições HTTP a endpoints conhecidos. Um endpoint protegido pode retornar 401 sem token, demonstrando que a requisição chegou à aplicação, mas não que todas as dependências estejam saudáveis.

Exemplo complementar de health check:

```csharp
builder.Services.AddHealthChecks();
// Depois de builder.Build():
app.MapHealthChecks("/health");
```

Esse exemplo precisa ser incorporado ao Program.cs real. Um health check básico não verifica automaticamente MySQL. Liveness e readiness podem exigir verificações distintas.

## 24. Migrations na inicialização

Na demonstração, a API verifica migrations e não encontra pendências. Isso não comprova que um banco de produção novo esteja pronto. Em produção, avalie permissões, backups, concorrência entre réplicas, compatibilidade e estratégia de rollback. Aplicar migrations em uma etapa controlada de deploy pode ser preferível a conceder privilégios de alteração de schema a todas as instâncias.

## 25. Laboratório complementar

Na raiz do contexto:

```sh
docker build -t cashflow-api:estudo .
docker image ls cashflow-api
docker image inspect cashflow-api:estudo
docker run --rm --entrypoint dotnet cashflow-api:estudo --list-runtimes
```

A última instrução verifica os runtimes sem iniciar a API. Para executar o serviço, forneça as configurações válidas de banco e JWT por um mecanismo seguro e mapeie a porta adequada. Os comandos não foram executados nesta elaboração.

## 26. Diagnóstico operacional

| Sintoma | Investigar |
|---|---|
| Contêiner encerra imediatamente | Logs, ENTRYPOINT, configuração obrigatória |
| DLL não encontrada | COPY, WORKDIR, nome do assembly |
| Framework não encontrado | Versão e tipo de runtime |
| Falha de conexão MySQL | DNS, rede, credenciais, localhost |
| Swagger retorna 404 | Ambiente e middleware |
| Porta não responde | Binding, mapeamento, processo ativo |
| Migration falha | Permissões, conectividade e schema |

Comandos úteis: docker ps -a, docker logs NOME e docker inspect NOME. Não publique logs que contenham credenciais.

## 27. Melhorias de produção — complementos

A Aula 223 já apresenta uma versão com --no-restore, USER app e EXPOSE 8080. São melhorias propostas, não linhas confirmadas do professor nesta aula. Verifique permissões de escrita, dependências nativas, atualização de imagens base, arquitetura de CPU, configuração de portas e política de segredos. Multi-stage build não elimina vulnerabilidades das dependências publicadas.

## 28. Commit e CI/CD

O professor encerra indicando o commit do Dockerfile. Versionar a receita permite que agentes CI construam a imagem a partir do repositório. O commit não cria automaticamente um contêiner, não publica a imagem em um registry e não realiza deploy sem automação configurada. O pipeline futuro deverá construir, testar, identificar e distribuir a imagem.

## 29. Exercícios comentados

1. Segundo FROM herda /app do primeiro? **Não**, inicia outro estágio a partir da base especificada.
2. Por que usar aspnet em vez de sdk no estágio final? **Para executar a API com o framework necessário sem ferramentas de compilação.**
3. COPY --from busca arquivos no host? **Não neste exemplo**, busca no estágio build-env.
4. ENTRYPOINT executa durante build? **Não**, define o comando de inicialização.
5. Release obriga Production? **Não**, são dimensões independentes.
6. Ausência de appsettings.Production.json sempre impede inicialização? **Não**, o arquivo padrão é opcional; configurações obrigatórias podem faltar.
7. Swagger ausente significa API indisponível? **Não**, pode estar desabilitado por ambiente.
8. A porta local 5000 garante porta 5000 no contêiner? **Não**, verifique binding e configuração.
9. localhost no contêiner acessa o MySQL do host? **Não**, aponta para o próprio contêiner.
10. O teste local da DLL comprova deploy Docker? **Não**, comprova apenas a execução local nas condições demonstradas.

## 30. Resumo e referências

O primeiro estágio constrói; o segundo executa. COPY --from transfere os artefatos e ENTRYPOINT define o processo principal. Configuração de ambiente, conectividade, portas e segredos são responsabilidades distintas da compilação.

- [Docker multi-stage builds](https://docs.docker.com/build/building/multi-stage/)
- [Dockerfile reference](https://docs.docker.com/reference/dockerfile/)
- [Imagens .NET](https://learn.microsoft.com/dotnet/core/docker/container-images)
- [Ambientes ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/environments)
- [Configuração ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/)
- [Porta padrão .NET 8](https://learn.microsoft.com/dotnet/core/compatibility/containers/8.0/aspnet-port)
- [Health checks](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks)

Referências para aprofundamento, não consultadas ao vivo. Nenhum Dockerfile executável do repositório foi alterado; apenas esta documentação foi criada. A execução local relatada pertence à demonstração do professor.
