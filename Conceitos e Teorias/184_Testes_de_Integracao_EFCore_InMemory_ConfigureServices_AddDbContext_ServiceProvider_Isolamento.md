# Aula 184 — Banco em memória nos testes de integração: EF Core InMemory, ConfigureServices, AddDbContext e IServiceProvider

> **Objetivo:** preparar a substituição do MySQL pelo provedor InMemory do Entity Framework Core nos testes de integração, compreender a configuração do DbContext por injeção de dependência, a acessibilidade entre assemblies e o ciclo de vida do armazenamento em memória.
>
> **Pré-requisitos:** [Aula 90 — DbContext e DbSet](90_DbContext_DbSet_OnConfiguring_e_conexao_MySQL.md), [Aula 101 — AddDbContext e DI](101_Injecao_de_Dependencia_DbContext_AddDbContext_e_refatoracao_ExpensesRepository.md), [Aula 102 — Configuração externa do DbContext](102_Connection_String_dinamica_appsettings_IConfiguration_DbContextOptions_e_UseMySql.md), [Aula 155 — Migrations e escopos de DI](155_EF_Core_MigrateAsync_Startup_CreateAsyncScope_GetRequiredService_Internal_DbContext.md), [Aula 182 — Primeiro teste HTTP e problema do banco](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md) e [Aula 183 — CustomWebApplicationFactory e ambiente Test](183_Testes_de_Integracao_CustomWebApplicationFactory_ConfigureWebHost_UseEnvironment_AppSettings_Test_JWT.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 512 linhas, com início da última fala em 14min16s. O professor explica o armazenamento temporário, simplifica a configuração MySQL com ServerVersion.AutoDetect, instala Microsoft.EntityFrameworkCore.InMemory no projeto WebAPI.Test, adiciona referência a Infrastructure, altera CashFlowDbContext de internal para public e configura o provedor em memória na factory customizada.
>
> **Fidelidade:** nomes transcritos como CacheFlowDBContent, DB7, ADB DB Context e EntryFramework são normalizados, respectivamente, para CashFlowDbContext, DbSet, AddDbContext e Entity Framework. A grafia dos tipos segue as aulas anteriores. Os fragmentos são reconstruídos a partir da narração, não cópias de código-fonte exibido na gravação. A aula termina sem executar o teste: o professor anuncia que a configuração ainda causará um erro e promete explicar a causa na próxima aula. Não é possível confirmar qual exceção ocorrerá. As ressalvas sobre provedores concorrentes, AutoDetect, ciclo de vida e isolamento são complementos técnicos fundamentados em documentação oficial, não correções executadas pelo professor. Nenhum exemplo foi compilado ou executado independentemente.

## 1. Retomando o problema das aulas 182 e 183

Na aula 182, o primeiro teste de integração do cadastro retornou HTTP 201 Created, mas o usuário gerado pelo Bogus foi efetivamente gravado no MySQL de desenvolvimento.

Na aula 183, o professor criou CustomWebApplicationFactory e selecionou o ambiente Test:

```csharp
protected override void ConfigureWebHost(
    IWebHostBuilder builder)
{
    builder.UseEnvironment("Test");
}
```

Também criou appsettings.Test.json, removeu a connection string copiada do ambiente de desenvolvimento e manteve os valores de JWT necessários ao fluxo de cadastro.

Entretanto, selecionar outro ambiente não substitui automaticamente o provedor de persistência registrado na aplicação.

Nesta aula, o professor prepara uma nova configuração do CashFlowDbContext para utilizar o EF Core InMemory, em vez de conectar-se ao MySQL.

| Etapa | Aula |
|---|---|
| Primeiro POST e assertion de HTTP 201 | 182 |
| Separação lógica do ambiente Test | 183 |
| Configuração inicial do provedor em memória | 184 |
| Correção do erro anunciado e nova execução | Próxima aula |

O objetivo continua sendo exercitar a colaboração entre os componentes da aplicação, sem introduzir registros fictícios no banco usado para desenvolvimento.

## 2. Como funciona o fluxo proposto?

O professor descreve um banco temporário armazenado na memória do servidor que hospeda a API de teste.

```text
RegisterUserTest.Success()
        |
        v
HttpClient
        |
        v
API hospedada pela CustomWebApplicationFactory
        |
        v
Controller / Use Case / Validator
        |
        v
Repositório + Unit of Work
        |
        v
CashFlowDbContext
        |
        v
Provedor EF Core InMemory
        |
        v
Armazenamento em memória
        |
        v
Resposta HTTP -> Assertions
```

O teste continua enviando requisições HTTP e verificando a resposta. A diferença pretendida é que as operações de persistência não utilizem o banco MySQL.

A lógica do cadastro, os contratos de repositório e a utilização de SaveChangesAsync permanecem parte do fluxo da aplicação.

A mudança de provedor ocorre na composição do ambiente de teste, e não na implementação da regra de negócio.

**Precisão:** esse diagrama representa o comportamento desejado. A configuração escrita nesta aula ainda não foi executada com sucesso.

## 3. O que é o EF Core InMemory?

O Entity Framework Core possui uma arquitetura de provedores de banco de dados.

Um provedor fornece os serviços necessários para que o EF Core trabalhe com determinado mecanismo de armazenamento.

Exemplos:

| Provedor | Mecanismo |
|---|---|
| Pomelo.EntityFrameworkCore.MySql | MySQL ou MariaDB |
| Microsoft.EntityFrameworkCore.SqlServer | SQL Server |
| Microsoft.EntityFrameworkCore.Sqlite | SQLite |
| Microsoft.EntityFrameworkCore.InMemory | Armazenamento não relacional em memória |

O professor escolhe o último para preparar os testes de integração.

Ele mantém objetos e dados na memória do processo, permitindo utilizar operações do EF Core sem depender de um servidor MySQL.

### Precisão: banco em memória não significa necessariamente banco relacional

A expressão banco de dados real utilizada pelo professor indica que os dados podem ser armazenados e recuperados durante o teste, diferentemente de um mock que devolve resultados previamente definidos.

Entretanto, o provedor EF Core InMemory não implementa um banco relacional completo. Ele funciona como um substituto de persistência, ou database fake, adequado a cenários limitados.

Não confundir:

- EF Core InMemory: armazenamento não relacional utilizado pelo EF Core.
- SQLite em memória: banco relacional que utiliza memória em vez de um arquivo persistente.
- MySQL dedicado aos testes: banco relacional real, isolado dos demais ambientes.

Essa distinção é importante porque a troca de provedor modifica as garantias de comportamento da persistência.

## 4. TestServer em memória versus banco em memória

As aulas anteriores já introduziram TestServer e WebApplicationFactory.

Agora aparece outro recurso que também utiliza memória, mas com uma finalidade diferente.

| Componente | Responsabilidade |
|---|---|
| TestServer | Processar requisições HTTP de teste sem exigir uma porta TCP real na configuração convencional |
| WebApplicationFactory | Configurar e hospedar a aplicação testada |
| EF Core InMemory | Armazenar e recuperar dados em memória pelo EF Core |

É perfeitamente possível utilizar TestServer com MySQL real. Foi precisamente esse tipo de combinação que permitiu a gravação indesejada na aula 182.

Também é possível utilizar um provedor em memória sem executar uma Web API.

Logo, a configuração da hospedagem HTTP e a configuração do banco são responsabilidades independentes.

## 5. Ciclo de vida: quando os dados em memória desaparecem?

O professor explica que o banco em memória é temporário e deixa de ser necessário ao término dos testes.

Essa é a intenção geral: não deixar registros persistidos em um servidor de banco externo depois da execução.

**Ressalva técnica:** não se pode concluir que cada método Fact encerra imediatamente o host ou limpa todos os registros em memória.

Na estrutura com IClassFixture, o xUnit pode compartilhar uma única instância de CustomWebApplicationFactory entre os testes de uma classe.

Além disso, o provedor InMemory permite compartilhar um armazenamento entre diferentes instâncias de DbContext que utilizem o mesmo nome e a mesma raiz de banco.

```text
Factory / provedor interno compartilhado
        |
        +-- Teste A -> grava dados
        |
        +-- Teste B -> pode observar os mesmos dados
```

O armazenamento permanece acessível enquanto sua raiz estiver viva. O encerramento do processo elimina os dados em memória, mas o descarte de uma instância de DbContext não implica automaticamente a exclusão do banco.

Até o descarte da factory, pode haver mais de uma requisição e mais de um cenário utilizando a mesma infraestrutura.

Portanto, a ausência de persistência externa e o isolamento entre testes são problemas distintos.

A aula ainda não define uma estratégia de limpeza, reset ou nomes exclusivos para os bancos.

## 6. CashFlowDbContext como ponte para a persistência

O professor retorna à classe CashFlowDbContext, já desenvolvida no projeto Infrastructure.

O DbContext representa uma sessão de trabalho com o armazenamento, permitindo consultar entidades, acompanhar alterações e salvar mudanças.

A aplicação utiliza propriedades DbSet para representar conjuntos de entidades, como usuários e despesas.

Reconstrução parcial, apenas para contextualização:

```csharp
public class CashFlowDbContext : DbContext
{
    public CashFlowDbContext(
        DbContextOptions<CashFlowDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;

    public DbSet<Expense> Expenses { get; set; } = null!;
}
```

A forma do construtor e a inicialização das propriedades seguem os exemplos anteriores do curso. A gravação não mostra novamente todos os membros do contexto.

O ponto fundamental é que o provedor e suas opções são fornecidos externamente ao DbContext.

Isso permite reutilizar o mesmo tipo de contexto para diferentes ambientes, desde que sua configuração seja compatível com o provedor escolhido.

## 7. Relembrando AddDbContext e DbContextOptions

Na aula 102, o curso removeu a configuração de MySQL que estava diretamente dentro do contexto e transferiu essa responsabilidade para DependencyInjectionExtension.

A configuração anterior pode ser representada assim:

```csharp
var connectionString =
    configuration.GetConnectionString("Connection");

var serverVersion =
    new MySqlServerVersion(new Version(8, 0, 35));

services.AddDbContext<CashFlowDbContext>(config =>
{
    config.UseMySql(connectionString, serverVersion);
});
```

O nome Connection e a versão fixa são exemplos reconstruídos a partir da aula 102; não se afirma que sejam os valores exibidos nesta gravação.

A chamada AddDbContext registra o contexto na coleção de serviços e permite definir as opções utilizadas pelo EF Core.

Por padrão, o contexto é registrado com ciclo de vida scoped.

```text
IServiceCollection
    |
    +-- AddDbContext<CashFlowDbContext>()
            |
            +-- opções do contexto
            +-- provedor MySQL
            +-- criação do contexto por DI
```

Os repositórios recebem CashFlowDbContext pelo construtor. Eles não precisam criar manualmente uma conexão nem selecionar o provedor em cada operação.

Essa separação é justamente o que facilita a adaptação para testes.

## 8. Refatoração adicional: ServerVersion.AutoDetect

O professor aproveita a revisão do registro MySQL para simplificar a especificação da versão do servidor.

Em vez de criar manualmente uma versão fixa, utiliza:

```csharp
services.AddDbContext<CashFlowDbContext>(config =>
{
    config.UseMySql(
        connectionString,
        ServerVersion.AutoDetect(connectionString));
});
```

ServerVersion.AutoDetect pertence ao provedor Pomelo e permite detectar a versão do servidor associado à connection string.

| Estratégia | Característica |
|---|---|
| Versão explícita | Informa antecipadamente a versão esperada do servidor |
| ServerVersion.AutoDetect | Consulta o servidor para identificar sua versão |

A alteração reduz a necessidade de manter manualmente a versão no código.

**Ressalva importante:** AutoDetect não é apenas uma conversão de string. A implementação consulta o servidor, abrindo uma conexão quando necessário.

Assim, se a connection string estiver ausente, incorreta ou apontar para um servidor indisponível, a configuração pode falhar.

Esse aspecto é particularmente relevante no ambiente Test, em que a connection string de desenvolvimento foi removida na aula 183.

A gravação não demonstra que AutoDetect foi executado nos testes, nem confirma que ele seja a causa do erro anunciado no final. É uma possibilidade técnica a investigar quando a configuração original não estiver devidamente substituída.

## 9. Por que a configuração deve ficar no projeto de testes?

O professor considera que o uso de InMemory é uma preocupação específica da suíte de integração.

Por isso, decide configurar o provedor no projeto WebAPI.Test, dentro de CustomWebApplicationFactory.

```text
CashFlow.Infrastructure
    |
    +-- configuração normal do MySQL

WebAPI.Test
    |
    +-- configuração específica do InMemory
    +-- futuros dados iniciais de teste
```

A ideia é não introduzir, na configuração normal de produção, detalhes sobre cenários de teste, dados fictícios ou mecanismos de preparação da suíte.

A camada Infrastructure continua fornecendo a implementação de persistência utilizada pela aplicação.

O projeto de testes passa a adaptar a composição dessas dependências para seu objetivo.

Essa decisão se relaciona com separação de responsabilidades e com o conceito de composition root: concentrar decisões de composição das dependências em pontos apropriados.

**Precisão:** não é proibido configurar provedores distintos conforme o ambiente dentro da própria aplicação. Essa também pode ser uma estratégia válida. O professor escolhe centralizar a personalização no projeto de testes para preservar a separação pretendida.

## 10. Instalando Microsoft.EntityFrameworkCore.InMemory

No Visual Studio, o professor abre Manage NuGet Packages do projeto WebAPI.Test, seleciona Browse e instala:

```text
Microsoft.EntityFrameworkCore.InMemory
```

Esse pacote fornece o provedor e os métodos de extensão necessários à configuração do armazenamento em memória.

A instalação é realizada no projeto de testes, não diretamente em Infrastructure.

Os namespaces relevantes para a configuração são:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
```

O primeiro disponibiliza extensões como UseInMemoryDatabase. O segundo disponibiliza extensões da coleção de serviços, incluindo AddDbContext e BuildServiceProvider, conforme as referências instaladas.

**Complemento:** a versão exata do pacote não é informada na gravação. Deve-se utilizar uma versão compatível com o EF Core empregado pela solução, evitando misturar versões principais incompatíveis.

## 11. ConfigureServices: personalizando os registros do host

Na aula anterior, a factory customizada utilizava somente UseEnvironment.

Agora, o professor encadeia uma segunda configuração:

```csharp
builder.UseEnvironment("Test")
    .ConfigureServices(services =>
    {
        // Configurações do ambiente de teste.
    });
```

O método ConfigureServices permite configurar a coleção de serviços utilizada na hospedagem da aplicação.

Seu callback recebe IServiceCollection, a mesma abstração estudada anteriormente nos registros de injeção de dependência.

```text
IWebHostBuilder
    |
    +-- UseEnvironment("Test")
    |
    +-- ConfigureServices(...)
            |
            +-- IServiceCollection
            +-- registros de DI
```

A aplicação utiliza essa coleção para registrar contextos, casos de uso, repositórios e outros serviços.

**Precisão:** IServiceCollection é uma coleção de descritores de serviços, não o provedor que resolve instâncias. Essa distinção será retomada na seção sobre IServiceProvider.

## 12. Referência de projeto para Infrastructure

O professor tenta escrever:

```csharp
services.AddDbContext<CashFlowDbContext>(config =>
{
});
```

Mas o tipo CashFlowDbContext pertence ao projeto Infrastructure.

Para utilizá-lo diretamente em WebAPI.Test, adiciona uma referência de projeto para Infrastructure.

```text
WebAPI.Test
    |
    +-- CashFlow.API
    +-- CommonTestUtilities
    +-- CashFlow.Infrastructure
```

Uma referência de projeto permite ao compilador localizar o assembly e os tipos disponíveis.

No entanto, adicionar a referência não resolve todas as restrições de acesso. CashFlowDbContext ainda está declarado como internal.

Em projetos SDK-style, referências transitivas também podem disponibilizar tipos. A referência direta escolhida pelo professor explicita a dependência do projeto de testes em relação à infraestrutura.

## 13. Modificadores internal e public

O professor identifica que CashFlowDbContext está declarado assim:

```csharp
internal class CashFlowDbContext : DbContext
{
    // ...
}
```

Ele altera o modificador para public:

```csharp
public class CashFlowDbContext : DbContext
{
    // ...
}
```

| Modificador | Acessibilidade |
|---|---|
| internal | Dentro do mesmo assembly, salvo mecanismos de exposição específicos |
| public | Permite acesso a partir de outros assemblies que referenciem o tipo |

A referência de projeto e a acessibilidade são condições diferentes.

- A referência permite localizar os tipos do assembly.
- O modificador determina se determinado tipo pode ser utilizado naquele contexto.
- O using permite utilizar os nomes do namespace sem escrever sua qualificação completa.

Um using não torna um tipo internal acessível.

### Projeto versus assembly

O professor utiliza a expressão dentro do mesmo projeto. Na estrutura convencional do curso, cada projeto produz seu próprio assembly, de modo que a explicação é suficiente para o exemplo.

Tecnicamente, internal delimita a acessibilidade pelo assembly, não pela pasta ou pela solução do Visual Studio.

## 14. É obrigatório tornar o DbContext público para escrever testes de integração?

O professor justifica a alteração pensando em cenários futuros, como preparar registros que precisam existir antes de testar uma operação de exclusão.

Por exemplo:

```text
Arrange -> inserir usuário de teste
Act     -> enviar DELETE para a API
Assert  -> verificar o resultado da exclusão
```

A equipe deseja que o próprio projeto de testes controle a preparação dos dados, sem adicionar rotinas específicas de teste à configuração normal de Infrastructure.

Tornar o DbContext public possibilita acessá-lo diretamente a partir de WebAPI.Test.

**Ressalva:** essa é uma decisão arquitetural do curso, não uma exigência universal para realizar testes de integração.

Existem alternativas, entre elas:

- Utilizar InternalsVisibleTo para disponibilizar tipos internos especificamente ao assembly de testes.
- Expor um mecanismo de preparação de dados por uma abstração apropriada.
- Preparar o estado utilizando endpoints ou outras interfaces públicas.
- Manter a configuração de provedores em um ponto de composição que permita personalização sem expor diretamente todos os tipos internos.

Exemplo complementar de exposição a um assembly específico:

```csharp
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("WebAPI.Test")]
```

O nome deve corresponder ao assembly de teste real, e assemblies assinados podem exigir configuração adicional.

Esse exemplo não foi implementado na aula.

A escolha depende da arquitetura, do grau de encapsulamento pretendido e das necessidades de preparação e inspeção dos testes.

## 15. UseInMemoryDatabase: selecionando o provedor em memória

Com o pacote instalado e CashFlowDbContext acessível, o professor acrescenta:

```csharp
services.AddDbContext<CashFlowDbContext>(config =>
{
    config.UseInMemoryDatabase("InMemoryDBForTesting");
});
```

O método UseInMemoryDatabase configura o provedor em memória para aquele conjunto de opções do DbContext.

A string InMemoryDBForTesting identifica o armazenamento utilizado.

Ela não é:

- Uma connection string MySQL.
- Um endereço de servidor.
- Um nome de tabela.
- Um caminho de arquivo.

É um nome lógico do banco em memória.

### O nome permite compartilhar armazenamento

Conforme a documentação do EF Core, contextos podem acessar o mesmo armazenamento quando utilizam o mesmo nome e a mesma raiz de banco em memória.

Usar nomes iguais não significa que todos os processos ou todos os provedores internos compartilharão necessariamente os dados. A identidade do armazenamento depende também de sua raiz, normalmente associada ao provedor interno de serviços.

Essa característica permite que uma requisição HTTP utilize um DbContext para gravar e outra requisição utilize outro DbContext para consultar os mesmos dados durante o teste.

Também significa que um nome fixo pode manter dados entre cenários se o armazenamento for compartilhado.

## 16. IServiceCollection versus IServiceProvider

O professor precisa obter um objeto IServiceProvider para a configuração adicional de EF Core.

A distinção entre as abstrações é importante.

| Abstração | Finalidade |
|---|---|
| IServiceCollection | Armazenar os registros e descritores de serviços |
| IServiceProvider | Resolver instâncias dos serviços configurados |
| IServiceScope | Representar um escopo de resolução e descarte |
| DbContextOptionsBuilder | Configurar as opções utilizadas pelo contexto |

Exemplo conceitual:

```text
IServiceCollection
      |
      +-- registros de serviços
      |
      v
