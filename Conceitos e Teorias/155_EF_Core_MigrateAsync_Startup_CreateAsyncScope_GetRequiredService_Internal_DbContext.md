# Aula 155 — Migrations automáticas no startup: MigrateAsync, CreateAsyncScope e encapsulamento do DbContext

> **Objetivo:** compreender como executar migrations pendentes durante a inicialização de uma aplicação ASP.NET Core, resolver serviços Scoped fora de uma requisição HTTP e preservar o encapsulamento da infraestrutura.
>
> **Pré-requisito:** [Aula 154 — EF Core Migrations e Database Update](154_Entity_Framework_Core_Migrations_Dotnet_EF_Database_Update_Model_Snapshot_DbContext.md).
>
> **Fonte:** transcrição de aproximadamente 11min18s, lida integralmente do arquivo fornecido. O professor cria uma função local MigrateDatabase em Program.cs, abre um escopo assíncrono, mantém CashFlowDbContext como internal, extrai a resolução do contexto para a classe pública estática DatabaseMigration em Infrastructure e utiliza Database.MigrateAsync. Testa o startup após apagar o esquema CashFlowDB e verifica sua recriação pelo MySQL Workbench.
>
> **Fidelidade:** os fragmentos de código foram reconstruídos a partir da narração; os nomes e a sequência das chamadas são identificáveis, mas os namespaces exatos e a configuração integral de Program.cs não são exibidos na transcrição. As explicações sobre descarte, Service Locator, ambientes e implantação são complementos técnicos. A demonstração utiliza um banco vazio, não comprova preservação de dados existentes nem constitui teste de produção.

## 1. Problema: aplicar migrations manualmente

Na aula 154, o professor apresentou dois comandos distintos:

```sh
dotnet ef migrations add InitialMigration --project CashFlow.Infrastructure --startup-project CashFlow.API

dotnet ef database update --project CashFlow.Infrastructure --startup-project CashFlow.API
```

O primeiro gera os arquivos de migration. O segundo aplica migrations pendentes ao banco.

O inconveniente identificado pelo professor é precisar executar o segundo comando manualmente após cada mudança de esquema.

A proposta desta aula é transferir a responsabilidade de **aplicar migrations já existentes** para a inicialização da API.

```text
Alterar o modelo
    |
    v
Gerar migration pelo CLI
    |
    v
Iniciar a API
    |
    v
Aplicar migrations pendentes
    |
    v
Iniciar atendimento HTTP
```

A automação não substitui a geração nem a revisão das migrations. Se o modelo mudar, ainda será necessário gerar a migration adequada quando houver alterações no esquema persistido.

## 2. Program.cs e o startup da aplicação

Program.cs é o ponto de entrada da aplicação no modelo de hospedagem utilizado pelo ASP.NET Core.

O professor acrescenta uma função local assíncrona chamada MigrateDatabase, invocada antes de app.Run().

Estrutura reduzida e reconstruída:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Registros de serviços e demais configurações existentes.

var app = builder.Build();

// Configurações do pipeline HTTP existentes.

await MigrateDatabase();

app.Run();

