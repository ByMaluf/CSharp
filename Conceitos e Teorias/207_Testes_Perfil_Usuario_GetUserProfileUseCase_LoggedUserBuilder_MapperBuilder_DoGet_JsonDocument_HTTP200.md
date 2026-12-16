# Aula 207 — Testes do perfil de usuário: GetUserProfileUseCaseTest, LoggedUserBuilder, MapperBuilder, DoGet e validação do JSON

> **Objetivo:** implementar os testes unitário e de integração do endpoint de recuperação de perfil criado na aula 206, reaproveitando os builders, o AutoMapper real, a CustomWebApplicationFactory e os managers de dados de teste. Compreender a diferença entre testar um DTO produzido por um caso de uso e testar uma representação JSON devolvida pela API.
>
> **Pré-requisitos:** [Aula 174 — MapperBuilder e Moq](174_Testes_Unitarios_UseCases_MapperBuilder_Moq_Mock_Object_UnitOfWork_WriteOnlyRepository.md), [Aula 187 — Leitura e assertions sobre JSON](187_Testes_de_Integracao_Error_Empty_Name_BadRequest_Json_ArrayEnumerator_HaveCount_And_Contain.md), [Aula 196 — LoggedUserBuilder](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md), [Aula 198 — CashFlowClassFixture](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md), [Aula 199 — DoGet](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md), [Aula 201 — UserIdentityManager](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md), [Aula 204 — Preparação de usuários e despesas](204_Preparacao_Testes_Relatorios_FilterByMonth_It_IsAny_DateOnly_Roles_Seeding_IDs_FromQuery_HTTP.md), [Aula 205 — Testes de relatórios](205_Testes_Relatorios_PDF_Excel_Byte_Array_DateOnly_Formato_Y_ContentType_HTTP403_NullForgiving_Fixtures.md) e [Aula 206 — Recuperação do perfil autenticado](206_Recuperar_Perfil_Usuario_GetProfile_Authorize_ILoggedUser_ResponseUserProfileJson_AutoMapper_DI_Seguranca.md).
>
> **Fonte:** transcrição textual fornecida pelo aluno na conversa, do início até a última fala iniciada em 3min48s. O professor apresenta um teste unitário de sucesso de GetUserProfileUseCase, demonstra o helper CreateUseCase e seus builders, apresenta um teste de integração que valida HTTP 200, nome e e-mail na resposta e executa toda a suíte. Ao final, relata 93 testes aprovados.
>
> **Fidelidade:** os códigos são reconstruídos com base na narração e nas convenções das aulas anteriores. A grafia fonética GetUserProfileUserCaseTest é normalizada para GetUserProfileUseCaseTest, em conformidade com a nomenclatura de casos de uso. A assinatura do construtor com ILoggedUser seguido de IMapper é confirmada pela explicação. O nome GetUserProfileTest da classe de integração, os nomes dos campos privados, a escolha de User_Team_Member como usuário de referência, a URI api/user e os detalhes da leitura do JSON seguem o padrão documentado nas aulas 199, 201 e 206, pois não são integralmente verbalizados nesta aula. O professor confirma a recuperação do token, nome e e-mail do mesmo usuário; não explicita qual role utilizou nesse cenário. A sintaxe JsonDocument.ParseAsync e o uso de using var são reconstruções coerentes com a infraestrutura anterior. Os exemplos complementares de 401, isolamento entre usuários, inspeção das propriedades do JSON, assertions adicionais e validação do AutoMapper não foram implementados na gravação. Nenhum código foi compilado ou executado independentemente. Os 93 testes aprovados são o resultado observado pelo professor.

## 1. O que será testado?

Na aula 206 foi implementado um endpoint que devolve o perfil do usuário autenticado.

```http
GET /api/user
Authorization: Bearer <token-válido>
```

A resposta esperada no caminho de sucesso é HTTP 200 com nome e e-mail do usuário.

Nesta aula, o professor acrescenta dois métodos de teste:

| Nível | Teste apresentado | Resultado esperado |
|---|---|---|
| Unidade | Success de GetUserProfileUseCaseTest | DTO não nulo, com Name e Email iguais aos da entidade |
| Integração | Success de GetUserProfileTest | HTTP 200 e JSON com name e email iguais aos dados do usuário autenticado |

O objetivo é introduzir uma cobertura básica para o novo fluxo de consulta de perfil.

## 2. Relembrando GetUserProfileUseCase

A implementação estudada na aula anterior:

```csharp
public class GetUserProfileUseCase : IGetUserProfileUseCase
{
    private readonly ILoggedUser _loggedUser;
    private readonly IMapper _mapper;

    public GetUserProfileUseCase(
        ILoggedUser loggedUser,
        IMapper mapper)
    {
        _loggedUser = loggedUser;
        _mapper = mapper;
    }

    public async Task<ResponseUserProfileJson> Execute()
    {
        var user = await _loggedUser.Get();

        return _mapper.Map<ResponseUserProfileJson>(user);
    }
}
```

O caso de uso não recebe ID, nome ou e-mail como parâmetros.