BuildServiceProvider()
      |
      v
IServiceProvider
      |
      +-- resolve dependências
```

O método BuildServiceProvider materializa um contêiner a partir das configurações existentes naquele momento.

Adicionar posteriormente um registro à coleção não atualiza automaticamente um provedor já construído.

Isso é relevante porque o professor constrói o provedor antes de chamar AddDbContext novamente.

## 17. AddEntityFrameworkInMemoryDatabase e BuildServiceProvider

A configuração apresentada na aula começa pela criação do provedor:

```csharp
var provider = services
    .AddEntityFrameworkInMemoryDatabase()
    .BuildServiceProvider();
```

Cada chamada possui uma responsabilidade.

### AddEntityFrameworkInMemoryDatabase()

Registra na coleção os serviços internos necessários ao funcionamento do provedor EF Core InMemory.

Não cria, por si só, uma instância de CashFlowDbContext nem popula usuários e despesas.

### BuildServiceProvider()

Constrói um IServiceProvider a partir da coleção de serviços.

### provider

Armazena a referência ao contêiner criado para que ela possa ser passada às opções do contexto.

**Ressalva:** o código da aula constrói um provedor adicional a partir da coleção de serviços do host. Isso não é a forma convencional necessária para configurar InMemory em todos os cenários.

O EF Core normalmente gerencia seu próprio provedor interno. Construir provedores adicionais durante a configuração pode introduzir instâncias singleton duplicadas e responsabilidades extras de ciclo de vida e descarte.

A documentação do EF Core apresenta casos em que a construção explícita de um provedor é útil para controlar o armazenamento em testes. Isso não torna recomendável construir um segundo contêiner completo da aplicação sem necessidade.

## 18. UseInternalServiceProvider: serviços internos do EF Core

O professor acrescenta uma segunda opção:

```csharp
config.UseInternalServiceProvider(provider);
```

Esse método indica ao EF Core qual IServiceProvider deverá ser utilizado para resolver seus serviços internos.

A configuração completa apresentada é:

```csharp
var provider = services
    .AddEntityFrameworkInMemoryDatabase()
    .BuildServiceProvider();

