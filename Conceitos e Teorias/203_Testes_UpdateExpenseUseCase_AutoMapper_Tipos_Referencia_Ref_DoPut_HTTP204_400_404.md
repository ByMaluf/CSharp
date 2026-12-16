# Aula 203 — Testes de atualização de despesas: UpdateExpenseUseCase, AutoMapper, tipos por referência, mutabilidade, DoPut e HTTP 204/400/404

> **Objetivo:** testar a atualização de despesas nos níveis unitário e de integração, reutilizar os builders existentes, configurar o repositório de atualização com Moq, verificar o mapeamento de uma entidade existente e compreender a diferença entre tipos por referência e passagem de argumentos por referência em C#.
>
> **Pré-requisitos:** [Aula 193 — Atualização por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md), [Aula 196 — Testes de cadastro](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md), [Aula 197 — Testes HTTP autenticados](197_Testes_de_Integracao_RegisterExpenseTest_JWT_IAccessTokenGenerator_GetToken_AuthenticationHeaderValue_Bearer_HTTP401_201_400.md), [Aula 198 — CashFlowClassFixture](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md), [Aula 200 — GetById, mocks e enums](200_Testes_GetExpenseById_Nullable_Moq_NotFoundException_Cast_Enums_GetExpenseId_DateTime_Enum_IsDefined.md), [Aula 201 — Identity Managers](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md) e [Aula 202 — NotThrowAsync e isolamento](202_Testes_DeleteExpense_NotThrowAsync_DoDelete_HTTP204_404_xUnit_Fixtures_Paralelismo_Isolamento.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida integralmente (418 linhas contabilizadas por wc, última fala iniciada em 12min53s). São apresentados três métodos de teste unitário, três métodos de integração, renomeação do builder de requests, um novo builder de repositório, DoPut, um debug do mapeamento e execução final de 83 testes aprovados.
>
> **Fidelidade:** os fragmentos são reconstruídos a partir da narração e da implementação documentada nas aulas anteriores; os modificadores, imports, nomes internos, ordem dos argumentos do construtor e detalhes das assertions HTTP são representativos. A narração confirma o ID 1000, os cinco campos mapeados e o título obrigatório. A parametrização por culturas e o formato de erros seguem o padrão das aulas 197 e 202. Os complementos não foram implementados pelo professor nesta aula. Nenhum código foi compilado independentemente; os 83 testes aprovados são o resultado relatado na gravação.

## 1. Relação com as aulas anteriores

Atualizar uma despesa combina dois fluxos já estudados:

| Fluxo anterior | O que reaproveitamos |
|---|---|
| Cadastro de despesas | Request, ExpenseValidator, erro de validação e AutoMapper |
| Consulta por ID | Usuário logado, GetById, entidade nullable e NotFoundException |
| Exclusão de despesas | Task sem resultado de negócio, NotThrowAsync, HTTP 204 e 404 |

A atualização consulta uma entidade existente e modifica seus valores. Diferentemente do cadastro, não deve criar uma nova despesa para substituir a identidade da anterior.

## 2. Relembrando UpdateExpenseUseCase

A implementação apresentada anteriormente na aula 193 é, em essência:

```csharp
public async Task Execute(
    long id,
    RequestExpenseJson request)
{
    Validate(request);

    var loggedUser = await _loggedUser.Get();

    var expense = await _repository.GetById(loggedUser, id);

    if (expense is null)
    {
        throw new NotFoundException(
            ResourceErrorMessages.ExpenseNotFound);
    }

    _mapper.Map(request, expense);

    _repository.Update(expense);

    await _unitOfWork.Commit();
}
```

O repositório é do tipo IExpensesUpdateOnlyRepository. A consulta recebe o usuário autenticado e o ID, impedindo que uma despesa de outro usuário seja atualizada pela simples troca do identificador.

Update tem retorno void no contrato estudado; Commit é aguardado. Execute retorna Task, de modo que o chamador aguarda a conclusão sem receber um DTO.

## 3. Fluxo e caminhos de saída

```text
Execute(id, request)
    |
    +-- Validate(request)
    |       +-- inválida -> ErrorOnValidationException
    |
    +-- ILoggedUser.Get()
    +-- GetById(user, id)
    |       +-- null -> NotFoundException
    |
    +-- Map(request, expense)
    +-- Update(expense)
    +-- Commit()
    +-- conclusão da Task
```

A ordem não é acidental. A validação evita realizar consultas e alterações de persistência para uma requisição inválida.

No contrato implementado, se a requisição for inválida e o ID não existir, a validação interrompe o fluxo antes da consulta. Não se deve generalizar essa prioridade para toda API: ela decorre da implementação do caso de uso.

## 4. Contrato do repositório de atualização

```csharp
public interface IExpensesUpdateOnlyRepository
{
    Task<Expense?> GetById(User user, long id);

    void Update(Expense expense);
}
```

Essa interface é distinta da interface de leitura. O GetById para atualização fornece a entidade que será modificada e, na implementação EF Core estudada, permite que o contexto acompanhe as alterações.

O repositório somente leitura apresentado na aula 194 pode usar AsNoTracking. Para atualizar uma entidade, é preciso considerar o tracking ou uma estratégia explícita de anexação/atualização.

O mock não reproduz tracking, SQL, transações nem regras do provedor EF Core.

## 5. Organização das classes de teste

```text
UseCases.Test/
    Expenses/
        Update/
            UpdateExpenseUseCaseTest.cs

WebAPI.Test/
    Expenses/
        Update/
            UpdateExpenseTest.cs

CommonTestUtilities/
    Repositories/
        ExpensesUpdateOnlyRepositoryBuilder.cs
    Requests/
        RequestExpenseJsonBuilder.cs
```

A estrutura é lógica, não uma reprodução certificada dos caminhos físicos da solução.

Os nomes dos testes acompanham o nome do caso de uso ou do endpoint que representam.

## 6. Cenários escolhidos

| Cenário | Request | Despesa | Expectativa unitária | Expectativa HTTP |
|---|---|---|---|---|
| Success | Válida | Existe e é acessível | Sem exceção; valores mapeados | 204 |
| Error_Title_Empty | Título vazio | ID válido | ErrorOnValidationException | 400 |
| Error_Expense_Not_Found | Válida | Não encontrada | NotFoundException | 404 |

Cada linha representa um comportamento independente. Testar um erro com apenas uma condição inválida ajuda a compreender por que o teste passou ou falhou.

## 7. Renomeação do builder de requests

A classe antes chamada RequestRegisterExpenseJsonBuilder é renomeada para RequestExpenseJsonBuilder.

```csharp
// Antes:
var request = RequestRegisterExpenseJsonBuilder.Build();

// Depois:
var request = RequestExpenseJsonBuilder.Build();
```

O DTO RequestExpenseJson já é compartilhado entre cadastro e atualização. O nome antigo restringia artificialmente a finalidade de um artefato reutilizável.

A alteração é nominal: não exige duplicar a geração de dados. É necessário atualizar todas as referências anteriores, incluindo testes de validação, cadastro e integração que utilizem o builder.

No Visual Studio, a refatoração Rename permite alterar o símbolo e suas referências. Renomear somente o arquivo não é suficiente para mudar o nome da classe.

## 8. O que o builder de request deve produzir?

O builder deve produzir uma request válida por padrão, com os campos preenchidos conforme as regras do ExpenseValidator:

- Title;
- Description;
- Date;
- Amount;
- PaymentType.

Os cenários negativos constroem uma request válida e alteram somente o campo em teste.

```csharp
var request = RequestExpenseJsonBuilder.Build();

request.Title = string.Empty;
```

Isso reduz a chance de lançar uma exceção por uma condição diferente daquela que se quer validar.

## 9. Dependências do novo teste unitário

| Dependência | Construção no teste |
|---|---|
| IExpensesUpdateOnlyRepository | Novo ExpensesUpdateOnlyRepositoryBuilder |
| IUnitOfWork | UnitOfWorkBuilder |
| IMapper | MapperBuilder (AutoMapper real) |
| ILoggedUser | LoggedUserBuilder |

A única novidade de infraestrutura unitária é o builder do repositório de atualização. Os demais já existiam.

Embora a narração use a palavra mock genericamente, o IMapper do cenário não é um mock: o MapperBuilder cria a configuração real de mapeamento utilizada nos testes.

## 10. ExpensesUpdateOnlyRepositoryBuilder

O professor reaproveita a lógica do builder de leitura da aula 200.

```csharp
public class ExpensesUpdateOnlyRepositoryBuilder
{
    private readonly Mock<IExpensesUpdateOnlyRepository> _repository;

    public ExpensesUpdateOnlyRepositoryBuilder()
    {
        _repository = new Mock<IExpensesUpdateOnlyRepository>();
    }

    public ExpensesUpdateOnlyRepositoryBuilder GetById(
        User user,
        Expense? expense)
    {
        if (expense is not null)
        {
            _repository
                .Setup(repo => repo.GetById(user, expense.Id))
                .ReturnsAsync(expense);
        }

        return this;
    }

    public IExpensesUpdateOnlyRepository Build()
    {
        return _repository.Object;
    }
}
```

Setup estabelece o comportamento esperado para a consulta. Build entrega o objeto que implementa a interface simulada.

Return this permite o encadeamento (fluent interface), já utilizado em outros builders do curso.

## 11. Expense nullable e comportamento do mock

Quando expense é uma entidade, o Setup configura o retorno desse objeto para a combinação prevista de usuário e ID.

Quando expense é null, o método não configura GetById. No mock Loose padrão utilizado na aula, com as configurações presumidas do Moq, uma consulta assíncrona sem Setup pode retornar uma Task concluída cujo resultado é null.

```csharp
var repository =
    new ExpensesUpdateOnlyRepositoryBuilder()
        .GetById(user, null)
        .Build();
```

Esse comportamento não é uma regra geral de todo mock. Um mock Strict, DefaultValueProvider customizado ou outras configurações podem produzir comportamento diferente.

**Complemento:** quando o objetivo é tornar o cenário explicitamente documentado, pode-se configurar a ausência:

```csharp
var repository = new Mock<IExpensesUpdateOnlyRepository>();

repository
    .Setup(repo => repo.GetById(user, 1000))
    .ReturnsAsync((Expense?)null);
```

O mock simula a resposta esperada; não verifica de fato se a despesa existe no banco.

## 12. CreateUseCase

```csharp
private UpdateExpenseUseCase CreateUseCase(
    User user,
    Expense? expense = null)
{
    var repository =
        new ExpensesUpdateOnlyRepositoryBuilder()
            .GetById(user, expense)
            .Build();

    var unitOfWork = UnitOfWorkBuilder.Build();

    var mapper = MapperBuilder.Build();

    var loggedUser = LoggedUserBuilder.Build(user);

    return new UpdateExpenseUseCase(
        repository,
        unitOfWork,
        mapper,
        loggedUser);
}
```

O construtor segue a ordem documentada na aula 193. O parâmetro opcional permite reutilizar a composição nos três cenários.

Cada chamada prepara novas instâncias dos mocks. A configuração do cenário não depende de outro teste.

## 13. Error_Expense_Not_Found

O primeiro cenário de erro utiliza uma request válida, um usuário e nenhum retorno de despesa.

```csharp
[Fact]
public async Task Error_Expense_Not_Found()
{
    // Arrange
    var user = UserBuilder.Build();
    var request = RequestExpenseJsonBuilder.Build();

    var useCase = CreateUseCase(user);

    // Act
    Func<Task> act = () =>
        useCase.Execute(1000, request);

    // Assert
    var result = await act.Should()
        .ThrowAsync<NotFoundException>();

    result.Where(ex =>
        ex.GetErrors().Count == 1 &&
        ex.GetErrors().Contains(
            ResourceErrorMessages.ExpenseNotFound));
}
```

O ID 1000 foi utilizado pelo professor. No cenário unitário, a ausência decorre do mock; o valor não é especial por si só.

O teste verifica tanto o tipo de exceção quanto a mensagem definida no contrato do CashFlow.

## 14. Error_Title_Empty

```csharp
[Fact]
public async Task Error_Title_Empty()
{
    // Arrange
    var user = UserBuilder.Build();
    var expense = ExpenseBuilder.Build(user);

    var request = RequestExpenseJsonBuilder.Build();
    request.Title = string.Empty;

    var useCase = CreateUseCase(user, expense);

    // Act
    Func<Task> act = () =>
        useCase.Execute(expense.Id, request);

    // Assert
    var result = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    result.Where(ex =>
        ex.GetErrors().Count == 1 &&
        ex.GetErrors().Contains(
            ResourceErrorMessages.TITLE_REQUIRED));
}
```

A request está inválida exclusivamente pelo título. A despesa existe para que o cenário permaneça coerente com o fluxo de atualização.

O professor inicialmente percebe que faltava passar expense ao CreateUseCase e acrescenta esse argumento.

## 15. Por que configurar uma despesa para um teste que nem chega ao repositório?

Existe uma diferença entre necessidade operacional e clareza do cenário.

Operacionalmente, Validate é a primeira instrução. Como a request é inválida, o caso de uso lança a exceção antes de ILoggedUser.Get e GetById. Portanto, passar ou não a entidade não altera o resultado esperado nessa implementação.

Didaticamente, configurar uma despesa existente explicita que a única condição inválida é o título. Se a ordem de validação mudar no futuro, o teste continuará testando um cenário coerente.

**Complemento:** pode-se usar mocks Strict ou Verify com Times.Never para detectar uma consulta indevida antes da validação, conforme a necessidade do contrato.

## 16. Success: ausência de exceção e alteração do objeto

```csharp
using CommunicationPaymentType =
    CashFlow.Communication.Enums.PaymentType;

[Fact]
public async Task Success()
{
    // Arrange
    var user = UserBuilder.Build();
    var request = RequestExpenseJsonBuilder.Build();
    var expense = ExpenseBuilder.Build(user);

    var useCase = CreateUseCase(user, expense);

    // Act
    Func<Task> act = () =>
        useCase.Execute(expense.Id, request);

    // Assert
    await act.Should().NotThrowAsync();

    expense.Title.Should().Be(request.Title);
    expense.Description.Should().Be(request.Description);
    expense.Date.Should().Be(request.Date);
    expense.Amount.Should().Be(request.Amount);
    ((CommunicationPaymentType)expense.PaymentType)
        .Should().Be(request.PaymentType);
}
```

A narração confirma as cinco propriedades. O cast é reconstruído conforme os enums distintos já estudados na aula 200.

O teste não recebe um DTO de resposta. Ele observa a entidade que foi entregue ao caso de uso pelo mock.

As assertions são mais fortes que simplesmente afirmar que Execute não lançou exceções.

## 17. Task não significa ausência de comportamento observável

A assinatura é:

```csharp
Task Execute(long id, RequestExpenseJson request);
```

Task representa a conclusão da operação assíncrona. Ela não contém um resultado tipado, mas a operação possui efeitos:

- alteração de uma entidade;
- chamada ao repositório de atualização;
- confirmação das mudanças pela unidade de trabalho.

Uma operação sem retorno de negócio pode ser testada por seu estado final, suas interações e suas exceções.

NotThrowAsync não prova que os dados foram alterados. Por isso, nesta aula são acrescentadas assertions sobre as propriedades.

## 18. Por que as assertions conseguem observar a entidade interna?

A entidade expense é uma instância de uma classe. O método CreateUseCase recebe uma referência para esse objeto, repassa a referência para o builder e o mock configura GetById com ReturnsAsync(expense).

Ao executar o caso de uso, GetById retorna a mesma instância configurada pelo teste. O AutoMapper real modifica essa instância.

Não há criação de uma cópia independente da entidade no Setup descrito.

```text
Success()
    expense ─────────────────────────┐
                                      |
CreateUseCase(user, expense)          |
    ExpensesUpdateOnlyRepository...  |
        ReturnsAsync(expense) ────────┤
                                      v
                               [Objeto Expense]
                                      ^
Execute(id, request)                  |
    expense = GetById(user, id) ──────┘
    _mapper.Map(request, expense)
```

As variáveis são distintas, mas suas referências apontam para o mesmo objeto.

## 19. Precisão fundamental: tipo por referência não é passagem por referência

O professor explica informalmente que objetos de classes são passados por referência.

A ideia prática sobre a mutabilidade está correta, porém a terminologia precisa em C# é diferente:

**Por padrão, os argumentos são passados por valor, inclusive quando seu tipo é por referência. Nesse caso, o valor copiado é a própria referência ao objeto.**

Logo, receber Expense expense sem ref não copia a entidade inteira, nem dá ao método acesso direto à variável do chamador. O parâmetro recebe uma cópia da referência.

| Conceito | Significado |
|---|---|
| Tipo por valor | A variável contém o valor (ex.: int, decimal, struct) |
| Tipo por referência | A variável contém uma referência a um objeto (ex.: class) |
| Passagem por valor | O argumento fornece uma cópia do seu valor |
| Passagem por referência | O parâmetro referencia a variável original, por exemplo com ref |

Essas duas classificações são independentes.

## 20. Exemplo: modificar uma propriedade de uma classe

```csharp
static void ChangeAmount(ExpenseExample expense)
{
    expense.Amount = 587.40m;
}

var original = new ExpenseExample { Amount = 978m };

ChangeAmount(original);

Console.WriteLine(original.Amount); // 587,40 (formato depende da cultura)

class ExpenseExample
{
    public decimal Amount { get; set; }
}
```

O parâmetro expense e a variável original contêm referências para a mesma instância. A alteração é visível fora do método porque a propriedade pertence ao objeto compartilhado.

O modificador ref não é necessário.

## 21. Exemplo: reatribuir o parâmetro não reatribui a variável original

```csharp
static void ReplaceExpense(ExpenseExample expense)
{
    expense = new ExpenseExample { Amount = 587.40m };
}

var original = new ExpenseExample { Amount = 978m };

ReplaceExpense(original);

Console.WriteLine(original.Amount); // 978
```

Aqui, o método altera apenas a cópia local da referência. A variável original continua apontando para o objeto anterior.

Esse exemplo evidencia a diferença entre alterar a instância e alterar a referência armazenada no parâmetro.

## 22. Exemplo: o que ref realmente modifica?

```csharp
static void ReplaceExpense(ref ExpenseExample expense)
{
    expense = new ExpenseExample { Amount = 587.40m };
}

var original = new ExpenseExample { Amount = 978m };

ReplaceExpense(ref original);

Console.WriteLine(original.Amount); // 587,40 (depende da cultura)
```

Agora o parâmetro referencia a variável original. Reatribuir o parâmetro modifica a referência armazenada nessa variável.

O caso de uso do CashFlow não utiliza ref: ele modifica a instância existente, não precisa substituir a variável do chamador.

Além disso, métodos async não podem declarar parâmetros ref, in ou out. Isso não impede que um método async receba e modifique objetos mutáveis por meio de parâmetros comuns.

## 23. E se Expense fosse uma struct?

```csharp
static void ChangeAmount(ExpenseValue expense)
{
    expense.Amount = 587.40m;
}

var original = new ExpenseValue { Amount = 978m };

ChangeAmount(original);

Console.WriteLine(original.Amount); // 978

struct ExpenseValue
{
    public decimal Amount { get; set; }
}
```

A struct é um tipo por valor. O parâmetro recebe uma cópia do valor, de modo que alterar diretamente a propriedade dessa cópia não altera a propriedade da variável original.

Uma struct que contém referências pode ainda compartilhar objetos referenciados por seus campos. A cópia de uma struct não implica cópia profunda do grafo de objetos.

Não se deve reduzir essa distinção a uma afirmação universal de que structs sempre vivem na stack e classes sempre vivem na heap. O ponto relevante aqui é a semântica de valor e identidade.

## 24. Tabela: os quatro casos

| Tipo do argumento | Forma de passagem | Modificar dado | Reatribuir parâmetro |
|---|---|---|---|
| Tipo por valor | Sem ref | Modifica a cópia (ressalva para campos que referenciam objetos) | Não altera variável original |
| Tipo por referência | Sem ref | Pode modificar o objeto compartilhado, se mutável | Não altera variável original |
| Tipo por valor | Com ref | Pode modificar a variável original | Altera variável original |
| Tipo por referência | Com ref | Pode modificar o objeto compartilhado | Altera a referência na variável original |

A situação da aula está na segunda linha.

## 25. AutoMapper: criação de destino versus atualização de destino

No cadastro:

```csharp
var expense = _mapper.Map<Expense>(request);
```

O AutoMapper produz o destino de acordo com a configuração do mapeamento.

Na atualização:

```csharp
_mapper.Map(request, expense);
```

O destino já existe. Os campos configurados são mapeados para essa entidade.

| Cadastro | Atualização |
|---|---|
| Cria entidade a partir da request | Mapeia para entidade existente |
| Associação ao proprietário deve ser definida | Identidade e proprietário existentes devem ser preservados |
| Add | Update |
| Pode retornar DTO de cadastro | Task sem DTO no CashFlow |

A identidade de referência é mantida no cenário normal apresentado. Configurações de AutoMapper customizadas podem alterar o comportamento do mapeamento; não se deve presumir que todo mapeamento equivale a uma cópia rasa de todas as propriedades.

## 26. O exemplo demonstrado no debug

O professor constrói duas instâncias com valores diferentes:

| Momento | Request | Entidade |
|---|---|---|
| Antes do mapeamento | Amount aproximadamente 587,40; título relacionado a Hats | Amount aproximadamente 978; título relacionado a Fish |
| Depois de Map | Continua com os valores da request | Passa a conter os valores mapeados da request |

Os dados são gerados por builders e não constituem valores fixos da regra de negócio. A descrição dos títulos e do segundo valor é aproximada, pois a transcrição não verbaliza todas as casas decimais.

O breakpoint mostra o fluxo: request e despesa têm valores distintos; GetById recupera a instância mockada; Map copia os novos dados para ela; a entidade vista no teste passa a refletir a mudança.

## 27. Identidade, igualdade e ReferenceEquals

**Complemento:** é possível demonstrar a identidade da instância com o método Object.ReferenceEquals.

```csharp
var expense = ExpenseBuilder.Build(user);

var repository =
    new ExpensesUpdateOnlyRepositoryBuilder()
        .GetById(user, expense)
        .Build();

var returned = await repository.GetById(user, expense.Id);

object.ReferenceEquals(expense, returned)
    .Should().BeTrue();
```

ReferenceEquals testa se duas referências apontam para o mesmo objeto, e não apenas se os valores de duas entidades coincidem.

Em FluentAssertions, BeSameAs é uma alternativa para verificar identidade de referência.

Essas assertions são ilustrativas. O professor demonstra o comportamento no debug, sem acrescentar um teste isolado de identidade.

## 28. Enums e a verificação de PaymentType

No CashFlow, o DTO de comunicação e a entidade do domínio podem utilizar tipos enum distintos.

```csharp
using CommunicationPaymentType =
    CashFlow.Communication.Enums.PaymentType;

// ...
((CommunicationPaymentType)expense.PaymentType)
    .Should().Be(request.PaymentType);
```

Dois enums com membros de nomes iguais continuam sendo tipos diferentes. A conversão explícita compara o valor subjacente conforme a correspondência numérica esperada pelo projeto.

Se os valores de domínio e comunicação divergirem, um cast poderá produzir significado incorreto. Nesse caso, o mapeamento deve ser explícito e testado semanticamente.

Rever a aula 200 para enum, cast e Enum.IsDefined.

## 29. Complemento: valores iniciais discriminantes

Um teste de mapeamento é mais confiável se os valores de origem e destino forem comprovadamente diferentes antes da execução.

```csharp
var request = RequestExpenseJsonBuilder.Build();
request.Amount = 587.40m;
request.Title = "Nova despesa";

var expense = ExpenseBuilder.Build(user);
expense.Amount = 978m;
expense.Title = "Despesa anterior";

expense.Amount.Should().NotBe(request.Amount);
expense.Title.Should().NotBe(request.Title);

await CreateUseCase(user, expense)
    .Execute(expense.Id, request);

expense.Amount.Should().Be(587.40m);
expense.Title.Should().Be("Nova despesa");
```

Se os valores coincidirem por acaso, um mapeamento que não alterasse essas propriedades poderia passar no teste.

Bogus é útil para gerar dados consistentes, mas valores determinísticos e distintos tornam assertions específicas mais discriminantes.

## 30. Complemento: preservar Id e UserId

Além de verificar os campos editáveis, é importante preservar a identidade da despesa e a associação com o proprietário autenticado.

```csharp
var originalId = expense.Id;
var originalUserId = expense.UserId;

await useCase.Execute(expense.Id, request);

expense.Id.Should().Be(originalId);
expense.UserId.Should().Be(originalUserId);
```

Convém que o cenário tenha IDs não padrão, para que um mapeamento que zerasse esses valores seja detectado.

O DTO de entrada deve representar somente os campos permitidos para edição, e o perfil de AutoMapper deve preservar propriedades controladas pelo domínio. A autenticação e o filtro por usuário continuam necessários: o mapeamento, isoladamente, não fornece autorização.

## 31. Complemento: verificar Update e Commit

O teste do curso verifica as propriedades da entidade, mas não comprova explicitamente que Update e Commit foram chamados.

É possível adicionar verificações de interação com Moq:

```csharp
var repository = new Mock<IExpensesUpdateOnlyRepository>();

repository
    .Setup(repo => repo.GetById(user, expense.Id))
    .ReturnsAsync(expense);

var unitOfWork = new Mock<IUnitOfWork>();

var useCase = new UpdateExpenseUseCase(
    repository.Object,
    unitOfWork.Object,
    MapperBuilder.Build(),
    LoggedUserBuilder.Build(user));

await useCase.Execute(expense.Id, request);

repository.Verify(
    repo => repo.Update(expense),
    Times.Once());

unitOfWork.Verify(
    work => work.Commit(),
    Times.Once());
```

A forma de obter os mocks pode ser adaptada aos builders existentes (por exemplo, Mock.Get sobre um objeto simulado).

Para verificar identidade de argumento de maneira explícita, use It.Is<Expense>(e => ReferenceEquals(e, expense)).

Isso comprova as chamadas no caso de uso, não a persistência real. Verificar a ordem estrita com MockSequence só faz sentido quando a ordem é parte relevante do contrato.

## 32. Complemento: caminhos de erro sem escrita

Nas duas condições inválidas, não se espera Update nem Commit:

```csharp
repository.Verify(
    repo => repo.Update(It.IsAny<Expense>()),
    Times.Never());

unitOfWork.Verify(
    work => work.Commit(),
    Times.Never());
```

Somente no erro de validação também se espera, pela ordem atual do código, que a consulta nem seja realizada:

```csharp
repository.Verify(
    repo => repo.GetById(It.IsAny<User>(), It.IsAny<long>()),
    Times.Never());
```

Esses complementos detectam efeitos colaterais inesperados mesmo quando a aplicação lança o tipo correto de exceção.

## 33. Teste de integração: novo helper DoPut

A classe CashFlowClassFixture já contém DoPost, DoGet e DoDelete.

O professor duplica DoPost e troca a chamada de PostAsJsonAsync por PutAsJsonAsync. Também remove o valor padrão vazio do token.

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
        requestUri,
        request);
}
```

Import necessário quando não estiver disponível implicitamente:

```csharp
using System.Net.Http.Json;
```

PutAsJsonAsync é um método de extensão do HttpClient que envia uma requisição HTTP PUT com o objeto serializado em JSON.

O helper retorna HttpResponseMessage para que a classe derivada examine status, conteúdo e cabeçalhos.

## 34. Comparando os helpers HTTP

| Helper | Método do HttpClient | Request no contrato do CashFlow | Token no helper |
|---|---|---|---|
| DoPost | PostAsJsonAsync | JSON | Opcional, porque há endpoints públicos |
| DoGet | GetAsync | Sem corpo | Obrigatório |
| DoDelete | DeleteAsync | Sem corpo | Obrigatório |
| DoPut | PutAsJsonAsync | JSON | Obrigatório |

O parâmetro obrigatório exige que o chamador forneça um argumento, mas não garante que o token seja válido ou sequer não vazio. A API continua responsável por validar autenticação e autorização.

O fato de PUT poder exigir autenticação decorre do contrato do endpoint, não do verbo HTTP em si.

## 35. PUT e o identificador na rota

O endpoint representa a atualização de uma despesa específica:

```http
PUT /api/expenses/1
Authorization: Bearer <token>
Content-Type: application/json

