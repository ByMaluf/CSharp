# Aula 213 — Testes de exclusão da própria conta no CashFlow

> **Objetivo**  
> Testar `DeleteUserAccountUseCase` em isolamento e o endpoint `DELETE /api/user` pela API de teste. Ao final, você deve conseguir explicar o que cada verificação comprova, por que a exclusão de despesa usa uma consulta posterior e como testar a perda de acesso à conta excluída.
>
> **Resultado da aula**  
> O professor acrescenta dois testes de sucesso e relata **123 testes aprovados em 123 executados**. O teste de integração utiliza o token de um membro do time e verifica `204 No Content`. O cenário de administrador e o login posterior são sugestões da aula.
>
> **Fonte e escopo**  
> Transcrição fornecida pelo aluno, com última fala em 5min44s. Os exemplos em C# foram reconstruídos com base na narração e nas aulas relacionadas. A ordem dos argumentos do construtor segue a aula 212. Os nomes locais, as diretivas `using` e os detalhes dos helpers podem variar na solução. Os exemplos adicionais estão sinalizados. A suíte não foi executada de forma independente durante a elaboração deste material.

**Leituras relacionadas**

- [Aula 212 — Implementação da exclusão de conta e ON DELETE CASCADE](212_Excluir_Conta_DeleteUserAccountUseCase_FindAsync_Remove_UnitOfWork_ForeignKey_OnDelete_Cascade_Restrict_SetNull_SetDefault.md)
- [Aula 202 — Exclusão de despesa, DoDelete e isolamento](202_Testes_DeleteExpense_NotThrowAsync_DoDelete_HTTP204_404_xUnit_Fixtures_Paralelismo_Isolamento.md)
- [Aula 174 — Builders de repositório e unidade de trabalho](174_Testes_Unitarios_UseCases_MapperBuilder_Moq_Mock_Object_UnitOfWork_WriteOnlyRepository.md)
- [Aula 198 — CashFlowClassFixture e helpers HTTP](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md)
- [Aula 205 — Contas de teste por papel e despesas associadas](205_Testes_Relatorios_PDF_Excel_Byte_Array_DateOnly_Formato_Y_ContentType_HTTP403_NullForgiving_Fixtures.md)
- [Aula 211 — Login após uma operação que altera o estado da conta](211_Testes_ChangePasswordValidator_ChangePasswordUseCase_PasswordEncryptorBuilder_DoPut_Login_HTTP204_401_200_Isolamento_Fixtures.md)

## 1. O que falta verificar depois de implementar a exclusão?

Na aula 212, o professor excluiu uma conta pelo Swagger e consultou as tabelas no MySQL Workbench. Ele observou que a conta desapareceu e que as despesas vinculadas foram removidas em cascata.

A aula 213 transforma parte dessa demonstração em verificações repetíveis. A pergunta inicial é simples. Se o usuário estiver autenticado e a operação terminar normalmente, como a aplicação vai se comportar em cada camada?

| Camada | Ação executada pelo teste | Resultado verificado na aula |
|---|---|---|
| Aplicação | Chamar `Execute()` com dependências simuladas | A tarefa termina sem lançar exceção |
| API | Enviar `DELETE /api/user` com o token do membro do time | A resposta tem status `204 No Content` |

Um teste pode passar e ainda deixar uma pergunta em aberto. Se o método deixasse de chamar `Commit()`, qual dessas verificações detectaria o problema? A resposta orienta os complementos da segunda parte da aula.

## 2. Roteiro para acompanhar a gravação

| Trecho aproximado | Assunto |
|---|---|
| 00:00–00:47 | Organização da classe de teste unitário |
| 00:47–02:02 | Criação do caso de uso, reaproveitamento dos builders e teste de sucesso |
| 02:02–02:46 | Teste de integração com `DoDelete` e `NoContent` |
| 02:46–03:14 | Possibilidade de testar a própria conta com perfil de administrador |
| 03:14–04:32 | Revisão do teste de despesa com `DELETE` seguido de `GET` |
| 04:32–05:05 | Sugestão de tentar o login após excluir a conta |
| 05:05–05:44 | Execução da suíte no Test Explorer |

## 3. Organização das duas classes

O professor cria uma pasta `Delete` dentro da área de usuários de cada projeto de testes.

```text
tests/
├── UseCases.Test/
│   └── Users/
│       └── Delete/
│           └── DeleteUserAccountUseCaseTest.cs
└── WebApi.Test/
    └── Users/
        └── Delete/
            └── DeleteUserTest.cs
```

Cada classe contém um método `Success` com `[Fact]`. O método privado `CreateUseCase` auxilia a preparação do teste unitário. Somente os dois métodos decorados com `[Fact]` entram na contagem da suíte.

A exclusão da própria conta obtém a identidade pelo usuário autenticado. Como o contrato apresentado dispensa um DTO de entrada, a aula também dispensa um novo builder de request e uma classe de testes de validator.

## 4. O caminho percorrido pela operação

A regra implementada na aula anterior pode ser resumida pelo corpo de `Execute`.

