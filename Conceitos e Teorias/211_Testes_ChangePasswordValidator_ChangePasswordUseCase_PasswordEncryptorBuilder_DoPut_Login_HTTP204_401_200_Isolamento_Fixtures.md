# Aula 211 — Testes de alteração de senha: ChangePasswordValidator, ChangePasswordUseCase, PasswordEncryptorBuilder, login após PUT e isolamento de fixtures

> **Objetivo:** concluir o fluxo de mudança de senha implementado na aula 210, testando a nova senha, a confirmação da credencial atual, o sucesso e as falhas do caso de uso, e os resultados HTTP do fluxo de integração. Compreender por que os testes que modificam a senha no banco podem interferir uns nos outros, como reutilizar a senha original preparada na factory e por que a ordem de execução não deve definir se um teste passa ou falha.
>
> **Pré-requisitos:** [Aula 171 — Testes do RegisterUserValidator](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md), [Aula 172 — Testes de PasswordValidator](172_FluentValidation_When_ApplyConditionTo_CurrentValidator_Testes_PasswordValidator_ValidationContext.md), [Aula 180 — PasswordEncryptorBuilder e Verify](180_Testes_Unitarios_DoLoginUseCase_PasswordEncryptorBuilder_Verify_Moq_Parametros_Opcionais_Cenarios.md), [Aula 184 — EF Core InMemory nos testes](184_Testes_de_Integracao_EFCore_InMemory_ConfigureServices_AddDbContext_ServiceProvider_Isolamento.md), [Aula 189 — CultureInlineDataTest](189_Testes_de_Integracao_ClassData_CultureInlineDataTest_IEnumerable_IEnumerator_Yield_Return.md), [Aula 190 — Seeding e teste de login](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md), [Aula 198 — CashFlowClassFixture](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md), [Aula 201 — UserIdentityManager e factory](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md), [Aula 202 — Fixtures, paralelismo e isolamento](202_Testes_DeleteExpense_NotThrowAsync_DoDelete_HTTP204_404_xUnit_Fixtures_Paralelismo_Isolamento.md), [Aula 209 — Testes de atualização do perfil](209_Testes_UpdateUserValidator_UpdateUserUseCase_UserUpdateOnlyRepositoryBuilder_Moq_DoPut_HTTP204_400.md) e [Aula 210 — Alteração de senha](210_Alterar_Senha_ChangePasswordUseCase_PasswordValidator_BCrypt_Verify_Encrypt_Colisao_Rotas_PUT_JWT_HTTP204_400.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida integralmente (529 linhas contabilizadas por wc; última fala iniciada em 15min50s). O professor apresenta dois métodos de teste no validator (sucesso e três entradas inválidas parametrizadas), três métodos no caso de uso (sucesso, nova senha vazia e senha atual diferente), e dois na integração (sucesso com PUT e dois logins posteriores; erro de senha atual incorreta). Demonstra um exemplo de teste potencialmente instável quando compartilha a conta alterada por outro teste. Ao final informa 121 casos aprovados.
>
> **Fidelidade:** os trechos C# são reconstruções da narração e do padrão das aulas anteriores, não cópias literais do código exibido. Os nomes RequestChangePasswordJsonBuilder, ChangePasswordValidatorTest, ChangePasswordUseCaseTest, ChangePasswordTest, CreateUseCase e a utilização de PasswordEncryptorBuilder são identificáveis; namespaces, nome literal dos métodos de erro, usuário escolhido na factory, prefixo exato do Faker e quantidade exata de culturas no método da integração não são integralmente verbalizados. O prefixo !Aa1, os quatro idiomas das aulas anteriores e User_Team_Member são exemplos coerentes com o contexto. A constante PASSWORD_DOES_NOT_MATCH representa o nome ilustrativo da mensagem de senha incorreta, como na aula 210; deve ser substituída pelo identificador real existente no projeto. INVALID_PASSWORD vem da reconstrução da aula 157. A expressão "banco de dados real" é utilizada pelo professor no sentido de que o teste exercita o estado da aplicação, não apenas um mock de repositório; a configuração anteriormente documentada utiliza EF Core InMemory, e não há evidência na transcrição de nova configuração de banco relacional. Nenhum exemplo foi compilado ou executado independentemente. Os complementos sobre determinismo, fixtures, verificação de interações, limites de InMemory e segurança de credenciais são separados da implementação narrada.

## 1. O que está sendo concluído?

Na aula 210 foi implementada a alteração da senha através de PUT /api/user/change-password. O professor demonstrou manualmente o resultado: o login deixou de aceitar a senha anterior e passou a aceitar a nova.

Agora a finalidade é transformar essas verificações em testes automatizados para detectar regressões.

| Operação | Situação após a aula |
|---|---|
| Registro e login | Implementados e testados anteriormente |
| Consulta de perfil | Implementada e testada |
| Atualização de nome e e-mail | Implementada e testada |
| Alteração de senha | Implementada na aula 210 e testada nesta aula |
| Exclusão de conta | Etapa posterior |

Não é criado um novo endpoint nem uma nova regra de alteração de senha nesta gravação.

## 2. Os três níveis de teste

| Projeto | Componente | Responsabilidade |
|---|---|---|
| Validators.Test | ChangePasswordValidator | Aplicação da política de nova senha |
| UseCases.Test | ChangePasswordUseCase | Confirmação da senha atual, atualização e tratamento de falhas |
| WebApi.Test | PUT /api/user/change-password e fluxo de login | Comportamento da API e estado observado por requisições reais ao ambiente de teste |

A divisão segue a organização das aulas anteriores. Os testes do validator também são unitários, pois exercitam diretamente uma unidade com dependências simples.

O caso de uso utiliza a implementação real do validator e doubles das dependências de infraestrutura. Já a integração percorre o pipeline HTTP, utiliza os serviços configurados pela aplicação de teste e altera o estado do banco utilizado pela fixture.

Cada nível responde a uma pergunta diferente. Uma regra de validação pode funcionar isoladamente, mas não ser chamada pelo caso de uso; um caso de uso pode funcionar com mocks, mas falhar quando executado por um controller ou repositório real.

## 3. Fluxo de execução que será verificado

```mermaid
flowchart TD
    A["PUT /api/user/change-password"] --> B["Autenticação"]
    B --> C["ChangePasswordUseCase"]
    C --> D["ILoggedUser.Get"]
    D --> E["ChangePasswordValidator"]
    E --> F["IPasswordEncryptor.Verify"]
    F --> G{"Validação sem erros?"}
    G -- Não --> H["ErrorOnValidationException"]
    H --> I["400 Bad Request"]
    G -- Sim --> J["GetById para atualização"]
    J --> K["Encrypt(NewPassword)"]
    K --> L["Update e Commit"]
    L --> M["204 No Content"]
    M --> N["Login com senha antiga: 401"]
    M --> O["Login com senha nova: 200"]
```

Os últimos dois passos pertencem ao teste de sucesso da API, não à implementação interna do endpoint de alteração.

## 4. Organização das classes de teste

```text
tests/
├── Validators.Test/
│   └── Users/
│       └── ChangePassword/
│           └── ChangePasswordValidatorTest.cs
├── UseCases.Test/
│   └── Users/
│       └── ChangePassword/
│           └── ChangePasswordUseCaseTest.cs
├── WebApi.Test/
│   └── Users/
│       └── ChangePassword/
│           └── ChangePasswordTest.cs
└── CommonTestUtilities/
    ├── Requests/
    │   └── RequestChangePasswordJsonBuilder.cs
    ├── Entities/
    │   └── UserBuilder.cs
    ├── Cryptography/
    │   └── PasswordEncryptorBuilder.cs
    └── ... demais builders
```

Os diretórios do projeto de utilitários são ilustrativos; preserve a nomenclatura e os namespaces da solução.

Os nomes de teste seguem a convenção de acrescentar Test ao nome do componente testado. O professor cria uma pasta ChangePassword nos projetos correspondentes.

## 5. Relembrando RequestChangePasswordJson

```csharp
public class RequestChangePasswordJson
{
    public string Password { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;
}
```

| Campo | Finalidade |
|---|---|
| Password | Senha atual em texto puro, fornecida para confirmação |
| NewPassword | Nova senha em texto puro, a ser validada e hasheada |

O nome User.Password na entidade representa o hash persistido, e não o valor que deve ser enviado no JSON ao endpoint.

Essa diferença torna-se especialmente importante nos testes de integração, porque a comparação utilizará BCrypt efetivamente, e não um resultado simulado.

## 6. RequestChangePasswordJsonBuilder com Bogus

O professor cria um novo builder para gerar as duas propriedades.

```csharp
using Bogus;

public static class RequestChangePasswordJsonBuilder
{
    public static RequestChangePasswordJson Build()
    {
        return new Faker<RequestChangePasswordJson>()
            .RuleFor(
                request => request.Password,
                faker => faker.Internet.Password())
            .RuleFor(
                request => request.NewPassword,
                faker => faker.Internet.Password(
                    prefix: "!Aa1"))
            .Generate();
    }
}
```

O exemplo usa o prefixo ilustrativo !Aa1, já empregado na aula 171. O objetivo do prefixo é inserir explicitamente símbolos e categorias de caracteres que a política de senha do curso exige.

A nova senha é gerada em condição normalmente válida, para que cada teste possa alterar somente a propriedade que deseja invalidar.

A senha atual recebe um valor aleatório do Faker. O builder não verifica o banco e não promete que o valor corresponda à credencial de algum usuário.

## 7. Por que o builder gera duas senhas de maneiras diferentes?

As propriedades obedecem a responsabilidades distintas.

- Password não é uma senha recém-criada. O sistema precisa verificar se ela corresponde ao hash atual.
- NewPassword deve satisfazer a política vigente de criação de senha.

Por isso, um prefixo que garante caracteres exigidos pela política é apropriado para NewPassword, mas não é necessário para preencher aleatoriamente Password no teste unitário.

No fluxo de integração bem-sucedido, a propriedade Password gerada pelo builder terá que ser sobrescrita pela senha correta da conta.

Para fins do teste, os dados são fictícios; não utilize senhas reais de usuários ou credenciais de produção.

## 8. Reaproveitamento de PasswordValidator<T>

Na aula 210, ChangePasswordValidator foi implementado assim:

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

A classe delega a verificação da nova senha ao componente genérico já testado nas aulas de cadastro.

O mecanismo de reaproveitamento é o mesmo da classe RegisterUserValidator, que associa a política à propriedade Password do seu próprio DTO.

Isso não significa que as duas classes sejam idênticas; a propriedade validada é diferente.

## 9. Por que testar um validator que possui apenas uma regra?

Uma regra simples ainda pode apresentar regressões. Por exemplo:

- Alguém pode remover a chamada SetValidator.
- A regra pode ser aplicada à propriedade Password em vez de NewPassword.
- Um callback ou condição pode impedir a execução da validação.
- Uma mudança de configuração pode alterar o resultado esperado.

Os testes detalhados de PasswordValidator<T> verificam a política compartilhada. Os testes de ChangePasswordValidator verificam se a política é aplicada ao DTO correto.

Por isso, o professor decide criar um teste de sucesso e um teste parametrizado de falha, sem repetir toda a matriz de caracteres e comprimento já exercitada anteriormente.

Não é necessário buscar cobertura cega de todas as classes por meio de duplicação de cenários, mas é útil detectar que a conexão entre o componente reutilizável e o DTO permaneceu correta.

## 10. Validator — cenário de sucesso

```csharp
[Fact]
public void Success()
{
    // Arrange
    var validator = new ChangePasswordValidator();
    var request = RequestChangePasswordJsonBuilder.Build();

    // Act
    var result = validator.Validate(request);

    // Assert
    result.IsValid.Should().BeTrue();
}
```

Esse teste não consulta o banco e não verifica se Password é a senha atual de alguém. Ele exercita exclusivamente ChangePasswordValidator.

Seu principal requisito é que NewPassword satisfaça a política compartilhada.

A operação Validate retorna um ValidationResult, que reúne falhas de validação e indica se a solicitação foi considerada válida.

## 11. Validator — nova senha vazia, espaços ou null

```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData(null)]
public void Error_NewPassword_Empty(string? newPassword)
{
    var validator = new ChangePasswordValidator();
    var request = RequestChangePasswordJsonBuilder.Build();

    request.NewPassword = newPassword!;

    var result = validator.Validate(request);

    result.IsValid.Should().BeFalse();
    result.Errors.Should().ContainSingle()
        .Which.ErrorMessage.Should()
        .Be(ResourceErrorMessages.INVALID_PASSWORD);
}
```

A transcrição confirma os três grupos de entrada: string vazia, espaços e null. Os valores exatos de espaços são ilustrativos.

O nome INVALID_PASSWORD segue a mensagem de recurso anteriormente utilizada no PasswordValidator.

O operador null-forgiving (!) suprime a advertência da análise estática ao atribuir um valor potencialmente nulo a uma propriedade string não anulável. Ele não muda o valor em runtime. Esse é justamente o comportamento desejado para testar a entrada inválida.

## 12. Fact, Theory e número de casos

O primeiro método usa Fact e representa um caso de teste. O segundo tem três InlineData.

| Função | Casos |
|---|---:|
| Success | 1 |
| Error_NewPassword_Empty | 3 |
| Total de casos de validator desta aula | 4 |

Assim, duas funções produzem quatro casos de teste.

Cada InlineData é uma execução independente em que o xUnit fornece os argumentos ao método anotado com Theory.

Isso explica por que a quantidade de funções escritas não corresponde necessariamente à quantidade exibida pelo Test Explorer.

## 13. O que uma assertion de erro precisa confirmar?

A verificação desejada pelo professor tem três aspectos:

```csharp
result.IsValid.Should().BeFalse();

result.Errors.Should().ContainSingle()
    .Which.ErrorMessage.Should()
    .Be(ResourceErrorMessages.INVALID_PASSWORD);
```

| Assertion | O que comprova |
|---|---|
| IsValid false | A entrada foi rejeitada |
| ContainSingle | Existe exatamente uma falha |
| ErrorMessage | A falha representa o motivo planejado |

Apenas verificar IsValid == false não garante que o erro seja o esperado. Outra regra incorreta poderia produzir uma falha e fazer o teste passar pelo motivo errado.

Complemento: a propriedade responsável também pode ser verificada.

```csharp
var failure = result.Errors.Should().ContainSingle().Which;

failure.PropertyName.Should()
    .Be(nameof(RequestChangePasswordJson.NewPassword));
```

Essa assertion reforça que o validador foi associado ao campo NewPassword, não ao campo Password.

## 14. ChangePasswordValidatorTest consolidado

```csharp
using FluentAssertions;
using Xunit;

// Importar ChangePasswordValidator,
// RequestChangePasswordJsonBuilder, DTO e ResourceErrorMessages.

public class ChangePasswordValidatorTest
{
    [Fact]
    public void Success()
    {
        var validator = new ChangePasswordValidator();
        var request = RequestChangePasswordJsonBuilder.Build();

        var result = validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Error_NewPassword_Empty(string? newPassword)
    {
        var validator = new ChangePasswordValidator();
        var request = RequestChangePasswordJsonBuilder.Build();

        request.NewPassword = newPassword!;

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();

        result.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should()
            .Be(ResourceErrorMessages.INVALID_PASSWORD);
    }
}
```

Esses são os dois métodos narrados.

Não são necessários mocks de ILoggedUser ou IPasswordEncryptor para esse nível. A senha atual não é comparada no validator.

## 15. O que os testes unitários do caso de uso precisam simular?

ChangePasswordUseCase depende de quatro interfaces:

| Dependência | Responsabilidade | Builder |
|---|---|---|
| ILoggedUser | Disponibilizar a conta autenticada | LoggedUserBuilder |
| IPasswordEncryptor | Simular Verify e Encrypt | PasswordEncryptorBuilder |
| IUserUpdateOnlyRepository | Retornar a entidade para atualização e simular Update | UserUpdateOnlyRepositoryBuilder |
| IUnitOfWork | Simular Commit | UnitOfWorkBuilder |

Todas já existem no projeto.

A validação da nova senha é realizada com o validator real, pois o caso de uso cria internamente essa classe na implementação da aula 210.

O teste não precisa iniciar um servidor HTTP, gerar tokens reais, acessar o banco ou executar BCrypt para comprovar as regras do caso de uso.

## 16. Relembrando LoggedUserBuilder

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

O mock não autentica um token nem consulta uma tabela de usuários. Ele devolve a entidade definida pelo teste.

Esse comportamento permite controlar a identidade que a operação vai alterar.

A autenticação é uma preocupação exercitada em outro nível; não se deve concluir a partir desse mock que existe uma sessão JWT real.

## 17. Reutilizando UserUpdateOnlyRepositoryBuilder

Na aula 209 foi criado o builder de atualização de usuário.

```csharp
public class UserUpdateOnlyRepositoryBuilder
{
    public static IUserUpdateOnlyRepository Build(User user)
    {
        var mock = new Mock<IUserUpdateOnlyRepository>();

        mock.Setup(repository =>
                repository.GetById(user.Id))
            .ReturnsAsync(user);

        return mock.Object;
    }
}
```

O teste entrega uma entidade User para que o caso de uso possa recuperá-la através de GetById.

A mesma instância é fornecida também ao LoggedUserBuilder. Isso deixa alterações na entidade observáveis pelo teste, embora a implementação real com AsNoTracking e consulta rastreada possa materializar duas instâncias distintas.

Moq aceita a chamada ao método void Update no comportamento Loose. Para assegurar que Update foi chamado, é necessária uma assertion de interação, como Verify.

## 18. Reutilizando UnitOfWorkBuilder

```csharp
public class UnitOfWorkBuilder
{
    public static IUnitOfWork Build()
    {
        var mock = new Mock<IUnitOfWork>();

        mock.Setup(unitOfWork => unitOfWork.Commit())
            .Returns(Task.CompletedTask);

        return mock.Object;
    }
}
```

O método Commit do mock simula uma operação assíncrona que termina sem falhar.

Não há persistência real nesse teste.

Se o teste verificar apenas que Execute não lançou exceção, uma regressão que remova Commit talvez não seja detectada. Uma melhoria possível é guardar o Mock<IUnitOfWork> para utilizar Verify, conforme os complementos mais adiante.

## 19. Reutilizando PasswordEncryptorBuilder

A aula 180 apresentou o builder de IPasswordEncryptor com a configuração de um comportamento padrão para Encrypt e opcionalmente de um Verify bem-sucedido.

```csharp
using Moq;

public class PasswordEncryptorBuilder
{
    private readonly Mock<IPasswordEncryptor> _mock;

    public PasswordEncryptorBuilder()
    {
        _mock = new Mock<IPasswordEncryptor>();

        _mock.Setup(encryptor =>
                encryptor.Encrypt(It.IsAny<string>()))
            .Returns("hash-ficticio");
    }

    public PasswordEncryptorBuilder Verify(string? password)
    {
        if (!string.IsNullOrWhiteSpace(password))
        {
            _mock.Setup(encryptor =>
                    encryptor.Verify(
                        password,
                        It.IsAny<string>()))
                .Returns(true);
        }

        return this;
    }

    public IPasswordEncryptor Build()
    {
        return _mock.Object;
    }
}
```

O retorno hash-ficticio é um artefato do mock, não uma representação válida de BCrypt para persistir em dados usados pelo login real.

O builder já oferece o comportamento necessário para esta aula, sem precisar executar o algoritmo de hashing.

## 20. Por que Verify é configurado com password opcional?

Quando o teste precisa simular a senha atual correta, informa ao builder qual string deve ser aceita.

```csharp
var encryptor = new PasswordEncryptorBuilder()
    .Verify(request.Password)
    .Build();
```

Se password for nulo, vazio ou apenas espaços, o builder não configura a correspondência bem-sucedida.

```csharp
var encryptor = new PasswordEncryptorBuilder()
    .Verify(null)
    .Build();
```

Com o comportamento padrão Loose do Moq, o retorno de um método bool não configurado é false.

O valor não está sendo comparado criptograficamente. O mock responde conforme o setup.

## 21. Setup com argumento exato e It.IsAny

A expressão:

```csharp
_mock.Setup(encryptor =>
        encryptor.Verify(
            password,
            It.IsAny<string>()))
    .Returns(true);
```

determina que a chamada com aquela password no primeiro argumento será considerada correspondente independentemente do valor recebido para o segundo argumento de tipo string.

| Chamada simulada | Resultado esperado no mock Loose |
|---|---|
| Verify com a senha configurada e um hash | true |
| Verify com outra senha, sem setup correspondente | false |
| Verify sem nenhuma correspondência configurada | false |

O uso de It.IsAny no segundo argumento faz o teste focar na senha informada em vez de obrigar o conhecimento do hash simulado.

Complemento: quando a finalidade é confirmar que o caso de uso usa o hash correto da entidade, configure ou verifique especificamente o segundo argumento. Um matcher amplo pode não detectar o uso de um hash errado.

## 22. CreateUseCase: composição dos doubles

```csharp
private ChangePasswordUseCase CreateUseCase(
    User user,
    string? password = null)
{
    var unitOfWork = UnitOfWorkBuilder.Build();

    var updateRepository =
        UserUpdateOnlyRepositoryBuilder.Build(user);

    var loggedUser = LoggedUserBuilder.Build(user);

    var passwordEncryptor = new PasswordEncryptorBuilder()
        .Verify(password)
        .Build();

    return new ChangePasswordUseCase(
        loggedUser,
        passwordEncryptor,
        updateRepository,
        unitOfWork);
}
```

A ordem dos argumentos segue o construtor reconstruído na aula 210.

O parâmetro obrigatório user é usado tanto para simular a conta autenticada quanto para devolver a entidade recuperada para atualização.

O parâmetro opcional password indica se o teste deseja uma correspondência bem-sucedida no mock.

```csharp
CreateUseCase(user, request.Password);
// O mock será preparado para aceitar a senha informada.

CreateUseCase(user);
// O parâmetro password recebe null e Verify retorna false.
```

O argumento opcional pertence ao helper de teste. Não altera a assinatura de Execute em produção.

## 23. A matriz de estados do caso de uso

O caso de uso executa duas validações antes de persistir:

| Nova senha | Verify da senha atual | Falhas esperadas |
|---|---|---|
| Válida | true | Nenhuma |
| Inválida | true | INVALID_PASSWORD |
| Válida | false | Mensagem de senha atual incorreta |
| Inválida | false | Duas falhas, conforme validação agregada |

Os três métodos apresentados pelo professor cobrem as três primeiras linhas.

A quarta linha ajuda a entender por que ele precisa configurar Verify como true no teste de nova senha vazia.

O fluxo pode ter duas falhas porque Validate da aula 210 realiza tanto a avaliação de NewPassword quanto a confirmação da senha atual e somente depois examina o resultado agregado.

## 24. Use case — teste de sucesso

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var user = UserBuilder.Build();
    var request = RequestChangePasswordJsonBuilder.Build();

    var useCase = CreateUseCase(user, request.Password);

    // Act
    Func<Task> act = () => useCase.Execute(request);

    // Assert
    await act.Should().NotThrowAsync();
}
```

O professor fornece request.Password ao CreateUseCase para que Verify retorne true.

A nova senha já é gerada pelo builder e deve passar pela regra de validação.

Como Execute retorna Task, sem objeto de resposta, a assertion verifica que a ação termina sem exceções.

Diferentemente do teste de atualização de perfil da aula 209, a transcrição desta aula não menciona uma assertion adicional de igualdade do hash, nem uma chamada de Verify do Moq para Commit. Esses controles aparecem como sugestões nos complementos.

## 25. Por que Func<Task> e NotThrowAsync?

```csharp
Func<Task> act = () => useCase.Execute(request);