{
  "title": "Mercado",
  "description": "Compra atualizada",
  "date": "2023-09-06T00:00:00",
  "amount": 587.40,
  "paymentType": 0
}
```

Exemplo ilustrativo, não uma captura do tráfego da aula.

O ID identifica o recurso de destino; a request contém os novos valores.

PUT tem semântica de criação/substituição da representação do recurso no HTTP e é definido como idempotente quanto ao efeito pretendido. No CashFlow, o contrato exige a existência da despesa e devolve 404 quando ela não é encontrada: não se trata de upsert.

PATCH é normalmente usado para alterações parciais, com contrato próprio. Não é substituível automaticamente por PUT apenas por ambos serem métodos de alteração.

## 36. Preparação de UpdateExpenseTest

```csharp
public class UpdateExpenseTest : CashFlowClassFixture
{
    private const string METHOD = "api/expenses";

    private readonly string _token;
    private readonly long _expenseId;

    public UpdateExpenseTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.User_Team_Member.GetToken();

        _expenseId = factory.Expense.GetId();
    }

    // Métodos de teste.
}
```

Os nomes de managers seguem a reconstrução das aulas 201 e 202.

A fixture fornece um token e o identificador de uma despesa existente no seeding. Assim, não é necessário fazer login e cadastrar uma despesa a cada teste desse exemplo.

O ID e o token precisam corresponder à mesma propriedade de recurso para que a atualização seja autorizada.

## 37. Success (integração)

```csharp
[Fact]
public async Task Success()
{
    var request = RequestExpenseJsonBuilder.Build();

    using var result = await DoPut(
        requestUri: $"{METHOD}/{_expenseId}",
        request: request,
        token: _token);

    result.StatusCode.Should()
        .Be(HttpStatusCode.NoContent);
}
```

A requisição inclui o ID correto e dados válidos. O teste espera HTTP 204 No Content.

Ao contrário do teste de exclusão da aula 202, o professor não realiza um GET posterior neste cenário de atualização. Ele verifica somente o status HTTP.

Portanto, não atribuir à gravação uma verificação de persistência que não foi demonstrada.

## 38. Error_Title_Empty (integração)

```csharp
[Theory]
[ClassData(typeof(CultureInlineDataTest))]
public async Task Error_Title_Empty(string culture)
{
    var request = RequestExpenseJsonBuilder.Build();
    request.Title = string.Empty;

    using var result = await DoPut(
        requestUri: $"{METHOD}/{_expenseId}",
        request: request,
        token: _token,
        culture: culture);

    result.StatusCode.Should()
        .Be(HttpStatusCode.BadRequest);

    using var body = await result.Content.ReadAsStreamAsync();
    using var response = await JsonDocument.ParseAsync(body);

    var errors = response.RootElement
        .GetProperty("errorMessages")
        .EnumerateArray();

    var expectedMessage =
        ResourceErrorMessages.ResourceManager.GetString(
            "TITLE_REQUIRED",
            new CultureInfo(culture));

    errors.Should().HaveCount(1)
        .And.Contain(error =>
            error.GetString() == expectedMessage);
}
```

A estrutura de ClassData e JSON segue o padrão de testes negativos da aula 197. O professor confirma o uso do ID válido e o título vazio.

O status 400 decorre da validação de negócio da request; o corpo contém a mensagem esperada no idioma solicitado.

## 39. Error_Expense_Not_Found (integração)

```csharp
[Theory]
[ClassData(typeof(CultureInlineDataTest))]
public async Task Error_Expense_Not_Found(string culture)
{
    var request = RequestExpenseJsonBuilder.Build();

    const long missingId = 1000;

    using var result = await DoPut(
        requestUri: $"{METHOD}/{missingId}",
        request: request,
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

O ID 1000 é o valor ausente no conjunto de dados utilizado pelo curso. Isso precisa permanecer verdadeiro no seeding. Um ID numericamente alto não é garantia universal de ausência.

A request válida assegura que a execução atinja a consulta e que um eventual 400 não seja confundido com o erro que se quer testar.

## 40. HTTP 204, 400 e 404

| Status | Significado neste endpoint |
|---|---|
| 204 No Content | Atualização declarada bem-sucedida, sem corpo |
| 400 Bad Request | Dados de entrada inválidos |
| 404 Not Found | Despesa não encontrada pela consulta do usuário |

Um 204 não deve ser tratado como uma resposta JSON vazia a ser desserializada.

A API pode utilizar 404 também para um recurso pertencente a outro usuário, evitando revelar sua existência, conforme a regra de autorização do CashFlow estudada anteriormente.

**Complemento:** cenários sem autenticação (401) ou com acesso proibido, dependendo do contrato (403 ou 404), merecem testes próprios. Eles não foram apresentados como novos testes nesta aula.

## 41. Complemento: PUT seguido de GET

O teste de integração de sucesso pode ser fortalecido usando a mesma ideia da aula 202:

```csharp
var request = RequestExpenseJsonBuilder.Build();

var uri = $"{METHOD}/{_expenseId}";

using var update = await DoPut(
    requestUri: uri,
    request: request,
    token: _token);

update.StatusCode.Should()
    .Be(HttpStatusCode.NoContent);

using var get = await DoGet(
    requestUri: uri,
    token: _token);

get.StatusCode.Should().Be(HttpStatusCode.OK);

using var body = await get.Content.ReadAsStreamAsync();
using var json = await JsonDocument.ParseAsync(body);

var expense = json.RootElement;

expense.GetProperty("id").GetInt64()
    .Should().Be(_expenseId);

expense.GetProperty("title").GetString()
    .Should().Be(request.Title);

expense.GetProperty("amount").GetDecimal()
    .Should().Be(request.Amount);
```

Completar as assertions de description, date e paymentType de acordo com o formato do DTO.

Para aumentar a força do teste, garantir também que os novos valores diferem do estado anterior, ou criar uma despesa exclusiva para o cenário.

O GET posterior confirma a consequência observável pela API. Se for necessário comprovar diretamente a linha persistida, consultar o banco em um novo contexto, sem reutilizar uma entidade rastreada, ou testar contra o provedor relacional real.

## 42. Isolamento dos testes que modificam estado

A aula 202 explicou que uma fixture compartilhada por métodos de uma classe pode manter o mesmo estado de banco. A atualização altera a despesa usada no seeding.

Os testes desta aula são compatíveis com a separação atual porque:

- o Success modifica a despesa existente;
- o título vazio falha antes da alteração;
- o cenário de ID inexistente não encontra a despesa.

Nenhum dos testes de erro depende dos valores originais do título, valor ou descrição da despesa existente.

Mesmo assim, não se deve depender da ordem de execução. Um futuro teste que espere especificamente o valor original pode se tornar frágil se compartilhar essa mesma despesa.

Alternativas incluem criar uma entidade exclusiva por cenário, resetar o estado, ou separar e configurar explicitamente o banco de teste e o escopo das fixtures. Separar classes só isola os dados se a infraestrutura realmente criar armazenamentos independentes.

## 43. O que cada nível de teste comprova?

| Evidência | Limite |
|---|---|
| NotThrowAsync | Conclusão sem exceção |
| Comparação das propriedades | Mapeamento observável na entidade retornada pelo mock |
| Verify Update/Commit (complemento) | Interações com as dependências |
| HTTP 204 | Contrato de resposta da API |
| PUT seguido de GET (complemento) | Estado observável através da API |
| Teste com banco relacional real | Comportamento do provedor utilizado no ambiente real, conforme o cenário |

A infraestrutura do curso utiliza EF Core InMemory. Ela permite executar o fluxo integrado da API e observar estado, mas não reproduz fielmente todas as características relacionais, transações e traduções SQL do banco de produção.

A documentação do EF Core recomenda cobertura com o banco real e desaconselha depender do provedor InMemory como substituto geral.

## 44. Cenários complementares úteis

| Cenário sugerido | Por que testar |
|---|---|
| Expense de outro usuário | Impedir alteração de recurso alheio |
| Alterar dados mantendo Id e UserId | Proteger identidade e propriedade |
| Título inválido sem escrita | Evitar efeitos colaterais em entrada inválida |
| Atualizar a mesma despesa duas vezes com os mesmos dados | Examinar o efeito idempotente da operação |
| Erro durante Commit | Verificar propagação/tratamento da falha conforme o contrato |
| Data, amount ou paymentType inválidos | Garantir integração do validator com o caso de uso |

São sugestões de expansão. Não fazem parte dos seis métodos apresentados.

## 45. Resultado observado na aula

Ao final, o professor abre o Test Explorer e executa os testes de UseCases, WebAPI e Validators.

| Informação | Resultado relatado |
|---|---:|
| Total de testes | 83 |
| Aprovados | 83 |
| Reprovados | 0 |

Um método marcado com Theory e alimentado com múltiplas culturas pode gerar vários casos executáveis. Portanto, não é correto deduzir que os seis métodos novos correspondem a exatamente seis testes no contador.

A última contagem confirmada antes desta aula era 64 testes; a aula 202 não relatou nova contagem. Não há elementos suficientes para decompor os 19 casos adicionais entre as duas aulas sem inspecionar o código-fonte executado.

Os números são os da demonstração do professor, não uma nova execução independente realizada para este documento.

## 46. Exercícios de revisão

1. Por que UpdateExpenseUseCase utiliza Task em vez de Task<Expense>?
2. Quais são os três cenários abordados nesta aula e por que o erro de validação pode ocorrer antes da consulta ao repositório?
3. Qual é o propósito de renomear RequestRegisterExpenseJsonBuilder?
4. O que muda entre IExpensesReadOnlyRepository e IExpensesUpdateOnlyRepository?
5. Explique por que a alteração do objeto feita pelo AutoMapper aparece na variável do teste.
6. Qual a diferença entre modificar uma propriedade de um objeto e reatribuir o parâmetro que contém uma referência?
7. Quando ref seria necessário? Por que não é utilizado em Execute?
8. Por que NotThrowAsync não basta para provar a atualização?
9. Por que uma resposta 204 não prova, isoladamente, que todos os campos foram persistidos?
10. Como você testaria um PUT sobre a despesa de outro usuário?
11. Por que é importante manter cada teste independente da ordem dos demais?
12. Por que o Test Explorer pode mostrar mais casos do que métodos de teste?

### Respostas comentadas

1. Porque o contrato não devolve um resultado de negócio, mas a conclusão e eventuais falhas precisam ser aguardadas.
2. Sucesso, título vazio e despesa não encontrada. Validate vem antes de GetById.
3. O mesmo DTO é usado no cadastro e na atualização; o nome genérico evita duplicação e comunica o escopo real.
4. A interface de atualização permite recuperar a entidade para modificar e realizar Update; a de leitura fornece operações de consulta.
5. O mock retorna a mesma instância: as referências copiadas apontam para o mesmo objeto mutável.
6. Alterar uma propriedade modifica o objeto compartilhado; reatribuir um parâmetro comum muda somente sua cópia local da referência.
7. Para permitir que um método modifique a própria variável do chamador, por exemplo substituindo sua referência; Execute só precisa modificar uma entidade existente e é async.
8. Um método que não faça nada também pode concluir sem exceção. É preciso observar propriedades, interações ou estado.
9. 204 é o status informado pela API. Um GET posterior ou uma consulta direta em contexto novo dá evidência adicional.
10. Criar dados para dois usuários, autenticar como um, tentar atualizar a despesa do outro e verificar o status de recurso inacessível e que o estado original permanece.
11. Fixtures e entidades compartilhadas podem sofrer alterações e causar falhas não determinísticas caso os testes assumam estado deixado por outros.
12. Uma Theory pode gerar um caso para cada entrada de dados, por exemplo para cada cultura.

## 47. Mapa mental e conclusão

```text
UpdateExpense
├── Use case
│   ├── Validate -> ErrorOnValidationException
│   ├── GetById(user, id) -> NotFoundException
│   ├── Map(request, expense)
│   ├── Update
│   └── Commit
├── Testes unitários
│   ├── RequestExpenseJsonBuilder (renomeado)
│   ├── ExpensesUpdateOnlyRepositoryBuilder (novo)
│   ├── Success -> NotThrowAsync + propriedades
│   ├── Error_Title_Empty
│   └── Error_Expense_Not_Found
├── C#
│   ├── Classe -> tipo por referência
│   ├── Parâmetro comum -> cópia da referência
│   ├── Mesma instância -> mutação observável
│   ├── Reatribuir parâmetro != reatribuir variável original
│   └── ref -> passagem por referência
├── Testes HTTP
│   ├── DoPut -> PutAsJsonAsync
│   ├── 204 -> sucesso
│   ├── 400 -> título vazio
│   └── 404 -> despesa não encontrada
└── Resultado demonstrado -> 83/83 casos aprovados
```

A lição central é compreender que a atualização de uma entidade pode ser observada mesmo quando o caso de uso não devolve um DTO. O AutoMapper real modifica a instância que o mock retornou, e o teste ainda possui uma referência à mesma instância.

A terminologia correta é essencial: classes são tipos por referência, mas os parâmetros comuns recebem uma cópia da referência por valor. A mutação do objeto não exige ref.

## Referências e continuidade

- [Aula 193 — Implementação da atualização por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md)
- [Aula 196 — Testes unitários de cadastro](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md)
- [Aula 197 — Status HTTP, JWT e localização](197_Testes_de_Integracao_RegisterExpenseTest_JWT_IAccessTokenGenerator_GetToken_AuthenticationHeaderValue_Bearer_HTTP401_201_400.md)
- [Aula 198 — CashFlowClassFixture e DoPost](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md)
- [Aula 200 — Nullable, GetById e enums](200_Testes_GetExpenseById_Nullable_Moq_NotFoundException_Cast_Enums_GetExpenseId_DateTime_Enum_IsDefined.md)
- [Aula 202 — NotThrowAsync, DoDelete e isolamento](202_Testes_DeleteExpense_NotThrowAsync_DoDelete_HTTP204_404_xUnit_Fixtures_Paralelismo_Isolamento.md)
- [Microsoft Learn — Method parameters and modifiers (passagem por valor e por referência)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/method-parameters)
- [Microsoft Learn — Methods em C#](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/methods)
- [Microsoft Learn — HttpClientJsonExtensions.PutAsJsonAsync](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.json.httpclientjsonextensions.putasjsonasync)
- [RFC 9110 — HTTP Semantics: PUT](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.4)
- [Microsoft Learn — Choosing a testing strategy (EF Core)](https://learn.microsoft.com/ef/core/testing/choosing-a-testing-strategy)