```csharp
public async Task Execute()
{
    var loggedUser = await _loggedUser.Get();

    await _userWriteOnlyRepository.Delete(loggedUser);

    await _unitOfWork.Commit();
}
```

O serviço de identidade encontra a conta. O repositório de escrita prepara a remoção. A unidade de trabalho salva as alterações pendentes no contexto.

```mermaid
flowchart TD
    T["Teste de integração"] --> H["DELETE /api/user com token"]
    H --> A["Autenticação e UserController"]
    A --> U["DeleteUserAccountUseCase.Execute"]
    M["Teste unitário com mocks"] --> U
    U --> L["ILoggedUser.Get"]
    L --> R["IUserWriteOnlyRepository.Delete"]
    R --> C["IUnitOfWork.Commit"]
    C --> F["Execução concluída"]
    F --> X["Teste unitário observa ausência de exceção"]
    F --> Z["API responde 204 ao teste de integração"]
```

Os testes entram em pontos diferentes do fluxo. Na execução unitária, os três serviços são simulados. Na integração, a aplicação resolve os serviços registrados pela factory de testes.

## 5. Por que `Execute()` dispensa um ID?

A conta a remover é a do usuário que fez a requisição. O mesmo princípio já orientava a consulta e a atualização do próprio perfil.

| Operação | Origem da identidade | Recurso escolhido pelo cliente |
|---|---|---|
| Excluir despesa | Token | Uma despesa específica, identificada pela rota |
| Excluir a própria conta | Token | A própria conta, determinada pela identidade autenticada |

No teste unitário, `LoggedUserBuilder.Build(user)` define qual usuário o caso de uso receberá. Na integração, essa escolha ocorre quando o teste seleciona o token.

Essa diferença explica por que o método privado `CreateUseCase(user)` recebe um usuário e `Execute()` permanece sem argumentos. O primeiro configura o ambiente do teste. O segundo é a operação da aplicação.

## 6. Os três builders que já existiam

| Builder | Interface obtida | Papel neste cenário |
|---|---|---|
| `LoggedUserBuilder.Build(user)` | `ILoggedUser` | Devolver o usuário escolhido no teste |
| `UserWriteOnlyRepositoryBuilder.Build()` | `IUserWriteOnlyRepository` | Receber a chamada assíncrona de exclusão |
| `UnitOfWorkBuilder.Build()` | `IUnitOfWork` | Permitir que a execução aguarde a confirmação da operação |

O `UserBuilder` também aparece no teste. Seu produto é uma entidade `User` com dados fictícios. Os outros três builders produzem dependências para o construtor.

Em termos de responsabilidade, `IUserWriteOnlyRepository` disponibiliza a operação `Delete(User user)`. Na atualização de perfil e na troca de senha, a aplicação usava `IUserUpdateOnlyRepository` para obter uma entidade e alterar suas propriedades. Aqui a operação termina na remoção da conta.

## 7. Como o usuário do teste chega até o repositório?

O comportamento central do builder de identidade pode ser representado pelo seguinte trecho.

```csharp
var mock = new Mock<ILoggedUser>();

mock.Setup(service => service.Get())
    .ReturnsAsync(user);

return mock.Object;
```

Quando `Execute` chama `await _loggedUser.Get()`, o objeto devolvido é aquele passado ao builder. Assim o teste controla qual conta a aplicação enxerga como autenticada.

Isso elimina a necessidade de gerar um JWT ou configurar um `HttpContext` no teste unitário. A leitura e a validação do token entram no teste HTTP.

## 8. Montando o caso de uso com `CreateUseCase`

```csharp
private DeleteUserAccountUseCase CreateUseCase(User user)
{
    var writeRepository = UserWriteOnlyRepositoryBuilder.Build();
    var loggedUser = LoggedUserBuilder.Build(user);
    var unitOfWork = UnitOfWorkBuilder.Build();

    return new DeleteUserAccountUseCase(
        loggedUser,
        writeRepository,
        unitOfWork);
}
```

O método segue a ordem do construtor documentado na aula 212. A ordem em que as variáveis locais são declaradas é livre. O construtor precisa receber cada serviço na posição correspondente ao seu tipo.

Criar uma nova instância em cada chamada facilita a preparação de cenários independentes. Por exemplo, uma futura simulação de erro do repositório pode ter sua própria configuração sem alterar o cenário de sucesso.