services.AddDbContext<CashFlowDbContext>(config =>
{
    config.UseInMemoryDatabase("InMemoryDBForTesting");
    config.UseInternalServiceProvider(provider);
});
```

| Método | Responsabilidade |
|---|---|
| AddEntityFrameworkInMemoryDatabase | Registrar serviços do provedor InMemory |
| BuildServiceProvider | Construir o contêiner |
| AddDbContext | Registrar o contexto e suas opções |
| UseInMemoryDatabase | Selecionar o mecanismo de persistência e o nome do armazenamento |
| UseInternalServiceProvider | Informar o provedor que resolve serviços internos do EF Core |

O provider não é o banco de dados. É o contêiner de serviços que o EF Core pode utilizar para obter os componentes necessários ao funcionamento do provedor.

UseInternalServiceProvider também não remove automaticamente a configuração anterior de MySQL.

**Complemento:** na utilização convencional, basta configurar UseInMemoryDatabase nas opções de um contexto corretamente registrado. UseInternalServiceProvider é uma personalização avançada, não uma exigência universal do InMemory.

## 19. CustomWebApplicationFactory consolidada

Reconstrução fiel à sequência narrada:

```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Importar o namespace de CashFlowDbContext.

public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test")
            .ConfigureServices(services =>
            {
                var provider = services
                    .AddEntityFrameworkInMemoryDatabase()
                    .BuildServiceProvider();

                services.AddDbContext<CashFlowDbContext>(
                    config =>
                    {
                        config.UseInMemoryDatabase(
                            "InMemoryDBForTesting");

                        config.UseInternalServiceProvider(
                            provider);
                    });
            });
    }
}
```

O código preserva a configuração do ambiente Test da aula 183 e adiciona a preparação de persistência.

A organização lógica passa a ser:

```text
CashFlow.API/
    appsettings.Test.json
    Program.cs

