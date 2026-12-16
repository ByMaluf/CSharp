# Aula 206 — Recuperação do perfil do usuário: GET, Authorize, ILoggedUser, ResponseUserProfileJson, AutoMapper, DI e segurança da resposta

> **Objetivo:** iniciar a conclusão do fluxo de gerenciamento da conta do CashFlow, criando um endpoint autenticado capaz de recuperar exclusivamente o perfil do usuário logado. Compreender o papel de Authorize, o reaproveitamento de ILoggedUser, a injeção de dependência, o mapeamento de entidade para DTO e a exposição mínima de informações na API.
>
> **Pré-requisitos:** [Aula 153 — Entidade User e roles](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md), [Aula 156 — Cadastro e caso de uso de usuário](156_Cadastro_User_RegisterUserUseCase_FluentValidation_Generics_PropertyValidator_SetValidator.md), [Aula 158 — BCrypt e segurança de senhas](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md), [Aula 168 — Autenticação JWT](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md), [Aula 191 — ILoggedUser e identificação por claim](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md), [Aula 192 — ITokenProvider e HttpContext](192_ITokenProvider_HttpContextTokenValue_IHttpContextAccessor_Authorization_Bearer_Range_Trim_DI.md), [Aula 193 — Autorização por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md) e [Aula 205 — Conclusão dos testes das despesas](205_Testes_Relatorios_PDF_Excel_Byte_Array_DateOnly_Formato_Y_ContentType_HTTP403_NullForgiving_Fixtures.md).
>
> **Fonte:** transcrição textual fornecida pelo aluno na conversa, do início até a última fala iniciada em 6min36s. O professor cria a action GetProfile, aplica Authorize apenas ao endpoint de perfil, define um DTO com nome e e-mail, cria o caso de uso que recupera ILoggedUser e mapeia a entidade com AutoMapper, registra a interface no contêiner de DI e demonstra o resultado HTTP 200 no Swagger.
>
> **Fidelidade:** os exemplos foram reconstruídos a partir da narração e das convenções anteriores. O nome ResponseUserProfileJson é confirmado; GetProfile, ILoggedUser, IMapper e CreateMap<User, ResponseUserProfileJson> correspondem à explicação. Os nomes IGetUserProfileUseCase e GetUserProfileUseCase, a assinatura do construtor, o lifetime Scoped, os namespaces e a inicialização das propriedades são representativos. A URL GET /api/user segue a rota base da aula 156 e a action GET sem segmento adicional verbalizado; se o código real declarar um segmento, deve-se usar a rota efetiva. A aplicação devolve apenas nome e e-mail. Os exemplos de 401, 403, revogação de tokens, autorização por recurso, cache e testes automatizados são complementos técnicos. Nenhum código foi compilado ou executado independentemente. A gravação apresenta um teste manual de sucesso no Swagger; não apresenta novos testes unitários ou de integração. A última contagem demonstrada permanece 91/91 testes na aula 205.

## 1. Do fluxo de despesas ao fluxo de usuários

Após finalizar os endpoints e os testes do fluxo de despesas, o professor inicia a expansão das funcionalidades de gerenciamento de conta.

| Fluxo de usuário | Situação no início desta aula |
|---|---|
| Cadastro | Já implementado |
| Login | Já implementado |
| Recuperação do perfil | Implementado nesta aula |
| Atualização do perfil | Etapa futura |
| Exclusão da conta | Etapa futura |

O objetivo é disponibilizar um conjunto de operações para que cada usuário gerencie a própria conta.

Nesta aula, o escopo é somente leitura: recuperar as informações do perfil atual.

## 2. Qual perfil a API deve recuperar?

Existem dois contratos diferentes que uma aplicação poderia oferecer:

| Contrato | Finalidade |
|---|---|
| Recuperar o próprio perfil | O servidor determina a conta por meio da identidade autenticada |
| Recuperar o perfil de outro usuário | O servidor recebe um identificador e precisa aplicar regras específicas de acesso e visibilidade |

O CashFlow escolhe o primeiro comportamento.

O usuário deverá visualizar as próprias informações. Não há, neste endpoint, a funcionalidade de pesquisar ou visualizar perfis alheios.

A consequência importante é que o cliente não precisa enviar um UserId na rota, no corpo ou na query string.

## 3. Contrato HTTP do endpoint

Exemplo de requisição:

```http
GET /api/user HTTP/1.1
Authorization: Bearer <token-válido>
Accept: application/json
```

Exemplo de resposta:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "name": "Usuário de teste",
  "email": "usuario@example.com"
}
```

Os dados são fictícios. A gravação não é utilizada para reproduzir informações pessoais ou tokens.

O corpo possui somente dois campos:

- nome;
- e-mail.

A requisição não tem um DTO de entrada: não há dados de negócio adicionais a receber para identificar a conta.

O token continua sendo necessário para autenticar a requisição.

## 4. Por que utilizar GET?

O endpoint consulta informações existentes, sem solicitar uma alteração do estado do perfil.

O verbo GET representa a recuperação de uma representação do recurso.

Ele é semanticamente seguro e idempotente quanto ao efeito pretendido da operação. Isso não significa que as respostas sejam imutáveis: se o usuário alterar seu nome posteriormente, outra consulta GET pode devolver dados diferentes.

Registrar logs ou métricas de acesso também não transforma, por si só, uma leitura em uma operação de atualização do recurso.

## 5. Novo método GetProfile em UserController

A implementação representativa segue o padrão de controllers adotado anteriormente:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// Importar a interface do caso de uso e o DTO
// conforme os namespaces da solução.

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    // Endpoint de cadastro já implementado.

    [HttpGet]
    [Authorize]
    [ProducesResponseType(
        typeof(ResponseUserProfileJson),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProfile(
        [FromServices] IGetUserProfileUseCase useCase)
    {
        var response = await useCase.Execute();

        return Ok(response);
    }
}
```