## 9. O teste unitário de sucesso

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var user = UserBuilder.Build();
    var useCase = CreateUseCase(user);

    // Act: preparar a chamada que o Fluent Assertions executará
    Func<Task> act = () => useCase.Execute();

    // Assert
    await act.Should().NotThrowAsync();
}
```

A expressão lambda adia a chamada. É `NotThrowAsync()` que invoca a função e aguarda sua conclusão. Com isso o teste observa uma eventual exceção durante a execução assíncrona.

Há uma sutileza no comentário de Act. A atribuição a `act` cria um delegado. A exclusão ainda não foi solicitada naquele momento. Executar `await useCase.Execute()` antes da assertion e depois invocar o delegado faria a operação rodar duas vezes.

## 10. O que significa dizer que o método “não devolve nada”?

A assinatura real é `Task Execute()`. O chamador recebe uma tarefa que permite aguardar o fim da operação e observar uma falha. O contrato não entrega um objeto de resposta como `Task<ResponseUserProfileJson>`.

| Expressão | O que acontece |
|---|---|
| `Func<Task> act = () => useCase.Execute()` | Armazena uma função que executará a operação |
| `await act.Should().NotThrowAsync()` | Invoca essa função e verifica a conclusão sem exceções |
| `await useCase.Execute()` | Executa diretamente e propaga eventuais exceções ao xUnit |

A terceira forma também faz o teste falhar se uma exceção escapar. A forma usada pelo professor explicita a expectativa e mantém o padrão de assertions utilizado nas aulas anteriores.

## 11. Classe `DeleteUserAccountUseCaseTest` consolidada

```csharp
using System;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

// Acrescente os namespaces da entidade User, do caso de uso
// e dos builders conforme a organização da solução CashFlow.

public class DeleteUserAccountUseCaseTest
{
    [Fact]
    public async Task Success()
    {
        var user = UserBuilder.Build();
        var useCase = CreateUseCase(user);

        Func<Task> act = () => useCase.Execute();

        await act.Should().NotThrowAsync();
    }

    private DeleteUserAccountUseCase CreateUseCase(User user)
    {
        var writeRepository =
            UserWriteOnlyRepositoryBuilder.Build();

        var loggedUser = LoggedUserBuilder.Build(user);
        var unitOfWork = UnitOfWorkBuilder.Build();

        return new DeleteUserAccountUseCase(
            loggedUser,
            writeRepository,
            unitOfWork);
    }
}
```

A configuração dos serviços reaproveita os utilitários do projeto. Os builders precisam fornecer implementações que permitam aguardar `Delete` e `Commit`. Na seção 13, os mocks ficam expostos para que o teste possa verificar essas chamadas diretamente.

## 12. Qual defeito poderia passar pelo teste unitário?

Considere uma regressão hipotética em que alguém remove o corpo de `Execute` e devolve uma tarefa já concluída.

```csharp
// Exemplo propositalmente incorreto para discutir cobertura.
public Task Execute() => Task.CompletedTask;
```

O teste de sucesso continuaria verde porque nenhuma exceção seria lançada. Se o controller continuasse chamando esse método e retornando `NoContent()`, um teste que verificasse somente o status HTTP também poderia passar.

Essa é a razão para formular uma segunda pergunta ao revisar um teste. **Se eu remover a operação que deveria acontecer, o teste falha?**

| Defeito hipotético | `NotThrowAsync` isolado detecta? | Qual verificação ajudaria? |
|---|---|---|
| O caso de uso lança uma exceção inesperada | Sim | A própria assertion da aula |
| O caso de uso termina sem chamar `Delete` | Não | Verificar a interação com o repositório |
| A chamada de `Commit` foi removida | Não | Verificar a interação ou observar o estado em outra requisição |
| A operação afeta outra conta | Pode passar | Verificar o usuário recebido e preservar uma segunda conta de controle |

## 13. Complemento técnico — verificar a conta e o `Commit` com Moq

O teste abaixo amplia a cobertura das três interações. Ele pode substituir a versão mínima para fins de estudo. O professor manteve a versão com `NotThrowAsync`.

```csharp
using Moq;

