# Aula 210 — Alteração de senha: ChangePasswordUseCase, PasswordValidator, BCrypt Verify/Encrypt, rotas PUT e segurança de JWT

> **Objetivo:** implementar a alteração de senha de uma conta autenticada no CashFlow, validar a nova senha com o validator reutilizável, confirmar a senha atual utilizando BCrypt, persistir apenas o novo hash, reutilizar os repositórios existentes e resolver a colisão entre dois endpoints PUT. Compreender a demonstração no Swagger, os retornos HTTP e o efeito da mudança de senha sobre credenciais e tokens já emitidos.
>
> **Pré-requisitos:** [Aula 35 — Rotas únicas e colisão de endpoints](35_Rotas_unicas_e_colisao_de_endpoints.md), [Aula 156 — Validação, generics e SetValidator](156_Cadastro_User_RegisterUserUseCase_FluentValidation_Generics_PropertyValidator_SetValidator.md), [Aula 157 — PasswordValidator e expressões regulares](157_PasswordValidator_Regex_GeneratedRegex_IsValid_MessageFormatter_AppendArgument_String_Interpolation.md), [Aula 158 — BCrypt e IPasswordEncryptor](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md), [Aula 166 — BCrypt Verify e login](166_Login_BCrypt_Verify_GetUserByEmail_InvalidLoginException_HTTP401.md), [Aula 191 — ILoggedUser](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md), [Aula 192 — ITokenProvider e HttpContext](192_ITokenProvider_HttpContextTokenValue_IHttpContextAccessor_Authorization_Bearer_Range_Trim_DI.md), [Aula 208 — Atualização de perfil](208_Atualizar_Perfil_Usuario_UpdateUserUseCase_Validacao_Email_Duplicado_Tracking_IUserUpdateOnlyRepository_UnitOfWork_HTTP204_400.md) e [Aula 209 — Testes de atualização de perfil](209_Testes_UpdateUserValidator_UpdateUserUseCase_UserUpdateOnlyRepositoryBuilder_Moq_DoPut_HTTP204_400.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida integralmente (376 linhas contabilizadas por wc; última fala iniciada em 12min53s). A aula apresenta ChangePassword, RequestChangePasswordJson, ChangePasswordUseCase, ChangePasswordValidator, recuperação do usuário logado, verificação da senha antiga, geração do novo hash, Update e Commit, uma colisão de rotas e sua correção para PUT /api/user/change-password. Demonstra manualmente a troca com retorno 204, a rejeição da credencial anterior no login (401) e a autenticação com a nova senha (200).
>
> **Fidelidade:** os exemplos são reconstruídos da narração e dos padrões anteriores. Os tipos, dependências e operações principais são identificáveis; a ordem literal dos argumentos de construtor, namespaces, nome exato da constante de recurso para senha atual incorreta e registro completo da DI não são integralmente mostrados. O nome PASSWORD_DOES_NOT_MATCH é usado como identificador ilustrativo de recurso e deve ser ajustado ao nome real. A mensagem em português narrada indica que a senha inserida difere da atual. Não são reproduzidos e-mails, nomes de pessoas, senhas, tokens ou hashes da demonstração. As medidas de segurança, mitigação de concorrência, revogação de sessões e testes adicionais estão identificadas como complementos, não como mudanças implementadas na aula. Nenhum código foi compilado ou executado independentemente.

## 1. Evolução das funcionalidades de usuário

O projeto CashFlow já permite criar uma conta, autenticar-se, consultar seu perfil e modificar nome e e-mail. Agora será possível mudar a senha da própria conta.

| Operação | Situação ao final desta aula |
|---|---|
| Registro | Implementado |
| Login | Implementado |
| Consulta do perfil | Implementada e testada |
| Atualização do perfil | Implementada e testada |
| Alteração de senha | Implementada e demonstrada manualmente |
| Testes automatizados da alteração de senha | Próxima aula |
| Exclusão de conta | Etapa posterior |

A última contagem automatizada demonstrada foi de 109 testes aprovados na aula 209. A gravação atual não apresenta nova execução da suíte completa.

## 2. Por que criar um fluxo exclusivo para senha?

Na aula 208, a atualização de perfil aceitava somente Name e Email. Essa decisão evita misturar mudanças cadastrais comuns com uma mudança de credencial.

Alterar a senha requer regras próprias:

- Uma conta autenticada.
- A confirmação da senha atual.
- A validação da nova senha.
- A geração de um novo hash de senha.
- A persistência do hash.
- Em aplicações de produção, uma política apropriada para sessões e tokens após a alteração.

Separar os casos de uso ajuda a guardar cada regra no lugar correto, criar testes específicos e reduzir a chance de atualizar a senha sem validar a credencial anterior.

A alteração não deve aproveitar um mapeamento indiscriminado de todos os campos de User.

## 3. Alteração de senha não é recuperação de senha

| Fluxo | Quando utilizar | Forma de comprovar identidade |
|---|---|---|
| Change password | Usuário autenticado que conhece sua senha atual | Sessão/token válido e verificação da senha atual |
| Forgot password / reset | Usuário que esqueceu a senha ou perdeu acesso | Processo separado, com prova de controle da conta e token de recuperação de uso limitado |
| Troca de senha pelo administrador | Operação administrativa, se existir | Políticas e permissões específicas, auditadas |

A aula implementa somente a primeira situação.

Não se deve tentar adaptar este fluxo eliminando a necessidade de informar a senha atual para atender quem a esqueceu. A recuperação de conta tem outro modelo de ameaça, outra prova de identidade e normalmente um endpoint próprio.

## 4. Visão geral do fluxo de alteração

```mermaid
flowchart TD
    A["PUT /api/user/change-password"] --> B["Autenticação e autorização"]
    B --> C["ChangePasswordUseCase.Execute"]
    C --> D["ILoggedUser.Get"]
    D --> E["ChangePasswordValidator: NewPassword"]
    E --> F["IPasswordEncryptor.Verify: Password atual x hash"]
    F --> G{"Resultado válido?"}
    G -- Não --> H["ErrorOnValidationException"]
    H --> I["HTTP 400"]
    G -- Sim --> J["UserUpdateOnlyRepository.GetById"]
    J --> K["Gerar hash de NewPassword"]
    K --> L["User.Password = novo hash"]
    L --> M["Update"]
    M --> N["UnitOfWork.Commit"]
    N --> O["HTTP 204"]
```

A autenticação do token é anterior à execução protegida do controller. Já a confirmação da senha atual ocorre dentro da regra de negócio.

A operação não devolve User nem um novo token por padrão. A resposta de sucesso é vazia.

## 5. Contrato HTTP do endpoint

| Elemento | Valor |
|---|---|
| Verbo | PUT |
| Caminho | /api/user/change-password |
| Acesso | Autenticado, com Authorize |
| Corpo | RequestChangePasswordJson |
| Campos | Password e NewPassword |
| Sucesso declarado | 204 No Content |
| Erro de validação declarado | 400 Bad Request |

Há outras respostas possíveis no pipeline, como 401 quando o token não é aceito. Os dois status destacados pelo professor descrevem o resultado produzido pelo fluxo de negócio da action, não necessariamente todos os resultados que a API pode gerar.

## 6. RequestChangePasswordJson

O DTO carrega a senha atual e a senha desejada.

```csharp
public class RequestChangePasswordJson
{
    public string Password { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;
}
```

Exemplo de estrutura JSON (valores meramente ilustrativos, não credenciais executáveis):

```json
{
  "password": "<senha atual>",
  "newPassword": "<nova senha>"
}
```

Password e NewPassword são valores diferentes quanto à finalidade, ainda que ambos sejam strings.

| Propriedade | Significado |
|---|---|
| request.Password | Senha informada para confirmar a credencial atual |
| request.NewPassword | Senha que o usuário deseja adotar |
| user.Password | Hash da senha armazenado na entidade |

O nome Password na entidade não significa que o banco guarde a senha em texto puro.

Não há UserId, Email ou Role no DTO: a conta-alvo é determinada pela identidade autenticada.

## 7. Por que informar a senha atual se já existe um JWT?

O token confirma que o servidor reconhece a sessão ou a credencial bearer apresentada. Ele não garante que a pessoa que está utilizando essa sessão seja, neste momento, o titular legítimo da conta.

Imagine que uma pessoa deixe sua sessão aberta em um computador compartilhado. Se qualquer usuário da sessão puder trocar a senha sem confirmação, alguém que encontre o dispositivo desbloqueado poderá alterar a credencial.

A regra adicional exige conhecimento da senha atual. Ela é uma forma de reautenticação para uma operação sensível.

A OWASP recomenda, para alteração de senha, uma sessão autenticada e a confirmação da credencial corrente. A aplicação ainda precisa proteger o token e tratar outros riscos, como comprometimento de dispositivo ou phishing.

## 8. Organização dos arquivos em Application

A pasta ChangePassword é adicionada dentro de Users.

```text
Application/
└── UseCases/
    └── Users/
        ├── Register/
        ├── Profile/
        ├── Update/
        └── ChangePassword/
            ├── IChangePasswordUseCase.cs
            ├── ChangePasswordUseCase.cs
            └── ChangePasswordValidator.cs
```

O DTO pertence à área de requests de comunicação do projeto, enquanto o controller faz parte da API.

A estrutura de pastas segue a narração e os padrões anteriores. O caminho físico exato e o namespace completo devem acompanhar a solução existente.

A classe PasswordValidator<T> permanece compartilhada, para atender registro e alteração de senha.

## 9. Action ChangePassword no UserController

Esta é a versão final da action, já com a rota específica que resolve o problema demonstrado posteriormente.

```csharp
[HttpPut("change-password")]
[Authorize]
[ProducesResponseType(StatusCodes.Status204NoContent)]
[ProducesResponseType(
    typeof(ResponseErrorJson),
    StatusCodes.Status400BadRequest)]
public async Task<IActionResult> ChangePassword(
    [FromServices] IChangePasswordUseCase useCase,
    [FromBody] RequestChangePasswordJson request)
{
    await useCase.Execute(request);

    return NoContent();
}
```

Supondo a rota de controller anteriormente estabelecida, como Route("api/[controller]"), o atributo HttpPut("change-password") acrescenta o segmento ao prefixo api/user.

A action tem poucas responsabilidades: recebe os dados e a implementação do caso de uso, aguarda a operação e devolve a resposta adequada quando ela termina normalmente.

O controller não deve comparar hashes nem acessar diretamente o banco.

## 10. FromServices e FromBody

```csharp
[FromServices] IChangePasswordUseCase useCase,
[FromBody] RequestChangePasswordJson request
```

| Atributo | Origem do argumento |
|---|---|
| FromServices | Contêiner de injeção de dependência |
| FromBody | Corpo HTTP, desserializado conforme as configurações da API |

O cliente não envia uma instância de IChangePasswordUseCase no JSON. O framework solicita ao contêiner a implementação registrada.

O DTO, por outro lado, representa os dados enviados pelo cliente.

Essa separação já foi utilizada nas actions de registro, consulta e atualização.

## 11. IChangePasswordUseCase

```csharp
public interface IChangePasswordUseCase
{
    Task Execute(RequestChangePasswordJson request);
}
```

A operação é assíncrona porque depende de consultas de dados e de persistência.

Ela retorna Task, sem um DTO de resultado. Ao concluir normalmente, permite que o controller retorne NoContent. Se a regra de negócio lançar uma exceção de validação, o tratamento de erros existente deve converter o erro para a resposta esperada.

O caso de uso não retorna diretamente IActionResult ou HttpStatusCode. Esses detalhes pertencem à camada HTTP.

## 12. Dependências do caso de uso

O professor apresenta quatro dependências, todas já disponíveis no projeto.

| Dependência | Finalidade |
|---|---|
| ILoggedUser | Recuperar a conta autenticada |
| IPasswordEncryptor | Verificar a credencial atual e gerar o novo hash |
| IUserUpdateOnlyRepository | Obter o usuário para alteração e solicitar Update |
| IUnitOfWork | Persistir as mudanças por meio de Commit |

Observe que IUserReadOnlyRepository, necessário para verificar unicidade do e-mail no fluxo anterior, não é necessário neste caso.

Não é preciso criar uma nova interface de repositório, adicionar propriedades à entidade ou executar uma migration apenas para trocar a senha; a propriedade Password já existe.

## 13. Registro no contêiner de injeção de dependências

A interface nova precisa ser associada à implementação correspondente no método de configuração de Application.

```csharp
services.AddScoped<
    IChangePasswordUseCase,
    ChangePasswordUseCase>();
```

O nome do método de extensão e o lifetime Scoped seguem as convenções das aulas anteriores; a linha exata não foi lida integralmente na gravação.

O contêiner já deve possuir as dependências de ILoggedUser, IPasswordEncryptor, IUserUpdateOnlyRepository e IUnitOfWork registradas.

Sem o registro de IChangePasswordUseCase, o código pode compilar mas falhar ao resolver o argumento FromServices durante o atendimento da requisição.

Não confunda esse problema de resolução com a colisão de rotas que o professor realmente demonstra.

## 14. Reaproveitamento da política de senhas

A aula 157 criou PasswordValidator<T> para verificar as regras da senha de cadastro.

Em vez de copiar suas regras para ChangePasswordValidator, o professor reutiliza o componente genérico.

```csharp
using FluentValidation;

public class ChangePasswordValidator
    : AbstractValidator<RequestChangePasswordJson>
{
    public ChangePasswordValidator()
    {
        RuleFor(request => request.NewPassword)
            .SetValidator(
                new PasswordValidator<RequestChangePasswordJson>());
    }
}
```

O validator de alteração possui apenas essa regra.

SetValidator conecta um validador reutilizável à propriedade NewPassword, que é uma string.

Se a política de senha for atualizada dentro de PasswordValidator, todas as regras que utilizam esse objeto passam a refletir a implementação atual.

## 15. Entendendo PasswordValidator<T> e generics

O formato da classe criada anteriormente é PropertyValidator<T, string>.

- T representa o tipo do objeto que está sendo validado.
- string representa o tipo da propriedade validada.
- O método IsValid recebe o contexto da validação e o valor da propriedade.
- A mesma política funciona com distintos DTOs que possuem uma propriedade de senha.

```csharp
// Cadastro de conta
RuleFor(request => request.Password)
    .SetValidator(
        new PasswordValidator<RequestRegisterUserJson>());

// Alteração de senha
RuleFor(request => request.NewPassword)
    .SetValidator(
        new PasswordValidator<RequestChangePasswordJson>());
```

A política é a mesma, mas a propriedade e o tipo do contexto são diferentes.

Isso permite mudar a regra em um único lugar, em vez de repetir várias expressões regulares ou condições no código de cadastro, alteração de senha e futuros fluxos de recuperação.

## 16. O que a política do curso verificava?

Relembrando a reconstrução da aula 157, PasswordValidator verifica:

| Requisito didático do curso | Finalidade |
|---|---|
| Não ser nula, vazia ou somente espaços | Exigir um valor utilizável |
| Comprimento mínimo de oito caracteres | Limitar senhas excessivamente curtas |
| Letra maiúscula | Composição |
| Letra minúscula | Composição |
| Dígito | Composição |
| Símbolo especial aceito pela expressão regular | Composição |

A aula anterior utiliza expressões regulares e a mensagem de recurso INVALID_PASSWORD. Os símbolos realmente aceitos dependem da expressão definida na classe; a reconstrução daquela aula apresentava um conjunto específico, e não todos os símbolos existentes.

O professor não redefine essas regras nesta aula. A nova classe utiliza a implementação já pronta.

## 17. Complemento: política didática versus referências modernas

Em sistemas reais, não se deve assumir que uma senha é segura apenas porque combina maiúsculas, minúsculas, números e caracteres especiais.

As orientações atuais de NIST SP 800-63B-4 priorizam comprimento, bloqueio de senhas comuns ou comprometidas, armazenamento robusto e proteção contra tentativas repetidas. Para senha usada como único fator, o mínimo indicado pela norma é de 15 caracteres; no contexto de autenticação multifator, admite-se mínimo de oito caracteres. Essa diretriz estabelece que requisitos adicionais de composição não devem ser impostos.

Isso não significa que seja necessário refatorar o curso agora. As regras didáticas devem ser estudadas conforme implementadas, e as exigências aplicáveis ao sistema de produção devem ser avaliadas separadamente.

Um projeto novo pode centralizar a política para permitir futuras alterações sem duplicá-las em cada caso de uso.

Fonte: [NIST SP 800-63B-4 — Authentication and Authenticator Management](https://pages.nist.gov/800-63-4/sp800-63b.html).

## 18. Por que o validator examina somente NewPassword?

A senha atual precisa ser comparada com a credencial que já existe. Ela não precisa necessariamente atender às novas regras de criação de senhas.

Considere o cenário:

1. Uma conta foi criada antes de a política ficar mais exigente.
2. A senha atual é válida para autenticar a conta, mas não satisfaz a política atual.
3. O usuário deseja migrar para uma senha mais adequada.

Se a aplicação aplicar a política nova também à senha antiga, poderá impedir essa alteração, mesmo que o usuário conheça a credencial correta.

Por isso, as regras têm finalidades diferentes:

- Password: comprovar conhecimento da credencial atual.
- NewPassword: validar se a nova credencial atende à política de criação.

Isso não significa que Password possa ser ignorada; sua verificação deve fazer parte do fluxo.

## 19. IPasswordEncryptor: a abstração existente

Na aula 158 foi criada uma abstração para proteger senhas; na aula 166 ela recebeu a operação utilizada para validar o login.

```csharp
public interface IPasswordEncryptor
{
    string Encrypt(string password);

    bool Verify(string password, string passwordHash);
}
```

| Método | Entrada | Saída |
|---|---|---|
| Encrypt | Senha em texto puro | Representação de hash de senha |
| Verify | Senha candidata e hash existente | Booleano indicando correspondência |

O caso de uso depende da abstração, e não chama diretamente a biblioteca BCrypt.Net-Next.

Assim, é possível trocar a implementação ou simular seu comportamento em testes.

## 20. Precisão: hash de senha não é criptografia reversível

O nome IPasswordEncryptor e o método Encrypt são mantidos por fidelidade ao projeto. Entretanto, BCrypt gera hashes de senha; não é um mecanismo de criptografia reversível.

| Conceito | Criptografia reversível | Hashing de senha |
|---|---|---|
| Objetivo | Proteger dados que precisam ser recuperados | Verificar credenciais sem armazená-las em claro |
| Reversão | Chave e algoritmo apropriados podem recuperar o texto | Não existe operação normal de descriptografia |
| Exemplo | AES | BCrypt, Argon2id, PBKDF2 |
| Uso neste projeto | Não é o mecanismo de armazenamento de senha | Sim |

Um hash resistente e corretamente configurado dificulta a recuperação por tentativa de senhas, mas não torna invulnerável uma credencial fraca. Hashes também são dados sensíveis.

Em uma arquitetura nova, IPasswordHasher e Hash poderiam ser nomes semanticamente mais claros. Não é uma alteração realizada nesta aula.

## 21. Relembrando a implementação BCrypt

```csharp
using BC = global::BCrypt.Net.BCrypt;

public class BCrypt : IPasswordEncryptor
{
    public string Encrypt(string password)
        => BC.HashPassword(password);

    public bool Verify(string password, string passwordHash)
        => BC.Verify(password, passwordHash);
}
```

A classe representa a adaptação da biblioteca à interface do domínio.

O alias BC evita ambiguidade entre o nome da classe própria e o tipo fornecido pela biblioteca.

HashPassword gera a representação que contém as informações necessárias para a verificação, como salt e fator de custo. Verify utiliza a representação existente e a senha candidata para decidir se correspondem.

A senha atual não é recuperada a partir do hash.

## 22. O papel do salt

Salt é um valor aleatório utilizado ao gerar um hash de senha.

Dois hashes da mesma senha podem ser diferentes porque utilizam salts diferentes. Essa propriedade evita que um mesmo resultado seja reaproveitado indiscriminadamente para todas as contas com a mesma senha.

```mermaid
flowchart TD
    A["Mesma senha candidata"] --> B["BCrypt + salt A + custo"]
    A --> C["BCrypt + salt B + custo"]
    B --> D["Hash A"]
    C --> E["Hash B"]
    D -. "Podem ser diferentes" .- E
```

O salt não precisa ser mantido em um campo separado quando a biblioteca já o inclui na representação do hash.

O fator de custo determina parte do trabalho computacional necessário para gerar ou verificar o hash, dificultando tentativas em grande escala. A implementação deve ser configurada conforme o desempenho e os requisitos de segurança do sistema.

## 23. Como comparar corretamente a senha atual?

A verificação no caso de uso utiliza:

```csharp
var passwordMatch = _passwordEncryptor.Verify(
    request.Password,
    loggedUser.Password);
```

A ordem dos parâmetros importa.

- O primeiro é a credencial candidata enviada pelo cliente.
- O segundo é a representação armazenada no banco.

Não deve ser feito:

```csharp
// INCORRETO: compara uma senha em claro com um hash.
bool match = request.Password == loggedUser.Password;
```

Nem:

```csharp
// INCORRETO: gera um hash com novo salt e compara strings.
bool match = _passwordEncryptor.Encrypt(request.Password)
    == loggedUser.Password;
```

Gerar um novo hash e comparar diretamente as duas strings não é um teste confiável de igualdade de senha, porque salts diferentes podem produzir representações diferentes.

A biblioteca oferece Verify justamente para utilizar os parâmetros presentes no hash original.

## 24. Recuperando a identidade autenticada

O fluxo começa com:

```csharp
var loggedUser = await _loggedUser.Get();
```

ILoggedUser obtém a entidade correspondente ao usuário autenticado. Nas aulas anteriores, a identificação utiliza o UserIdentifier presente na claim configurada do JWT e a consulta é feita com AsNoTracking.

Assim, nenhuma ID informada pelo cliente é necessária para especificar a conta a alterar.

A leitura das claims deve ocorrer somente no contexto de um token devidamente validado pelo mecanismo de autenticação. Decodificar um JWT, por si só, não comprova sua autenticidade.

Essa distinção é essencial para que o caso de uso não confie em um identificador falsificado.

## 25. Implementando Validate

A função combina a verificação da política de nova senha com a confirmação da senha atual.

```csharp
using FluentValidation.Results;

private void Validate(
    RequestChangePasswordJson request,
    User loggedUser)
{
    var result = new ChangePasswordValidator()
        .Validate(request);

    var passwordMatch = _passwordEncryptor.Verify(
        request.Password,
        loggedUser.Password);

    if (passwordMatch == false)
    {
        result.Errors.Add(new ValidationFailure(
            string.Empty,
            ResourceErrorMessages.PASSWORD_DOES_NOT_MATCH));
    }

    if (result.IsValid == false)
    {
        var errorMessages = result.Errors
            .Select(error => error.ErrorMessage)
            .ToList();

        throw new ErrorOnValidationException(errorMessages);
    }
}
```

PASSWORD_DOES_NOT_MATCH é um nome ilustrativo de recurso. No projeto real, utilize a constante criada no arquivo de recursos da aula. A narração confirma o sentido da mensagem, não sua grafia como identificador C#.

O fluxo não consulta um repositório dentro de Validate: o usuário já foi recuperado e a biblioteca realiza a verificação de senha.

Como a função retorna void e não usa await, não há razão para transformá-la em async sem uma dependência assíncrona.

## 26. Se a nova senha é inválida, ainda verifica a atual?

Sim, de acordo com a sequência narrada. Primeiro o professor executa o ChangePasswordValidator e guarda o resultado; em seguida, confirma a senha atual, acrescentando uma falha ao resultado quando não corresponde.

Só depois verifica IsValid e lança a exceção caso existam erros.

Isso permite comunicar mais de uma falha em uma mesma resposta, respeitando a política de erros da aplicação.

| Nova senha | Senha atual | Resultado |
|---|---|---|
| Válida | Correta | Prosseguir |
| Inválida | Correta | Erro na nova senha |
| Válida | Incorreta | Erro na senha atual |
| Inválida | Incorreta | Falhas de ambas as verificações |

A tabela representa o comportamento pretendido quando as entradas são processáveis e Verify retorna um booleano. Entradas nulas, hashes inválidos ou falhas de infraestrutura precisam de tratamento apropriado; não se presume que toda chamada à biblioteca sempre retorne false em caso de erro técnico.

## 27. ValidationFailure e ErrorOnValidationException

Assim como na validação de e-mail duplicado, uma regra de negócio externa ao validator pode ser incorporada ao ValidationResult.

```csharp
result.Errors.Add(new ValidationFailure(
    string.Empty,
    ResourceErrorMessages.PASSWORD_DOES_NOT_MATCH));
```

ValidationFailure representa uma violação de validação. O primeiro parâmetro é o nome da propriedade associada, vazio conforme o padrão reconstruído das aulas anteriores. O segundo é a mensagem.

Complemento: pode-se associar a falha explicitamente à propriedade correta:

```csharp
result.Errors.Add(new ValidationFailure(
    nameof(RequestChangePasswordJson.Password),
    ResourceErrorMessages.PASSWORD_DOES_NOT_MATCH));
```

Essa opção melhora a identificação do campo quando o contrato de erros utiliza PropertyName. O CashFlow, nas aulas anteriores, devolve uma lista de mensagens, portanto a associação pode não aparecer na resposta atual.

ErrorOnValidationException centraliza as falhas encontradas, permitindo reaproveitar a infraestrutura de mensagens localizadas e de conversão para HTTP 400.

## 28. Mensagem para a senha atual incorreta

O professor cria uma mensagem indicando que a senha fornecida não coincide com a senha atual.

Exemplo ilustrativo do corpo da resposta:

```json
{
  "errorMessages": [
    "A senha inserida é diferente da senha atual."
  ]
}
```

A tradução real deve ser obtida dos recursos do projeto, conforme a cultura escolhida. Não se reproduz a senha informada na mensagem de erro.

Há uma diferença entre este fluxo e o login: o usuário já está autenticado e solicita uma ação sensível para a própria conta. A indicação de que a senha atual não conferiu pode ser útil à interface.

Ainda assim, convém limitar tentativas de verificação, evitar exposição de dados e revisar o contrato de erro conforme os requisitos de segurança.

## 29. Recuperando a entidade apropriada para atualizar

Depois de Validate terminar sem exceção:

```csharp
var user = await _userUpdateOnlyRepository
    .GetById(loggedUser.Id);
```

Esse método foi criado na aula 208.

```csharp
public interface IUserUpdateOnlyRepository
{
    Task<User> GetById(long id);

    void Update(User user);
}
```

A escolha evita introduzir um repositório específico apenas para alteração de senha.

Usa-se o ID da entidade recuperada pelo serviço de usuário logado, não um ID fornecido pelo cliente.

## 30. AsNoTracking versus consulta rastreada

```csharp
// Representação simplificada da consulta do usuário autenticado.
return await _dbContext.Users
    .AsNoTracking()
    .FirstAsync(user =>
        user.UserIdentifier == userIdentifier);
```

No repositório de atualização:

```csharp
public Task<User> GetById(long id)
{
    return _dbContext.Users
        .FirstAsync(user => user.Id == id);
}
```

Na configuração padrão de tracking do EF Core, a segunda consulta retorna uma entidade rastreada.

| Operação | Tracking | Objetivo no desenho do curso |
|---|---|---|
| ILoggedUser.Get | AsNoTracking | Recuperar informações de identidade |
| GetById no repositório de atualização | Tracking padrão | Recuperar uma entidade para modificar |
| Commit | SaveChangesAsync, conforme a implementação | Persistir os estados e alterações reconhecidos |

A ausência de AsNoTracking implica tracking somente quando o comportamento padrão do contexto também está configurado para tracking. Caso o projeto adote NoTracking global, AsTracking pode ser necessário.

Uma entidade sem tracking ainda pode ser atualizada se for anexada ou marcada adequadamente no contexto. Tracking não é uma exigência universal para toda atualização de EF Core.

## 31. Gerando o novo hash

O código correto é:

```csharp
user.Password = _passwordEncryptor.Encrypt(
    request.NewPassword);
```

Essa é a etapa de mudança da credencial.

Observe qual campo é utilizado:

| Expressão | Resultado |
|---|---|
| Encrypt(request.NewPassword) | Hash da senha pretendida |
| Encrypt(request.Password) | Novo hash da senha antiga; não realiza a mudança desejada |
| user.Password = request.NewPassword | Persiste texto puro; incorreto e inseguro |
| Encrypt(user.Password) | Gera hash de um hash, não do segredo desejado |

A nova senha deve ser transformada antes de ser atribuída à propriedade persistida.

A senha antiga serve somente para verificação. Ela não deve ser gravada novamente por engano.

## 32. Update e Commit

A etapa final reaproveita o repositório de atualização e a unidade de trabalho.

```csharp
_userUpdateOnlyRepository.Update(user);

await _unitOfWork.Commit();
```

A implementação vista anteriormente é semelhante a:

```csharp
public void Update(User user)
{
    _dbContext.Users.Update(user);
}
```

Update comunica ao contexto a operação de atualização. Se a entidade já estiver rastreada, o EF Core pode detectar mudanças nas propriedades por conta própria durante SaveChanges, tornando Update potencialmente redundante. Além disso, Update pode marcar mais propriedades ou entidades do grafo do que a operação realmente precisa.

No desenho do curso, mantém-se o contrato de repositório e Commit.

Commit representa o momento em que a persistência é solicitada. Alterar user.Password em memória não garante que o banco foi modificado.

A unidade de trabalho e o repositório precisam utilizar um contexto coerente para que a alteração seja efetivamente persistida.

## 33. ChangePasswordUseCase completo — reconstrução da aula

```csharp
using FluentValidation.Results;

// Importar os namespaces de RequestChangePasswordJson,
// User, ILoggedUser, IPasswordEncryptor,
// IUserUpdateOnlyRepository, IUnitOfWork,
// ErrorOnValidationException e ResourceErrorMessages.

public class ChangePasswordUseCase : IChangePasswordUseCase
{
    private readonly ILoggedUser _loggedUser;
    private readonly IPasswordEncryptor _passwordEncryptor;
    private readonly IUserUpdateOnlyRepository
        _userUpdateOnlyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ChangePasswordUseCase(
        ILoggedUser loggedUser,
        IPasswordEncryptor passwordEncryptor,
        IUserUpdateOnlyRepository userUpdateOnlyRepository,
        IUnitOfWork unitOfWork)
    {
        _loggedUser = loggedUser;
        _passwordEncryptor = passwordEncryptor;
        _userUpdateOnlyRepository = userUpdateOnlyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Execute(
        RequestChangePasswordJson request)
    {
        var loggedUser = await _loggedUser.Get();

        Validate(request, loggedUser);

        var user = await _userUpdateOnlyRepository
            .GetById(loggedUser.Id);

        user.Password = _passwordEncryptor.Encrypt(
            request.NewPassword);

        _userUpdateOnlyRepository.Update(user);

        await _unitOfWork.Commit();
    }

    private void Validate(
        RequestChangePasswordJson request,
        User loggedUser)
    {
        var result = new ChangePasswordValidator()
            .Validate(request);

        var passwordMatch = _passwordEncryptor.Verify(
            request.Password,
            loggedUser.Password);

        if (passwordMatch == false)
        {
            result.Errors.Add(new ValidationFailure(
                string.Empty,
                ResourceErrorMessages.PASSWORD_DOES_NOT_MATCH));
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
}
```

A ordem do construtor é reconstruída, mas as quatro dependências e a sequência de operações acompanham a narração.

**Atenção:** substituir o nome ilustrativo PASSWORD_DOES_NOT_MATCH pela constante real dos recursos. Os imports e namespaces devem acompanhar o projeto.

## 34. Por que validar antes de modificar?

O caso de uso só recupera a entidade destinada à atualização e gera o novo hash se a validação terminar com sucesso.

Isso diminui efeitos desnecessários para solicitações inválidas.

```text
Erro de validação
    -> Não gerar hash da nova senha
    -> Não executar Update
    -> Não executar Commit

Validação aceita
    -> Recuperar entidade
    -> Gerar hash
    -> Atualizar
    -> Persistir
```

A leitura do usuário autenticado já ocorre antes da validação, pois seu hash é necessário para verificar a senha atual.

Em testes, essa fronteira deve ser observável: uma solicitação inválida não deve realizar a troca de credencial.

## 35. O problema que aparece ao executar o Swagger

O professor inicialmente adiciona um segundo método com HttpPut sem diferenciar a rota.

Exemplo simplificado do estado problemático:

```csharp
[Route("api/[controller]")]
[ApiController]
public class UserController : ControllerBase
{
    [HttpPut]
    public IActionResult UpdateProfile(/* ... */)
    {
        // ...
        return NoContent();
    }

    [HttpPut]
    public IActionResult ChangePassword(/* ... */)
    {
        // ...
        return NoContent();
    }
}
```

As duas actions recebem o mesmo verbo e o mesmo caminho:

| Action | Método | Caminho |
|---|---|---|
| UpdateProfile | PUT | /api/user |
| ChangePassword | PUT | /api/user |

O build termina com sucesso. Entretanto, ao executar a API, o Swagger não consegue gerar corretamente a documentação das duas operações conflitantes.

A narração não lê o texto exato da exceção. O comportamento é compatível com o erro de combinação de método/caminho conflitante no gerador OpenAPI.

## 36. Por que o C# consegue compilar?

A linguagem C# identifica membros de uma classe por suas declarações e regras de assinatura. UpdateProfile e ChangePassword são métodos distintos, portanto não existe necessariamente um erro de compilação.

Já o roteador e o gerador de documentação HTTP precisam identificar operações pela combinação de rota e método HTTP, dentro da configuração de endpoints.

| Camada | Critério |
|---|---|
| C# | Os nomes dos métodos são distintos |
| HTTP/roteamento | As duas actions competem pela mesma operação PUT /api/user |
| OpenAPI/Swagger | Uma combinação de caminho e método deve representar uma operação inequívoca |

Na configuração demonstrada, sem restrições adicionais que distingam os endpoints, o roteamento também pode encontrar mais de um candidato e lançar AmbiguousMatchException ao receber uma requisição correspondente.

É por isso que uma solução pode compilar e ainda assim não funcionar corretamente em runtime.

## 37. Por que nomes das actions e DTOs não resolvem a colisão?

Um cliente HTTP não invoca automaticamente um método C# pelo nome. Ele faz uma requisição a uma URL com um verbo.

```http
PUT /api/user
Content-Type: application/json
```

O tipo do DTO recebido por uma action não cria por si só uma rota distinta. O model binding normalmente ocorre depois da seleção da action.

Sem uma configuração específica, o framework não deve tentar adivinhar se o JSON representa dados de perfil ou de troca de senha para escolher o método.

Esse erro de design é resolvido por um contrato HTTP claro, e não pela renomeação da classe RequestChangePasswordJson.

## 38. Corrigindo com HttpPut("change-password")

```csharp
[HttpPut]
public async Task<IActionResult> UpdateProfile(
    [FromServices] IUpdateUserUseCase useCase,
    [FromBody] RequestUpdateUserJson request)
{
    await useCase.Execute(request);
    return NoContent();
}

[HttpPut("change-password")]
public async Task<IActionResult> ChangePassword(
    [FromServices] IChangePasswordUseCase useCase,
    [FromBody] RequestChangePasswordJson request)
{
    await useCase.Execute(request);
    return NoContent();
}
```

Os atributos de autorização e metadados de resposta foram omitidos apenas neste fragmento comparativo; devem ser preservados em ambas as actions protegidas.

Depois da alteração:

| Método | Caminho | Operação |
|---|---|---|
| GET | /api/user | Consultar perfil |
| PUT | /api/user | Editar perfil |
| PUT | /api/user/change-password | Alterar senha |

O mesmo caminho pode ser utilizado com verbos HTTP diferentes. O problema anterior era a duplicidade da combinação de verbo e caminho para actions que não estavam diferenciadas.

O professor recompila e relata que o Swagger abre normalmente, exibindo o novo endpoint.

## 39. Complemento: PUT e o desenho do nome do endpoint

O curso utiliza PUT /api/user/change-password, uma rota com nome de ação claramente identificado.

Uma alternativa de desenho seria PUT /api/user/password, representando a substituição da credencial do usuário. Outros sistemas utilizam POST para uma operação de alteração que envolve verificação prévia.

Essas escolhas devem seguir as convenções do projeto e o contrato com os clientes.

PUT tem semântica idempotente quanto ao efeito pretendido, mas isso não significa que todas as respostas de requisições repetidas sejam iguais. Após uma alteração bem-sucedida, se o cliente tentar repetir exatamente o mesmo corpo com a senha antiga, essa senha já não corresponderá. A segunda requisição poderá retornar 400.

O contrato desta aula é preservado; essas alternativas não foram implementadas.

## 40. HTTP 204, 400, 401 e demais respostas

| Situação | Resposta esperada |
|---|---|
| Token aceito, senha atual coincide, nova senha válida e alteração concluída | 204 No Content |
| Senha atual incorreta | 400 Bad Request, no contrato do caso de uso apresentado |
| Nova senha inválida | 400 Bad Request |
| Credenciais de autenticação HTTP ausentes ou inválidas | Normalmente 401 Unauthorized |
| Identidade autenticada sem permissão exigida | 403 Forbidden, quando aplicável |
| Falha inesperada de infraestrutura | Tratamento de erro interno segundo a configuração da API |

A senha atual incorreta na requisição protegida não equivale necessariamente à ausência de autenticação HTTP. No contrato do curso, sua rejeição é tratada como falha de validação da operação.

Na action de login, a credencial incorreta gera 401 como já foi definido nas aulas anteriores.

ProducesResponseType descreve os resultados esperados para documentação; não impõe por si só todos os status que o middleware, filtros e demais componentes podem devolver.

## 41. Demonstração no Swagger — preparação

O professor realiza uma sequência manual para comprovar a mudança:

1. Faz login com o e-mail atual da conta e a senha existente.
2. Recebe um token.
3. Configura a autenticação Bearer na interface do Swagger.
4. Abre o endpoint PUT /api/user/change-password.
5. Informa a senha atual e a nova senha.
6. Executa o endpoint com um breakpoint para acompanhar o caso de uso.

A documentação não reproduz os dados pessoais, a senha de demonstração nem o token da gravação. Para testar localmente, use uma conta descartável e credenciais privadas de um ambiente de desenvolvimento.

O corpo da requisição contém senhas sensíveis. Não se deve registrar ou copiar esse corpo integralmente para ferramentas públicas, documentação ou logs.

## 42. Demonstração no debugger

No ponto de interrupção, o professor acompanha a sequência:

| Etapa | Observação narrada |
|---|---|
| Recuperação do usuário logado | A conta correta é encontrada |
| Validação da nova senha | Resultado válido |
| Verify da senha antiga | passwordMatch = true |
| IsValid final | true |
| Recuperação para atualização | GetById no repositório de atualização |
| Encrypt da nova senha | Novo hash produzido |
| Update e Commit | Concluem sem erro na demonstração |
| Retorno da action | 204 No Content |

Ele observa visualmente que a representação de hash mudou no debugger.

No entanto, hashes diferentes, isoladamente, não provam que duas senhas são diferentes ou que a nova senha está correta. O salt pode gerar hashes diferentes até para uma mesma senha. A comprovação funcional ocorre no teste posterior de autenticação.

## 43. Validação manual: login com a senha antiga e a nova

O professor testa o endpoint de login após a alteração.

| Passo | Resultado narrado |
|---|---|
| Login antes de trocar a senha | Token obtido |
| PUT para alteração bem-sucedida | 204 |
| Login usando a senha anterior | 401; credenciais de login rejeitadas |
| Login usando a nova senha | 200; nome e token retornados |


O teste passa pelo fluxo real de verificação do hash no login, o que reforça a evidência de que a credencial anterior deixou de funcionar e de que a nova foi persistida.

Este é um teste manual demonstrado pelo professor. Não equivale ainda a um teste de integração automatizado.

O professor não demonstra nesta gravação as requisições de alteração com senha atual errada ou nova senha inválida.

## 44. O JWT contém a senha?

Não no desenho do CashFlow apresentado anteriormente.

O token contém claims necessárias à identidade e à autorização, junto com informações de validação, como expiração, conforme a configuração.

O UserIdentifier está associado à conta; alterar a senha não precisa modificar esse identificador.

Não devem ser incluídos no payload de um JWT a senha em texto puro, seu hash ou outras credenciais secretas. Um JWT assinado, por si só, não torna seu payload confidencial. Tokens comuns em formato JWS podem ser decodificados sem precisar conhecer a chave de assinatura.

A senha é utilizada no processo de autenticação e de alteração, e não como claim de autorização.

## 45. Por que um token anterior pode continuar válido?

A alteração muda o hash armazenado no banco. Um JWT de acesso já emitido costuma ser validado de acordo com a assinatura, a expiração e demais condições de autenticação configuradas.

Se essa validação não relacionar o token a uma versão de credencial, lista de revogação ou política de sessão, a alteração do hash não revoga automaticamente o token anterior.

```mermaid
flowchart TD
    A["JWT emitido antes da alteração"] --> B["Senha alterada no banco"]
    B --> C{"Validação do token consulta revogação ou versão?"}
    C -- Não --> D["Token pode continuar aceito até expirar"]
    C -- Sim --> E["Token anterior pode ser rejeitado pela política"]
```

O professor explica que, na arquitetura demonstrada, não seria necessário autenticar novamente apenas para continuar utilizando o token existente.

Ele realiza um novo login com a finalidade de comprovar a troca de senha. Não há demonstração na gravação de uma nova requisição protegida utilizando o token antigo, portanto a sobrevivência concreta desse token é uma consequência explicada pelo professor, e não um resultado de teste observado nessa aula.

## 46. Complemento: revogação de sessões após mudança de senha

Em produção, permitir que um token previamente comprometido continue funcionando pode ser indesejável, especialmente se o usuário mudou a senha em resposta a suspeita de invasão.

A política de segurança pode optar por:

- Revogar refresh tokens e sessões de outros dispositivos.
- Usar uma versão de credencial ou security stamp validada nas requisições protegidas.
- Utilizar um mecanismo de revogação ou denylist para tokens emitidos.
- Limitar a validade de access tokens, equilibrando segurança e uso.
- Solicitar uma nova autenticação e, conforme a política, renovar a sessão corrente.

A revogação de refresh tokens impede novas renovações, mas, sozinha, pode não invalidar imediatamente um access token autocontido que já está em circulação.

Uma versão de senha em banco também não produz revogação automática se não for consultada e comparada durante a validação das requisições.

A alteração de senha é uma operação sensível; segurança de sessão precisa ser considerada separadamente do armazenamento da credencial. O curso não implementa revogação nesta gravação.

Referência: [OWASP — JSON Web Token Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/JSON_Web_Token_Cheat_Sheet.html) e [OWASP — Session Management](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html).

## 47. Complemento: entradas nulas e comportamento do Verify

O DTO inicializa Password e NewPassword como string.Empty, mas isso não constitui uma garantia de validade em runtime. Dependendo da model binding e do fluxo, valores ausentes ou nulos podem ser recebidos ou rejeitados antes da action.

A função Validate apresentada utiliza diretamente Request.Password na implementação de Verify. Para tornar a verificação robusta, pode-se tratar entradas ausentes explicitamente, sem aplicar a nova política de composição à senha antiga:

```csharp
var passwordMatch =
    !string.IsNullOrEmpty(request.Password) &&
    _passwordEncryptor.Verify(
        request.Password,
        loggedUser.Password);
```

A expressão usa curto-circuito: Verify é chamado somente quando Password não é nula nem vazia.

A validade do hash armazenado também deve ser preservada pela infraestrutura. Se o hash estiver corrompido, uma falha técnica não deve ser ocultada como um sucesso de autenticação.

Não se deve adicionar Trim, conversão para maiúsculas ou alterações silenciosas de caracteres à senha, pois isso pode transformar a credencial fornecida pelo usuário.

Este guard é uma melhoria sugerida, não um trecho confirmado da gravação.

## 48. Complemento: reutilizar a mesma senha é permitido?

O validator verifica a política da nova senha, e Verify confirma a senha antiga. A gravação não informa uma regra que proíba a igualdade entre as duas.

Por isso, se a mesma senha for enviada nos dois campos e for aceita pela política, a operação pode gerar uma nova representação de hash sem efetivamente mudar o segredo.

Caso o requisito seja rejeitar esse cenário, deve existir uma regra específica e um teste correspondente. Por exemplo, verificar a nova candidata contra o hash atual com a interface de proteção de senhas.

Não se deve comparar o novo hash com o antigo para decidir se as senhas são iguais, pois a representação pode mudar por causa do salt.

Políticas de histórico de senhas ou proibição de reutilização precisam ser avaliadas conforme o risco e a estratégia de autenticação; não fazem parte do fluxo mostrado.

## 49. Complemento: segurança de armazenamento e limites do BCrypt

BCrypt é o algoritmo usado no curso. Para um sistema real, considere os requisitos contemporâneos de armazenamento de senhas e a implementação utilizada.

- Utilize biblioteca apropriada para hashing de senhas, com custo calibrado.
- Não utilize hashes rápidos genéricos, como SHA-256 isolado, como substituto direto de um algoritmo de derivação próprio para senhas.
- A OWASP recomenda Argon2id para novas implementações quando disponível e apropriado. BCrypt é uma opção principalmente para compatibilidade com sistemas existentes.
- Muitas implementações de BCrypt possuem limite de entrada de 72 bytes. Bytes não são necessariamente caracteres, especialmente em UTF-8. Consulte a biblioteca usada e evite truncamento silencioso.
- Caso o sistema precise migrar de algoritmo ou parâmetros, preserve a capacidade de verificar hashes existentes e planeje uma migração segura.

O nome da abstração IPasswordEncryptor permite adaptar a implementação sem acoplar diretamente toda a regra de negócio à biblioteca.

Referência: [OWASP Password Storage Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html).

## 50. Complemento: proteger transporte, logs e tentativas

A solicitação de alteração transporta duas credenciais sensíveis. O hashing no servidor não elimina a necessidade de proteger o que circula entre cliente e API.

| Controle | Finalidade |
|---|---|
| HTTPS/TLS corretamente configurado | Proteger credenciais em trânsito |
| Exclusão de passwords, hashes e tokens dos logs | Evitar vazamento por observabilidade |
| Rate limiting e monitoramento apropriados | Limitar tentativas repetidas e abuso do endpoint |
| Mensagens de erro sem segredos | Comunicar a causa sem revelar credenciais |
| Auditoria da mudança sem conteúdo secreto | Registrar o evento e auxiliar investigações |
| Confirmação adicional conforme o risco | Proteger operações sensíveis em sessões comprometidas |

Não inclua valores de senha em telemetry, exceções, traces, URLs, prints de debugging em produção ou documentação pública.

Ao utilizar Swagger em produção, estabeleça controles adequados de acesso à ferramenta e à própria API. O Swagger não substitui autenticação nem controle de autorização.

## 51. Complemento: concorrência entre duas alterações

A implementação usa uma leitura inicial do usuário para verificar a senha antiga e uma segunda leitura para recuperar uma entidade rastreada.

Uma situação concorrente é possível:

1. Duas requisições obtêm o mesmo hash original.
2. Ambas verificam a senha antiga com sucesso.
3. Cada uma recupera a entidade para atualização.
4. Cada uma tenta persistir um hash diferente.

Sem uma política de concorrência, a última gravação pode sobrescrever a anterior.

Uma proteção mais robusta pode combinar:

- Recuperação da entidade de atualização antes de verificar o hash que será usado como estado esperado.
- Um token de concorrência (por exemplo, rowversion, quando aplicável), vinculado à versão da entidade efetivamente verificada.
- Uma atualização condicional que só seja aceita enquanto o estado de credencial esperado permanecer válido.
- Tratamento adequado de conflito, sem repetir automaticamente uma mudança baseada em uma senha antiga já invalidada.

Adicionar uma versão de concorrência apenas à segunda consulta não necessariamente detecta uma alteração que ocorreu entre a verificação inicial e essa consulta. É necessário vincular a verificação da senha ao estado protegido pela operação de gravação.

Esse cenário é um complemento de arquitetura. A aula não cria uma coluna de concorrência nem demonstra requisições simultâneas.

Referência: [Microsoft Learn — Handling Concurrency Conflicts no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).

## 52. Preparação para testes automatizados da próxima aula

É importante testar em níveis diferentes, como na aula 209.

| Nível | Cenário planejado | Resultado esperado |
|---|---|---|
| Validator | NewPassword válida | IsValid true |
| Validator | NewPassword inválida | Falha da política compartilhada |
| Use case | Senha atual correta e nova válida | Gera hash novo, atualiza e solicita Commit |
| Use case | Senha atual incorreta | ErrorOnValidationException |
| Use case | Nova senha inválida | ErrorOnValidationException |
| Use case | Ambas inválidas | Falhas compatíveis com a validação agregada |
| Use case | Erro de validação | Não gerar novo hash, não atualizar, não persistir |
| Integração | Requisição autenticada e válida | HTTP 204 |
| Integração | Senha atual incorreta | HTTP 400 |
| Integração | Nova senha inválida | HTTP 400 |
| Integração | Token ausente ou inválido | Rejeição pela autenticação |
| Integração | Login após mudança | Senha antiga rejeitada e nova aceita |

Esses são cenários sugeridos. Não devem ser contabilizados como testes implementados ou aprovados pela aula 210.

## 53. Complemento: verificar que somente NewPassword é hasheada

A abstração IPasswordEncryptor permite simular a confirmação e o hash da senha no teste unitário.

Exemplo parcial de preparação com Moq (os nomes das variáveis devem ser definidos pelo teste, utilizando dados fictícios compatíveis com a política):

```csharp
var encryptor = new Mock<IPasswordEncryptor>();

encryptor
    .Setup(service => service.Verify(
        request.Password,
        user.Password))
    .Returns(true);

encryptor
    .Setup(service => service.Encrypt(
        request.NewPassword))
    .Returns("hash-novo-simulado");
```

Após criar o caso de uso com essa dependência e executá-lo com sucesso:

```csharp
user.Password.Should().Be("hash-novo-simulado");

encryptor.Verify(
    service => service.Encrypt(request.NewPassword),
    Times.Once());
```

O valor simulado não é um hash BCrypt válido e não deve ser inserido em banco utilizado pelo login real. Seu propósito é isolar o comportamento do caso de uso.

Um teste mais completo pode garantir que o método Verify recebeu a senha antiga e o hash original, que Encrypt recebeu somente a nova senha e que o Commit foi chamado.

Para provar que a nova credencial funciona com BCrypt de verdade, utilize a implementação real em nível de integração ou teste específico do hasher.

## 54. Armadilhas frequentes

| Problema | Efeito | Abordagem correta |
|---|---|---|
| Esquecer Authorize | Endpoint sensível pode não exigir autenticação | Proteger a action |
| Esquecer registro na DI | Falha ao resolver o use case | Registrar interface e implementação |
| Criar duas actions HttpPut com mesma rota | Colisão na documentação/roteamento | Definir change-password |
| Aplicar política nova à senha antiga | Impedir mudança de credencial legada válida | Verificar a senha antiga contra o hash |
| Comparar senha e hash como strings | Verificação incorreta | Utilizar Verify |
| Regerar hash e comparar representações | Salt torna a comparação inadequada | Utilizar Verify |
| Hashear request.Password ao atualizar | Mantém a credencial anterior | Hashear request.NewPassword |
| Salvar a nova senha em texto puro | Exposição crítica de credenciais | Armazenar somente o hash apropriado |
| Esquecer Commit | Mudança em memória sem persistência garantida | Concluir a unidade de trabalho |
| Presumir revogação automática do JWT | Sessões anteriores podem continuar válidas | Definir política de revogação |
| Considerar hashes diferentes prova de senhas diferentes | Conclusão incorreta | Verificar as credenciais com o hasher |
| Registrar request completa | Vazamento de senhas | Redação de campos secretos e controles de logs |

## 55. Exercícios de revisão

**1. Por que existe um endpoint específico para alterar senha, em vez de incluir Password no UpdateProfile?**

Porque a troca de credencial tem validações e riscos próprios, como confirmação da senha atual e geração de um novo hash.

**2. Qual é a rota final da alteração de senha?**

PUT /api/user/change-password.

**3. Quais são os campos de RequestChangePasswordJson?**

Password, a senha atual informada, e NewPassword, a nova senha desejada.

**4. Por que a conta não é identificada por um ID recebido no corpo?**

Porque a identidade provém do usuário autenticado, recuperado por ILoggedUser.

**5. Qual a finalidade de PasswordValidator<T>?**

Reutilizar a mesma política de criação de senhas em diferentes DTOs, sem duplicar regras.

**6. Por que ChangePasswordValidator valida NewPassword, e não aplica a mesma política à senha atual?**

A senha atual precisa coincidir com a credencial cadastrada, inclusive quando uma política anterior era menos exigente. A nova senha precisa satisfazer a política atual.

**7. Qual operação confirma a senha anterior?**

IPasswordEncryptor.Verify(request.Password, loggedUser.Password).

**8. O BCrypt permite descriptografar normalmente a senha armazenada?**

Não. O BCrypt proporciona verificação de credencial contra um hash de senha. Não há uma chave de descriptografia do hash.

**9. Por que gerar duas vezes um hash da mesma senha pode produzir strings diferentes?**

Porque a geração pode utilizar salts distintos.

**10. A nova senha deve ser atribuída diretamente a User.Password?**

Não. Deve ser gerado o hash da nova senha e somente essa representação deve ser persistida.

**11. Para que serve ValidationFailure neste fluxo?**

Adicionar ao resultado de validação a falha de correspondência da senha atual, permitindo agregar as mensagens.

**12. Quando a função Validate lança ErrorOnValidationException?**

Quando o resultado final contém uma ou mais falhas.

**13. Por que o caso de uso utiliza GetById do repositório de atualização?**

Para recuperar a entidade apropriada à modificação, normalmente rastreada pelo contexto do EF Core no desenho do curso.

**14. É verdade que uma entidade obtida com AsNoTracking nunca pode ser atualizada?**

Não. Ela pode ser anexada ou marcada de maneira apropriada, embora não esteja automaticamente rastreada pela consulta inicial.

**15. Para que serve IUnitOfWork.Commit?**

Solicitar a persistência das alterações da unidade de trabalho no banco.

**16. Por que o Swagger falhou mesmo com build bem-sucedido?**

As actions de atualização de perfil e alteração de senha utilizavam duas definições PUT com o mesmo caminho, gerando conflito em runtime/documentação.

**17. Qual foi a correção demonstrada?**

Adicionar o segmento change-password ao atributo HttpPut da nova action.

**18. Qual status é esperado quando a alteração termina com sucesso?**

204 No Content.

**19. Qual status o professor obteve ao tentar autenticar com a senha antiga depois da troca?**

401, conforme o contrato do endpoint de login.

**20. O que comprovou funcionalmente a mudança de senha na demonstração?**

A senha anterior deixou de ser aceita no login, enquanto a nova permitiu autenticar e obter um token.

**21. Alterar a senha revoga automaticamente todos os JWTs anteriores?**

Não. Isso depende da política de validação de tokens, revogação e gerenciamento de sessões.

**22. Quantos testes automatizados foram confirmados nesta aula?**

Nenhum novo resultado foi demonstrado. A contagem anterior era 109 testes aprovados, e os testes de alteração de senha foram anunciados para a próxima aula.

## 56. Mapa mental e conclusão

```mermaid
mindmap
  root((Alterar senha))
    API
      Authorize
      PUT api/user/change-password
      204 No Content
      400 Bad Request
    Request
      Password atual
      NewPassword
    Use case
      ILoggedUser
      ChangePasswordValidator
        PasswordValidator reutilizado
      Verify senha atual
      ValidationFailure
      ErrorOnValidationException
      GetById com tracking
      Encrypt nova senha
      Update
      Commit
    BCrypt
      Hash nao reversivel
      Salt
      Custo
    Colisao de rotas
      Dois PUT api/user
      Rota especifica
    Demonstracao
      PUT 204
      Login antigo 401
      Login novo 200
    Seguranca adicional
      Protecao de logs
      Validacao de tokens
      Revogacao de sessoes
      Concorrencia
    Proxima aula
      Testes automatizados
```

A alteração de senha foi construída sem criar novos métodos de repositório. O curso reutiliza a abstração de proteção de senha, a política de validação genérica, o serviço de identidade, o repositório de atualização e a unidade de trabalho.

O conceito mais importante é a distinção entre verificar a senha atual contra um hash existente e gerar um novo hash a partir da nova senha. A outra lição prática da gravação é que a organização das rotas HTTP pode provocar falhas em runtime mesmo quando o código C# compila.

A demonstração manual confirma os resultados de login após a troca. Os testes automatizados ficam para a próxima etapa.

### Referências técnicas complementares

- [Microsoft Learn — Roteamento de actions no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/mvc/controllers/routing)
- [Microsoft Learn — Tracking e No-Tracking no Entity Framework Core](https://learn.microsoft.com/pt-br/ef/core/querying/tracking)
- [Microsoft Learn — Conflitos de concorrência no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)
- [FluentValidation — Validadores personalizados](https://docs.fluentvalidation.net/en/latest/custom-validators.html)
- [RFC 9110 — Semântica HTTP](https://www.rfc-editor.org/rfc/rfc9110.html)
- [Swashbuckle — Exemplo de conflito de método/caminho na geração Swagger](https://github.com/domaindrivendev/Swashbuckle.AspNetCore/issues/2270)
- [BCrypt.Net-Next — documentação e repositório](https://github.com/BcryptNet/bcrypt.net)
- [OWASP — Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html)
- [OWASP — Password Storage Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html)
- [OWASP — JSON Web Token Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/JSON_Web_Token_Cheat_Sheet.html)
- [OWASP — Session Management Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html)
- [NIST SP 800-63B-4 — Authentication and Authenticator Management](https://pages.nist.gov/800-63-4/sp800-63b.html)