async Task MigrateDatabase()
{
    // Preparação e aplicação das migrations.
}
```

Esse é um fragmento didático, não um Program.cs completo para substituir o arquivo da aplicação.

A função local ajuda a organizar o código de inicialização. Ela pode acessar a variável app declarada no escopo externo.

### Por que chamar antes de app.Run()?

O objetivo é preparar a estrutura do banco antes de a aplicação começar a receber requisições.

O await faz com que o fluxo prossiga para app.Run() somente após a conclusão bem-sucedida da tarefa retornada pela função.

Caso a migration lance uma exceção não tratada, o startup não chega normalmente à chamada de app.Run(). Isso evita iniciar a API presumindo que o banco foi preparado quando a operação falhou.

Não significa que todas as operações realizadas no banco sejam automaticamente desfeitas em caso de falha; transações e operações DDL dependem do provider e da migration.

## 3. Criar um escopo de injeção de dependência manualmente

A primeira linha implementada pelo professor é:

```csharp
await using var scope = app.Services.CreateAsyncScope();
```

Para entender essa instrução, é necessário recordar os ciclos de vida de serviços estudados anteriormente.

| Ciclo de vida | Comportamento |
|---|---|
| Transient | Nova instância por resolução, em condições usuais |
| Scoped | Uma instância por escopo para o registro do serviço |
| Singleton | Uma instância compartilhada durante a vida do contêiner |

No ASP.NET Core, normalmente cada requisição HTTP possui um escopo de DI.

O DbContext registrado por AddDbContext utiliza, por padrão, o ciclo de vida Scoped. O professor precisa resolver esse contexto antes de qualquer requisição HTTP.

Nesse momento, não existe o escopo automático de uma requisição. Por isso, cria um escopo explícito.

```text
Contêiner raiz: app.Services
     |
     +-- Escopo manual de inicialização
     |       +-- CashFlowDbContext
     |
     +-- Escopo da requisição A (posteriormente)
     |       +-- CashFlowDbContext A
     |
     +-- Escopo da requisição B (posteriormente)
             +-- CashFlowDbContext B
```

A explicação do professor utiliza a analogia de simular a chegada de uma requisição. Tecnicamente, CreateAsyncScope não cria uma requisição HTTP, um HttpContext ou uma chamada a Controller. Cria somente um escopo do contêiner de dependências.

Resolver um serviço Scoped diretamente do provedor raiz pode produzir erro quando a validação de escopos está habilitada ou promover indevidamente sua duração para a do contêiner raiz. Criar o escopo evita esse problema.

## 4. Entender await using

A construção possui duas responsabilidades distintas:

```csharp
await using var scope = app.Services.CreateAsyncScope();
```

- CreateAsyncScope cria um escopo que oferece suporte ao descarte assíncrono.
- await using determina que o descarte assíncrono será aguardado ao sair do escopo léxico da variável.

CreateAsyncScope não retorna uma Task que precisa ser aguardada para criar o escopo. O await de await using está associado ao descarte, não à criação.

A variável scope representa um AsyncServiceScope. Ela expõe ServiceProvider, que permite resolver serviços daquele escopo.

### Comparação complementar

```csharp
using var scope = app.Services.CreateScope();
```

Essa forma realiza descarte síncrono.

```csharp
await using var scope = app.Services.CreateAsyncScope();
```

Essa forma permite aguardar DisposeAsync. É especialmente adequada quando o escopo possui serviços descartáveis assincronamente.

Ao terminar a função local, o escopo será descartado, inclusive quando ocorrer uma exceção durante a execução do seu corpo. O contêiner gerencia o descarte dos serviços que criou, como o DbContext resolvido naquele escopo.

Não é necessário adicionar um using separado para descartar manualmente esse contexto. O professor inicialmente experimenta uma declaração com using e depois a remove ao mover a resolução para a infraestrutura.

O descarte do escopo não exclui o banco de dados nem reverte as migrations aplicadas.

## 5. Recuperar dependências: IServiceProvider

O professor inicialmente tenta resolver CashFlowDbContext em Program.cs.

A ideia do código é:

```csharp
var dbContext = scope.ServiceProvider.GetService<CashFlowDbContext>();
```

IServiceProvider representa o contrato de um provedor de serviços. É utilizado para obter uma instância de um tipo registrado no contêiner.

O código depende de o contexto estar registrado e de as dependências necessárias para construí-lo estarem disponíveis.

### GetService versus GetRequiredService

Durante a implementação, o professor substitui GetService por GetRequiredService.

| Método | Quando o serviço não foi registrado |
|---|---|
| GetService<T>() | Retorna null quando o tipo não pode ser encontrado |
| GetRequiredService<T>() | Lança uma exceção quando o serviço obrigatório não está disponível |

Ambos podem lançar exceções se houver falhas na construção de um serviço registrado.

Como o DbContext é indispensável para aplicar migrations, GetRequiredService expressa melhor a intenção. Não há motivo para prosseguir sem o contexto.

```csharp
var dbContext = serviceProvider
    .GetRequiredService<CashFlowDbContext>();