await act.Should().NotThrowAsync();
```

A expressão lambda representa uma operação que poderá ser executada posteriormente pela biblioteca de assertions.

A ação assíncrona é invocada e aguardada por NotThrowAsync. Se ocorrer uma exceção, a assertion falha.

Uma chamada direta também faria o teste falhar se uma exceção não tratada fosse lançada:

```csharp
await useCase.Execute(request);
```

O padrão utilizado no curso deixa explícito que nenhuma exceção é esperada.

É indispensável aguardar a assertion assíncrona, em vez de permitir que o teste termine antes de sua verificação.

## 26. Use case — nova senha vazia

```csharp
[Fact]
public async Task Error_NewPassword_Empty()
{
    var user = UserBuilder.Build();
    var request = RequestChangePasswordJsonBuilder.Build();

    request.NewPassword = string.Empty;

    var useCase = CreateUseCase(user, request.Password);

    Func<Task> act = () => useCase.Execute(request);

    var result = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    result.Which.GetErrors()
        .Should().ContainSingle()
        .Which.Should()
        .Be(ResourceErrorMessages.INVALID_PASSWORD);
}
```

O cenário é propositalmente inválido somente na nova senha.

O mock de Verify foi preparado para retornar true. Portanto, a falha esperada vem exclusivamente do PasswordValidator aplicado a NewPassword.

A exception deve conter exatamente uma mensagem, correspondente à senha nova inválida.

## 27. Por que não omitir a senha do CreateUseCase nesse teste?

Compare as duas situações:

```csharp
request.NewPassword = string.Empty;