CashFlow.Infrastructure/
    DataAccess/
        CashFlowDbContext.cs
    DependencyInjectionExtension.cs

WebAPI.Test/
    CustomWebApplicationFactory.cs
    Users/
        Register/
            RegisterUserTest.cs
```

Os arquivos de produção e de teste permanecem separados.

**Atenção:** esse é o estado intermediário apresentado pelo professor. Não deve ser tratado como uma implementação completa ou segura para executar gravações. A aula termina com o anúncio de que haverá um erro na execução.

## 20. Como o EF Core conhece as entidades e suas propriedades?

O professor retorna ao DbContext e explica que o EF Core identifica os conjuntos de entidades a partir de DbSet, das classes de entidade e de suas propriedades.

```csharp
public DbSet<User> Users { get; set; } = null!;
public DbSet<Expense> Expenses { get; set; } = null!;
```

O modelo de entidades contém informações como:

- Tipos das entidades e propriedades.
- Chaves.
- Relacionamentos.
- Convenções e configurações explícitas.
- Mapeamentos definidos em OnModelCreating, quando existentes.

O EF Core utiliza essas informações para executar operações de consulta e persistência por meio do provedor selecionado.

### Precisão: modelo conceitual não é schema SQL

O professor descreve o processo como criar tabelas e colunas em memória.

Essa analogia ajuda a entender a correspondência com o modelo, mas InMemory não cria fisicamente tabelas SQL, índices relacionais ou um esquema MySQL.

O provedor trabalha com o modelo do EF Core e mantém os dados em estruturas de memória.

Por isso, o sucesso de uma operação em InMemory não comprova necessariamente que a operação funcionará de forma idêntica em MySQL.

Não é necessário executar migrations relacionais para que o provedor em memória funcione. Se a inicialização normal da API executar MigrateAsync incondicionalmente, também será necessário revisar sua compatibilidade com o ambiente de teste.

A gravação não implementa essa revisão.

## 21. IntelliSense: quando um método de extensão não aparece

O professor relata que AddEntityFrameworkInMemoryDatabase nem sempre aparece nas sugestões de autocompletar do Visual Studio.

Ele demonstra um contorno prático: escrever o nome do método, copiá-lo e colá-lo após o ponto.

A transcrição não identifica a causa do comportamento observado.

**Complemento para diagnóstico técnico:**

1. Verificar se o pacote Microsoft.EntityFrameworkCore.InMemory foi instalado no projeto correto.
2. Conferir a compatibilidade das versões do EF Core.
3. Verificar o namespace Microsoft.Extensions.DependencyInjection e as demais referências.
4. Restaurar os pacotes NuGet e compilar a solução.
5. Distinguir uma falha de IntelliSense de um erro real de compilação.

A ausência de uma sugestão na IDE não prova que a API esteja indisponível. Por outro lado, copiar e colar um identificador não resolve uma dependência inexistente nem uma incompatibilidade de versões.

## 22. Por que a configuração ainda pode dar erro?

O professor encerra a aula afirmando que o código ainda produzirá um erro se for executado. A causa e a correção ficam para a próxima aula.

**Análise complementar, sem atribuir uma causa confirmada à gravação:**

Na configuração normal existe um AddDbContext que seleciona MySQL. Na factory de teste, foi adicionado outro AddDbContext para o mesmo tipo, selecionando InMemory.

```text
Registro original
    AddDbContext<CashFlowDbContext>
        -> UseMySql