A conta de referência vem de ILoggedUser. O AutoMapper transforma a entidade no contrato de resposta.

A operação não altera dados no banco nem precisa chamar IUnitOfWork.Commit.

## 3. DTO esperado

```csharp
public class ResponseUserProfileJson
{
    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
```

O caso de uso retorna Task<ResponseUserProfileJson>.

O DTO expõe somente dois campos: nome e e-mail. Ele não representa diretamente a entidade User persistida, que pode incluir propriedades internas e sensíveis.

Na API, a serialização apresenta normalmente as propriedades name e email em camelCase, conforme a configuração do ASP.NET Core adotada pelo projeto.

## 4. Organização dos testes

Estrutura lógica:

```text
UseCases.Test/
    Users/
        Profile/
            GetUserProfileUseCaseTest.cs

WebAPI.Test/
    Users/
        Profile/
            GetUserProfileTest.cs
```

A pasta Users/Profile do projeto de testes unitários é confirmada na transcrição. O caminho da classe de integração segue a organização usada anteriormente e é representativo.

A convenção do professor é nomear a classe de teste a partir do caso de uso ou da operação exercitada.

## 5. Quais dependências precisam ser preparadas?

| Dependência | Builder utilizado | Natureza |
|---|---|---|
| ILoggedUser | LoggedUserBuilder | Mock que devolve uma entidade controlada pelo teste |
| IMapper | MapperBuilder | Instância real do AutoMapper configurado para o projeto |

Ambos os builders já existem. Não é necessário criar novos mocks de repositório, de senha ou de token para esse teste unitário.

O IMapper não é um mock neste cenário: executa o mapeamento real.

O teste exercita o caso de uso e sua configuração de mapeamento, isolando a recuperação do usuário autenticado.

## 6. UserBuilder: de onde vem o usuário?

```csharp
var user = UserBuilder.Build();
```

O builder prepara uma entidade User fictícia, com valores que atendem às necessidades normais dos testes. A geração de dados utiliza o padrão apresentado anteriormente com Bogus.

Sua role padrão é membro do time, conforme a aula 204.

No teste unitário de perfil, o ponto essencial é dispor de uma entidade com nome e e-mail conhecidos. O nome e o e-mail gerados não precisam ser fixos quando a assertion compara o resultado exatamente com os valores daquele mesmo usuário.

## 7. Relembrando LoggedUserBuilder

Esse builder foi criado na aula 196.

```csharp
public class LoggedUserBuilder
{
    public static ILoggedUser Build(User user)
    {
        var mock = new Mock<ILoggedUser>();

        mock.Setup(loggedUser => loggedUser.Get())
            .ReturnsAsync(user);

        return mock.Object;
    }
}
```

O Setup define o comportamento esperado para Get().

Quando o caso de uso executar await _loggedUser.Get(), receberá a entidade fornecida pelo teste.

A recuperação de JWT, HttpContext, claim e pesquisa no banco não são executadas pelo mock.

Isso permite testar o comportamento de GetUserProfileUseCase sem depender de um ambiente HTTP.

## 8. Por que passar user como parâmetro ao builder?

O usuário possui os valores que serão usados como referência no teste.

```text
UserBuilder.Build()
    └── User fictício
            ├── Name
            └── Email

LoggedUserBuilder.Build(user)
    └── Setup(Get()).ReturnsAsync(user)

GetUserProfileUseCase.Execute()
    └── obtém o mesmo usuário e mapeia para DTO
```

A mesma entidade preparada será usada para configurar a dependência simulada e para estabelecer os resultados esperados no Assert.

Se LoggedUserBuilder criasse internamente outro usuário independente, os valores usados na comparação poderiam não corresponder à resposta.

## 9. Relembrando MapperBuilder

O MapperBuilder foi introduzido nas aulas de testes unitários para fornecer o AutoMapper real configurado com os perfis da aplicação.

Na aula 206, foi acrescentado o mapa:

```csharp
CreateMap<User, ResponseUserProfileJson>();
```

Como Name e Email possuem nomes e tipos compatíveis nos dois objetos, o AutoMapper pode realizar o mapeamento por convenção.

A utilização de MapperBuilder.Build() permite que o teste exercite essa configuração real, em vez de programar um mock de IMapper para devolver artificialmente o resultado esperado.

Se o mapeamento não estiver registrado corretamente e o builder utilizar a mesma configuração relevante da aplicação, o teste poderá detectar o problema ao executar Map.

## 10. Método auxiliar CreateUseCase

```csharp
private GetUserProfileUseCase CreateUseCase(User user)
{
    var mapper = MapperBuilder.Build();

    var loggedUser = LoggedUserBuilder.Build(user);

    return new GetUserProfileUseCase(
        loggedUser,
        mapper);
}
```

O helper centraliza a construção do objeto testado (SUT — System Under Test).

Apesar de haver apenas um teste nesta classe, respeitar a convenção adotada no projeto facilita a leitura e a futura inclusão de novos cenários.

A responsabilidade do método auxiliar é preparar as dependências; não é ele que realiza as assertions.

