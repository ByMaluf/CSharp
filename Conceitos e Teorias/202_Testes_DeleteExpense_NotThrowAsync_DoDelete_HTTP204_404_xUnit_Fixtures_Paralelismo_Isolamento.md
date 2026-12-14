# Aula 202 — Testes de exclusão de despesas: NotThrowAsync, DoDelete, HTTP 204 e 404, fixtures, paralelismo e isolamento

> **Objetivos:** implementar testes unitários e de integração para a exclusão de despesas e compreender o ciclo de vida das classes de testes, o compartilhamento de fixtures, a independência entre cenários e a execução paralela no xUnit.
>
> **Pré-requisitos:** [Aula 115 — Endpoint DELETE](115_Endpoint_DELETE_Despesa_Repository_Remove_UnitOfWork_Documentacao_XML_HTTP_204_404.md), [Aula 181 — IClassFixture e WebApplicationFactory](181_Testes_de_Integracao_WebAPI_xUnit_IClassFixture_WebApplicationFactory_Program_Partial.md), [Aula 184 — EF Core InMemory](184_Testes_de_Integracao_EFCore_InMemory_ConfigureServices_AddDbContext_ServiceProvider_Isolamento.md), [Aula 194 — DELETE e autorização por proprietário](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md), [Aula 196 — Builders e testes unitários](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md), [Aula 198 — CashFlowClassFixture](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md), [Aula 199 — DoGet e seeding](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md), [Aula 200 — Consulta individual](200_Testes_GetExpenseById_Nullable_Moq_NotFoundException_Cast_Enums_GetExpenseId_DateTime_Enum_IsDefined.md) e [Aula 201 — Identity Managers](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida integralmente no arquivo, 494 linhas, última fala iniciada em 14min43s. O professor apresenta dois métodos unitários e dois métodos de integração para exclusão, acrescenta DoDelete à classe base e dedica a segunda metade da aula à execução dos testes e ao isolamento do estado.
>
> **Fidelidade:** os fragmentos abaixo são reconstruídos da narração e das aulas anteriores; a ordem exata dos parâmetros do construtor de DeleteExpenseUseCase, os nomes de alguns campos, o ID inexistente e os atributos do teste HTTP negativo não são integralmente verbalizados. O ID 1000 e a parametrização por culturas seguem, como reconstrução, os exemplos anteriores. A aula atual menciona um teste HTTP de erro na consulta por ID já existente; sua implementação não havia sido mostrada explicitamente na transcrição da aula 200. A expressão oral "receita" no início refere-se a despesas. As grafias CashFlowClassFixture, AuthorizeRequest e ChangeRequestCulture seguem a normalização das aulas anteriores. A transcrição não mostra uma nova execução da suíte, nem uma contagem de aprovações. O último total confirmado continua sendo 64 testes na aula 201. Os exemplos de Verify, isolamento explícito, GET anterior ao DELETE e consulta direta ao banco são complementos identificados, não implementações atribuídas ao professor. Nenhum código foi compilado independentemente.

## 1. Os dois objetivos da aula

O primeiro objetivo consiste em ampliar a cobertura dos casos de uso de despesas, agora para o fluxo de exclusão.

O segundo é compreender por que um teste que modifica o banco de dados pode interferir em outro teste, mesmo quando ambos funcionam individualmente.

| Objetivo | Conceitos |
|---|---|
| Exclusão | Task sem resultado, NotThrowAsync, NotFoundException, DELETE, 204 e 404 |
| Infraestrutura | IClassFixture, ciclo de vida, banco InMemory, compartilhamento de estado, ordem de execução e paralelismo |

A segunda parte é particularmente importante porque uma suíte pode apresentar resultados diferentes em função de dependências acidentais entre cenários.

## 2. Relembrando DeleteExpenseUseCase

O caso de uso já foi refatorado na aula 194 para respeitar a propriedade das despesas.

```csharp
public async Task Execute(long id)
{
    var loggedUser = await _loggedUser.Get();

    var expense = await _expenseReadOnly
        .GetById(loggedUser, id);

    if (expense is null)
    {
        throw new NotFoundException(
            ResourceErrorMessages.ExpenseNotFound);
    }

    await _repository.Delete(id);

    await _unitOfWork.Commit();
}
```

O código representa a implementação discutida anteriormente, com nomes de dependências representativos.

O caso de uso precisa validar tanto a existência do recurso quanto sua associação ao usuário autenticado.

A consulta de leitura já contém os dois critérios. Quando não há correspondência, a execução termina antes das operações de escrita.

## 3. Fluxo de exclusão

```text
Execute(id)
    |
    +-- ILoggedUser.Get()
    |
    +-- GetById(user, id)
            |
            +-- null
            |     +-- NotFoundException
            |
            +-- Expense
                  +-- Delete(id)
                  +-- Commit()
                  +-- conclusão sem resultado de negócio
```

O repositório de leitura identifica a despesa acessível.

O repositório de escrita prepara a remoção.

A unidade de trabalho confirma as alterações.

As responsabilidades permanecem separadas conforme os contratos de repositório estudados anteriormente.

## 4. Task versus Task<T>

O professor afirma que Execute não devolve nada. A formulação tecnicamente mais precisa é: o método devolve uma Task, porém não produz um valor de resultado de negócio.

| Declaração | Significado |
|---|---|
| void | Não devolve valor nem uma tarefa aguardável |
| Task | Representa uma operação assíncrona sem resultado tipado |
| Task<T> | Representa uma operação assíncrona que produz T |

Por exemplo:

```csharp
await useCase.Execute(expense.Id);
```

A conclusão bem-sucedida da Task é observável, assim como uma falha representada por exceção.

Não se deve alterar o método para async void. Métodos que retornam Task permitem ao chamador e ao framework de testes aguardar sua conclusão e observar exceções.

## 5. Organização dos testes

Estrutura lógica reconstruída:

```text
UseCases.Test/
    Expenses/
        Delete/
            DeleteExpenseUseCaseTest.cs

WebAPI.Test/
    Expenses/
        Delete/
            DeleteExpenseTest.cs
```

O professor organiza os testes de exclusão em classes distintas dos testes de listagem e consulta individual.

Essa escolha também se relaciona com o escopo da fixture e o estado compartilhado, assunto da segunda parte da aula.

## 6. Dependências do teste unitário

Não é necessário construir novos builders.

| Dependência | Builder reutilizado |
|---|---|
| IExpensesWriteOnlyRepository | ExpensesWriteOnlyRepositoryBuilder |
| IExpensesReadOnlyRepository | ExpensesReadOnlyRepositoryBuilder |
| IUnitOfWork | UnitOfWorkBuilder |
| ILoggedUser | LoggedUserBuilder |

Diferentemente do caso de uso de consulta, DeleteExpenseUseCase não precisa de IMapper: não produz um DTO de resposta.

Os quatro colaboradores são simulados nos testes unitários apresentados.

## 7. Configuração do repositório de leitura

A aula 200 acrescentou GetById ao builder:

```csharp
public ExpensesReadOnlyRepositoryBuilder GetById(
    User user, Expense? expense)
{
    if (expense is not null)
    {
        _repository
            .Setup(repository =>
                repository.GetById(user, expense.Id))
            .ReturnsAsync(expense);
    }

    return this;
}
```

Quando o teste fornece uma entidade, o mock retorna essa despesa para a combinação esperada de usuário e ID.

Quando nenhuma entidade é fornecida, não há Setup para GetById. No comportamento Loose usado no curso, um mock novo dessa interface devolve uma Task cujo resultado é null.

Esse comportamento não é universal para qualquer configuração do Moq.

O mock não executa o filtro real do EF Core. Apenas simula sua resposta.

## 8. CreateUseCase

O helper centraliza a composição do objeto testado:

```csharp
private DeleteExpenseUseCase CreateUseCase(
    User user, Expense? expense = null)
{
    var writeOnlyRepository =
        ExpensesWriteOnlyRepositoryBuilder.Build();

    var readOnlyRepository =
        new ExpensesReadOnlyRepositoryBuilder()
            .GetById(user, expense)
            .Build();

    var unitOfWork = UnitOfWorkBuilder.Build();

    var loggedUser = LoggedUserBuilder.Build(user);

    return new DeleteExpenseUseCase(
        writeOnlyRepository,
        readOnlyRepository,
        unitOfWork,
        loggedUser);
}
```

A ordem dos argumentos do construtor é reconstruída e deve ser conferida na solução.

O parâmetro expense admite null e pode ser omitido. Com isso, o mesmo método prepara os cenários de sucesso e ausência.

Cada invocação cria novos mocks. Não se depende de um Setup deixado por outro teste.

## 9. Success: como testar uma operação sem DTO?

A novidade principal da primeira metade da aula é NotThrowAsync.

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var user = UserBuilder.Build();

    var expense = ExpenseBuilder.Build(user);

    var useCase = CreateUseCase(user, expense);

    // Act
    var act = async () =>
        await useCase.Execute(expense.Id);

    // Assert
    await act.Should().NotThrowAsync();
}
```

O teste espera que o método conclua sem lançar exceção.

Não há uma variável result contendo um DTO da exclusão para comparar, pois Execute retorna Task.

O professor reaproveita a estrutura dos testes de exceção, mas inverte a expectativa.

## 10. A lambda assíncrona

A expressão:

```csharp
var act = async () => await useCase.Execute(expense.Id);
```

cria uma função que, quando invocada, executa o caso de uso.

Uma versão com tipo explícito:

```csharp
Func<Task> act = async () =>
    await useCase.Execute(expense.Id);