A rota base api/[controller], com UserController, corresponde à convenção api/user.

Se houver uma rota herdada de um controller base na implementação real, não é necessário duplicar a declaração de rota na classe derivada.

O GetProfile usa apenas o caso de uso como dependência. O controller não lê diretamente a senha, o banco de dados nem o JWT para construir a resposta.

## 6. O atributo [Authorize]

```csharp
[Authorize]
[HttpGet]
public async Task<IActionResult> GetProfile(
    [FromServices] IGetUserProfileUseCase useCase)
{
    return Ok(await useCase.Execute());
}
```

Authorize expressa um requisito de autorização.

Sem parâmetros de Roles ou Policy, utiliza-se a política padrão de autorização do ASP.NET Core. Em uma configuração comum como a estudada, ela exige que o usuário esteja autenticado.

O atributo não autentica sozinho nem valida manualmente o token. A autenticação e a autorização dependem da configuração dos serviços, do esquema JWT Bearer e do pipeline HTTP já preparados nas aulas anteriores.

## 7. Autenticação versus autorização

| Conceito | Pergunta respondida | No CashFlow |
|---|---|---|
| Autenticação | Quem é a pessoa ou entidade que está fazendo a requisição? | Validação do JWT e obtenção da identidade |
| Autorização | Essa identidade pode acessar esse recurso ou operação? | Authorize, políticas, roles e regras de acesso |
| Recuperação do usuário | Qual entidade persistida representa a identidade autenticada? | Serviço ILoggedUser |

A autenticação não garante acesso irrestrito a todos os recursos.

No perfil, a regra de acesso é recuperar somente os dados associados à identidade autenticada.

## 8. Por que não colocar Authorize em toda a classe?

O UserController abriga operações com níveis de acesso diferentes.

```text
UserController
    ├── POST: cadastro de uma nova conta
    │       └── permite acesso sem token prévio
    │
    └── GET: obter perfil
            └── exige autenticação
```

No padrão apresentado pelo professor, colocar Authorize diretamente sobre o controller faria o requisito alcançar suas actions, incluindo o cadastro, salvo se houvesse uma exceção explícita.

Isso não atenderia ao contrato de cadastro: um novo usuário não precisa possuir um token emitido por uma conta já autenticada para criar sua própria conta.

A solução adotada é aplicar Authorize somente à action protegida.

## 9. Complemento: proteger o controller e liberar o cadastro

Há outra maneira válida de organizar essa política:

```csharp
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Register(
        [FromServices] IRegisterUserUseCase useCase,
        [FromBody] RequestRegisterUserJson request)
    {
        var response = await useCase.Execute(request);

        return Created(string.Empty, response);
    }

    [HttpGet]
    public async Task<IActionResult> GetProfile(
        [FromServices] IGetUserProfileUseCase useCase)
    {
        return Ok(await useCase.Execute());
    }
}
```

Nesse desenho, o controller é protegido por padrão e AllowAnonymous libera somente a action que deve aceitar acesso não autenticado.

| Estratégia | Benefício | Atenção |
|---|---|---|
| Authorize em cada action protegida | Deixa explícita a proteção de cada operação | Uma nova action pode ficar desprotegida por esquecimento |
| Authorize no controller e AllowAnonymous nas exceções | Proteção por padrão | Conferir cuidadosamente quais actions são realmente públicas |

A aula utiliza a primeira estratégia. A segunda é uma alternativa, não uma mudança feita pelo professor.

Evite aplicar AllowAnonymous ao controller inteiro quando algumas actions precisam ser protegidas.

## 10. Cadastro público não é autenticação de uma conta existente

O professor explica que o cadastro não exige um token prévio e pode devolver um token após a criação da conta.

É importante distinguir:

- o cadastro recebe os dados necessários para criar uma conta;
- o caso de uso valida as regras do cadastro e registra a conta;
- o token pode ser emitido para a conta recém-criada, conforme o fluxo implementado;
- o login autentica uma conta existente através da validação de suas credenciais.

Informar um nome ou e-mail não comprova, por si só, a identidade civil da pessoa nem a posse daquele e-mail. Verificação de e-mail, MFA e outras provas de identidade são requisitos distintos e dependem do projeto.

O ponto da aula é que a recuperação de um perfil existente precisa de identidade autenticada; já a criação inicial da conta não depende de um token de usuário prévio.

## 11. O que faz receber o caso de uso com [FromServices]?

```csharp
[FromServices] IGetUserProfileUseCase useCase
```

O atributo indica que o parâmetro deve ser obtido do contêiner de injeção de dependência do ASP.NET Core.

Não é um parâmetro recebido pela query string, por rota ou pelo corpo da requisição.

| Fonte | Exemplo |
|---|---|
| FromRoute | Identificador na URL |
| FromQuery | Filtro ou paginação |
| FromBody | DTO enviado pelo cliente |
| FromHeader | Valor de um cabeçalho |
| FromServices | Serviço resolvido pelo contêiner de DI |