Registro adicional
    AddDbContext<CashFlowDbContext>
        -> UseInMemoryDatabase
        -> UseInternalServiceProvider
```

Adicionar uma nova configuração não significa necessariamente substituir todos os descritores e callbacks de opções registrados anteriormente.

Dependendo da versão do EF Core e da forma de registro, configurações anteriores podem continuar aplicáveis. Cada instância de DbContext deve utilizar apenas um provedor de banco.

Possíveis problemas a investigar:

| Situação | Consequência possível |
|---|---|
| Configurações de MySQL e InMemory permanecem aplicáveis | Conflito de provedores |
| AutoDetect utiliza uma connection string ausente | Falha na configuração ou resolução do contexto |
| Serviços internos incompatíveis no provedor explícito | Falha na inicialização do EF Core |
| Startup executa migrations relacionais com InMemory | Operação incompatível com o provedor |

Não é possível afirmar qual desses problemas ocorrerá no código efetivo sem executar o projeto ou consultar a próxima aula.

A documentação oficial de testes de integração do ASP.NET Core demonstra a remoção de registros anteriores de configuração do contexto antes da substituição do provedor. Os tipos dos descritores a remover dependem da versão e da configuração utilizada.

Essa correção não foi realizada nesta gravação. Portanto, não é acrescentada silenciosamente à reconstrução principal.

## 23. Preparação de dados e isolamento entre cenários

O professor antecipa que, para testar a exclusão de um usuário, o banco precisará possuir um usuário previamente cadastrado.

Isso é um exemplo de preparação de estado, também chamada de seeding ou test data setup, conforme a finalidade.

```text
Arrange
  -> criar o estado inicial necessário
  -> inserir a entidade a ser excluída