```

A biblioteca de assertions recebe a função e controla sua execução.

A declaração não exclui a despesa imediatamente. A operação é iniciada quando a função é chamada pela assertion.

Isso permite que a biblioteca observe a conclusão da Task e capture uma eventual exceção.

## 11. NotThrowAsync e ThrowAsync

| Assertion | Comportamento esperado |
|---|---|
| NotThrowAsync() | A função assíncrona conclui sem lançar exceção |
| ThrowAsync<TException>() | A função lança exceção compatível com o tipo esperado |
| ThrowExactlyAsync<TException>() | A função lança exatamente o tipo esperado |

A terceira alternativa é um complemento de FluentAssertions, não uma alteração da aula.

Aguardar a assertion é essencial:

```csharp
await act.Should().NotThrowAsync();
```

Se o teste não aguardar a operação, poderá terminar antes de avaliar a assertion.

**Complemento:** também seria possível simplesmente aguardar Execute em um teste xUnit; uma exceção não tratada reprovaria o teste. NotThrowAsync torna essa expectativa explícita. A ausência de exceção não é a única forma de testar operações sem retorno: efeitos, estado e interações também podem ser verificados.

## 12. Error_Expense_Not_Found

O professor reaproveita a estrutura apresentada no teste de GetExpenseById.

```csharp
[Fact]
public async Task Error_Expense_Not_Found()
{
    var user = UserBuilder.Build();

    var useCase = CreateUseCase(user);

    var act = async () => await useCase.Execute(1000);

    var result = await act.Should()
        .ThrowAsync<NotFoundException>();

    result.Where(ex =>
        ex.GetErrors().Count == 1 &&
        ex.GetErrors().Contains(
            ResourceErrorMessages.ExpenseNotFound));
}
```

O ID 1000 e a cadeia de assertions são reconstruídos do padrão da aula 200. A narração atual confirma o cenário sem despesa e sua equivalência ao teste negativo anterior.

O mock de leitura não retorna uma entidade. Assim, o caso de uso deve lançar NotFoundException.

GetErrors representa o contrato da hierarquia de exceções do CashFlow.

## 13. O que os dois testes unitários verificam?

| Cenário | Retorno de GetById | Resultado esperado |
|---|---|---|
| Success | Expense | Conclusão sem exceção |
| Error_Expense_Not_Found | null | NotFoundException |

O teste de sucesso não possui assertion explícita de que Delete e Commit foram chamados.

Um caso de uso incorreto que apenas retornasse sem fazer nada poderia satisfazer NotThrowAsync.

Portanto, não se deve confundir ausência de exceção com confirmação da exclusão.

## 14. Complemento: verificar as interações de escrita

É possível fortalecer o teste de sucesso mantendo referências aos wrappers Mock<T>:

```csharp
writeRepository.Verify(
    repository => repository.Delete(expense.Id),
    Times.Once());