var useCase = CreateUseCase(user, request.Password);
```

```csharp
request.NewPassword = string.Empty;

var useCase = CreateUseCase(user);
```

Na primeira, o mock aceita a senha atual; resta apenas a falha da nova senha.

Na segunda, a nova senha continua inválida, mas agora Verify também retorna false. A implementação da aula 210 poderá agregar duas falhas.

Uma assertion de ContainSingle não passaria.

Essa falha de teste não indicaria necessariamente defeito na aplicação. Poderia indicar que o Arrange configurou mais de uma condição inválida sem que essa fosse a intenção.

**Lição:** controle todas as outras condições para isolar o comportamento que deseja testar.

## 28. Use case — senha atual incorreta

```csharp
[Fact]
public async Task Error_CurrentPassword_Does_Not_Match()
{
    var user = UserBuilder.Build();
    var request = RequestChangePasswordJsonBuilder.Build();

    var useCase = CreateUseCase(user);

    Func<Task> act = () => useCase.Execute(request);

    var result = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    result.Which.GetErrors()
        .Should().ContainSingle()
        .Which.Should()
        .Be(ResourceErrorMessages.PASSWORD_DOES_NOT_MATCH);
}
```

O nome da constante acima é ilustrativo: substitua pela chave real que representa a mensagem de senha fornecida diferente da atual.

Aqui o valor de NewPassword permanece válido. A falha é produzida pela ausência de configuração de Verify para uma senha bem-sucedida.

Note que request.Password não precisa ser alterado para null ou string.Empty. O teste quer simular uma senha incorreta mesmo quando o cliente forneceu uma string preenchida.

## 29. Teste da regra, não do algoritmo de BCrypt

O terceiro teste não demonstra que a senha aleatória difere de um hash real. O que ele demonstra é que, quando a dependência informa que a senha não corresponde, o caso de uso gera a exceção de validação com a mensagem esperada.

A diferença é importante:

| Ambiente | Significado de Verify = false |
|---|---|
| Use case com mock | Comportamento configurado ou padrão do double |
| Integração com BCrypt | O algoritmo não verificou a senha candidata contra a representação armazenada |

Não se deve exigir que um double reproduza o funcionamento interno de BCrypt para um teste unitário da orquestração.

A integração, por outro lado, deve utilizar as dependências reais de hashing configuradas para o ambiente de teste.

## 30. ChangePasswordUseCaseTest consolidado

```csharp
using FluentAssertions;
using Xunit;