Por isso, o Swagger não precisa apresentar um campo de entrada para o useCase.

A identidade do usuário é obtida pelo mecanismo de autenticação e pelo serviço ILoggedUser, não por parâmetros adicionais da action.

## 12. Interface do caso de uso

Uma implementação coerente com as convenções do CashFlow:

```csharp
public interface IGetUserProfileUseCase
{
    Task<ResponseUserProfileJson> Execute();
}
```

A ausência de parâmetros de negócio é intencional.

O caso de uso não precisa receber:

- ID do usuário;
- e-mail do usuário;
- nome do usuário;
- senha do usuário.

Ele usa a identidade já disponível no contexto autenticado.

Task<ResponseUserProfileJson> permite aguardar a consulta assíncrona e obter um DTO de resposta tipado.

## 13. ResponseUserProfileJson: contrato mínimo

```csharp
public class ResponseUserProfileJson
{
    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
```

Essa classe representa aquilo que a API está autorizada e pretende expor nesse endpoint, não a entidade de persistência completa.

A inicialização com string.Empty é representativa; outras opções consistentes com a configuração de nulabilidade do projeto são possíveis.

O JSON retornado apresenta nome e e-mail em camelCase no padrão usual de serialização do ASP.NET Core, conforme a configuração do projeto.

A decisão de incluir somente esses campos é adequada ao requisito atual. Não há necessidade de retornar propriedades internas da conta.

## 14. DTO não é a mesma coisa que entidade

| Entidade User | DTO ResponseUserProfileJson |
|---|---|
| Representa o usuário no domínio/persistência | Representa a resposta pública do endpoint |
| Pode possuir propriedades internas | Possui somente os campos previstos pelo contrato |
| Pode possuir hash de senha, role, IDs e relacionamentos | Nome e e-mail nesta aula |
| Evolui com regras de domínio e persistência | Evolui com o contrato da API |

O caso de uso converte a entidade em um DTO para impedir que o formato de armazenamento determine automaticamente o formato da resposta HTTP.

O DTO de saída também permite evoluir a entidade sem expor uma nova propriedade por acidente.

## 15. Por que nunca devolver a senha?

O professor insiste em não incluir a senha na resposta, mesmo quando armazenada protegida no banco.

A terminologia correta para BCrypt, já apresentado na aula 158, é **hashing de senha**, não criptografia reversível.

| Técnica | Característica |
|---|---|
| Criptografia | Transforma dados em uma forma que pode ser recuperada com a chave apropriada |
| Hashing | Produz um resultado derivado da entrada; não possui operação de descriptografia |
| Hashing de senha | Utiliza mecanismo apropriado de derivação, normalmente com salt e custo computacional para dificultar tentativas de descoberta |

Na verificação de login, a senha fornecida é comparada por meio da função de verificação do algoritmo contra o hash armazenado. A aplicação não precisa recuperar a senha original do hash.

**Nem a senha original, nem seu hash devem integrar a resposta de perfil.**

## 16. Por que um hash de senha também é sensível?

Embora o hash de senha não seja uma senha legível e não possa ser simplesmente descriptografado, sua exposição cria risco: quem obtiver esse material pode tentar verificar candidatos de senha fora dos mecanismos normais de controle do endpoint de login.

Algoritmos adequados, salt e custo computacional reduzem o risco de descoberta, mas não tornam o hash inofensivo.

Além disso, a API não possui motivo funcional para devolver esse valor ao cliente.

O hash permanece na infraestrutura de autenticação e persistência. O DTO de perfil nem sequer declara a propriedade Password.

Essa prática se alinha à orientação de armazenamento seguro de senhas da OWASP.

## 17. Exposição excessiva de propriedades

Um padrão perigoso seria:

```csharp
// Exemplo do que NÃO fazer neste contrato.
var user = await _loggedUser.Get();

return Ok(user);
```

Retornar a entidade diretamente pode serializar propriedades públicas e relacionamentos que não foram projetados para o cliente.

A inclusão de Password, identificadores internos, flags administrativas, tokens de recuperação ou outros atributos depende do conteúdo da entidade e das configurações de serialização. Não se deve presumir que o serializador os omitirá automaticamente.

O contrato de saída explícito é mais seguro:

```csharp
var response =
    _mapper.Map<ResponseUserProfileJson>(user);

return Ok(response);
```

Esse problema está relacionado à autorização em nível de propriedade de objeto, identificada na OWASP API Security Top 10 2023 como API3 — Broken Object Property Level Authorization.

## 18. Data minimization: retornar somente o necessário

O professor menciona que projetos maiores podem ter telefone, endereço e outros dados de cadastro.

A existência de uma informação no banco não significa que todo consumidor esteja autorizado a recuperá-la.

| Propriedade | Decisão típica no perfil |
|---|---|
| Nome | Retornar quando exigido pela interface |
| E-mail | Retornar para o próprio titular quando necessário |
| Telefone | Avaliar finalidade e regra de acesso |
| Endereço | Avaliar necessidade e sensibilidade |
| Role | Retornar somente se houver requisito e contrato explícito |
| Hash de senha | Não devolver |
| Tokens de redefinição de senha | Não devolver neste perfil |

