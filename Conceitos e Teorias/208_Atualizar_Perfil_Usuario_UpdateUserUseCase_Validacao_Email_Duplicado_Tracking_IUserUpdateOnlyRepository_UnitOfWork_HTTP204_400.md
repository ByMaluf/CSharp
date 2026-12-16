# Aula 208 — Atualização do perfil de usuário: PUT, UpdateUserUseCase, validação de e-mail duplicado, tracking no EF Core e Unit of Work

> **Objetivo:** implementar a atualização do próprio perfil no CashFlow, permitindo modificar nome e e-mail em um endpoint autenticado. Compreender a separação entre atualização de perfil e alteração de senha, a validação condicional de unicidade do e-mail, a criação de IUserUpdateOnlyRepository, a diferença entre consultas rastreadas e AsNoTracking, e a persistência das alterações com Unit of Work.
>
> **Pré-requisitos:** [Aula 153 — Entidade User e roles](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md), [Aula 156 — Cadastro e FluentValidation](156_Cadastro_User_RegisterUserUseCase_FluentValidation_Generics_PropertyValidator_SetValidator.md), [Aula 159 — Validação de e-mail duplicado](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md), [Aula 160 — Persistência de User e Unit of Work](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md), [Aula 168 — Autenticação JWT](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md), [Aula 191 — ILoggedUser](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md), [Aula 192 — ITokenProvider e HttpContext](192_ITokenProvider_HttpContextTokenValue_IHttpContextAccessor_Authorization_Bearer_Range_Trim_DI.md), [Aula 193 — Atualização de despesas e autorização por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md), [Aula 203 — Atualização, mutabilidade e referências](203_Testes_UpdateExpenseUseCase_AutoMapper_Tipos_Referencia_Ref_DoPut_HTTP204_400_404.md), [Aula 206 — Recuperação do perfil](206_Recuperar_Perfil_Usuario_GetProfile_Authorize_ILoggedUser_ResponseUserProfileJson_AutoMapper_DI_Seguranca.md) e [Aula 207 — Testes do perfil](207_Testes_Perfil_Usuario_GetUserProfileUseCase_LoggedUserBuilder_MapperBuilder_DoGet_JsonDocument_HTTP200.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida integralmente (376 linhas contabilizadas por wc; início da última fala em 13min47s). O professor apresenta a action UpdateProfile, define as propriedades de entrada, mostra UpdateUserUseCase e UpdateUserValidator, compara o e-mail atual com o recebido, consulta a existência de e-mail somente quando modificado, cria IUserUpdateOnlyRepository com GetById e Update, recupera a entidade com tracking, altera Name e Email explicitamente, executa Update e Commit e demonstra PUT 204 seguido de GET com os novos valores.
>
> **Fidelidade:** os exemplos são reconstruídos da narração e das convenções das aulas anteriores. Os nomes UpdateProfile, ILoggedUser, IUserUpdateOnlyRepository, IUserReadOnlyRepository, UpdateUserValidator, GetById, Update, Commit e ErrorOnValidationException são identificáveis na explicação. Os identificadores RequestUpdateUserJson, IUpdateUserUseCase e UpdateUserUseCase, namespaces, lifetime Scoped e constantes de mensagens seguem o padrão do curso; a grafia literal do DTO e a implementação completa dos registros na DI não são integralmente lidas. O fluxo narrado compara currentEmail.Equals(request.Email) com false e reutiliza a validação do cadastro; o trecho de ValidationFailure com a mensagem EMAIL_ALREADY_REGISTERED é reconstruído conforme a aula 159. O GetById utiliza FirstAsync e não contém AsNoTracking. A rota PUT /api/user acompanha o contrato anterior de UserController sem segmento adicional verbalizado. As credenciais e os dados pessoais da demonstração são substituídos por exemplos fictícios. Os itens sobre comparação de e-mail, índice único, concorrência, confirmação de e-mail, reautenticação e alternativas de tracking são complementos técnicos, não melhorias implementadas pelo professor. Nenhum código foi compilado independentemente. A gravação demonstra manualmente uma atualização bem-sucedida com novo e-mail e posterior consulta do perfil; não mostra testes automatizados ou um PUT cujo e-mail esteja duplicado. A última contagem confirmada da suíte permanece 93 testes aprovados na aula 207.

## 1. Evolução do fluxo de usuários

| Funcionalidade | Situação |
|---|---|
| Registro de conta | Implementado anteriormente |
| Login | Implementado anteriormente |
| Consulta do próprio perfil | Implementado na aula 206 |
| Testes de consulta do perfil | Implementados na aula 207 |
| Atualização de nome e e-mail | Implementada nesta aula |
| Alteração de senha | Endpoint separado a implementar |
| Exclusão de conta | Etapa futura |

O usuário já consegue visualizar seu perfil. Agora deverá conseguir editar os dados básicos de sua própria conta.

O escopo atual é apenas nome e e-mail.

## 2. Por que não atualizar a senha no mesmo endpoint?

O professor separa atualização de perfil de atualização de senha, como ocorre em muitos sistemas.

| Operação | Dados e preocupações |
|---|---|
| Atualizar perfil | Nome, e-mail, formato dos dados e unicidade |
| Alterar senha | Verificação da identidade, regras de senha, hashing, confirmação e tratamento de sessões conforme a política |

A senha possui um ciclo de vida e controles de segurança próprios.

Misturar as duas operações em uma única request poderia aumentar a complexidade e o risco de alteração acidental de credenciais.

Separar endpoints permite aplicar regras distintas a cada caso de uso.

**Complemento:** a alteração do e-mail também é sensível, especialmente quando é utilizado como identificador de login ou recuperação de conta. A simples separação do fluxo de senha não elimina a necessidade de proteger a edição de e-mail.

## 3. Contrato do endpoint de atualização

Exemplo de requisição:

```http
PUT /api/user HTTP/1.1
Authorization: Bearer <token-válido>
Content-Type: application/json

{
  "name": "Maria Santos",
  "email": "maria.novo@example.com"
}
```

Resposta de sucesso:

```http
HTTP/1.1 204 No Content
```

A atualização atua sobre o perfil do próprio usuário autenticado.

O cliente não informa UserId na rota ou no body. A identificação vem do contexto autenticado, conforme a aula 206.

O exemplo utiliza dados fictícios e não reproduz token ou senha utilizados na gravação.

## 4. Por que PUT?

PUT expressa uma operação de substituição ou definição do estado do recurso alvo, de acordo com a representação fornecida na requisição.

No contrato do CashFlow, a representação de edição contém os dois campos editáveis: Name e Email.

O caso de uso requer os dois campos. Não se trata de uma atualização parcial em que a ausência de uma propriedade significa necessariamente mantê-la.

| PUT | PATCH |
|---|---|
| Define a representação prevista pelo contrato do recurso | Aplica mudanças parciais conforme contrato específico |
| É definido como idempotente quanto ao efeito pretendido | Não é inerentemente idempotente; pode ser desenhado dessa forma |
| Nome e e-mail obrigatórios no caso apresentado | Poderia permitir editar apenas o nome, por exemplo |

A escolha do professor mantém a semântica de PUT já utilizada para atualização de despesas.

A senha, os identificadores e as roles ficam fora da representação editável, ainda que façam parte da entidade de domínio.

## 5. Por que HTTP 204 No Content?

A operação deve comunicar que os dados foram atualizados, sem devolver outro DTO.

```csharp
return NoContent();
```

No ASP.NET Core, NoContent produz uma resposta 204.

O cliente pode recuperar os dados atualizados separadamente pelo endpoint GET criado na aula 206.

O contrato não exige uma mensagem como "Perfil atualizado" nem um novo token no corpo do PUT.

## 6. HTTP 400 Bad Request e outras respostas possíveis

O professor documenta dois caminhos da operação:

| Status | Significado no contrato |
|---|---|
| 204 No Content | Atualização realizada com sucesso |
| 400 Bad Request | Validação do nome ou e-mail falhou, ou o e-mail pretendido já estava associado a outra conta |

O atributo Authorize também introduz a possibilidade de HTTP 401 em uma requisição sem autenticação válida.

Políticas adicionais poderiam gerar 403; falhas inesperadas não tratadas poderiam resultar em 500.

Assim, documentar somente os status 204 e 400 na action não significa que a API jamais possa produzir outros códigos. Esses dois descrevem os caminhos de negócio apresentados.

HTTP 409 Conflict é uma alternativa de design para um conflito de unicidade. A gravação mantém o padrão existente do CashFlow de ErrorOnValidationException convertido em 400.

## 7. RequestUpdateUserJson

A request contém apenas as propriedades permitidas para atualização:

```csharp
public class RequestUpdateUserJson
{
    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
```

O identificador exato da classe e a inicialização das propriedades são representativos.

Diferentemente de RequestRegisterUserJson, o DTO de edição não possui Password.

Também não recebe Id, UserIdentifier, Role ou outros campos internos.

Essa seleção explícita protege o contrato contra alterações indevidas de propriedades do domínio.

## 8. Action UpdateProfile em UserController

```csharp
[HttpPut]
[Authorize]
[ProducesResponseType(StatusCodes.Status204NoContent)]
[ProducesResponseType(
    typeof(ResponseErrorJson),
    StatusCodes.Status400BadRequest)]
public async Task<IActionResult> UpdateProfile(
    [FromServices] IUpdateUserUseCase useCase,
    [FromBody] RequestUpdateUserJson request)
{
    await useCase.Execute(request);

    return NoContent();
}
```

A configuração segue o padrão do controller estudado nas aulas 156 e 206.

O controller recebe o caso de uso através da injeção de dependência e os novos dados através do body.

A lógica de validação e persistência pertence ao caso de uso, não à action.

StatusCodes e os atributos são recursos do ASP.NET Core. Os tipos de request e response devem ser importados pelos namespaces correspondentes do projeto.

## 9. FromBody versus FromServices

```csharp
[FromServices] IUpdateUserUseCase useCase

[FromBody] RequestUpdateUserJson request
```

Os parâmetros ocupam posições diferentes no fluxo:

| Atributo | Origem |
|---|---|
| FromServices | Contêiner de injeção de dependência |
| FromBody | Corpo da requisição, interpretado pelo model binding/input formatter |

O cliente não envia um objeto de implementação do caso de uso; a API resolve a dependência.

O cliente envia nome e e-mail em JSON, que o framework associa ao DTO de entrada.

A identidade autenticada continua sendo resolvida pelo pipeline e ILoggedUser.

## 10. Organização da camada Application

Estrutura lógica apresentada:

```text
Application/
    UseCases/
        Users/
            Update/
                IUpdateUserUseCase.cs
                UpdateUserUseCase.cs
                UpdateUserValidator.cs
```

Também é necessário acrescentar:

```text
Communication/
    Requests/
        RequestUpdateUserJson.cs

Domain/
    Repositories/
        User/
            IUserUpdateOnlyRepository.cs

Infrastructure/
    implementação de UserRepository
```

O professor confirma a nova pasta Update, a interface, o caso de uso e o validator.

Os caminhos periféricos e namespaces são representativos de acordo com a organização anterior.

## 11. Interface do caso de uso

```csharp
public interface IUpdateUserUseCase
{
    Task Execute(RequestUpdateUserJson request);
}
```

A operação não possui retorno de negócio.

Task ainda é um valor de retorno: representa a conclusão ou falha de uma operação assíncrona que não produz um resultado tipado.

Ao aguardar Execute, o controller obtém a conclusão da operação e pode devolver NoContent.

Não utilizar async void nesse contexto, por causa da necessidade de aguardar falhas e conclusão.

## 12. Dependências de UpdateUserUseCase

| Dependência | Responsabilidade |
|---|---|
| ILoggedUser | Identificar o usuário que está solicitando a atualização |
| IUserUpdateOnlyRepository | Recuperar a entidade para escrita e preparar sua atualização |
| IUserReadOnlyRepository | Verificar se o novo e-mail já está cadastrado |
| IUnitOfWork | Persistir as mudanças |

A diferença entre os dois repositórios é lógica/contratual. Ambos podem ser implementados pela mesma classe UserRepository e operar sobre o mesmo contexto de dados por requisição.

IMapper não é necessário neste caso de uso: são apenas duas atribuições simples que o professor decide deixar explícitas.

## 13. Implementação do UpdateUserUseCase

Reconstrução do fluxo principal:

```csharp
public class UpdateUserUseCase : IUpdateUserUseCase
{
    private readonly ILoggedUser _loggedUser;
    private readonly IUserUpdateOnlyRepository
        _userUpdateOnlyRepository;
    private readonly IUserReadOnlyRepository
        _userReadOnlyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateUserUseCase(
        ILoggedUser loggedUser,
        IUserUpdateOnlyRepository userUpdateOnlyRepository,
        IUserReadOnlyRepository userReadOnlyRepository,
        IUnitOfWork unitOfWork)
    {
        _loggedUser = loggedUser;
        _userUpdateOnlyRepository = userUpdateOnlyRepository;
        _userReadOnlyRepository = userReadOnlyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Execute(RequestUpdateUserJson request)
    {
        var loggedUser = await _loggedUser.Get();

        await Validate(request, loggedUser.Email);

        var user = await _userUpdateOnlyRepository
            .GetById(loggedUser.Id);

        user.Name = request.Name;
        user.Email = request.Email;

        _userUpdateOnlyRepository.Update(user);

        await _unitOfWork.Commit();
    }

    // Validate é apresentado nas próximas seções.
}
```

O GetById usa o identificador do usuário autenticado, e não um ID de origem desconhecida enviado pelo cliente.

A segunda consulta é intencional: a entidade devolvida por ILoggedUser é recuperada sem tracking no projeto.

## 14. Ordem das operações

```text
Execute(request)
    |
    +-- ILoggedUser.Get()
    |
    +-- Validate(request, loggedUser.Email)
    |       ├── verificar nome
    |       ├── verificar formato do e-mail
    |       └── se alterou e-mail, verificar unicidade
    |              └── erros -> ErrorOnValidationException
    |
    +-- IUserUpdateOnlyRepository.GetById(loggedUser.Id)
    |
    +-- modificar Name e Email
    |
    +-- Update(user)
    |
    +-- Commit()
    |
    +-- conclusão da Task -> HTTP 204
```

A recuperação inicial do usuário ocorre antes da validação porque Validate precisa conhecer seu e-mail atual.

Se houver erro, o fluxo deve concluir com a exceção de validação antes de preparar e persistir a alteração.

## 15. A identidade vem do usuário autenticado

```csharp
var loggedUser = await _loggedUser.Get();
```

ILoggedUser foi desenvolvido nas aulas 191 e 192. Seu contrato devolve uma entidade User correspondente à identidade autenticada.

Não receber um ID editável na request reduz o risco de permitir que um usuário escolha arbitrariamente qual conta será alterada.

A operação deve respeitar a autorização de propriedade do recurso. A confiança na identidade depende da validação do JWT e da configuração de Authorize.

Na aula, o e-mail pode mudar; o identificador estável da conta permanece associado ao mesmo usuário.

## 16. UpdateUserValidator

O professor reutiliza as regras de nome e e-mail do RegisterUserValidator, sem incluir as regras de senha.

```csharp
public class UpdateUserValidator
    : AbstractValidator<RequestUpdateUserJson>
{
    public UpdateUserValidator()
    {
        RuleFor(user => user.Name)
            .NotEmpty()
            .WithMessage(
                ResourceErrorMessages.NAME_EMPTY);

        RuleFor(user => user.Email)
            .NotEmpty()
            .WithMessage(
                ResourceErrorMessages.EMAIL_EMPTY);

        RuleFor(user => user.Email)
            .EmailAddress()
            .WithMessage(
                ResourceErrorMessages.EMAIL_INVALID);
    }
}
```

As constantes seguem a nomenclatura reconstruída da aula 171.

A configuração exata de encadeamento e CascadeMode deve ser conferida na solução. O professor verbaliza as regras, mas não lê integralmente o código.

A regra de unicidade não está nesta configuração de formato; ela é adicionada na função Validate do caso de uso com auxílio do repositório.

## 17. NotEmpty e EmailAddress

| Regra | O que verifica |
|---|---|
| Name.NotEmpty | O nome deve estar preenchido, não nulo, vazio ou apenas espaços |
| Email.NotEmpty | O e-mail deve estar preenchido |
| Email.EmailAddress | O endereço deve satisfazer a validação formal utilizada pelo FluentValidation |
| Consulta ExistsUserWithEmail | Se o e-mail encontra outra conta segundo a consulta e a política de comparação |

O EmailAddress do FluentValidation não prova que a caixa postal existe, que recebe mensagens ou que pertence a quem a informou.

Na configuração padrão das versões modernas, a verificação de formato é deliberadamente simples, em vez de implementar uma validação completa de toda a gramática de endereços de e-mail.

Para validar a posse do endereço, é necessário um fluxo separado de confirmação.

## 18. A função Validate

A regra de negócio central da aula aparece aqui:

```csharp
using FluentValidation.Results;

private async Task Validate(
    RequestUpdateUserJson request,
    string currentEmail)
{
    var result = new UpdateUserValidator()
        .Validate(request);

    if (currentEmail.Equals(request.Email) == false)
    {
        var emailExists = await _userReadOnlyRepository
            .ExistsUserWithEmail(request.Email);

        if (emailExists)
        {
            result.Errors.Add(new ValidationFailure(
                string.Empty,
                ResourceErrorMessages.EMAIL_ALREADY_REGISTERED));
        }
    }

    if (result.IsValid == false)
    {
        var errorMessages = result.Errors
            .Select(error => error.ErrorMessage)
            .ToList();

        throw new ErrorOnValidationException(
            errorMessages);
    }
}
```

A comparação currentEmail.Equals(request.Email) == false e os dois blocos condicionais são confirmados pela narração.

A criação de ValidationFailure com string.Empty segue o exemplo da aula 159; o nome da propriedade passado à falha não é integralmente verbalizado nesta aula.

A consulta de unicidade é assíncrona. Por isso Validate retorna Task e seu chamador precisa utilizar await.

## 19. Por que passar o e-mail atual para Validate?

A request possui o e-mail que o usuário pretende manter ou passar a utilizar.

A entidade loggedUser possui o endereço atualmente vinculado à conta.

Para decidir se a consulta de unicidade é necessária, a função precisa dos dois valores.

```csharp
await Validate(request, loggedUser.Email);
```

Esse parâmetro extra evita tratar o próprio e-mail atual como se pertencesse a outra pessoa.

Ele não vem do body da requisição. É recuperado da entidade correspondente à identidade autenticada.

## 20. O problema de verificar sempre a existência do e-mail

Considere dados fictícios do banco:

| Usuário | Id | E-mail |
|---|---:|---|
| Maria | 1 | maria@example.com |
| João | 2 | joao@example.com |

Maria quer apenas alterar seu nome e mantém o e-mail maria@example.com.

Se a aplicação executar sempre:

```csharp
var exists = await repository
    .ExistsUserWithEmail("maria@example.com");
```

a resposta será true, pois o próprio registro de Maria contém esse endereço.

Interpretar todo true como e-mail indisponível produziria um erro falso.

A consulta ExistsUserWithEmail, como implementada no cadastro, não distingue o proprietário da conta que está sendo editada.

## 21. Cenários da comparação de e-mails

| E-mail atual | E-mail recebido | Consulta de unicidade? | Resultado esperado |
|---|---|---|---|
| maria@example.com | maria@example.com | Não | Permite atualizar o nome se válido |
| maria@example.com | maria.novo@example.com | Sim | Permite se o novo e-mail estiver livre |
| maria@example.com | joao@example.com | Sim | Rejeita se o e-mail pertencer a outra conta |
| maria@example.com | endereço de formato inválido | Pode ocorrer, dependendo da ordem implementada | Rejeita pela validação de formato |

O objetivo do primeiro if é evitar falso positivo quando o e-mail não foi alterado.

Além de preservar o comportamento correto da atualização, ele evita uma consulta desnecessária ao banco nesse cenário.

## 22. O que significa Equals(...) == false?

```csharp
if (currentEmail.Equals(request.Email) == false)
{
    // E-mail diferente.
}
```

Equals produz um bool.

Comparar com false torna a condição verdadeira quando os e-mails não são considerados iguais.

Uma forma equivalente para valores não nulos, mantendo a mesma semântica de comparação padrão de string:

```csharp
if (!currentEmail.Equals(request.Email))
{
    // E-mail diferente.
}
```

Também é possível usar a forma estática string.Equals com StringComparison explícito, especialmente para indicar qual política de igualdade se pretende aplicar e aceitar referências nulas sem chamar um método sobre um valor nulo.

A escolha depende da política de comparação definida para os e-mails da aplicação.

## 23. Reutilizando IUserReadOnlyRepository

O método utilizado já existia para a validação do cadastro na aula 159.

```csharp
public interface IUserReadOnlyRepository
{
    Task<bool> ExistsUserWithEmail(string email);

    // Demais contratos de leitura.
}
```

Implementação representativa:

```csharp
public async Task<bool> ExistsUserWithEmail(string email)
{
    return await _dbContext.Users
        .AnyAsync(user => user.Email == email);
}
```

AnyAsync responde se pelo menos uma entidade satisfaz o predicado.

Não é necessário carregar o objeto inteiro ou uma lista de usuários para essa verificação.

O método devolve bool e não identifica qual conta possui o e-mail. Essa característica explica a necessidade da validação condicional no fluxo mostrado.

## 24. Complemento: alternativa de consulta que exclui a conta atual

Outra modelagem seria criar um método cuja regra exclua explicitamente o usuário que está alterando seu perfil:

```csharp
Task<bool> ExistsAnotherUserWithEmail(
    long userId,
    string email);
```

```csharp
public Task<bool> ExistsAnotherUserWithEmail(
    long userId,
    string email)
{
    return _dbContext.Users.AnyAsync(user =>
        user.Id != userId &&
        user.Email == email);
}
```

Nesse contrato, a pergunta passa a ser: existe outra conta utilizando esse e-mail?

A consulta pode até ser executada quando o e-mail não mudar, sem considerar a própria conta como conflito.

Ainda assim, evitar a consulta quando não houver alteração pode ser uma otimização.

Essa é uma alternativa de design. O professor aproveita ExistsUserWithEmail sem alterá-lo e adiciona o if no caso de uso.

## 25. Complemento: comparação de e-mails e collation

O método currentEmail.Equals(request.Email) sem StringComparison explícito usa a comparação padrão de strings, ordinal e sensível a maiúsculas e minúsculas.

Exemplo:

```csharp
"Maria@example.com".Equals("maria@example.com")
// false
```

Já uma expressão user.Email == email dentro de uma consulta EF Core é traduzida conforme o provedor; em um banco relacional, a igualdade pode obedecer à collation configurada, que pode ser insensível a maiúsculas/minúsculas.

Isso pode gerar uma inconsistência:

1. a aplicação entende que o endereço foi alterado;
2. a consulta no banco considera o endereço igual ao da conta atual;
3. ExistsUserWithEmail devolve true;
4. a atualização é rejeitada indevidamente.

Para evitar essa situação, definir uma política coerente de comparação e normalização de endereços no cadastro, no login e na atualização.

Não assumir que toda parte local de um e-mail é universalmente insensível a maiúsculas/minúsculas, embora muitos provedores a tratem dessa forma. A aplicação pode definir uma política de identidade de conta consistente com seus requisitos.

## 26. Complemento: política de igualdade consistente

Se a aplicação adotar comparação de identidade insensível a maiúsculas e minúsculas, um exemplo para o código em memória seria:

```csharp
bool sameEmail = string.Equals(
    currentEmail,
    request.Email,
    StringComparison.OrdinalIgnoreCase);
```

Isso não corrige sozinho a comparação no banco.

É necessário alinhar:

- como o endereço é armazenado;
- como o identificador de login é comparado;
- como o endereço é pesquisado;
- como a unicidade é imposta.

Uma opção é manter um identificador de e-mail normalizado e indexado conforme a política. Não aplicar indiscriminadamente regras específicas de um provedor (por exemplo, remover pontos ou sufixos +tag) a endereços de todos os domínios.

Também não presumir que toda sobrecarga de string.Equals com StringComparison possa ser traduzida para SQL pelo EF Core; a documentação explica que essas sobrecargas não são traduzidas de forma genérica.

O código da gravação usa a comparação simples.

## 27. Registrando a falha de e-mail já existente

Quando o repositório informa que o novo endereço já está cadastrado, o caso de uso acrescenta uma falha ao resultado da validação:

```csharp
result.Errors.Add(new ValidationFailure(
    string.Empty,
    ResourceErrorMessages.EMAIL_ALREADY_REGISTERED));
```

ValidationFailure representa um erro individual.

Ao acrescentar a falha, o ValidationResult passa a conter mais uma mensagem e IsValid passa a indicar que existem erros.

Como complemento, pode-se associá-la explicitamente à propriedade:

```csharp
result.Errors.Add(new ValidationFailure(
    nameof(request.Email),
    ResourceErrorMessages.EMAIL_ALREADY_REGISTERED));
```

Isso permite identificar o campo de origem do erro, quando relevante para a resposta e os testes.

O CashFlow reúne as mensagens e as entrega à exceção de validação, seguindo seu contrato existente.

## 28. ErrorOnValidationException

```csharp
if (!result.IsValid)
{
    var errorMessages = result.Errors
        .Select(error => error.ErrorMessage)
        .ToList();

    throw new ErrorOnValidationException(errorMessages);
}
```

Select projeta cada ValidationFailure em sua propriedade ErrorMessage.

ToList materializa as mensagens em uma coleção que será fornecida à exceção.

A estratégia reaproveita o tratamento de validação já adotado no cadastro.

O filtro/tratamento de exceções do projeto, configurado nas aulas anteriores, é responsável por transformar ErrorOnValidationException na resposta HTTP 400 com sua lista de mensagens.

O validator por si só não escreve uma resposta HTTP.

## 29. Complemento: não consultar o banco para e-mail de formato inválido

A ordem apresentada primeiro executa o validator e, em seguida, avalia se o e-mail mudou. Dependendo dos detalhes da implementação, um e-mail inválido ainda pode provocar uma consulta de unicidade.

Uma melhoria é consultar apenas se o campo Email não possuir erro de validação:

```csharp
var result = new UpdateUserValidator()
    .Validate(request);

var emailIsValid = !result.Errors.Any(error =>
    error.PropertyName == nameof(request.Email));

if (emailIsValid &&
    !string.Equals(currentEmail, request.Email,
        StringComparison.Ordinal))
{
    var emailExists =
        await _userReadOnlyRepository
            .ExistsUserWithEmail(request.Email);

    if (emailExists)
    {
        result.Errors.Add(new ValidationFailure(
            nameof(request.Email),
            ResourceErrorMessages.EMAIL_ALREADY_REGISTERED));
    }
}

// Depois lançar a exceção se result.IsValid for false.
```

A comparação explícita Ordinal do exemplo mantém a semântica de igualdade padrão de strings; outra política exigiria alinhamento com o armazenamento.

Essa abordagem reduz acesso desnecessário ao banco e preserva a possibilidade de devolver erros de outros campos.

Uma alternativa é falhar cedo quando houver qualquer erro de formato, o que pode alterar a quantidade de mensagens agregadas ao cliente.

Os exemplos são complementares. A gravação apresenta a estratégia que aproveita o resultado do validator e acrescenta a falha de e-mail duplicado.

## 30. Complemento: por que AnyAsync não garante unicidade sozinho?

Existe uma condição de corrida possível quando duas requisições tentam alterar contas para o mesmo novo endereço.

```text
Requisição A               Requisição B
    |                          |
Consulta: e-mail livre    Consulta: e-mail livre
    |                          |
Atualiza A                Atualiza B
    |                          |
Commit                    Commit
```

As duas consultas podem encontrar o endereço livre antes que qualquer uma confirme sua própria atualização.

A validação da aplicação é útil para fornecer uma mensagem amigável, mas a garantia de unicidade precisa existir também no banco relacional.

Exemplo de configuração:

```csharp
modelBuilder.Entity<User>()
    .HasIndex(user => user.Email)
    .IsUnique();
```

A aplicação também deve tratar adequadamente a falha de persistência provocada pela violação de unicidade, distinguindo-a de outros erros do banco.

As aulas anteriores apresentaram índices únicos como recomendação complementar; não foi demonstrada uma nova migration dessa natureza nesta aula.

## 31. Complemento: concorrência e consistência

Uma restrição única, quando configurada e aplicada na migration do provedor relacional, impede que duas contas persistam o mesmo valor de chave dentro da política de igualdade do índice.

Uma violação de unicidade frequentemente se manifesta como DbUpdateException com detalhes específicos do provedor. Isso não é automaticamente o mesmo que DbUpdateConcurrencyException.

Para conflitos de edição da mesma conta e perda de atualizações, outro mecanismo possível é um token de concorrência otimista, como uma coluna de versão.

O teste de uma condição de corrida ou violação relacional precisa utilizar infraestrutura que reproduza o comportamento relevante do banco; o EF Core InMemory não substitui fielmente as restrições relacionais.

O fluxo apresentado na aula não acrescenta handling de concorrência ou restrições de unicidade.

## 32. Novo contrato IUserUpdateOnlyRepository

A interface específica de atualização possui duas operações:

```csharp
public interface IUserUpdateOnlyRepository
{
    Task<User> GetById(long id);

    void Update(User user);
}
```

GetById recupera a entidade que será alterada.

Update prepara a alteração conforme a implementação de persistência.

O tipo do identificador segue a convenção de long do projeto. O professor confirma os nomes e que GetById devolve uma entidade User.

O contrato de escrita é diferente de IUserReadOnlyRepository, usado para consultas como ExistsUserWithEmail.

## 33. Por que recuperar o usuário novamente?

O caso de uso começa com:

```csharp
var loggedUser = await _loggedUser.Get();
```

Então, após validar, faz:

```csharp
var user = await _userUpdateOnlyRepository
    .GetById(loggedUser.Id);
```

À primeira vista, parecem duas consultas de um mesmo recurso.

A distinção é importante: LoggedUser recupera uma entidade AsNoTracking, pois é utilizado amplamente apenas para identificação e leitura.

Já a operação de atualização deseja uma entidade vinculada ao ChangeTracker do DbContext.

O professor preserva o comportamento de leitura de ILoggedUser e cria uma consulta apropriada ao fluxo de escrita.

## 34. A consulta de LoggedUser utiliza AsNoTracking

Relembrando a implementação das aulas 191 e 192:

```csharp
return await _dbContext.Users
    .AsNoTracking()
    .FirstAsync(user =>
        user.UserIdentifier == userIdentifier);
```

O resultado não é rastreado pelo DbContext que executa a consulta.

Esse User é adequado para obter Id, UserIdentifier, Name, Email e outras informações de referência sem gerar automaticamente alterações de persistência.

O caso de uso utiliza o Id e o e-mail atual dessa entidade.

AsNoTracking não torna a classe imutável. O objeto C# continua podendo ter propriedades modificadas; a diferença é que o contexto não rastreia normalmente as mudanças dessa instância obtida por essa consulta.

## 35. GetById com tracking

Na implementação do UserRepository:

```csharp
public async Task<User> GetById(long id)
{
    return await _dbContext.Users
        .FirstAsync(user => user.Id == id);
}
```

O professor não inclui AsNoTracking nessa consulta.

No comportamento padrão de tracking do EF Core utilizado no projeto, a entidade carregada passa a ser acompanhada pelo DbContext.

Se o contexto estiver configurado globalmente com QueryTrackingBehavior.NoTracking, omitir AsNoTracking não seria suficiente para habilitar tracking. Nesse caso, seria necessário AsTracking ou outra estratégia explícita.

O curso utiliza a configuração padrão no cenário demonstrado.

## 36. EF Core: o que é change tracking?

O ChangeTracker registra entidades acompanhadas pelo contexto, seus estados e, conforme a estratégia, os valores necessários para identificar alterações.

```text
Consulta rastreada
    |
    +-- entidade acompanhada pelo DbContext
    |
    +-- atribuir novo Name e Email
    |
    +-- detectar mudanças / marcar estado Modified
    |
    +-- SaveChanges ou SaveChangesAsync
    |
    +-- persistência
```

O estado Unchanged pode representar a entidade recém-carregada. Após a alteração e a detecção das mudanças, a entidade pode ficar Modified.

As queries de leitura sem tracking não incluem a instância recuperada nessa infraestrutura normal de acompanhamento.

## 37. Comparando tracking e AsNoTracking

| Característica | Consulta rastreada | AsNoTracking |
|---|---|---|
| Entidade acompanhada pelo DbContext | Sim, na configuração padrão | Não |
| Detecção de alterações da instância consultada | Sim | Não, sem anexação posterior |
| Uso típico | Consulta seguida de atualização | Leitura sem persistência de mudanças |
| Estado no ChangeTracker | Acompanhado, com estado correspondente | Instância não acompanhada |
| Necessidade de anexar manualmente depois | Normalmente não | Necessário se optar por persistir a própria instância desconectada |

A diferença não está no fato de ser possível alterar propriedades C# nas duas instâncias.

Está em como o EF Core identifica e persiste as mudanças.

## 38. Precisão: AsNoTracking não impossibilita uma atualização

O professor explica que, para a operação UpdateOnly, não quer usar AsNoTracking.

Isso é coerente com a estratégia de consultar e alterar uma entidade rastreada.

Entretanto, não significa que uma entidade desconectada nunca possa ser persistida. O EF Core permite anexá-la ao contexto ou chamar Update para que seja acompanhada.

```csharp
// Exemplo complementar de estratégia desconectada:
var user = await dbContext.Users
    .AsNoTracking()
    .FirstAsync(u => u.Id == id);

user.Name = newName;

dbContext.Users.Update(user);

await dbContext.SaveChangesAsync();
```

Essa estratégia exige cuidado com estados, propriedades marcadas como modificadas, valores originais e possíveis conflitos de identidade com uma instância já rastreada.

A opção escolhida pelo professor é realizar uma consulta rastreada específica para escrita.

## 39. Método Update do repositório

Uma implementação representativa:

```csharp
public void Update(User user)
{
    _dbContext.Users.Update(user);
}
```

O método informa ao EF Core que a entidade deve ser atualizada.

A gravação confirma a chamada de Update no caso de uso e descreve que o repositório possui o mesmo padrão da atualização de despesas. A linha interna exata segue essa reconstrução.

Update por si só não confirma a operação no banco. O Commit subsequente é que aciona a persistência.

## 40. Complemento: Update pode ser redundante com tracking

Quando uma entidade já está sendo rastreada pelo mesmo contexto e suas propriedades são modificadas, o EF Core geralmente consegue detectar as mudanças em SaveChanges.

Por exemplo:

```csharp
var user = await dbContext.Users
    .FirstAsync(u => u.Id == id);

user.Name = newName;
user.Email = newEmail;

await dbContext.SaveChangesAsync();
```

No modo de tracking padrão, não é obrigatório invocar DbSet.Update para esse cenário.

Além disso, Update pode marcar a entidade e, conforme o estado e o grafo, outras propriedades/entidades como modificadas. Isso pode ampliar as alterações persistidas em relação à simples detecção de propriedades alteradas.

No contrato adotado, o professor mantém uma chamada explícita ao repositório de atualização seguida de Commit, preservando o padrão arquitetural utilizado anteriormente.

## 41. Implementação integrada de UserRepository

Trecho representativo da classe após a inclusão da nova interface:

```csharp
internal class UserRepository :
    IUserReadOnlyRepository,
    IUserWriteOnlyRepository,
    IUserUpdateOnlyRepository
{
    private readonly CashFlowDbContext _dbContext;

    public UserRepository(CashFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsUserWithEmail(string email)
    {
        return _dbContext.Users.AnyAsync(
            user => user.Email == email);
    }

    public async Task Add(User user)
    {
        await _dbContext.Users.AddAsync(user);
    }

    public Task<User> GetById(long id)
    {
        return _dbContext.Users.FirstAsync(
            user => user.Id == id);
    }

    public void Update(User user)
    {
        _dbContext.Users.Update(user);
    }

    // Preservar GetUserByEmail e demais métodos já existentes.
}
```

Uma única implementação pode expor interfaces distintas para operações de leitura, cadastro e atualização.

Essa separação permite que um caso de uso declare somente os contratos de que necessita.

Não é necessário copiar a lógica de acesso ao banco em várias classes apenas porque há interfaces separadas.

## 42. Identidade e ausência da entidade em GetById

FirstAsync pressupõe pelo menos um elemento correspondente. Se o usuário não existir mais, lança uma exceção.

Normalmente, a conta já foi localizada anteriormente por ILoggedUser. Contudo, uma conta pode ser removida ou ficar indisponível entre operações concorrentes.

O comportamento da aplicação diante dessa condição deve ser definido. Uma alternativa é FirstOrDefaultAsync, com tratamento explícito da ausência segundo o contrato de autenticação e autorização.

Não foi implementado um novo tratamento de recurso ausente na aula. Não se deve atribuir à gravação um novo retorno 404 nesse cenário.

## 43. Por que o professor não utiliza AutoMapper no Update?

```csharp
user.Name = request.Name;
user.Email = request.Email;
```

São apenas duas propriedades. O código explicita exatamente quais atributos serão alterados.

| Mapeamento manual | AutoMapper |
|---|---|
| Mostra imediatamente quais propriedades serão modificadas | Pode centralizar a configuração de mapeamentos maiores |
| Simples e claro em um contrato pequeno | Útil quando a quantidade de campos e transformações aumenta |
| Ajuda a revisar propriedades editáveis | Precisa de configuração compatível com a regra de atualização |

A decisão não contradiz o uso de AutoMapper em outras partes do projeto.

A alteração manual mantém uma lista explícita dos campos editáveis. Mesmo com AutoMapper, seria necessário preservar identidade, role, senha e outras propriedades internas e verificar o mapa.

Não há uma regra que obrigue a utilização de AutoMapper para qualquer atribuição entre objetos.

## 44. O que deve permanecer inalterado?

A atualização não pode modificar indiscriminadamente a entidade.

| Propriedade | Comportamento neste caso de uso |
|---|---|
| Name | Atualizada |
| Email | Atualizada após as validações |
| Id | Preservada |
| UserIdentifier | Preservada |
| Password | Preservada |
| Role | Preservada |
| Relações de propriedade das despesas | Preservadas |

A request não declara os demais campos, e as atribuições atuam somente sobre Name e Email.

Isso reduz a possibilidade de mass assignment: o cliente não deve poder modificar privilégios, a identidade da conta ou outras propriedades que o contrato não permite.

## 45. Unit of Work: o momento da persistência

```csharp
_userUpdateOnlyRepository.Update(user);

await _unitOfWork.Commit();
```

O padrão do projeto utiliza IUnitOfWork para coordenar a persistência.

O contrato apresentado anteriormente:

```csharp
public interface IUnitOfWork
{
    Task Commit();
}
```

A implementação utiliza SaveChangesAsync do contexto.

O caso de uso aguarda Commit antes de concluir, de modo que o controller somente devolve HTTP 204 após o fluxo de persistência terminar normalmente.

IUnitOfWork não significa que todas as operações anteriores estejam necessariamente em um isolamento transacional que impeça concorrência. A semântica efetiva depende da implementação, do provedor e da transação configurada.

## 46. Configuração das dependências

Na camada Application:

```csharp
services.AddScoped<IUpdateUserUseCase, UpdateUserUseCase>();
```

Na infraestrutura:

```csharp
services.AddScoped<IUserUpdateOnlyRepository, UserRepository>();
```

Os registros de IUserReadOnlyRepository, ILoggedUser e IUnitOfWork já existiam.

A gravação destaca que ambos os novos contratos precisam estar registrados no contêiner.

O lifetime Scoped é representativo da convenção anterior.

**Atenção:** se interfaces distintas forem registradas diretamente para UserRepository com AddScoped, cada registro pode resolver uma instância distinta desse repositório. Isso não necessariamente é um problema se ambos recebem o mesmo DbContext Scoped da requisição. Não se deve presumir que duas resoluções de contratos distintos compartilhem a mesma instância do repositório sem conferir o registro.

## 47. Complemento: por que o DbContext deve ser coerente com a Unit of Work?

Para que a estratégia consulte uma entidade rastreada, modifique a entidade e confirme a atualização, o contexto utilizado pelo repositório e pela unidade de trabalho deve coordenar o mesmo conjunto de alterações.

```text
Escopo da requisição
    ├── UserRepository
    │     └── CashFlowDbContext
    ├── IUnitOfWork
    │     └── mesmo contexto Scoped
    └── UpdateUserUseCase
```

Um contexto desconectado ou outro escopo não compartilha automaticamente o ChangeTracker.

Registrar o DbContext com seu lifetime adequado ao escopo da operação permite que Modify e Commit sejam coordenados.

A aula não muda essa configuração; reaproveita o padrão do projeto.

## 48. Demonstração manual no Swagger

O professor:

1. inicia a API em modo de depuração;
2. realiza login de uma conta existente e obtém um token;
3. autoriza as chamadas no Swagger;
4. executa GET e visualiza os dados iniciais;
5. executa PUT com nome e e-mail diferentes;
6. observa o breakpoint no controller;
7. entra em Execute;
8. recupera o usuário autenticado;
9. executa Validate;
10. observa que o e-mail mudou e que ExistsUserWithEmail devolve false;
11. recupera o usuário com tracking;
12. altera as duas propriedades;
13. executa Update e Commit;
14. recebe HTTP 204;
15. executa GET novamente e observa nome e e-mail atualizados.

A reconstituição não inclui as credenciais, tokens ou dados pessoais específicos do professor.

## 49. O que a demonstração PUT seguido de GET comprova?

A verificação observada é:

```text
GET inicial
    -> nome e e-mail anteriores

PUT autenticado
    -> 204 No Content

GET posterior
    -> novos nome e e-mail
```

O status 204 comprova a resposta de sucesso declarada pela API.

O GET posterior oferece evidência adicional de que os dados atualizados estão disponíveis pelo contrato de leitura após o Commit.

Não foi demonstrada nesta gravação uma tentativa de alteração para um e-mail que já pertence a outra conta, embora a regra tenha sido implementada e explicada.

Os testes automatizados do caso de uso são anunciados para a próxima aula.

## 50. Por que a consulta funciona com o mesmo token após trocar o e-mail?

O CashFlow identifica o usuário autenticado utilizando seu UserIdentifier estável, recuperado da claim configurada no token, conforme as aulas 191 e 192.

A alteração de Name e Email não altera esse identificador.

Assim, na configuração demonstrada, o mesmo token aceito localiza a conta, e a consulta ao banco recupera os valores atualizados.

Isso não significa que qualquer aplicação deva manter todas as sessões válidas após uma troca de e-mail. É uma decisão de segurança conforme a política de autenticação e recuperação de conta.

Se o token contiver claims com nome ou e-mail, essas claims não são automaticamente atualizadas. Um novo token pode ser necessário para refletir mudanças conforme o contrato.

## 51. Complemento: segurança ao alterar o e-mail do login

O e-mail do CashFlow é utilizado no cadastro e no login. Pode também ser utilizado, em sistemas mais completos, para recuperação de conta.

Portanto, alterar esse dado é mais sensível do que simplesmente editar a apresentação do nome.

Como melhoria para uma aplicação de produção, considerar:

- exigir comprovação recente de identidade ou reautenticação, incluindo MFA quando aplicável;
- registrar o endereço proposto como mudança pendente;
- confirmar a posse do novo endereço antes de utilizá-lo como credencial;
- notificar o endereço anteriormente registrado conforme o processo de segurança;
- avaliar a revogação de sessões e tokens de recuperação conforme a política.

As recomendações da OWASP tratam especificamente a troca de e-mail registrado como uma operação que exige controles adicionais.

A aula realiza a atualização direta após token válido, validação de formato e verificação de unicidade. Ela não implementa confirmação do novo endereço nem reautenticação.

## 52. Complemento: preparação para testes unitários da próxima aula

O conjunto de cenários úteis inclui:

| Cenário | Comportamento esperado |
|---|---|
| Nome e e-mail válidos, e-mail alterado e disponível | Concluir sem exceção, atualizar os campos e persistir |
| Nome válido, e-mail inalterado | Não consultar unicidade; atualizar conforme a request |
| Nome vazio | ErrorOnValidationException |
| E-mail vazio | ErrorOnValidationException |
| E-mail em formato inválido | ErrorOnValidationException |
| E-mail novo já cadastrado | ErrorOnValidationException |
| Erro de validação | Não chamar Update nem Commit |

A distinção entre e-mail alterado e inalterado é a regra mais específica do caso de uso.

Assim como na aula 203, testes de sucesso podem verificar as propriedades da entidade fornecida pelo mock. A operação não retorna DTO, então também é possível utilizar NotThrowAsync e verificar as interações relevantes.

Esses cenários são planejamentos e complementos, não testes realizados pelo professor nesta gravação.

## 53. Complemento: verificar que a consulta de unicidade não é necessária

Em um cenário de e-mail inalterado, uma assertion de interação pode verificar o comportamento específico:

```csharp
readRepository.Verify(
    repository =>
        repository.ExistsUserWithEmail(
            It.IsAny<string>()),
    Times.Never());
```

Isso pressupõe que o teste tenha acesso ao Mock<IUserReadOnlyRepository>, que o e-mail da request corresponda ao e-mail atual e que Execute tenha sido executado.

Para um cenário de e-mail alterado:

```csharp
readRepository.Verify(
    repository =>
        repository.ExistsUserWithEmail(request.Email),
    Times.Once());
```

Além do resultado de negócio, essas verificações documentam explicitamente a regra de evitar consulta desnecessária.

O professor ainda não implementou essas assertions; os testes ficam para a próxima aula.

## 54. Resultado observado e continuidade

| Etapa | Evidência |
|---|---|
| Endpoint PUT autenticado | Implementado |
| DTO com Name e Email | Implementado |
| UpdateUserValidator | Implementado |
| Validação condicional de e-mail duplicado | Implementada e explicada |
| IUserUpdateOnlyRepository | Implementado |
| Criação de GetById rastreado | Implementada |
| Update e Commit | Executados na demonstração |
| PUT bem-sucedido | HTTP 204 |
| GET posterior | Nome e e-mail atualizados |
| Testes automatizados | Não demonstrados nesta aula |

O último total confirmado da suíte automatizada permanece **93 de 93 testes aprovados**, da aula 207.

Não houve uma nova execução automatizada da suíte na aula 208.

## 55. Exercícios de revisão

1. Por que o CashFlow separa atualização de perfil e alteração de senha?
2. Qual método HTTP foi escolhido e quais campos são recebidos?
3. Qual é o status esperado quando a atualização funciona?
4. Quais quatro dependências o caso de uso utiliza?
5. Por que a primeira operação é recuperar o usuário logado?
6. Qual o objetivo de passar loggedUser.Email para Validate?
7. Por que ExistsUserWithEmail não deve ser chamado incondicionalmente?
8. O que acontece na tentativa de editar o perfil para um e-mail que já existe em outra conta?
9. EmailAddress garante a existência e a propriedade da caixa postal?
10. Por que a aplicação consulta o usuário novamente através do repositório de atualização?
11. AsNoTracking torna um objeto C# imutável?
12. Uma entidade recuperada sem tracking pode ser atualizada posteriormente?
13. Por que Update pode ser desnecessário se a entidade já estiver sendo rastreada?
14. Qual a função de Commit?
15. Por que uma verificação AnyAsync antes de salvar não garante unicidade numa situação concorrente?
16. Por que o professor optou por atribuir Name e Email manualmente?
17. Quais propriedades devem ser preservadas na atualização?
18. Quais controles adicionais são relevantes para a alteração de um e-mail utilizado como credencial?
19. Por que o teste manual faz GET após PUT?
20. Qual teste garantiria que a consulta de e-mail duplicado não ocorre quando ele não muda?

### Respostas comentadas

1. São operações com contratos e requisitos de segurança distintos; a senha exige validações e hashing próprios.
2. PUT; recebe nome e e-mail no body, com o usuário identificado pelo contexto autenticado.
3. 204 No Content, porque a API comunica o sucesso sem retornar um DTO.
4. ILoggedUser, IUserUpdateOnlyRepository, IUserReadOnlyRepository e IUnitOfWork.
5. Porque é necessário identificar a conta que pode ser alterada e conhecer o e-mail atual.
6. Comparar o endereço atual com o solicitado para decidir se a consulta de unicidade é necessária.
7. Quando o e-mail foi mantido, a própria conta satisfaz a consulta, causando uma rejeição indevida.
8. A consulta indica existência, uma mensagem é adicionada ao ValidationResult e o caso de uso lança ErrorOnValidationException sem persistir a alteração.
9. Não. A validação de formato não comprova existência nem posse do endereço.
10. A entidade fornecida por ILoggedUser é obtida com AsNoTracking. O fluxo escolhe recuperar outra instância apropriada para escrita acompanhada pelo contexto.
11. Não; ela pode ser mutada. AsNoTracking altera o comportamento de acompanhamento pelo EF Core.
12. Sim, por meio de anexação/Update e configuração adequada. O curso utiliza a estratégia de consultar com tracking.
13. Porque o ChangeTracker pode detectar automaticamente mudanças quando SaveChanges é chamado. O professor mantém Update como parte do contrato.
14. Confirmar as alterações rastreadas/preparadas no contexto por meio da unidade de trabalho.
15. Porque duas requisições podem verificar simultaneamente o endereço antes de qualquer commit. Uma restrição única no banco é necessária para garantir a regra nesse cenário.
16. São apenas dois campos, e a atribuição explícita deixa visíveis as propriedades autorizadas para edição.
17. Identidade, senha, role e relacionamentos, entre outros atributos não incluídos na request.
18. Reautenticação, comprovação de posse do novo endereço, notificações e avaliação da política de sessões, conforme o risco e o contrato.
19. Para obter evidência adicional de que os dados atualizados estão acessíveis pela API, e não apenas confiar no 204.
20. Configurar request.Email igual ao endereço atual, executar o caso de uso e verificar ExistsUserWithEmail com Times.Never().

## 56. Mapa mental e conclusão

```text
Atualizar próprio perfil
├── UserController
│   ├── PUT
│   ├── Authorize
│   ├── FromServices -> IUpdateUserUseCase
│   ├── FromBody -> Name, Email
│   └── 204 / 400
├── UpdateUserUseCase
│   ├── ILoggedUser.Get()
│   ├── Validate(request, currentEmail)
│   │   ├── UpdateUserValidator
│   │   │   ├── Name.NotEmpty
│   │   │   ├── Email.NotEmpty
│   │   │   └── EmailAddress
│   │   ├── e-mail mudou?
│   │   │   └── ExistsUserWithEmail
│   │   └── ErrorOnValidationException
│   ├── IUserUpdateOnlyRepository.GetById
│   ├── user.Name = request.Name
│   ├── user.Email = request.Email
│   ├── Update
│   └── IUnitOfWork.Commit
├── EF Core
│   ├── LoggedUser -> AsNoTracking
│   ├── GetById de escrita -> tracking
│   └── persistência via contexto e Unit of Work
├── DI
│   ├── IUpdateUserUseCase -> UpdateUserUseCase
│   └── IUserUpdateOnlyRepository -> UserRepository
└── Demonstração
    ├── PUT -> 204
    ├── GET posterior -> novos dados
    └── testes automatizados na próxima aula
```

O aprendizado central da aula é que a validação de unicidade precisa considerar o contexto da operação. A checagem que funciona para cadastrar um novo usuário não pode ser aplicada cegamente ao próprio endereço de uma conta existente.

Também é essencial separar a entidade utilizada para identificar o usuário de uma entidade adequada para edição conforme a estratégia de tracking. AsNoTracking é uma decisão da consulta, não uma proibição absoluta de modificar ou persistir um objeto.

O fluxo reutiliza a infraestrutura anterior e prepara os testes de validação e persistência da próxima etapa.

## Referências e continuidade

- [Aula 159 — Validação de e-mail duplicado e ValidationFailure](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md)
- [Aula 160 — Persistência do usuário e Unit of Work](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md)
- [Aula 171 — Validação de usuário com FluentValidation](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md)
- [Aula 178 — Teste de e-mail duplicado](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md)
- [Aula 192 — ILoggedUser e contexto HTTP](192_ITokenProvider_HttpContextTokenValue_IHttpContextAccessor_Authorization_Bearer_Range_Trim_DI.md)
- [Aula 193 — Atualização por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md)
- [Aula 203 — Testes de atualização e mutabilidade](203_Testes_UpdateExpenseUseCase_AutoMapper_Tipos_Referencia_Ref_DoPut_HTTP204_400_404.md)
- [Aula 206 — Consulta do perfil](206_Recuperar_Perfil_Usuario_GetProfile_Authorize_ILoggedUser_ResponseUserProfileJson_AutoMapper_DI_Seguranca.md)
- [Aula 207 — Testes do perfil](207_Testes_Perfil_Usuario_GetUserProfileUseCase_LoggedUserBuilder_MapperBuilder_DoGet_JsonDocument_HTTP200.md)
- [FluentValidation — Built-in Validators](https://docs.fluentvalidation.net/en/latest/built-in-validators.html)
- [Microsoft Learn — Tracking e consultas No-Tracking no EF Core](https://learn.microsoft.com/ef/core/querying/tracking)
- [Microsoft Learn — Change Tracking](https://learn.microsoft.com/ef/core/change-tracking/)
- [Microsoft Learn — Collations and case sensitivity](https://learn.microsoft.com/ef/core/miscellaneous/collations-and-case-sensitivity)
- [Microsoft Learn — Índices únicos](https://learn.microsoft.com/ef/core/modeling/indexes)
- [Microsoft Learn — Conflitos de concorrência](https://learn.microsoft.com/ef/core/saving/concurrency)
- [RFC 9110 — Semântica de PUT](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.4)
- [OWASP — Authentication Cheat Sheet, alteração de e-mail registrado](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html#changing-a-users-registered-email-address)
- [OWASP — Email Validation and Verification](https://cheatsheetseries.owasp.org/cheatsheets/Email_Validation_and_Verification_Cheat_Sheet.html)
