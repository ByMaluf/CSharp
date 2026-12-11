# Aula 190 — Testes de integração de login: seeding, StartDatabase, escopos de DI, BCrypt e HTTP 401

> **Objetivo:** implementar os cenários HTTP de login, preparar um usuário no banco de testes, recuperar serviços reais pelo contêiner de dependências, preservar a senha fictícia em texto original para construir a requisição e verificar a autenticação e as mensagens localizadas de credenciais inválidas.
>
> **Pré-requisitos:** [Aula 155 — Escopos e migrations](155_EF_Core_MigrateAsync_Startup_CreateAsyncScope_GetRequiredService_Internal_DbContext.md), [Aula 158 — BCrypt e hashing](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md), [Aula 166 — Login e InvalidLoginException](166_Login_BCrypt_Verify_GetUserByEmail_InvalidLoginException_HTTP401.md), [Aula 179 — UserBuilder e GetUserByEmail](179_Testes_Unitarios_DoLoginUseCase_GetUserByEmail_UserBuilder_Bogus_Return_This_Fluent_Interface.md), [Aula 180 — Testes unitários de login](180_Testes_Unitarios_DoLoginUseCase_PasswordEncryptorBuilder_Verify_Moq_Parametros_Opcionais_Cenarios.md), [Aula 184 — EF Core InMemory](184_Testes_de_Integracao_EFCore_InMemory_ConfigureServices_AddDbContext_ServiceProvider_Isolamento.md) e [Aula 189 — ClassData e culturas](189_Testes_de_Integracao_ClassData_CultureInlineDataTest_IEnumerable_IEnumerator_Yield_Return.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 748 linhas, marcador final em 22min10s, conferida diretamente no arquivo. O professor prepara DoLoginTest, acrescenta StartDatabase à CustomWebApplicationFactory, cria e persiste uma entidade User, resolve IPasswordEncryptor real, preserva a senha antes do hashing, disponibiliza GetEmail/GetName/GetPassword e executa o login de sucesso e o erro de credenciais inválidas. O Test Explorer apresenta cinco casos de login e, ao executar a suíte completa, 48 testes aprovados.
>
> **Fidelidade:** os identificadores fonéticos são normalizados conforme C# e os materiais anteriores. O código é reconstruído; a grafia da constante METHOD, a chave EMAIL_OR_PASSWORD_INVALID, os namespaces e o parsing da resposta seguem as aulas anteriores. O teste negativo é mostrado resumidamente pelo professor: sua parametrização pelas quatro culturas é inferida do total de cinco casos e da estratégia da aula 189, não de uma leitura literal de todos os atributos. A verificação do token é representada por NotBeNullOrWhiteSpace, coerente com a descrição de valor não nulo, vazio ou composto por espaços; a fala posterior resume essa condição. O valor literal da senha fictícia não é transcrito. Não houve compilação independente. Complementos sobre hashing, escopos, isolamento, descarte e determinismo são separados da implementação do curso.

## 1. Retomando a estrutura dos testes de integração

As aulas 181 a 189 prepararam a hospedagem da API e os testes de cadastro.

| Aula | Evolução |
|---|---|
| 181–182 | WebApplicationFactory, HttpClient e primeira requisição |
| 183–185 | Ambiente Test, InMemory e configuração condicional |
| 186 | Contrato JSON do cadastro bem-sucedido |
| 187–188 | HTTP 400, mensagens de erro e localização |
| 189 | Dados reutilizáveis de culturas com ClassData |
| 190 | Login, preparação de estado e autenticação real |

O cadastro consegue começar sem um usuário previamente existente: ele cria um novo registro.

O login, entretanto, precisa consultar um usuário já cadastrado.

Essa diferença exige uma preparação adicional no armazenamento de testes.

## 2. Estrutura de DoLoginTest

O professor organiza a nova classe em WebAPI.Test, seguindo a separação por funcionalidade.

```text
WebAPI.Test/
    CustomWebApplicationFactory.cs
    InlineData/
        CultureInlineDataTest.cs
    Users/
        Register/
            RegisterUserTest.cs
    Login/
        DoLogin/
            DoLoginTest.cs
```

A classe utiliza a infraestrutura já desenvolvida:

```csharp
public class DoLoginTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string METHOD = "api/login";
    private readonly HttpClient _httpClient;

    public DoLoginTest(CustomWebApplicationFactory factory)
    {
        _httpClient = factory.CreateClient();
    }
}
```

O caminho api/login corresponde ao endpoint POST de LoginController.

O uso de IClassFixture permite que o xUnit disponibilize a factory por meio do construtor. A classe de teste não precisa iniciar manualmente a API.

## 3. O contrato HTTP do login

A requisição utiliza RequestLoginJson, que possui e-mail e senha.

```csharp
var request = new RequestLoginJson
{
    Email = "usuario@example.com",
    Password = "SenhaFicticia"
};
```

O exemplo contém dados exclusivamente ilustrativos.

A resposta esperada é diferente da resposta do cadastro quanto ao código HTTP:

| Operação | Sucesso | Erro apresentado no curso |
|---|---|---|
| Cadastro | 201 Created | 400 Bad Request |
| Login | 200 OK | 401 Unauthorized |

O login autentica um usuário existente e devolve nome e token. No contrato adotado, uma autenticação bem-sucedida retorna 200 OK.

```json
{
  "name": "Usuario de teste",
  "token": "TOKEN_FICTICIO"
}
```

O exemplo não representa um JWT válido nem reproduz valores reais da demonstração.

## 4. Por que o login não pode começar com o banco vazio?

O DoLoginUseCase consulta o repositório de usuários:

```csharp
var user = await _userReadOnlyRepository
    .GetUserByEmail(request.Email);

if (user is null)
{
    throw new InvalidLoginException();
}
```

Em seguida, verifica a senha:

```csharp
var passwordMatch = _passwordEncryptor.Verify(
    request.Password, user.Password);

if (passwordMatch == false)
{
    throw new InvalidLoginException();
}
```

Essa é uma reconstrução do comportamento estudado na aula 166.

Para que o teste de sucesso alcance a geração de token, duas precondições precisam ser satisfeitas:

1. O e-mail enviado deve identificar um usuário existente.
2. A senha enviada deve corresponder ao hash armazenado naquele usuário.

Gerar simplesmente uma requisição aleatória não prepara essas precondições.

## 5. Diferença em relação aos testes unitários de login

Nos testes unitários das aulas 179 e 180, o repositório e o serviço de senha eram simulados com Moq.

| Dependência | Teste unitário | Integração desta aula |
|---|---|---|
| Repositório | Mock configurado | Implementação real |
| Persistência | Resultado simulado | EF Core InMemory |
| PasswordEncryptor | Mock com retorno controlado | Implementação real de BCrypt |
| Gerador JWT | Token fictício de mock | Serviço registrado na API |
| Entrada | Execute(request) | POST api/login |
| Saída observada | DTO ou exceção | Resposta HTTP |

A infraestrutura de testes utiliza a implementação real do repositório com o provedor em memória. Não se trata de um MySQL real, nem de uma simulação completa do SQL relacional.

A integração permite observar se as dependências trabalham juntas, sem precisar configurar manualmente um Setup de GetUserByEmail ou Verify para cada cenário.

## 6. Seeding: preparar o estado inicial

Seeding consiste em inserir dados que servirão como estado inicial para a aplicação ou para um conjunto de testes.

O professor decide inserir um usuário antes da execução das requisições de login.

```text
Inicialização da factory
       |
       v
Configuração do DbContext InMemory
       |
       v
Preparação do usuário
       |
       v
Persistência
       |
       v
Teste envia credenciais correspondentes
```

Esse procedimento não é uma migration. Ele prepara registros, não altera o esquema relacional.

Também não equivale ao cadastro pelo endpoint. A entidade é criada diretamente pelo código de testes, evitando depender de uma segunda requisição HTTP para preparar o login.

## 7. Criando StartDatabase

O professor acrescenta à CustomWebApplicationFactory um método privado com retorno void.

A primeira versão pode ser representada assim:

```csharp
private void StartDatabase(CashFlowDbContext dbContext)
{
    var user = UserBuilder.Build();

    dbContext.Users.Add(user);
    dbContext.SaveChanges();
}
```

UserBuilder foi criado anteriormente com Bogus, para fornecer entidades User destinadas aos testes.

A chamada Users.Add registra a entidade no contexto; SaveChanges efetiva a gravação no armazenamento configurado.

Essa primeira versão ainda não está pronta para autenticação: a senha produzida pelo builder será revisada na própria aula.

## 8. Add versus SaveChanges

O EF Core acompanha alterações das entidades por meio do change tracker.

```csharp
dbContext.Users.Add(user);
```

Em geral, Add marca a entidade como Added. A efetivação da operação ocorre ao salvar as alterações.

```csharp
dbContext.SaveChanges();
```

| Operação | Papel |
|---|---|
| Add | Incluir a entidade no rastreamento para inserção |
| AddAsync | Variante assíncrona de Add, útil em situações que exigem operações assíncronas de geração de valores |
| SaveChanges | Efetivar as alterações pendentes |
| SaveChangesAsync | Versão assíncrona da operação de gravação |

O professor utiliza Add e SaveChanges na função síncrona de preparação.

Isso não transforma toda operação com EF Core em uma chamada síncrona obrigatória. A escolha decorre do contexto e da assinatura do callback utilizado.

O caso de uso normal de cadastro continua utilizando a abstração de Unit of Work estudada anteriormente.

## 9. Por que acessar diretamente o DbContext?

A factory pertence ao projeto de testes e é responsável pela preparação do ambiente.

Ao acessar CashFlowDbContext diretamente, ela pode inserir o estado necessário sem modificar os casos de uso de produção.

A estratégia evita depender da aprovação do cadastro para conseguir testar o login.

**Ressalva:** o seeding direto contorna regras que poderiam ser executadas pelo endpoint de cadastro. Por isso, é responsabilidade do código de preparação construir uma entidade consistente, incluindo identificador e hash de senha válidos.

Essa técnica é útil para manter os testes focados, mas não substitui testes do fluxo completo de cadastro seguido de login.

## 10. Obtendo um DbContext pelo contêiner

A factory já registra CashFlowDbContext em ConfigureServices.

```csharp
services.AddDbContext<CashFlowDbContext>(config =>
{
    config.UseInMemoryDatabase("InMemoryDBForTesting");
    config.UseInternalServiceProvider(provider);
});
```

Agora o professor precisa obter uma instância desse serviço.

Ele utiliza a seguinte sequência:

```csharp
var scope = services.BuildServiceProvider().CreateScope();

var dbContext = scope.ServiceProvider
    .GetRequiredService<CashFlowDbContext>();

StartDatabase(dbContext);
```

A ideia é reaproveitar o mecanismo aprendido na aula 155, quando a inicialização da aplicação precisava de um contexto para migrations.

A diferença é que, nesta etapa, o código está dentro do callback de configuração de serviços da factory.

## 11. IServiceCollection, IServiceProvider e IServiceScope

| Abstração | Responsabilidade |
|---|---|
| IServiceCollection | Armazenar descritores de registros de serviços |
| IServiceProvider | Resolver instâncias de serviços |
| IServiceScope | Delimitar um escopo de resolução e descarte |
| CashFlowDbContext | Representar a sessão de trabalho com a persistência |

```text
services (IServiceCollection)
         |
         v
BuildServiceProvider()
         |
         v
IServiceProvider
         |
         v
CreateScope()
         |
         v
IServiceScope
         |
         v
scope.ServiceProvider.GetRequiredService<T>()
```

Registrar um tipo não equivale a criar imediatamente todas as suas instâncias.

O contexto é resolvido pelo provedor, que aplica o ciclo de vida e as dependências configuradas.

## 12. CreateScope e o lifetime scoped

AddDbContext registra o contexto como scoped por padrão.

Dentro de um escopo, as resoluções desse serviço normalmente compartilham a instância correspondente ao mesmo registro.

Um novo escopo pode receber outro DbContext.

O professor compara o escopo manual ao escopo criado durante uma requisição HTTP.

A analogia é útil, mas há uma distinção: CreateScope não envia uma requisição, não executa middleware e não cria automaticamente HttpContext.

Ele cria um limite de resolução de dependências.

O contexto preparado no escopo de seeding e o contexto utilizado posteriormente pela requisição não precisam ser a mesma instância. Eles precisam apontar para o mesmo armazenamento de testes.

## 13. GetRequiredService versus GetService

```csharp
var dbContext = scope.ServiceProvider
    .GetRequiredService<CashFlowDbContext>();
```

GetRequiredService solicita um serviço obrigatório. Se não houver registro resolvível, a operação falha com uma exceção em vez de retornar simplesmente null.

GetService pode retornar null quando o serviço não está registrado.

A preparação do login não pode prosseguir sem contexto. Portanto, GetRequiredService é adequado à intenção do código.

O mesmo mecanismo será utilizado para obter IPasswordEncryptor.

## 14. Como o seeding e a requisição compartilham o banco?

A aula 184 introduziu a seguinte configuração:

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

O código utiliza um provedor interno explícito do EF Core.

**Aprofundamento:** o InMemory identifica seu armazenamento por nome e raiz de banco. Contextos diferentes podem compartilhar os dados quando utilizam a mesma raiz e nome.

Assim, a intenção do código é que o contexto resolvido para preparar os dados e o contexto resolvido durante o POST encontrem a mesma entidade.

```text
Contexto do seeding --------+
                            +--> armazenamento InMemory
Contexto da requisição -----+
```

Usar a mesma string de nome isoladamente não garante compartilhamento entre todos os provedores internos possíveis.

O sucesso relatado pelo professor confirma que, naquela execução, a requisição encontrou o usuário inserido.

## 15. Ressalva: construir provedores adicionais

O curso utiliza BuildServiceProvider dentro de ConfigureServices.

Na configuração reconstruída existem dois papéis:

- Um provedor explicitamente associado aos serviços internos do EF Core.
- Um provedor temporário construído para resolver o contexto e o serviço de senha.

Esses provedores não são automaticamente o mesmo objeto que o provedor final do host.

A documentação de DI do .NET recomenda evitar construir contêineres adicionais durante o registro de serviços, porque isso pode duplicar singletons e introduzir problemas de resolução e descarte.

O padrão do curso funciona na execução relatada, mas não constitui uma recomendação universal.

Uma alternativa é configurar os serviços primeiro, inicializar o host e resolver os serviços a partir de factory.Services em um escopo apropriado. A escolha concreta precisa considerar o momento em que os dados devem estar disponíveis e o ciclo de vida da fixture.

Não houve essa refatoração na gravação.

## 16. O problema dos dados gerados pelo UserBuilder

Depois de criar a entidade, surge outra questão: como saber o e-mail usado no registro?

O Bogus gera os dados da entidade durante a preparação do banco.

Se o teste gerar outra entidade ou outra requisição independentemente, não há garantia de que seu e-mail corresponda ao usuário já armazenado.

```text
UserBuilder.Build()
    -> usuário A persistido

RequestLoginJsonBuilder.Build()
    -> credenciais independentes
```

Para o caminho feliz, a requisição deve utilizar os mesmos dados que foram empregados no seeding.

A solução do professor é preservar uma referência ao usuário criado dentro da própria factory e expor operações para consultar os valores necessários.

## 17. Campo privado _user e encapsulamento

O professor altera a variável local user para um campo privado:

```csharp
private User _user = null!;
```

A inicialização com null! é uma reconstrução ilustrativa para projetos com nullable reference types. A transcrição não informa como o aviso de inicialização do campo foi tratado.

StartDatabase passa a atribuir o usuário ao campo:

```csharp
_user = UserBuilder.Build();
```

A classe poderá acessar essa entidade em outros métodos depois da preparação.

A narração chama esse membro de propriedade privada. Tecnicamente, quando declarado sem get/set ou outros accessors, trata-se de um campo.

A distinção importa porque campos e propriedades possuem mecanismos diferentes de acesso e implementação.

## 18. GetEmail e GetName

A factory disponibiliza dois métodos públicos:

```csharp
public string GetEmail() => _user.Email;

public string GetName() => _user.Name;
```

São membros com corpo de expressão.

GetEmail fornece o e-mail utilizado na requisição.

GetName fornece o nome esperado na resposta de sucesso.

O teste não precisa acessar ou modificar a entidade diretamente.

Isso representa uma forma simples de encapsulamento: a factory mantém o objeto de preparação privado e disponibiliza somente as informações necessárias ao consumidor.

A inicialização deve ocorrer antes da chamada dos getters. Caso contrário, o campo poderá ainda estar nulo.

## 19. Recuperando os dados no construtor de DoLoginTest

O construtor passa a armazenar os valores em campos privados readonly.

```csharp
private readonly HttpClient _httpClient;
private readonly string _email;
private readonly string _name;

public DoLoginTest(CustomWebApplicationFactory factory)
{
    _httpClient = factory.CreateClient();
    _email = factory.GetEmail();
    _name = factory.GetName();
}
```

A ordem é importante: na execução mostrada pelo professor, CreateClient aciona a inicialização da infraestrutura e o seeding, antes de os getters serem utilizados.

readonly permite atribuir o campo durante sua inicialização ou no construtor, respeitando as regras da linguagem.

Ele não significa que o conteúdo de um objeto referenciado seja necessariamente imutável.

A senha será acrescentada posteriormente ao construtor.

## 20. O problema mais importante: o mock de senha

O UserBuilder desenvolvido nas aulas 179 e 180 utiliza PasswordEncryptorBuilder, que devolve um valor fictício fixo para Encrypt.

Esse valor não é necessariamente um hash BCrypt válido.

Nos testes unitários, isso não causava problema porque Verify também era configurado por mock.

Na integração, DoLoginUseCase recebe a implementação real de IPasswordEncryptor.

```text
Teste unitário
    senha fictícia -> mock Encrypt -> valor fictício
    mock Verify -> true ou false configurado

Teste de integração
    senha original -> BCrypt real -> hash válido
    BCrypt.Verify -> resultado efetivo
```

A entidade de teste precisa possuir uma senha armazenada no formato esperado pela implementação real.

Um valor arbitrário no lugar de um hash pode produzir uma falha de verificação ou uma exceção da biblioteca, conforme o formato e a implementação utilizada.

## 21. Hashing não é criptografia reversível

O professor utiliza a expressão senha criptografada. No contexto de BCrypt, o termo técnico apropriado é hash de senha.

| Conceito | Característica |
|---|---|
| Criptografia reversível | Permite recuperar o texto original com a chave adequada |
| Hashing de senha | Produz uma representação utilizada para verificar a senha sem recuperar o texto original |
| BCrypt | Função de hashing de senhas que incorpora salt e fator de custo |

A abstração do projeto mantém o nome IPasswordEncryptor, com métodos Encrypt e Verify, mas o comportamento concreto estudado é hashing.

O hash BCrypt não deve ser enviado como se fosse a senha original no contrato de login do curso.

A verificação recebe o texto original informado pelo cliente e o hash armazenado.

## 22. Resolvendo o serviço real de senha

Dentro do escopo de seeding, o professor resolve a dependência:

```csharp
var passwordEncryptor = scope.ServiceProvider
    .GetRequiredService<IPasswordEncryptor>();

StartDatabase(dbContext, passwordEncryptor);
```

A função privada passa a receber dois argumentos:

```csharp
private void StartDatabase(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor)
{
    // Preparação do usuário e hash.
}
```

O serviço de senha permanece registrado pela Infrastructure, inclusive no ambiente Test, conforme a aula 185.

O professor confirma no debugger que a instância resolvida corresponde à implementação BCrypt.

Essa abordagem reutiliza a mesma abstração que o caso de uso utiliza, sem criar um mock específico dentro da factory.

## 23. Preservando a senha original antes do hashing

O primeiro raciocínio do professor é substituir a senha fictícia existente pelo hash:

```csharp
_user.Password = passwordEncryptor.Encrypt(_user.Password);
```

Mas depois dessa atribuição, _user.Password contém o hash. A senha original precisa ser preservada para construir o request.

Por isso, ele cria outro campo privado:

```csharp
private string _password = null!;
```

E organiza as operações nesta ordem:

```csharp
_user = UserBuilder.Build();

_password = _user.Password;

_user.Password = passwordEncryptor.Encrypt(_password);
```

O último argumento poderia ser _user.Password antes da sobrescrita, como narrado. Utilizar _password representa a mesma origem já preservada.

O valor fixo produzido pelo mock passa a ser tratado como uma credencial fictícia de entrada, não como um hash válido.

Não se trata de recuperar a senha de um hash nem de descriptografar BCrypt.

## 24. Duas representações da mesma credencial

```text
Senha fictícia original
         |
         +--> _password (factory, para o teste)
         |
         +--> Encrypt / BCrypt
                  |
                  v
            _user.Password (hash)
                  |
                  v
             banco InMemory

POST api/login
  Password = _password
         |
         v
Verify(senha original, hash persistido)
         |
         v
       true
```

| Local | Valor esperado |
|---|---|
| Campo _password da factory | Credencial original fictícia |
| Propriedade _user.Password | Hash BCrypt |
| Banco InMemory | Hash BCrypt |
| RequestLoginJson.Password | Credencial original fictícia |
| GetPassword() | Credencial original fictícia |

A senha original precisa ser retida somente para a preparação da requisição de teste.

**Atenção:** guardar uma senha original dessa forma é aceitável apenas para credenciais artificiais de testes controlados. Não se deve aplicar esse padrão ao armazenamento ou à recuperação de senhas de usuários reais, nem registrar senhas em logs ou repositórios.

## 25. Implementação final de StartDatabase e getters

Reconstrução do trecho principal:

```csharp
private User _user = null!;
private string _password = null!;

private void StartDatabase(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor)
{
    _user = UserBuilder.Build();

    _password = _user.Password;

    _user.Password = passwordEncryptor.Encrypt(_password);

    dbContext.Users.Add(_user);
    dbContext.SaveChanges();
}

public string GetEmail() => _user.Email;

public string GetName() => _user.Name;

public string GetPassword() => _password;
```

O método GetPassword não devolve _user.Password. Se devolvesse, o teste enviaria o hash em vez da credencial original.

As inicializações null! dos campos representam uma escolha de reconstrução, não uma garantia de inicialização em runtime.

Como alternativa, uma implementação mais defensiva poderia validar explicitamente a preparação antes de disponibilizar os dados.

## 26. CustomWebApplicationFactory consolidada

O código a seguir reúne a configuração existente da aula 184 com a preparação desta aula. Os namespaces de domínio, infraestrutura e builders devem corresponder aos do projeto.

```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private User _user = null!;
    private string _password = null!;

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

                var scope = services
                    .BuildServiceProvider()
                    .CreateScope();

                var dbContext = scope.ServiceProvider
                    .GetRequiredService<CashFlowDbContext>();

                var passwordEncryptor = scope.ServiceProvider
                    .GetRequiredService<IPasswordEncryptor>();

                StartDatabase(dbContext, passwordEncryptor);
            });
    }

    private void StartDatabase(
        CashFlowDbContext dbContext,
        IPasswordEncryptor passwordEncryptor)
    {
        _user = UserBuilder.Build();

        _password = _user.Password;
        _user.Password = passwordEncryptor.Encrypt(_password);

        dbContext.Users.Add(_user);
        dbContext.SaveChanges();
    }

    public string GetEmail() => _user.Email;
    public string GetName() => _user.Name;
    public string GetPassword() => _password;
}
```

O exemplo reproduz a estratégia narrada, não uma recomendação de DI pronta para produção. A transcrição não confirma descarte explícito dos provedores e do escopo. Os cuidados correspondentes estão nas seções de aprofundamento.

As condições InMemoryTest e as configurações JWT das aulas 183 a 185 permanecem necessárias.

## 27. Construtor final do teste de login

```csharp
private const string METHOD = "api/login";

private readonly HttpClient _httpClient;
private readonly string _email;
private readonly string _name;
private readonly string _password;

public DoLoginTest(CustomWebApplicationFactory factory)
{
    _httpClient = factory.CreateClient();

    _email = factory.GetEmail();
    _name = factory.GetName();
    _password = factory.GetPassword();
}
```

O teste passa a possuir os dados exatos do usuário preparado.

A obtenção dos valores acontece depois de CreateClient, que no cenário demonstrado desencadeia a inicialização do host.

O mesmo usuário pode ser utilizado por outros casos da classe enquanto a fixture e o armazenamento correspondente estiverem disponíveis.

## 28. Implementação do teste Success

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var request = new RequestLoginJson
    {
        Email = _email,
        Password = _password
    };

    // Act
    var result = await _httpClient
        .PostAsJsonAsync(METHOD, request);

    // Assert
    result.StatusCode.Should().Be(HttpStatusCode.OK);

    var body = await result.Content.ReadAsStringAsync();
    var response = JsonDocument.Parse(body);

    response.RootElement
        .GetProperty("name")
        .GetString()
        .Should()
        .Be(_name);

    response.RootElement
        .GetProperty("token")
        .GetString()
        .Should()
        .NotBeNullOrWhiteSpace();
}
```

A leitura com ReadAsStringAsync e JsonDocument.Parse preserva o padrão reconstruído anteriormente; o professor não lê literalmente essas linhas nesta gravação.

A condição de token não nulo, vazio ou composto apenas por espaços corresponde a NotBeNullOrWhiteSpace. A última narração resume a verificação a não nulo ou vazio, sem confirmar o identificador exato.

## 29. O que o teste de sucesso verifica?

| Assertion | Finalidade |
|---|---|
| StatusCode == OK | Confirmar o contrato HTTP de sucesso |
| GetProperty("name") | Exigir a propriedade do nome |
| Be(_name) | Confirmar correspondência com o usuário preparado |
| GetProperty("token") | Exigir a propriedade do token |
| NotBeNullOrWhiteSpace | Exigir uma string preenchida |

A depuração também mostra que o usuário foi recuperado e que a verificação real de senha obteve sucesso.

Isso não comprova automaticamente que todos os claims do JWT estejam corretos ou que sua assinatura seja aceita em um endpoint autorizado.

Essas verificações exigiriam assertions ou cenários adicionais.

## 30. Teste negativo: credenciais inválidas

O professor apresenta uma função de erro que reutiliza RequestLoginJsonBuilder.

```csharp
var request = RequestLoginJsonBuilder.Build();