unitOfWork.Verify(
    work => work.Commit(),
    Times.Once());
```

Isso pressupõe que writeRepository e unitOfWork sejam objetos Mock<IExpensesWriteOnlyRepository> e Mock<IUnitOfWork>, e não apenas as interfaces retornadas por Build.

Os métodos Verify avaliam as interações registradas pelo Moq.

Para obter os wrappers, o teste pode criá-los diretamente, utilizar Mock.Get sobre objetos simulados ou adaptar os builders. Nenhuma dessas alternativas foi implementada pelo professor nesta aula.

As verificações acima comprovam chamadas, não a execução de SQL ou a persistência real.

## 15. Complemento: impedir escrita quando a despesa não existe

Depois de verificar a NotFoundException, pode-se verificar que nenhuma operação de exclusão ou confirmação foi iniciada:

```csharp
writeRepository.Verify(
    repository => repository.Delete(It.IsAny<long>()),
    Times.Never());

unitOfWork.Verify(
    work => work.Commit(),
    Times.Never());
```

Essas assertions protegem a regra segundo a qual um recurso inexistente ou inacessível não deve produzir alterações de persistência.

Não basta receber a exceção esperada se a aplicação tiver executado efeitos indesejados antes de lançá-la.

O professor não acrescenta essas verificações na gravação.

## 16. Teste de integração: novo helper DoDelete

A classe CashFlowClassFixture já possui DoPost e DoGet.

O professor duplica DoGet, altera o nome e substitui GetAsync por DeleteAsync:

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

A assinatura e os nomes seguem a convenção da aula 199.

A autenticação e a preferência de idioma continuam sendo preparadas pelos métodos privados da classe base.

O helper retorna a resposta HTTP completa para permitir assertions de sucesso e erro.

## 17. GET, POST e DELETE na classe base

| Helper | Método do HttpClient | Corpo no contrato estudado | Token |
|---|---|---|---|
| DoPost | PostAsJsonAsync | DTO serializado | Opcional |
| DoGet | GetAsync | Não enviado | Obrigatório |
| DoDelete | DeleteAsync | Não enviado | Obrigatório |

O identificador da despesa é enviado pela rota, por exemplo api/expenses/1.

**Precisão sobre HTTP:** o professor diz que GET e DELETE não podem ter body. No contrato do CashFlow e nos helpers escolhidos, de fato não é enviado conteúdo. O protocolo HTTP não impõe uma impossibilidade sintática absoluta: o RFC 9110 explica que conteúdo de requisições GET e DELETE não possui semântica genericamente definida e pode ser rejeitado. Não deve ser gerado sem acordo explícito com o servidor.

O método HttpClient.DeleteAsync não recebe um DTO de corpo nessa forma de uso.

## 18. Preparação da classe DeleteExpenseTest

A aula 201 reorganizou os dados de teste em managers.

```csharp
public class DeleteExpenseTest : CashFlowClassFixture
{
    private const string METHOD = "api/expenses";

