# Aula 220 — Introdução ao deploy do CashFlow no Azure

> **Objetivo**  
> Entender como uma mudança no código do CashFlow chega ao servidor de produção e fica disponível para sites e aplicativos. Identificar o papel do banco, das configurações por ambiente, dos testes, das imagens Docker e dos pipelines de CI/CD.
>
> **Resultado da aula**  
> O professor apresenta o plano do novo módulo. Ao final do percurso, a API deverá funcionar no Azure e a hospedagem deverá conseguir atualizar a versão em execução quando uma nova imagem estiver disponível.
>
> **Fonte e escopo**  
> Transcrição de aproximadamente 3min15s. As seções 1 e 2 registram o conteúdo anunciado. As demais trazem fundamentos complementares, conexões com as aulas anteriores e um laboratório local em .NET 10. A gravação termina antes da criação do banco, da configuração dos pipelines e do primeiro deploy.

**Guia de leitura**

- Para rever a gravação, comece pelo [roteiro com os horários](#2-roteiro-da-gravação).
- Para acompanhar uma alteração no código, veja [o pipeline de CI/CD](#7-o-que-é-um-pipeline-e-o-que-significa-cicd).
- Para praticar, siga o [laboratório de configuração](#12-laboratório-com-o-mesmo-pacote-em-test-e-production) e depois confira [os arquivos publicados](#13-laboratório-sobre-os-arquivos-publicados).
- Para revisar, responda aos [exercícios](#15-exercícios-de-revisão) antes de abrir o gabarito.

**Leituras relacionadas**

- [Aula 102 — Connection string e configuração do MySQL](102_Connection_String_dinamica_appsettings_IConfiguration_DbContextOptions_e_UseMySql.md)
- [Aula 155 — Migrations na inicialização da API](155_EF_Core_MigrateAsync_Startup_CreateAsyncScope_GetRequiredService_Internal_DbContext.md)
- [Aula 165 — Configuração da chave e da expiração do JWT](165_Configuracao_JWT_ConfigurationBinder_GetValue_AddScoped_Factory_SigningKey_Expiracao.md)
- [Aula 183 — Seleção do ambiente de testes](183_Testes_de_Integracao_CustomWebApplicationFactory_ConfigureWebHost_UseEnvironment_AppSettings_Test_JWT.md)
- [Aula 185 — InMemoryTest e migrations condicionais](185_Testes_de_Integracao_ConfigurationExtensions_IsTestEnvironment_InMemoryTest_GetValue_Migrations_AddDbContext.md)
- [Aula 215 — Criação da tabela de tags](215_Migration_Tags_Expenses_DbSet_OnModelCreating_ToTable_ModelSnapshot_Up_Down_Cascade_MigrateAsync.md)
- [Aula 219 — Testes das tags no cadastro e na consulta de despesas](219_Testes_Tags_Despesas_Bogus_Make_PickRandom_ExpenseValidator_Factory_GetById_BeEquivalentTo_EnumerateArray.md)

## 1. O que muda para quem usa o CashFlow?

Imagine que uma pessoa cadastrou pelo celular uma despesa com as tags de saúde e educação. Depois, ela abre o site no computador e consulta a mesma despesa. Como as duas aplicações chegam aos mesmos dados se o computador do desenvolvedor está desligado?

O objetivo do módulo é colocar o **CashFlow em um ambiente de produção**. Os clientes passam a chamar uma API hospedada em um servidor, por um endereço que conseguem alcançar. A API executa as regras de negócio e acessa o banco daquele ambiente.

O professor escolhe o **Microsoft Azure** para ensinar esse processo e cita sua experiência com o uso da plataforma em projetos .NET. A gravação anuncia quatro frentes de trabalho.

| Frente | O que o professor pretende fazer | Para que serve |
|---|---|---|
| Banco de produção | Criar um banco no Azure | Persistir os dados usados pela API publicada |
| Configuração | Preparar um arquivo específico de produção e explicar a proteção das informações sensíveis | Separar parâmetros e controlar o acesso aos segredos |
| CI/CD | Criar pipelines para compilar o projeto, executar testes de unidade e integração e gerar imagens Docker | Repetir as verificações e preparar cada nova versão |
| Hospedagem | Configurar o servidor para executar a imagem e identificar novas versões | Atualizar a API que atende sites e aplicativos |

**Decisões em aberto.** A introdução ainda não define o serviço de hospedagem, o produto de banco gerenciado, a ferramenta de CI/CD, o registro de imagens, o mecanismo de proteção dos segredos ou o gatilho de atualização. Os serviços citados nos exemplos seguintes são possibilidades técnicas.

## 2. Roteiro da gravação

| Momento aproximado | Assunto |
|---|---|
| 00:00–00:19 | Abertura do módulo |
| 00:19–00:53 | Publicação da API para que outros sistemas possam consumi-la |
| 00:53–01:25 | Escolha do Azure para a parte prática |
| 01:25–01:38 | Criação de um banco para produção |
| 01:38–02:15 | Configuração por ambiente e proteção das informações sensíveis |
| 02:15–02:36 | Introdução aos pipelines e à dinâmica das aulas teóricas e práticas |
| 02:36–02:55 | Build, testes de unidade, testes de integração e geração das imagens Docker |
| 02:55–03:14 | Execução no servidor e atualização automática diante de uma nova imagem |

A transcrição registra algumas palavras por aproximação fonética. Neste material, `CashFlow` identifica a API, `appsettings.json` identifica o arquivo base e `appsettings.Production.json` segue a convenção do ASP.NET Core para o ambiente `Production`.

## 3. Como a API atende uma requisição em produção?

**Complemento conceitual.** O diagrama apresenta uma arquitetura possível para o objetivo do módulo. As setas representam pedidos de acesso. As respostas percorrem o caminho de volta.

```mermaid
flowchart TD
    Site["Site"] -->|HTTPS| Entrada["Endereço da API"]
    App["Aplicativo móvel"] -->|HTTPS| Entrada
    Entrada --> Api["CashFlow em execução no Azure"]
    Api -->|Consultas e gravações| Banco[("Banco de produção")]
    Api -->|Acesso autorizado| Segredos["Configurações e segredos"]
```

Considere a consulta de uma despesa com o ID `11`, como no exemplo das aulas sobre tags.

1. O aplicativo envia o token de acesso do usuário em uma requisição ao CashFlow.
2. A API valida o token e identifica a conta que fez a requisição.
3. O repositório consulta a despesa pelo ID **e pelo titular**. A consulta inclui as tags necessárias para montar a resposta.
4. A API devolve os campos previstos pelo contrato. O aplicativo não precisa conhecer o endereço do MySQL nem a senha do banco.

O número `11` pertence ao exemplo. Um banco novo pode estar vazio ou usar esse mesmo número para outra despesa. Uma verificação após a implantação deve usar um registro conhecido daquele ambiente.

### Por que o endereço local precisa de atenção?

Em um celular, `localhost` aponta para o próprio celular. Dentro de um contêiner, normalmente aponta para o ambiente de rede daquele contêiner. Se a configuração local apontava para um MySQL instalado no computador do desenvolvedor, copiá-la para a hospedagem pode fazer a API procurar o banco no lugar errado.

Há dois caminhos de rede a verificar. O cliente precisa alcançar a API. A API, por sua vez, precisa alcançar o banco. Tornar a API acessível pela internet não exige expor o banco aos celulares dos usuários.

## 4. O que precisa existir no banco de produção?

Na Aula 102, o CashFlow passou a obter a conexão pela configuração. Agora a mesma aplicação deverá encontrar um destino apropriado para produção.

| Conceito | Pergunta que responde | Exemplo no CashFlow |
|---|---|---|
| Serviço de banco | Onde o banco está disponível? | Um serviço acessível a partir da hospedagem da API |
| Esquema | Quais tabelas, colunas e relacionamentos existem? | `Users`, `Expenses`, `Tags` e a FK `Tags.ExpenseId` |
| Dados | Quais registros existem nesse ambiente? | Contas, despesas e classificações realmente cadastradas |
| Permissões | Quais operações cada identidade pode realizar? | Ler despesas, gravar tags ou aplicar uma alteração de esquema |

Considere uma versão que chama `Include(expense => expense.Tags)` em uma base na qual a tabela `Tags` ainda não existe. A conexão pode funcionar e o login pode responder, mas a consulta de despesas falhará ao tentar acessar a tabela ausente.

### Onde entram as migrations?

A Aula 155 apresentou `Database.MigrateAsync()` na inicialização. A Aula 185 mostrou como evitar a configuração do MySQL e a aplicação de migrations no cenário de testes em memória.

Em produção, vale revisar o SQL, testar o efeito em uma base representativa e definir quem tem permissão para alterar o esquema. Uma possibilidade é aplicar um script revisado ou um *migration bundle* em uma etapa controlada da implantação. Isso permite limitar as permissões da conta usada pela API no dia a dia.

**Exemplo de decisão.** Duas versões da API podem atender requisições durante uma atualização. Criar uma nova tabela antes de ativar a versão que depende dela costuma facilitar a transição. Remover uma coluna ainda usada pela versão antiga pode impedir inclusive o retorno à versão anterior.

## 5. O que o nome do ambiente controla?

Um ambiente combina recursos, configurações e regras de operação. No ASP.NET Core, seu nome ajuda a selecionar comportamentos e arquivos durante a inicialização.

| Ambiente | Uso nesta trilha | Arquivo específico pela convenção padrão |
|---|---|---|
| `Development` | Desenvolvimento local e depuração | `appsettings.Development.json` |
| `Test` | Testes de integração da aplicação | `appsettings.Test.json` |
| `Production` | Execução destinada aos consumidores da API | `appsettings.Production.json` |

`Test` é um nome definido pelo projeto. A fábrica de testes das aulas anteriores o seleciona por meio de `UseEnvironment("Test")`. Já `InMemoryTest` é uma chave da aplicação. Ela controla uma decisão escrita no código do CashFlow. **Selecionar o ambiente e habilitar o banco em memória são decisões distintas.**

Com `WebApplication.CreateBuilder(args)`, o ambiente padrão é `Production` quando nenhuma fonte define outro nome. Variáveis como `DOTNET_ENVIRONMENT` e `ASPNETCORE_ENVIRONMENT` podem definir o ambiente. Convém evitar valores conflitantes. Um perfil de execução local também pode fornecer essas variáveis.

### De onde vem o valor de uma chave?

A tabela simplifica a ordem dos provedores padrão de configuração da aplicação, da menor para a maior prioridade. Se a mesma chave aparece em várias fontes, prevalece a de maior prioridade.

| Prioridade crescente | Fonte | Limite de linhas fictício |
|---|---|---|
| 1 | `appsettings.json` | `100` |
| 2 | `appsettings.Production.json`, se o ambiente for `Production` | `500` |
| 3 | User Secrets, quando habilitados em `Development` | Fora deste cenário de produção |
| 4 | Variável de ambiente `Relatorios__LimiteDeLinhas` | `750` |
| 5 | Argumento `--Relatorios:LimiteDeLinhas=900` | `900` |

A sobreposição acontece **por chave**. Se apenas o arquivo base definir o nome da aplicação, esse nome continuará disponível. Provedores personalizados podem alterar a ordem. A seção 12 testa esses comportamentos em um programa pequeno.

## 6. Como proteger a conexão e a chave do JWT?

O professor antecipa um arquivo de produção com informações sensíveis e promete ensinar como protegê-lo. A gravação termina antes dessa demonstração. O ASP.NET Core procura `appsettings.Production.json` pelo nome do ambiente. **O nome do arquivo não oferece criptografia nem controle de acesso.**

Como orientação técnica, mantenha no JSON versionado apenas parâmetros que possam ser lidos por quem tem acesso ao código ou ao pacote. Forneça segredos na execução por um mecanismo com acesso restrito. Um cofre como o Azure Key Vault, integrado à aplicação ou à hospedagem, é uma opção.

| Dado do projeto | Chave usada pela aplicação | Nome equivalente em variável de ambiente |
|---|---|---|
| Conexão da Aula 102 | `ConnectionStrings:Connection` | `ConnectionStrings__Connection` |
| Chave de assinatura do JWT | `Settings:JWT:SigningKey` | `Settings__JWT__SigningKey` |
| Duração do JWT em minutos | `Settings:JWT:ExpiresMinutes` | `Settings__JWT__ExpiresMinutes` |

Os nomes de JWT seguem os exemplos reconstruídos na Aula 165. O provedor de variáveis de ambiente traduz `__` para `:` ao carregar uma chave hierárquica. Uma variável de ambiente também precisa de proteção. Quem tem acesso ao processo, a certas telas administrativas ou a um diagnóstico pode conseguir ler seu valor.

### Como ler os valores sem imprimi-los?

Este trecho ilustra uma verificação de presença na inicialização. Ele não abre uma conexão nem valida a qualidade da chave criptográfica.

```csharp
var builder = WebApplication.CreateBuilder(args);

var connection = builder.Configuration.GetConnectionString("Connection");
var signingKey = builder.Configuration["Settings:JWT:SigningKey"];

if (builder.Environment.IsProduction())
{
    if (string.IsNullOrWhiteSpace(connection))
        throw new InvalidOperationException("Conexão de produção ausente.");

    if (string.IsNullOrWhiteSpace(signingKey))
        throw new InvalidOperationException("Chave de assinatura ausente.");
}
```

As mensagens indicam o que corrigir e preservam os valores. Para o banco, ainda é preciso conferir destino, rede e permissões. Para o JWT, é preciso verificar a configuração de emissão e de validação e os requisitos do algoritmo escolhido.

### Quatro lugares onde um segredo pode escapar

| Lugar | Risco | Medida prática |
|---|---|---|
| Git | Um arquivo sensível já foi enviado em um commit | Revogar ou rotacionar a credencial exposta. O `.gitignore` não apaga o histórico |
| Saída de `dotnet publish` | Um JSON local acompanha as DLLs | Examinar a saída e definir quais arquivos podem ser publicados |
| Imagem Docker | Uma cópia ampla ou parâmetros de build expõem valores | Limitar o contexto com `.dockerignore`, copiar só o necessário e usar mecanismos de segredo de build quando indispensáveis |
| Logs | O pipeline ou a aplicação imprime o conteúdo da configuração | Registrar apenas o nome da chave ausente e dados operacionais seguros |

Um arquivo local ignorado pelo Git ainda pode entrar em um build Docker iniciado naquela máquina ou na saída de publicação do .NET. A seção 13 mostra esse segundo caminho com dados fictícios.

## 7. O que é um pipeline e o que significa CI/CD?

Um **pipeline** descreve tarefas automatizadas, suas dependências e as condições para continuar ou interromper o fluxo. O professor antecipa a compilação do CashFlow, a execução dos testes e a construção de uma imagem Docker.

Imagine uma mudança na consulta de despesas. Quem a escreveu consegue abrir a API localmente. A equipe ainda precisa saber se a solução compila a partir do código versionado, se as regras continuam funcionando e se o pacote pode ser instalado em outro ambiente. O pipeline repete essas verificações de forma consistente.

| Prática | Pergunta que responde | Aplicação ao CashFlow |
|---|---|---|
| **CI** — integração contínua (*continuous integration*) | A mudança quebra algum comportamento verificado? | Restaurar dependências, compilar e rodar testes a cada alteração relevante |
| **CD** — entrega contínua (*continuous delivery*) | Existe uma versão validada e pronta para implantação? | Disponibilizar uma imagem identificável. A ida à produção pode depender de aprovação |
| **CD** — implantação contínua (*continuous deployment*) | Uma alteração que passou pelas verificações pode entrar automaticamente em produção? | Implantar a versão elegível sem uma decisão manual para cada mudança |

A sigla **CD** tem esses dois usos. A fala sobre o servidor reconhecer uma imagem e se atualizar indica a intenção de automatizar a implantação. Ainda pode existir uma aprovação antes de a imagem ser disponibilizada ao servidor. A gravação não detalha essa política.

### Uma organização possível

```mermaid
flowchart TD
    A["Mudança no repositório"] --> B["Restaurar e compilar"]
    B --> C{"Build passou?"}
    C -->|Não| X["Interromper e registrar a falha"]
    C -->|Sim| D["Rodar testes de unidade e integração"]
    D --> E{"Testes passaram?"}
    E -->|Não| X
    E -->|Sim| F["Construir e identificar a imagem"]
    F --> G["Publicar no registro"]
    G --> H["Implantar versão autorizada"]
    H --> I{"API saudável e versão correta?"}
    I -->|Sim| J["Concluir a implantação"]
    I -->|Não| K["Interromper e avaliar recuperação"]
```

Na organização ilustrada, uma falha de teste preserva a versão que já atende os clientes. A condição que liga os testes à publicação é essencial. Um pipeline configurado para ignorar o código de saída de um teste pode continuar mesmo depois de uma falha.

## 8. Qual é a diferença entre build, teste, publicação e deploy?

A expressão “publicar a API” aparece em mais de um contexto. Identificar **o que foi produzido e onde está** ajuda a entender a etapa concluída.

| Operação | Exemplo de ferramenta ou comando | Resultado observável |
|---|---|---|
| Restaurar dependências | `dotnet restore` | Dependências resolvidas para o projeto |
| Compilar | `dotnet build` | Assemblies e diagnóstico de compilação |
| Testar | `dotnet test` | Casos aprovados, reprovados e ignorados |
| Preparar arquivos de execução | `dotnet publish` | Diretório com a aplicação e as dependências necessárias ao modo de publicação |
| Construir a imagem | `docker build` | Imagem produzida pelo mecanismo de build |
| Enviar ao registro | `docker push` | Imagem disponível no registro indicado |
| Implantar | Ação da plataforma ou do pipeline | Nova instância criada ou atualizada no ambiente de destino |
| Verificar a implantação | Consulta de saúde e teste funcional curto | Evidência de que a versão esperada está atendendo |

Alguns comandos executam etapas anteriores implicitamente. Por exemplo, `dotnet test` normalmente compila os testes antes de executá-los. Um Dockerfile com múltiplos estágios também pode executar `dotnet publish` durante a construção da imagem. A tabela descreve responsabilidades que podem ser combinadas em um pipeline.

**Armadilha comum.** Um pacote compilado com `-c Release` pode ser iniciado tanto com `DOTNET_ENVIRONMENT=Test` quanto com `DOTNET_ENVIRONMENT=Production`. `Release` é uma configuração de compilação. `Production` é o nome do ambiente de execução. O laboratório adiante usa essa diferença.

## 9. Por que o pipeline precisa dos dois tipos de teste?

A Aula 219 fornece um exemplo concreto. Um desenvolvedor pode manter a validação de tags correta e, por acidente, remover o `Include` da consulta por ID. A consequência depende do que o teste observa.

| Verificação | Pergunta aplicada às tags | Falha que consegue revelar |
|---|---|---|
| Teste unitário do validador | O código de tag `1000` é aceito? | Ausência da validação de enum na coleção |
| Teste unitário do caso de uso | Se o repositório entregar a despesa com tags, a resposta preserva seus valores? | Erro no mapeamento de `Tag.Value` |
| Teste de integração do GET | Uma despesa preparada com tags retorna o array preenchido pela API? | Falha no fluxo entre consulta, mapeamento e serialização, conforme o provedor utilizado |
| Verificação após deploy | A versão publicada consulta uma despesa conhecida no banco correto? | Ambiente incorreto, esquema desatualizado ou falha de acesso aos recursos |

No teste unitário, o mock pode devolver uma entidade já preenchida. Nesse caso, a consulta real do EF Core não foi exercitada. No teste HTTP, conferir apenas `200 OK` deixa passar um corpo contendo `"tags": []`, mesmo que a despesa devesse conter tags.

O teste de integração apresentado anteriormente verifica um array não vazio. Uma verificação mais forte, quando a massa de teste é conhecida, também compara os códigos retornados com os esperados. Se a ordem não fizer parte do contrato, a comparação deve respeitar essa escolha.

**O que a suíte da aula anterior comprova?** O professor mostrou 124 testes passando e, depois, reforçou dois testes existentes que passaram individualmente. Esse número descreve um momento daquela aula. O futuro pipeline precisará descobrir e executar a suíte da revisão que estiver compilando.

Um provedor em memória ajuda a isolar cenários. Comandos SQL, permissões e detalhes de migrations do MySQL merecem verificações próprias em uma base descartável compatível. As credenciais de produção devem ficar fora dos testes automatizados comuns.

## 10. O que o Docker acrescenta?

O Docker permite distribuir a aplicação com os arquivos e dependências de execução definidos na construção da imagem. Isso reduz as diferenças entre máquinas e dá à hospedagem uma unidade identificável para executar.

| Termo | Significado | Exemplo |
|---|---|---|
| Dockerfile | Instruções para montar uma imagem | Publicar o projeto e copiar a saída para uma imagem com o runtime do ASP.NET Core |
| Imagem | Pacote em camadas com os arquivos e a configuração de execução | Uma versão empacotada do CashFlow |
| Contêiner | Uma instância criada a partir da imagem | Um processo da API em execução com os parâmetros do ambiente |
| Registro (*registry*) | Serviço que armazena e distribui imagens | Azure Container Registry é uma opção possível |
| Tag | Nome associado a uma versão da imagem, que pode ser reatribuído conforme as políticas do registro | `cashflow-api:build-42` |
| Digest | Identificador baseado no conteúdo do manifesto da imagem ou do índice | Uma referência completa usa `@sha256:` seguido do hash |

### Duas ideias que compartilham o nome “tag”

Na aula anterior, uma tag classificava uma despesa, como saúde ou educação. Em Docker, a tag identifica uma referência dentro de um repositório de imagens. Mudar a tag de uma imagem não altera as classificações gravadas no banco.

### O que precisa sobreviver à troca de contêiner?

Uma nova instância pode usar a imagem da versão seguinte e receber as configurações do destino ao iniciar. Os dados de usuários e despesas devem continuar disponíveis no banco persistente que fica fora do ciclo de substituição dessa instância.

Se a equipe usa apenas `latest` para identificar versões, o mesmo nome pode apontar para conteúdos diferentes ao longo do tempo. Registrar o commit, o identificador do build e o digest implantado ajuda a responder a uma pergunta operacional importante. **Qual código atendeu esta requisição?**

## 11. Como o servidor identifica que chegou uma versão nova?

Para que a atualização automática anunciada aconteça, é preciso definir como a hospedagem descobre a mudança, como obtém a imagem e como passa a executar a versão escolhida.

Um mecanismo possível é o próprio pipeline atualizar a referência de imagem usada pela hospedagem. Outro é o registro notificar o serviço de hospedagem por meio de um **webhook**, uma chamada HTTP disparada quando ocorre um evento configurado.

O diagrama ilustra o segundo caso. O Azure App Service oferece uma modalidade de implantação contínua por notificação do registro, usada aqui apenas como exemplo técnico.

```mermaid
sequenceDiagram
    participant P as Pipeline
    participant R as Registro de imagens
    participant H as Hospedagem
    participant A as API
    P->>R: Envia a imagem validada
    R-->>H: Notifica a atualização configurada
    H->>R: Solicita a imagem autorizada
    R-->>H: Entrega a imagem
    H->>A: Inicia a versão com as configurações do destino
    H->>A: Verifica a disponibilidade
    alt Versão pronta
        A-->>H: Responde conforme esperado
    else Inicialização falhou
        H->>H: Registra a falha e aciona a recuperação prevista
    end
```

O desenho simplifica a troca de instâncias. A existência de uma verificação de saúde, a manutenção da instância antiga e o retorno automático dependem do serviço escolhido e das políticas configuradas.

### Por que um envio bem-sucedido pode deixar a versão antiga no ar?

Suponha que a hospedagem esteja configurada para `cashflow-api:build-41` e que o pipeline envie `cashflow-api:build-42`. As duas referências podem coexistir. Sem um passo que selecione `build-42`, a hospedagem pode continuar solicitando `build-41`.

O mesmo raciocínio vale para um digest fixo. Ele torna a versão inequívoca, mas uma nova implantação precisa atualizar a referência para o novo digest. Uma tag acompanhada por webhook exige que o evento corresponda ao repositório e à tag configurados e que a hospedagem consiga obter a imagem.

## 12. Laboratório com o mesmo pacote em Test e Production

**Complemento executado separadamente.** O programa abaixo usa o SDK .NET 10.0.405 em Linux. Ele lê a configuração, imprime quatro valores fictícios e termina. O nome `CashFlow` serve como dado de exemplo. O programa não inicia a API do curso, não abre conexão com um banco e não consome recursos do Azure.

A pergunta do experimento é simples. **Se a compilação é a mesma, por que o limite de linhas pode mudar entre execuções?** A opção `Relatorios:LimiteDeLinhas` existe apenas neste laboratório.

### 12.1. Criar o projeto em uma pasta de estudos

```sh
dotnet new web --name EstudoDeploy --framework net10.0 --no-restore
cd EstudoDeploy
```

Substitua o conteúdo de `Program.cs` pelo código a seguir. O modelo Web já habilita os *implicit usings* necessários.

```csharp
var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var ambiente = builder.Environment.EnvironmentName;
var nome = config["Aplicacao:Nome"];
var limite = config.GetValue<int>("Relatorios:LimiteDeLinhas");
var emMemoria = config.GetValue<bool>("InMemoryTest");

if (builder.Environment.IsProduction() && emMemoria)
{
    Console.Error.WriteLine("InMemoryTest não pode estar ativo em Production.");
    return 2;
}

Console.WriteLine($"{ambiente} | {nome} | {limite} | InMemoryTest={emMemoria}");
return 0;
```

A condição com `IsProduction()` é uma proteção didática acrescentada ao exemplo. O ASP.NET Core não conhece o significado de `InMemoryTest` por conta própria. Em uma API real, essa regra deve ser avaliada antes de operações que dependam do banco escolhido.

### 12.2. Configurar os arquivos na raiz do projeto

Substitua o conteúdo de **`appsettings.json`**.

```json
{
  "Aplicacao": { "Nome": "CashFlow" },
  "Relatorios": { "LimiteDeLinhas": 100 },
  "InMemoryTest": false
}
```

Crie **`appsettings.Test.json`**.

```json
{
  "Relatorios": { "LimiteDeLinhas": 5 },
  "InMemoryTest": true
}
```

Crie **`appsettings.Production.json`**.

```json
{
  "Relatorios": { "LimiteDeLinhas": 500 }
}
```

Mantenha o `appsettings.Development.json` criado pelo modelo. Ele será útil na inspeção da pasta de saída.

### 12.3. Publicar uma única vez

```sh
dotnet publish -c Release -o ../publicado
cd ../publicado
```

Execute a DLL dentro da pasta publicada. Assim, o diretório de trabalho contém os arquivos de configuração que vamos observar. Como o processo inicia diretamente pela DLL, o perfil local de `launchSettings.json` não interfere no exemplo.

### 12.4. Executar seis cenários em Bash

Use um terminal de estudo. A primeira linha limpa as variáveis relevantes na sessão. As atribuições colocadas antes de cada comando valem somente para aquele processo.

```bash
unset DOTNET_ENVIRONMENT ASPNETCORE_ENVIRONMENT Relatorios__LimiteDeLinhas InMemoryTest

dotnet EstudoDeploy.dll

DOTNET_ENVIRONMENT=Test dotnet EstudoDeploy.dll

DOTNET_ENVIRONMENT=Production dotnet EstudoDeploy.dll

DOTNET_ENVIRONMENT=Production Relatorios__LimiteDeLinhas=750 dotnet EstudoDeploy.dll

DOTNET_ENVIRONMENT=Production Relatorios__LimiteDeLinhas=750 dotnet EstudoDeploy.dll --Relatorios:LimiteDeLinhas=900

DOTNET_ENVIRONMENT=Production InMemoryTest=true dotnet EstudoDeploy.dll
echo "$?"
```

| Cenário executado | Saída observada | O que explica o resultado |
|---|---|---|
| 1. Sem ambiente explícito | `Production / CashFlow / 500 / False` | O ambiente padrão seleciona o arquivo de produção |
| 2. Ambiente de testes | `Test / CashFlow / 5 / True` | O JSON de teste substitui o limite e a flag |
| 3. Produção explícita | `Production / CashFlow / 500 / False` | O JSON específico fornece o limite. A flag vem do arquivo base |
| 4. Variável de ambiente | `Production / CashFlow / 750 / False` | A variável sobrescreve o limite do JSON |
| 5. Argumento de linha de comando | `Production / CashFlow / 900 / False` | O argumento prevalece sobre a variável |
| 6. Flag de teste em produção | `InMemoryTest não pode estar ativo em Production.` | A regra do laboratório encerra o processo com código `2` |

A tabela abrevia a formatação das linhas. Todos os cenários usaram o mesmo arquivo `EstudoDeploy.dll`. O valor `CashFlow` permaneceu porque os arquivos específicos não redefiniram `Aplicacao:Nome`.

O sexto cenário é um exemplo de falha intencional que um pipeline pode detectar pelo código de saída. Em uma sessão Bash configurada com `set -e`, o shell pode parar no comando que retorna `2` antes de executar o `echo`.

### 12.5. Reproduzir a precedência no PowerShell

A sintaxe abaixo adapta os cenários 2 a 5 para uma sessão nova do PowerShell, dentro de `publicado`. A execução registrada na tabela foi feita em Bash.

```powershell
$env:DOTNET_ENVIRONMENT = "Test"
dotnet EstudoDeploy.dll

$env:DOTNET_ENVIRONMENT = "Production"
dotnet EstudoDeploy.dll

$env:Relatorios__LimiteDeLinhas = "750"
dotnet EstudoDeploy.dll
dotnet EstudoDeploy.dll --Relatorios:LimiteDeLinhas=900

Remove-Item Env:Relatorios__LimiteDeLinhas
Remove-Item Env:DOTNET_ENVIRONMENT
```

No PowerShell, as atribuições acima permanecem na sessão até serem removidas ou até o encerramento do terminal. Esse detalhe pode explicar por que um valor persiste depois de editar um JSON.

## 13. Laboratório sobre os arquivos publicados

Depois do primeiro `dotnet publish`, a listagem dos arquivos `appsettings*.json` no diretório `publicado` mostrou quatro nomes.

```text
appsettings.Development.json
appsettings.Production.json
appsettings.Test.json
appsettings.json
```

O processo iniciado em `Production` leu a configuração desse ambiente. Mesmo assim, o pacote continha também os arquivos de desenvolvimento e teste. Se qualquer um deles tivesse uma senha real, quem tivesse acesso ao pacote poderia encontrá-la.

### 13.1. Controlar o conteúdo da publicação

Para testar uma alternativa, acrescente o seguinte grupo dentro de `<Project>`, antes de `</Project>`, no arquivo `EstudoDeploy.csproj` do projeto de estudo.

```xml
<ItemGroup>
  <Content Update="appsettings.Test.json;appsettings.Development.json"
           CopyToPublishDirectory="Never" />
</ItemGroup>
```

`Update` altera os metadados dos itens que o SDK Web já inclui. `CopyToPublishDirectory="Never"` impede a cópia desses itens na publicação desse projeto. A regra se aplica às publicações que usam esse arquivo de projeto, inclusive se alguém pretender usar a saída em testes.

A partir da pasta `publicado`, volte à pasta do projeto e escolha **um diretório de saída novo**. Isso evita confundir arquivos antigos com os produzidos pela segunda publicação.

```sh
cd ../EstudoDeploy
dotnet publish -c Release -o ../publicado-restrito
cd ../publicado-restrito
```

Na segunda execução, a listagem de `appsettings*.json` mostrou somente os dois arquivos abaixo.

```text
appsettings.Production.json
appsettings.json
```

### 13.2. Prever e conferir o comportamento

Antes de ler as saídas, faça uma previsão. Se o nome do ambiente continuar sendo `Test`, de onde virão o limite e a flag na ausência de `appsettings.Test.json`?

```bash
DOTNET_ENVIRONMENT=Production dotnet EstudoDeploy.dll
DOTNET_ENVIRONMENT=Test dotnet EstudoDeploy.dll
```

**Saída observada no segundo pacote**

```text
Production | CashFlow | 500 | InMemoryTest=False
Test | CashFlow | 100 | InMemoryTest=False
```

O nome `Test` continuou correto. Como o arquivo específico era opcional na configuração padrão e estava ausente, o limite `100` e a flag `false` vieram do arquivo base.

**Consequência para o CashFlow.** Uma suíte que dependa de `InMemoryTest=true` precisa garantir essa condição ao preparar a aplicação. Executar testes a partir de um pacote que perdeu o arquivo específico pode fazer a aplicação escolher o provedor de dados errado. Uma proteção adicional seria validar o modo de banco e o destino permitido antes de inserir qualquer massa de teste.

Esse ajuste de MSBuild é uma opção para o laboratório. Ele não protege valores copiados por outros meios, como um `COPY . .` no Dockerfile, e também não corrige segredos já presentes nos dois arquivos restantes.

## 14. Como acompanhar uma mudança do código até o usuário?

Considere uma alteração hipotética no endpoint de consulta de despesas. O requisito é preservar as classificações `1` e `8` de uma despesa conhecida. Ao acompanhar a mudança, registre evidências em cada etapa.

| Etapa | Evidência esperada | Se houver falha |
|---|---|---|
| Código | Commit que contém o ajuste e o teste correspondente | Conferir a revisão que o pipeline recebeu |
| CI | Build aprovado e testes relevantes descobertos e executados | Corrigir a primeira falha reproduzível ou a seleção incorreta dos testes |
| Imagem | Digest associado ao build aprovado | Conferir o artefato empacotado |
| Registro | Imagem publicada no repositório de destino | Conferir o envio e as permissões do pipeline |
| Hospedagem | Versão efetivamente em execução e inicialização saudável | Conferir referência, permissão de leitura e configuração do ambiente |
| Requisição | A conta de verificação recebe `200` e os códigos esperados | Conferir titularidade, consulta, esquema, dados e mapeamento |

Uma verificação curta das funcionalidades essenciais após a implantação é chamada de *smoke test*. Para o CashFlow, uma consulta de leitura com uma conta autorizada e dados próprios de verificação permite conferir autenticação, acesso ao banco e resposta HTTP sem alterar despesas reais.

### Quando a API responde, mas o resultado está errado

| Sintoma | Primeira hipótese a investigar |
|---|---|
| A API responde `401` para um token recém-emitido | Conferir ambiente de emissão, assinatura, expiração e parâmetros de validação, sem imprimir o token |
| Um membro recebe `403` ao gerar relatório | Conferir a regra de acesso administrativo da [Aula 195](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md). A recusa pode estar correta |
| A despesa de teste retorna `404` | Conferir o banco, a existência do registro e se o titular corresponde à conta usada |
| A despesa retorna `200` com tags vazias | Conferir dados, `Include` e mapeamento de `Tag.Value` |
| O registro recebeu a imagem, mas os clientes ainda veem a versão anterior | Comparar o digest publicado com o efetivamente selecionado na hospedagem |
| A nova versão inicia e falha ao acessar `Tags` | Conferir se a migration foi aplicada no banco apontado pela configuração efetiva |

**Retorno à versão anterior, ou rollback.** Se a atualização introduzir uma falha, pode ser possível selecionar a imagem anterior conhecida. Antes disso, é necessário verificar se ela continua compatível com o banco e as configurações atuais. O retorno de uma imagem, por si só, não desfaz migrations nem restaura registros alterados.

## 15. Exercícios de revisão

1. Que problema o deploy resolve para um aplicativo que precisa usar o CashFlow quando o computador do desenvolvedor está desligado?
2. Quais etapas o professor atribui explicitamente aos pipelines na introdução? Quais escolhas técnicas ainda ficam abertas?
3. Se o login funciona, por que a consulta de uma despesa com tags ainda pode falhar por causa do esquema?
4. Uma aplicação publicada com `-c Release` obrigatoriamente usará `Production`? Como o laboratório permite verificar isso?
5. Se a chave aparecer no JSON base, no arquivo de produção e em uma variável de ambiente, qual valor vence na configuração padrão? O que acontece com as chaves não repetidas?
6. Como representar `Settings:JWT:SigningKey` em uma variável de ambiente? Por que é preciso proteger seu valor mesmo fora do Git?
7. Um arquivo está no `.gitignore`. Isso basta para impedir que apareça no pacote publicado ou na imagem?
8. Em que situação uma implantação pode ser automática, mas a liberação de cada mudança ainda depender de uma pessoa?
9. Por que o teste unitário do caso de uso pode continuar passando após a remoção do `Include` no repositório?
10. Quais são as diferenças entre imagem, contêiner e registro?
11. O pipeline enviou a imagem `build-42`, mas a hospedagem usa `build-41`. Qual hipótese investigar antes de reconstruir a imagem?
12. Por que o segundo pacote do laboratório iniciou em `Test` com `InMemoryTest=False`?
13. Qual verificação adicional torna o `200 OK` do GET de uma despesa mais significativo para uma mudança nas tags?
14. Em que situação restaurar a imagem anterior pode ser insuficiente para recuperar o serviço?

<details>
<summary><strong>Gabarito comentado — 14 respostas</strong></summary>

1. **Disponibilidade da API.** A hospedagem executa a aplicação e fornece um endereço acessível aos clientes. O serviço deixa de depender da sessão local do desenvolvedor.
2. **Build, testes de unidade, testes de integração e criação das imagens Docker.** A hospedagem deverá identificar novas versões. A introdução deixa para as próximas aulas os serviços específicos, a ferramenta de pipeline e a forma de proteger segredos e disparar atualizações.
3. **Cada fluxo pode depender de tabelas distintas.** O login pode consultar `Users` com sucesso enquanto a consulta de despesas tenta acessar uma tabela `Tags` que ainda não foi criada.
4. **Não.** A configuração do build e o ambiente de execução são independentes. O mesmo arquivo publicado em Release foi executado em `Test` e `Production`.
5. **A variável de ambiente prevalece nesse conjunto de fontes.** O provedor de maior prioridade substitui o valor da chave coincidente. As demais chaves continuam disponíveis.
6. **`Settings__JWT__SigningKey`.** Os sublinhados duplos preservam a estrutura hierárquica. Variáveis podem ser expostas por logs, diagnósticos ou permissões administrativas excessivas.
7. **Não.** O Git, o mecanismo de publicação do .NET e o contexto de build do Docker têm regras próprias. É preciso verificar o que entra no artefato final.
8. **Quando existe aprovação antes da promoção da versão.** A pessoa autoriza a liberação e as etapas seguintes podem rodar automaticamente. A atualização automática do servidor não revela sozinha toda a política de CD.
9. **O mock pode fornecer as tags já carregadas.** O teste comprova o comportamento do caso de uso com a entrada recebida. Uma consulta real precisa ser exercitada para detectar a falha de carregamento.
10. **A imagem empacota a aplicação, o contêiner é uma instância e o registro armazena e distribui imagens.** É possível iniciar várias instâncias a partir da mesma imagem.
11. **Conferir a seleção da versão.** Verifique a referência monitorada, o gatilho de implantação e o digest em execução. O envio de uma tag diferente pode ter preservado a referência antiga.
12. **O arquivo específico ficou fora da publicação.** O ambiente veio da variável, mas a flag veio do JSON base. O programa não deduz o valor de `InMemoryTest` a partir do nome `Test`.
13. **Comparar o conteúdo de `tags` com as classificações conhecidas.** Um array preenchido com códigos errados também pode acompanhar uma resposta HTTP bem-sucedida.
14. **Quando a infraestrutura ou o esquema já se tornou incompatível com a versão anterior.** Uma coluna removida, por exemplo, pode impedir a versão antiga de consultar os dados. A recuperação precisa considerar esses recursos separadamente.

</details>

## 16. Mapa mental e conclusão

```mermaid
mindmap
  root((CashFlow em produção))
    Azure
      Hospedagem da API
      Banco persistente
      Acesso de sites e aplicativos
    Configuração
      Arquivo base e ambiente
      Segredos protegidos
      Isolamento dos testes
    Integração contínua
      Compilação
      Testes de unidade
      Testes de integração
    Docker
      Imagem identificada
      Registro de imagens
      Contêiner em execução
    Entrega e implantação
      Seleção da versão
      Atualização do servidor
      Verificação e recuperação
```

Ao acompanhar as próximas aulas, separe três perguntas. **Qual versão foi produzida? Qual configuração ela recebeu ao iniciar? Qual versão está respondendo aos clientes?** O commit e o digest ajudam na primeira. Os provedores de configuração explicam a segunda. A inspeção da hospedagem e uma consulta funcional ajudam a responder à terceira.

O resultado esperado ao final do módulo é uma API disponível para clientes reais e um processo repetível de atualização. Nesta introdução, o professor apresentou a direção do trabalho. No laboratório complementar, foram verificadas localmente a precedência da configuração e a seleção de arquivos pelo SDK Web. Não houve criação de recursos Azure, execução da suíte do CashFlow, construção de imagem Docker ou implantação em produção.

### Referências técnicas

**Ambientes, configuração e segurança**

- [Microsoft Learn — Ambientes de execução do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/environments?view=aspnetcore-10.0)
- [Microsoft Learn — Provedores, precedência e chaves hierárquicas](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0)
- [Microsoft Learn — Armazenamento seguro de segredos de aplicação](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-10.0)
- [Microsoft Learn — Azure Key Vault](https://learn.microsoft.com/en-us/azure/key-vault/general/overview)
- [Git — Comportamento de gitignore e arquivos já rastreados](https://git-scm.com/docs/gitignore)

**Compilação, publicação e dados**

- [CLI do .NET — dotnet test](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test)
- [CLI do .NET — dotnet publish](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-publish)
- [MSBuild — CopyToPublishDirectory](https://learn.microsoft.com/pt-br/dotnet/core/project-sdk/msbuild-props#copytopublishdirectory)
- [EF Core — Estratégias para aplicar migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying)

**CI/CD, Docker e Azure**

- [Microsoft Learn — Integração contínua](https://learn.microsoft.com/en-us/devops/develop/what-is-continuous-integration)
- [Microsoft Learn — Entrega contínua](https://learn.microsoft.com/en-us/devops/deliver/what-is-continuous-delivery)
- [AWS — Diferenças entre entrega contínua e implantação contínua](https://aws.amazon.com/devops/continuous-delivery/)
- [Docker — Imagens, registros e contêineres](https://docs.docker.com/learn/content/what-is-a-container/)
- [Docker — Identificação de imagens por digest](https://docs.docker.com/dhi/explore/security-concepts/digests/)
- [Docker — Contexto de build e .dockerignore](https://docs.docker.com/build/concepts/context/)
- [Docker — Uso de segredos durante o build](https://docs.docker.com/build/building/secrets/)
- [Microsoft Learn — Azure Container Registry](https://learn.microsoft.com/en-us/azure/container-registry/container-registry-intro)
- [Microsoft Learn — Exemplo de atualização de contêiner por webhook no Azure App Service](https://learn.microsoft.com/en-us/azure/app-service/deploy-ci-cd-custom-container)
- [Microsoft Learn — Práticas de implantação segura e recuperação](https://learn.microsoft.com/en-us/azure/well-architected/operational-excellence/safe-deployments)