[Fact]
public async Task Success_Deletes_Logged_User_And_Commits()
{
    var user = UserBuilder.Build();

    var loggedUser = new Mock<ILoggedUser>();
    loggedUser.Setup(service => service.Get())
        .ReturnsAsync(user);

    var repository = new Mock<IUserWriteOnlyRepository>();
    repository.Setup(repo => repo.Delete(It.IsAny<User>()))
        .Returns(Task.CompletedTask);

    var unitOfWork = new Mock<IUnitOfWork>();
    unitOfWork.Setup(work => work.Commit())
        .Returns(Task.CompletedTask);

    var useCase = new DeleteUserAccountUseCase(
        loggedUser.Object,
        repository.Object,
        unitOfWork.Object);

    await useCase.Execute();

    loggedUser.Verify(service => service.Get(), Times.Once());

    repository.Verify(repo => repo.Delete(
        It.Is<User>(account => account.Id == user.Id)),
        Times.Once());

    repository.Verify(repo => repo.Delete(It.IsAny<User>()),
        Times.Once());

    unitOfWork.Verify(work => work.Commit(), Times.Once());
}
```

`Setup` define o comportamento antes da execução. `Verify` examina as chamadas registradas depois dela.

As duas verificações de `Delete` respondem a perguntas diferentes. A primeira exige que o ID da conta seja o esperado. A segunda limita o total de remoções a uma, o que detectaria uma exclusão adicional de outra conta. Prepare um usuário com ID distinto do valor padrão caso o builder deixe esse valor em zero.

O código verifica as chamadas, sem exigir uma ordem específica entre elas. A gravação real no MySQL exige outra forma de observação.

## 14. Complemento técnico — se a exclusão falhar, a aplicação deve solicitar o commit?

A sequência da aula 212 aguarda `Delete` antes de chegar a `Commit`. Um teste de falha permite documentar essa dependência.

```csharp
[Fact]
public async Task Error_Delete_Fails_Does_Not_Commit()
{
    var user = UserBuilder.Build();
    var repository = new Mock<IUserWriteOnlyRepository>();
    var unitOfWork = new Mock<IUnitOfWork>();

    var failure = new InvalidOperationException(
        "Falha simulada no repositório de teste.");

    repository.Setup(repo => repo.Delete(user))
        .ThrowsAsync(failure);

    var useCase = new DeleteUserAccountUseCase(
        LoggedUserBuilder.Build(user),
        repository.Object,
        unitOfWork.Object);

    Func<Task> act = () => useCase.Execute();

    var error = await act.Should()
        .ThrowAsync<InvalidOperationException>();

    error.Which.Should().BeSameAs(failure);
    unitOfWork.Verify(work => work.Commit(), Times.Never());
}
```

A exceção simulada representa uma falha ao preparar a exclusão. Uma restrição de chave estrangeira verificada durante `SaveChangesAsync` precisaria de outro cenário, pois nessa situação `Commit` já teria sido chamado.

## 15. Teste de integração e preparação da API

A classe `DeleteUserTest` herda de `CashFlowClassFixture` para acessar os helpers HTTP. A `CustomWebApplicationFactory` prepara a aplicação de teste e os dados necessários para o cenário.

```csharp
public class DeleteUserTest : CashFlowClassFixture
{
    private const string METHOD = "api/user";
    private readonly string _token;

    public DeleteUserTest(CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.User_Team_Member.GetToken();
    }

    // Método Success na seção 18.
}
```

A chamada `base(factory)` permite que a classe base prepare o cliente HTTP. O construtor da classe de teste obtém o token gerado para o membro do time.

A constante `METHOD` armazena o caminho relativo. Embora o nome da constante acompanhe a convenção do curso, o verbo HTTP é selecionado por `DoDelete`.

## 16. O helper `DoDelete` já existia

A aula 202 introduziu esse helper para excluir despesas. Sua estrutura documentada é a seguinte.

```csharp
protected async Task<HttpResponseMessage> DoDelete(
    string requestUri,
    string token,
    string culture = "en")
{
    AuthorizeRequest(token);
    ChangeRequestCulture(culture);

    return await _httpClient.DeleteAsync(requestUri);
}
```

Ele recebe o caminho relativo, prepara a autenticação e a cultura da requisição e envia um `DELETE`. A classe derivada pode usar o método porque ele é `protected`.

Na conta, a chamada fica assim.

```csharp
using var response = await DoDelete(
    requestUri: METHOD,
    token: _token);
```

Na despesa, a rota incluía o identificador do recurso.

```csharp
using var response = await DoDelete(
    requestUri: $"api/expenses/{_expenseId}",
    token: _token);
```

Esses fragmentos pertencem a testes diferentes. O mesmo helper atende às duas rotas porque a construção do endereço fica a cargo do teste.

## 17. Por que esperar `204 No Content`?

A action da aula 212 aguarda o caso de uso e retorna `NoContent()`. O teste deve falhar se a API trocar esse retorno por outro status, mesmo que também indique sucesso.

```csharp
response.StatusCode.Should().Be(HttpStatusCode.NoContent);
```

Uma verificação genérica de `IsSuccessStatusCode` também aceitaria `200 OK` e `202 Accepted`. Nesse endpoint, o contrato prevê que a operação terminou e que a resposta não contém uma representação do usuário.

O teste da aula verifica somente o status. Como verificação adicional do contrato HTTP, pode-se conferir o corpo vazio sem tentar desserializar JSON.

```csharp
var bytes = await response.Content.ReadAsByteArrayAsync();
bytes.Should().BeEmpty();
```

Conferir o corpo vazio acrescenta uma verificação do formato da resposta. O estado persistido da conta continua sendo uma questão separada.

## 18. Classe `DeleteUserTest` consolidada

```csharp
using System.Net;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

// Acrescente os namespaces de CashFlowClassFixture
// e CustomWebApplicationFactory usados na solução.

public class DeleteUserTest : CashFlowClassFixture
{
    private const string METHOD = "api/user";
    private readonly string _token;

    public DeleteUserTest(CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.User_Team_Member.GetToken();
    }