    private readonly string _token;
    private readonly long _expenseId;

    public DeleteExpenseTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.User_Team_Member.GetToken();

        _expenseId = factory.Expense.GetId();
    }
}
```

Os nomes são reconstruídos de acordo com a aula anterior.

A classe base cria o HttpClient, inicializando o host de testes quando necessário. Em seguida, o construtor derivado recupera a credencial e o ID da despesa inserida no seeding.

Não é necessário fazer uma requisição de login nem cadastrar outra despesa como etapa obrigatória do teste apresentado.

## 19. Success: DELETE seguido de GET

A implementação mais importante do teste HTTP é verificar a resposta e, depois, consultar a mesma despesa:

```csharp
[Fact]
public async Task Success()
{
    var uri = $"{METHOD}/{_expenseId}";

    using var deleteResult = await DoDelete(
        requestUri: uri,
        token: _token);

    deleteResult.StatusCode.Should()
        .Be(HttpStatusCode.NoContent);

    using var getResult = await DoGet(
        requestUri: uri,
        token: _token);

    getResult.StatusCode.Should()
        .Be(HttpStatusCode.NotFound);
}
```

A transcrição confirma as duas operações, os dois status e o uso do mesmo identificador. A variável uri e as declarações using são escolhas de reconstrução e gerenciamento de recursos.

Ambas as requisições são aguardadas sequencialmente dentro do mesmo método de teste.

## 20. HTTP 204 No Content

No contrato de exclusão estudado, o endpoint retorna 204 quando a operação termina com sucesso e não há conteúdo adicional de resposta.

O status não exige um DTO de confirmação.

```http
DELETE /api/expenses/1
Authorization: Bearer <token>

HTTP/1.1 204 No Content
```

O bloco é ilustrativo. Não foi capturado tráfego HTTP literal.

Não tentar interpretar um JSON de resposta quando o contrato é 204 sem conteúdo.

O professor verifica o status por meio de HttpStatusCode.NoContent.

## 21. HTTP 404 Not Found após a exclusão

Depois da resposta 204, o teste realiza:

```http
GET /api/expenses/1
Authorization: Bearer <mesmo-token>

HTTP/1.1 404 Not Found
```

No contexto da aplicação, isso indica que a despesa não é mais encontrada pela consulta daquele usuário.

O teste valida uma consequência observável da exclusão, em vez de confiar somente no código de status devolvido pelo DELETE.

Essa estratégia constitui uma verificação de estado por meio da API pública.

## 22. O que 204 seguido de 404 comprova?

O professor interpreta essa sequência como confirmação de remoção no banco.

A interpretação precisa ser delimitada:

| Evidência | O que demonstra |
|---|---|
| DELETE retorna 204 | A API informa sucesso |
| GET posterior retorna 404 | O recurso não é mais recuperável por aquela consulta e identidade |
| Consulta direta sem filtros confirma ausência da linha | Evidência adicional de remoção física no armazenamento de teste |

Um 404 pode ocorrer por outros motivos, como alteração de proprietário, soft delete ou filtro global. Portanto, a sequência não comprova isoladamente a remoção física do registro em qualquer arquitetura.

No CashFlow, a implementação de Delete e o seeding conhecido dão contexto ao teste. Não foi realizada uma consulta direta ao DbContext nesta gravação.

## 23. Complemento: verificar a precondição de existência

Uma forma mais forte de verificar a transição é fazer GET antes e depois do DELETE dentro do mesmo teste:

```csharp
using var before = await DoGet(
    requestUri: uri, token: _token);

before.StatusCode.Should().Be(HttpStatusCode.OK);

using var deletion = await DoDelete(
    requestUri: uri, token: _token);

deletion.StatusCode.Should().Be(HttpStatusCode.NoContent);

using var after = await DoGet(
    requestUri: uri, token: _token);