// Importar User, ChangePasswordUseCase,
// builders, ErrorOnValidationException e ResourceErrorMessages.

public class ChangePasswordUseCaseTest
{
    [Fact]
    public async Task Success()
    {
        var user = UserBuilder.Build();
        var request = RequestChangePasswordJsonBuilder.Build();

        var useCase = CreateUseCase(user, request.Password);

        Func<Task> act = () => useCase.Execute(request);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Error_NewPassword_Empty()
    {
        var user = UserBuilder.Build();
        var request = RequestChangePasswordJsonBuilder.Build();
        request.NewPassword = string.Empty;

        var useCase = CreateUseCase(user, request.Password);

        Func<Task> act = () => useCase.Execute(request);

        var result = await act.Should()
            .ThrowAsync<ErrorOnValidationException>();

        result.Which.GetErrors().Should().ContainSingle()
            .Which.Should().Be(
                ResourceErrorMessages.INVALID_PASSWORD);
    }

    [Fact]
    public async Task Error_CurrentPassword_Does_Not_Match()
    {
        var user = UserBuilder.Build();
        var request = RequestChangePasswordJsonBuilder.Build();

        var useCase = CreateUseCase(user);

        Func<Task> act = () => useCase.Execute(request);

        var result = await act.Should()
            .ThrowAsync<ErrorOnValidationException>();

        result.Which.GetErrors().Should().ContainSingle()
            .Which.Should().Be(
                ResourceErrorMessages.PASSWORD_DOES_NOT_MATCH);
    }

    private ChangePasswordUseCase CreateUseCase(
        User user,
        string? password = null)
    {
        var unitOfWork = UnitOfWorkBuilder.Build();

        var repository =
            UserUpdateOnlyRepositoryBuilder.Build(user);

        var loggedUser = LoggedUserBuilder.Build(user);

        var encryptor = new PasswordEncryptorBuilder()
            .Verify(password)
            .Build();

        return new ChangePasswordUseCase(
            loggedUser,
            encryptor,
            repository,
            unitOfWork);
    }
}
```

Os três métodos representam o conteúdo narrado. A mensagem de senha atual incorreta necessita do nome literal do recurso no projeto.

## 31. Complemento: verificar que a nova senha foi aplicada

NotThrowAsync confirma o resultado esperado de exceção, mas não prova por si só que a senha foi modificada ou que Commit foi chamado.

É possível tornar o teste unitário mais específico com mocks diretamente acessíveis.

```csharp
[Fact]
public async Task Success_Hashes_New_Password_And_Commits()
{
    var user = UserBuilder.Build();
    var request = RequestChangePasswordJsonBuilder.Build();

    string previousHash = user.Password;
    const string newHash = "novo-hash-simulado";

    var encryptor = new Mock<IPasswordEncryptor>();
    encryptor.Setup(service => service.Verify(
            request.Password, previousHash))
        .Returns(true);
    encryptor.Setup(service => service.Encrypt(
            request.NewPassword))
        .Returns(newHash);

    var updateRepo = new Mock<IUserUpdateOnlyRepository>();
    updateRepo.Setup(repo => repo.GetById(user.Id))
        .ReturnsAsync(user);

    var unitOfWork = new Mock<IUnitOfWork>();
    unitOfWork.Setup(uow => uow.Commit())
        .Returns(Task.CompletedTask);

    var useCase = new ChangePasswordUseCase(
        LoggedUserBuilder.Build(user),
        encryptor.Object,
        updateRepo.Object,
        unitOfWork.Object);

    await useCase.Execute(request);

    user.Password.Should().Be(newHash);

    encryptor.Verify(service =>
        service.Verify(request.Password, previousHash),
        Times.Once());

    encryptor.Verify(service =>
        service.Encrypt(request.NewPassword), Times.Once());

    updateRepo.Verify(repo =>
        repo.Update(user), Times.Once());

    unitOfWork.Verify(uow =>
        uow.Commit(), Times.Once());
}
```

O teste guarda previousHash antes da execução porque o objeto User será modificado. A referência retornada pelo mock é a mesma instância mantida pelo teste.

O hash é fictício e não deve ser usado em uma base em que a aplicação real execute BCrypt.

Esse teste verifica tanto a alteração de estado quanto as interações correspondentes à arquitetura atual.

## 32. Complemento: erros não devem atualizar a credencial

Outro cenário útil é confirmar que a operação interrompe a alteração quando a senha atual é incorreta.

```csharp
[Fact]
public async Task Error_CurrentPassword_Does_Not_Persist()
{
    var user = UserBuilder.Build();
    var request = RequestChangePasswordJsonBuilder.Build();

    string originalHash = user.Password;

    var encryptor = new Mock<IPasswordEncryptor>();

    encryptor.Setup(service => service.Verify(
            request.Password, originalHash))
        .Returns(false);

    var updateRepo =
        new Mock<IUserUpdateOnlyRepository>();

    var unitOfWork = new Mock<IUnitOfWork>();

    var useCase = new ChangePasswordUseCase(
        LoggedUserBuilder.Build(user),
        encryptor.Object,
        updateRepo.Object,
        unitOfWork.Object);

    Func<Task> act = () => useCase.Execute(request);

    var result = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    result.Which.GetErrors().Should()
        .Contain(ResourceErrorMessages.PASSWORD_DOES_NOT_MATCH);

    user.Password.Should().Be(originalHash);

    encryptor.Verify(service =>
        service.Encrypt(It.IsAny<string>()), Times.Never());

    updateRepo.Verify(repo =>
        repo.GetById(It.IsAny<long>()), Times.Never());

    updateRepo.Verify(repo =>
        repo.Update(It.IsAny<User>()), Times.Never());

    unitOfWork.Verify(uow =>
        uow.Commit(), Times.Never());
}
```

Esse teste segue a ordem do fluxo atual, no qual a recuperação para atualização só acontece depois da validação.

O requisito essencial é que uma solicitação rejeitada não altere a credencial nem solicite sua persistência. A verificação do número de leituras pode ser ajustada se a arquitetura for refatorada de maneira intencional.

O professor não apresenta essas assertions de interação adicionais.

## 33. Testes de integração: por que a preparação muda?

O professor alerta para um ponto que não existia no teste unitário: agora a credencial fornecida realmente precisa corresponder àquela armazenada pela aplicação de teste.

```mermaid
flowchart LR
    A["HttpClient de teste"] --> B["API hospedada pela factory"]
    B --> C["Autenticação e controller"]
    C --> D["ChangePasswordUseCase real"]
    D --> E["BCrypt real"]
    D --> F["Repositório e EF Core"]
    F --> G["Estado da base de teste"]
    G --> H["Login posterior"]
```

O teste unitário era capaz de configurar Verify para aceitar qualquer senha específica. Na integração, a senha candidata é comparada ao hash obtido da base, por meio da implementação real do serviço de proteção de senhas.

Por isso, não basta construir uma request aleatória e esperar que Success passe.

## 34. Precisão técnica: "banco real" versus InMemory

O professor ressalta que esse teste modifica um banco de dados, ao contrário de um mock. É importante interpretar essa afirmação de acordo com a configuração já documentada do CashFlow.

A CustomWebApplicationFactory foi configurada nas aulas anteriores com UseInMemoryDatabase do Entity Framework Core.

```csharp
services.AddDbContext<CashFlowDbContext>(options =>
{
    options.UseInMemoryDatabase("InMemoryDBForTesting");

    // Preservar a configuração de provider e
    // lifetime utilizada no ambiente de teste.
});
```

A transcrição desta aula não informa uma alteração para um banco relacional.

| Característica | Mock de repositório | EF Core InMemory | Banco relacional de teste |
|---|---|---|---|
| Executa implementação do repositório | Não | Sim | Sim |
| Mantém estado acessível a consultas de teste | Apenas se o mock simular | Sim, conforme escopo e provider | Sim |
| Executa SQL do banco externo | Não | Não | Sim |
| Reproduz transações e restrições do provider de produção | Não | Não | Pode reproduzir, se utilizar o mesmo SGBD/configuração |
| Pode testar o fluxo HTTP com hashing real | Depende da composição | Sim | Sim |

Portanto, o teste pode integrar o controller, o caso de uso, o BCrypt e o EF Core sem exercitar um servidor SQL real.

O provider InMemory é um fake de armazenamento, não o mesmo mecanismo do banco de produção. A documentação do EF Core desaconselha depender exclusivamente dele para validar comportamento relacional. Para uma aplicação real, complemente com testes isolados no mesmo tipo de banco usado em produção, quando necessário.

Atenção: "mesmo tipo de banco" significa um ambiente dedicado de testes, nunca executar testes destrutivos contra dados reais de produção.

Fonte: [Microsoft Learn — Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy).

## 35. Como a CustomWebApplicationFactory prepara a senha

A factory prepara contas fictícias durante o seeding.

O UserBuilder gera a entidade e uma senha original de teste. Antes de hashear essa senha, a factory guarda o texto puro gerado para que os testes possam posteriormente fazer login ou solicitar a alteração.

Exemplo reconstruído a partir da aula 201:

```csharp
private User AddUserTeamMember(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor,
    IAccessTokenGenerator accessTokenGenerator)
{
    var user = UserBuilder.Build();

    // Somente no ambiente de teste:
    var password = user.Password;

    user.Password = passwordEncryptor.Encrypt(password);

    dbContext.Users.Add(user);

    var token = accessTokenGenerator.Generate(user);

    User_Team_Member = new UserIdentityManager(
        user, password, token);

    return user;
}
```

A factory conclui o seeding com SaveChanges conforme sua implementação anterior, que pode adicionar mais usuários e despesas antes de persistir tudo.

A variável password preserva apenas uma credencial sintética, necessária para os testes. A propriedade Password da entidade, após o hashing, é que será armazenada.

Nunca se deve transportar esta estratégia de guardar senhas em texto puro para o código de produção.

## 36. UserIdentityManager: senha inicial, token e e-mail

A refatoração da aula 201 criou uma classe que centraliza os dados necessários aos testes.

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

GetPassword devolve a senha original utilizada ao preparar a conta. Não consulta o banco nem desfaz a operação de hashing.

Depois de uma troca bem-sucedida, o valor original pode deixar de representar a senha atual do usuário.

Essa distinção entre dado inicial da fixture e estado atual do banco é central para entender os problemas de isolamento mostrados pelo professor.

## 37. Classe ChangePasswordTest e recuperação dos dados de teste

```csharp
public class ChangePasswordTest : CashFlowClassFixture
{
    private const string METHOD =
        "api/user/change-password";