```

A chamada resolve o serviço já registrado. Ela não registra uma nova dependência e não exige que se escreva new CashFlowDbContext manualmente.

Os métodos genéricos de resolução são disponibilizados pelas extensões de Microsoft.Extensions.DependencyInjection.

## 6. O problema do modificador internal

Ao tentar acessar CashFlowDbContext diretamente em Program.cs, o professor encontra um erro de acesso ao tipo.

O contexto está declarado como internal dentro do projeto Infrastructure.

```csharp
internal class CashFlowDbContext : DbContext
{
    // Configuração e entidades já existentes.
}
```

Esse modificador restringe o acesso ao tipo ao assembly em que ele está definido, ressalvadas configurações explícitas de assemblies amigos.

Cada projeto normalmente produz seu próprio assembly. Portanto, uma referência ao projeto Infrastructure não permite automaticamente que API utilize seus tipos internal.

O professor demonstra temporariamente a mudança para public e observa que Program.cs consegue reconhecer o contexto. Entretanto, decide voltar para internal.

### Por que preservar internal?

A API precisa iniciar a operação de migração, mas não precisa conhecer diretamente o tipo concreto de persistência.

Manter o DbContext interno reduz a superfície pública da infraestrutura e evita disponibilizar desnecessariamente detalhes de implementação.

É uma decisão de encapsulamento, não um mecanismo de segurança de dados ou de autorização HTTP.

## 7. Classe pública DatabaseMigration em Infrastructure

Para resolver o problema de acessibilidade, o professor cria DatabaseMigration dentro da pasta Migrations do projeto Infrastructure.

A classe e o método são public e static.

A reconstrução do código final é:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
// Adicionar o using do namespace real de CashFlowDbContext, se necessário.

namespace CashFlow.Infrastructure.Migrations;

public static class DatabaseMigration
{
    public static async Task MigrateDatabase(
        IServiceProvider serviceProvider)
    {
        var dbContext = serviceProvider
            .GetRequiredService<CashFlowDbContext>();

        await dbContext.Database.MigrateAsync();
    }
}
```

O namespace é ilustrativo. Deve corresponder à organização efetiva do projeto.

| Elemento | Responsabilidade |
|---|---|
| public class | Permite acesso pela API |
| static class | Não exige criar uma instância |
| public static async Task | Expõe uma operação assíncrona sem valor de retorno |
| IServiceProvider | Recebe o provedor do escopo criado na API |
| GetRequiredService | Resolve o contexto obrigatório |
| MigrateAsync | Aplica migrations pendentes |

O contexto continua internal. A classe pública utiliza o tipo internamente, mas não o expõe em sua assinatura pública.

O professor não registra DatabaseMigration no contêiner de DI porque o método é estático e recebe o provedor como parâmetro.

### Organização de responsabilidades

```text
API / Program.cs
    |
    +-- Cria e gerencia o escopo
    |
    v
Infrastructure / DatabaseMigration
    |
    +-- Resolve o DbContext interno
    |
    v
CashFlowDbContext.Database.MigrateAsync()
```

Essa separação mantém o código de inicialização simples e concentra a operação relacionada à persistência na infraestrutura.

## 8. Program.cs após a extração

O professor move a resolução do contexto para DatabaseMigration. A função local fica responsável apenas por criar o escopo e delegar a migração.

```csharp
using CashFlow.Infrastructure.Migrations;

// Demais configurações do Program.cs.

await MigrateDatabase();

app.Run();

async Task MigrateDatabase()
{
    await using var scope = app.Services.CreateAsyncScope();

    await DatabaseMigration.MigrateDatabase(
        scope.ServiceProvider);
}
```