after.StatusCode.Should().Be(HttpStatusCode.NotFound);
```

Isso explicita a precondição de que o recurso existia e era acessível antes da ação.

Não é necessário separar essas três etapas em três métodos de teste que dependam de ordem externa.

A aula utiliza somente DELETE e GET posterior. O GET inicial é um complemento.

## 24. Teste de integração de erro

O professor informa que o teste negativo é semelhante ao erro de consulta por ID, substituindo DoGet por DoDelete.

Reconstrução representativa conforme a infraestrutura de localização anterior:

```csharp
[Theory]
[ClassData(typeof(CultureInlineDataTest))]
public async Task Error_Expense_Not_Found(string culture)
{
    const long missingId = 1000;

    using var result = await DoDelete(
        requestUri: $"{METHOD}/{missingId}",
        token: _token,
        culture: culture);

    result.StatusCode.Should()
        .Be(HttpStatusCode.NotFound);

    using var body = await result.Content.ReadAsStreamAsync();

    using var response = await JsonDocument.ParseAsync(body);

    var errors = response.RootElement
        .GetProperty("errorMessages")
        .EnumerateArray();

    var expectedMessage =
        ResourceErrorMessages.ResourceManager.GetString(
            "ExpenseNotFound",
            new CultureInfo(culture));

    errors.Should().HaveCount(1)
        .And.Contain(error =>
            error.GetString() == expectedMessage);
}
```

O ID escolhido, os atributos Theory e ClassData, os métodos de leitura JSON e a grafia literal da chave de recurso não são relidos na gravação. O código reutiliza o padrão dos testes de erro anteriores e precisa ser conferido contra a implementação efetiva.

O cenário deve garantir que missingId não exista ou não seja acessível ao usuário preparado.

Não se contabilizam quatro execuções parametrizadas como resultado observado nesta aula.

## 25. Por que um teste de erro precisa de token?

O endpoint DELETE está protegido por autenticação.

Para verificar a resposta de recurso não encontrado, a requisição precisa satisfazer a precondição de identidade válida.

| Condição | Resposta esperada no fluxo estudado |
|---|---|
| Credencial ausente ou inválida | 401 |
| Identidade válida, despesa não acessível | 404 |
| Identidade válida, despesa própria removida | 204 |

A ausência de token pode impedir a execução do caso de uso, produzindo um resultado que não testa a regra de ausência de despesa.

O token e a cultura são conceitos independentes.

## 26. Complemento: DELETE é idempotente?

O RFC 9110 classifica DELETE como um método idempotente. Isso significa que repetir uma solicitação idêntica tem o mesmo efeito pretendido sobre o estado do recurso que fazê-la uma vez.

Não significa que todas as respostas precisam ter o mesmo status HTTP.

No contrato CashFlow, a primeira exclusão pode retornar 204; uma segunda tentativa para o recurso já ausente pode retornar 404. Em ambos os casos, o estado pretendido é que a despesa não esteja disponível.

A aula não executa um segundo DELETE nem implementa um teste específico de idempotência.

## 27. Segunda parte: por que o DELETE não quebra os testes de GET?

A partir de aproximadamente 09min, o professor discute um problema de compartilhamento de estado.

Se a classe de exclusão e a classe de consulta utilizassem exatamente o mesmo banco e a mesma despesa, uma exclusão poderia impedir a recuperação esperada em outro teste.

A estratégia do curso consiste em manter classes separadas e preparar uma instância de CustomWebApplicationFactory para cada classe, com seu próprio armazenamento InMemory.

Para compreender por que isso funciona, é necessário distinguir:

- Instância da classe de teste.
- Fixture compartilhada.
- Host da aplicação.
- DbContext.
- Armazenamento em memória.

Esses elementos possuem ciclos de vida diferentes.

## 28. IClassFixture<T>: finalidade real

A classe base declara:

```csharp
public class CashFlowClassFixture
    : IClassFixture<CustomWebApplicationFactory>
{
    // Infraestrutura HTTP.
}
```

E as classes de testes herdam:

```csharp
public class DeleteExpenseTest : CashFlowClassFixture
{
}
```

A relação com IClassFixture é herdada.

O xUnit utiliza essa interface como declaração de que uma fixture deve ser disponibilizada à classe de testes.

**Precisão:** IClassFixture não transforma automaticamente um teste em teste de integração. Fixtures também podem ser usadas em testes unitários. É a utilização concreta de WebApplicationFactory, HttpClient e dos componentes da aplicação que caracteriza a estratégia de integração deste projeto.

## 29. Ciclo de vida: classe de teste versus class fixture

Segundo a documentação oficial do xUnit, no modelo de class fixture usado pelo curso:

| Elemento | Escopo típico |
|---|---|
| Objeto da classe de teste | Nova instância por caso de teste |
| Construtor da classe de teste | Executado para cada caso |
| Class fixture | Uma instância compartilhada pela classe |
| Limpeza da class fixture | Depois dos testes da classe |

Exemplo:

```text
DeleteExpenseTest
    |
    +-- CustomWebApplicationFactory A
    |      +-- Host A
    |      +-- Armazenamento A
    |
    +-- Instância do teste Success
    |      +-- cliente criado por base(factory A)
    |
    +-- Instância do teste Error_Expense_Not_Found
           +-- cliente criado por base(factory A)
```

As instâncias dos testes podem ser distintas e ainda compartilhar a mesma fixture.

Criar um novo HttpClient ou um novo DbContext não significa necessariamente criar um banco vazio.

## 30. Como o isolamento do banco funciona no CashFlow?

A configuração da aula 184 é representada por:

```csharp
var provider = new ServiceCollection()
    .AddEntityFrameworkInMemoryDatabase()
    .BuildServiceProvider();

services.AddDbContext<CashFlowDbContext>(config =>
{
    config.UseInMemoryDatabase("InMemoryDBForTesting");
    config.UseInternalServiceProvider(provider);
});
```

O trecho reproduz a estratégia conhecida, sem reconstruir toda a ConfigureWebHost.

O EF Core InMemory associa o armazenamento ao nome e ao contexto de compartilhamento de seus serviços internos, salvo configurações explícitas de InMemoryDatabaseRoot.

Como a factory prepara um provedor interno próprio na configuração estudada, a intenção é que hosts distintos possuam armazenamentos distintos mesmo utilizando a mesma string de nome.

**Condição importante:** se o provedor interno ou a raiz do banco forem compartilhados de outra maneira, o isolamento pode deixar de existir.

Não é simplesmente a presença de classes de teste diferentes que garante bancos diferentes.

## 31. Exemplo do isolamento entre duas classes

Considere os dois hosts preparados separadamente:

```text
GetExpenseByIdTest
    -> Factory A
    -> Banco A
       Expense Id 1