    [Fact]
    public async Task Success()
    {
        using var response = await DoDelete(
            requestUri: METHOD,
            token: _token);

        response.StatusCode.Should()
            .Be(HttpStatusCode.NoContent);
    }
}
```

`using var` libera o `HttpResponseMessage` ao final do escopo. O `await` garante que a resposta esteja disponível antes da assertion.

**Até aqui, a versão consolidada reproduz o cenário de integração narrado pelo professor.** O método faz uma requisição com o token de membro do time. As próximas seções tratam da comparação com despesas e das extensões sugeridas.

## 19. Qual conta é excluída quando muda o token?

O professor comenta que o cenário pode ser repetido com o token de uma conta com papel de administrador.

| Token fornecido | Conta que a requisição deve atingir | Situação na aula |
|---|---|---|
| `factory.User_Team_Member.GetToken()` | Própria conta do membro do time | Teste demonstrado |
| `factory.User_Admin.GetToken()` | Própria conta do administrador | Extensão sugerida |

O contrato `DELETE /api/user` continua sem parâmetro de usuário em ambos os casos. O teste com administrador exercita a possibilidade de o administrador encerrar a própria conta. Permissão para apagar a conta de terceiros exigiria um requisito e um contrato específicos.

A aula 205 já documentou os dois perfis preparados pela factory. Para testar os dois, confira se o ambiente oferece identidades e registros distintos para cada papel.

## 20. Sugestão do professor — testar membro e administrador

O exemplo abaixo transforma a sugestão em uma `Theory`. Use-o como alternativa ao `Success` da seção 18 em uma fixture preparada para esses dois casos.

```csharp
public class DeleteOwnAccountByRoleTest : CashFlowClassFixture
{
    private readonly CustomWebApplicationFactory _factory;

