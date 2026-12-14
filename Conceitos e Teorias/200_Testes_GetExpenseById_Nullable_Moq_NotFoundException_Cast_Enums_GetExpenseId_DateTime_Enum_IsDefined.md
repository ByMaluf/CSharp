# Aula 200 — Testes de consulta de despesas por ID: Moq, Expense?, NotFoundException, cast entre enums, GetExpenseId e Enum.IsDefined

> **Objetivo:** testar a recuperação individual de despesas na Application e pela API, configurar um mock que corresponda ao usuário e ao ID solicitados, representar a ausência de uma entidade por null, comparar os DTOs com as entidades de origem e validar os tipos e valores do JSON retornado pelo endpoint.
>
> **Pré-requisitos:** [Aula 08 — Enums](08_Enums.md), [Aula 58 — Validação de datas e Enum.IsDefined](58_Validacao_de_Request_String_IsNullOrWhiteSpace_DateTime_Compare_e_Enum_IsDefined.md), [Aula 87 — Entidade Expense e enum de Domain](87_Entidade_Expense_Domain_Entities_e_enum_PaymentType.md), [Aula 111 — GET por ID](111_Endpoint_GET_Despesa_por_ID_FirstOrDefaultAsync_Nullable_e_AutoMapper.md), [Aula 112 — NotFoundException](112_NotFoundException_Validacao_Null_Heranca_Pattern_Matching_HTTP_404.md), [Aula 177 — Testes de exceções](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md), [Aula 194 — Consulta por proprietário](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md), [Aula 195 — Autorização por roles](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md), [Aula 198 — Classe base dos testes HTTP](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md) e [Aula 199 — ExpenseBuilder e DoGet](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida diretamente no arquivo, 464 linhas incluindo a identificação das legendas, última fala iniciada em 15min46s (crédito das legendas em 15min47s). O professor apresenta dois testes unitários (sucesso e despesa não encontrada), acrescenta GetById ao builder de repositório, prepara o identificador da despesa na factory, apresenta o teste de integração de sucesso e executa toda a suíte, relatando 64 de 64 casos aprovados.
>
> **Fidelidade:** os trechos são reconstruções da narração e dos materiais anteriores, não cópias do código visual. Os termos fonéticos AIG e N1 são interpretados como ID e enum. GetExpenseId é o nome adotado para o getter da factory, conforme a fala conclusiva; antes o professor também o chama oralmente de GetExpenseByID. O nome Error_Expense_Not_Found e a chave ResourceErrorMessages.ExpenseNotFound seguem a convenção anterior. O método de assertion temporal BeOnOrBefore(DateTime.UtcNow), a leitura via GetDecimal e o uso de JsonDocument.ParseAsync são reconstruções coerentes com as aulas anteriores e com as APIs das bibliotecas, pois a transcrição não soletra esses detalhes. A moeda dos valores gerados não é informada. Os nomes e namespaces dos enums são normalizados conforme a aula 87, sem afirmar a grafia literal de todos os membros. Os exemplos de cenários HTTP 404, comparação exata da resposta, uso de clock controlável e refatoração de dados da factory são complementos, não implementações demonstradas nesta gravação. A contagem de 64 é da suíte completa; não se infere a quantidade de novos testes por diferença em relação às aulas anteriores. Nenhum código foi compilado independentemente.

## 1. Contexto: da listagem à consulta individual

A aula 199 testou GetAll, que devolve uma coleção de despesas do usuário autenticado. Nesta aula, o foco é GetById, que recupera os detalhes de uma despesa específica.

| Operação | Entrada | Retorno esperado |
|---|---|---|
| GetAll | Identidade autenticada | Coleção de resumos |
| GetById | Identidade autenticada e ID da despesa | Detalhes de uma despesa |
| GetById sem correspondência | Identidade e ID sem recurso acessível | NotFoundException no caso de uso |

A consulta individual já havia sido adaptada na aula 194 para considerar o proprietário. Agora vamos exercitar seus caminhos de sucesso e ausência.

## 2. Relembrando o caso de uso

Reconstrução baseada na aula 194:

```csharp
public async Task<ResponseExpenseJson> Execute(long id)
{
    var loggedUser = await _loggedUser.Get();

    var expense = await _repository.GetById(loggedUser, id);

    if (expense is null)
    {
        throw new NotFoundException(
            ResourceErrorMessages.ExpenseNotFound);
    }

    return _mapper.Map<ResponseExpenseJson>(expense);
}
```

Há três dependências: ILoggedUser, IExpensesReadOnlyRepository e IMapper.

O ID recebido pelo método não é o ID do usuário. Ele representa o recurso solicitado. A identidade do proprietário é determinada no servidor pelo serviço ILoggedUser.

Diferentemente do GetAll, existe um ramo explícito para a ausência da despesa.

## 3. Por que dois testes unitários?

O professor apresenta Success e Error_Expense_Not_Found.

O primeiro percorre o caminho em que o repositório devolve uma entidade. O segundo exercita a condição em que GetById retorna null.

```text
GetById(user, id)
    |
    +-- Expense -> AutoMapper -> ResponseExpenseJson
    |
    +-- null -> NotFoundException
```

A escolha é coerente com os dois caminhos principais do método.

Isso não garante cobertura de todas as falhas possíveis das dependências, nem comprova o filtro de propriedade do repositório real. Esses são objetivos distintos.

## 4. Organização das classes de teste

Estrutura lógica reconstruída:

```text
UseCases.Test/
    Expenses/
        GetById/
            GetExpenseByIdUseCaseTest.cs

WebAPI.Test/
    Expenses/
        GetById/
            GetExpenseByIdTest.cs

CommonTestUtilities/
    ...
    ExpensesReadOnlyRepositoryBuilder
    ExpenseBuilder
    UserBuilder
    LoggedUserBuilder
    MapperBuilder
```

O teste unitário reutiliza as utilidades da aula 199. O teste HTTP reutiliza CashFlowClassFixture e o DoGet já criado.

Não é necessário criar outro HttpClient ou outro mecanismo de autenticação.

## 5. O contrato de leitura

O repositório de leitura possui:

```csharp
Task<Expense?> GetById(User user, long id);
```

A consulta real, conforme a aula 194:

```csharp
async Task<Expense?> IExpensesReadOnlyRepository.GetById(
    User user, long id)
{
    return await _dbContext.Expenses
        .AsNoTracking()
        .FirstOrDefaultAsync(expense =>
            expense.Id == id &&
            expense.UserId == user.Id);
}
```

Os dois argumentos representam critérios distintos:

- O usuário delimita o conjunto de recursos acessíveis.
- O ID identifica a despesa pretendida.

Quando nenhuma entidade corresponde aos dois critérios, o retorno é null.

## 6. Expense? e Task<Expense?>

A anotação Expense? indica que uma referência a Expense pode ser nula.

```csharp
Task<Expense?> GetById(User user, long id);
```

Task representa a operação assíncrona. Expense? representa seu resultado potencialmente nulo.

```csharp
Expense? expense = await repository.GetById(user, id);
```

Não confundir Task<Expense?> com Task<Expense>?. O primeiro permite resultado nulo dentro da tarefa; o segundo representa uma referência à própria tarefa potencialmente nula.

O fluxo do professor espera uma tarefa válida cujo resultado possa ser null.

Para tipos por referência, a anotação de nulabilidade é principalmente um contrato de análise estática. Ela não cria automaticamente uma validação em runtime.

## 7. Ampliando ExpensesReadOnlyRepositoryBuilder

A aula 199 criou o builder com um Mock<IExpensesReadOnlyRepository>, um método GetAll e Build.

Agora acrescentamos:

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

A condição evita acessar expense.Id quando expense é null.

O método recebe uma entidade Expense, mas a chamada configurada no repositório recebe o ID dessa entidade.

A devolução de this preserva a interface fluente.

## 8. Por que o builder recebe Expense em vez de um ID isolado?

A escolha permite derivar a chave esperada diretamente do objeto que será devolvido.

```csharp
.GetById(user, expense)
```

internamente configura:

```csharp
repository.GetById(user, expense.Id)
```

Isso reduz a chance de preparar um ID de entrada incompatível com a entidade de resposta.

| Parâmetro do builder | Uso |
|---|---|
| user | Argumento esperado na chamada ao repositório |
| expense | Entidade de retorno |
| expense.Id | Segundo argumento esperado na chamada |

O método não executa a consulta nem valida automaticamente se expense.UserId corresponde a user.Id. Ele estabelece o comportamento que o teste deseja simular.

ExpenseBuilder.Build(user) prepara a propriedade UserId de forma coerente no cenário apresentado.

## 9. Setup com múltiplos argumentos

```csharp
_repository.Setup(repository =>
    repository.GetById(user, expense.Id))
    .ReturnsAsync(expense);
```

O Moq seleciona a configuração quando a chamada corresponde aos argumentos esperados.

Considere um mock novo, com userA e expense.Id = 1, sem outras configurações:

| Chamada | Resultado no cenário Loose do curso |
|---|---|
| GetById(userA, 1) | Entidade configurada |
| GetById(userA, 2) | Retorno padrão |
| GetById(userB, 1) | Retorno padrão, se userB não corresponder a userA |

A correspondência de user segue a semântica de igualdade aplicável ao objeto. Não se deve confundir isso com uma comparação explícita de User.Id.

O predicado SQL real não é executado por Setup.

Um complemento, quando a chave for o critério do teste, seria:

```csharp
.Setup(repository => repository.GetById(
    It.Is<User>(u => u.Id == user.Id),
    expense.Id))
```

Esse matcher não foi implementado pelo professor.

## 10. Por que o professor não configura o mock quando expense é null?

O cenário negativo precisa reproduzir uma consulta sem resultado.

A estratégia escolhida utiliza o comportamento padrão Loose do Moq, já estudado anteriormente.

Quando a chamada assíncrona não possui Setup correspondente, o comportamento observado na versão utilizada no curso devolve uma tarefa cujo resultado Expense é null.

```csharp
var repository = new Mock<IExpensesReadOnlyRepository>();

var result = await repository.Object.GetById(user, 1000);

// No comportamento padrão utilizado na aula: result é null.
```

Com MockBehavior.Strict, uma chamada não configurada pode produzir MockException em vez do resultado esperado.

Outros provedores de valor padrão ou configurações do Moq podem alterar o comportamento. Portanto, a ausência de Setup não é uma garantia universal de null em qualquer framework ou versão.

## 11. Alternativa: configurar explicitamente a ausência

**Complemento didático.**

É possível expressar de forma explícita a resposta esperada:

```csharp
var repository =
    new Mock<IExpensesReadOnlyRepository>();

repository
    .Setup(repo => repo.GetById(user, 1000))
    .ReturnsAsync((Expense?)null);
```

O cast Expense? ajuda a indicar o tipo do valor nulo e evitar ambiguidades de sobrecargas.

Essa alternativa torna a intenção independente da escolha implícita de retorno padrão naquele membro.

A estratégia do professor permanece a de não configurar GetById no cenário negativo.

Uma observação adicional: chamar GetById(user, null) no mesmo builder já configurado não remove setups anteriores. Na aula, CreateUseCase cria uma instância nova do builder para cada cenário, razão pela qual a omissão funciona como pretendido.

## 12. CreateUseCase e parâmetros opcionais

O helper recebe o usuário e, opcionalmente, uma despesa.

```csharp
private GetExpenseByIdUseCase CreateUseCase(
    User user,
    Expense? expense = null)
{
    var repository =
        new ExpensesReadOnlyRepositoryBuilder()
            .GetById(user, expense)
            .Build();

    var mapper = MapperBuilder.Build();

    var loggedUser = LoggedUserBuilder.Build(user);

    return new GetExpenseByIdUseCase(
        repository, mapper, loggedUser);
}
```

A ordem dos argumentos do construtor é uma reconstrução baseada no padrão anterior; conferir a assinatura efetiva na solução.

A assinatura combina dois conceitos:

- Expense? admite uma entidade ausente.
- = null torna o argumento opcional.

Com apenas CreateUseCase(user), a despesa recebida é null e GetById não é configurado.

Com CreateUseCase(user, expense), o mock devolve a entidade quando a chamada corresponde.

## 13. Preparando o cenário de sucesso

O professor reutiliza dois builders:

```csharp
var loggedUser = UserBuilder.Build();

var expense = ExpenseBuilder.Build(loggedUser);

var useCase = CreateUseCase(loggedUser, expense);
```

ExpenseBuilder.Build cria uma única entidade com ID inicial fixo e UserId associado à conta.

Collection, apresentado na aula 199, geraria múltiplas entidades. Não é necessário para testar a consulta individual.

A execução utiliza o ID da própria despesa criada:

```csharp
var result = await useCase.Execute(expense.Id);
```

O resultado é ResponseExpenseJson.

## 14. ResponseExpenseJson versus ResponseShortExpenseJson

| DTO | Uso | Propriedades narradas |
|---|---|---|
| ResponseShortExpenseJson | Listagem | Id, Title, Amount |
| ResponseExpenseJson | Consulta individual | Id, Title, Description, Date, Amount, PaymentType |

A consulta por ID possui um contrato mais detalhado.

Isso explica por que a aula compara seis propriedades na resposta do caso de uso, em vez de somente verificar que uma coleção não está vazia.

O DTO não é a entidade de domínio. Ele representa os dados que a camada de comunicação disponibiliza.

## 15. Teste unitário Success consolidado

```csharp
using CommunicationPaymentType =
    CashFlow.Communication.Enums.PaymentType;

[Fact]
public async Task Success()
{
    var loggedUser = UserBuilder.Build();

    var expense = ExpenseBuilder.Build(loggedUser);

    var useCase = CreateUseCase(loggedUser, expense);

    var result = await useCase.Execute(expense.Id);

    result.Should().NotBeNull();

    result.Id.Should().Be(expense.Id);
    result.Title.Should().Be(expense.Title);
    result.Description.Should().Be(expense.Description);
    result.Date.Should().Be(expense.Date);
    result.Amount.Should().Be(expense.Amount);

    result.PaymentType.Should().Be(
        (CommunicationPaymentType)expense.PaymentType);
}
```

O alias é uma escolha didática para deixar claro qual enum é usado no cast; a transcrição confirma o cast, mas não o alias ou sua grafia exata.

As assertions comparam os seis campos descritos na gravação.

Isso é mais forte que apenas verificar se Id e Amount são maiores que zero: exige igualdade com os dados esperados.

## 16. Por que existem dois enums PaymentType?

A aula 87 separou as representações de domínio e de comunicação.

```text
CashFlow.Domain.Enums.PaymentType
    -> utilizado pela entidade Expense

CashFlow.Communication.Enums.PaymentType
    -> utilizado pelo DTO ResponseExpenseJson
```

Os nomes simples podem ser iguais, mas os tipos são diferentes porque pertencem a definições distintas.

A separação evita que o modelo de domínio tenha de depender da camada de DTOs de comunicação.

Não se deve confundir essa organização com a existência de dois valores diferentes de pagamento: a intenção do curso é representar o mesmo conjunto de opções nas duas camadas.

## 17. O que o cast entre enums faz?

O professor aplica uma conversão explícita:

```csharp
(CommunicationPaymentType)expense.PaymentType
```

Um enum é um tipo de valor baseado em um tipo numérico integral, int por padrão.

Exemplo ilustrativo:

```csharp
enum DomainPaymentType
{
    Cash = 0,
    CreditCard = 1,
    DebitCard = 2,
    BankTransfer = 3
}

enum CommunicationPaymentType
{
    Cash = 0,
    CreditCard = 1,
    DebitCard = 2,
    BankTransfer = 3
}

var original = DomainPaymentType.DebitCard;

var converted = (CommunicationPaymentType)original;
```

O resultado possui o valor numérico 2 e o tipo CommunicationPaymentType.

Os nomes Cash, CreditCard, DebitCard e BankTransfer são representativos; os valores e significados 0 a 3 são explicitamente narrados.

A conversão não procura automaticamente o nome do membro correspondente.

## 18. A premissa necessária: valores numéricos alinhados

O cast funciona semanticamente porque, segundo o professor, os dois enums atribuem os mesmos valores às mesmas opções.

| Valor | Significado narrado |
|---:|---|
| 0 | Dinheiro |
| 1 | Cartão de crédito |
| 2 | Cartão de débito |
| 3 | Transferência bancária |

Imagine um enum de destino alterado:

```csharp
enum ChangedPaymentType
{
    Cash = 0,
    DebitCard = 1,
    CreditCard = 2,
    BankTransfer = 3
}
```

Converter DomainPaymentType.CreditCard, cujo número é 1, para ChangedPaymentType resultaria em DebitCard.

O cast pode compilar, mas produzir significado incorreto.

A correspondência numérica precisa ser mantida. Se os contratos evoluírem independentemente, um mapeamento explícito por switch pode ser mais robusto.

Também é útil testar essa correspondência independentemente: se a aplicação e a expectativa do teste utilizarem o mesmo cast incorreto, a assertion pode passar mesmo com divergência semântica.

## 19. Cast não valida se o membro está definido

```csharp
var invalid = (CommunicationPaymentType)99;
```

A conversão acima pode criar um valor de enum cuja representação numérica não possui membro nomeado.

A enumeração de C# não funciona como uma validação automática de pertencimento ao conjunto.

Esse comportamento explica a utilidade de Enum.IsDefined no teste HTTP.

Em tipos com largura numérica diferente, conversões também seguem as regras de conversão integral e de overflow aplicáveis; não se deve generalizar o exemplo de dois enums int para todos os tipos subjacentes.

## 20. Teste unitário de erro

O professor não gera uma despesa para o cenário negativo.

```csharp
[Fact]
public async Task Error_Expense_Not_Found()
{
    var loggedUser = UserBuilder.Build();

    var useCase = CreateUseCase(loggedUser);

    var act = async () => await useCase.Execute(1000);

    var result = await act.Should()
        .ThrowAsync<NotFoundException>();

    result.Where(ex =>
        ex.GetErrors().Count == 1 &&
        ex.GetErrors().Contains(
            ResourceErrorMessages.ExpenseNotFound));
}
```

O ID 1000 é explicitamente mencionado na transcrição.

A forma Where e GetErrors segue o padrão de assertions de exceções da aula 177; a narração confirma uma única mensagem de despesa não encontrada, mas não relê toda a cadeia.

O nome do recurso segue as aulas 112 e 194.

Não se trata de consultar uma despesa real com ID 1000 no banco. O repositório é um mock novo e não configurado.

## 21. Act assíncrono e ThrowAsync

No caminho de sucesso, Execute é aguardado diretamente.

No caminho de erro, a função act adia a execução até a assertion.

```csharp
Func<Task> act = async () =>
{
    await useCase.Execute(1000);
};
```

A forma explícita acima é uma alternativa didática à lambda inferida.

ThrowAsync<NotFoundException> verifica a ocorrência de uma exceção compatível com o tipo esperado, incluindo tipos derivados. ThrowExactlyAsync pode ser usado quando o tipo exato for requisito.

A condição Where verifica o contrato adicional de conteúdo do erro.

GetErrors pertence à hierarquia de exceções do CashFlow, não à classe System.Exception de forma geral.

## 22. Ausência, autorização e HTTP 404

A mesma resposta de negócio pode representar:

- Uma despesa que não existe.
- Uma despesa que existe, mas não é acessível à conta atual.

Na implementação real, a consulta filtrada por ID e proprietário retorna null nos dois casos.

A NotFoundException é convertida pelo filtro de exceções em HTTP 404, conforme as aulas 112 e 193.

O teste unitário desta aula verifica o comportamento do caso de uso quando recebe null. Ele não verifica o status HTTP nem demonstra que o filtro real exclui despesas de outros usuários.

Para isso, seriam necessários cenários de integração apropriados.

## 23. Preparando o identificador da despesa na factory

Na aula 199, AddExpenses criava uma despesa local:

```csharp
var expense = ExpenseBuilder.Build(_user);
dbContext.Expenses.Add(expense);
```

A consulta por ID precisa saber qual entidade foi preparada no seeding.

O professor introduz um campo na CustomWebApplicationFactory:

```csharp
private Expense _expense = null!;
```

O inicializador null! é representativo. A transcrição confirma o campo, não a forma de inicialização.

O operador ! não impede null em runtime. A utilização do getter pressupõe que o host já tenha sido inicializado e o seeding realizado.

## 24. Alterando AddExpenses

```csharp
private void AddExpenses(CashFlowDbContext dbContext)
{
    _expense = ExpenseBuilder.Build(_user);

    dbContext.Expenses.Add(_expense);
}
```

A entidade preparada agora é armazenada no campo da factory, em vez de existir somente como variável local.

StartDatabase continua responsável por coordenar AddUsers, AddExpenses e SaveChanges, conforme a aula 199.

Isso permite consultar depois o ID da entidade inserida.

O professor não acrescenta uma segunda despesa nem modifica a lógica de geração do JWT nesta gravação.

## 25. GetExpenseId

O novo getter é:

```csharp
public long GetExpenseId() => _expense.Id;
```

Ele devolve o identificador da entidade preparada no seeding.

Não consulta novamente o banco e não gera uma nova despesa.

Mesmo que ExpenseBuilder atualmente fixe o ID em 1, obter o identificador pela factory evita que o teste dependa de um valor mágico espalhado pelo código.

Se a preparação mudar, o teste poderá usar o novo ID sem alterar a rota manualmente.

## 26. A classe de integração

Reconstrução:

```csharp
public class GetExpenseByIdTest : CashFlowClassFixture
{
    private const string METHOD = "api/expenses";

    private readonly string _token;
    private readonly long _expenseId;

    public GetExpenseByIdTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.GetToken();

        _expenseId = factory.GetExpenseId();
    }

    // Métodos de teste.
}
```

A classe base cria HttpClient antes de o corpo do construtor derivado executar.

Isso preserva a ordem de inicialização necessária à factory.

A credencial e o ID correspondem ao mesmo conjunto de dados preparado para o usuário autenticado.

## 27. GET por ID: parâmetros de rota

O endpoint de listagem e o endpoint individual compartilham o mesmo verbo HTTP, mas possuem rotas diferentes.

```http
GET /api/expenses
GET /api/expenses/1
```

No teste:

```csharp
var result = await DoGet(
    requestUri: $"{METHOD}/{_expenseId}",
    token: _token);
```

A interpolação constrói o caminho relativo esperado.

O roteamento do ASP.NET Core seleciona a action correspondente considerando o método HTTP e o template de rota configurado.

Não é o HttpClient que decide qual caso de uso será executado com base no ID.

A rota com ID utiliza o contrato do controller já estudado na aula 111.

## 28. Reutilização do DoGet

O helper da aula 199 permanece:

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

O teste fornece URI e token. A cultura pode ser omitida.

Não é necessário acrescentar um request body para enviar o ID, pois ele está na rota.

O token obrigatório na assinatura não garante que seu conteúdo seja válido. A autenticação continua sendo responsabilidade do pipeline.

## 29. Assertions de integração: o que é verificado?

A narração confirma HTTP 200 e seis campos no corpo JSON.

| Campo | Leitura | Verificação descrita |
|---|---|---|
| id | GetInt64 | Igual ao ID solicitado |
| title | GetString | Não nulo, vazio ou somente espaços |
| description | GetString | Não nulo, vazio ou somente espaços |
| date | GetDateTime | Não posterior ao instante de referência |
| amount | Leitura numérica | Maior que zero |
| paymentType | GetInt32 | Valor definido no enum |

A diferença em relação ao teste unitário é que somente o ID é comparado explicitamente com o dado original. Os outros campos são verificados por condições gerais.

O teste unitário verifica igualdade de todos os seis campos.

## 30. GetInt64 versus GetInt32

O professor utiliza GetInt64 para o ID porque a propriedade C# é long.

| Tipo C# | Tipo .NET | Método JsonElement |
|---|---|---|
| long | Int64 | GetInt64() |
| int | Int32 | GetInt32() |
| decimal | Decimal | GetDecimal() |
| string | String | GetString() |
| DateTime | DateTime | GetDateTime() |

JSON não distingue formalmente int de long por um marcador no texto. Essas diferenças aparecem na interpretação pelo consumidor.

Um número pode caber em long sem caber em int.

GetInt64 e GetInt32 não são conversões genéricas de strings numéricas. Uma propriedade JSON textual como "1" não tem o mesmo tipo JSON de 1.

A leitura também pode falhar se o valor não for representável no tipo solicitado.

## 31. Verificando título e descrição

Reconstrução:

```csharp
root.GetProperty("title")
    .GetString()
    .Should().NotBeNullOrWhiteSpace();

root.GetProperty("description")
    .GetString()
    .Should().NotBeNullOrWhiteSpace();
```

NotBeNullOrWhiteSpace rejeita null, string vazia e strings compostas apenas por caracteres de espaço em branco.

Essa verificação é coerente com os dados preparados pelo ExpenseBuilder.

**Ressalva:** não se deve inferir, a partir desse teste, que toda despesa válida do domínio obrigatoriamente possui descrição preenchida. O cenário de seeding gera uma descrição; uma regra universal de obrigatoriedade depende do validator e do contrato efetivo.

A assertion não comprova que o texto devolvido é exatamente o mesmo que foi inserido.

## 32. Verificando o valor da despesa

```csharp
root.GetProperty("amount")
    .GetDecimal()
    .Should().BeGreaterThan(0m);
```

GetDecimal é uma escolha de reconstrução coerente com o tipo decimal de Amount; o método exato de leitura não é verbalizado na gravação.

A assertion exige um valor positivo.

Não verifica moeda, escala do banco, número de casas decimais ou igualdade com a despesa original.

Um valor diferente, mas ainda positivo, poderia passar nesse teste.

## 33. GetDateTime e a verificação temporal

O professor demonstra uma assertion de data para garantir que a despesa não esteja no futuro.

Reconstrução:

```csharp
root.GetProperty("date")
    .GetDateTime()
    .Should().BeOnOrBefore(DateTime.UtcNow);
```

BeOnOrBefore representa uma condição inclusiva: a data pode ser igual ou anterior à referência.

A transcrição não soletra o método de FluentAssertions nem a expressão de relógio. O exemplo utiliza UtcNow para manter coerência com o validator da aula 58.

GetDateTime interpreta uma string JSON em um formato de data/hora suportado pelo System.Text.Json; não interpreta arbitrariamente qualquer string localizada.

A data fictícia gerada por ExpenseBuilder utiliza Date.Past, conforme explicitado pelo professor.

## 34. Data no futuro: regra de negócio e estabilidade do teste

O professor explica que impedir uma despesa futura é uma decisão do CashFlow, não uma regra universal de aplicações financeiras.

Um produto pode permitir despesas programadas.

Também é importante distinguir:

| Expressão | Referência |
|---|---|
| DateTime.UtcNow | Instante atual representado em UTC |
| DateTime.Now | Hora local atual |
| DateTime.Today | Início do dia local |

Comparar com Today não equivale a comparar com o instante atual: uma despesa ocorrida hoje depois da meia-noite poderia ser considerada posterior a Today.

**Complemento:** para evitar testes instáveis, dados e relógios devem usar uma convenção temporal consistente. DateTime.Kind, normalização para UTC e o formato de serialização merecem atenção.

Uma abordagem com relógio injetável, como TimeProvider em versões compatíveis do .NET, pode tornar os limites temporais determinísticos. Isso não foi implementado nesta aula.

O GET verifica a representação devolvida de uma despesa previamente inserida; não exercita por si só o validator de cadastro.

## 35. Enum.IsDefined: a verificação do tipo de pagamento

O professor extrai o pagamento como int:

```csharp
var paymentType = root.GetProperty("paymentType")
    .GetInt32();
```

E utiliza:

```csharp
Enum.IsDefined(
    typeof(CommunicationPaymentType),
    paymentType)
    .Should().BeTrue();
```

A API Enum.IsDefined pertence à plataforma .NET, não ao FluentAssertions.

Ela retorna bool. A assertion BeTrue verifica o resultado.

A chamada typeof obtém um objeto System.Type que representa o enum de destino.

Para a sobrecarga com Type e object, o valor integral deve possuir o tipo subjacente apropriado, ou ser uma representação aceita pela API. Aqui os enums do curso utilizam int, por isso GetInt32 é compatível.

## 36. Exemplos de Enum.IsDefined

Considerando o enum ilustrativo com quatro valores:

```csharp
Enum.IsDefined(typeof(CommunicationPaymentType), 0); // true
Enum.IsDefined(typeof(CommunicationPaymentType), 1); // true
Enum.IsDefined(typeof(CommunicationPaymentType), 2); // true
Enum.IsDefined(typeof(CommunicationPaymentType), 3); // true
Enum.IsDefined(typeof(CommunicationPaymentType), 4); // false
Enum.IsDefined(typeof(CommunicationPaymentType), -1); // false
```

O método verifica a existência de uma constante correspondente, não simplesmente se o número está entre o mínimo e o máximo.

Por exemplo, em um enum com valores 0 e 10, o valor 5 não está definido apesar de estar dentro do intervalo numérico.

**Complemento:** versões modernas do .NET também disponibilizam a sobrecarga genérica Enum.IsDefined<TEnum>(TEnum). A versão utilizada pelo professor recebe Type e valor.

Para enums com Flags, combinações de bits podem ser válidas para o domínio sem corresponder a uma constante individual nomeada. IsDefined não é um validador universal de combinações de flags. PaymentType é um enum de opções individuais.

## 37. Teste de integração Success consolidado

```csharp
using CommunicationPaymentType =
    CashFlow.Communication.Enums.PaymentType;

[Fact]
public async Task Success()
{
    using var result = await DoGet(
        requestUri: $"{METHOD}/{_expenseId}",
        token: _token);

    result.StatusCode.Should()
        .Be(HttpStatusCode.OK);

    using var body = await result.Content
        .ReadAsStreamAsync();

    using var response =
        await JsonDocument.ParseAsync(body);

    var root = response.RootElement;

    root.GetProperty("id")
        .GetInt64()
        .Should().Be(_expenseId);

    root.GetProperty("title")
        .GetString()
        .Should().NotBeNullOrWhiteSpace();

    root.GetProperty("description")
        .GetString()
        .Should().NotBeNullOrWhiteSpace();

    root.GetProperty("date")
        .GetDateTime()
        .Should().BeOnOrBefore(DateTime.UtcNow);

    root.GetProperty("amount")
        .GetDecimal()
        .Should().BeGreaterThan(0m);

    var paymentType = root.GetProperty("paymentType")
        .GetInt32();

    Enum.IsDefined(
        typeof(CommunicationPaymentType),
        paymentType)
        .Should().BeTrue();
}
```

Este exemplo consolida as verificações narradas. A forma de leitura do corpo, os using, a escolha de GetDecimal e a referência temporal são reconstruções identificadas, não transcrição literal.

Os using mantêm JsonDocument disponível durante todas as assertions e liberam recursos depois da execução.

O código pressupõe que o serializador preserve os nomes camelCase e o enum numérico, como observado no curso. Se o contrato passasse a serializar enums como strings, a leitura precisaria acompanhar essa alteração.

## 38. Comparação da força das assertions

| Comportamento | Unitário Success | Integração Success |
|---|---|---|
| Identificador correto | Igualdade | Igualdade |
| Título | Igualdade | Não vazio |
| Descrição | Igualdade | Não vazio |
| Data | Igualdade | Não posterior à referência |
| Valor | Igualdade | Positivo |
| Tipo de pagamento | Igualdade após cast | Membro definido |
| Status HTTP | Não aplicável | 200 |
| Autenticação JWT | Simulada por ILoggedUser | Exercitada |
| Repositório real | Não | InMemory |

As assertions não são intercambiáveis.

Enum.IsDefined, por exemplo, aceitaria um pagamento em dinheiro quando o dado original fosse cartão de crédito, desde que ambos estejam definidos.

Da mesma forma, uma data incorreta, porém passada, poderia atender à assertion de data.

Para verificar fidelidade completa do contrato HTTP, seria útil comparar cada campo com os dados efetivamente preparados no seeding.

## 39. Complemento: cenário HTTP de ausência

A gravação apresenta explicitamente o teste HTTP Success. Não mostra a implementação de um novo teste HTTP de 404.

Uma extensão possível, desde que o arranjo garanta a inexistência do ID:

```csharp
[Fact]
public async Task Error_Expense_Not_Found()
{
    using var result = await DoGet(
        requestUri: $"{METHOD}/1000",
        token: _token);

    result.StatusCode.Should()
        .Be(HttpStatusCode.NotFound);
}
```

O valor 1000 é ilustrativo para o cenário HTTP; foi utilizado literalmente no cenário unitário.

Poderíamos também verificar errorMessages e parametrizar as culturas com CultureInlineDataTest.

Outro cenário importante seria consultar, com um token válido da conta A, uma despesa efetivamente pertencente à conta B e verificar 404.

Isso exige preparar duas contas e despesas distintas. A factory atual mantém apenas uma conta e uma despesa explicitamente apresentadas.

Nenhuma dessas extensões deve ser contabilizada como teste mostrado pelo professor.

## 40. O problema arquitetural anunciado na factory

O professor identifica que CustomWebApplicationFactory começa a acumular estado de teste:

```text
_user
_password
_token
_expense
GetEmail()
GetName()
GetPassword()
GetToken()
GetExpenseId()
```

Os testes futuros de relatórios precisam de uma conta com role de administrador, conforme a aula 195.

Se o desenho continuar igual, seria necessário acrescentar outro conjunto de campos de usuário, senha, token e getters, além de outras despesas.

Isso aumenta o acoplamento e dificulta a manutenção.

A aula não cria a conta administrativa de teste nem executa a refatoração. Apenas identifica o problema e mantém a estrutura temporariamente.

## 41. Complemento: possibilidades de organização futura

Uma abordagem ilustrativa é agrupar informações de uma identidade de teste:

```csharp
public sealed class TestUserContext
{
    public User User { get; init; } = null!;

    public string Password { get; init; } = string.Empty;

    public string Token { get; init; } = string.Empty;
}
```

A factory poderia organizar contextos de membro do time e administrador, além de dados de despesas associados a cada um.

Este exemplo não é uma previsão de qual sintaxe ou arquitetura o professor adotará. Ele apenas ilustra o motivo de agrupar estado relacionado em vez de multiplicar campos avulsos.

A solução futura também precisaria considerar:

- Isolamento entre identidades e cenários.
- Exposição somente de dados necessários aos testes.
- Inicialização e descarte da fixture.
- Evitar dependência de ordem de execução.
- Não reproduzir credenciais reais.

A refatoração efetiva é o assunto anunciado para a próxima aula.

## 42. Resultado observado: 64 testes aprovados

O professor executa toda a suíte pelo Test Explorer.

| Informação | Resultado |
|---|---:|
| Total informado | 64 |
| Testes aprovados | 64 |
| Testes reprovados | 0 |

A gravação apresenta explicitamente dois métodos unitários e um método HTTP de consulta por ID.

Não se pode deduzir que todos os testes adicionais desde a contagem de 55 da aula 198 pertençam a esses três métodos. A aula 199 também não realizou nova contagem global.

A aprovação da suíte indica que as assertions existentes passaram naquela execução. Não é uma medição de cobertura de código, de mutações ou de ausência de vulnerabilidades.

## 43. Exercícios de revisão

1. Qual a diferença entre os DTOs de listagem e de consulta individual?
2. Por que GetById recebe User e ID da despesa?
3. O que significa Task<Expense?>?
4. Por que o builder recebe a entidade Expense em vez de apenas seu ID?
5. Qual a função de Setup com dois argumentos?
6. Por que expense pode ser null no builder?
7. Qual a diferença entre MockBehavior.Loose e Strict no cenário sem Setup?
8. Como configurar explicitamente um retorno nulo?
9. Por que CreateUseCase utiliza expense = null?
10. Por que utilizar Build em vez de Collection?
11. Quais propriedades são comparadas no teste unitário Success?
12. Por que o PaymentType precisa de cast?
13. O cast entre enums procura o nome ou converte seu valor numérico?
14. O que acontece se os enums possuírem valores numéricos divergentes?
15. Qual exceção é esperada no cenário de ausência?
16. Qual ID o professor utiliza nesse cenário unitário?
17. Qual a função do novo campo _expense na factory?
18. O que GetExpenseId retorna?
19. Como a rota diferencia GetAll e GetById?
20. Por que GetInt64 é utilizado para o ID?
21. Qual a diferença entre NotBeNullOrEmpty e NotBeNullOrWhiteSpace?
22. O que GetDateTime retorna?
23. Qual a diferença entre UtcNow e Today?
24. O que Enum.IsDefined verifica?
25. Enum.IsDefined garante igualdade com o tipo de pagamento original?
26. O teste unitário executa o filtro de proprietário do EF Core?
27. Um teste HTTP de ausência foi demonstrado?
28. Por que o professor pretende refatorar a factory?
29. Quantos testes passaram na suíte completa?
30. A aprovação da suíte equivale a 100% de cobertura?

## 44. Mapa mental e conclusão

```text
Consulta individual de despesa
  |
  +-- Unitário
  |     +-- ExpenseBuilder.Build(user)
  |     +-- GetById(user, Expense?)
  |     |     +-- não nulo -> Setup(user, expense.Id)
  |     |     +-- nulo -> sem Setup / Loose
  |     +-- CreateUseCase(user, expense = null)
  |     +-- Success -> igualdade dos 6 campos
  |     |     +-- cast Domain.PaymentType -> Communication.PaymentType
  |     +-- Error_Expense_Not_Found -> id 1000
  |           +-- NotFoundException / única mensagem
  |
  +-- Integração
  |     +-- CustomWebApplicationFactory
  |     |     +-- _expense
  |     |     +-- AddExpenses
  |     |     +-- GetExpenseId()
  |     +-- DoGet(api/expenses/{id}, token)
  |     +-- HTTP 200
  |     +-- GetInt64 / GetString / GetDateTime
  |     +-- valor > 0 / data não futura
  |     +-- GetInt32 / Enum.IsDefined
  |
  +-- Resultado: 64/64 na suíte completa
  |
  +-- Próxima aula
        +-- refatoração da factory para múltiplas identidades
```

A aula consolida os testes de leitura individual e amplia a preparação de dados para que os testes HTTP recuperem o ID de uma despesa real do ambiente de teste.

Os conceitos mais relevantes são a distinção entre uma operação assíncrona e seu retorno anulável, a configuração de mocks por argumentos específicos, a conversão numérica entre enums e a validação de seus membros.

A principal ressalva é que validar o pertencimento ao enum não equivale a verificar o valor original. As assertions unitárias de igualdade são mais fortes em relação à fidelidade dos dados, enquanto o teste HTTP exercita as camadas em conjunto.

O professor confirma 64 testes aprovados e deixa a organização das múltiplas identidades da factory para a aula seguinte.

## Referências e continuidade

- [Aula 58 — DateTime.Compare e Enum.IsDefined](58_Validacao_de_Request_String_IsNullOrWhiteSpace_DateTime_Compare_e_Enum_IsDefined.md)
- [Aula 87 — Expense e PaymentType em Domain](87_Entidade_Expense_Domain_Entities_e_enum_PaymentType.md)
- [Aula 111 — Consulta individual por ID](111_Endpoint_GET_Despesa_por_ID_FirstOrDefaultAsync_Nullable_e_AutoMapper.md)
- [Aula 112 — NotFoundException](112_NotFoundException_Validacao_Null_Heranca_Pattern_Matching_HTTP_404.md)
- [Aula 177 — ThrowAsync](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md)
- [Aula 194 — Filtro de proprietário](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md)
- [Aula 195 — Roles](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md)
- [Aula 199 — ExpenseBuilder, DoGet e seeding](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md)
- [Microsoft Learn — Tipos enum em C#](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/builtin-types/enum)
- [Microsoft Learn — Enum.IsDefined](https://learn.microsoft.com/pt-br/dotnet/api/system.enum.isdefined)
- [Microsoft Learn — Tipos de referência anuláveis](https://learn.microsoft.com/pt-br/dotnet/csharp/nullable-references)
- [Microsoft Learn — JsonElement](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement)
- [FluentAssertions — Dates & Times](https://fluentassertions.com/datetimespans/)
- [FluentAssertions — Exceptions](https://fluentassertions.com/exceptions/)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart)

As referências fundamentam os complementos técnicos. O escopo, as alterações e os resultados atribuídos ao professor são delimitados pela transcrição.