    private readonly string _token;
    private readonly string _email;
    private readonly string _password;

    public ChangePasswordTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        var user = factory.User_Team_Member;

        _token = user.GetToken();
        _email = user.GetEmail();
        _password = user.GetPassword();
    }

    // Métodos de teste.
}
```

O membro User_Team_Member representa uma conta de teste criada na factory; a escolha literal do usuário não foi identificada na narração.

O campo _password representa a senha da preparação inicial, e não uma leitura dinâmica da credencial vigente.

Base(factory) cria o HttpClient para enviar requisições à aplicação de teste conforme o padrão CashFlowClassFixture.

## 38. Reutilizando DoPut

O helper utilizado anteriormente na atualização de despesas e de perfil permite enviar o DTO serializado.

```csharp
protected async Task<HttpResponseMessage> DoPut(
    string requestUri,
    object request,
    string token,
    string culture = "en")
{
    AuthorizeRequest(token);
    ChangeRequestCulture(culture);

    return await _httpClient.PutAsJsonAsync(
        requestUri, request);
}
```

Os detalhes do helper seguem a refatoração das aulas anteriores.

Para a alteração de senha, a rota será a constante METHOD, o corpo será RequestChangePasswordJson e o token representará a conta preparada na factory.

A serialização e os headers ficam concentrados na infraestrutura de teste, tornando os métodos de teste menores.

## 39. O passo essencial do teste de sucesso: sobrescrever Password

```csharp
var request = RequestChangePasswordJsonBuilder.Build();

request.Password = _password;
```

Essa atribuição conecta a request aos dados do banco.

| Valor | Origem | Uso no teste de sucesso |
|---|---|---|
| request.Password inicial | Faker | Sobrescrito |
| _password | Senha inicial guardada na factory | Enviada como senha atual |
| request.NewPassword | Faker com prefixo adequado | Enviada como nova senha |
| user.Password armazenado | Resultado de BCrypt | Verificado pela aplicação |

Se a propriedade não for sobrescrita, é provável que Verify retorne false porque a senha gerada aleatoriamente não coincide com a credencial semeada.

Não se deve substituir request.Password pelo hash armazenado. O endpoint espera a senha em texto puro, para que Verify compare corretamente a candidata com o hash.

## 40. Integração — primeiro passo: PUT e HTTP 204

```csharp
[Fact]
public async Task Success()
{
    var request = RequestChangePasswordJsonBuilder.Build();

    request.Password = _password;

    using var result = await DoPut(
        requestUri: METHOD,
        request: request,
        token: _token);

    result.StatusCode.Should()
        .Be(HttpStatusCode.NoContent);

    // Na aula, o teste continua com dois logins.
}
```

O status 204 indica que o servidor informou sucesso sem um corpo de resposta.

O teste unitário de sucesso assegurava apenas a ausência de uma exceção. Agora o teste também verifica a resposta do endpoint.

Entretanto, uma implementação defeituosa poderia retornar 204 sem gravar o novo hash corretamente. Por isso, o professor decide validar o estado indiretamente pela funcionalidade de login.

## 41. Integração — segundo passo: login com a senha anterior

Depois de alterar a senha:

```csharp
var loginRequest = new RequestLoginJson
{
    Email = _email,
    Password = _password
};

using var oldLogin = await DoPost(
    requestUri: "api/login",
    request: loginRequest);

oldLogin.StatusCode.Should()
    .Be(HttpStatusCode.Unauthorized);
```

O e-mail permanece correto; apenas a senha deve ter mudado.

O login com a senha anterior precisa ser rejeitado. Essa verificação procura detectar situações em que a API respondeu 204, mas continuou aceitando a credencial antiga.

Na configuração do curso, InvalidLoginException é convertida em HTTP 401 pelo tratamento de erros previsto para o login.

## 42. Integração — terceiro passo: login com a nova senha

O professor reutiliza o objeto loginRequest, modificando somente Password.

```csharp
loginRequest.Password = request.NewPassword;

using var newLogin = await DoPost(
    requestUri: "api/login",
    request: loginRequest);

newLogin.StatusCode.Should()
    .Be(HttpStatusCode.OK);
```

O e-mail é o mesmo. A nova candidata é exatamente aquela enviada no PUT.

Se a resposta for 200, o endpoint de login conseguiu verificar a nova credencial de acordo com o estado atual da aplicação.

A combinação de rejeição da antiga e aceitação da nova é evidência mais forte do que a verificação isolada do status 204.

Não é necessário gerar um novo DTO somente para alterar uma propriedade, pois a primeira requisição HTTP já foi aguardada antes de modificar o objeto.

## 43. Teste de sucesso consolidado: PUT 204 → login 401 → login 200

```csharp
[Fact]
public async Task Success()
{
    var request = RequestChangePasswordJsonBuilder.Build();

    request.Password = _password;

    using var update = await DoPut(
        requestUri: METHOD,
        request: request,
        token: _token);

    update.StatusCode.Should()
        .Be(HttpStatusCode.NoContent);

    var loginRequest = new RequestLoginJson
    {
        Email = _email,
        Password = _password
    };

    using var oldLogin = await DoPost(
        requestUri: "api/login",
        request: loginRequest);

    oldLogin.StatusCode.Should()
        .Be(HttpStatusCode.Unauthorized);

    loginRequest.Password = request.NewPassword;

    using var newLogin = await DoPost(
        requestUri: "api/login",
        request: loginRequest);

    newLogin.StatusCode.Should()
        .Be(HttpStatusCode.OK);
}
```

```mermaid
sequenceDiagram
    participant T as Teste
    participant A as API
    participant D as Base de teste
    T->>A: PUT change-password (senha atual e nova)
    A->>D: Consulta e grava novo hash
    D-->>A: Alteração concluída
    A-->>T: 204
    T->>A: POST login (senha anterior)
    A->>D: Consulta hash atual
    A-->>T: 401
    T->>A: POST login (senha nova)
    A->>D: Consulta hash atual
    A-->>T: 200