    public DeleteOwnAccountByRoleTest(
        CustomWebApplicationFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Success_Deletes_Own_Account(bool isAdmin)
    {
        var account = isAdmin
            ? _factory.User_Admin
            : _factory.User_Team_Member;

        using var result = await DoDelete(
            requestUri: "api/user",
            token: account.GetToken());

        result.StatusCode.Should()
            .Be(HttpStatusCode.NoContent);
    }
}
```

Cada linha seleciona uma conta diferente. Se os casos compartilham a mesma base, ambos precisam permanecer válidos em qualquer ordem. Evite reutilizar o mesmo registro em outro teste destrutivo.

Esse exemplo exercita o status nos dois perfis. Para verificar também a identidade afetada, observe os dados de cada conta após a operação, como na seção 27.

## 21. A verificação adicional usada na exclusão de despesa

O professor abre o teste de exclusão de despesa da aula 202. Ele usa o mesmo endereço e o mesmo token na exclusão e na consulta posterior.

```csharp
var uri = $"api/expenses/{_expenseId}";

using var deletion = await DoDelete(
    requestUri: uri,
    token: _token);

deletion.StatusCode.Should()
    .Be(HttpStatusCode.NoContent);

using var lookup = await DoGet(
    requestUri: uri,
    token: _token);

lookup.StatusCode.Should()
    .Be(HttpStatusCode.NotFound);
```

A primeira resposta informa que a API concluiu a exclusão. A segunda mostra que aquela despesa já não pode ser recuperada pelo mesmo usuário, usando o mesmo ID.

Para tornar o teste ainda mais preciso, pode-se iniciar com um `GET` que devolva `200 OK`. Essa pré-condição ajuda a detectar uma fixture que forneceu um ID inexistente ou uma despesa de outro usuário.

## 22. Por que testar login ao excluir a conta?

Depois de excluir uma despesa, o usuário continua existindo e pode fazer outra requisição autenticada para consultar o recurso.

Depois de excluir a conta, a própria identidade usada nas requisições protegidas pode deixar de ser resolvida. Isso muda a escolha da verificação posterior.

| Recurso | Operação principal | Verificação adicional | Resultado esperado no CashFlow |
|---|---|---|---|
| Despesa | `DELETE /api/expenses/{id}` | `GET` com o mesmo ID e token | `404 Not Found` |
| Conta | `DELETE /api/user` | `POST /api/login` com as credenciais anteriores | `401 Unauthorized` |

O login tenta autenticar novamente a pessoa. Ele permite verificar o efeito percebido por quem usa o sistema sem pressupor uma política específica para tokens antigos.

A resposta de `GET /api/user` com um JWT anterior à exclusão não foi demonstrada. Seu resultado depende de como a aplicação trata uma identidade que já não existe.

## 23. Sugestão do professor — tentar autenticar após o DELETE

O professor recomenda, como extensão opcional, verificar `401` no login com os dados da conta excluída. O exemplo acrescenta uma etapa de preparação para demonstrar que as credenciais funcionavam antes.

```mermaid
sequenceDiagram
    participant T as Teste
    participant A as API CashFlow
    T->>A: POST /api/login com os dados da fixture
    A-->>T: 200 OK
    T->>A: DELETE /api/user com o token da mesma conta
    A-->>T: 204 No Content
    T->>A: POST /api/login com os mesmos dados
    A-->>T: 401 Unauthorized
```

A primeira requisição evita um falso positivo. Se a senha estivesse errada desde o início, o último `401` surgiria mesmo que a conta continuasse ativa.

O login deve utilizar o e-mail e a senha original de teste preservados pela factory. As aulas 190 e 211 explicam por que `GetPassword()` é usado nesse contexto. O hash persistido não serve como senha de entrada do endpoint.

## 24. Exemplo completo de login antes e depois da exclusão

Esta versão usa um cliente próprio da factory para os dois logins. O `DoDelete` da classe base continua enviando o Bearer token. Assim a configuração de autorização feita pelo helper no cliente do DELETE não interfere nas requisições de login.

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

// Importar RequestLoginJson e a infraestrutura de teste do projeto.

public class DeleteUserLoginTest : CashFlowClassFixture
{
    private readonly CustomWebApplicationFactory _factory;

    public DeleteUserLoginTest(
        CustomWebApplicationFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Deleted_Account_Cannot_Log_In_Again()
    {
        var account = _factory.User_Team_Member;
        var request = new RequestLoginJson
        {
            Email = account.GetEmail(),
            Password = account.GetPassword()
        };

        using var loginClient = _factory.CreateClient();

        using var before = await loginClient.PostAsJsonAsync(
            "api/login", request);

        before.StatusCode.Should().Be(HttpStatusCode.OK);

        using var deletion = await DoDelete(
            requestUri: "api/user",
            token: account.GetToken());

        deletion.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var after = await loginClient.PostAsJsonAsync(
            "api/login", request);

        after.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
```

**Como utilizar o exemplo.** Reserve uma conta intacta para este teste ou use a versão acima no lugar do teste mínimo. Se o armazenamento for compartilhado com outro cenário que já excluiu a mesma conta, o primeiro login falhará.

Os três passos formam uma única situação de negócio. O próprio método controla a ordem por meio de `await` e prepara todos os dados de que necessita.

## 25. O que significa o `401` posterior?

O par `200 antes → 401 depois` mostra que as mesmas credenciais deixaram de ser aceitas para um novo login após a operação. É uma verificação útil da experiência do usuário.

O mesmo efeito poderia ocorrer se uma aplicação bloqueasse a conta, alterasse a senha ou aplicasse exclusão lógica. Para afirmar que as linhas de `Users` e `Expenses` desapareceram, é preciso observar o armazenamento da aplicação de teste.

Há ainda uma pergunta independente sobre sessões existentes. Um login posterior usa as credenciais da conta para obter acesso. Testar a revogação de um token emitido antes do DELETE exigiria guardar aquele token e chamar um endpoint protegido após a operação, com uma política de resposta definida pelo projeto.

## 26. EF Core InMemory e a exclusão em cascata

O professor chama atenção para o estado mantido em memória durante a integração. Uma requisição pode alterar os dados que a próxima consulta enxerga. É por isso que o teste com chamadas consecutivas pode detectar uma falha de persistência no ambiente configurado.

Há uma diferença importante para a aula 212. O provider `Microsoft.EntityFrameworkCore.InMemory` não implementa exclusão em cascata no próprio banco. Quando os dependentes estão carregados e rastreados, o EF Core pode propagar a exclusão no lado da aplicação. Uma chave estrangeira `ON DELETE CASCADE` no MySQL também pode atuar quando as despesas nem sequer foram carregadas pelo contexto.

| Ambiente | Pergunta que o teste pode responder |
|---|---|
| Caso de uso com Moq | O código solicitou a exclusão da conta certa e chamou `Commit`? |
| API com InMemory | A aplicação responde com `204` e deixa de aceitar o login nas condições da fixture? |
| API com MySQL de teste e migrations aplicadas | A conta e as despesas vinculadas desapareceram sob as constraints reais? |

Para validar a regra relacional específica do CashFlow, use uma instância MySQL de teste com as migrations aplicadas. Consulte a documentação oficial sobre [exclusão em cascata no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/cascade-delete) e [estratégias de teste por provider](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy).

## 27. Complemento técnico — verificar também as despesas e proteger outra conta

Uma verificação forte da regra da aula 212 precisa incluir registros que devem permanecer. Se a API removesse todas as despesas por engano, conferir apenas que as despesas da conta A sumiram produziria um falso positivo.

Prepare duas contas descartáveis, A e B, com IDs distintos. Antes de executar o endpoint, confirme que cada uma existe e tem pelo menos uma despesa, e guarde os IDs das despesas de B.

| Estado a observar | Antes | Depois do DELETE autenticado como A |
|---|---|---|
| Conta A | Existe | Ausente |
| Despesas de A | Uma ou mais | Nenhuma |
| Conta B | Existe | Continua presente |
| Despesas de B | Conjunto conhecido de IDs | Mesmo conjunto de IDs |

O fragmento a seguir mostra as consultas de verificação. Ele pressupõe acesso ao `CashFlowDbContext` de um ambiente relacional de testes. `accountAId` e `accountBId` representam as chaves capturadas no preparo dos dados. `expectedExpenseIdsB` contém os IDs de B obtidos antes da exclusão.

```csharp
// Abrir um novo escopo de leitura após o DELETE.
// db é um CashFlowDbContext desse novo escopo.

var existsA = await db.Users
    .AsNoTracking()
    .AnyAsync(u => u.Id == accountAId);

var hasExpensesA = await db.Expenses
    .AsNoTracking()
    .AnyAsync(e => e.UserId == accountAId);

var existsB = await db.Users
    .AsNoTracking()
    .AnyAsync(u => u.Id == accountBId);

var remainingExpenseIdsB = await db.Expenses
    .AsNoTracking()
    .Where(e => e.UserId == accountBId)
    .Select(e => e.Id)
    .ToListAsync();

existsA.Should().BeFalse();
hasExpensesA.Should().BeFalse();
existsB.Should().BeTrue();
remainingExpenseIdsB.Should().BeEquivalentTo(expectedExpenseIdsB);
```

Faça as leituras de preparação e conferência em escopos separados do contexto que atende à requisição HTTP. Isso evita que o próprio teste carregue as despesas no contexto de exclusão e mascare uma falha na cascata do banco.

O fragmento requer acesso ao contexto, ao namespace do EF Core e a uma fixture adequada. Esses detalhes de infraestrutura são uma extensão da documentação. O professor verificou manualmente a remoção no Workbench na aula anterior.

## 28. Isolamento de uma operação destrutiva

A aula 211 mostrou como uma mudança de senha pode invalidar os dados iniciais de uma fixture. Com a exclusão, a conta inteira deixa de existir.

O xUnit cria uma instância da classe de teste para cada caso, mas uma class fixture pode ser compartilhada pelos casos da classe. Recriar a classe ou obter novamente o token não restaura a linha no banco.

Uma forma prática de revisar a preparação é imaginar que os métodos executem na ordem inversa. Se algum cenário só funcionar depois de outro, há uma dependência de estado a corrigir.

- Reserve uma conta para cada teste que a exclui ou restaure o estado inicial de forma confiável.
- Quando separar cenários em classes, confira também se o armazenamento é independente.
- Mantenha no mesmo método as chamadas que formam uma sequência de negócio, como login, exclusão e tentativa de novo login.
- Use uma conta B exclusiva como controle se outro teste puder removê-la ao mesmo tempo.

Essas precauções valem principalmente para quem adicionar os cenários opcionais ao teste mínimo. Veja também [compartilhamento de contexto no xUnit](https://xunit.net/docs/shared-context).

## 29. Como diagnosticar uma falha no Test Explorer

| Sintoma | Primeira verificação |
|---|---|
| `NotThrowAsync` falhou | Leia a exceção original e confira se o mock de `Get()` devolveu o usuário esperado |
| `DELETE` respondeu `401` em vez de `204` | Confira o token, o usuário selecionado e o header de autorização enviado pelo helper |
| `DELETE` respondeu `404` | Confira a rota `api/user` e a configuração do servidor de teste |
| O login inicial já responde `401` | Revise o seeding, a senha original e possíveis alterações da conta por outro teste |
| O login após o DELETE responde `200` | Confirme se login e token pertencem à mesma conta e se `Delete` e `Commit` foram executados |
| As despesas de A permaneceram | Identifique o provider de teste e verifique a FK aplicada no MySQL |
| O teste passa isolado e falha com a suíte | Investigue estado compartilhado e ordem de execução |

A tabela orienta a investigação. Um status HTTP sozinho não identifica de forma conclusiva a causa de uma falha.

## 30. Resultado no Test Explorer

| Marco | Total de testes aprovados informado pelo professor |
|---|---:|
| Aula 211 — alteração de senha | 121 |
| Aula 212 — exclusão de conta demonstrada manualmente | Sem nova contagem |
| Aula 213 — execução completa | 123 |

A diferença de **dois casos** corresponde aos dois métodos de sucesso apresentados nesta aula.

| Classe | Verificação demonstrada |
|---|---|
| `DeleteUserAccountUseCaseTest.Success` | `Execute()` termina sem lançar exceção |
| `DeleteUserTest.Success` | `DELETE /api/user` com token do membro retorna `204` |

A gravação termina com **123 aprovados de 123 executados**. Os cenários de administrador, login posterior, `Verify` e conferência relacional são extensões e ficam fora da contagem relatada. O resultado informa o sucesso dos casos existentes e não mede o percentual de cobertura de código.

## 31. Exercícios de revisão

Tente responder antes de abrir o gabarito. As primeiras questões recuperam os conceitos. As últimas pedem que você identifique falhas de cobertura e proponha melhorias.

1. Quais são as duas classes de teste criadas nesta aula?
2. Como o caso de uso descobre qual conta excluir quando `Execute()` não recebe um ID?
3. Qual é a diferença entre o objeto criado por `UserBuilder` e aquele criado por `LoggedUserBuilder`?
4. Quais são as três dependências montadas por `CreateUseCase`?
5. Por que a atribuição de uma lambda a `Func<Task>` ainda não executa a exclusão?
6. O que `NotThrowAsync` comprova quando a assertion é aguardada?
7. Se `Execute()` passar a devolver apenas `Task.CompletedTask`, quais verificações da aula podem continuar passando?
8. Como o Moq permite identificar que `Commit` deixou de ser chamado?
9. Por que o teste de usuário reutiliza `DoDelete` sem concatenar um ID ao caminho?
10. Qual status o teste de integração espera e o que ele significa nesse contrato?
11. O que muda ao usar o token de administrador?
12. Por que a exclusão de despesa usa `GET` posterior e a exclusão da conta pode usar uma tentativa de login?
13. Por que verificar o login antes de excluir a conta deixa o cenário mais confiável?
14. O que o login posterior com `401` permite concluir sobre a remoção física dos dados?
15. Como confirmar que as despesas de outra conta foram preservadas?
16. Por que o teste com EF Core InMemory não certifica a regra `ON DELETE CASCADE` do MySQL?
17. Como evitar que dois testes independentes excluam o mesmo usuário?
18. Quantos casos o professor executou e quais extensões ficaram fora da demonstração?

<details>
<summary><strong>Gabarito comentado das 18 questões</strong></summary>

1. `DeleteUserAccountUseCaseTest` no projeto de casos de uso e `DeleteUserTest` no projeto de integração.
2. `ILoggedUser.Get()` entrega a entidade associada à identidade autenticada. O caso de uso encaminha essa entidade ao repositório.
3. `UserBuilder` cria dados de uma entidade. `LoggedUserBuilder` configura um serviço simulado para devolver aquela entidade.
4. `ILoggedUser`, `IUserWriteOnlyRepository` e `IUnitOfWork`.
5. O delegado guarda uma chamada para execução futura. `NotThrowAsync` a invoca e aguarda sua conclusão.
6. Que a operação terminou sem lançar uma exceção observada pela assertion.
7. Tanto a assertion de ausência de exceção quanto a de status `204` podem passar se o controller continuar retornando `NoContent()` ao fim do método.
8. Com `unitOfWork.Verify(work => work.Commit(), Times.Once())` depois da execução.
9. A API deriva a identidade do token. O endereço da conta atual é `api/user`.
10. `204 No Content` comunica a conclusão bem-sucedida sem conteúdo de resposta.
11. A identidade que solicita a exclusão muda. O administrador continua excluindo a própria conta.
12. A despesa tem ID próprio e seu titular continua autenticável. Na conta, um novo login verifica se as credenciais antigas ainda dão acesso.
13. Um `200` inicial elimina a possibilidade de a senha do teste já estar incorreta antes da exclusão.
14. `401` mostra que aquele login foi rejeitado. A remoção das linhas precisa de verificação do armazenamento, porque bloqueio ou desativação também podem impedir login.
15. Prepare uma segunda conta com despesas conhecidas e compare os seus IDs antes e depois de excluir a primeira.
16. A propagação realizada pelo EF Core em entidades rastreadas difere da cascata que o MySQL executa por meio de uma FK aplicada no banco.
17. Use contas descartáveis específicas por cenário ou restaure a base de maneira controlada. Uma nova classe de teste só isola os dados se o armazenamento também for isolado.
18. Foram relatados 123 casos aprovados. O teste com administrador e a tentativa de login após excluir a conta foram sugeridos pelo professor. As verificações extras com Moq e MySQL são complementos deste material.

</details>

## 32. Mapa mental e conclusão

```mermaid
mindmap
  root((Exclusão da própria conta))
    Teste unitário
      UserBuilder
      CreateUseCase
        LoggedUserBuilder
        UserWriteOnlyRepositoryBuilder
        UnitOfWorkBuilder
      Execute e NotThrowAsync
    Integração demonstrada
      Token do membro
      DoDelete
      HTTP 204
    Sugestões do professor
      Token do administrador
      Novo login com HTTP 401
    Verificações complementares
      Conta correta e Commit
      Login válido antes da exclusão
      Despesas removidas no MySQL
      Segunda conta preservada
      Isolamento da fixture
    Resultado informado
      123 testes aprovados
```

Para revisar esta aula, volte à hipótese da seção 12. Um método vazio pode satisfazer uma assertion de ausência de exceção e permitir uma resposta `204`. Cada verificação adicional torna observável uma consequência diferente da exclusão.

Para saber se o caso de uso encaminhou a conta correta, observe o argumento do repositório. Para saber se o usuário ainda consegue entrar, tente autenticar com credenciais previamente válidas. Para saber se a cascata removeu somente os registros previstos, consulte uma base relacional isolada com duas contas.

### Referências técnicas

- [Fluent Assertions — Verificação de exceções em chamadas assíncronas](https://fluentassertions.com/exceptions/)
- [Moq — Setup, Verify e contagem de chamadas](https://github.com/devlooped/moq/wiki/Quickstart)
- [Microsoft Learn — Testes de integração no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests)
- [xUnit — Compartilhamento de contexto e class fixtures](https://xunit.net/docs/shared-context)
- [EF Core — Comportamento da exclusão em cascata](https://learn.microsoft.com/en-us/ef/core/saving/cascade-delete)
- [EF Core — Estratégias para testar a persistência](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
- [RFC 9110 — Semântica de DELETE e respostas HTTP](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.5)