## 11. Success: implementação do teste unitário

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var user = UserBuilder.Build();

    var useCase = CreateUseCase(user);

    // Act
    var result = await useCase.Execute();

    // Assert
    result.Should().NotBeNull();

    result.Name.Should().Be(user.Name);

    result.Email.Should().Be(user.Email);
}
```

O professor apresenta exatamente três verificações de resultado: objeto não nulo, nome e e-mail correspondentes à entidade preparada.

O método Execute não recebe parâmetros, porque a identidade vem de ILoggedUser.

Fact marca um caso de teste individual do xUnit.

## 12. Classe unitária completa

```csharp
using FluentAssertions;
using Xunit;

// Importar GetUserProfileUseCase, User e os builders
// conforme os namespaces da solução.

public class GetUserProfileUseCaseTest
{
    [Fact]
    public async Task Success()
    {
        var user = UserBuilder.Build();

        var useCase = CreateUseCase(user);

        var result = await useCase.Execute();

        result.Should().NotBeNull();

        result.Name.Should().Be(user.Name);

        result.Email.Should().Be(user.Email);
    }

    private GetUserProfileUseCase CreateUseCase(User user)
    {
        var mapper = MapperBuilder.Build();

        var loggedUser = LoggedUserBuilder.Build(user);

        return new GetUserProfileUseCase(
            loggedUser,
            mapper);
    }
}
```

O código representa a classe mostrada na gravação, com nomes normalizados.

A configuração dos namespaces e os builders utilizados já pertencem à infraestrutura do CashFlow.

## 13. Identificando Arrange, Act e Assert

| Etapa | Instrução | Responsabilidade |
|---|---|---|
| Arrange | UserBuilder.Build() | Preparar os dados esperados |
| Arrange | CreateUseCase(user) | Instanciar o caso de uso com suas dependências |
| Act | await useCase.Execute() | Executar o comportamento testado |
| Assert | NotBeNull() | Validar que o DTO existe |
| Assert | Name.Should().Be(user.Name) | Comparar o nome |
| Assert | Email.Should().Be(user.Email) | Comparar o e-mail |

AAA é um padrão de organização de testes que torna explícitos os dados, a operação realizada e o resultado esperado.

Não é necessário escrever comentários Arrange, Act e Assert em todos os testes para que o padrão seja utilizado. A separação lógica é o ponto fundamental.

## 14. Por que usar NotBeNull antes de verificar as propriedades?

```csharp
result.Should().NotBeNull();
```

O primeiro Assert garante que o caso de uso produziu uma instância de resposta.

Sem essa verificação, caso result fosse null, acessar result.Name poderia causar NullReferenceException.

Com uma assertion de não nulidade, a falha expressa diretamente a expectativa violada: o caso de uso deveria produzir um DTO.

NotBeNull, isoladamente, não é suficiente. Um objeto não nulo pode possuir Name ou Email vazios, incorretos ou trocados.

## 15. Comparação dos valores de nome e e-mail

```csharp
result.Name.Should().Be(user.Name);

result.Email.Should().Be(user.Email);
```

A expectativa é que cada valor seja preservado no mapeamento.

Uma implementação incorreta poderia devolver uma resposta vazia ou mapear o e-mail no lugar do nome. NotBeNull ainda poderia passar, mas as comparações de propriedades detectariam o erro.

Verificar os valores esperados é mais forte que verificar somente se os campos possuem algum texto.

Nesse contexto, a comparación de strings deve preservar exatamente o contrato esperado, não aceitar arbitrariamente diferenças de capitalização ou alterações dos valores.

## 16. Execute() assíncrono e a importância de await

```csharp
var result = await useCase.Execute();
```

Execute devolve uma Task<ResponseUserProfileJson>.

O operador await aguarda a conclusão da operação assíncrona e obtém o ResponseUserProfileJson.

Sem await, result seria a Task, não o DTO.

O método de teste retorna Task para que o xUnit aguarde sua conclusão e registre corretamente uma falha ou exceção.

## 17. O que o teste unitário realmente verifica?

| Verificado | Não verificado |
|---|---|
| O caso de uso conclui com um DTO | Validade de um JWT |
| O Name corresponde à entidade preparada | Autorização do endpoint |
| O Email corresponde à entidade preparada | Consulta real ao banco |
| O mapa relevante do AutoMapper funciona nesse cenário | Serialização HTTP do DTO |
| O fluxo funciona com ILoggedUser simulado | Que o usuário real foi identificado corretamente pelas claims |

A ausência de um banco de dados no teste unitário é proposital: esse não é o objetivo do teste.

Para exercitar a autenticação, o pipeline e a consulta de dados no ambiente de testes, utiliza-se o nível de integração.

## 18. Complemento: verificar a chamada a ILoggedUser

Se uma regra exigir comprovar que o caso de uso consulta ILoggedUser exatamente uma vez, pode-se manter a referência ao mock:

```csharp
var user = UserBuilder.Build();

var loggedUserMock = new Mock<ILoggedUser>();

loggedUserMock.Setup(service => service.Get())
    .ReturnsAsync(user);

