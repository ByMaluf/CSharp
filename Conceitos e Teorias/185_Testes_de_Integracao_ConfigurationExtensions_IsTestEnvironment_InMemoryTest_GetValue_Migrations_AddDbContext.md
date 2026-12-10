# Aula 185 — Correção da configuração de integração: ConfigurationExtensions, InMemoryTest, GetValue e migrations condicionais

> **Objetivo:** impedir a configuração do MySQL e a execução de migrations relacionais quando a aplicação for hospedada para testes com EF Core InMemory, reutilizando um método de extensão de IConfiguration para centralizar essa decisão.
>
> **Pré-requisitos:** [Aula 99 — Métodos de extensão e registro de DI](99_Registro_DI_AddScoped_interface_implementacao_e_metodo_extensao_AddInfrastructure.md), [Aula 102 — Configuração do DbContext](102_Connection_String_dinamica_appsettings_IConfiguration_DbContextOptions_e_UseMySql.md), [Aula 142 — DRY e extension methods](142_Relatorio_PDF_Refatoracao_Clean_Code_DRY_Const_Extension_Methods_PaymentType.md), [Aula 155 — Migrations no startup](155_EF_Core_MigrateAsync_Startup_CreateAsyncScope_GetRequiredService_Internal_DbContext.md), [Aula 165 — ConfigurationBinder e GetValue](165_Configuracao_JWT_ConfigurationBinder_GetValue_AddScoped_Factory_SigningKey_Expiracao.md), [Aula 183 — Ambiente Test](183_Testes_de_Integracao_CustomWebApplicationFactory_ConfigureWebHost_UseEnvironment_AppSettings_Test_JWT.md) e [Aula 184 — EF Core InMemory](184_Testes_de_Integracao_EFCore_InMemory_ConfigureServices_AddDbContext_ServiceProvider_Isolamento.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 382 linhas na representação indexada, com marcador final em 11min36s. O professor identifica dois problemas na preparação anterior, cria ConfigurationExtensions em Infrastructure, acrescenta InMemoryTest ao appsettings.Test.json, condiciona a chamada de MigrateDatabase e a configuração MySQL e verifica o caminho de desenvolvimento por depuração.
>
> **Fidelidade:** as expressões transcritas como East Test Environment, CacheFlow, ADB DB Context e AppService são normalizadas para IsTestEnvironment, CashFlow, AddDbContext e appsettings. A capitalização de InMemoryTest e os nomes dos métodos auxiliares de DI seguem reconstruções coerentes com a narração e os materiais anteriores; não foram copiados de código-fonte visualizado. O professor não executa os testes de integração nesta aula: valida somente o startup normal, incluindo AutoDetect, registro de contexto, chamada de migration e abertura do Swagger. A correção proposta é apresentada como tal, sem afirmar que o cenário InMemory já passou. Nenhum código foi compilado independentemente. Complementos técnicos são identificados separadamente e fundamentados na documentação oficial.

## 1. Retomando a configuração da aula 184

O projeto já possui uma CustomWebApplicationFactory que seleciona o ambiente Test e registra o CashFlowDbContext com o provedor InMemory.

A intenção é permitir que os testes enviem requisições HTTP à API sem gravar dados no MySQL de desenvolvimento.

A configuração anterior, entretanto, ainda convive com duas operações da inicialização normal:

1. A função MigrateDatabase, chamada durante o startup da API.
2. O registro do CashFlowDbContext com UseMySql, realizado por DependencyInjectionExtension.

A aula 184 terminou com o aviso de que a execução ainda apresentaria erro. Nesta aula, o professor esclarece os dois pontos que precisam ser tratados.

| Componente | Configuração normal | Necessidade para InMemory |
|---|---|---|
| Migration no startup | Aplica migrations ao banco relacional | Não executar |
| Registro do DbContext em Infrastructure | Configura MySQL e connection string | Não executar esse registro |
| Registro do DbContext na factory | Específico do projeto de testes | Manter |
| Serviços de senha, token e repositórios | Registrados normalmente | Manter |

A solução não consiste em remover permanentemente as migrations ou o MySQL, mas em controlar quando essas operações devem acontecer.

## 2. Primeiro problema: migrations relacionais em InMemory

Na aula 155, o projeto passou a aplicar migrations automaticamente durante a inicialização da aplicação.

Reconstrução da chamada existente:

```csharp
app.MapControllers();

await MigrateDatabase();

app.Run();
```

O método local MigrateDatabase cria um escopo e delega a execução das migrations à Infrastructure, que utiliza Database.MigrateAsync().

O provedor Microsoft.EntityFrameworkCore.InMemory não é relacional e não oferece o mecanismo de migrations de esquema utilizado pelo MySQL.

Portanto, executar a rotina de migration nesse provedor é incompatível com a estratégia escolhida.

```text
Startup da API
    |
    +-- MySQL
    |     +-- migrations relacionais aplicáveis
    |
    +-- EF Core InMemory
          +-- migrations relacionais não aplicáveis
```

**Precisão:** não é o fato de os dados estarem fisicamente na RAM que impede migrations. SQLite em memória, por exemplo, é um banco relacional. A limitação discutida aqui pertence ao provedor EF Core InMemory.

O professor pretende impedir a chamada da rotina inteira quando a configuração de teste em memória estiver ativa.

## 3. Migration, criação do armazenamento e seeding não são a mesma coisa

**Aprofundamento.**

| Operação | Finalidade |
|---|---|
| Migration | Evoluir o esquema de um banco relacional por alterações versionadas |
| MigrateAsync | Aplicar migrations pendentes |
| EnsureCreatedAsync | Inicializar o armazenamento quando apropriado, sem utilizar o histórico de migrations relacionais |
| Seeding | Preparar registros iniciais necessários a um cenário |
| SaveChangesAsync | Persistir as alterações acompanhadas pelo contexto |

O InMemory utiliza o modelo de entidades do EF Core e não precisa executar as migrations relacionais do projeto para armazenar os objetos.

Isso não significa que todos os cenários de teste começarão com os dados corretos, nem que o armazenamento será limpo automaticamente depois de cada Fact.

A aula não introduz uma chamada a EnsureCreatedAsync, EnsureDeletedAsync nem uma estratégia de seeding. Não devemos acrescentá-las ao código principal como se tivessem sido implementadas pelo professor.

## 4. Segundo problema: a configuração normal do MySQL permanece ativa

Na aula anterior, a factory customizada acrescentou um registro como este:

```csharp
services.AddDbContext<CashFlowDbContext>(config =>
{
    config.UseInMemoryDatabase("InMemoryDBForTesting");
    config.UseInternalServiceProvider(provider);
});
```

Ao mesmo tempo, o projeto Infrastructure ainda possui sua configuração original:

```csharp
services.AddDbContext<CashFlowDbContext>(config =>
{
    config.UseMySql(connectionString, serverVersion);
});
```

As duas configurações participam da composição do host de teste.

O professor identifica que essa coexistência pode gerar conflito e que a configuração MySQL tenta acessar uma connection string que foi removida de appsettings.Test.json na aula 183.

A solução adotada é impedir que a função de registro do MySQL seja chamada quando o modo InMemoryTest estiver ativo.

## 5. Correção técnica: uma aplicação pode possuir vários DbContexts?

Sim.

A afirmação de que não podemos possuir dois DbContexts na aplicação precisa ser compreendida no contexto da demonstração.

O EF Core admite:

- Diferentes tipos de DbContext em uma aplicação.
- Diferentes instâncias do mesmo tipo de contexto.
- Contextos configurados para provedores distintos, desde que cada instância possua uma única configuração de provedor coerente.

O problema da aula é configurar o mesmo contexto, no mesmo cenário de hospedagem, com opções incompatíveis ou concorrentes.

```text
Válido:
  Contexto A -> MySQL
  Contexto B -> SQL Server

Também válido:
  CashFlowDbContext (instância de desenvolvimento) -> MySQL
  CashFlowDbContext (instância de teste) -> InMemory

Problema:
  Uma instância de CashFlowDbContext
      -> opções MySQL + opções InMemory
```

Adicionar um novo AddDbContext não deve ser interpretado automaticamente como uma substituição integral de todas as opções anteriores.

A documentação oficial do EF Core estabelece a necessidade de um único provedor por instância de contexto. A documentação de testes de integração do ASP.NET Core também demonstra estratégias de substituição de registros anteriores.

A aula adota uma solução diferente: evitar que o registro normal seja realizado, em vez de registrá-lo e removê-lo posteriormente.

## 6. A conexão com ServerVersion.AutoDetect

Na aula 184, o professor simplificou a configuração MySQL utilizando:

```csharp
ServerVersion.AutoDetect(connectionString)
```

Essa operação pode abrir uma conexão ao servidor para identificar sua versão.

Portanto, impedir somente a resolução posterior do contexto não é necessariamente suficiente para evitar acesso ao MySQL se a configuração original já tiver executado AutoDetect.

Ao condicionar a chamada da função auxiliar AddDbContext inteira, a estratégia do curso pretende impedir também a leitura da connection string e a detecção da versão nesse caminho.

Essa distinção depende de essas operações realmente estarem dentro da função cuja chamada foi condicionada.

O professor verifica na depuração que AutoDetect continua funcionando no caminho normal de desenvolvimento. Não demonstra uma tentativa de conexão no ambiente Test nesta gravação.

## 7. Uma decisão compartilhada por dois pontos do código

A API precisa determinar se deve:

- Executar MigrateDatabase no startup.
- Registrar o contexto com MySQL em DependencyInjectionExtension.

Seria possível repetir a leitura de configuração nos dois lugares:

```csharp
if (configuration.GetValue<bool>("InMemoryTest") == false)
{
    // Executar operação específica.
}
```

O problema não é a repetição do if em si, mas a repetição da regra que define o significado da chave de configuração.

Se o nome da chave mudar ou a interpretação for alterada, os consumidores precisam continuar utilizando a mesma decisão.

O professor cria um método de extensão para centralizar a leitura e permitir uma sintaxe mais expressiva.

Isso está relacionado ao princípio DRY (Don't Repeat Yourself), estudado anteriormente.

**Complemento:** uma abstração pequena é adequada quando existe uma regra compartilhada de significado claro. DRY não exige eliminar toda repetição textual, sobretudo quando trechos representam responsabilidades diferentes.

## 8. Criando a flag InMemoryTest

Dentro do projeto CashFlow.API, o professor abre appsettings.Test.json e acrescenta uma propriedade booleana na raiz do objeto JSON:

```json
{
  "InMemoryTest": true,
  "Settings": {
    "JWT": {
      "SigningKey": "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW",
      "ExpiresMinutes": 1000
    }
  }
}
```

O JSON acima consolida a configuração narrada nesta aula com as chaves reconstruídas na aula 183. Pode haver outras propriedades no arquivo real.

A chave de assinatura reproduz apenas o valor fictício de teste estudado anteriormente. Não deve ser utilizada em ambientes que aceitem tokens de usuários reais.

Observe que InMemoryTest está na raiz, e não dentro de Settings ou JWT.

Por isso, a leitura utiliza:

```csharp
configuration.GetValue<bool>("InMemoryTest")
```

Uma chave aninhada exigiria o caminho correspondente, por exemplo Settings:InMemoryTest, se fosse organizada dessa forma.

A aula mantém a flag exclusivamente no arquivo específico de Test.

## 9. EnvironmentName e InMemoryTest são conceitos diferentes

Nas aulas 183 e 184, foi utilizado:

```csharp
builder.UseEnvironment("Test");
```

Nesta aula, foi acrescentado:

```json
"InMemoryTest": true
```

Essas instruções atuam em níveis diferentes.

| Elemento | Responsabilidade |
|---|---|
| UseEnvironment("Test") | Selecionar o nome do ambiente de hospedagem |
| appsettings.Test.json | Fornecer valores específicos desse ambiente |
| InMemoryTest | Indicar que o modo de persistência de teste em memória está habilitado |
| IsTestEnvironment() | Interpretar a flag segundo a regra criada no curso |

O nome do método IsTestEnvironment sugere uma verificação do ambiente, mas sua implementação não consulta diretamente IHostEnvironment.EnvironmentName.

Ela lê um valor booleano de IConfiguration.

Assim, um ambiente com nome Test pode retornar false caso a chave esteja ausente ou possua valor false. Inversamente, outro ambiente pode retornar true se uma fonte de configuração fornecer a flag.

A equivalência entre ambiente Test e modo InMemory é uma convenção estabelecida pelo projeto, não uma garantia do ASP.NET Core.

## 10. Criando a classe ConfigurationExtensions

No projeto CashFlow.Infrastructure, o professor cria uma pasta Extensions e, dentro dela, a classe ConfigurationExtensions.

Estrutura lógica:

```text
CashFlow.Infrastructure/
    Extensions/
        ConfigurationExtensions.cs
    DependencyInjectionExtension.cs
    DataAccess/
        CashFlowDbContext.cs
```

A classe é declarada como public static.

```csharp
public static class ConfigurationExtensions
{
}
```

- public permite que o projeto da API utilize o tipo.
- static indica que não precisamos instanciar a classe para chamar seus métodos.

Na sintaxe tradicional de extension methods utilizada pelo professor, o método de extensão precisa ser estático e estar em uma classe estática não genérica, de nível superior.

Versões mais recentes de C# também oferecem outra sintaxe de declaração de membros de extensão, mas ela não é utilizada no curso nesta aula.

## 11. Implementação de IsTestEnvironment

Reconstrução da extensão apresentada:

```csharp
using Microsoft.Extensions.Configuration;

namespace CashFlow.Infrastructure.Extensions;

public static class ConfigurationExtensions
{
    public static bool IsTestEnvironment(
        this IConfiguration configuration)
    {
        return configuration.GetValue<bool>("InMemoryTest");
    }
}
```

O namespace segue a estrutura lógica narrada pelo professor.

Cada elemento da assinatura possui uma finalidade:

| Elemento | Finalidade |
|---|---|
| public | Tornar o método acessível aos consumidores |
| static | Permitir a invocação sem uma instância da classe auxiliar |
| bool | Tipo retornado |
| IsTestEnvironment | Nome da operação |
| this IConfiguration | Identificar o tipo receptor do método de extensão |
| configuration | Referência recebida pela função |

A extensão centraliza o acesso à chave InMemoryTest e devolve seu valor convertido para bool.

## 12. O significado de this em um método de extensão

Na aula 179, this representava a instância atual de um builder e era utilizado em return this.

Aqui, this possui uma função sintática diferente:

```csharp
this IConfiguration configuration
```

O modificador identifica o primeiro parâmetro como receptor do método de extensão.

Isso permite escrever:

```csharp
bool isTest = configuration.IsTestEnvironment();
```

Essa chamada corresponde conceitualmente à invocação estática:

```csharp
bool isTest =
    ConfigurationExtensions.IsTestEnvironment(configuration);
```

O objeto IConfiguration é passado ao método como argumento.

Não houve alteração da interface original. IsTestEnvironment não passa a fazer parte do contrato de IConfiguration, nem precisa ser implementado por todas as classes que implementam essa interface.

Também não ocorre herança ou sobrescrita da interface.

| Uso de this | Significado |
|---|---|
| return this em um método de instância | Retornar a instância atual |
| this IConfiguration no primeiro parâmetro de uma extensão | Declarar o receptor da extensão |

Essa distinção conecta o conteúdo desta aula ao method chaining estudado anteriormente, sem confundir os dois mecanismos.

## 13. Por que estender IConfiguration?

O valor InMemoryTest pertence ao sistema de configuração da aplicação.

Os dois locais que precisam interpretar essa configuração possuem acesso a IConfiguration:

- Program.cs, por meio de builder.Configuration.
- DependencyInjectionExtension, por meio do parâmetro configuration.

Ao estender IConfiguration, a regra fica disponível para ambos.

```csharp
builder.Configuration.IsTestEnvironment();
```

```csharp
configuration.IsTestEnvironment();
```

WebApplicationBuilder.Configuration é um objeto de configuração que implementa IConfiguration, tornando possível utilizar a mesma extensão.

O método não depende diretamente de WebApplicationBuilder, HttpContext, Controller ou DbContext.

Essa escolha evita criar duas funções diferentes para obter a mesma informação de configuração.

## 14. GetValue<bool>: leitura e conversão

A chamada utilizada pelo professor é:

```csharp
configuration.GetValue<bool>("InMemoryTest")
```

GetValue é um método de extensão fornecido por ConfigurationBinder.

Ele recupera o valor da chave especificada e tenta convertê-lo para o tipo solicitado.

O uso de bool como argumento genérico indica que queremos obter um valor booleano, e não a representação textual da configuração.

Compare:

```csharp
string? rawValue = configuration["InMemoryTest"];

bool inMemoryTest =
    configuration.GetValue<bool>("InMemoryTest");
```

A primeira expressão consulta o valor como string. A segunda solicita sua conversão tipada.

Os materiais anteriores já apresentaram ConfigurationBinder para ler os valores de chave e expiração de JWT.

A aula reutiliza o mecanismo para decidir quais serviços e operações de startup devem ser habilitados.

## 15. O que acontece se InMemoryTest não existir?

O professor explica que não é necessário acrescentar InMemoryTest com valor false em todos os outros arquivos de configuração.

Na sobrecarga utilizada:

```csharp
configuration.GetValue<bool>("InMemoryTest")
```

quando a chave não possui valor, o resultado padrão é default(bool), isto é, false.

| Configuração efetiva | Resultado esperado |
|---|---|
| InMemoryTest = true | true |
| InMemoryTest = false | false |
| Chave ausente | false |
| Valor não conversível, por exemplo "abc" | A conversão pode lançar uma exceção |

**Correção de escopo:** a ausência de uma chave não provoca erro nessa chamada, mas isso não significa que qualquer valor inválido seja tratado como false.

É possível explicitar um valor padrão por meio da sobrecarga:

```csharp
configuration.GetValue<bool>(
    "InMemoryTest", defaultValue: false);
```

Nesse caso, a intenção é equivalente à estratégia do professor para uma chave ausente.

Essa versão explícita é um complemento; não é uma mudança realizada na aula.

A regra também se relaciona ao conceito de default estudado na aula 175, embora o mecanismo de ConfigurationBinder seja diferente do provedor de valores padrão do Moq.

## 16. Importação do namespace e reconhecimento da extensão

O professor relata que a extensão não aparece imediatamente no autocompletar de Program.cs.

Ele adiciona explicitamente:

```csharp
using CashFlow.Infrastructure.Extensions;
```

Depois disso, IsTestEnvironment fica disponível para o objeto de configuração.

Esse comportamento decorre da resolução dos métodos de extensão: o compilador precisa encontrar a declaração acessível no escopo.

Se uma extensão não for reconhecida, verificar:

1. Se o projeto possui referência ao assembly que declara a extensão.
2. Se a classe e o método são acessíveis.
3. Se o namespace está importado ou disponível no escopo.
4. Se o tipo receptor corresponde à assinatura.
5. Se o pacote ou referência que fornece as demais extensões está disponível.

Copiar e colar a expressão não substitui essas condições.

## 17. Impedindo a migration no Program.cs

O professor localiza a chamada de MigrateDatabase, depois de app.MapControllers().

Antes:

```csharp
app.MapControllers();

await MigrateDatabase();

app.Run();
```

Depois:

```csharp
app.MapControllers();

if (builder.Configuration.IsTestEnvironment() == false)
{
    await MigrateDatabase();
}

app.Run();
```

A condição pergunta se a flag de teste em memória está desativada.

Se o método retornar false, a migration é executada.

Se retornar true, a chamada é ignorada.

```text
IsTestEnvironment()
        |
        +-- false -> executar MigrateDatabase()
        |
        +-- true  -> não executar MigrateDatabase()
```

O código de migration existente permanece disponível para os ambientes normais.

O trecho acima é uma reconstrução localizada da alteração, não uma substituição integral de Program.cs.

## 18. A condição == false e a negação lógica

A forma utilizada pelo professor é:

```csharp
if (builder.Configuration.IsTestEnvironment() == false)
{
    await MigrateDatabase();
}
```

Como IsTestEnvironment retorna bool, a expressão é equivalente a:

```csharp
if (!builder.Configuration.IsTestEnvironment())
{
    await MigrateDatabase();
}
```

| Valor do método | Comparação == false | Negação ! |
|---|---|---|
| true | false | false |
| false | true | true |

A escolha entre essas duas formas é uma convenção de legibilidade.

O professor utiliza == false. A forma com ! é apresentada apenas como equivalência.

## 19. Impedindo o registro de MySQL em DependencyInjectionExtension

A mesma extensão é utilizada na composição da infraestrutura.

O professor conserva os registros do serviço de senha, do gerador de tokens e dos repositórios.

Somente a função auxiliar que registra o contexto com MySQL passa a depender da condição.

Reconstrução estrutural do método:

```csharp
public static void AddInfrastructure(
    this IServiceCollection services,
    IConfiguration configuration)
{
    AddPasswordEncryptor(services);
    AddToken(services, configuration);
    AddRepositories(services);

    if (configuration.IsTestEnvironment() == false)
    {
        AddDbContext(services, configuration);
    }
}
```

Os nomes AddPasswordEncryptor, AddToken e AddRepositories são representativos. A transcrição não lê integralmente as assinaturas desses métodos nem o retorno de AddInfrastructure; preservar os identificadores e a assinatura efetivamente utilizados na solução.

A alteração central é:

```csharp
if (configuration.IsTestEnvironment() == false)
{
    AddDbContext(services, configuration);
}
```

O professor coloca a condição ao final do método por uma questão de organização.

Essa posição não significa que os registros de DI estejam sendo resolvidos imediatamente em sequência. Em geral, registrar um serviço e instanciar um serviço são operações distintas.

## 20. Qual AddDbContext está sendo chamado?

Existem dois níveis de operação com nomes semelhantes.

O primeiro é a função auxiliar da Infrastructure:

```csharp
AddDbContext(services, configuration);
```

O segundo é o método de extensão do Entity Framework Core:

```csharp
services.AddDbContext<CashFlowDbContext>(options =>
{
    // Configuração do provedor.
});
```

A função auxiliar pode conter a leitura da connection string, AutoDetect e a chamada genérica do EF Core.

A condição introduzida nesta aula impede a execução da função auxiliar completa no modo de teste em memória.

Isso é importante porque a intenção não é apenas evitar um registro duplicado, mas também evitar as operações MySQL que antecedem ou acompanham esse registro.

Já o AddDbContext executado dentro da CustomWebApplicationFactory continua sendo responsável pela configuração InMemory.

## 21. Por que manter os outros serviços registrados?

Os testes de integração devem continuar exercitando os componentes da aplicação.

O repositório, por exemplo, depende do contexto, mas não precisa ser substituído apenas porque o provedor de armazenamento mudou.

```text
RegisterUserUseCase
        |
        +-- serviço de senha
        +-- gerador de JWT
        +-- repositório de leitura
        +-- repositório de escrita
        +-- unidade de trabalho
                 |
                 v
          CashFlowDbContext
                 |
                 +-- MySQL (normal)
                 +-- InMemory (testes)
```

O serviço de senha, o gerador de token e os repositórios continuam sendo registrados.

A mudança ocorre na composição do contexto utilizado pelos repositórios e pela unidade de trabalho.

Esse desenho pressupõe que os componentes não dependam de operações exclusivas do MySQL incompatíveis com InMemory. A aprovação do teste ainda não foi demonstrada.

## 22. Como a factory e a aplicação passam a colaborar?

A factory desenvolvida na aula 184 permanece responsável por selecionar Test e registrar InMemory.

Reconstrução resumida da configuração existente:

```csharp
protected override void ConfigureWebHost(
    IWebHostBuilder builder)
{
    builder.UseEnvironment("Test")
        .ConfigureServices(services =>
        {
            var provider = services
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();

            services.AddDbContext<CashFlowDbContext>(config =>
            {
                config.UseInMemoryDatabase(
                    "InMemoryDBForTesting");
                config.UseInternalServiceProvider(provider);
            });
        });
}
```

Essa implementação é retomada da aula 184, não acrescentada novamente nesta gravação.

A flag InMemoryTest permite que o código normal da aplicação deixe de registrar MySQL e ignore as migrations relacionais.

**Complemento:** UseInternalServiceProvider e a construção explícita de um contêiner adicional são escolhas do código apresentado anteriormente; não são exigências universais do EF Core InMemory.

## 23. Comparando os fluxos após a mudança

| Operação | Desenvolvimento (flag ausente/false) | Teste em memória (flag true) |
|---|---|---|
| Seleção do ambiente | Development, no cenário normal | Test, pela factory |
| Leitura de InMemoryTest | false | true |
| Registro de MySQL | Executado | Ignorado |
| AutoDetect | Executado na configuração normal | Deve ser ignorado junto com a função auxiliar |
| Registro InMemory | Não realizado pela factory na execução normal | Realizado pela factory |
| Registro dos demais serviços | Mantido | Mantido |
| MigrateDatabase | Executado | Ignorado |
| Resultado demonstrado | Startup e Swagger | Ainda não executado |

Fluxo conceitual:

```text
Configuração efetiva
        |
        v
IsTestEnvironment()
        |
        +-- false
        |     +-- registra contexto MySQL
        |     +-- executa migrations
        |
        +-- true
              +-- não registra MySQL
              +-- factory registra InMemory
              +-- não executa migrations
```

Esse diagrama mostra as decisões pretendidas. A ordem temporal detalhada de inicialização depende do host, da versão do ASP.NET Core e da forma como a factory aplica sua configuração.

## 24. Depuração da aplicação no ambiente normal

O professor coloca breakpoints nos dois locais alterados e executa a API normalmente com F5.

A sequência observada é:

1. O breakpoint da configuração de Infrastructure é atingido.
2. IsTestEnvironment retorna false.
3. A configuração MySQL continua sendo executada.
4. A connection string é lida.
5. ServerVersion.AutoDetect identifica a versão do servidor.
6. CashFlowDbContext é registrado.
7. A execução chega ao breakpoint de Program.cs.
8. A condição também permite chamar MigrateDatabase.
9. O startup continua.
10. O Swagger é aberto.

A demonstração confirma que as condições não impediram o funcionamento normal observado no ambiente de desenvolvimento.

Não comprova que havia migrations pendentes, nem que um esquema foi efetivamente modificado; apenas relata a execução da rotina.

Também não comprova o caminho oposto, pois os testes de integração não foram executados nesta aula.

## 25. Debug não é necessariamente Development

Durante a demonstração, o professor utiliza o termo debug como indicação de que está executando localmente em desenvolvimento.

**Precisão técnica:**

| Conceito | Exemplos | Finalidade |
|---|---|---|
| Configuração de build | Debug, Release | Opções de compilação e depuração |
| Ambiente de hospedagem | Development, Production, Test | Configuração e comportamento da aplicação em runtime |
| Flag de aplicação | InMemoryTest | Habilitar ou desabilitar uma estratégia específica |

Uma aplicação compilada em Debug pode executar com ambiente Test ou Production. Uma aplicação compilada em Release também pode executar com Development.

F5 inicia uma sessão de depuração, mas isso, isoladamente, não determina a configuração efetiva de hospedagem.

Nesta aula, a evidência relevante para a condição é o retorno false de IsTestEnvironment e a continuidade do registro MySQL e da migration.

## 26. Complemento: por que a flag não garante isolamento sozinha?

A estratégia do curso depende de que InMemoryTest seja efetivamente true durante a configuração do host de teste.

Como estudado na aula 183, IConfiguration reúne múltiplos provedores.

Uma variável de ambiente ou outra fonte de configuração pode fornecer ou sobrescrever essa chave.

Se a flag estiver ausente, GetValue<bool> retornará false. Isso habilitará o caminho normal, justamente o que o ambiente de testes deve evitar.

Em outro sentido, se InMemoryTest for true fora do host de teste, a aplicação poderá deixar de registrar MySQL sem que exista uma factory para registrar InMemory.

Portanto, o valor padrão false é conveniente para o código do curso, mas não é uma garantia de fail-safe.

**Exemplo complementar de defesa em profundidade**, não implementado na aula:

```csharp
if (builder.Environment.IsEnvironment("Test")
    && !builder.Configuration.IsTestEnvironment())
{
    throw new InvalidOperationException(
        "O ambiente Test exige InMemoryTest habilitado.");
}
```

Esse tipo de validação pode detectar uma divergência de configuração antes das operações de persistência, desde que seja realizado suficientemente cedo e que a aplicação realmente adote a convenção de Test com InMemory.

Não se deve tratar esse exemplo como solução universal: outros testes podem utilizar um banco relacional dedicado e precisar de migrations.

É importante também separar as credenciais dos ambientes e impedir que a suíte possua acesso a bancos e serviços de produção.

## 27. Complemento: alternativas de configuração e critérios de escolha

A implementação do curso centraliza a decisão em IConfiguration.

Outras estratégias podem ser apropriadas:

| Estratégia | Característica |
|---|---|
| Flag InMemoryTest | Escolhe o modo por configuração booleana |
| IHostEnvironment.IsEnvironment("Test") | Consulta diretamente o nome do ambiente |
| Configuração explícita do provedor | Permite distinguir MySQL, SQLite e InMemory |
| Substituição de registros pela factory | Personaliza a DI de testes sem depender da mesma flag na Infrastructure |
| Verificação do provedor efetivo | Permite decidir se uma operação relacional é aplicável |

A documentação oficial de integração demonstra a substituição de registros do contexto no callback ConfigureServices. Os descritores a remover variam de acordo com a versão do EF Core e a configuração do contexto.

A escolha depende das necessidades da aplicação, do momento em que a conexão é aberta, do tipo de teste e da estratégia de migrations.

Se a aplicação precisar testar MySQL ou SQLite em ambiente isolado, simplesmente ignorar todas as migrations quando o nome do ambiente for Test pode deixar de ser adequado.

A aula resolve um cenário específico: teste HTTP com EF Core InMemory.

## 28. O que foi concluído e o que está pendente?

| Etapa | Situação |
|---|---|
| Identificação da incompatibilidade de migrations | Concluída |
| Identificação da configuração MySQL concorrente | Concluída |
| Criação de ConfigurationExtensions | Concluída |
| Implementação de IsTestEnvironment | Concluída |
| Inclusão de InMemoryTest em appsettings.Test.json | Concluída |
| Condição para MigrateDatabase | Implementada |
| Condição para o registro MySQL | Implementada |
| Registro dos demais serviços preservado | Mantido |
| Depuração do startup normal | Realizada pelo professor |
| Abertura do Swagger no ambiente normal | Relatada |
| Teste de integração com InMemory | Pendente |
| Confirmação da ausência de escrita no MySQL | Pendente |
| Assertions adicionais do corpo da resposta | Anunciadas para a próxima aula |

O professor encerra a gravação sem executar o teste de integração.

Assim, é correto afirmar que as duas condições foram implementadas e verificadas no caminho normal. Ainda não há evidência de que toda a correção funcione na hospedagem de teste.

## 29. Exercícios de revisão

1. Por que não devemos executar MigrateAsync com o provedor EF Core InMemory?
2. Um banco SQLite em memória possui a mesma limitação? Justifique.
3. Qual é o problema de configurar o mesmo DbContext com MySQL e InMemory no mesmo conjunto de opções?
4. Uma aplicação pode possuir vários tipos de DbContext?
5. Por que ServerVersion.AutoDetect também precisa ser evitado quando o teste não deve acessar MySQL?
6. Qual a finalidade de ConfigurationExtensions?
7. Por que a extensão recebe this IConfiguration?
8. Qual a diferença entre this em um método de extensão e return this de um builder?
9. Qual a função de GetValue<bool>?
10. O que acontece se InMemoryTest não existir?
11. Um valor inválido para bool também retorna false obrigatoriamente?
12. Qual a diferença entre UseEnvironment("Test") e InMemoryTest?
13. Por que importar CashFlow.Infrastructure.Extensions?
14. Qual a equivalência entre == false e o operador ! para um bool?
15. Por que o professor condiciona a função auxiliar de registro do MySQL, em vez de remover todos os serviços da Infrastructure?
16. Quais registros permanecem necessários para executar os casos de uso?
17. Qual é a diferença entre configuração Debug e ambiente Development?
18. Qual risco existe quando InMemoryTest fica ausente no host de teste?
19. O que a execução demonstrada pelo professor comprova?
20. Por que ainda não podemos afirmar que o teste de integração está passando com InMemory?

## 30. Resumo e mapa mental

```text
Correção da configuração de integração
  |
  +-- Problemas anteriores
  |     +-- migrations relacionais incompatíveis com InMemory
  |     +-- registro MySQL concorrente
  |     +-- connection string ausente no arquivo Test
  |
  +-- appsettings.Test.json
  |     +-- InMemoryTest = true
  |
  +-- ConfigurationExtensions
  |     +-- public static class
  |     +-- this IConfiguration
  |     +-- IsTestEnvironment()
  |     +-- GetValue<bool>("InMemoryTest")
  |     +-- chave ausente -> false
  |
  +-- Program.cs
  |     +-- se flag false -> await MigrateDatabase()
  |     +-- se flag true -> ignora migrations
  |
  +-- DependencyInjectionExtension
  |     +-- se flag false -> registra MySQL
  |     +-- se flag true -> ignora registro MySQL
  |     +-- mantém serviços de senha, tokens e repositórios
  |
  +-- CustomWebApplicationFactory
  |     +-- ambiente Test
  |     +-- registro InMemory (aula 184)
  |
  +-- Resultado observado
  |     +-- startup normal preservado
  |     +-- Swagger aberto
  |
  +-- Próxima aula
        +-- executar teste de integração
        +-- ampliar assertions
        +-- verificar isolamento efetivo
```

A principal evolução desta aula consiste em controlar duas operações da composição normal da aplicação que não são compatíveis com a estratégia de testes InMemory.

A leitura da flag InMemoryTest foi centralizada em uma extensão de IConfiguration, permitindo reutilizar a mesma decisão no startup e no registro de dependências.

O professor confirma que a aplicação continua iniciando normalmente em desenvolvimento. A execução dos testes com a nova configuração e a ampliação das assertions ficam para a próxima aula.

## Referências e continuidade

- [Aula 99 — Registro de DI e método de extensão](99_Registro_DI_AddScoped_interface_implementacao_e_metodo_extensao_AddInfrastructure.md)
- [Aula 102 — Connection string e configuração do DbContext](102_Connection_String_dinamica_appsettings_IConfiguration_DbContextOptions_e_UseMySql.md)
- [Aula 142 — DRY e métodos de extensão](142_Relatorio_PDF_Refatoracao_Clean_Code_DRY_Const_Extension_Methods_PaymentType.md)
- [Aula 155 — Migrations no startup](155_EF_Core_MigrateAsync_Startup_CreateAsyncScope_GetRequiredService_Internal_DbContext.md)
- [Aula 165 — ConfigurationBinder e GetValue](165_Configuracao_JWT_ConfigurationBinder_GetValue_AddScoped_Factory_SigningKey_Expiracao.md)
- [Aula 182 — Primeiro teste HTTP](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md)
- [Aula 183 — Ambiente de testes](183_Testes_de_Integracao_CustomWebApplicationFactory_ConfigureWebHost_UseEnvironment_AppSettings_Test_JWT.md)
- [Aula 184 — EF Core InMemory](184_Testes_de_Integracao_EFCore_InMemory_ConfigureServices_AddDbContext_ServiceProvider_Isolamento.md)
- [Microsoft Learn — Métodos de extensão personalizados](https://learn.microsoft.com/pt-br/dotnet/csharp/programming-guide/classes-and-structs/how-to-implement-and-call-a-custom-extension-method)
- [Microsoft Learn — Configuração no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/configuration/index)
- [Microsoft Learn — ConfigurationBinder.GetValue](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.configuration.configurationbinder.getvalue)
- [Microsoft Learn — Configuração e ciclo de vida de DbContext](https://learn.microsoft.com/pt-br/ef/core/miscellaneous/configuring-dbcontext)
- [Microsoft Learn — Testes de integração no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests)
- [Microsoft Learn — Migrations com vários provedores](https://learn.microsoft.com/pt-br/ef/core/managing-schemas/migrations/providers)

As referências externas fundamentam os complementos técnicos, sem substituir o conteúdo da transcrição.
