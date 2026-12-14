# Aula 197 — Testes de integração do RegisterExpense: JWT real, GetToken, AuthenticationHeaderValue, Bearer e HTTP 401, 201 e 400

> **Objetivo:** testar o cadastro de despesas por HTTP em um endpoint protegido, entender por que a autenticação precisa ser preparada também nos testes de validação, gerar um JWT real diretamente na CustomWebApplicationFactory e reutilizar a infraestrutura de localização de mensagens de erro.
>
> **Pré-requisitos:** [Aula 164 — Geração de JWT](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md), [Aula 168 — Autenticação JWT](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md), [Aula 182 — HttpClient e PostAsJsonAsync](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md), [Aula 186 — JsonDocument](186_Testes_de_Integracao_RegisterUserTest_JsonDocument_ParseAsync_RootElement_GetProperty_GetString_Assertions.md), [Aula 188 — Localização](188_Testes_de_Integracao_Localizacao_AcceptLanguage_CultureInfo_ResourceManager_Theory_InlineData.md), [Aula 189 — ClassData](189_Testes_de_Integracao_ClassData_CultureInlineDataTest_IEnumerable_IEnumerator_Yield_Return.md), [Aula 190 — Seeding para login](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md), [Aula 192 — ITokenProvider](192_ITokenProvider_HttpContextTokenValue_IHttpContextAccessor_Authorization_Bearer_Range_Trim_DI.md), [Aula 193 — Cadastro por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md) e [Aula 196 — Testes unitários do cadastro de despesas](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, conferida no arquivo, 362 linhas, último marcador em 14min17s. O professor apresenta RegisterExpenseTest, executa inicialmente o teste Success sem token e obtém 401, resolve IAccessTokenGenerator na factory, gera um token para o usuário previamente inserido, acrescenta GetToken e AuthenticationHeaderValue aos dois cenários e confirma a aprovação de Success e das quatro execuções do erro de título vazio. Ao final, identifica repetição de código nos testes HTTP e anuncia uma refatoração para a próxima aula.
>
> **Fidelidade:** os fragmentos são reconstruídos da narração e das aulas anteriores, não copiados do código-fonte. Os termos fonéticos são normalizados para IClassFixture, CustomWebApplicationFactory, AuthenticationHeaderValue, IAccessTokenGenerator, GetToken e Accept-Language. O atributo referido oralmente como unauthorized corresponde a Authorize, enquanto Unauthorized é o status HTTP 401. A constante METHOD e o nome RequestRegisterExpenseJsonBuilder seguem as convenções das aulas anteriores; o nome literal do builder não está confirmado. A implementação de leitura do JSON usa stream e JsonDocument.ParseAsync como na aula 186, embora a transcrição atual não especifique a forma exata de leitura. O erro localizado é reconstruído com ClassData e ResourceErrorMessages.TITLE_REQUIRED a partir das aulas 80, 188 e 189. O professor demonstra quatro culturas, sem reler todos os atributos ou a chave literal do recurso. O nome Error_Title_Empty é adotado conforme sua correção oral do nome. Nenhum JWT ou chave real é reproduzido. Os complementos sobre DI, isolamento, duração de tokens e assertions adicionais não são mudanças realizadas nesta aula. Não houve compilação independente nem medição de cobertura.

## 1. Contexto: do teste unitário à integração HTTP

Na aula 196, o RegisterExpenseUseCase foi construído com mocks de repositório, Unit of Work e ILoggedUser, além do AutoMapper real.

O objetivo daquela unidade era verificar o retorno do cadastro e a rejeição do título vazio.

Agora a mesma funcionalidade será testada através da API.

| Teste | Entrada | Comportamento observado |
|---|---|---|
| Unitário | Chamada direta a Execute | DTO de resposta ou exceção de validação |
| Integração | POST para api/expenses | Status HTTP e corpo JSON |

A diferença fundamental desta aula é que a despesa é criada por um endpoint autenticado.

O teste precisa atravessar o mecanismo de autenticação antes de alcançar o caso de uso.

## 2. Infraestrutura reutilizada

A CustomWebApplicationFactory já foi preparada nas aulas anteriores para iniciar a aplicação em ambiente Test, utilizando o EF Core InMemory e um usuário fictício inserido previamente.

A aula 190 preparou:

- Um User gerado por UserBuilder.
- A senha original fictícia preservada para o login.
- O hash calculado pela implementação real de IPasswordEncryptor.
- Os getters GetEmail, GetName e GetPassword.
- O HttpClient criado a partir da factory.

A novidade será disponibilizar também um JWT emitido para esse usuário.

Não é necessário adicionar um servidor MySQL real para seguir a estratégia adotada no curso.

## 3. Organização do projeto WebAPI.Test

O professor cria a estrutura:

```text
WebAPI.Test/
    Expenses/
        Register/
            RegisterExpenseTest.cs
```

A organização antecipa outras pastas de testes, como atualização, consulta individual e exclusão.

Não confundir RegisterExpenseTest (integração HTTP) com RegisterExpenseUseCaseTest (teste unitário da Application).

A classe passa a implementar:

```csharp
public class RegisterExpenseTest
    : IClassFixture<CustomWebApplicationFactory>
{
    // Testes.
}
```

IClassFixture permite ao xUnit fornecer uma instância da factory para o construtor.

## 4. A constante da rota

O professor define a rota relativa:

```csharp
private const string METHOD = "api/expenses";
```

O nome METHOD é a convenção utilizada nos materiais de integração anteriores, embora represente a rota e não o verbo HTTP.

A API utiliza uma rota baseada no nome do controller, conforme a configuração já estudada:

```csharp
[Route("api/[controller]")]
```

Para ExpensesController, o token [controller] é substituído pelo nome sem o sufixo Controller.

Por isso, o caminho utilizado no teste é api/expenses, no plural.

Singular ou plural são escolhas de desenho da API; o teste precisa respeitar o contrato efetivamente definido.

## 5. Criando HttpClient pela fixture

A preparação inicial é:

```csharp
private readonly HttpClient _httpClient;

public RegisterExpenseTest(
    CustomWebApplicationFactory factory)
{
    _httpClient = factory.CreateClient();
}
```

CreateClient cria um cliente capaz de enviar requisições à aplicação de teste.

Na infraestrutura do curso, a comunicação ocorre através do host de testes, sem exigir que o aluno inicie o Swagger ou acesse uma porta de produção.

O caso de teste não cria um HttpClient comum apontando para a API publicada.

## 6. Primeira versão de Success

O professor já havia escrito o cenário de sucesso antes de iniciar a gravação.

Reconstrução:

```csharp
[Fact]
public async Task Success()
{
    var request = RequestRegisterExpenseJsonBuilder.Build();

    var result = await _httpClient
        .PostAsJsonAsync(METHOD, request);

    result.StatusCode.Should().Be(HttpStatusCode.Created);

    using var body = await result.Content.ReadAsStreamAsync();
    using var response = await JsonDocument.ParseAsync(body);

    response.RootElement
        .GetProperty("title")
        .GetString()
        .Should().Be(request.Title);
}
```

Os using são complementos de descarte apropriado de recursos, não declarações confirmadas literalmente na gravação.

PostAsJsonAsync serializa a requisição como JSON, envia POST e retorna HttpResponseMessage.

O caso espera HTTP 201 Created e uma propriedade title correspondente ao título enviado.

## 7. Por que o teste inicialmente falha?

O professor executa Success em debug.

A requisição contém os dados válidos da despesa, mas não contém um token de autenticação.

Resultado observado:

| Status esperado | Status obtido |
|---|---|
| 201 Created | 401 Unauthorized |

A assertion de status falha e o teste fica vermelho.

Isso não indica necessariamente que a lógica de cadastro está incorreta.

O pipeline rejeitou a requisição antes de permitir a execução normal da action protegida.

O professor retorna ao ExpensesController e identifica a causa: o atributo Authorize.

## 8. Authorize versus Unauthorized

O atributo utilizado no controller é:

```csharp
[Authorize]
```

Já o status recebido é:

```csharp
HttpStatusCode.Unauthorized
```

São conceitos diferentes.

Authorize declara requisitos de acesso. A autenticação JWT Bearer estabelece a identidade a partir de uma credencial aceitável; a autorização avalia se a identidade atende ao requisito.

Unauthorized é o nome do status HTTP 401.

A transcrição utiliza oralmente unauthorized para mencionar o atributo; o nome correto em C# é Authorize.

## 9. A ordem das etapas importa

```text
POST api/expenses
    |
    v
Autenticação / autorização
    |
    +-- credencial ausente -> 401
    |
    +-- identidade autorizada
            |
            v
        Action do controller
            |
            v
        RegisterExpenseUseCase
            |
            +-- dados inválidos -> 400
            |
            +-- dados válidos -> 201
```

Esse fluxo representa o cenário do curso, em que a validação de negócio ocorre depois do acesso ao endpoint.

Uma requisição com título vazio e sem token não comprova que o validator funciona: ela pode receber 401 antes que a validação da despesa seja executada.

## 10. Header HTTP Authorization

Para autenticar a requisição, o cliente precisa enviar a credencial no header Authorization.

Formato esperado:

```http
Authorization: Bearer <JWT>
```

Bearer é o esquema de autenticação; o JWT é a credencial.

O token não precisa ser inserido em uma propriedade adicional do DTO da despesa.

Também não deve ser confundido com o UserId.

A aplicação valida a credencial e utiliza as informações de identidade para recuperar a conta, conforme as aulas 191 e 192.

## 11. AuthenticationHeaderValue

O professor configura o header utilizando o tipo AuthenticationHeaderValue, do namespace System.Net.Http.Headers.

```csharp
_httpClient.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", _token);
```

O construtor recebe:

| Argumento | Valor no exemplo |
|---|---|
| scheme | "Bearer" |
| parameter | JWT sem o prefixo Bearer |

A classe representa o valor estruturado do cabeçalho de autenticação. O cliente serializa o esquema e a credencial com o separador apropriado.

A documentação oficial do .NET demonstra essa mesma forma de atribuição.

Não é necessário acrescentar manualmente o texto Bearer à variável _token.

## 12. Erro comum: duplicar o prefixo

Exemplo correto:

```csharp
new AuthenticationHeaderValue("Bearer", token);
```

Exemplo incorreto para esse contrato:

```csharp
new AuthenticationHeaderValue(
    "Bearer", $"Bearer {token}");
```

O segundo pode produzir um valor com o prefixo duplicado, incompatível com a credencial JWT esperada.

O construtor não gera o JWT e não verifica sua assinatura.

Ele apenas representa os dados de autenticação a serem enviados.

## 13. DefaultRequestHeaders e cabeçalhos por requisição

A abordagem da aula utiliza DefaultRequestHeaders.

Isso significa que o header de autorização configurado no HttpClient será aplicado às requisições subsequentes daquele cliente, salvo configuração específica que o substitua.

É uma estratégia conveniente quando as requisições do teste utilizam a mesma identidade.

**Complemento:** ao simular usuários diferentes ou cenários sem credencial, é importante evitar reutilizar inadvertidamente o header anterior.

Por exemplo, para uma requisição sem autenticação:

```csharp
_httpClient.DefaultRequestHeaders.Authorization = null;
```

Outra opção é criar um HttpRequestMessage e configurar sua propriedade Headers.Authorization individualmente.

A aula não realiza essa refatoração.

## 14. De onde virá o token?

O professor relembra que o usuário fictício já está disponível na factory.

Uma estratégia possível seria:

```text
1. Fazer POST no endpoint de login.
2. Ler a resposta.
3. Extrair o token.
4. Configurar Authorization.
5. Fazer POST no endpoint de despesas.
```

Essa é uma abordagem válida para um teste que deseja exercitar o fluxo completo de login seguido da utilização da credencial.

Porém, o objetivo desta classe é testar o cadastro de despesas.

O professor considera desnecessário depender de uma nova chamada HTTP de login em cada cenário protegido.

Ele decide gerar o JWT diretamente com o serviço real de emissão.

## 15. Login HTTP versus geração direta do token

| Característica | Login HTTP | Geração direta pela factory |
|---|---|---|
| Executa endpoint de login | Sim | Não |
| Verifica credenciais no fluxo de login | Sim | Não |
| Pode utilizar o gerador real | Sim | Sim |
| Produz credencial para o endpoint protegido | Sim | Sim |
| Requer chamada HTTP adicional | Sim | Não |
| Dependência do contrato de resposta do login | Sim | Não |

A escolha reduz o acoplamento entre os testes de despesas e o endpoint de login.

Não significa que o login deixou de precisar de testes. A aula 190 já criou testes específicos para essa funcionalidade.

Também não significa que a autenticação JWT foi desabilitada: o endpoint protegido ainda recebe e valida a credencial emitida.

## 16. IAccessTokenGenerator

O contrato do gerador de tokens foi criado na aula 164.

Reconstrução:

```csharp
public interface IAccessTokenGenerator
{
    string Generate(User user);
}
```

A implementação concreta utilizada na aplicação produz o JWT de acordo com sua configuração de assinatura, claims e expiração.

A factory passa a resolver esse contrato pelo provedor de serviços.

É importante distinguir o gerador real de um mock de IAccessTokenGenerator.

Uma string arbitrária retornada por um mock pode ser suficiente para um teste unitário que não valida tokens, mas não é automaticamente aceitável no esquema JWT Bearer real.

## 17. Novo campo na CustomWebApplicationFactory

O professor adiciona:

```csharp
private string _token = null!;
```

O campo armazenará o JWT de teste.

O inicializador null! é uma reconstrução representativa da intenção de inicializar o campo durante a preparação do host; não foi lido literalmente na transcrição.

Ele não garante que o campo estará preenchido antes do uso.

Assim como os getters introduzidos na aula 190, GetToken depende de a inicialização necessária já ter ocorrido.

## 18. Resolvendo a implementação real pela DI

Na configuração da factory, já existe um escopo utilizado para recuperar o contexto e o serviço de hashing.

O professor acrescenta:

```csharp
var tokenGenerator = scope.ServiceProvider
    .GetRequiredService<IAccessTokenGenerator>();
```

GetRequiredService solicita ao provedor a implementação registrada para o contrato.

Se o serviço não estiver registrado ou não puder ser resolvido, a preparação falhará.

Não se trata de instanciar manualmente o gerador com valores arbitrários de configuração.

A intenção é reutilizar a mesma implementação concreta que seria utilizada no login da aplicação em teste.

A configuração de assinatura deve corresponder àquela utilizada pelo validador JWT do host.

## 19. Gerando o token depois de StartDatabase

A factory já cria o usuário e o persiste no armazenamento de teste através de StartDatabase.

O professor considera passar tokenGenerator para esse método, mas escolhe gerar o token imediatamente depois da chamada existente:

```csharp
StartDatabase(dbContext, passwordEncryptor);

_token = tokenGenerator.Generate(_user);
```

A sequência garante, no fluxo narrado, que _user já representa a entidade inserida.

O JWT contém o identificador que permitirá ao serviço LoggedUser localizar a mesma conta no banco em memória.

Essa associação é essencial: um token corretamente assinado, mas referente a um usuário inexistente, não garante que o cadastro consiga concluir.

O gerador também já inclui a role do usuário, conforme a aula 195.

## 20. Trecho consolidado da configuração da factory

Preservando a configuração InMemory existente das aulas 184 e 190:

```csharp
// Dentro da configuração de serviços da factory,
// após a preparação do provedor InMemory existente.

var scope = services.BuildServiceProvider().CreateScope();

var dbContext = scope.ServiceProvider
    .GetRequiredService<CashFlowDbContext>();

var passwordEncryptor = scope.ServiceProvider
    .GetRequiredService<IPasswordEncryptor>();

var tokenGenerator = scope.ServiceProvider
    .GetRequiredService<IAccessTokenGenerator>();

StartDatabase(dbContext, passwordEncryptor);

_token = tokenGenerator.Generate(_user);
```

O exemplo é um trecho contextual, não uma substituição de toda a factory.

A configuração UseEnvironment("Test"), os registros de EF Core e o método StartDatabase devem ser preservados.

Não foi criada uma segunda entidade de usuário exclusivamente para gerar o token.

## 21. Ressalva de DI: BuildServiceProvider e descarte de recursos

A aula conserva a técnica introduzida anteriormente, na qual BuildServiceProvider é chamado dentro da configuração de serviços.

A documentação da Microsoft recomenda evitar a criação de provedores adicionais durante ConfigureServices, pois isso pode produzir instâncias de singleton distintas e inconsistências de composição.

Também é preciso controlar o descarte de provedores e escopos criados manualmente.

Uma arquitetura alternativa pode preparar dados utilizando um escopo do provedor final do host depois de sua inicialização, por exemplo a partir de factory.Services, desde que o seeding seja integrado corretamente ao ciclo de vida da fixture.

Essa alternativa exige preservar a identidade e a mesma instância lógica do armazenamento de teste, definir quando o seeding acontece e evitar inicialização recursiva da factory.

O professor não altera a estratégia de DI nesta gravação. Portanto, o trecho anterior é mantido para fidelidade, acompanhado dessa ressalva.

## 22. Disponibilizando GetToken

O novo método público é:

```csharp
public string GetToken() => _token;
```

A factory passa a fornecer os dados de preparação:

| Método | Retorno |
|---|---|
| GetEmail() | E-mail fictício |
| GetName() | Nome do usuário de teste |
| GetPassword() | Senha original fictícia |
| GetToken() | JWT emitido para o usuário de teste |

GetToken não executa uma nova autenticação quando chamado.

Na implementação apresentada, retorna o valor preparado previamente no campo _token.

O token não é hardcoded na classe de testes.

## 23. Alterando o construtor de RegisterExpenseTest

O teste recebe um novo campo readonly:

```csharp
private readonly HttpClient _httpClient;
private readonly string _token;

public RegisterExpenseTest(
    CustomWebApplicationFactory factory)
{
    _httpClient = factory.CreateClient();

    _token = factory.GetToken();
}
```

A ordem segue o fluxo da aula 190: primeiro CreateClient inicializa a infraestrutura, depois o getter recupera os dados preparados.

Readonly impede reatribuição arbitrária do campo após sua inicialização; não altera a expiração ou as propriedades do JWT.

A fixture pode ser compartilhada entre casos da mesma classe. Por isso, reutilizar o token é diferente de gerar um token novo para cada método de teste.

## 24. Success corrigido

Reconstrução consolidada:

```csharp
[Fact]
public async Task Success()
{
    var request = RequestRegisterExpenseJsonBuilder.Build();

    _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", _token);

    var result = await _httpClient
        .PostAsJsonAsync(METHOD, request);

    result.StatusCode.Should().Be(HttpStatusCode.Created);

    using var body = await result.Content.ReadAsStreamAsync();
    using var response = await JsonDocument.ParseAsync(body);

    response.RootElement
        .GetProperty("title")
        .GetString()
        .Should().Be(request.Title);
}
```

A única mudança essencial em relação à primeira versão do teste é a preparação da credencial antes do POST, juntamente com a obtenção do token pela factory.

O professor executa novamente o teste e observa HTTP 201 Created.

A propriedade title existe e seu valor corresponde ao título da requisição.

## 25. O que a assertion JSON realmente verifica?

JsonDocument representa a resposta JSON e RootElement permite acessar seu elemento raiz.

```csharp
response.RootElement.GetProperty("title").GetString()
```

GetProperty procura a propriedade pelo nome exato. Se estiver ausente, lança uma exceção.

GetString recupera o valor textual, quando o tipo JSON é compatível.

A comparação com request.Title verifica o valor retornado pela API.

Não verifica, isoladamente, que title seja a única propriedade da resposta. Para exigir esse contrato seria necessária uma assertion adicional sobre a quantidade ou o conjunto de nomes das propriedades.

Também não consulta a entidade persistida para confirmar UserId.

Essas são limitações da assertion, não falhas observadas no teste.

## 26. O cenário negativo também precisa de autenticação

O professor aplica a mesma configuração de Authorization ao teste de título vazio.

```csharp
var request = RequestRegisterExpenseJsonBuilder.Build();

request.Title = string.Empty;

_httpClient.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", _token);
```

O objetivo desse teste é verificar a resposta de validação HTTP 400.

Sem token, a requisição seria rejeitada pela autenticação/autorização, e o teste não exercitaria a regra de título obrigatório pretendida.

Essa distinção é essencial para diagnosticar falhas de integração:

- 401: a requisição não chegou ao comportamento de negócio esperado por falta de credencial aceitável.
- 400: no cenário estudado, a requisição autenticada chegou à validação da despesa e foi rejeitada.
- 201: cadastro concluído conforme o contrato HTTP.

## 27. Reutilizando CultureInlineDataTest

A aula 189 centralizou as quatro culturas suportadas em uma classe de dados reutilizável.

A reconstrução do teste emprega:

```csharp
[Theory]
[ClassData(typeof(CultureInlineDataTest))]
public async Task Error_Title_Empty(string cultureInfo)
```

As culturas estudadas anteriormente são:

| Cultura | Idioma |
|---|---|
| en | Inglês |
| fr | Francês |
| pt-BR | Português do Brasil |
| pt-PT | Português de Portugal |

O xUnit executa o cenário para cada conjunto de dados.

A gravação atual confirma quatro execuções e mostra o inglês durante o debug, mas não relê a lista completa ou os atributos; a reconstrução reutiliza a convenção já estabelecida na aula 189.

## 28. Authorization e Accept-Language têm finalidades diferentes

```csharp
_httpClient.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", _token);

_httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
    new StringWithQualityHeaderValue(cultureInfo));
```

| Header | Finalidade |
|---|---|
| Authorization | Transportar a credencial da identidade |
| Accept-Language | Comunicar a preferência de idioma |

O primeiro permite que o endpoint protegido autentique o usuário.

O segundo influencia a seleção da cultura da resposta conforme o middleware da aplicação.

Configurar o idioma não autentica a requisição.

Configurar a autenticação não determina automaticamente a cultura da mensagem.

O header Accept-Language é adicionado ao cliente conforme o padrão anterior. Se um mesmo cliente for reutilizado para culturas diferentes, é preciso evitar o acúmulo acidental de valores.

## 29. ResourceManager e a mensagem esperada

Para comparar a mensagem retornada com a cultura solicitada, reutiliza-se o padrão das aulas 188 e 190:

```csharp
var expectedMessage = ResourceErrorMessages.ResourceManager
    .GetString("TITLE_REQUIRED", new CultureInfo(cultureInfo));
```

A chave TITLE_REQUIRED segue o material da aula 80.

O argumento explícito CultureInfo garante que a expectativa seja recuperada de acordo com a cultura testada, em vez de depender somente da cultura padrão do processo de testes.

A resposta contém o array errorMessages.

É preciso verificar a quantidade e o conteúdo das mensagens.

O uso da mesma fonte de recursos no teste e na aplicação confirma a consistência da seleção de cultura, mas não comprova de forma independente a qualidade de cada tradução. O fallback de recursos pode mascarar traduções ausentes.

## 30. Error_Title_Empty consolidado

Reconstrução seguindo o padrão das aulas anteriores:

```csharp
[Theory]
[ClassData(typeof(CultureInlineDataTest))]
public async Task Error_Title_Empty(string cultureInfo)
{
    var request = RequestRegisterExpenseJsonBuilder.Build();

    request.Title = string.Empty;

    _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", _token);

    _httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
        new StringWithQualityHeaderValue(cultureInfo));

    var result = await _httpClient
        .PostAsJsonAsync(METHOD, request);

    result.StatusCode.Should().Be(HttpStatusCode.BadRequest);

    using var body = await result.Content.ReadAsStreamAsync();
    using var response = await JsonDocument.ParseAsync(body);

    var errors = response.RootElement
        .GetProperty("errorMessages")
        .EnumerateArray();

    var expectedMessage =
        ResourceErrorMessages.ResourceManager.GetString(
            "TITLE_REQUIRED",
            new CultureInfo(cultureInfo));

    errors.Should().HaveCount(1)
        .And.Contain(error =>
            error.GetString() == expectedMessage);
}
```

A transcrição confirma a configuração de token, idioma, status BadRequest e comparação da mensagem esperada. A forma específica de leitura JSON e a cadeia de assertions são reconstruídas com base nos testes anteriores.

O uso de using para JsonDocument e stream é uma decisão complementar de gerenciamento de recursos.

Uma verificação adicional de expectedMessage não nula pode tornar mais explícita uma falha de configuração de recursos.

## 31. Classe de testes: organização final

A estrutura da classe fica:

```text
RegisterExpenseTest
  |
  +-- IClassFixture<CustomWebApplicationFactory>
  +-- METHOD = "api/expenses"
  +-- _httpClient
  +-- _token
  |
  +-- Construtor
  |     +-- CreateClient()
  |     +-- GetToken()
  |
  +-- Success [Fact]
  |     +-- Authorization
  |     +-- POST
  |     +-- 201
  |     +-- title
  |
  +-- Error_Title_Empty [Theory]
        +-- ClassData de culturas
        +-- Title vazio
        +-- Authorization
        +-- Accept-Language
        +-- POST
        +-- 400
        +-- errorMessages
```

Imports pertinentes incluem System.Net, System.Net.Http.Headers, System.Net.Http.Json, System.Text.Json, System.Globalization, FluentAssertions e Xunit, além dos namespaces da solução.

A organização mantém a preparação repetitiva em builders e na fixture, mas ainda contém duplicação na configuração e no envio das requisições.

## 32. Resultados observados

| Execução | Resultado |
|---|---|
| Success antes do token | 401 em vez de 201; falha |
| Success após o token | 201 e título correspondente; aprovado |
| Error_Title_Empty, inglês | 400 e mensagem esperada; aprovado |
| Error_Title_Empty, demais culturas | Execuções relatadas como aprovadas |

O professor remove os breakpoints e confirma quatro casos de validação localizada em verde.

Somando um caso Success e quatro casos da Theory, a classe representa cinco casos de teste aprovados após a correção.

Não se trata de cinco métodos diferentes: há dois métodos de teste, um deles parametrizado.

Não foi informada a quantidade total de testes da suíte nem realizada uma medição de cobertura.

## 33. O que é testado com JWT real?

O JWT gerado pela factory percorre o pipeline de autenticação configurado da aplicação.

O cenário exercita, em conjunto:

- O cliente HTTP e o contrato da rota.
- A emissão do token pela implementação real utilizada na preparação.
- O processamento do Authorization pelo esquema JWT Bearer.
- A resolução da identidade e a consulta do usuário fictício.
- O fluxo de cadastro, mapeamento e persistência em memória.
- O contrato HTTP e a resposta JSON.
- A localização da mensagem de validação no cenário inválido.

O teste não realiza uma nova chamada ao endpoint de login e não valida todos os comportamentos desse endpoint.

Também não cobre, isoladamente, todos os caminhos possíveis de validação JWT, como token expirado, assinatura incorreta ou claims ausentes.

Um token aceito no cenário feliz não demonstra que tokens inválidos serão rejeitados em todos os cenários.

## 34. Complemento: testes de autenticação negativos

O 401 inicial foi uma falha do teste Success durante sua construção, não um novo teste automatizado permanente.

Um teste complementar poderia representar explicitamente a ausência de credencial:

```csharp
[Fact]
public async Task Error_Unauthenticated()
{
    var request = RequestRegisterExpenseJsonBuilder.Build();

    _httpClient.DefaultRequestHeaders.Authorization = null;

    var result = await _httpClient
        .PostAsJsonAsync(METHOD, request);

    result.StatusCode.Should().Be(
        HttpStatusCode.Unauthorized);
}
```

O exemplo pressupõe um cliente sem outras credenciais configuradas.

Outros cenários possíveis incluem token expirado, token com assinatura incompatível e acesso a endpoint com role insuficiente.

Para o ReportController da aula 195, um token válido de membro do time deve ser distinguido de um token inexistente: espera-se 403 no primeiro cenário e, normalmente, 401 no segundo.

O professor não acrescenta esses testes nesta gravação.

## 35. Complemento: duração e isolamento do JWT

A factory armazena um token emitido durante a inicialização.

Se a suíte demorar além de sua validade, a credencial pode expirar antes de uma execução posterior.

A duração configurada no ambiente Test precisa ser coerente com a estratégia de testes.

Para cenários específicos de expiração, é preferível controlar a configuração temporal ou gerar uma credencial apropriada ao cenário, sem desabilitar indiscriminadamente a validação de validade.

Além disso, chaves e contas de teste devem ser isoladas de ambientes reais. Não publicar tokens de produção, credenciais reais ou chaves secretas usadas por outros ambientes.

A aula não demonstra renovação de token nem alteração do tempo de validade.

## 36. Complemento: teste de propriedade e persistência

A assertion de título comprova parte do contrato HTTP, mas não verifica explicitamente o UserId da despesa armazenada.

Uma proteção adicional contra regressões poderia consultar o armazenamento de teste em um escopo apropriado e verificar que a despesa foi associada à conta autenticada.

É necessário identificar inequivocamente o registro criado, em vez de supor que qualquer despesa com o mesmo título pertence ao teste.

A fixture e a base em memória podem persistir entre casos da mesma classe, conforme a configuração.

Por isso, testes futuros de listagem e consulta precisam considerar:

- Dados exclusivos ou preparação isolada por cenário.
- Ausência de dependência de ordem entre testes.
- Verificação do proprietário correto.
- Limpeza ou reinicialização quando o contrato exigir.

O EF Core InMemory não aplica todas as restrições de um banco relacional. Testes em um MySQL dedicado e isolado podem complementar a validação de integridade referencial.

Essas estratégias não foram implementadas na aula.

## 37. Complemento: autenticação simulada versus JWT real

A documentação oficial de testes do ASP.NET Core também apresenta a possibilidade de substituir o AuthenticationHandler em um host de teste.

Essa abordagem pode ser útil quando o objetivo é testar uma política de autorização ou uma regra de negócio sem emitir tokens.

Entretanto, ela não exercita necessariamente o validador JWT real.

No CashFlow existe ainda uma particularidade: LoggedUser lê o token bruto por ITokenProvider. Substituir apenas o handler de autenticação poderia não fornecer a representação JWT esperada por esse serviço.

A escolha do professor de emitir um JWT real é coerente com a implementação existente.

Qualquer alternativa de simulação precisaria respeitar ou substituir também os componentes que dependem do token.

## 38. A repetição de código identificada pelo professor

Ao final, o professor observa que os testes já repetem:

```csharp
_httpClient.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", _token);

_httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
    new StringWithQualityHeaderValue(cultureInfo));

var result = await _httpClient.PostAsJsonAsync(METHOD, request);
```

Há repetição também nos testes de cadastro de usuários e login, especialmente na configuração de cultura e no envio de POST.

Com novos casos de uso de despesas, essa duplicação tende a crescer.

O objetivo anunciado para a próxima aula é melhorar a organização e centralizar operações repetitivas de requisições HTTP.

A refatoração ainda não foi realizada. Não se pode afirmar se o professor utilizará uma classe base, métodos de extensão, um wrapper de HttpClient ou outra estratégia.

Apenas o problema de manutenção e a intenção de solucioná-lo são confirmados.

## 39. Exercícios de revisão

1. Qual a diferença entre RegisterExpenseTest e RegisterExpenseUseCaseTest?
2. Qual a função de IClassFixture<CustomWebApplicationFactory>?
3. Por que a rota usada é api/expenses?
4. Qual foi o status da primeira execução de Success e por quê?
5. Qual a diferença entre Authorize e Unauthorized?
6. Qual o formato do header Authorization com Bearer?
7. Quais argumentos AuthenticationHeaderValue recebe?
8. Por que não incluir Bearer dentro da variável token?
9. Qual a diferença entre gerar diretamente o JWT e fazer login via HTTP?
10. Por que a geração direta não desativa a autenticação do endpoint?
11. Qual contrato é resolvido pelo GetRequiredService?
12. Por que Generate(_user) ocorre depois de StartDatabase?
13. Qual a finalidade de GetToken?
14. Por que CreateClient é chamado antes do getter?
15. O que Success verifica no status e no JSON?
16. Por que o teste de título vazio também precisa de token?
17. O que Accept-Language configura?
18. Como ClassData permite executar o cenário para quatro culturas?
19. O que HaveCount(1).And.Contain verifica?
20. Quantos métodos e casos de teste são demonstrados?
21. O 401 inicial se tornou um novo teste permanente?
22. Um título correto na resposta comprova a associação ao proprietário?
23. Por que BuildServiceProvider durante ConfigureServices merece cuidado?
24. O que o professor anuncia para a próxima aula?

## 40. Mapa mental e conclusão

```text
Testes HTTP de cadastro de despesas
  |
  +-- CustomWebApplicationFactory
  |     +-- StartDatabase -> usuário fictício persistido
  |     +-- DI -> IAccessTokenGenerator real
  |     +-- Generate(_user)
  |     +-- _token -> GetToken()
  |
  +-- RegisterExpenseTest
  |     +-- IClassFixture
  |     +-- CreateClient()
  |     +-- api/expenses
  |     +-- Authorization: Bearer JWT
  |
  +-- Success
  |     +-- inicialmente: sem token -> 401
  |     +-- corrigido: token válido -> 201
  |     +-- JSON title == request.Title
  |
  +-- Error_Title_Empty
  |     +-- autenticação válida
  |     +-- Title vazio
  |     +-- Accept-Language
  |     +-- 400 e mensagem localizada
  |     +-- quatro culturas
  |
  +-- Resultado: 5 casos aprovados após a correção
  |
  +-- Próxima aula: reduzir repetição nos testes HTTP
```

A principal novidade é usar um JWT real emitido para um usuário previamente preparado na factory, sem exigir uma chamada de login em cada teste de despesa.

A autenticação permanece ativa, e sua preparação é indispensável tanto para o caminho feliz quanto para os cenários de validação de entrada.

Os testes confirmam o contrato de resposta do cadastro e o erro localizado de título vazio. A verificação explícita do proprietário persistido e outros cenários de autenticação são complementos possíveis.

## Referências e continuidade

- [Aula 80 — TITLE_REQUIRED](80_Testes_de_erro_Validator_ContainSingle_Contain_e_ResourceErrorMessages.md)
- [Aula 164 — Gerador JWT](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md)
- [Aula 182 — HttpClient](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md)
- [Aula 186 — JsonDocument](186_Testes_de_Integracao_RegisterUserTest_JsonDocument_ParseAsync_RootElement_GetProperty_GetString_Assertions.md)
- [Aula 189 — ClassData](189_Testes_de_Integracao_ClassData_CultureInlineDataTest_IEnumerable_IEnumerator_Yield_Return.md)
- [Aula 190 — Seeding e login](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md)
- [Aula 192 — Extração de Bearer token](192_ITokenProvider_HttpContextTokenValue_IHttpContextAccessor_Authorization_Bearer_Range_Trim_DI.md)
- [Aula 195 — Roles no JWT](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md)
- [Aula 196 — Testes unitários de cadastro](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md)
- [Microsoft Learn — AuthenticationHeaderValue: construtores](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.headers.authenticationheadervalue.-ctor)
- [Microsoft Learn — Testes de integração no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests)
- [Microsoft Learn — Diretrizes de injeção de dependência](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection-guidelines)
- [Microsoft Learn — ASP0000: BuildServiceProvider em ConfigureServices](https://learn.microsoft.com/en-us/aspnet/core/diagnostics/asp0000)

As referências fundamentam os complementos sobre autenticação, cabeçalhos, testes e composição de dependências. Os resultados narrados são provenientes da transcrição; não foram reproduzidos independentemente.