var useCase = new GetUserProfileUseCase(
    loggedUserMock.Object,
    MapperBuilder.Build());

var result = await useCase.Execute();

result.Name.Should().Be(user.Name);
result.Email.Should().Be(user.Email);

loggedUserMock.Verify(
    service => service.Get(),
    Times.Once());
```

Esse é um complemento, não uma assertion feita na gravação.

A verificação reforça uma interação específica, mas pode tornar o teste sensível a mudanças internas que não afetem o comportamento público. Usar Verify quando a interação fizer parte do contrato relevante.

## 19. Complemento: dados distintos e determinísticos

Caso se queira facilitar a investigação de falhas, é possível definir valores representativos e distintos:

```csharp
var user = UserBuilder.Build();

user.Name = "Maria de Teste";
user.Email = "maria@example.com";

var useCase = CreateUseCase(user);

var result = await useCase.Execute();

result.Name.Should().Be("Maria de Teste");
result.Email.Should().Be("maria@example.com");
```

O uso de Bogus oferece conveniência, mas um teste de mapeamento pode beneficiar-se de entradas determinísticas, especialmente quando deseja verificar caracteres especiais, normalização ou campos trocados.

Os valores são fictícios.

Não há necessidade de substituir o UserBuilder em todos os testes. A estratégia depende do objetivo da verificação.

## 20. Do teste unitário ao teste de integração

Agora o professor testa o endpoint usando o ambiente WebAPI.Test.

```text
Teste HTTP
    |
    +-- DoGet(token)
    |
    +-- ASP.NET Core em ambiente de teste
          ├── autenticação do JWT
          ├── Authorize
          ├── UserController.GetProfile
          ├── resolução do caso de uso pela DI
          ├── ILoggedUser real
          ├── banco EF Core InMemory
          ├── AutoMapper
          └── serialização do DTO
                    |
                    +-- HTTP 200 e JSON
```

O ambiente de integração do curso utiliza EF Core InMemory para persistir os dados preparados pela factory.

Isso permite exercitar a integração entre as camadas, mas não reproduz integralmente todos os comportamentos de um banco relacional de produção.

## 21. Dados necessários no teste de integração

A aula informa que o teste precisa de:

1. token do usuário;
2. nome do usuário;
3. e-mail do usuário.

O token é utilizado para autenticar a requisição.

O nome e o e-mail são os valores esperados para a resposta.

O usuário que fornece essas três informações deve ser o mesmo. Não se deve combinar o token de um usuário com os valores esperados de outro em um cenário de sucesso.

## 22. Reaproveitando UserIdentityManager

A classe foi apresentada na aula 201:

```csharp
public class UserIdentityManager
{
    private readonly User _user;
    private readonly string _password;
    private readonly string _token;

    public UserIdentityManager(
        User user,
        string password,
        string token)
    {
        _user = user;
        _password = password;
        _token = token;
    }

    public string GetName() => _user.Name;

    public string GetEmail() => _user.Email;

    public string GetPassword() => _password;

    public string GetToken() => _token;
}
```

O manager agrupa dados de teste e expõe os getters necessários.

Neste cenário, utilizar GetToken, GetName e GetEmail. GetPassword não é necessário, pois o teste do perfil não realiza login nem devolve a senha.

O fato de o manager existir na infraestrutura de teste não autoriza a API a expor todas as informações que ele possui.

## 23. Preparação da classe de integração

```csharp
public class GetUserProfileTest
    : CashFlowClassFixture
{
    private const string METHOD = "api/user";

    private readonly string _token;
    private readonly string _userName;
    private readonly string _userEmail;

    public GetUserProfileTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        var user = factory.User_Team_Member;

        _token = user.GetToken();
        _userName = user.GetName();
        _userEmail = user.GetEmail();
    }

    // Método Success.
}
```

O uso de User_Team_Member é representativo, em conformidade com os managers introduzidos anteriormente. O professor não especifica a role utilizada.

Como GetProfile exige autenticação na política padrão, tanto membro quanto administrador podem recuperar o próprio perfil, desde que estejam autenticados e nenhuma política adicional exija outra condição.

O token e os dados esperados são copiados do mesmo manager.

## 24. Por que guardar os valores no construtor?

A classe de teste recebe CustomWebApplicationFactory e a repassa ao construtor da classe base.

A classe base cria o cliente HTTP e prepara o acesso ao host de testes.

O construtor da classe derivada obtém as informações do usuário já criado no seeding.

Isso mantém a implementação do teste focada na requisição e em suas assertions:

```text
Construtor da classe de teste
    ├── referência à factory
    ├── token
    ├── nome esperado
    └── e-mail esperado

Success()
    ├── envia a requisição
    ├── verifica status
    └── verifica o JSON