A interface do usuário pode esconder informações visualmente, mas isso não substitui o controle no servidor. Dados retornados pela API já foram entregues ao cliente.

A resposta deve ser projetada com uma lista explícita de campos permitidos.

## 19. O serviço ILoggedUser já existe

O CashFlow criou esse serviço nas aulas 191 e 192 para descobrir o usuário autenticado ao cadastrar ou recuperar despesas.

```csharp
public interface ILoggedUser
{
    Task<User> Get();
}
```

O caso de uso de perfil reutiliza o mesmo contrato.

Isso elimina a necessidade de duplicar operações como:

- obter o contexto HTTP;
- localizar o token;
- localizar a claim de identificação;
- converter o identificador;
- consultar a entidade no banco.

A implementação dessas responsabilidades já está encapsulada no serviço LoggedUser.

## 20. Relembrando como LoggedUser recupera a entidade

A implementação estudada anteriormente tem a seguinte estrutura:

```csharp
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
```

Esse trecho pertence à infraestrutura apresentada nas aulas anteriores, não é uma nova implementação introduzida no perfil.

A claim Sid foi usada pelo CashFlow como convenção de identificação. A consulta recupera a entidade que possui o UserIdentifier correspondente.

AsNoTracking é adequado a essa consulta de leitura: o caso de uso não pretende editar o perfil nesta operação.

**Importante:** ReadJwtToken apenas interpreta um JWT; não o valida. Essa distinção é explicada nas próximas seções.

## 21. JWT não é confiável apenas porque pode ser lido

Um JWT contém informações no seu payload. Interpretar essas informações não garante autenticidade.

```text
JWT recebido
    |
    +-- middleware JWT Bearer
    |      ├── valida assinatura
    |      ├── verifica emissor e audiência conforme configuração
    |      └── verifica expiração
    |
    +-- identidade autenticada
    |
    +-- política Authorize
    |
    +-- GetProfile -> ILoggedUser.Get()
```

O sistema não pode simplesmente decodificar um token recebido e assumir que sua claim identifica um usuário legítimo.

ReadJwtToken, utilizado em LoggedUser no curso, não substitui a validação já realizada antes que a action protegida execute.

A segurança do fluxo pressupõe autenticação JWT Bearer corretamente configurada e exigida para o endpoint.

## 22. Complemento: consumir as claims do principal autenticado

Outra abordagem é utilizar as claims provenientes da identidade autenticada e validada pelo pipeline, em vez de extrair e decodificar novamente o token bruto.

A API disponibiliza um ClaimsPrincipal associado ao contexto HTTP:

```csharp
var principal = httpContext.User;

var identifier = principal.FindFirst(ClaimTypes.Sid)?.Value;
```

Esse exemplo só é apropriado no contexto autenticado e com o mapeamento de claims correto para o token emitido. Dependendo da configuração, o tipo da claim disponibilizado pode ser outro.

É necessário tratar ausência ou formato inválido do identificador com uma falha controlada; a decisão de autorização deve utilizar o principal validado, nunca uma claim livremente fornecida pelo cliente.

A abstração ILoggedUser pode ser mantida e receber, na infraestrutura, uma abstração para a identidade autenticada. Dessa forma, o caso de uso continua independente de HttpContext.

Essa é uma melhoria arquitetural complementar. O professor reaproveita o LoggedUser existente nesta aula.

## 23. O caso de uso GetUserProfileUseCase

```csharp
using AutoMapper;

// Importar ILoggedUser e ResponseUserProfileJson.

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

A implementação praticamente contém duas operações:

1. recuperar a entidade do usuário autenticado;
2. transformá-la em um DTO de saída.

Não recebe um objeto de request, não atualiza a entidade e não chama Commit. A operação é de leitura.

## 24. Responsabilidade de cada camada

```text
API
    UserController.GetProfile
        |
        v
Application
    IGetUserProfileUseCase / GetUserProfileUseCase
        ├── ILoggedUser
        └── IMapper
                |
                v
Communication
    ResponseUserProfileJson

Infrastructure
    implementação de ILoggedUser
        └── consulta a entidade User
```

O controller traduz a resposta do caso de uso em HTTP 200.

O caso de uso coordena a obtenção do perfil e o mapeamento.

A infraestrutura resolve a entidade associada à identidade.

O DTO define o contrato de comunicação.

A divisão permite testar o caso de uso sem iniciar o ASP.NET Core, sem depender diretamente de um token real e sem consultar o banco.

## 25. Configuração do AutoMapper

O professor acrescenta uma linha à configuração de mapeamento já existente:

```csharp
CreateMap<User, ResponseUserProfileJson>();
```

Exemplo de localização em um Profile:

```csharp
public class AutoMapping : Profile
{
    public AutoMapping()
    {
        // Outros mapas já configurados.

        CreateMap<User, ResponseUserProfileJson>();
    }
}
```

O nome da classe de configuração é representativo. É necessário adicionar o mapa ao Profile realmente registrado na solução.

A entidade User e o DTO possuem propriedades compatíveis com os mesmos nomes:

- User.Name -> ResponseUserProfileJson.Name;
- User.Email -> ResponseUserProfileJson.Email.

O AutoMapper pode mapeá-las por convenção.

## 26. Por que não usar ForMember?

ForMember é útil para configurar uma propriedade que exige uma regra específica, por exemplo:

```csharp
CreateMap<User, ExampleResponse>()
    .ForMember(
        dest => dest.DisplayName,
        opt => opt.MapFrom(src => src.Name));