Act
  -> enviar a requisição DELETE

Assert
  -> verificar status e efeitos esperados
```

Nessa abordagem, o projeto de testes pode obter acesso ao contexto para preparar os dados, sem criar rotinas de inserção fictícia no código normal de produção.

**Complemento:** quando um teste resolve um DbContext scoped por meio dos serviços da factory, deve fazê-lo dentro de um escopo apropriado e descartá-lo ao final da preparação.

A aula ainda não cria nenhum seed, não implementa um DELETE e não demonstra a recuperação de CashFlowDbContext pelo provedor de serviços.

Também não define a limpeza entre cenários.

Estratégias possíveis para o InMemory incluem utilizar um nome exclusivo por cenário ou limpar e inicializar o armazenamento compartilhado de forma controlada. A estratégia precisa manter o mesmo banco disponível para as requisições HTTP que participam do mesmo teste.

## 24. Limitações de InMemory e alternativas relacionais

A documentação oficial do EF Core recomenda cautela ao utilizar o provedor InMemory como substituto de um banco relacional.

| Característica | EF Core InMemory | SQLite em memória | MySQL dedicado |
|---|---|---|---|
| Banco relacional | Não | Sim | Sim |
| Execução de SQL pelo provedor | Não | Sim | Sim |
| Semântica de consultas MySQL | Não reproduz | Não reproduz integralmente | Maior fidelidade |
| Transações relacionais | Não suportadas como em um banco relacional | Suportadas | Suportadas conforme configuração |
| Restrições relacionais | Não reproduz todas | Suportadas conforme configuração | Suportadas conforme configuração |
| Armazenamento temporário | Sim | Sim, conforme ciclo de vida da conexão | Depende da infraestrutura escolhida |

InMemory pode ser útil para estudar a integração do fluxo HTTP e a interação básica com o DbContext.

Porém, consultas que dependam de tradução SQL, collation, funções específicas do MySQL, transações ou restrições de unicidade precisam de testes adequados ao banco efetivamente utilizado.

Por exemplo, uma consulta LINQ pode funcionar com InMemory e apresentar uma falha de tradução quando executada pelo provedor MySQL.

Por essa razão, a escolha do curso é preservada como estratégia didática. Não deve ser confundida com uma recomendação universal para substituir os testes de persistência relacional.

A documentação Microsoft sugere considerar SQLite em memória ou testes com o sistema de banco real, conforme a finalidade, e desaconselha depender do InMemory como substituto fiel de produção.

## 25. O que foi concluído e o que continua pendente?

| Etapa | Situação |
|---|---|
| Explicação do armazenamento em memória | Concluída |
| Refatoração MySQL com ServerVersion.AutoDetect | Apresentada |
| Instalação do pacote EF Core InMemory | Concluída |
| Referência de WebAPI.Test para Infrastructure | Adicionada |
| Alteração de CashFlowDbContext para public | Realizada |
| ConfigureServices na factory | Adicionado |
| Registro InMemory e provedor interno | Escrito |
| Remoção ou substituição efetiva da configuração MySQL anterior | Não demonstrada |
| Correção do erro anunciado | Pendente |
| Execução do teste utilizando InMemory | Não realizada |
| Confirmação de ausência de gravações no MySQL | Não demonstrada |
| Seeding e limpeza entre testes | Pendentes |

A aula prepara a configuração. Não existe evidência de que o teste HTTP esteja funcionando com o novo provedor.

## 26. Exercícios de revisão

1. Por que hospedar a API em TestServer não isola automaticamente o banco?
2. Qual a diferença entre EF Core InMemory e SQLite em memória?
3. Por que um DbContext descartado não implica necessariamente um banco em memória vazio?
4. Qual a responsabilidade de DbContextOptions?
5. O que ServerVersion.AutoDetect faz e por que pode exigir conexão?
6. Por que o curso instala o pacote InMemory somente no projeto de testes?
7. Qual a finalidade de ConfigureServices no host de testes?
8. Qual a diferença entre IServiceCollection e IServiceProvider?
9. Por que uma referência de projeto não é suficiente para acessar um tipo internal?
10. É obrigatório tornar o DbContext público para realizar testes de integração?
11. O que representa a string InMemoryDBForTesting?
12. Qual a finalidade de AddEntityFrameworkInMemoryDatabase?
13. Por que UseInternalServiceProvider não é uma exigência universal?
14. Adicionar outro AddDbContext garante que a configuração original tenha sido removida?
15. O provedor InMemory cria tabelas SQL reais? Justifique.
16. Por que seria necessário preparar previamente um usuário para testar sua exclusão?
17. Quais problemas podem surgir ao compartilhar o mesmo armazenamento entre testes?
18. Por que a aprovação de um teste em InMemory não comprova a correção de consultas no MySQL?
19. A aula demonstra o teste de integração aprovado com InMemory? Explique.

## 27. Resumo e mapa mental

```text
Testes de integração - persistência
  |
  +-- Problema
  |     +-- teste anterior gravou no MySQL de desenvolvimento
  |
  +-- Infrastructure
  |     +-- CashFlowDbContext
  |     +-- internal -> public
  |     +-- configuração MySQL
  |           +-- ServerVersion.AutoDetect
  |
  +-- WebAPI.Test
  |     +-- referência a Infrastructure
  |     +-- Microsoft.EntityFrameworkCore.InMemory
  |     +-- CustomWebApplicationFactory
  |           +-- UseEnvironment("Test")
  |           +-- ConfigureServices
  |                 +-- AddEntityFrameworkInMemoryDatabase()
  |                 +-- BuildServiceProvider()
  |                 +-- AddDbContext<CashFlowDbContext>
  |                       +-- UseInMemoryDatabase
  |                       +-- UseInternalServiceProvider
  |
  +-- Conceitos
  |     +-- DI e opções do contexto
  |     +-- armazenamento temporário
  |     +-- isolamento entre testes
  |     +-- limitações não relacionais
  |
  +-- Próxima aula
        +-- investigar erro anunciado
        +-- corrigir configuração
        +-- executar teste novamente