```

Os campos readonly não podem ser reatribuídos livremente depois da inicialização, fora dos locais permitidos pela linguagem. Nesse caso contêm strings imutáveis com os valores usados no teste.

## 25. Reutilizando DoGet

O helper já foi preparado na aula 199.

```csharp
protected async Task<HttpResponseMessage> DoGet(
    string requestUri,
    string token,
    string culture = "en")
{
    AuthorizeRequest(token);

    ChangeRequestCulture(culture);

    return await _httpClient.GetAsync(requestUri);
}
```

A chamada utilizada no teste:

```csharp
var result = await DoGet(
    requestUri: METHOD,
    token: _token);
```

O token deve ser válido para o cenário de sucesso.

Não se envia UserId, nome ou e-mail no corpo ou no caminho da requisição. O endpoint identifica o usuário através do token e do contexto autenticado.

O parâmetro de cultura continua disponível, mas o cenário apresentado não precisa testar mensagens de erro traduzidas.

## 26. Success: implementação do teste de integração

```csharp
[Fact]
public async Task Success()
{
    // Act
    using var result = await DoGet(
        requestUri: METHOD,
        token: _token);

    // Assert: status
    result.StatusCode.Should()
        .Be(HttpStatusCode.OK);

    // Assert: dados retornados no JSON
    using var body = await result.Content
        .ReadAsStreamAsync();

    using var response =
        await JsonDocument.ParseAsync(body);

    var root = response.RootElement;

    root.GetProperty("name").GetString()
        .Should().Be(_userName);

    root.GetProperty("email").GetString()
        .Should().Be(_userEmail);
}
```

Importar System.Net para HttpStatusCode e System.Text.Json para JsonDocument.

A narração confirma o GET autenticado, o status 200 e as duas comparações do corpo da resposta. A forma exata de ler o JSON segue o padrão das aulas anteriores.

## 27. Classe de integração completa

```csharp
using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

// Importar CashFlowClassFixture e
// CustomWebApplicationFactory.

public class GetUserProfileTest
    : CashFlowClassFixture
{
    private const string METHOD = "api/user";

    private readonly string _token;
    private readonly string _userName;
    private readonly string _userEmail;

    public GetUserProfileTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        var user = factory.User_Team_Member;

        _token = user.GetToken();
        _userName = user.GetName();
        _userEmail = user.GetEmail();
    }

    [Fact]
    public async Task Success()
    {
        using var result = await DoGet(
            requestUri: METHOD,
            token: _token);

        result.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var body = await result.Content
            .ReadAsStreamAsync();

        using var response =
            await JsonDocument.ParseAsync(body);

        var root = response.RootElement;

        root.GetProperty("name").GetString()
            .Should().Be(_userName);

        root.GetProperty("email").GetString()
            .Should().Be(_userEmail);
    }
}
```

Os campos são dados de referência provenientes da factory. As declarações using var cuidam do descarte da resposta, do stream e do documento JSON ao final do escopo.

A classe base encapsula a utilização de HttpClient e a configuração dos headers, como nas aulas de integração das despesas.

## 28. Por que verificar o status antes de ler o corpo?

```csharp
result.StatusCode.Should()
    .Be(HttpStatusCode.OK);
```

O endpoint deveria responder 200 no caminho autenticado de sucesso.

Se a API devolver 401, 404 ou 500, a assertion indicará claramente a falha do contrato HTTP antes de tentar interpretar um corpo que pode ter formato diferente.

Importante: DoGet retorna HttpResponseMessage mesmo em muitos casos de status HTTP de erro. Uma requisição tecnicamente concluída não implica uma operação de negócio bem-sucedida.

O teste avalia o código de status exato requerido pelo contrato.

## 29. Lendo o corpo da resposta

```csharp
using var body = await result.Content.ReadAsStreamAsync();

using var response =
    await JsonDocument.ParseAsync(body);
```

HttpResponseMessage contém o status, cabeçalhos e conteúdo da resposta.

ReadAsStreamAsync disponibiliza o conteúdo como Stream. JsonDocument.ParseAsync interpreta os dados como um documento JSON.

A leitura é assíncrona no padrão adotado na suíte.

JsonDocument permite acessar a estrutura do JSON sem precisar criar uma classe de desserialização específica.

## 30. RootElement, GetProperty e GetString

Considere uma resposta:

```json
{
  "name": "Maria de Teste",
  "email": "maria@example.com"
}
```

As propriedades são acessadas assim:

```csharp
var root = response.RootElement;

var name = root.GetProperty("name").GetString();

var email = root.GetProperty("email").GetString();
```

| Operação | Finalidade |
|---|---|
| RootElement | Obtém o elemento raiz do documento |
| GetProperty("name") | Procura a propriedade name no objeto JSON |
| GetString() | Obtém o valor quando o elemento é uma string JSON ou null |

GetProperty exige a correspondência exata do nome da propriedade, com distinção de maiúsculas e minúsculas. Uma propriedade ausente provoca falha, em vez de produzir silenciosamente uma string vazia.

GetString devolve a string ou null; para um elemento de outro tipo, como um número, a operação pode lançar InvalidOperationException.

Desse modo, o teste também detecta problemas de estrutura, ausência de propriedades ou tipos inesperados nesses campos.

## 31. Name no DTO versus name no JSON

```csharp
result.Name
```

É uma propriedade do objeto C#.

```csharp
root.GetProperty("name")
```

É o nome do campo na representação JSON da API.

O resultado HTTP pode utilizar camelCase em decorrência da configuração do serializador:

| Propriedade C# | Propriedade JSON |
|---|---|
| Name | name |
| Email | email |

Essa convenção é configurável. O teste de integração deve respeitar o contrato realmente exposto aos consumidores.

A validação no nível do JSON detecta regressões na nomenclatura dos campos que o teste unitário do DTO, isoladamente, não consegue detectar.

## 32. Por que usar using var?

HttpResponseMessage e JsonDocument são descartáveis. Stream também implementa IDisposable.

```csharp
using var result = await DoGet(...);