```

Nesse exemplo complementar, DisplayName possui um nome diferente de Name.

No DTO da aula, os nomes das propriedades de destino correspondem aos nomes da entidade. Não há necessidade de configurar manualmente cada uma dessas propriedades.

```csharp
CreateMap<User, ResponseUserProfileJson>();
```

Isso torna o mapa pequeno e explícito.

Se o mapeamento exigir transformação específica ou restrições adicionais, ForMember ou outra configuração do AutoMapper pode ser necessária.

## 27. Por que Password não precisa de Ignore neste mapa?

O destino ResponseUserProfileJson não tem a propriedade Password.

Assim, não há uma propriedade Password de destino a preencher.

```text
Origem User
├── Id
├── UserIdentifier
├── Name ──────────────> Name
├── Email ─────────────> Email
├── Password
└── Role

Destino ResponseUserProfileJson
├── Name
└── Email
```

Os demais membros da origem não se tornam automaticamente propriedades adicionais no DTO de destino.

Isso é diferente de um DTO que possui uma propriedade Password e tenta suprimi-la com uma configuração de mapeamento ou serialização.

O projeto do contrato com os campos permitidos é a primeira linha de proteção. Um mapa por convenção não analisa a sensibilidade dos campos que forem futuramente adicionados ao destino. Se o DTO passar a declarar uma propriedade compatível chamada Password, haverá risco de ela ser mapeada.

## 28. Complemento: mapeamento manual versus AutoMapper

Também seria possível mapear explicitamente:

```csharp
var user = await _loggedUser.Get();

return new ResponseUserProfileJson
{
    Name = user.Name,
    Email = user.Email
};
```

| Estratégia | Benefício |
|---|---|
| AutoMapper | Reaproveita a infraestrutura de mapeamento já utilizada no projeto |
| Mapeamento manual | Torna visível no código exatamente quais campos serão preenchidos |

Ambas podem implementar corretamente o contrato. A segurança depende principalmente da seleção dos campos, da configuração e dos testes.

Nesta aula, o professor mantém AutoMapper como padrão do projeto.

## 29. Registro na DependencyInjectionExtension

O professor mostra o registro do novo caso de uso no método de configuração das dependências da camada Application.

```csharp
services.AddScoped<IGetUserProfileUseCase, GetUserProfileUseCase>();
```

A assinatura do método de extensão e o lifetime seguem o padrão de AddScoped usado anteriormente.

Exemplo representativo:

```csharp
public static class DependencyInjectionExtension
{
    public static void AddApplication(
        this IServiceCollection services)
    {
        // Demais serviços já registrados.

        services.AddScoped<
            IGetUserProfileUseCase,
            GetUserProfileUseCase>();
    }
}
```

Na implementação real, preservar o retorno e o nome do método de extensão já existentes (por exemplo, se retornar IServiceCollection).

O método de configuração precisa ser chamado durante a inicialização da API.

## 30. O que acontece se esquecer esse registro?

Quando o ASP.NET Core tenta resolver a interface recebida pelo parâmetro FromServices, precisa de uma implementação registrada.

```csharp
[FromServices] IGetUserProfileUseCase useCase
```

Sem o registro correspondente, a resolução de dependência falhará.

A falha normalmente aparece ao ativar ou executar a action, ou durante validação da configuração, dependendo do momento em que a aplicação resolve os serviços.

Da mesma forma, as dependências do caso de uso precisam estar registradas:

- ILoggedUser e sua implementação;
- IMapper e a configuração do AutoMapper.

A inclusão do caso de uso na DependencyInjectionExtension não substitui os registros anteriores.

## 31. Por que Scoped é coerente?

Scoped fornece uma instância por escopo de DI, normalmente por requisição HTTP no ASP.NET Core.

No CashFlow, ILoggedUser utiliza acesso ao usuário da requisição e um DbContext configurado para a operação.

Registrar o caso de uso como Scoped mantém sua vida útil coerente com dependências vinculadas à requisição.

Isso não significa que todo serviço deve ser Scoped. A escolha de lifetime depende das responsabilidades e das dependências.

Em particular, um Singleton não deve capturar diretamente um serviço Scoped de uma requisição.

O professor apenas acrescenta o registro; não altera o desenho dos lifetimes nesta aula.

## 32. Por que o perfil não recebe um ID?

Uma alternativa poderia ser:

```http
GET /api/user/42
```

Se o contrato aceitar o ID de qualquer usuário, será necessário verificar se quem está autenticado pode acessar o recurso identificado.

No CashFlow, a necessidade é consultar a própria conta. Logo, não há razão para confiar em um identificador adicional enviado pelo cliente.

```http
GET /api/user
Authorization: Bearer <token-da-própria-conta>
```

A identidade deriva do token validado e do usuário persistido associado.

Isso reduz a superfície de autorização por identificador controlado pelo cliente para esse endpoint.

Uma rota alternativa como /api/users/me também comunicaria o mesmo conceito. Não é a rota utilizada na reconstrução da aula.

## 33. BOLA e autorização por recurso

Quando uma API aceita identificadores de objetos, é necessário conferir a permissão de acesso ao objeto, não apenas se o usuário está logado.

O risco discutido pela OWASP como API1 — Broken Object Level Authorization (BOLA) envolve falhas nesse controle.

A lógica do perfil estudado evita escolher a conta a partir de um UserId da requisição. No entanto, isso não elimina automaticamente todos os riscos de autorização do sistema.

Se uma funcionalidade futura permitir um administrador consultar perfis de outras contas, precisará de autorização específica e seleção adequada das propriedades visíveis.

A role ADMIN do CashFlow não foi usada como requisito para GetProfile. Um membro do time também pode consultar o próprio perfil desde que esteja autenticado conforme a política padrão.

## 34. Documentação do status HTTP 200

O atributo da action anuncia o sucesso:

```csharp
[ProducesResponseType(
    typeof(ResponseUserProfileJson),
    StatusCodes.Status200OK)]