```

As chamadas são sequenciais dentro do mesmo teste. Essa sequência é intencional: os logins são verificações do efeito produzido pelo PUT.

A ordem dentro desse cenário é controlada pelo código. Isso é diferente de depender de outro método de teste ser executado antes.

## 44. Por que reunir os três resultados em um teste faz sentido?

O professor comenta que alguns desenvolvedores preferem não incluir os logins como parte do teste de alteração.

Há um trade-off.

| Estratégia | Benefício | Limitação |
|---|---|---|
| Somente PUT e status 204 | Menor escopo e diagnóstico simples | Não confirma diretamente a nova credencial |
| PUT seguido de dois logins | Verifica comportamento funcional observado pelo cliente | Depende também do funcionamento do endpoint de login |
| Teste de persistência por consulta direta | Inspeciona o estado armazenado | Acopla o teste ao mecanismo de armazenamento |
| Cenários separados, com preparação própria | Maior precisão na causa das falhas | Pode exigir mais seeding e infraestrutura |

Um teste de integração que verifica o fluxo completo pode utilizar múltiplas requisições, desde que represente uma situação coerente e autocontida.

Em particular, não se deve dividir os dois logins em métodos independentes que só passam se o método Success tiver executado antes.

A intenção do professor é provar a troca de credencial, não o funcionamento isolado de cada algoritmo.

## 45. Complemento: a autenticação do HttpClient não deve vazar entre requisições

Nas aulas anteriores, CashFlowClassFixture utiliza um HttpClient por instância de classe de teste e configura o header Authorization no helper.

Uma reconstrução da aula 198 retornava imediatamente de AuthorizeRequest quando o token era vazio. Se fizer exatamente isso, um Bearer token definido para o PUT pode continuar presente no HttpClient durante os dois DoPost posteriores.

Isso não implica automaticamente que o teste de login passará indevidamente, pois o endpoint ainda precisa validar as credenciais fornecidas. Mesmo assim, é desejável definir o contexto de autenticação de cada requisição de forma explícita.

Exemplo de ajuste no helper, se necessário:

```csharp
private void AuthorizeRequest(string token)
{
    _httpClient.DefaultRequestHeaders.Authorization =
        string.IsNullOrWhiteSpace(token)
            ? null
            : new AuthenticationHeaderValue(
                "Bearer", token);
}
```

Outra alternativa é criar HttpRequestMessage separado e atribuir os headers especificamente a cada mensagem.

Essa alteração não foi discutida na transcrição desta aula; é um complemento para evitar efeitos residuais dos helpers HTTP.

## 46. Integração — erro de senha atual diferente

Para o outro teste, o professor utiliza a request gerada pelo builder sem substituir Password pela senha inicial da factory.

```csharp
[Theory]
[ClassData(typeof(CultureInlineDataTest))]
public async Task Error_CurrentPassword_Does_Not_Match(
    string culture)
{
    var request = RequestChangePasswordJsonBuilder.Build();

    using var result = await DoPut(
        requestUri: METHOD,
        request: request,
        token: _token,
        culture: culture);

    result.StatusCode.Should()
        .Be(HttpStatusCode.BadRequest);

    using var body =
        await result.Content.ReadAsStreamAsync();

    using var response =
        await JsonDocument.ParseAsync(body);

    var errors = response.RootElement
        .GetProperty("errorMessages")
        .EnumerateArray();

    var expectedMessage =
        ResourceErrorMessages.ResourceManager.GetString(
            "PASSWORD_DOES_NOT_MATCH",
            new CultureInfo(culture));

    errors.Should().HaveCount(1)
        .And.Contain(error =>
            error.GetString() == expectedMessage);
}
```

A classe de culturas, a leitura de JSON e a chave de recurso seguem o padrão previamente estabelecido, mas a assinatura e os parâmetros exatos não foram integralmente verbalizados nesta gravação. Substitua a chave ilustrativa PASSWORD_DOES_NOT_MATCH pelo nome real.

O valor aleatório de Password provavelmente não coincidirá com a credencial vigente, enquanto NewPassword deve ser válido. Assim, espera-se exclusivamente a mensagem de senha atual incorreta.

O termo "provavelmente" é importante: dados aleatórios não constituem prova matemática da desigualdade. Mais adiante será proposta uma forma determinística.

## 47. Por que verificar o corpo do erro e não só HTTP 400?

Muitas falhas diferentes podem resultar em HTTP 400 no CashFlow:

- Nova senha inválida.
- Senha atual incorreta.
- Corpo inválido.
- Outras falhas de validação aplicáveis.

Se o teste verificar somente o status, poderá passar quando a API devolver outro erro.

O professor verifica também a mensagem esperada e o número de falhas.

```csharp
errors.Should().HaveCount(1)
    .And.Contain(error =>
        error.GetString() == expectedMessage);
```

Isso detecta explicitamente se a resposta contém uma falha extra ou um erro diferente daquele que o cenário pretende produzir.

As traduções devem ser obtidas dos recursos para a cultura solicitada. A classe CultureInlineDataTest apresentada na aula 189 possui, no exemplo documentado, fr, pt-BR, pt-PT e en.

## 48. ChangePasswordTest consolidada

```csharp
using System.Globalization;
using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

// Importar CashFlowClassFixture, CustomWebApplicationFactory,
// CultureInlineDataTest, RequestLoginJson,
// RequestChangePasswordJsonBuilder e ResourceErrorMessages.

public class ChangePasswordTest : CashFlowClassFixture
{
    private const string METHOD =
        "api/user/change-password";

    private readonly string _token;
    private readonly string _email;
    private readonly string _password;

    public ChangePasswordTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        var user = factory.User_Team_Member;

        _token = user.GetToken();
        _email = user.GetEmail();
        _password = user.GetPassword();
    }

    [Fact]
    public async Task Success()
    {
        var request = RequestChangePasswordJsonBuilder.Build();

        request.Password = _password;

        using var update = await DoPut(
            requestUri: METHOD,
            request: request,
            token: _token);

        update.StatusCode.Should()
            .Be(HttpStatusCode.NoContent);

        var loginRequest = new RequestLoginJson
        {
            Email = _email,
            Password = _password
        };

        using var oldLogin = await DoPost(
            requestUri: "api/login",
            request: loginRequest);

        oldLogin.StatusCode.Should()
            .Be(HttpStatusCode.Unauthorized);

        loginRequest.Password = request.NewPassword;

        using var newLogin = await DoPost(
            requestUri: "api/login",
            request: loginRequest);

        newLogin.StatusCode.Should()
            .Be(HttpStatusCode.OK);
    }

    [Theory]
    [ClassData(typeof(CultureInlineDataTest))]
    public async Task Error_CurrentPassword_Does_Not_Match(
        string culture)
    {
        var request =
            RequestChangePasswordJsonBuilder.Build();

        using var result = await DoPut(
            requestUri: METHOD,
            request: request,
            token: _token,
            culture: culture);

        result.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);

        using var body =
            await result.Content.ReadAsStreamAsync();

        using var response =
            await JsonDocument.ParseAsync(body);

        var errors = response.RootElement
            .GetProperty("errorMessages")
            .EnumerateArray();

        var expectedMessage =
            ResourceErrorMessages.ResourceManager.GetString(
                "PASSWORD_DOES_NOT_MATCH",
                new CultureInfo(culture));

        errors.Should().HaveCount(1)
            .And.Contain(error =>
                error.GetString() == expectedMessage);
    }
}
```

A classe agrupa os dois métodos descritos. Os nomes, culturas e recurso devem acompanhar a implementação efetiva do projeto.

## 49. O problema principal: estado compartilhado entre métodos de teste

Uma característica da alteração de senha é que ela não apenas consulta informações. Ela modifica o estado armazenado da conta utilizada pela fixture.

Vamos representar os dados sem expor senhas:

```text
P0 = senha inicial da factory
P1 = senha nova adotada pelo teste de sucesso
H0 = hash correspondente a P0
H1 = hash correspondente a P1
```

Antes de Success:

```text
Credencial guardada na factory = P0
Hash armazenado no banco        = H0
```

Depois de Success:

```text
Credencial inicial da factory   = P0
Hash armazenado no banco        = H1
```

O valor retornado por GetPassword continua sendo P0. O banco, porém, passou a aceitar P1.

Guardar a senha inicial em um campo readonly não faz com que o valor acompanhe automaticamente a mudança efetuada pela API.

Essa é a causa da interferência que o professor demonstra.

## 50. Exemplo de um teste aparentemente correto, mas instável

O professor sugere imaginar um teste adicional de nova senha vazia na mesma classe.

```csharp
// EXEMPLO PROBLEMÁTICO quando compartilha a mesma
// conta mutável com Success sem redefinir o estado.

var request = new RequestChangePasswordJson
{
    Password = _password,
    NewPassword = string.Empty
};

using var result = await DoPut(
    requestUri: METHOD,
    request: request,
    token: _token);

result.StatusCode.Should()
    .Be(HttpStatusCode.BadRequest);

// Exemplo de intenção: esperar somente INVALID_PASSWORD.
```

À primeira vista, a lógica parece correta: usar a senha atual da fixture e invalidar somente NewPassword.

O problema é que _password corresponde à senha original, não necessariamente à senha atual.

Se Success já tiver executado, o teste adicional poderá enviar simultaneamente dois dados inválidos:

1. A senha atual informada, que ficou desatualizada.
2. A nova senha vazia.

A API pode então devolver dois erros, e não somente INVALID_PASSWORD.

## 51. Dois possíveis ordenamentos

### Cenário A — teste de erro antes do sucesso

```text
Estado inicial: hash H0 (senha P0)

Teste de nova senha vazia:
  Password = P0 -> Verify true
  NewPassword = vazia -> inválida
  Resultado: um erro (INVALID_PASSWORD)

Teste Success:
  Password = P0 -> Verify true
  NewPassword = P1 -> válida
  Estado final: hash H1
```

O teste de erro passa, porque a credencial inicial ainda está vigente.

### Cenário B — teste de sucesso antes do erro

```text
Estado inicial: hash H0 (senha P0)

Teste Success:
  Password = P0 -> Verify true
  NewPassword = P1 -> válida
  Estado após sucesso: hash H1

Teste de nova senha vazia:
  Password = P0 -> Verify false
  NewPassword = vazia -> inválida
  Resultado: dois erros de validação
```

| Ordem | Erros retornados no cenário de nova senha vazia | Teste que espera uma falha |
|---|---:|---|
| Erro → Success | 1 | Passa |
| Success → erro | 2 | Falha |

A aplicação pode estar funcionando corretamente em ambas as execuções. O comportamento instável decorre da preparação do teste e do compartilhamento do estado da credencial.

## 52. Flaky tests: quando a execução depende de fatores externos

Um flaky test é um teste que pode passar ou falhar sem uma mudança correspondente no comportamento que pretende verificar.

Neste exemplo, o fator externo é a ordem relativa entre dois testes que acessam a mesma conta.

```mermaid
flowchart TD
    A["Mesmo código e mesmos testes"] --> B{"Qual teste executa primeiro?"}
    B -- "Erro de nova senha" --> C["Senha inicial ainda válida"]
    C --> D["Um erro: teste passa"]
    B -- "Success" --> E["Senha inicial ficou desatualizada"]
    E --> F["Dois erros: teste falha"]