DeleteExpenseTest
    -> Factory B
    -> Banco B
       Expense Id 1
```

A existência do mesmo ID em dois bancos distintos não representa colisão de chave entre eles.

Se DeleteExpenseTest apagar Expense 1 no banco B:

```text
Banco A: Expense 1 continua disponível
Banco B: Expense 1 deixa de estar disponível
```

A consulta realizada pelo host A não deveria ser afetada pelo host B, desde que a separação de armazenamentos esteja efetivamente configurada.

Essa é a explicação central do professor. A aula não apresenta uma inspeção direta das instâncias de armazenamento nem uma demonstração instrumentada do isolamento.

## 32. O que acontece quando dois testes compartilham o banco?

Imagine, dentro de uma única classe, dois métodos que usam o mesmo registro preparado pela fixture:

```text
Test_Get: espera que Expense 1 exista.
Test_Delete: remove Expense 1.
```

O banco inicial contém Expense 1.

| Ordem | Test_Get | Test_Delete |
|---|---|---|
| GET e depois DELETE | Pode passar | Pode passar |
| DELETE e depois GET | Falha se esperar existência | Pode passar |

O problema não exige execução simultânea.

Mesmo quando os testes são executados sequencialmente, a alteração efetuada por um permanece para o outro se a fixture não reinicializar o estado.

Essa dependência é conhecida como dependência de ordem entre testes. Pode contribuir para testes instáveis (flaky tests), sobretudo quando a ordem muda entre execuções ou ambientes.

## 33. Ordem de declaração não é ordem de execução

O professor alerta que escrever um método acima de outro no arquivo não garante que ele seja executado antes.

```csharp
[Fact]
public async Task A_GetExpense() { /* ... */ }

[Fact]
public async Task B_DeleteExpense() { /* ... */ }
```

Não confiar na posição no arquivo, no nome alfabético ou em uma ordem observada incidentalmente.

O framework e sua configuração determinam o agendamento.

**Precisão:** existem mecanismos de ordenação explícita no xUnit, dependendo da versão e configuração. Isso não altera a recomendação geral de não construir testes independentes que dependam de outros testes para estabelecer suas precondições.

Se uma sequência de operações constitui um único cenário de negócio, é razoável agrupá-la em um único método, como DELETE seguido de GET na aula.

## 34. Paralelismo: o modelo padrão de coleções

Na configuração padrão tradicional do xUnit, cada classe pertence à sua própria test collection, salvo configuração de agrupamento.

Testes de uma mesma coleção executam sequencialmente entre si. Testes de coleções diferentes podem executar em paralelo, dependendo do runner, limites de concorrência e configuração.

```text
Collection A / GetExpenseByIdTest
    [Teste A1] -> [Teste A2]

Collection B / DeleteExpenseTest
    [Teste B1] -> [Teste B2]
```

As duas linhas podem sobrepor-se no tempo.

A explicação do professor de que classes executam em paralelo e métodos internos sequencialmente corresponde ao modelo padrão utilizado no curso. Não é garantia universal de simultaneidade nem de todos os modos de execução. Versões e configurações do framework podem oferecer outros modos.

A noção mais precisa é paralelismo entre coleções no modelo tradicional, não entre classes de forma incondicional.

## 35. Execução paralela não é ordem aleatória obrigatória

Uma suíte pode apresentar uma ordem repetível em determinada versão ou configuração do runner.

Ainda assim, se essa ordem não fizer parte do contrato do teste, depender dela é um erro de desenho.

Também é necessário distinguir:

| Conceito | Significado |
|---|---|
| Ordem indefinida para o consumidor | Não se deve presumir qual caso executará primeiro |
| Execução sequencial | Um caso termina antes de outro dentro do grupo |
| Concorrência | Operações podem ter períodos de execução sobrepostos |
| Paralelismo | Operações podem executar simultaneamente |

Não se deve afirmar que o framework sorteia aleatoriamente a ordem em toda execução.

O professor descreve um risco de falhas intermitentes, não demonstra uma falha dessa natureza nesta aula.

## 36. Collection fixtures e recursos compartilhados

**Complemento:**

O xUnit também permite compartilhar uma fixture entre várias classes por meio de collection fixtures.

Isso pode ser útil para recursos caros de inicializar, como um servidor ou banco de teste.

Mas o compartilhamento amplia o escopo de estado mutável e exige cuidado com independência entre casos.

No modelo tradicional, colocar as classes na mesma coleção impede que seus testes executem em paralelo entre si. Ainda assim, uma exclusão realizada por um caso pode afetar o próximo.

Serializar a execução não equivale a restaurar o banco.

A aula não acrescenta ICollectionFixture nem modifica a configuração de paralelismo.

## 37. Estratégias de isolamento de dados

O professor recomenda separar as classes de acordo com a funcionalidade, o que é adequado à configuração apresentada.

Como princípio geral, o objetivo não é proibir métodos de consulta e exclusão na mesma classe. O objetivo é evitar interferências entre cenários.

| Estratégia complementar | Característica |
|---|---|
| Banco exclusivo por classe | Isola classes; pode compartilhar estado entre métodos |
| Banco exclusivo por teste | Maior isolamento, com custo de preparação |
| Dados exclusivos por teste | Permite compartilhar infraestrutura sem disputar registros |
| Reset explícito antes de cada caso | Restaura precondições, desde que não interfira em outros casos |
| Transação com rollback | Pode isolar operações em provedores relacionais e cenários compatíveis |

O EF Core InMemory não implementa transações relacionais como MySQL; por isso, não aplicar indiscriminadamente a estratégia de rollback a esse provedor.

Uma classe pode conter GET e DELETE sem problema se cada teste preparar seus próprios dados ou se as operações formarem um único cenário.

## 38. Complemento: identificadores explícitos para o banco

Uma alternativa à dependência implícita de provedores distintos é utilizar um nome exclusivo por instância da factory:

```csharp
private readonly string _databaseName =
    $"CashFlowTest_{Guid.NewGuid():N}";