var result = await _httpClient
    .PostAsJsonAsync(METHOD, request);

result.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
```

A expectativa é que os dados gerados independentemente não correspondam às credenciais do usuário preparado.

O contrato de erro do login utiliza uma mensagem genérica para e-mail e/ou senha inválidos.

A implementação anterior de DoLoginUseCase lança InvalidLoginException tanto quando não encontra o usuário quanto quando a senha não corresponde.

A camada HTTP converte a falha para 401 Unauthorized.

## 31. HTTP 401 versus HTTP 403

| Código | Significado geral |
|---|---|
| 400 Bad Request | Problema na requisição, conforme o contrato adotado |
| 401 Unauthorized | Credenciais de autenticação ausentes ou inválidas para o recurso |
| 403 Forbidden | O servidor compreendeu a solicitação, mas recusa autorizá-la |

Apesar do nome Unauthorized, HTTP 401 está associado à autenticação.

Neste projeto, o endpoint de login utiliza 401 para credenciais inválidas.

A mensagem genérica evita distinguir explicitamente, no corpo da resposta, se o usuário existe ou se apenas a senha está errada.

**Ressalva:** uma mensagem genérica não elimina todos os canais de enumeração de contas. Diferenças de tempo, headers e outros comportamentos também podem fornecer sinais. A aula não implementa uma auditoria de segurança.

A semântica HTTP geral de 401 inclui requisitos de desafio de autenticação em determinados contextos conforme RFC 9110; a gravação não verifica headers WWW-Authenticate nem estabelece conformidade completa com esse contrato.

## 32. Reconstrução do cenário de erro localizado

A aula anterior centralizou a lista de culturas com CultureInlineDataTest.

O professor apresenta cinco casos de login no Test Explorer: um caminho feliz e casos de credenciais inválidas. A interpretação coerente com as aulas anteriores é um Fact de sucesso e uma Theory com quatro culturas.

A assinatura, os atributos e a chave exata não são lidos integralmente. O trecho abaixo é uma reconstrução consistente, não uma transcrição literal:

```csharp
[Theory]
[ClassData(typeof(CultureInlineDataTest))]
public async Task Error_Login_Invalid(string cultureInfo)
{
    // Arrange
    var request = RequestLoginJsonBuilder.Build();

    _httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
        new StringWithQualityHeaderValue(cultureInfo));

    // Act
    var result = await _httpClient
        .PostAsJsonAsync(METHOD, request);

    // Assert
    result.StatusCode.Should()
        .Be(HttpStatusCode.Unauthorized);

    var body = await result.Content.ReadAsStringAsync();
    var response = JsonDocument.Parse(body);

    var errors = response.RootElement
        .GetProperty("errorMessages")
        .EnumerateArray();

    var expectedMessage = ResourceErrorMessages
        .ResourceManager
        .GetString(
            "EMAIL_OR_PASSWORD_INVALID",
            new CultureInfo(cultureInfo));

    errors.Should()
        .HaveCount(1)
        .And
        .Contain(error => error.GetString() == expectedMessage);
}
```

O nome da chave segue a reconstrução da aula 166. Deve ser conferido no arquivo .resx real.

A mensagem esperada representa e-mail e/ou senha inválidos. Os textos literais de cada idioma não são inventados.

Continuam válidas as ressalvas das aulas 188 e 189 sobre fallback, reutilização da fonte de recursos e independência dos casos.

## 33. Por que dados aleatórios não garantem credenciais inválidas?

O professor pressupõe que RequestLoginJsonBuilder não produzirá o e-mail e a senha preparados no banco.

Essa é uma expectativa plausível para a execução observada, mas não uma garantia lógica.

A geração aleatória pode produzir valores coincidentes. Além disso, outros dados podem existir no armazenamento compartilhado.

**Complemento:** cenários negativos robustos devem controlar explicitamente a condição inválida.

Exemplo de senha incorreta para um usuário conhecido:

```csharp
var request = new RequestLoginJson
{
    Email = _email,
    Password = _password + "-INCORRETA"
};
```

Esse exemplo precisa respeitar as particularidades do algoritmo de hashing, inclusive limites de entrada quando aplicáveis. Para a credencial fictícia curta do curso, o intuito é fornecer um valor distinto. Uma opção ainda mais explícita é preparar duas senhas de teste curtas e conhecidas.

Para testar usuário inexistente, é necessário utilizar um e-mail cuja ausência no banco de teste tenha sido garantida pela preparação do estado.

Esses casos não foram implementados separadamente na gravação.

## 34. Cobertura dos dois caminhos de falha do login

As aulas 179 e 180 já testaram separadamente:

- Usuário não encontrado.
- Senha não correspondente.
- Autenticação bem-sucedida.

A nova integração envia credenciais independentes e observa HTTP 401.

Ela pode percorrer a falha de usuário inexistente sem alcançar Verify.

Por isso, a existência de quatro culturas no teste de credenciais inválidas não equivale a quatro caminhos diferentes de autenticação.

| Cenário | Unitário anterior | Integração da aula 190 |
|---|---|---|
| Sucesso | Coberto | Coberto |
| Usuário inexistente | Coberto | Possível caminho do erro aleatório |
| Senha incorreta com usuário existente | Coberto | Não isolado explicitamente |
| Localização da mensagem de erro | Não é a principal finalidade | Reconstrução da teoria localizada |

O teste negativo mostrado não confirma qual ramo interno foi percorrido em cada execução.

Para proteger a integração real do BCrypt no caminho negativo, seria útil acrescentar um cenário com e-mail conhecido e senha incorreta.

Essa é uma sugestão de melhoria, não uma exigência universal nem parte do código demonstrado.

## 35. Ciclo de vida da fixture e frequência do seeding

O professor afirma que o banco iniciará com um usuário em cada teste de integração.

A formulação precisa considerar o ciclo de vida da factory.

Com IClassFixture, o xUnit pode compartilhar uma instância de factory entre todos os casos de uma mesma classe.

A classe de teste normalmente é instanciada novamente para cada caso, mas a factory e o host podem ser reutilizados.

```text
Fixture de DoLoginTest
   |
   +-- inicialização do host -> StartDatabase
   |
   +-- Success
   +-- Erro en
   +-- Erro fr
   +-- Erro pt-BR
   +-- Erro pt-PT