```

O objetivo de uma suíte confiável é que os testes independentes possam executar isoladamente, em conjunto e em diferentes ordens, sem depender de efeitos deixados por outros métodos.

O professor ilustra a situação e remove o exemplo de teste de nova senha vazia da classe compartilhada.

Não se deve corrigir a falha reduzindo a assertion para aceitar qualquer HTTP 400. Isso apenas esconderia o fato de que o motivo da rejeição mudou.

## 53. Ordem de execução e paralelismo são conceitos distintos

A ordem de declaração dos métodos no arquivo não é uma garantia de ordem de execução dos casos de teste.

O xUnit possui mecanismos de ordenação configuráveis, mas não se deve depender de uma ordem incidental do runner para que testes independentes funcionem.

Também é importante distinguir ordem e paralelismo:

| Conceito | Significado |
|---|---|
| Ordem | Qual caso roda antes ou depois de outro |
| Paralelismo | Se diferentes casos podem executar ao mesmo tempo |
| Isolamento | Se um caso consegue modificar o contexto observado por outro |

No modelo padrão do xUnit, métodos da mesma classe pertencem à mesma coleção e não executam simultaneamente entre si. Coleções diferentes podem executar em paralelo conforme as configurações.

Ainda assim, testes sequenciais podem interferir uns nos outros, porque um deles pode alterar dados posteriormente lidos pelo próximo.

O problema demonstrado não exige uma corrida de threads para ocorrer.

## 54. Ciclo de vida: instância da classe de teste versus fixture

A CashFlowClassFixture segue o padrão IClassFixture<CustomWebApplicationFactory>.

```csharp
public class CashFlowClassFixture
    : IClassFixture<CustomWebApplicationFactory>
{
    // Helpers HTTP.
}
```

O xUnit normalmente instancia a classe de teste separadamente para cada caso. A class fixture, entretanto, é criada e reutilizada para os casos daquela classe.

```mermaid
flowchart TD
    A["Class fixture: CustomWebApplicationFactory"] --> B["Instância ChangePasswordTest: Success"]
    A --> C["Instância ChangePasswordTest: erro"]
    A --> D["Conta e armazenamento compartilhados"]
    B --> D
    C --> D
```

Um novo construtor de ChangePasswordTest pode copiar _password novamente da mesma fixture. Isso não recria necessariamente a conta nem restaura o hash no banco.

Assim, mesmo que as variáveis e os HttpClients sejam novos por caso, o armazenamento utilizado pode continuar compartilhado.

Fonte: [xUnit — Sharing Context between Tests](https://xunit.net/docs/shared-context).

## 55. Por que o teste de senha atual diferente é menos sensível à ordem?

O professor escolhe testar uma senha aleatória incorreta.

Se a conta ainda estiver com a senha inicial, espera-se que a string aleatória não corresponda a ela.

Se Success já tiver alterado a credencial, também se espera que não corresponda à nova senha.

| Estado da conta | Password gerada aleatoriamente |
|---|---|
| Antes de Success | Provavelmente diferente de P0 |
| Depois de Success | Provavelmente diferente de P1 |

Isso torna o cenário menos dependente do ordenamento que o teste com a senha inicial e nova senha vazia.

Porém, há uma ressalva: não é possível garantir que um valor aleatório nunca coincida. A chance pode ser pequena, mas o objetivo de um teste confiável é tornar a condição inválida verdadeira por construção, não apenas por probabilidade.

O mesmo vale para Success: convém que a nova senha seja comprovadamente distinta da antiga, caso o teste espere que o login anterior deixe de funcionar.

## 56. Complemento: tornar dados de teste determinísticos

Dados aleatórios são úteis para preencher objetos, mas a propriedade que define o cenário deve ser escolhida de modo explícito.

Uma estratégia é semear, em uma conta exclusiva de teste, três credenciais fictícias de valores conhecidos e distintos:

```csharp
// Valores exclusivos de um ambiente de teste fictício.
// Não são recomendações de senha para contas reais.