```

E configurar o contexto:

```csharp
services.AddDbContext<CashFlowDbContext>(options =>
{
    options.UseInMemoryDatabase(_databaseName);
});
```

Esse exemplo ilustra uma estratégia de separação por nome. A configuração completa precisa manter o seeding e os contextos utilizados nas requisições conectados ao mesmo armazenamento daquela factory.

Outra alternativa é uma instância de InMemoryDatabaseRoot por escopo desejado, não estática global quando se deseja isolamento.

Não inserir esse trecho diretamente na factory sem revisar os registros e o provedor existentes. A aula mantém a configuração anterior.

## 39. InMemory é um banco de produção?

O professor usa a expressão "banco de dados real na memória" para distinguir a integração de um mock de repositório.

A distinção útil é que o teste de integração executa as operações do EF Core contra um armazenamento efetivo em memória, enquanto o teste unitário utiliza retornos configurados no Moq.

Entretanto, EF Core InMemory é um provedor de teste não relacional, e não uma instância MySQL executando em RAM.

| Propriedade | EF Core InMemory | MySQL |
|---|---|---|
| Armazenamento de entidades | Sim, em memória | Sim, conforme configuração do servidor |
| Execução de SQL MySQL | Não | Sim |
| Semântica relacional completa | Não | Sim, conforme o mecanismo |
| Comportamento idêntico em consultas e constraints | Não garantido | Comportamento do provedor de produção |

A Microsoft recomenda avaliar testes com o sistema real de banco de dados para comportamentos específicos do provedor; SQLite em memória ou mocks também possuem limitações próprias.

A aprovação de um teste InMemory não comprova compatibilidade integral com SQL, constraints ou transações do MySQL.

## 40. Relação entre isolamento e autenticação

O seeding da aula 201 prepara a identidade do membro do time, seu JWT e uma despesa associada.

Em cada host isolado, os dados precisam ser coerentes:

```text
JWT A -> identifica usuário A no banco A
JWT B -> identifica usuário B no banco B
```

O token e o identificador são recuperados dos managers da própria factory.

A separação entre hosts não substitui o filtro por proprietário. Mesmo em um banco isolado, se houver mais de uma conta, o repositório deve restringir a consulta e a exclusão à identidade adequada.

Um teste complementar com duas contas poderia verificar que um usuário não pode apagar uma despesa pertencente ao outro e que o registro continua disponível ao proprietário legítimo.

Esse teste não foi apresentado nesta aula.

## 41. Paralelismo e DbContext

**Complemento técnico:** DbContext não é thread-safe. Não utilizar uma mesma instância de contexto simultaneamente em operações paralelas.

No projeto, a configuração de DI fornece contextos conforme o escopo das requisições. O armazenamento subjacente pode permanecer compartilhado mesmo que as instâncias de contexto sejam diferentes.

O mesmo raciocínio vale para HttpClient: a classe base altera DefaultRequestHeaders. A ressalva da aula 198 sobre alterações concorrentes de headers e token residual continua pertinente se o cliente for reutilizado em chamadas simultâneas.

A sequência DELETE e GET desta aula é aguardada e não depende de concorrência dentro do método.

## 42. O que foi efetivamente apresentado?

| Método ou alteração | Escopo |
|---|---|
| DeleteExpenseUseCaseTest.Success | Ausência de exceção |
| DeleteExpenseUseCaseTest.Error_Expense_Not_Found | Exceção esperada |
| CashFlowClassFixture.DoDelete | Reutilização de infraestrutura HTTP |
| DeleteExpenseTest.Success | 204 seguido de 404 |
| DeleteExpenseTest.Error_Expense_Not_Found | Cenário negativo semelhante ao GET por ID |
| Discussão de ciclo de vida e paralelismo | Explicação conceitual |

A aula apresenta os códigos e o comportamento esperado. Não relata nova execução do Test Explorer nem contagem global de testes aprovados.

A referência de 64 testes aprovados pertence à aula 201. Não somar automaticamente os métodos atuais ou eventuais dados de Theory para declarar uma nova contagem observada.

## 43. Exercícios de revisão

1. Quais são os dois objetivos da aula?
2. Por que DeleteExpenseUseCase utiliza quatro dependências, mas não IMapper?
3. Qual a diferença entre Task e Task<T>?
4. Por que NotThrowAsync é utilizado?
5. A ausência de exceção comprova que Delete foi chamado?
6. Como Verify e Times.Once poderiam fortalecer o teste?
7. Como o mock representa uma despesa inexistente?
8. Qual exceção o caso de uso lança?
9. O que muda entre DoGet e DoDelete?
10. Qual o status esperado para a exclusão bem-sucedida?
11. Por que realizar GET depois de DELETE?
12. O que um 404 posterior comprova e o que ele não comprova?
13. Qual seria a vantagem de um GET anterior à exclusão?
14. Por que o cenário negativo precisa de token válido?
15. DELETE idempotente precisa retornar sempre o mesmo status?
16. Qual a função de IClassFixture?
17. O objeto da classe de teste é o mesmo em todos os métodos?
18. Qual recurso é compartilhado dentro de uma class fixture?
19. Por que dois DbContexts diferentes podem acessar os mesmos dados?
20. Em que condições dois hosts InMemory possuem armazenamentos separados?
21. Por que um teste de exclusão pode interferir em outro teste de consulta?
22. A posição de um método no arquivo determina sua ordem de execução?
23. Qual a unidade de paralelismo padrão tradicional do xUnit?
24. Desabilitar paralelismo garante isolamento de estado?
25. É proibido colocar GET e DELETE na mesma classe?
26. Qual a diferença entre EF Core InMemory e MySQL?
27. O que a aula efetivamente comprova sobre a quantidade de testes aprovados?

## 44. Mapa mental e conclusão

```text
Exclusão de despesas
  |
  +-- Unitário
  |     +-- quatro builders reutilizados
  |     +-- CreateUseCase(user, expense?)
  |     +-- Success: NotThrowAsync()
  |     +-- Erro: ThrowAsync<NotFoundException>()
  |
  +-- Integração
  |     +-- CashFlowClassFixture.DoDelete()
  |     +-- token e ID dos managers
  |     +-- DELETE -> 204
  |     +-- GET posterior -> 404
  |     +-- erro: despesa não encontrada
  |
  +-- Ciclo de vida
  |     +-- objeto de teste por caso
  |     +-- class fixture compartilhada na classe
  |     +-- host e armazenamento conforme configuração
  |
  +-- Isolamento
  |     +-- bancos distintos no desenho do curso
  |     +-- estado compartilhado pode gerar dependência de ordem
  |     +-- mesma coleção: sequência no modelo tradicional
  |     +-- coleções distintas: paralelismo possível
  |
  +-- Complementos
        +-- Verify das operações
        +-- GET anterior e verificação de estado
        +-- dados exclusivos / reset / banco por teste