```

O seeding acontece quando o host correspondente executa o callback de configuração. Não há garantia de nova inserção ou reinicialização antes de cada Fact ou linha da Theory.

Como a factory é reutilizada por diferentes classes, a configuração de seeding também pode afetar os testes de cadastro.

O professor executa a suíte completa e relata que todos continuam aprovados, mas não demonstra que cada caso começa com estado completamente independente.

## 36. Estado compartilhado, chaves e dados iniciais

O UserBuilder estudado anteriormente utiliza um identificador fictício fixo em sua reconstrução.

Se a preparação for repetida no mesmo armazenamento sem limpeza, pode haver conflitos de chave ou outras interferências.

Outras consequências possíveis:

- Um teste altera ou exclui o usuário que outro teste espera encontrar.
- Um e-mail já persistido provoca um erro de duplicidade em outro cenário.
- Diferentes classes utilizam o mesmo nome de banco e uma raiz compartilhada.
- A ordem dos testes influencia o resultado.

Estratégias complementares incluem banco exclusivo por cenário, reset controlado do armazenamento, seeding idempotente ou dados preparados especificamente para cada teste.

A aula não define uma estratégia de reset ou isolamento por método.

O resultado aprovado deve ser compreendido como evidência da execução apresentada, não como prova de ausência de interferências futuras.

## 37. Descarte do escopo e do provedor

O contexto é um serviço scoped e deve ser utilizado dentro de seu ciclo de vida.

Quando um provedor temporário é criado explicitamente, seu descarte também precisa ser considerado.

Exemplo complementar, não implementado na gravação:

```csharp
using var temporaryProvider = services.BuildServiceProvider();
using var scope = temporaryProvider.CreateScope();