```

A principal evolução é a preparação de um provedor de persistência específico para o ambiente de testes, reutilizando o CashFlowDbContext e a factory customizada.

O professor mantém a lógica de negócio e os repositórios da aplicação, mas pretende alterar o armazenamento utilizado por eles.

A configuração ainda é intermediária. A substituição efetiva do MySQL, o isolamento entre testes e a execução bem-sucedida não foram demonstrados nesta aula.

## Referências e continuidade

- [Aula 90 — DbContext, DbSet e MySQL](90_DbContext_DbSet_OnConfiguring_e_conexao_MySQL.md)
- [Aula 95 — Scoped e escopo da requisição](95_Injecao_de_Dependencia_Scoped_AddScoped_e_escopo_da_requisicao.md)
- [Aula 98 — Repositório e internal](98_Implementacao_ExpensesRepository_Entity_Framework_Internal_e_persistencia.md)
- [Aula 101 — Registro de DbContext](101_Injecao_de_Dependencia_DbContext_AddDbContext_e_refatoracao_ExpensesRepository.md)
- [Aula 102 — Connection string e opções do contexto](102_Connection_String_dinamica_appsettings_IConfiguration_DbContextOptions_e_UseMySql.md)
- [Aula 103 — Unit of Work](103_Unit_of_Work_IUnitOfWork_Commit_e_transacoes_Entity_Framework_Core.md)
- [Aula 155 — MigrateAsync e escopos](155_EF_Core_MigrateAsync_Startup_CreateAsyncScope_GetRequiredService_Internal_DbContext.md)
- [Aula 182 — Primeiro teste de integração](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md)
- [Aula 183 — CustomWebApplicationFactory](183_Testes_de_Integracao_CustomWebApplicationFactory_ConfigureWebHost_UseEnvironment_AppSettings_Test_JWT.md)
- [Microsoft Learn — Provedor EF Core InMemory](https://learn.microsoft.com/en-us/ef/core/providers/in-memory/)
- [Microsoft Learn — Testes sem o banco de produção](https://learn.microsoft.com/en-us/ef/core/testing/testing-without-the-database)
- [Microsoft Learn — Escolhendo uma estratégia de testes](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
- [Microsoft Learn — Configuração e ciclo de vida de DbContext](https://learn.microsoft.com/en-us/ef/core/miscellaneous/configuring-dbcontext)
- [Microsoft Learn — Testes de integração do ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests)
- [Pomelo — Opções de configuração e versão do servidor](https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql/wiki/Configuration-Options)
- [Pomelo — Implementação de ServerVersion.AutoDetect](https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql/blob/main/src/EFCore.MySql/Infrastructure/ServerVersion.cs)

As referências externas são complementares; nenhuma delas substitui o conteúdo efetivamente apresentado na transcrição.