using var body = await result.Content.ReadAsStreamAsync();

using var response = await JsonDocument.ParseAsync(body);
```

A sintaxe de declaração using garante o descarte ao final do escopo, inclusive quando uma exceção interromper a execução.

JsonDocument utiliza recursos de memória que podem ser provenientes de pool. É importante liberar o documento corretamente.

Os JsonElement pertencem ao documento que os contém. Se for necessário utilizar um elemento após o documento ser descartado, pode ser necessário chamar Clone para preservar os dados de forma independente.

Na implementação do teste, as propriedades são lidas e comparadas antes do descarte, portanto não existe essa necessidade.

## 33. Complemento: alternativa com desserialização tipada

Outra maneira de ler a resposta seria:

```csharp
var profile = await result.Content
    .ReadFromJsonAsync<ResponseUserProfileJson>();

profile.Should().NotBeNull();

profile!.Name.Should().Be(_userName);
profile.Email.Should().Be(_userEmail);
```

Importar System.Net.Http.Json e o DTO correspondente.

A desserialização tipada facilita o acesso às propriedades, especialmente em respostas maiores.

Entretanto, dependendo das configurações do serializador, propriedades desconhecidas e diferenças de capitalização podem ser aceitas. Isso pode esconder uma mudança no contrato JSON que um acesso explícito com JsonDocument detectaria.

A gravação utiliza assertions sobre o corpo e os campos da resposta; o documento adota o padrão JsonDocument das aulas anteriores.

## 34. O que as assertions do teste de integração comprovam?

| Evidência | O que é comprovado no cenário |
|---|---|
| StatusCode == OK | API devolveu o status 200 esperado |
| GetProperty("name") | O JSON possui o campo com esse nome |
| GetString().Be(_userName) | O valor do nome corresponde ao usuário preparado |
| GetProperty("email") | O JSON possui o campo com esse nome |
| GetString().Be(_userEmail) | O valor do e-mail corresponde ao usuário preparado |

No ambiente configurado, isso oferece evidência de que as camadas de autenticação, consulta, mapeamento e serialização cooperaram corretamente para recuperar o perfil de referência.

O resultado não comprova, isoladamente, que todas as configurações de segurança estejam corretas ou que o endpoint não retorne outros campos.

## 35. Complemento: garantir que o JSON possui somente campos autorizados

Na aula 206, o professor enfatizou que Password e outras informações sensíveis não devem aparecer no perfil.

Os testes apresentados nesta aula verificam os valores de name e email, mas poderiam passar mesmo se a API também devolvesse uma propriedade extra chamada password.

Uma assertion de contrato mais forte:

```csharp
var properties = response.RootElement
    .EnumerateObject()
    .Select(property => property.Name)
    .ToArray();

properties.Should().BeEquivalentTo(
    new[] { "name", "email" });
```

Esse exemplo verifica o conjunto de propriedades de acordo com o contrato atual, sem depender da ordem em que aparecem no JSON.

Também ajuda a detectar novos campos que não tenham sido previstos no DTO público.

Caso futuramente o contrato seja ampliado de forma legítima, a lista esperada deve ser atualizada conscientemente.

Essa assertion não foi incluída pelo professor na aula. É um complemento particularmente útil para proteger a decisão de exposição mínima da aula 206.

## 36. Complemento: testar a ausência de autenticação

O teste da aula utiliza um token válido. Isso não garante, por si só, que a API rejeite requisições sem credenciais.

Um cenário adicional seria:

```csharp
[Fact]
public async Task Error_Unauthenticated()
{
    using var client = _factory.CreateClient();

    using var result = await client.GetAsync("api/user");

    result.StatusCode.Should()
        .Be(HttpStatusCode.Unauthorized);
}
```

Nesse exemplo, _factory representa a CustomWebApplicationFactory armazenada no teste para criar um HttpClient novo e garantir que ele não recebeu um header Authorization válido.

É preciso manter a configuração JWT real do ambiente de integração e confirmar que não há um handler de autenticação de teste substituindo a ausência de credencial.

Não basta passar string vazia ao helper caso ele possa preservar um cabeçalho Authorization previamente configurado. Na versão de AuthorizeRequest estudada na aula 198, o retorno antecipado quando o token está vazio poderia manter um header anterior no mesmo cliente.

HTTP 401 é a expectativa natural para a política de autenticação Bearer configurada no CashFlow. A aula atual não apresenta esse teste negativo.

## 37. Complemento: testar isolamento com dois usuários

A preparação da aula 204 já disponibiliza um membro e um administrador com identidades distintas.

Uma melhoria seria exercitar o endpoint com cada token e conferir sua resposta:

```text
Token do membro -> GET /api/user -> nome e e-mail do membro