var dbContext = scope.ServiceProvider
    .GetRequiredService<CashFlowDbContext>();

var passwordEncryptor = scope.ServiceProvider
    .GetRequiredService<IPasswordEncryptor>();

StartDatabase(dbContext, passwordEncryptor);
```

Esse exemplo melhora o gerenciamento de recursos do provedor temporário, mas não elimina as ressalvas arquiteturais de construir um contêiner adicional.

O provedor interno explicitamente fornecido ao EF Core possui outra responsabilidade e deve permanecer disponível enquanto os contextos que dependem dele estiverem em uso.

Não se deve descartá-lo prematuramente apenas para aplicar using indiscriminadamente.

Em testes HTTP, também é adequado avaliar o descarte de HttpResponseMessage e JsonDocument, conforme as aulas anteriores.

## 38. Alternativa: preparar dados pelo provedor final do host

**Complemento arquitetural.**

Uma abordagem possível é utilizar a propriedade Services da factory depois que o host estiver disponível.

```csharp
using var scope = factory.Services.CreateScope();

var dbContext = scope.ServiceProvider
    .GetRequiredService<CashFlowDbContext>();
```

O código que prepara dados pode então utilizar os serviços efetivamente registrados no host.

Isso reduz a necessidade de criar um segundo contêiner completo da aplicação durante ConfigureServices.

No entanto, seria preciso reorganizar a inicialização para garantir:

- Seeding antes da requisição de login.
- Disponibilidade da credencial fictícia ao teste.
- Estado inicial previsível.
- Descarte apropriado.
- Ausência de conexões externas indevidas.

Essa alternativa não foi realizada pelo professor e não deve ser incorporada automaticamente ao código da aula.

## 39. Depuração do cenário de sucesso

A sequência relatada pelo professor é:

1. O xUnit inicia o teste e executa o construtor de DoLoginTest.
2. CreateClient inicia a configuração da factory.
3. O contexto InMemory é registrado.
4. Um escopo é criado.
5. CashFlowDbContext e IPasswordEncryptor são resolvidos.
6. StartDatabase gera um usuário fictício.
7. A senha original é preservada.
8. BCrypt gera o hash.
9. Users.Add e SaveChanges inserem a entidade.
10. O construtor recupera e-mail, nome e senha original.
11. Success envia o POST.
12. LoginController repassa o request ao caso de uso.
13. GetUserByEmail encontra a entidade.
14. Verify confirma a correspondência da senha.
15. A API responde HTTP 200 OK.
16. As assertions de nome e token passam.

O professor utiliza breakpoints, F10, F11 e F5 para acompanhar o fluxo.

A gravação não reproduz valores completos da senha ou do token; eles não são necessários para documentar o funcionamento.

## 40. Resultado dos testes e regressão

Ao final, o professor relata:

| Conjunto | Resultado observado |
|---|---|
| Login de sucesso | Aprovado |
| Erro de login | Aprovado |
| Casos exibidos para DoLoginTest | 5 |
| Suíte completa | 48 de 48 aprovados |

O professor menciona um atraso visual na atualização do Test Explorer, mas confirma a aprovação ao visualizar o resultado da execução.

O total de cinco casos é compatível com um Fact de sucesso e quatro linhas de uma Theory localizada.

O total de 48 corresponde à suíte completa relatada, não apenas aos testes de integração do login.

**Importante:** 48 testes aprovados não significam 100% de cobertura de código. A gravação não apresenta relatório de cobertura, teste de concorrência, verificação de assinatura JWT ou execução independente em CI/CD.

## 41. Exercícios de revisão

1. Por que um teste de login precisa de estado inicial no banco?
2. Qual a diferença entre o contrato HTTP de sucesso do cadastro e do login?
3. O que é seeding?
4. Por que Add não substitui SaveChanges?
5. Qual a diferença entre IServiceCollection, IServiceProvider e IServiceScope?
6. Por que resolver o DbContext dentro de um escopo?
7. GetRequiredService retorna null se o serviço obrigatório não estiver registrado?
8. Por que o contexto do seeding e o contexto do POST podem ser instâncias diferentes?
9. Como o InMemory pode compartilhar dados entre contextos?
10. Qual a limitação de BuildServiceProvider dentro de ConfigureServices?
11. Por que armazenar o usuário criado em um campo privado?
12. Por que GetEmail e GetName são necessários?
13. Por que o valor retornado pelo mock de Encrypt não serve necessariamente ao BCrypt real?
14. Qual a diferença entre hashing e criptografia reversível?
15. Por que preservar a senha original antes da sobrescrita?
16. O que GetPassword deve retornar?
17. Que dados são enviados no request de login?
18. O que o token não vazio comprova e o que não comprova?
19. Qual a diferença entre HTTP 401 e 403?
20. Dados aleatórios garantem que uma credencial seja inválida?
21. Por que o cenário negativo apresentado não comprova separadamente a falha de senha?
22. A factory necessariamente executa o seeding antes de cada método de teste?
23. Quantos casos de login e quantos testes totais foram relatados?
24. Todos os testes aprovados significam cobertura integral?

## 42. Mapa mental e conclusão

```text
Testes de integração de login
  |
  +-- DoLoginTest
  |     +-- IClassFixture<CustomWebApplicationFactory>
  |     +-- POST api/login
  |
  +-- Preparação do banco
  |     +-- ConfigureServices
  |     +-- BuildServiceProvider / CreateScope
  |     +-- GetRequiredService<CashFlowDbContext>
  |     +-- GetRequiredService<IPasswordEncryptor>
  |     +-- StartDatabase
  |           +-- UserBuilder.Build()
  |           +-- preserva senha original
  |           +-- BCrypt gera hash
  |           +-- Users.Add
  |           +-- SaveChanges
  |
  +-- Dados para o teste
  |     +-- GetEmail()
  |     +-- GetName()
  |     +-- GetPassword() -> original fictícia
  |
  +-- Success
  |     +-- credenciais correspondentes
  |     +-- HTTP 200
  |     +-- name igual ao usuário
  |     +-- token preenchido
  |
  +-- Error_Login_Invalid
  |     +-- credenciais independentes
  |     +-- HTTP 401
  |     +-- mensagem genérica de erro
  |
  +-- Resultado relatado
        +-- cinco casos de login
        +-- 48 testes aprovados na suíte