```

A principal novidade de FluentAssertions é verificar a conclusão sem exceção de uma operação assíncrona que não retorna um DTO.

A principal novidade dos testes HTTP é verificar o efeito da exclusão mediante uma consulta posterior.

O conceito mais relevante da segunda parte é independência entre testes: cada cenário deve controlar suas precondições e não depender da ordem em que outros métodos são executados. Separar classes ajuda no desenho do CashFlow porque suas factories configuram armazenamentos isolados; não é uma garantia universal conferida pelo nome da classe ou pela interface IClassFixture.

## Referências

- [Aula 115 — Endpoint DELETE](115_Endpoint_DELETE_Despesa_Repository_Remove_UnitOfWork_Documentacao_XML_HTTP_204_404.md)
- [Aula 181 — IClassFixture](181_Testes_de_Integracao_WebAPI_xUnit_IClassFixture_WebApplicationFactory_Program_Partial.md)
- [Aula 184 — InMemory e provedor interno](184_Testes_de_Integracao_EFCore_InMemory_ConfigureServices_AddDbContext_ServiceProvider_Isolamento.md)
- [Aula 194 — Exclusão por proprietário](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md)
- [Aula 198 — Classe base HTTP](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md)
- [Aula 200 — Consulta individual](200_Testes_GetExpenseById_Nullable_Moq_NotFoundException_Cast_Enums_GetExpenseId_DateTime_Enum_IsDefined.md)
- [Aula 201 — Identity Managers](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md)
- [xUnit — Sharing Context between Tests](https://xunit.net/docs/shared-context)
- [xUnit — Running Tests in Parallel](https://xunit.net/docs/running-tests-in-parallel)
- [Microsoft Learn — Testing without your Production Database System](https://learn.microsoft.com/ef/core/testing/testing-without-the-database)
- [Microsoft Learn — Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
- [Microsoft Learn — DbContext lifetime and configuration](https://learn.microsoft.com/ef/core/dbcontext-configuration/)
- [FluentAssertions — Exceptions](https://fluentassertions.com/exceptions/)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart)
- [RFC 9110 — DELETE, idempotência e status HTTP](https://www.rfc-editor.org/rfc/rfc9110.html)

As referências fundamentam os aprofundamentos técnicos. As implementações atribuídas ao professor são reconstruções da transcrição e não foram compiladas independentemente.