```

Isso ajuda a documentação OpenAPI/Swagger e descreve o tipo de resposta previsto para o caminho de sucesso.

O retorno efetivo é:

```csharp
return Ok(response);
```

**Precisão:** declarar somente ProducesResponseType para 200 não restringe o ASP.NET Core a retornar exclusivamente 200.

A política de autorização pode bloquear a requisição antes da action. O caso de uso ou as dependências também podem encontrar falhas inesperadas.

## 35. Possíveis respostas do endpoint

| Status | Significado no contexto |
|---|---|
| 200 OK | Perfil recuperado e devolvido como DTO |
| 401 Unauthorized | Requisição não autenticada ou token não aceito no esquema Bearer |
| 403 Forbidden | Identidade autenticada não satisfaz uma política aplicável, caso exista uma exigência adicional |
| 500 Internal Server Error | Falha inesperada não tratada, por exemplo problema de infraestrutura |

Com apenas Authorize e a política padrão usual de autenticação, um usuário autenticado e válido deve satisfazer o requisito. Não é esperado exigir ADMIN para esse endpoint.

O 403 poderá ser relevante se a política padrão for customizada ou outras políticas forem aplicáveis.

Como complemento de documentação, pode-se declarar 401 no Swagger, além de outras respostas previstas pelo contrato real:

```csharp
[ProducesResponseType(
    typeof(ResponseUserProfileJson),
    StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
```

Esses atributos descrevem respostas; não implementam os comportamentos por si mesmos.

## 36. Complemento: o que acontece se a conta não existir mais?

O serviço LoggedUser das aulas anteriores utiliza FirstAsync:

```csharp
return await _dbContext.Users
    .AsNoTracking()
    .FirstAsync(user =>
        user.UserIdentifier == userIdentifier);
```

FirstAsync exige que pelo menos uma entidade corresponda ao filtro. Se nenhuma corresponder, lança uma exceção.

Imagine um token que ainda esteja dentro da validade temporal, mas cuja conta tenha sido excluída ou desativada depois da emissão.

A assinatura válida do token não comprova, por si só, que a conta ainda está ativa. Uma aplicação precisa definir como lidar com esse estado, especialmente quando implementar a exclusão da conta.

Uma estratégia complementar inclui:

- tratar explicitamente a ausência ou inatividade da conta;
- produzir uma resposta coerente e controlada de autenticação/autorização conforme a política definida;
- considerar revogação de sessões ou outros mecanismos de invalidação quando apropriado;
- evitar devolver detalhes internos de exceções.

O professor ainda não implementa exclusão de conta, invalidação ou esse tratamento adicional nesta gravação. Não se deve afirmar que GetProfile já cobre tais situações.

## 37. Complemento: dados atuais do banco versus dados antigos do token

O perfil é obtido da entidade persistida, e não construído exclusivamente a partir dos campos de identificação do JWT.

Isso permite que alterações feitas na conta sejam refletidas em consultas futuras.

```text
Token válido identifica UserIdentifier X
    |
    +-- banco: Name = "Nome atualizado"
    |
    +-- GetProfile retorna o nome atual
```

Se o nome também estiver presente no token, ele pode representar o valor existente no momento da emissão. O objetivo do perfil atual normalmente é devolver a visão vigente do usuário.

A autenticação precisa continuar responsável pela validade da identidade e das permissões conforme a política aplicada.

## 38. Complemento: tratamento do cache de respostas personalizadas

GET pode ser cacheável de acordo com as regras HTTP, mas o perfil contém dados pessoais vinculados a uma conta.

A aplicação não deve permitir que uma resposta de perfil seja reutilizada indevidamente para outro usuário.

Como complemento de projeto, avaliar o uso de diretivas como Cache-Control: private ou no-store conforme a necessidade de confidencialidade e a política de cache do sistema.

O header Authorization e a segurança do transporte por HTTPS continuam relevantes. Evitar expor tokens em URLs, logs ou exemplos reais de documentação.

A aula não configura cache neste endpoint.

## 39. Demonstração manual no Swagger

O professor realiza o seguinte fluxo:

1. inicia a API com F5;
2. abre a interface Swagger;
3. utiliza Authorize com um token previamente preparado;
4. seleciona o endpoint GET do controller User;
5. clica em Try it out;
6. executa a requisição sem campos de entrada;
7. o breakpoint é atingido;
8. observa a resolução do caso de uso, a recuperação do usuário logado e o mapeamento;
9. recebe HTTP 200 com nome e e-mail.

O Swagger permite disponibilizar o token ao cliente de teste; não substitui o middleware de autenticação da API.

O cenário demonstrado é uma consulta autenticada bem-sucedida. A passagem pelo breakpoint confirma o fluxo observado pelo professor.

## 40. Fluxo completo do endpoint

```text
Cliente
    |
    | GET /api/user
    | Authorization: Bearer <token>
    v
Autenticação JWT Bearer
    |
    +-- token não aceito -> resposta de autenticação
    |
    v
Authorize (política padrão)
    |
    v
UserController.GetProfile
    |
    +-- resolve IGetUserProfileUseCase via FromServices
    |
    v
GetUserProfileUseCase.Execute
    |
    +-- await ILoggedUser.Get()
    |        └── identifica usuário e consulta User
    |
    +-- IMapper.Map<ResponseUserProfileJson>(user)
    |
    v
Ok(response)
    |
    v
200 OK
{ "name": ..., "email": ... }
```

Não há Write Repository, persistência ou Commit nessa operação.

## 41. Complemento: planejar o teste unitário da próxima aula

A gravação anuncia os testes para a próxima aula; o exemplo abaixo apenas antecipa um possível cenário seguindo a infraestrutura já existente.

```csharp
[Fact]
public async Task Success()
{
    var user = UserBuilder.Build();

    var loggedUser = LoggedUserBuilder.Build(user);

    var mapper = MapperBuilder.Build();

    var useCase = new GetUserProfileUseCase(
        loggedUser,
        mapper);

    var result = await useCase.Execute();

    result.Should().NotBeNull();
    result.Name.Should().Be(user.Name);
    result.Email.Should().Be(user.Email);
}
```

O teste simula ILoggedUser e utiliza o mapper preparado pelo projeto. Não precisa de um token ou host HTTP.

O propósito é verificar se o caso de uso devolve nome e e-mail correspondentes à entidade.

O professor ainda não apresenta essa implementação. A forma exata será documentada a partir da próxima gravação.

## 42. Complemento: planejar testes de integração e contrato

Cenários relevantes para verificar futuramente:

| Cenário | Expectativa |
|---|---|
| Token válido do membro do time | 200 e perfil do membro |
| Token válido do administrador | 200 e perfil do admin, se a política for apenas autenticação |
| Requisição sem token | 401 no esquema configurado |
| Token inválido ou expirado | 401 conforme a política |
| Dois usuários distintos no seeding | Cada token recupera exclusivamente o próprio perfil |
| Resposta de sucesso | Somente os campos permitidos pelo contrato |

A factory da aula 204 já disponibiliza membros e administradores distintos, permitindo conferir o isolamento do perfil.

Para aumentar a evidência do contrato, inspecionar as propriedades do JSON em vez de desserializar somente os dois campos conhecidos.

Por exemplo:

```csharp
using var json = JsonDocument.Parse(
    await result.Content.ReadAsStringAsync());

var properties = json.RootElement
    .EnumerateObject()
    .Select(property => property.Name)
    .ToArray();

properties.Should().BeEquivalentTo(
    new[] { "name", "email" });
```

Esse teste detectaria propriedades extras indevidamente expostas, inclusive se a desserialização tipada as ignorasse.

A comparação pressupõe o contrato camelCase do projeto. Os testes acima são sugestões de cobertura, não casos já executados nesta aula.

## 43. Resultado efetivamente observado

| Item | Evidência da aula |
|---|---|
| Novo endpoint GET | Implementado |
| Proteção por Authorize na action | Implementada |
| DTO de resposta com Name e Email | Implementado |
| Reutilização de ILoggedUser | Implementada |
| CreateMap<User, ResponseUserProfileJson> | Implementado |
| Registro do caso de uso na DI | Demonstrado |
| Consulta autenticada pelo Swagger | HTTP 200 com nome e e-mail |
| Novos testes automatizados | Não implementados nesta aula |

A próxima aula será dedicada aos testes do perfil.

A última contagem demonstrada da suíte permanece 91 de 91 casos aprovados, da aula 205. Não houve nova execução completa na aula 206.

## 44. Exercícios de revisão

1. Qual o método HTTP utilizado para recuperar o perfil?
2. Por que o endpoint não recebe o identificador do usuário?
3. Por que Authorize foi aplicado à action e não ao controller inteiro?
4. Qual alternativa preservaria um controller protegido por padrão com cadastro aberto?
5. Qual a diferença entre autenticação e autorização?
6. O que [FromServices] faz?
7. Por que o caso de uso não depende diretamente de HttpContext?
8. O que ILoggedUser.Get() devolve?
9. Por que ReadJwtToken não pode ser usado como validação do token?
10. Por que não devolver a entidade User integralmente?
11. Qual a diferença entre criptografia reversível e hash de senha?
12. Por que Password não precisa de Ignore no mapa User -> ResponseUserProfileJson?
13. Por que CreateMap é suficiente para Name e Email?
14. O que acontece se a interface do caso de uso não estiver registrada na DI?
15. Documentar HTTP 200 significa que o endpoint não pode retornar 401?
16. Que teste detectaria um campo Password indevidamente incluído no JSON?
17. Por que um token válido temporalmente pode não ser suficiente se a conta tiver sido excluída?

### Respostas comentadas

1. GET, porque o endpoint recupera uma representação sem solicitar alteração de estado.
2. A conta é identificada através do contexto autenticado e do serviço ILoggedUser, não por identificador controlado pelo cliente.
3. O cadastro é público no contrato estudado; proteger toda a classe sem exceção exigiria autenticação também no cadastro.
4. Authorize no controller com AllowAnonymous especificamente na action de cadastro.
5. Autenticação verifica a identidade; autorização avalia a permissão de acesso.
6. Solicita que o contêiner de injeção de dependência resolva o parâmetro da action.
7. ILoggedUser abstrai a recuperação da entidade associada à identidade autenticada, evitando dependência da camada de caso de uso em infraestrutura HTTP.
8. A entidade User correspondente ao usuário autenticado.
9. O método apenas interpreta o JWT. A validação de assinatura, validade e demais requisitos precisa ocorrer no mecanismo apropriado.
10. A entidade pode incluir propriedades internas e informações sensíveis que não fazem parte do contrato de perfil.
11. Hashing não possui operação de descriptografia. O hash de senha é verificado mediante o algoritmo, não revertido para a senha original.
12. O DTO de destino não declara Password; não existe uma propriedade correspondente a mapear. Ainda assim, mudanças futuras no DTO devem ser revisadas.
13. Os membros de origem e destino possuem nomes e tipos compatíveis, permitindo mapeamento por convenção.
14. A resolução do serviço falha, impedindo a execução normal da action.
15. Não. Atributos de documentação não impedem outras respostas do pipeline, incluindo falhas de autenticação.
16. Inspecionar o JSON e confirmar que o conjunto de propriedades contém exatamente name e email.
17. Porque a validade criptográfica e temporal não comprova automaticamente que a conta referenciada permaneceu ativa no banco.

## 45. Mapa mental e conclusão

```text
Recuperação do próprio perfil
├── Controller
│   ├── GET
│   ├── Authorize na action
│   ├── FromServices
│   └── Ok(response)
├── Identidade
│   ├── JWT Bearer validado
│   ├── ILoggedUser.Get()
│   └── usuário vinculado à identidade
├── Caso de uso
│   ├── ILoggedUser
│   ├── IMapper
│   ├── Execute()
│   └── Task<ResponseUserProfileJson>
├── AutoMapper
│   └── CreateMap<User, ResponseUserProfileJson>
├── DTO
│   ├── Name
│   ├── Email
│   └── sem senha, hash ou campos internos
├── DependencyInjectionExtension
│   └── AddScoped da interface e implementação
└── Demonstração
    ├── Swagger + token válido
    ├── HTTP 200
    └── testes automatizados na próxima aula
```

A ideia central é que a recuperação de perfil não deve depender de o cliente informar quem ele deseja consultar. No CashFlow, a identidade é determinada pelo contexto autenticado, o caso de uso recupera a entidade por meio de ILoggedUser e o AutoMapper produz um DTO mínimo.

O endpoint é simples porque reutiliza a autenticação, o serviço de usuário logado, o contêiner de dependências e a infraestrutura de mapeamento já desenvolvidos.

A simplicidade não elimina as responsabilidades de segurança. É preciso validar o token, exigir autorização, selecionar somente as propriedades adequadas e tratar falhas e mudanças de estado da conta conforme o contrato da aplicação.

## Referências e continuidade

- [Aula 153 — User e Roles](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md)
- [Aula 156 — Cadastro de usuários](156_Cadastro_User_RegisterUserUseCase_FluentValidation_Generics_PropertyValidator_SetValidator.md)
- [Aula 158 — BCrypt, hashing e AutoMapper](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md)
- [Aula 168 — Autenticação JWT Bearer](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md)
- [Aula 191 — ILoggedUser e identificação](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md)
- [Aula 192 — ITokenProvider e HttpContext](192_ITokenProvider_HttpContextTokenValue_IHttpContextAccessor_Authorization_Bearer_Range_Trim_DI.md)
- [Aula 193 — Autorização por proprietário e BOLA](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md)
- [Aula 204 — Factory e usuários por role](204_Preparacao_Testes_Relatorios_FilterByMonth_It_IsAny_DateOnly_Roles_Seeding_IDs_FromQuery_HTTP.md)
- [Aula 205 — Testes dos relatórios](205_Testes_Relatorios_PDF_Excel_Byte_Array_DateOnly_Formato_Y_ContentType_HTTP403_NullForgiving_Fixtures.md)
- [Microsoft Learn — Autorização simples no ASP.NET Core MVC](https://learn.microsoft.com/pt-br/aspnet/core/mvc/security/authorization/simple)
- [Microsoft Learn — Injeção de dependência em controllers](https://learn.microsoft.com/pt-br/aspnet/core/mvc/controllers/dependency-injection)
- [Microsoft Learn — Autenticação JWT Bearer](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication)
- [Microsoft Learn — ReadJwtToken](https://learn.microsoft.com/dotnet/api/system.identitymodel.tokens.jwt.jwtsecuritytokenhandler.readjwttoken)
- [Microsoft Learn — Tipos de retorno de actions](https://learn.microsoft.com/pt-br/aspnet/core/web-api/action-return-types)
- [AutoMapper — Getting Started](https://docs.automapper.org/en/stable/Getting-started.html)
- [OWASP — Password Storage Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html)
- [OWASP API1:2023 — Broken Object Level Authorization](https://api-security.owasp.org/editions/2023/en/0xa1-broken-object-level-authorization/)
- [OWASP API3:2023 — Broken Object Property Level Authorization](https://api-security.owasp.org/editions/2023/en/0xa3-broken-object-property-level-authorization/)