Esse fragmento pressupõe que app foi criado e que os serviços foram configurados anteriormente.

A chamada precisa de await. Sem aguardar a tarefa, a aplicação pode prosseguir antes da conclusão da migração, o escopo pode ser descartado prematuramente e falhas podem deixar de ser observadas adequadamente.

O await dentro da classe DatabaseMigration também garante que o método não termine antes de MigrateAsync completar sua execução.

### Complemento: composição e Service Locator

A resolução explícita por IServiceProvider é adequada para uma operação de composição e startup como esta, em que é preciso acessar uma dependência Scoped fora de uma requisição.

Não utilizar o provedor de serviços indiscriminadamente dentro de entidades e casos de uso. Nessas camadas, a injeção explícita de dependências pelo construtor normalmente deixa os contratos mais claros e facilita testes.

Uma alternativa de design seria um serviço de migração registrado no contêiner e resolvido dentro do escopo. Essa alternativa não foi implementada na aula.

## 9. Database.MigrateAsync

O método executado pelo professor é:

```csharp
await dbContext.Database.MigrateAsync();
```

A propriedade Database fornece a fachada do banco de dados do contexto (DatabaseFacade). MigrateAsync é uma extensão do EF Core para providers relacionais com suporte a migrations.

A operação aplica as migrations conhecidas que ainda não foram registradas como aplicadas. Dependendo do provider, da conexão e das permissões, também pode criar o banco se ele não existir.

O histórico padrão do EF Core é a tabela __EFMigrationsHistory, estudada na aula 154.

Exemplo ilustrativo:

| Migrations disponíveis | Histórico do banco | Resultado esperado |
|---|---|---|
| A, B | Nenhuma | Aplicar A e B |
| A, B | A | Aplicar B |
| A, B | A e B | Nenhuma migration pendente |

O EF Core não gera automaticamente novas migrations a partir de alterações no código ao executar MigrateAsync.

### MigrateAsync versus EnsureCreatedAsync

**Complemento:** os métodos não são equivalentes.

| Método | Finalidade |
|---|---|
| MigrateAsync | Aplicar o histórico de migrations ao esquema |
| EnsureCreatedAsync | Criar o esquema inicial sem utilizar o fluxo normal de migrations |

Não misturar esses mecanismos indiscriminadamente no mesmo banco. Um esquema criado por EnsureCreatedAsync pode não possuir o histórico necessário para migrations posteriores.

A demonstração utiliza MigrateAsync, não EnsureCreatedAsync.

## 10. Teste realizado pelo professor

Antes de testar, o professor utiliza o MySQL Workbench e apaga o esquema CashFlowDB por meio de Drop Schema e Drop Now.

Depois:

1. Confere que o esquema deixou de aparecer após a atualização da interface.
2. Coloca um breakpoint no código de inicialização.
3. Executa a API pelo Visual Studio.
4. Utiliza F10 para avançar e F11 para entrar na função de migração.
5. Observa a criação do escopo e a resolução de CashFlowDbContext.
6. Executa a linha com MigrateAsync sem observar erro.
7. Constata a abertura do Swagger.
8. Retorna ao MySQL Workbench e seleciona Refresh All.
9. Verifica que o esquema e as tabelas foram recriados.

O teste demonstra que a inicialização da API foi capaz de aplicar a migration existente a um banco vazio no ambiente do professor.

Não demonstra:

- Atualização de um banco com dados reais.
- Preservação de registros durante mudanças de esquema.
- Execução concorrente de várias instâncias da API.
- Tratamento de falhas de conexão ou permissões.
- Configuração de rollback e recuperação em produção.

## 11. Cuidado: automação em desenvolvimento e produção

**Complemento técnico.**

Aplicar migrations durante o startup é conveniente em projetos de estudo e determinados ambientes controlados. Não é uma regra universal para produção.