Token do admin  -> GET /api/user -> nome e e-mail do admin
```

Usar dois perfis com valores distintos e verificar que cada token devolve apenas seu próprio perfil.

Esse cenário detectaria, por exemplo, um defeito na obtenção de ILoggedUser que sempre recuperasse o primeiro usuário armazenado no banco.

O teste de sucesso com um único usuário não excluiria essa possibilidade se, acidentalmente, o usuário esperado fosse aquele que a implementação incorreta sempre devolvesse.

O contrato de perfil não requer a role ADMIN. A propriedade do perfil é determinada pela identidade autenticada.

## 38. Complemento: testar tokens inválidos ou expirados

Outros cenários de integração relevantes:

| Situação | Expectativa na configuração Bearer estudada |
|---|---|
| Sem JWT | 401 |
| JWT inválido | 401 |
| JWT expirado | 401, considerando a configuração de tolerância de relógio |
| Token de identidade válida do membro | 200 com o próprio perfil |
| Token de identidade válida do admin | 200 com o próprio perfil |

Os tokens devem ser gerados com dados fictícios e no ambiente de testes. Não reutilizar credenciais de produção.

Ao testar expiração, considerar ClockSkew configurado na validação, conforme a aula 168.

Esses cenários não foram adicionados na aula atual. A implementação apresentada é somente o teste de integração de sucesso.

## 39. Por que a aula apresenta apenas dois testes?

O caso de uso possui uma implementação pequena. No contrato demonstrado, a operação simplesmente recupera o usuário e transforma a entidade no DTO.

O professor considera suficientes os dois cenários iniciais para a cobertura pretendida da aula.

É importante distinguir:

- simplicidade do caso de uso;
- suficiência da suíte para todos os requisitos de segurança.

Os dois testes são um ponto de partida que verifica o caminho feliz nas duas camadas. O escopo não inclui toda a matriz de erros, de autenticação ou de exposição de propriedades.

A escolha de cobertura adicional deve levar em conta os requisitos do produto e os riscos do recurso.

## 40. Comparação entre os dois níveis de teste

| Característica | Unitário | Integração |
|---|---|---|
| Objeto exercitado | GetUserProfileUseCase | Endpoint GET da WebAPI |
| Recuperação do usuário | ILoggedUser mockado | Serviço real na infraestrutura de teste |
| AutoMapper | Real, preparado por builder | Resolvido pela DI da aplicação |
| JWT | Não é necessário | Token do usuário do seeding |
| Banco | Não é utilizado diretamente | EF Core InMemory no ambiente de teste |
| Retorno observado | DTO | HttpResponseMessage e JSON |
| Verificações | Não nulo, Name e Email | 200, name e email |
| Duração relativa | Normalmente menor | Pode ser maior devido à inicialização do host e dependências |

Os dois níveis são complementares. O teste de integração não elimina o valor de um teste unitário pequeno e direcionado; o teste unitário não substitui a validação do contrato HTTP.

## 41. Resultado final da execução

O último total confirmado na aula 205 era 91 casos aprovados. A aula 206 implementou o endpoint de perfil, mas não executou uma nova suíte completa de testes automatizados.

Nesta aula:

| Informação | Resultado relatado |
|---|---:|
| Testes unitários novos | 1 |
| Testes de integração novos | 1 |
| Total da suíte | 93 |
| Aprovados | 93 |
| Reprovados | 0 |

O acréscimo de dois casos coincide com os dois métodos de teste apresentados.

O professor executa todos os testes pelo Test Explorer e relata aprovação nos grupos de casos de uso, WebAPI e validators.

Os números são provenientes da demonstração do professor. Não foram obtidos por uma nova execução independente para este documento.

## 42. Exercícios de revisão

1. Qual a responsabilidade de GetUserProfileUseCase.Execute()?
2. Por que Execute não recebe nenhum parâmetro de negócio?
3. Quais são os dois builders utilizados em CreateUseCase?
4. Qual das duas dependências é um mock e qual executa a configuração real?
5. Por que o mesmo usuário é usado no Setup e nas assertions?
6. Quais são os três Asserts do teste unitário de sucesso?
7. Por que NotBeNull, isoladamente, não é suficiente?
8. Quais três informações o teste de integração obtém da factory?
9. Por que utilizar token, nome e e-mail do mesmo manager?
10. Qual é o retorno HTTP esperado do endpoint?
11. Qual é a diferença entre result.Name e root.GetProperty("name")?
12. Por que JsonDocument deve ser descartado?
13. O teste apresentado comprova que Password nunca aparece na resposta?
14. Como testar que a API devolve somente os campos esperados?
15. Por que recuperar o perfil com token válido não comprova que uma requisição sem token é rejeitada?
16. Como utilizar os dois usuários do seeding para testar isolamento de perfis?

### Respostas comentadas

1. Recuperar o usuário autenticado por ILoggedUser e mapeá-lo para ResponseUserProfileJson.
2. A identidade já é obtida a partir do contexto autenticado, não de um ID informado pelo cliente.
3. LoggedUserBuilder e MapperBuilder.
4. LoggedUserBuilder fornece um mock de ILoggedUser; MapperBuilder fornece o AutoMapper configurado.
5. Assim, a entidade retornada pelo mock corresponde exatamente aos valores que o teste espera.
6. Resultado não nulo, nome igual ao da entidade e e-mail igual ao da entidade.
7. Uma resposta não nula ainda pode conter valores vazios, incorretos ou trocados.
8. Token, nome e e-mail do usuário preparado.
9. Para que a identidade autenticada corresponda aos dados esperados.
10. HTTP 200 OK no cenário de sucesso.
11. Name é propriedade C# do DTO; name é uma propriedade da representação JSON.
12. Para liberar corretamente os recursos do documento, inclusive memória reutilizável.
13. Não. As assertions verificam name e email, mas podem ignorar propriedades extras.
14. Enumerar todas as propriedades do objeto JSON e comparar com o conjunto esperado de nomes.
15. Porque um teste com credencial válida não detecta necessariamente a ausência de uma política de autenticação. É preciso testar separadamente a requisição sem credenciais.
16. Chamar o endpoint com cada token e verificar que a resposta corresponde exclusivamente ao respectivo usuário, usando dados discriminantes.

## 43. Mapa mental e conclusão

```text
Testes de recuperação de perfil
├── Unitário: GetUserProfileUseCaseTest
│   ├── UserBuilder.Build()
│   ├── LoggedUserBuilder
│   │   └── Setup(Get()).ReturnsAsync(user)
│   ├── MapperBuilder
│   ├── CreateUseCase(user)
│   ├── Execute()
│   └── Assert
│       ├── NotBeNull
│       ├── Name = user.Name
│       └── Email = user.Email
├── Integração: GetUserProfileTest
│   ├── CustomWebApplicationFactory
│   ├── UserIdentityManager
│   │   ├── Token
│   │   ├── Name
│   │   └── Email
│   ├── DoGet(api/user, token)
│   └── Assert
│       ├── HTTP 200
│       ├── JSON name = nome esperado
│       └── JSON email = e-mail esperado
├── Complementos possíveis
│   ├── contrato JSON sem campos sensíveis extras
│   ├── 401 sem autenticação
│   └── isolamento entre identidades
└── Resultado demonstrado -> 93/93 casos aprovados
```

O principal aprendizado é que o mesmo comportamento de negócio pode ser verificado em níveis diferentes. O teste unitário valida a resposta do caso de uso isolando a identidade autenticada. O teste de integração verifica se a aplicação real, no ambiente de teste, entrega a representação HTTP esperada para um usuário válido.

O reaproveitamento de builders, fixtures e managers torna os novos testes curtos, mas não elimina a necessidade de escolher assertions que cubram os requisitos relevantes.

## Referências e continuidade

- [Aula 174 — MapperBuilder e mocks](174_Testes_Unitarios_UseCases_MapperBuilder_Moq_Mock_Object_UnitOfWork_WriteOnlyRepository.md)
- [Aula 187 — Leitura de JSON em testes de integração](187_Testes_de_Integracao_Error_Empty_Name_BadRequest_Json_ArrayEnumerator_HaveCount_And_Contain.md)
- [Aula 196 — LoggedUserBuilder e testes de casos de uso](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md)
- [Aula 198 — Classe base CashFlowClassFixture](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md)
- [Aula 199 — DoGet](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md)
- [Aula 201 — Managers de dados de teste](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md)
- [Aula 204 — Seeding de usuários por role](204_Preparacao_Testes_Relatorios_FilterByMonth_It_IsAny_DateOnly_Roles_Seeding_IDs_FromQuery_HTTP.md)
- [Aula 206 — Endpoint de perfil e exposição mínima](206_Recuperar_Perfil_Usuario_GetProfile_Authorize_ILoggedUser_ResponseUserProfileJson_AutoMapper_DI_Seguranca.md)
- [Microsoft Learn — Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests)
- [Microsoft Learn — JSON DOM no System.Text.Json](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/use-dom-utf8jsonreader-utf8jsonwriter)
- [Microsoft Learn — JsonElement.GetProperty](https://learn.microsoft.com/dotnet/api/system.text.json.jsonelement.getproperty)
- [Microsoft Learn — JsonElement.GetString](https://learn.microsoft.com/dotnet/api/system.text.json.jsonelement.getstring)
- [Microsoft Learn — JsonDocument](https://learn.microsoft.com/dotnet/api/system.text.json.jsondocument)
- [FluentAssertions — Strings](https://fluentassertions.com/strings/)
- [OWASP API3 — Broken Object Property Level Authorization](https://api-security.owasp.org/editions/2023/en/0xa3-broken-object-property-level-authorization/)