const string original = "!Aa1-Old-Test-Only";
const string desired = "!Aa1-New-Test-Only";
const string incorrect = "!Aa1-Wrong-Test-Only";
```

Configure a factory para armazenar o hash de original para essa conta e disponibilizar a credencial original apenas para a execução de teste.

No sucesso:

```csharp
var request = new RequestChangePasswordJson
{
    Password = original,
    NewPassword = desired
};
```

No teste de erro:

```csharp
var request = new RequestChangePasswordJson
{
    Password = incorrect,
    NewPassword = desired
};
```

Esses valores são distintos, curtos o suficiente para evitar o limite usual de entrada do BCrypt e, no caso da nova senha, contêm os elementos exigidos pela política didática do curso.

As contas e o estado de teste devem ser próprios de cada cenário ou devidamente restaurados. Se as credenciais fossem de contas reais, jamais deveriam aparecer no código-fonte.

Esse desenho ainda precisa da configuração de seeding correspondente; não é uma implementação apresentada pelo professor.

## 57. Complemento: separar classes resolve o problema?

O professor orienta que o teste de nova senha vazia, se for escrito, seja colocado em uma classe separada.

Essa orientação funciona quando a separação também cria fixtures e armazenamento independentes, como no modelo de class fixture por classe e provider isolado utilizado anteriormente no curso.

Por exemplo:

```csharp
public class ChangePasswordInvalidNewPasswordTest
    : CashFlowClassFixture
{
    private const string METHOD =
        "api/user/change-password";

    private readonly string _token;
    private readonly string _initialPassword;

    public ChangePasswordInvalidNewPasswordTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        var user = factory.User_Team_Member;
        _token = user.GetToken();
        _initialPassword = user.GetPassword();
    }

    [Fact]
    public async Task Error_NewPassword_Empty()
    {
        var request = RequestChangePasswordJsonBuilder
            .Build();

        request.Password = _initialPassword;
        request.NewPassword = string.Empty;

        using var response = await DoPut(
            requestUri: METHOD,
            request: request,
            token: _token);

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);

        // Acrescentar a leitura de errorMessages e
        // verificar exclusivamente INVALID_PASSWORD,
        // conforme os padrões já apresentados.
    }
}
```

O fragmento pressupõe a independência efetiva do armazenamento entre ChangePasswordInvalidNewPasswordTest e ChangePasswordTest.

Se as duas classes compartilham a mesma base externa, singleton, data root do provider InMemory ou collection fixture que fornece a mesma conta, simplesmente mover o método para outro arquivo pode não resolver o problema.

A correção real é isolar ou restaurar o estado, e não apenas alterar a organização do código.

## 58. Complemento: estratégias de isolamento

| Estratégia | Como funciona | Atenção |
|---|---|---|
| Conta exclusiva por teste | Cada caso recebe uma conta que não é alterada por outros | Pode ter custo de seeding |
| Factory/armazenamento por cenário | Cria novo estado de aplicação para o caso | Exige configuração coerente do provider |
| Base de teste por classe | As classes não compartilham registros mutáveis | Ainda é necessário cuidar dos métodos dentro de cada classe |
| Reset confiável entre casos | Restaura um estado inicial conhecido | O reset deve ocorrer mesmo se outro teste falhar; cuidado com concorrência |
| Transação e rollback | Reverte alterações da execução | Só funciona quando todo o fluxo participa efetivamente da transação; não se aplica ao InMemory como modelo relacional |
| Serializar grupos de testes | Evita execução simultânea no recurso compartilhado | Não restaura estado e não resolve por si só dependência de ordem |

Para este fluxo, uma conta descartável por cenário costuma expressar bem a independência desejada.

Não se deve utilizar um orderer apenas para obrigar o teste de erro a rodar antes do sucesso e mascarar a dependência. Mesmo que a ordenação funcione, o teste poderá falhar se for executado isoladamente ou se o estado inicial mudar.

## 59. Complemento: distinguir teste de integração de teste de produção

A verificação PUT + login dá confiança de que a nova senha foi adotada pelo ambiente testado.

Entretanto, ela não comprova automaticamente:

- Compatibilidade do código com todos os detalhes do SGBD de produção.
- Segurança do sistema diante de ataques.
- Revogação imediata de JWTs e outras sessões.
- Efetividade de rate limiting, tratamento de concorrência ou proteção de logs.
- Cobertura de cada fluxo de autenticação possível.

O uso de WebApplicationFactory permite exercitar a API dentro de um ambiente controlado. O resultado precisa ser interpretado considerando as substituições configuradas.

A senha inicial armazenada pelo UserIdentityManager deve existir somente em testes e não ser registrada em logs, relatórios ou saídas de assertions.

## 60. Matriz dos métodos de teste da aula

| Projeto | Método representativo | Verificação |
|---|---|---|
| Validators.Test | Success | Nova senha aceita |
| Validators.Test | Error_NewPassword_Empty | Vazio, whitespace e null rejeitados |
| UseCases.Test | Success | Execute não lança exceção |
| UseCases.Test | Error_NewPassword_Empty | Exception com apenas INVALID_PASSWORD |
| UseCases.Test | Error_CurrentPassword_Does_Not_Match | Exception com apenas a mensagem de senha atual incorreta |
| WebApi.Test | Success | PUT 204, login antigo 401, login novo 200 |
| WebApi.Test | Error_CurrentPassword_Does_Not_Match | PUT 400 e a mensagem de erro localizada |

A transcrição descreve sete funções de teste, distribuídas entre os três projetos.

A quantidade real de casos descobertos é maior por conta de Theory e ClassData.

## 61. Resultado observado: 121 testes aprovados

O professor executa a suíte inteira e relata que todos os 121 testes passam.

| Marco | Total aprovado relatado |
|---|---:|
| Aula 207 | 93 |
| Aula 209 | 109 |
| Aula 210 | Sem nova contagem; demonstração manual |
| Aula 211 | 121 |
| Diferença entre 209 e 211 | +12 casos em toda a suíte |

A contagem é consistente com a seguinte reconstrução dos casos adicionados:

| Grupo | Casos estimados |
|---|---:|
| Validator: um Fact e uma Theory com três dados | 4 |
| Use case: três Fact | 3 |
| Integração: um Fact e uma Theory com quatro culturas, conforme aula 189 | 5 |
| Total estimado | 12 |

A divisão final é uma inferência coerente com o padrão anterior e com o total relatado. A transcrição atual não enumera literalmente as quatro culturas da última função, tampouco comprova que nenhuma outra mudança tenha ocorrido na suíte. Por isso, não trata essa distribuição como medição independente.

121 testes aprovados significa que os casos executados passaram naquela gravação. Não demonstra cobertura integral de todos os requisitos possíveis.

## 62. Armadilhas comuns

| Armadilha | Consequência | Como evitar |
|---|---|---|
| Repetir toda a política de senhas em cada validator de DTO | Duplicação de testes e manutenção | Testar a política compartilhada e a conexão de cada DTO |
| Enviar a senha aleatória do builder no sucesso de integração | Senha atual não corresponde ao banco | Sobrescrever com a credencial preparada pela fixture |
| Enviar User.Password armazenado como senha | Hash tratado como texto de entrada | Usar a senha de teste em texto puro, guardada apenas na fixture |
| Omitir request.Password em CreateUseCase no teste de nova senha vazia | Mock retorna false e gera outra falha | Configurar a senha atual como correta |
| Confiar apenas em ThrowAsync | Teste pode passar com mensagem errada | Verificar quantidade e conteúdo das falhas |
| Confiar apenas em HTTP 204 | Pode não detectar ausência de alteração | Testar login anteriormente válido e nova credencial |
| Acreditar que cada instância de teste recria a fixture | Dados compartilhados podem permanecer mutados | Compreender o escopo e o armazenamento |
| Confiar na ordem textual dos métodos | Testes podem falhar em outra ordem | Isolar ou restaurar estado |
| Presumir que aleatoriedade garante senhas diferentes | Pequena possibilidade de coincidência | Valores determinísticos no cenário relevante |
| Tratar InMemory como engine relacional de produção | Teste não cobre SQL/transações/restrições reais | Complementar com a tecnologia de banco adequada |
| Guardar credenciais reais em código de teste | Exposição de segredos | Utilizar dados fictícios, ambiente isolado e controle de logs |

## 63. Exercícios de revisão

**1. Por que criar testes para ChangePasswordValidator se ele reutiliza PasswordValidator?**

Para garantir que a política compartilhada está associada corretamente à propriedade NewPassword, sem repetir toda a matriz já testada.

**2. Quais propriedades são preenchidas por RequestChangePasswordJsonBuilder?**

Password e NewPassword.

**3. Por que é aplicado um prefixo à nova senha gerada?**

Para garantir categorias de caracteres requeridas pela política didática de senha.

**4. Quantos casos de teste são executados por uma Theory com três InlineData?**

Normalmente três casos, um para cada conjunto de argumentos.

**5. Qual a mensagem esperada para a nova senha vazia nos testes?**

A mensagem de senha inválida, representada pelo recurso INVALID_PASSWORD.

**6. Qual o papel de LoggedUserBuilder?**

Simular a recuperação da conta autenticada, devolvendo a entidade escolhida pelo teste.

**7. Por que CreateUseCase recebe um User?**

Para configurar o usuário logado e o repositório de atualização com a entidade utilizada no cenário.

**8. Qual é a finalidade do parâmetro opcional password em CreateUseCase?**

Configurar, quando informado, uma chamada de Verify que retorna true.

**9. O que ocorre quando o parâmetro password não é fornecido?**

Seu valor padrão é null. No builder utilizado, a verificação de sucesso não é configurada; o mock Loose retorna false para o método bool.

**10. Por que informar request.Password no teste de nova senha vazia?**

Para garantir que a confirmação da senha atual não produza uma segunda falha, isolando INVALID_PASSWORD.

**11. O que NotThrowAsync comprova?**

Que a ação assíncrona não lança exceção. Sozinho ele não garante persistência ou atualização correta de campos.

**12. Qual a diferença entre Verify do mock e Verify do BCrypt?**

O primeiro retorna um resultado simulado conforme a configuração. O segundo realmente verifica a senha candidata contra o hash.

**13. Por que o teste de integração de sucesso sobrescreve request.Password?**

Porque a senha aleatória não é necessariamente a senha vigente da conta. É preciso enviar a credencial que foi preparada pela factory.

**14. A senha guardada por UserIdentityManager.GetPassword é atualizada automaticamente após PUT?**

Não no desenho apresentado. Ela representa a credencial inicial preservada no seeding.

**15. Quais três respostas HTTP são esperadas no teste de sucesso completo?**

204 na alteração, 401 no login com a senha anterior e 200 no login com a nova.

**16. Por que verificar os dois logins?**

Para confirmar que a antiga deixou de funcionar e a nova passou a funcionar.

**17. Por que o erro de nova senha vazia pode resultar em dois erros quando executado após Success?**

Porque a credencial inicial usada para confirmar a senha atual pode ficar incorreta após a troca, acumulando uma segunda falha de validação.

**18. Por que conferir apenas 400 não é suficiente nesse cenário?**

Porque tanto uma quanto duas falhas podem produzir o mesmo status. A assertion precisa verificar o motivo.

**19. Uma nova instância de classe de teste garante que a class fixture foi recriada?**

Não. O xUnit normalmente cria uma nova instância por teste e compartilha a class fixture no escopo da classe.

**20. Testes da mesma classe precisam rodar em paralelo para interferir entre si?**

Não. O estado alterado por um caso anterior também interfere em uma execução sequencial.

**21. Separar o teste em outra classe garante isolamento do banco em qualquer configuração?**

Não. A independência depende do armazenamento e do escopo das fixtures. Se o banco ou a conta ainda forem compartilhados, a interferência permanece possível.

**22. Como substituir o uso probabilístico de uma senha aleatória incorreta?**

Utilizar credenciais fictícias conhecidas e distintas, preparadas em um estado controlado para cada teste.

**23. EF Core InMemory é equivalente ao banco relacional utilizado em produção?**

Não. Apesar de permitir consultas e alterações através do EF Core, não reproduz toda a semântica relacional.

**24. Quantos testes o professor relatou como aprovados nesta aula?**

121, um aumento de 12 casos em relação à contagem da aula 209.

## 64. Mapa mental e conclusão

```mermaid
mindmap
  root((Testes de alteracao de senha))
    Validator
      RequestChangePasswordJsonBuilder
      Bogus
      PasswordValidator reutilizado
      Success
      Theory com tres valores
    Use case
      LoggedUserBuilder
      UserUpdateOnlyRepositoryBuilder
      UnitOfWorkBuilder
      PasswordEncryptorBuilder
        Verify configurado
        Password opcional
      NotThrowAsync
      ErrorOnValidationException
    Integracao
      CustomWebApplicationFactory
      UserIdentityManager
      Senha original
      DoPut 204
      DoPost login antigo 401
      DoPost login novo 200
      Erro 400 localizado
    Isolamento
      Estado mutavel
      Fixture compartilhada
      Senha inicial desatualizada
      Ordem nao garantida
      Dados deterministicos
      Base e contas independentes
    Resultado relatado
      121 testes aprovados
```

A aula encerra o fluxo de alteração de senha ao unir validações unitárias e um teste de integração que confirma o efeito da mudança por meio do login.

O principal aprendizado é que o resultado de um teste depende não apenas da regra de negócio, mas também da preparação e do isolamento de seus dados. Os testes devem controlar as condições de sucesso, simular apenas a falha desejada e evitar depender implicitamente de outras execuções.

O teste de erro de nova senha no validator e no use case é perfeitamente válido em isolamento. Uma versão de integração também é útil, desde que utilize uma conta cuja senha atual esteja definida e não seja alterada por outro teste.

### Referências técnicas complementares

- [xUnit — Sharing Context between Tests](https://xunit.net/docs/shared-context)
- [xUnit — Running Tests in Parallel](https://xunit.net/docs/running-tests-in-parallel)
- [Microsoft Learn — Testes de integração no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests)
- [Microsoft Learn — Choosing a Testing Strategy no EF Core](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
- [Microsoft Learn — EF Core In-Memory Database Provider](https://learn.microsoft.com/en-us/ef/core/providers/in-memory/)
- [FluentValidation — Testing](https://docs.fluentvalidation.net/en/latest/testing.html)
- [Fluent Assertions — Exceptions](https://fluentassertions.com/exceptions/)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart)
- [Bogus — Gerador de dados fictícios](https://github.com/bchavez/Bogus)
- [BCrypt.Net-Next — Repositório e documentação](https://github.com/BcryptNet/bcrypt.net)