| Risco | Motivo |
|---|---|
| Perda de dados | Algumas migrations removem ou transformam colunas e tabelas |
| Permissões elevadas | O usuário da API pode precisar de permissões DDL que não deveria possuir durante operações comuns |
| Concorrência | Várias instâncias podem tentar migrar o banco; o comportamento depende da versão e do provider |
| Indisponibilidade | Alterações de esquema podem demorar ou bloquear operações |
| Falha de inicialização | A API pode não iniciar se a migration falhar |
| Compatibilidade | A versão anterior da aplicação pode deixar de funcionar com o esquema novo |

Versões mais recentes do EF Core possuem mecanismos adicionais de coordenação de migrations, mas não se deve presumir que todo provider ou implantação elimine todos esses riscos. A versão exata utilizada nesta aula não é narrada.

Em produção, pode ser preferível aplicar migrations em uma etapa separada do deployment, utilizando scripts revisados, migration bundles ou outro mecanismo controlado, com backup e estratégia de recuperação.

Se houver necessidade de restringir a automação ao ambiente de desenvolvimento, uma possibilidade complementar é:

```csharp
if (app.Environment.IsDevelopment())
{
    await MigrateDatabase();
}
```

O professor não adiciona essa condição na gravação. Seu fluxo chama a função diretamente antes de app.Run().

**Não apagar bancos reais para testar migrations.** A exclusão demonstrada é uma preparação deliberada do banco de estudo vazio.

## 12. Fluxo de trabalho a partir desta aula

No cenário implementado:

1. Alterar entidades ou configurações que afetam o modelo persistido.
2. Gerar uma nova migration utilizando dotnet ef migrations add.
3. Revisar o código gerado e versioná-lo.
4. Iniciar a API no ambiente configurado.
5. A API cria um escopo e aplica migrations pendentes antes de iniciar o atendimento.

O comando database update continua disponível. A mudança é que o professor não precisa utilizá-lo manualmente a cada inicialização do ambiente de estudo.

Esse padrão é transferível para qualquer aplicação que precise resolver um serviço Scoped durante o startup, inclusive rotinas controladas de inicialização de dados. Não significa que toda tarefa de infraestrutura deva ser executada automaticamente em cada inicialização.

## 13. Exercícios e revisão

1. Explique por que o DbContext não deve ser resolvido diretamente pelo provedor raiz neste cenário.
2. Escreva uma função local que crie um escopo assíncrono e delegue uma operação a uma classe pública de infraestrutura.
3. Explique por que await using não torna CreateAsyncScope uma operação assíncrona.
4. Compare GetService e GetRequiredService quando o serviço não foi registrado.
5. Explique como uma classe pública consegue utilizar um tipo internal de seu próprio assembly.
6. Diferencie migrations add, database update e MigrateAsync.
7. Proponha uma estratégia para aplicar migrations em uma aplicação com múltiplas instâncias e dados reais.

**Respostas essenciais:** o escopo fornece a duração adequada das dependências Scoped; await using aguarda o descarte; GetRequiredService falha explicitamente se faltar uma dependência obrigatória; tipos internos permanecem acessíveis dentro do assembly; migrations add gera código, enquanto database update e MigrateAsync aplicam migrations já geradas; produção exige revisão, permissões e coordenação.

### Referências para aprofundamento

- Aplicação de migrations: https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying
- Ciclos de vida de serviços: https://learn.microsoft.com/dotnet/core/extensions/dependency-injection#service-lifetimes
- Diretrizes de injeção de dependência: https://learn.microsoft.com/dotnet/core/extensions/dependency-injection-guidelines
- Modificador internal: https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/internal
- EnsureCreated: https://learn.microsoft.com/ef/core/managing-schemas/ensure-created

**Conclusão:** a aula demonstra a automação da aplicação de migrations existentes, utilizando um escopo explícito e uma operação pública na infraestrutura, sem tornar o DbContext público. O resultado é um startup que aguarda a preparação do banco. A geração de novas migrations continua manual, e a segurança de implantação precisa ser avaliada conforme o ambiente.
