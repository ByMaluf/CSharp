# Aula 192 — Obtendo o JWT da requisição: ITokenProvider, IHttpContextAccessor, Bearer, Range e injeção de dependência

> **Objetivo:** completar a obtenção do token utilizado pelo serviço LoggedUser sem criar uma dependência de Infrastructure para API, compreender o acesso ao contexto HTTP por injeção de dependência e aprender a extrair uma substring por meio dos operadores de índice e intervalo do C#.
>
> **Pré-requisitos:** [Aula 71 — Middleware de cultura e requisição HTTP](71_Middleware_de_cultura_Accept-Language_CultureInfo_e_RequestDelegate.md), [Aula 95 — Scoped](95_Injecao_de_Dependencia_Scoped_AddScoped_e_escopo_da_requisicao.md), [Aula 99 — Registro de dependências](99_Registro_DI_AddScoped_interface_implementacao_e_metodo_extensao_AddInfrastructure.md), [Aula 164 — Geração de JWT](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md), [Aula 168 — Autenticação JWT](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md), [Aula 169 — Endpoints protegidos](169_Protecao_Endpoints_Authorize_Controller_Action_Bearer_Token_Postman_HTTP401.md) e [Aula 191 — LoggedUser](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 527 linhas, última fala iniciada em 17min17s, conferida diretamente no arquivo. O professor cria ITokenProvider em Domain, injeta o contrato em LoggedUser, implementa HttpContextTokenValue em API, utiliza IHttpContextAccessor para acessar Authorization, extrai o token com Range e Trim, e registra os três serviços necessários.
>
> **Fidelidade:** os termos fonéticos da transcrição são normalizados para ITokenProvider, TokenOnRequest, HttpContextTokenValue, IHttpContextAccessor, HttpContext, StringValues, Bearer e AddHttpContextAccessor. Os namespaces, campos e assinaturas de construtores são reconstruídos a partir da narração e das aulas anteriores. A aula termina com as implementações e os registros de DI escritos, mas sem demonstrar a execução completa de LoggedUser, a injeção no RegisterExpenseUseCase ou a correção do cadastro de despesas. A abertura do Swagger durante a explicação do prefixo Bearer não constitui um teste da implementação final. Os complementos sobre validação do header, identidade autenticada, lifetime e índices são identificados separadamente. Nenhum exemplo foi compilado ou executado independentemente.

## 1. Retomando o problema da aula 191

Na aula anterior, o cadastro de despesas falhou porque a entidade Expense possuía UserId igual a zero, sem registro correspondente em Users.

A solução proposta foi identificar o proprietário da despesa pela identidade autenticada e recuperar a entidade User por seu UserIdentifier.

O serviço LoggedUser já possuía a lógica para:

1. Interpretar o JWT.
2. Localizar a claim de identificação.
3. Converter seu valor para Guid.
4. Consultar Users pelo UserIdentifier.
5. Retornar a entidade correspondente.

Entretanto, faltava fornecer o token recebido na requisição.

A variável token da implementação anterior era apenas uma representação de um dado que ainda não estava disponível.

A aula 192 resolve essa parte da composição, preparando a comunicação entre API e Infrastructure por meio de uma abstração.

## 2. Qual camada recebe a requisição?

O projeto API constitui a fronteira HTTP da aplicação.

É nele que a requisição chega, seus headers são disponibilizados e o pipeline processa autenticação, autorização, middlewares e endpoints.

O projeto Infrastructure, por sua vez, contém a implementação de LoggedUser e o acesso ao CashFlowDbContext.

```text
API
  -> recebe a requisição
  -> tem acesso ao Authorization

Infrastructure
  -> implementa LoggedUser
  -> precisa do token para identificar o usuário
  -> acessa o banco de dados
```

O desafio é fornecer à implementação de Infrastructure uma informação proveniente da API sem exigir que Infrastructure conheça a classe concreta definida nela.

## 3. Por que não adicionar uma referência de Infrastructure para API?

O projeto API já é responsável pela composição das dependências e utiliza os serviços disponibilizados por Infrastructure.

Se Infrastructure também referenciar API, podemos criar uma dependência circular entre os projetos.

```text
API -> Infrastructure
 ^          |
 +----------+
```

Além da circularidade, isso acoplaria um serviço de identificação de usuários ao transporte HTTP específico da aplicação.

A solução do curso é inverter a dependência em relação ao detalhe de obtenção do token: ambos os projetos passam a depender de um contrato comum.

**Precisão:** não existe uma proibição universal de utilizar IHttpContextAccessor dentro de uma camada denominada Infrastructure. O professor adota uma separação arquitetural específica, mantendo os detalhes da requisição no projeto API. O importante é respeitar a direção de dependências da solução e evitar dependências concretas inadequadas.

## 4. Inversão de dependência e comunicação entre camadas

O contrato ficará em Domain. A API o implementará e Infrastructure o consumirá.

```text
API -----------------> Domain: ITokenProvider
 |                              ^
 |                              |
 +--> Infrastructure -----------+
       LoggedUser

API: HttpContextTokenValue implementa ITokenProvider
Infrastructure: LoggedUser recebe ITokenProvider
```

As referências de compilação apontam para a abstração compartilhada.

Em runtime, o contêiner injeta em LoggedUser uma instância de HttpContextTokenValue registrada na API.

O fato de um objeto implementado em API ser utilizado por Infrastructure durante a execução não exige uma referência de projeto de Infrastructure para API.

Essa é uma aplicação do princípio de inversão de dependência (DIP).

DI é o mecanismo usado para fornecer a implementação. DIP é o princípio de organizar dependências em torno de abstrações adequadas. São conceitos relacionados, mas não sinônimos.

## 5. Criando o contrato ITokenProvider

O professor cria uma interface no projeto Domain, dentro da estrutura Security/Tokens.

```csharp
public interface ITokenProvider
{
    string TokenOnRequest();
}
```

O contrato estabelece que uma implementação poderá fornecer o token associado à requisição atual.

A interface não contém dependências de:

- HttpContext.
- HttpRequest.
- IHttpContextAccessor.
- ASP.NET Core.
- DbContext.

Ela apenas declara a operação necessária ao consumidor.

O retorno string representa a credencial sem o prefixo Bearer.

O nome TokenOnRequest segue a escolha do professor. A transcrição não estabelece uma assinatura com CancellationToken, retorno nullable ou comportamento específico para ausência de credencial.

## 6. Injetando ITokenProvider em LoggedUser

Na aula anterior, LoggedUser recebia apenas CashFlowDbContext.

Agora o construtor passa a receber duas dependências:

```csharp
private readonly CashFlowDbContext _dbContext;
private readonly ITokenProvider _tokenProvider;

public LoggedUser(
    CashFlowDbContext dbContext,
    ITokenProvider tokenProvider)
{
    _dbContext = dbContext;
    _tokenProvider = tokenProvider;
}
```

O professor utiliza um construtor com bloco de instruções porque agora precisa atribuir dois campos.

A forma com readonly mantém as referências atribuíveis no construtor, sem permitir sua reatribuição arbitrária em outros métodos da classe.

O campo _tokenProvider armazena uma referência ao serviço, não o texto de um JWT específico.

O token deve ser recuperado no momento da operação, no contexto da requisição pertinente.

## 7. Substituindo o marcador de token

A pendência da aula 191 passa a ser atendida pela chamada:

```csharp
var token = _tokenProvider.TokenOnRequest();
```

LoggedUser não precisa saber se o valor veio de Authorization, de uma implementação de teste ou de outro mecanismo que respeite o contrato.

A operação de interpretação do JWT permanece essencialmente a mesma:

```csharp
var tokenHandler = new JwtSecurityTokenHandler();
var jwtToken = tokenHandler.ReadJwtToken(token);
```

A responsabilidade de localizar a entidade permanece em Infrastructure.

A responsabilidade de obter a credencial da requisição passa para a implementação do contrato em API.

## 8. Criando HttpContextTokenValue na API

O professor prepara uma pasta Token no projeto API e cria a classe HttpContextTokenValue.

Estrutura lógica reconstruída:

```text
CashFlow.Domain/
    Security/
        Tokens/
            ITokenProvider.cs

CashFlow.Infrastructure/
    Services/
        LoggedUser/
            LoggedUser.cs
    DependencyInjectionExtension.cs

CashFlow.API/
    Token/
        HttpContextTokenValue.cs
    Program.cs
```

A implementação declara:

```csharp
public class HttpContextTokenValue : ITokenProvider
{
    public string TokenOnRequest()
    {
        // Recuperar o token da requisição.
        throw new NotImplementedException();
    }
}
```

Esse esqueleto é ilustrativo. A implementação final substitui a exceção pela leitura do header.

O modificador da classe concreta e o namespace exato não são confirmados literalmente na narração.

## 9. HttpContext: contexto de uma requisição

HttpContext é uma abstração do ASP.NET Core que disponibiliza informações associadas ao processamento de uma requisição HTTP.

Exemplos de propriedades:

| Propriedade | Responsabilidade |
|---|---|
| Request | Informações da requisição recebida |
| Response | Informações e recursos da resposta |
| User | ClaimsPrincipal associado à identidade da requisição |
| RequestServices | Provedor de serviços do escopo da requisição |
| Items | Dados adicionais associados ao contexto |

A aula utiliza Request para acessar os headers.

O HttpContext não é o próprio token, nem o próprio usuário persistido.

Ele contém o contexto no qual esses dados podem ser recuperados.

## 10. IHttpContextAccessor

Nem todas as classes possuem uma propriedade HttpContext diretamente disponível, como ocorre em determinados tipos de controllers e middlewares.

O professor utiliza a interface IHttpContextAccessor para acessar o contexto HTTP atual a partir de um serviço.

```csharp
private readonly IHttpContextAccessor _contextAccessor;

public HttpContextTokenValue(
    IHttpContextAccessor contextAccessor)
{
    _contextAccessor = contextAccessor;
}
```

O namespace da interface é Microsoft.AspNetCore.Http.

O accessor expõe uma propriedade HttpContext que pode retornar o contexto atual ou null quando não existe um contexto disponível.

A classe mantém uma referência ao accessor, não uma cópia permanente de HttpContext obtida no construtor.

Essa diferença é importante para respeitar o ciclo de vida da requisição.

## 11. Contexto HTTP e execução assíncrona

**Complemento técnico.**

A implementação padrão de IHttpContextAccessor utiliza estado ambiente associado ao contexto de execução assíncrona, por meio de AsyncLocal.

Isso permite acessar o contexto em serviços chamados ao longo do processamento da requisição.

Entretanto:

- HttpContext não é thread-safe.
- Não deve ser capturado para uso arbitrário após o término da requisição.
- Pode estar indisponível em tarefas de background, inicialização do host ou testes que não criem contexto HTTP.
- Não é um mecanismo de sessão persistente entre requisições.

O método TokenOnRequest deve ser chamado enquanto existir um contexto pertinente, conforme o contrato do curso.

## 12. Acessando o header Authorization

O professor utiliza a sequência:

```csharp
var authorization = _contextAccessor.HttpContext!
    .Request.Headers.Authorization.ToString();
```

Cada parte representa uma etapa:

| Expressão | Resultado |
|---|---|
| _contextAccessor | Serviço que disponibiliza o contexto atual |
| HttpContext | Contexto HTTP |
| Request | Requisição recebida |
| Headers | Coleção de cabeçalhos |
| Authorization | Valor associado ao header Authorization |
| ToString() | Representação textual do valor |

A propriedade Authorization disponibiliza um StringValues. Após ToString, a variável authorization é string.

A aula pretende utilizar o token já enviado pelo cliente no header da requisição protegida.

## 13. StringValues não é simplesmente string

StringValues, do namespace Microsoft.Extensions.Primitives, é uma struct utilizada para representar zero, um ou múltiplos valores textuais.

Cabeçalhos HTTP podem possuir múltiplos valores, conforme sua semântica.

A chamada:

```csharp
var authorization = request.Headers.Authorization.ToString();
```

converte a representação para uma string. Quando há múltiplos valores, a representação textual pode reuni-los com vírgulas.

Isso não significa que múltiplas credenciais Authorization devam ser aceitas. O contrato de autenticação precisa determinar quais valores são válidos.

No cenário normal do curso, espera-se um único header contendo uma credencial Bearer.

Se o header estiver ausente, a representação textual normalmente será vazia. Isso não é um JWT válido.

## 14. O operador null-forgiving aplicado a HttpContext

O professor encontra um aviso de nulabilidade na propriedade HttpContext e utiliza:

```csharp
_contextAccessor.HttpContext!
```

A justificativa é que TokenOnRequest será chamado em um cenário no qual existe uma requisição HTTP.

O operador ! indica ao compilador que o valor deve ser tratado como não nulo para fins da análise estática.

**Precisão:** ele não verifica o valor em runtime nem cria um contexto HTTP.

Se HttpContext estiver realmente nulo, o acesso a Request poderá lançar NullReferenceException.

A expectativa de contexto existente é uma precondição do método, não uma garantia estabelecida pelo operador.

Uma alternativa complementar seria verificar explicitamente o contexto e produzir uma falha coerente com o contrato da aplicação.

```csharp
var context = _contextAccessor.HttpContext
    ?? throw new InvalidOperationException(
        "Não há contexto HTTP disponível.");
```

Esse exemplo não foi implementado pelo professor nesta aula.

## 15. Formato do Authorization Bearer

O professor abre o Swagger para relembrar o formato utilizado no projeto:

```http
Authorization: Bearer ABC123
```

ABC123 é apenas um marcador ilustrativo, não um JWT válido.

O valor completo do header possui duas partes:

```text
Bearer ABC123
|      |
|      +-- credencial
+--------- esquema de autenticação
```

O espaço separa o esquema da credencial.

ReadJwtToken espera a representação compacta do JWT, sem o prefixo textual Bearer.

Retornar diretamente authorization forneceria também o esquema e o separador.

A função TokenOnRequest precisa extrair somente a credencial.

**Complemento:** a necessidade de digitar manualmente Bearer na janela Authorize depende da configuração de segurança do OpenAPI/Swagger. Em uma configuração HTTP bearer, a interface pode acrescentar o prefixo automaticamente. O comportamento HTTP esperado continua sendo o envio de Authorization no formato apropriado.

## 16. Strings e índices em C#

O professor explica que podemos acessar uma posição de uma string por meio de colchetes.

```csharp
string authorization = "Bearer ABC123";
char character = authorization[7];
```

O resultado de authorization[7] é o caractere A.

A contagem de índices começa em zero.

| Índice | Conteúdo |
|---|---|
| 0 | B |
| 1 | e |
| 2 | a |
| 3 | r |
| 4 | e |
| 5 | r |
| 6 | espaço |
| 7 | A |
| 8 | B |
| 9 | C |
| 10 | 1 |
| 11 | 2 |
| 12 | 3 |

**Precisão:** string não é um char[] mutável. System.String é um tipo por referência imutável que disponibiliza acesso indexado a unidades de código UTF-16 do tipo char.

Para os caracteres ASCII do prefixo Bearer, a contagem coincide com a quantidade de caracteres visíveis. Em textos Unicode, um símbolo visual pode utilizar mais de uma unidade UTF-16.

## 17. Por que "Bearer ".Length retorna 7?

A palavra Bearer contém seis caracteres ASCII.

O literal utilizado pelo professor inclui um espaço ao final:

```csharp
"Bearer ".Length // 7
```

Por isso, a posição inicial da credencial é 7 quando o header segue exatamente esse formato.

```csharp
var character = authorization["Bearer ".Length];
```

Nesse caso, character é char, não string.

O código utiliza o comprimento do prefixo em vez de escrever diretamente o número 7. Isso explicita a origem do deslocamento.

Ainda assim, calcular o comprimento não verifica se o header realmente começa com esse prefixo.

## 18. Operador de intervalo Range (..)

A sintaxe introduzida no C# 8 permite selecionar um intervalo de uma sequência compatível.

O professor modifica o acesso ao índice acrescentando dois pontos finais:

```csharp
var token = authorization["Bearer ".Length..];
```

Agora o resultado é string.

O operador .. representa um intervalo que possui início inclusivo e fim exclusivo.

Quando o fim é omitido, o intervalo vai até o final da sequência.

```text
Bearer ABC123
0123456789012
       ^----- até o final
```

O início é o índice 7, portanto o resultado é ABC123.

Não se trata de uma conversão de char para string. A expressão seleciona uma faixa de posições, em vez de uma posição única.

## 19. Índice único versus intervalo

Considerando authorization igual a "Bearer ABC123":

| Expressão | Tipo | Resultado |
|---|---|---|
| authorization[7] | char | 'A' |
| authorization[7..] | string | "ABC123" |
| authorization[..7] | string | "Bearer " |
| authorization[7..10] | string | "ABC" |
| authorization[..] | string | "Bearer ABC123" |

Os limites de um intervalo são semiabertos: [início, fim).

Na expressão [..7], o início omitido equivale a zero e o índice 7 não está incluído.

Assim, o resultado contém os índices 0 a 6, incluindo o espaço após Bearer.

Na expressão [7..10], os índices selecionados são 7, 8 e 9, sem incluir 10.

## 20. System.Index, System.Range e o operador ^

**Aprofundamento complementar.**

A linguagem C# oferece System.Index para representar índices a partir do início ou do fim e System.Range para representar intervalos.

```csharp
Index start = 7;
Range range = start..;

var token = authorization[range];
```

Também existe o operador ^, usado para expressar uma posição a partir do final da sequência.

Exemplos com "Bearer ABC123":

| Expressão | Resultado |
|---|---|
| authorization[^1] | '3' |
| authorization[^3..] | "123" |
| authorization[7..^1] | "ABC12" |
| authorization[..^1] | "Bearer ABC12" |

^1 corresponde ao último elemento. ^0 corresponde à posição imediatamente após o último elemento, podendo ser utilizada como limite exclusivo de um intervalo, mas não como índice de um caractere existente.

A aula não utiliza ^ na implementação. O conceito é acrescentado para consolidar o funcionamento de índices e intervalos.

## 21. Trim: removendo espaços nas extremidades

A implementação termina com:

```csharp
return authorization["Bearer ".Length..].Trim();
```

Trim remove os caracteres de espaço em branco das extremidades da string, de acordo com as regras de whitespace do .NET.

Exemplos:

| Entrada | Resultado de Trim() |
|---|---|
| "  ABC123  " | "ABC123" |
| "ABC123 " | "ABC123" |
| "ABC123" | "ABC123" |
| "ABC 123" | "ABC 123" |

Trim não remove automaticamente espaços internos.

Também não verifica se a string é um JWT válido.

Como strings são imutáveis, a chamada retorna a representação resultante e não modifica a string original.

## 22. Range versus Substring

**Complemento técnico.**

A operação de extração também pode ser expressa por Substring:

```csharp
var token = authorization
    .Substring("Bearer ".Length)
    .Trim();
```

Para uma string com o prefixo esperado e comprimento suficiente, essa expressão possui o mesmo resultado funcional da versão com Range.

```csharp
var token = authorization["Bearer ".Length..].Trim();
```

A vantagem didática de Range é expressar diretamente o intervalo desejado.

Não se deve afirmar que a versão com Range evita alocação de memória em strings: o recorte geralmente produz uma nova string quando necessário. Span e ReadOnlySpan possuem características diferentes, mas não fazem parte desta implementação.

## 23. Implementação consolidada de HttpContextTokenValue

Reconstrução do código apresentado pelo professor:

```csharp
using Microsoft.AspNetCore.Http;
// Importar o namespace de ITokenProvider.

public class HttpContextTokenValue : ITokenProvider
{
    private readonly IHttpContextAccessor _contextAccessor;

    public HttpContextTokenValue(
        IHttpContextAccessor contextAccessor)
    {
        _contextAccessor = contextAccessor;
    }

    public string TokenOnRequest()
    {
        var authorization = _contextAccessor.HttpContext!
            .Request.Headers.Authorization.ToString();

        return authorization["Bearer ".Length..].Trim();
    }
}
```

Esse é o código principal do curso, preservando suas precondições.

Ele assume que existe um contexto HTTP e que Authorization contém uma credencial no formato Bearer esperado.

Não há validação explícita de prefixo, presença de credencial ou formato de JWT nessa função.

## 24. Limitações da extração por posição fixa

**Complemento técnico e de segurança.**

A expressão de intervalo remove os primeiros sete caracteres, independentemente de quais sejam esses caracteres.

| Header recebido | Resultado possível do código ensinado |
|---|---|
| "Bearer ABC123" | "ABC123" |
| "Bearer   ABC123  " | "ABC123" após Trim |
| "Bearer " | String vazia |
| "" | Exceção por intervalo inválido |
| "Basic ABC123" | "BC123", embora o esquema seja incorreto |
| "bearer ABC123" | "ABC123", pois o código não verifica o prefixo |

O exemplo Basic evidencia que o cálculo do comprimento não constitui validação de esquema.

A ausência de contexto também pode provocar uma exceção antes da extração.

Um endpoint protegido pelo esquema JWT Bearer reduz a possibilidade de atingir esse serviço com uma credencial inadequada, mas o próprio contrato ITokenProvider não impõe tal precondição em tempo de compilação.

Essas situações não foram testadas na gravação.

## 25. Alternativa: interpretar o header de autenticação

Uma implementação complementar pode utilizar AuthenticationHeaderValue.TryParse:

```csharp
using System.Net.Http.Headers;

public string TokenOnRequest()
{
    var context = _contextAccessor.HttpContext
        ?? throw new InvalidOperationException(
            "Contexto HTTP indisponível.");

    var header = context.Request.Headers.Authorization;

    if (header.Count != 1 ||
        !AuthenticationHeaderValue.TryParse(
            header.ToString(), out var parsed) ||
        !string.Equals(
            parsed.Scheme, "Bearer",
            StringComparison.OrdinalIgnoreCase) ||
        string.IsNullOrWhiteSpace(parsed.Parameter))
    {
        throw new InvalidOperationException(
            "Credencial Bearer ausente ou inválida.");
    }

    return parsed.Parameter!;
}
```

Essa alternativa verifica a presença de um valor, interpreta o esquema e exige uma credencial preenchida.

O exemplo não valida assinatura, expiração ou claims do JWT. A exceção utilizada é ilustrativa: uma aplicação deve mapear falhas de autenticação ao contrato adequado, em vez de expor erros internos ou transformar toda falha em HTTP 500.

O professor não implementa essa variante. Ela é um complemento para mostrar a diferença entre recortar uma string e interpretar um header.

## 26. Registrando ILoggedUser em Infrastructure

A implementação de LoggedUser precisa ser disponibilizada ao contêiner de DI.

O professor acrescenta, em DependencyInjectionExtension, o registro:

```csharp
services.AddScoped<ILoggedUser, LoggedUser>();
```

A primeira parte informa o tipo de serviço solicitado pelos consumidores.

A segunda informa a implementação concreta.

O contêiner poderá criar LoggedUser quando algum componente solicitar ILoggedUser, desde que suas dependências também estejam registradas.

O professor escolhe colocar essa linha diretamente na função de configuração existente, sem criar outro método auxiliar apenas para um registro.

O DbContext permanece registrado conforme o ambiente, inclusive com a configuração InMemory dos testes.

## 27. Registrando ITokenProvider no Program.cs

Como HttpContextTokenValue pertence ao projeto API, o professor realiza o registro nesse projeto:

```csharp
builder.Services.AddScoped<ITokenProvider, HttpContextTokenValue>();
```

O registro deve ser realizado antes de builder.Build(), enquanto a coleção de serviços está sendo configurada.

Infrastructure não precisa importar o namespace da classe concreta HttpContextTokenValue.

O contêiner final do host conhece tanto os serviços registrados pela Infrastructure quanto aqueles registrados pela API.

## 28. AddHttpContextAccessor

Registrar HttpContextTokenValue não é suficiente se o contêiner não souber como fornecer IHttpContextAccessor.

O professor acrescenta:

```csharp
builder.Services.AddHttpContextAccessor();
```

Essa extensão registra o serviço padrão de acesso ao contexto HTTP quando ainda não existe registro apropriado.

**Correção conceitual:** não se trata de conceder uma permissão de segurança à API ou desbloquear os headers. O método disponibiliza a dependência necessária para que o contêiner consiga resolver IHttpContextAccessor.

Na implementação padrão, o accessor é registrado como singleton e obtém o contexto associado ao fluxo de execução corrente, em vez de armazenar permanentemente uma única requisição.

Isso é compatível com os serviços scoped que o consomem.

## 29. Scoped e a composição dos serviços

| Serviço | Registro na estratégia do curso |
|---|---|
| CashFlowDbContext | Scoped por padrão em AddDbContext |
| ILoggedUser / LoggedUser | Scoped |
| ITokenProvider / HttpContextTokenValue | Scoped |
| IHttpContextAccessor | Singleton padrão por AddHttpContextAccessor |

Scoped significa que, para um mesmo escopo, o contêiner normalmente reutiliza a instância daquele serviço.

Na API, o processamento de uma requisição possui um escopo próprio.

Um serviço scoped pode depender de um singleton, como o accessor padrão. O contrário requer cuidado: um singleton não deve capturar diretamente uma dependência scoped como DbContext.

Os campos readonly das classes não alteram seus lifetimes.

## 30. Grafo de resolução da injeção de dependência

```text
Consumidor de ILoggedUser (etapa futura)
    |
    v
LoggedUser [scoped]
    |
    +-- CashFlowDbContext [scoped]
    |
    +-- ITokenProvider
            |
            v
        HttpContextTokenValue [scoped]
            |
            +-- IHttpContextAccessor
                    |
                    v
                HttpContext da requisição atual
```

Quando o contêiner resolve LoggedUser, ele identifica as dependências do construtor e utiliza seus registros para criar a árvore de objetos.

Se faltar o registro de ITokenProvider ou de IHttpContextAccessor, a resolução pode falhar com uma exceção de DI.

O momento da falha depende da configuração de validação dos serviços e de quando o serviço for solicitado.

A existência dos registros não cria por si só um HttpContext. O acesso efetivo ao contexto ainda depende do fluxo de requisição.

## 31. LoggedUser consolidado após a refatoração

Reconstrução combinando a aula 191 com a nova dependência:

```csharp
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

// Importar os namespaces de User, ILoggedUser,
// ITokenProvider e CashFlowDbContext.

public class LoggedUser : ILoggedUser
{
    private readonly CashFlowDbContext _dbContext;
    private readonly ITokenProvider _tokenProvider;

    public LoggedUser(
        CashFlowDbContext dbContext,
        ITokenProvider tokenProvider)
    {
        _dbContext = dbContext;
        _tokenProvider = tokenProvider;
    }

    public async Task<User> Get()
    {
        var token = _tokenProvider.TokenOnRequest();

        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(token);

        var identifier = jwtToken.Claims
            .First(claim => claim.Type == ClaimTypes.Sid)
            .Value;

        var userIdentifier = Guid.Parse(identifier);

        return await _dbContext.Users
            .AsNoTracking()
            .FirstAsync(user =>
                user.UserIdentifier == userIdentifier);
    }
}
```

A diferença fundamental em relação à aula anterior é a obtenção do token por ITokenProvider.

O mapeamento de claims, a presença do identificador e a existência do usuário ainda precisam ser confirmados no fluxo real. O código não foi compilado independentemente.

## 32. Leitura do token versus identidade autenticada

O código continua utilizando ReadJwtToken.

Como estudado na aula 191, essa operação interpreta o JWT sem validar sua assinatura ou estabelecer confiança na identidade.

A extração por TokenOnRequest também não realiza autenticação.

O projeto depende do pipeline JWT Bearer configurado anteriormente para validar a credencial antes de permitir o acesso ao endpoint protegido.

**Complemento arquitetural:** outra estratégia é recuperar a claim do ClaimsPrincipal já autenticado em HttpContext.User, encapsulando o acesso em um contrato de identidade corrente. Essa abordagem evita analisar novamente a representação textual do JWT e reduz a possibilidade de divergência entre o token autenticado e o token interpretado.

É preciso respeitar a configuração de esquemas, o mapeamento dos nomes das claims e a validação da identidade.

A aula não altera a estratégia de ReadJwtToken.

## 33. Testabilidade da abstração

**Complemento.**

A criação de ITokenProvider permite fornecer uma implementação de teste sem depender diretamente da requisição HTTP na lógica de LoggedUser.

Exemplo conceitual com Moq:

```csharp
var tokenProvider = new Mock<ITokenProvider>();

tokenProvider
    .Setup(provider => provider.TokenOnRequest())
    .Returns(tokenDeTeste);
```

tokenDeTeste representa um valor preparado pela suíte para o cenário pretendido.

Esse mock não comprova que o token é autêntico nem testa o processamento real do header. Em um teste HTTP de integração, é possível utilizar a implementação concreta e enviar uma credencial de teste pelo header Authorization.

A aula não cria testes novos para ITokenProvider ou LoggedUser. O exemplo demonstra apenas uma consequência da separação por contrato.

## 34. Fluxo completo pretendido

```text
Requisição HTTP com Authorization: Bearer <JWT>
       |
       v
Autenticação JWT Bearer e autorização
       |
       v
Consumidor de ILoggedUser (a implementar no Use Case)
       |
       v
LoggedUser.Get()
       |
       +--> ITokenProvider.TokenOnRequest()
       |       |
       |       v
       |   HttpContextTokenValue
       |       |
       |       v
       |   HttpContext.Request.Headers.Authorization
       |       |
       |       v
       |   Range + Trim -> JWT sem prefixo
       |
       +--> ReadJwtToken -> claim -> Guid
       |
       +--> DbContext.Users -> entidade User
       |
       v
Futura associação Expense.UserId = User.Id
```

A arquitetura permite obter o token sem que Infrastructure referencie diretamente a API.

A última associação permanece uma etapa futura, não uma operação demonstrada nesta aula.

## 35. Situação ao final da aula

| Etapa | Situação |
|---|---|
| Interface ITokenProvider em Domain | Criada |
| Injeção de ITokenProvider em LoggedUser | Implementada |
| TokenOnRequest em HttpContextTokenValue | Implementado |
| Injeção de IHttpContextAccessor | Implementada |
| Extração do Authorization por Range e Trim | Implementada |
| Registro de ILoggedUser | Adicionado |
| Registro de ITokenProvider | Adicionado |
| AddHttpContextAccessor | Adicionado |
| Execução completa e depuração de LoggedUser | Pendente |
| Injeção no RegisterExpenseUseCase | Não demonstrada |
| Atribuição definitiva de UserId | Pendente |
| Confirmação do cadastro bem-sucedido | Pendente |

O professor encerra a gravação afirmando que as implementações necessárias estão preparadas e anuncia a execução passo a passo para a próxima aula.

Não existe confirmação de que a violação de foreign key tenha sido corrigida no fluxo HTTP.

## 36. Exercícios de revisão

1. Por que Infrastructure não deve referenciar API na organização adotada pelo curso?
2. Qual é a finalidade de ITokenProvider?
3. Em qual projeto ficam o contrato e sua implementação?
4. Por que utilizar DI não exige uma referência de Infrastructure para a classe concreta da API?
5. O que IHttpContextAccessor disponibiliza?
6. Qual a diferença entre HttpContext e HttpRequest?
7. Qual o tipo retornado por Headers.Authorization antes de ToString?
8. O operador null-forgiving garante contexto não nulo em runtime?
9. Qual é o formato esperado do header Authorization?
10. Por que não fornecer diretamente o valor completo do header a ReadJwtToken?
11. Qual o comprimento de "Bearer "?
12. Qual a diferença entre authorization[7] e authorization[7..]?
13. O índice final de um Range é inclusivo ou exclusivo?
14. Qual o resultado de "Bearer ABC123"[..7]?
15. O que Trim remove?
16. Extrair sete caracteres valida o esquema Bearer?
17. Para que serve AddScoped<ILoggedUser, LoggedUser>()?
18. Por que ITokenProvider é registrado na API?
19. Qual a finalidade de AddHttpContextAccessor?
20. O registro do accessor garante que exista uma requisição ativa?
21. Ler o JWT comprova sua autenticidade?
22. A aula demonstra o cadastro de despesa bem-sucedido após a implementação?

## 37. Mapa mental e conclusão

```text
Obtenção do token da requisição
  |
  +-- Domain
  |     +-- ITokenProvider
  |           +-- string TokenOnRequest()
  |
  +-- API
  |     +-- HttpContextTokenValue
  |     +-- IHttpContextAccessor
  |     +-- HttpContext.Request.Headers.Authorization
  |     +-- StringValues.ToString()
  |     +-- "Bearer ".Length = 7
  |     +-- [7..] -> Range
  |     +-- Trim()
  |
  +-- Infrastructure
  |     +-- LoggedUser
  |     +-- injeta ITokenProvider e DbContext
  |     +-- ReadJwtToken
  |     +-- claim -> Guid -> User
  |
  +-- DI
  |     +-- AddScoped<ILoggedUser, LoggedUser>()
  |     +-- AddScoped<ITokenProvider, HttpContextTokenValue>()
  |     +-- AddHttpContextAccessor()
  |
  +-- Pendências
        +-- executar e depurar o fluxo
        +-- associar a despesa ao usuário autenticado
```

O principal avanço arquitetural é utilizar uma abstração para obter a credencial da requisição, evitando uma referência direta de Infrastructure para API.

O principal conceito de linguagem é distinguir o acesso a um elemento, que retorna char, do acesso a um intervalo, que retorna string neste caso. O início de Range é inclusivo e o fim exclusivo.

A implementação do curso utiliza as precondições do endpoint protegido. Para outros contextos, é necessário tratar ausência de contexto, formato do header e confiança na identidade.

O cadastro de despesas ainda não foi validado após essa alteração.

## Referências e continuidade

- [Aula 95 — Scoped](95_Injecao_de_Dependencia_Scoped_AddScoped_e_escopo_da_requisicao.md)
- [Aula 99 — Registro de dependências](99_Registro_DI_AddScoped_interface_implementacao_e_metodo_extensao_AddInfrastructure.md)
- [Aula 168 — Autenticação JWT Bearer](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md)
- [Aula 191 — Identificação do usuário logado](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md)
- [Microsoft Learn — Acessar HttpContext no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/http-context)
- [Microsoft Learn — Uso de HttpContext e cuidados com o accessor](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/use-http-context)
- [Microsoft Learn — Índices e intervalos em C#](https://learn.microsoft.com/pt-br/dotnet/csharp/tutorials/ranges-indexes)
- [Microsoft Learn — Especificação de Index e Range](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/ranges)
- [Microsoft Learn — AuthenticationHeaderValue](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.headers.authenticationheadervalue)
- [Microsoft Learn — Configuração JWT Bearer](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication)
- [Microsoft Learn — JwtSecurityTokenHandler.ReadJwtToken](https://learn.microsoft.com/en-us/dotnet/api/system.identitymodel.tokens.jwt.jwtsecuritytokenhandler.readjwttoken)
- [Microsoft Learn — Injeção de dependência no .NET](https://learn.microsoft.com/pt-br/dotnet/core/extensions/dependency-injection)

As referências externas fundamentam os complementos técnicos e não substituem a transcrição. A implementação final e sua execução serão acompanhadas nas próximas aulas.