```

A principal evolução desta aula é o controle do estado inicial necessário para autenticar um usuário existente. A factory deixa de apenas configurar a infraestrutura e passa a preparar uma entidade consistente com a implementação real de autenticação.

A separação entre senha fictícia original e hash persistido permite testar o comportamento real de BCrypt sem recorrer a um mock de Verify.

O professor relata a aprovação do teste de sucesso, do teste negativo e da suíte completa. Permanecem como pontos de aprimoramento o isolamento do estado, o ciclo de vida dos provedores e os cenários negativos determinísticos.

## Referências e continuidade

- [Aula 155 — Escopos e migrations](155_EF_Core_MigrateAsync_Startup_CreateAsyncScope_GetRequiredService_Internal_DbContext.md)
- [Aula 158 — BCrypt e hashing](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md)
- [Aula 166 — Login e HTTP 401](166_Login_BCrypt_Verify_GetUserByEmail_InvalidLoginException_HTTP401.md)
- [Aula 179 — UserBuilder](179_Testes_Unitarios_DoLoginUseCase_GetUserByEmail_UserBuilder_Bogus_Return_This_Fluent_Interface.md)
- [Aula 180 — Mocks de senha e cenários de login](180_Testes_Unitarios_DoLoginUseCase_PasswordEncryptorBuilder_Verify_Moq_Parametros_Opcionais_Cenarios.md)
- [Aula 184 — InMemory e DI](184_Testes_de_Integracao_EFCore_InMemory_ConfigureServices_AddDbContext_ServiceProvider_Isolamento.md)
- [Aula 185 — Configuração condicional](185_Testes_de_Integracao_ConfigurationExtensions_IsTestEnvironment_InMemoryTest_GetValue_Migrations_AddDbContext.md)
- [Aula 186 — Contrato JSON](186_Testes_de_Integracao_RegisterUserTest_JsonDocument_ParseAsync_RootElement_GetProperty_GetString_Assertions.md)
- [Aula 189 — ClassData](189_Testes_de_Integracao_ClassData_CultureInlineDataTest_IEnumerable_IEnumerator_Yield_Return.md)
- [Microsoft Learn — Testes de integração no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests)
- [Microsoft Learn — Diretrizes de injeção de dependência](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/guidelines)
- [Microsoft Learn — Testes sem o banco de produção e compartilhamento do InMemory](https://learn.microsoft.com/pt-br/ef/core/testing/testing-without-the-database)
- [Microsoft Learn — Provedor EF Core InMemory](https://learn.microsoft.com/en-us/ef/core/providers/in-memory/)
- [RFC 9110 — HTTP 401 Unauthorized](https://www.rfc-editor.org/rfc/rfc9110#section-15.5.2)
- [OWASP — Password Storage Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html) (leitura complementar)

As referências externas complementam o conteúdo fornecido. O código reconstruído e os resultados de execução não substituem a verificação do projeto original.
