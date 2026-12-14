# Aula 199 — Testes de listagem de despesas: ExpenseBuilder, Collection, uint, pós-incremento, OnlyContain e DoGet

> **Objetivo:** testar a recuperação de todas as despesas do usuário autenticado, preparar coleções de entidades fictícias com Bogus, configurar o repositório de leitura com Moq, verificar propriedades de todos os itens com FluentAssertions e ampliar a infraestrutura HTTP de testes com DoGet e seeding de despesas.
>
> **Pré-requisitos:** [Aula 77 — Bogus e builders](77_Integracao_do_Bogus_Builder_estatico_e_dados_aleatorios_nos_testes.md), [Aula 109 — Listagem e DTOs](109_Endpoint_GET_Todas_Despesas_ToListAsync_AutoMapper_Lista_200_204.md), [Aula 179 — UserBuilder e fluent interface](179_Testes_Unitarios_DoLoginUseCase_GetUserByEmail_UserBuilder_Bogus_Return_This_Fluent_Interface.md), [Aula 190 — Factory e seeding](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md), [Aula 194 — Listagem por usuário](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md), [Aula 196 — Testes unitários de despesas](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md), [Aula 197 — JWT nos testes HTTP](197_Testes_de_Integracao_RegisterExpenseTest_JWT_IAccessTokenGenerator_GetToken_AuthenticationHeaderValue_Bearer_HTTP401_201_400.md) e [Aula 198 — CashFlowClassFixture](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, conferida diretamente no arquivo, 491 linhas, última fala iniciada em 16min55s. O professor apresenta um teste unitário Success, o ExpensesReadOnlyRepositoryBuilder, o ExpenseBuilder com Build e Collection, a atribuição de IDs com pós-incremento, o teste de integração Success, o novo DoGet e a divisão de StartDatabase em AddUsers e AddExpenses. Demonstra a aprovação dos dois testes individualmente.
>
> **Fidelidade:** nomes fonéticos são normalizados de acordo com as aulas anteriores. O nome GetAllExpensesUseCase segue a convenção da aula 194 (a narração atual não permite confirmar singular/plural no identificador). O nome GetAllExpensesTest, nomes de campos, assinaturas e métodos de faker não lidos integralmente são reconstruções. OnlyContain é a assertion correspondente à descrição de que todos os elementos devem satisfazer um predicado; a transcrição não pronuncia seu identificador literal. Os limites de Random.Decimal, a escolha de ProductName/ProductDescription, Date.Past e o tipo do contador de IDs são exemplos representativos, não valores observados no código visual. A quantidade padrão 2, count do tipo uint, normalização de zero para 1, ID fixo 1 em Build, incremento pós-fixado, UserId atribuído ao usuário e token obrigatório em DoGet são confirmados pela narração. A leitura de JSON segue o padrão da aula 186, sem confirmação literal de stream/string. O encerramento usa a palavra receitas, mas toda a aula trata de despesas. Os complementos sobre verificação exata dos dados, isolamento de contas, nulabilidade, overflow e headers são identificados separadamente. Nenhum código foi compilado ou executado independentemente. Não foi demonstrada nova execução da suíte completa.

## 1. Contexto: recuperar todas as despesas

A aula 194 adaptou a listagem para considerar o proprietário autenticado.

O método de leitura deixou de recuperar todas as linhas da tabela e passou a receber a entidade User:

```csharp
public async Task<List<Expense>> GetAll(User user)
{
    return await _dbContext.Expenses
        .AsNoTracking()
        .Where(expense => expense.UserId == user.Id)
        .ToListAsync();
}
```

A aula atual cria testes para o caso de uso e o endpoint que consomem essa operação.

O objetivo do negócio é listar as despesas acessíveis à identidade autenticada, não todas as despesas existentes no sistema.

## 2. Caso de uso que será testado

Reconstrução da implementação conhecida:

```csharp
public async Task<ResponseExpensesJson> Execute()
{
    var loggedUser = await _loggedUser.Get();

    var expenses = await _repository.GetAll(loggedUser);

    return new ResponseExpensesJson
    {
        Expenses = _mapper
            .Map<List<ResponseShortExpenseJson>>(expenses)
    };
}
```

Execute não recebe argumentos. A identidade é obtida internamente por ILoggedUser.

As dependências são:

| Dependência | Responsabilidade |
|---|---|
| IExpensesReadOnlyRepository | Recuperar despesas |
| IMapper | Mapear entidades para DTOs |
| ILoggedUser | Recuperar a conta autenticada |

Não há Unit of Work neste caso de uso de leitura.

## 3. DTO resumido e envelope da resposta

O contrato estudado na aula 109 utiliza dois DTOs.

```csharp
public class ResponseShortExpenseJson
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class ResponseExpensesJson
{
    public List<ResponseShortExpenseJson> Expenses { get; set; }
        = new();
}
```

Os inicializadores são representativos.

ResponseShortExpenseJson contém o resumo de uma despesa. ResponseExpensesJson contém a coleção.

JSON ilustrativo:

```json
{
  "expenses": [
    { "id": 1, "title": "Monitor", "amount": 500.00 },
    { "id": 2, "title": "Teclado", "amount": 120.00 }
  ]
}
```

Os valores acima são fictícios, não reproduzem os valores aleatórios do debugger.

O DTO não contém UserId. Isso é importante ao avaliar quais aspectos do isolamento podem ser comprovados pelas assertions da aula.

## 4. Por que o professor cria somente Success?

A implementação do caso de uso tem um fluxo direto, sem condição explícita de validação ou ramificação de negócio.

O professor considera suficiente um cenário de sucesso para percorrer suas linhas.

Isso evita inventar exceções ou duplicar verificações que não pertencem ao contrato apresentado.

**Precisão:** percorrer todas as linhas não significa verificar todas as propriedades relevantes do comportamento. Uma lista vazia, uma lista com itens a mais ou o mapeamento incorreto de valores podem merecer testes, dependendo do contrato.

A aula 109 já apresentou o comportamento HTTP 204 para uma listagem vazia. A gravação atual não testa esse cenário.

## 5. Organização dos testes

Estrutura lógica:

```text
UseCases.Test/
    Expenses/
        GetAll/
            GetAllExpensesUseCaseTest.cs

WebAPI.Test/
    Expenses/
        GetAll/
            GetAllExpensesTest.cs

CommonTestUtilities/
    ...
    ExpensesReadOnlyRepositoryBuilder
    ExpenseBuilder
    UserBuilder
    LoggedUserBuilder
    MapperBuilder
```

Os nomes exatos dos arquivos e subdiretórios das utilidades não são lidos integralmente. A organização GetAll é explicitamente narrada.

O teste unitário chama Execute diretamente. O de integração utiliza a rota HTTP.

## 6. Reutilizando as dependências anteriores

A aula 196 criou LoggedUserBuilder:

```csharp
var loggedUser = LoggedUserBuilder.Build(user);
```

Ele devolve um mock que retorna a entidade User informada quando Get é chamado.

MapperBuilder.Build fornece o AutoMapper real já configurado.

A novidade é o repositório de leitura. Diferentemente do repositório de escrita, sua operação precisa devolver uma lista que será utilizada na lógica do caso de uso.

| Dependência | Estratégia |
|---|---|
| ILoggedUser | Mock com retorno configurado |
| IExpensesReadOnlyRepository | Mock com retorno configurado |
| IMapper | Implementação real |

## 7. ExpensesReadOnlyRepositoryBuilder

Reconstrução da classe apresentada:

```csharp
using Moq;
// Importar os namespaces de User, Expense e do repositório.

public class ExpensesReadOnlyRepositoryBuilder
{
    private readonly Mock<IExpensesReadOnlyRepository> _repository;

    public ExpensesReadOnlyRepositoryBuilder()
    {
        _repository =
            new Mock<IExpensesReadOnlyRepository>();
    }

    public ExpensesReadOnlyRepositoryBuilder GetAll(
        User user,
        List<Expense> expenses)
    {
        _repository
            .Setup(repository => repository.GetAll(user))
            .ReturnsAsync(expenses);

        return this;
    }

    public IExpensesReadOnlyRepository Build()
    {
        return _repository.Object;
    }
}
```

O campo armazena o wrapper de configuração do Moq.

Build devolve o objeto que implementa a interface.

O nome GetAll no builder representa a configuração de um comportamento, não a execução de uma consulta ao banco.

## 8. Setup com argumento específico

```csharp
_repository
    .Setup(repository => repository.GetAll(user))
    .ReturnsAsync(expenses);
```

O retorno está associado à chamada configurada, incluindo o argumento user.

A escolha é diferente de:

```csharp
_repository
    .Setup(repository => repository.GetAll(It.IsAny<User>()))
    .ReturnsAsync(expenses);
```

It.IsAny aceita qualquer argumento compatível. O Setup específico torna o cenário sensível à identidade enviada.

No teste da aula, a mesma entidade fornecida ao mock de ILoggedUser é utilizada para configurar GetAll.

**Ressalva:** correspondência de argumento no Moq segue a semântica de igualdade aplicável. Para uma entidade de classe que não redefine igualdade, objetos distintos com o mesmo Id não são necessariamente equivalentes. Não confundir igualdade do objeto com igualdade de chave primária.

Um complemento para verificar a chave, quando esse for o contrato relevante, seria:

```csharp
.Setup(repository => repository.GetAll(
    It.Is<User>(u => u.Id == user.Id)))
```

Essa alternativa não foi utilizada pelo professor.

## 9. ReturnsAsync e a lista preparada

O contrato retorna Task<List<Expense>>.

ReturnsAsync configura o valor produzido pela operação aguardável.

A lista devolvida não vem do EF Core nem de um banco.

O mock devolve os dados fornecidos pelo Arrange. Portanto, esse teste não executa o predicado Where real de ExpensesRepository.

Isso distingue duas responsabilidades:

- Verificar se o caso de uso pede as despesas da identidade correta.
- Verificar se o repositório real restringe a consulta à identidade correta.

O teste unitário pode contribuir para a primeira. A segunda requer exercitar a implementação do repositório, diretamente ou por integração.

## 10. return this e interface fluente

```csharp
return this;
```

this referencia a instância atual do builder.

Como GetAll retorna ExpensesReadOnlyRepositoryBuilder, o consumidor pode continuar encadeando chamadas:

```csharp
var repository = new ExpensesReadOnlyRepositoryBuilder()
    .GetAll(user, expenses)
    .Build();
```

| Etapa | Resultado |
|---|---|
| new | Cria o builder e o Mock |
| GetAll | Configura um retorno e devolve o builder |
| Build | Devolve IExpensesReadOnlyRepository |

Não é obrigatório utilizar encadeamento. O comportamento é equivalente a criar a instância, chamar GetAll e depois Build em instruções separadas.

O mesmo padrão foi utilizado anteriormente no UserReadOnlyRepositoryBuilder.

## 11. CreateUseCase consolidado

```csharp
private GetAllExpensesUseCase CreateUseCase(
    User user,
    List<Expense> expenses)
{
    var repository =
        new ExpensesReadOnlyRepositoryBuilder()
            .GetAll(user, expenses)
            .Build();

    var mapper = MapperBuilder.Build();

    var loggedUser = LoggedUserBuilder.Build(user);

    return new GetAllExpensesUseCase(
        repository, mapper, loggedUser);
}
```

A ordem das dependências segue a sequência narrada; conferir a assinatura real do construtor.

O helper recebe dados e prepara a composição do caso de uso.

Cada teste pode fornecer uma lista diferente sem modificar o builder.

## 12. Por que criar ExpenseBuilder?

Os builders anteriores geravam usuários e DTOs de requisição.

Agora precisamos gerar entidades Expense completas, com identificador e proprietário.

| Request builder | ExpenseBuilder |
|---|---|
| Produz DTO de entrada HTTP | Produz entidade de domínio |
| Representa campos enviados pelo cliente | Representa dados já preparados para consulta ou seeding |
| Não precisa fornecer chave primária persistida | Gera ID e UserId fictícios |
| Usado em cadastro/atualização | Usado em testes de leitura e banco de teste |

O mesmo ExpenseBuilder será reutilizado tanto no teste unitário quanto na CustomWebApplicationFactory.

## 13. ExpenseBuilder.Build

Reconstrução representativa utilizando Bogus:

```csharp
using Bogus;
// Importar Expense, User e PaymentType.

public class ExpenseBuilder
{
    public static Expense Build(User user)
    {
        return new Faker<Expense>()
            .RuleFor(expense => expense.Id, _ => 1)
            .RuleFor(expense => expense.Title,
                faker => faker.Commerce.ProductName())
            .RuleFor(expense => expense.Description,
                faker => faker.Commerce.ProductDescription())
            .RuleFor(expense => expense.Date,
                faker => faker.Date.Past())
            .RuleFor(expense => expense.Amount,
                faker => faker.Random.Decimal(1, 1000))
            .RuleFor(expense => expense.PaymentType,
                faker => faker.PickRandom<PaymentType>())
            .RuleFor(expense => expense.UserId,
                _ => user.Id);
    }
}
```

Os nomes de propriedades seguem o modelo estudado. O tipo PaymentType representa o enum de pagamentos; conferir namespace e nome efetivo.

A conversão de Faker<T> para T é o padrão de uso de Bogus conhecido dos builders anteriores; alternativamente, Generate() torna explícita a produção da entidade.

Os métodos concretos de título, descrição, data e limites 1 e 1000 são exemplos compatíveis com a explicação, não reprodução literal.

A narração confirma:

- ID fixado em 1.
- Título, descrição, data, valor e tipo de pagamento preenchidos.
- Seleção aleatória de enum com PickRandom.
- UserId recebe user.Id.

## 14. Faker<T> e RuleFor

RuleFor associa uma propriedade do objeto a uma regra de geração.

```csharp
.RuleFor(expense => expense.Amount,
    faker => faker.Random.Decimal(1, 1000))
```

A primeira lambda identifica a propriedade.

A segunda define como obter seu valor.

O objeto faker fornece datasets de nomes, comércio, datas, números e outros valores.

No exemplo de Amount, a escolha de um intervalo positivo é coerente com a assertion de valor maior que zero.

Gerar dados fictícios não significa que todas as regras de negócio sejam automaticamente satisfeitas. O builder precisa preservar as precondições relevantes do teste.

## 15. PickRandom e enum

```csharp
faker.PickRandom<PaymentType>()
```

O propósito é selecionar aleatoriamente um valor definido pelo enum de tipos de pagamento.

O enum representa um conjunto de constantes nomeadas.

Não é necessário escrever manualmente um tipo diferente em cada geração.

**Complemento:** se o enum contiver um valor especial, como Unknown ou combinações que não sejam permitidas pelas regras de negócio, a geração deve restringir os valores ao conjunto válido. A transcrição não descreve uma restrição adicional neste builder.

## 16. O que significa o underscore em uma lambda?

O professor utiliza:

```csharp
.RuleFor(expense => expense.UserId,
    _ => user.Id)
```

O parâmetro da segunda lambda não é necessário, pois o valor vem do argumento user recebido por Build.

A convenção _ comunica ao leitor que o parâmetro não será utilizado.

**Precisão de C#:** quando uma lambda tem apenas um parâmetro chamado _, ele continua sendo um identificador comum por compatibilidade histórica. A linguagem permite parâmetros discard propriamente ditos quando existem múltiplos parâmetros chamados _.

```csharp
// Identificador comum, intencionalmente não utilizado.
Func<int, int> single = _ => 42;

// Parâmetros descarte de lambda (C# 9+).
Func<int, int, int> multiple = (_, _) => 42;
```

Portanto, não se deve afirmar que todo underscore é necessariamente um descarte sintático. O contexto determina seu significado.

O código do professor é adequado para sinalizar que não precisa do faker nessa regra.

## 17. Captura de variável e closure

Na expressão:

```csharp
_ => user.Id
```

user não é um parâmetro dessa lambda. Ele pertence ao método Build externo.

A lambda captura a referência necessária para acessar user.Id quando a regra for executada.

Esse mecanismo é conhecido como closure.

A entidade Expense gerada recebe o valor numérico do ID, não uma nova referência de User por meio dessa propriedade.

O professor não configura explicitamente uma propriedade de navegação User nessa explicação. Não se deve inferir que ela tenha sido preenchida.

## 18. Build com ID fixo versus Collection

Build sempre atribui ID 1.

Isso é suficiente para criar uma entidade isolada em determinado cenário.

Entretanto, chamar Build duas vezes produzirá inicialmente duas despesas com a mesma chave.

```csharp
var first = ExpenseBuilder.Build(user);
var second = ExpenseBuilder.Build(user);

// Ambas começam com Id = 1.
```

Uma coleção destinada a representar despesas distintas precisa atribuir identificadores diferentes.

A função Collection reutiliza Build e substitui o ID em cada iteração.

## 19. Collection e o parâmetro opcional

O professor define count com valor padrão 2:

```csharp
public static List<Expense> Collection(
    User user, uint count = 2)
```

Exemplos:

```csharp
var defaults = ExpenseBuilder.Collection(user);
var five = ExpenseBuilder.Collection(user, count: 5);
```

| Argumento | Quantidade pretendida |
|---|---:|
| Omitido | 2 |
| 1 | 1 |
| 5 | 5 |
| 0 | 1, após normalização |

A escolha permite que os testes comuns sejam concisos, mas continuem capazes de solicitar coleções maiores.

## 20. uint: inteiro sem sinal

uint é o alias de System.UInt32, inteiro de 32 bits sem sinal.

| Tipo | Mínimo | Máximo |
|---|---:|---:|
| int | -2.147.483.648 | 2.147.483.647 |
| uint | 0 | 4.294.967.295 |

Ao receber uint, o parâmetro não representa números negativos.

```csharp
uint count = 2;

// uint invalid = -1; // Não compila.
```

Isso não significa que qualquer valor uint seja uma quantidade segura de elementos. Uma coleção enorme pode consumir memória excessiva.

Conversões explícitas de tipos com sinal também exigem cuidado: dependendo do contexto checked ou unchecked, podem falhar ou produzir um valor sem sinal diferente do pretendido.

O curso utiliza valores pequenos e não acrescenta limite máximo à função.

## 21. Normalizando count igual a zero

```csharp
if (count == 0)
    count = 1;
```

O professor garante que Collection produza pelo menos uma despesa.

Trata-se de uma regra do builder, não de uma limitação de List<T>.

Uma lista vazia é perfeitamente válida no .NET e pode representar uma conta que ainda não possui despesas.

Se um teste precisar desse cenário, deve preparar explicitamente:

```csharp
var expenses = new List<Expense>();
```

ou utilizar outro builder que permita zero.

Chamar Collection(user, 0) na implementação da aula não é uma forma de criar uma lista vazia.

## 22. Implementação consolidada de Collection

```csharp
public static List<Expense> Collection(
    User user,
    uint count = 2)
{
    if (count == 0)
        count = 1;

    var expenses = new List<Expense>();

    long expenseId = 1;

    for (uint i = 0; i < count; i++)
    {
        var expense = Build(user);

        expense.Id = expenseId++;

        expenses.Add(expense);
    }

    return expenses;
}
```

A escolha de long para o identificador segue o modelo de Expense das aulas anteriores. O tipo da variável de iteração não foi confirmado literalmente; uint foi adotado para combinar com count.

O laço gera exatamente count entidades depois da normalização, desde que a execução conclua sem falhas.

O builder não consulta o banco nem reserva chaves de forma global.

## 23. Entendendo o laço for

```csharp
for (uint i = 0; i < count; i++)
```

A estrutura contém inicialização, condição e incremento.

Para count = 2:

| Iteração | i antes do corpo | Condição i < 2 |
|---|---:|---|
| Primeira | 0 | true |
| Segunda | 1 | true |
| Verificação final | 2 | false |

O corpo executa duas vezes.

O i controla o número de iterações. expenseId controla o identificador que será atribuído às entidades.

São variáveis com responsabilidades distintas.

## 24. Pós-incremento: expenseId++

```csharp
expense.Id = expenseId++;
```

O operador pós-fixado incrementa a variável, mas o valor produzido pela expressão é o valor anterior ao incremento.

```csharp
long expenseId = 1;

long firstId = expenseId++;

// firstId = 1
// expenseId = 2
```

Assim, a primeira entidade recebe 1 e o contador passa para 2. A segunda entidade recebe 2 e o contador passa para 3.

**Precisão:** dizer que a atribuição externa sempre ocorre antes da atualização da variável é uma simplificação. A semântica garantida é que a expressão pós-fixada produz o valor antigo, enquanto a variável é incrementada durante sua avaliação. Em uma atribuição a propriedade com setter, não se deve inferir que o setter seja chamado antes do incremento. Para o contador local e a propriedade simples da aula, o resultado observado é o explicado pelo professor.

## 25. Pré-incremento versus pós-incremento

```csharp
long a = 1;
long first = a++; // first = 1, a = 2

long b = 1;
long second = ++b; // second = 2, b = 2
```

| Operação | Valor da expressão | Variável depois |
|---|---:|---:|
| x++ (x começa em 1) | 1 | 2 |
| ++x (x começa em 1) | 2 | 2 |

Se Collection utilizasse ++expenseId com contador inicial 1, os IDs gerados começariam em 2.

Como instrução isolada, i++ e ++i produzem o mesmo efeito de incremento para o inteiro comum do laço, pois o resultado da expressão é descartado.

O pós-incremento também pode ser expresso de forma mais explícita, para uma propriedade simples:

```csharp
var currentId = expenseId;
expenseId++;
expense.Id = currentId;
```

## 26. Resultado de Collection(user)

Considerando user.Id = 1, count omitido:

| Iteração | ID produzido por Build | ID atribuído | expenseId depois | UserId |
|---|---:|---:|---:|---:|
| 1 | 1 | 1 | 2 | 1 |
| 2 | 1 | 2 | 3 | 1 |

Os demais atributos são gerados aleatoriamente.

A coleção contém dois itens com chaves distintas, mas o mesmo proprietário.

A unicidade dos IDs é local à chamada. Duas chamadas Collection diferentes podem reutilizar os mesmos IDs.

Para persistir várias coleções no mesmo contexto, é preciso considerar a estratégia de geração de chaves e evitar colisões.

## 27. Teste unitário Success

Reconstrução das assertions descritas:

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var loggedUser = UserBuilder.Build();

    var expenses = ExpenseBuilder.Collection(loggedUser);

    var useCase = CreateUseCase(loggedUser, expenses);

    // Act
    var result = await useCase.Execute();

    // Assert
    result.Should().NotBeNull();

    result.Expenses.Should()
        .NotBeNullOrEmpty()
        .And.OnlyContain(expense =>
            expense.Id > 0 &&
            !string.IsNullOrEmpty(expense.Title) &&
            expense.Amount > 0);
}
```

A transcrição confirma a existência do objeto, da coleção e das três condições aplicadas a cada item. O identificador OnlyContain é a reconstrução compatível com essa descrição e com a API de FluentAssertions; a forma exata do predicado não foi lida integralmente.

O teste prepara duas despesas por padrão, não passa request para Execute e utiliza a lista devolvida pelo mock.

## 28. NotBeNullOrEmpty e And

```csharp
result.Expenses.Should().NotBeNullOrEmpty()
```

A assertion verifica a existência da coleção e a presença de pelo menos um item.

And permite continuar a cadeia de assertions sobre o mesmo objeto.

```csharp
.And.OnlyContain(...)
```

Isso não é o operador lógico &&. And pertence à interface fluente da biblioteca de assertions.

Já && dentro do predicado é o E lógico de C#.

## 29. OnlyContain: todos os elementos devem satisfazer o predicado

```csharp
expenses.Should().OnlyContain(expense =>
    expense.Id > 0 &&
    !string.IsNullOrEmpty(expense.Title) &&
    expense.Amount > 0);
```

As três condições são aplicadas a cada item.

| Id | Title | Amount | Satisfaz? |
|---:|---|---:|---|
| 1 | Monitor | 500 | Sim |
| 2 | Teclado | 120 | Sim |
| 0 | Mouse | 50 | Não |
| 3 | "" | 75 | Não |
| 4 | Cabo | 0 | Não |

Exemplos ilustrativos. Se qualquer elemento violar a condição, a assertion não é satisfeita.

OnlyContain não filtra nem modifica a coleção. Ele verifica seu conteúdo.

A verificação explícita de não vazio torna a intenção do cenário inequívoca, independentemente de particularidades de versões da biblioteca e da lógica de quantificação sobre conjuntos vazios.

## 30. Contain, OnlyContain e HaveCount

| Assertion | Pergunta |
|---|---|
| Contain(predicate) | Existe ao menos um elemento correspondente? |
| OnlyContain(predicate) | Todos os elementos satisfazem o predicado? |
| HaveCount(n) | A quantidade de elementos é exatamente n? |
| NotBeNullOrEmpty() | A coleção existe e possui elementos? |

Exemplo complementar:

```csharp
var values = new[] { 1, 2, -3 };

values.Should().Contain(value => value > 0);

// Esta assertion falharia:
values.Should().OnlyContain(value => value > 0);
```

A coleção contém números positivos, mas não contém exclusivamente números positivos.

Não confundir OnlyContain com o método LINQ Where, que constrói uma sequência filtrada.

## 31. IsNullOrEmpty versus IsNullOrWhiteSpace

A condição reconstruída utiliza:

```csharp
!string.IsNullOrEmpty(expense.Title)
```

Ela rejeita null e string vazia, mas aceita uma string composta somente por espaços.

Se a regra de negócio exigir um título efetivamente preenchido, uma verificação complementar seria:

```csharp
!string.IsNullOrWhiteSpace(expense.Title)
```

A transcrição descreve apenas não nulo ou vazio.

Não se deve atribuir ao teste original uma validação mais forte do que a relatada.

## 32. Resultado observado no teste unitário

No debugger, o professor observa:

- Usuária fictícia gerada por UserBuilder.
- Duas despesas geradas por Collection.
- UserId igual a 1 nos itens.
- IDs 1 e 2.
- Repositório mock devolvendo as duas despesas.
- AutoMapper produzindo o DTO de resposta.
- Objeto não nulo, coleção não vazia e predicado satisfeito.

O cenário Success termina aprovado.

O professor não apresenta valores completos das despesas nem mede cobertura.

## 33. Limite das assertions: validade não é equivalência

O teste comprova que a coleção contém itens com propriedades que satisfazem condições gerais.

Não exige explicitamente que a lista de saída contenha exatamente as duas despesas geradas, nem que os valores correspondam à lista de entrada.

Um caso de uso incorreto que retornasse somente uma despesa válida poderia satisfazer essas assertions.

Complementos possíveis:

```csharp
result.Expenses.Should().HaveCount(expenses.Count);

result.Expenses
    .Select(e => (e.Id, e.Title, e.Amount))
    .Should()
    .BeEquivalentTo(
        expenses.Select(e => (e.Id, e.Title, e.Amount)));
```

A equivalência de projeções verifica os campos que constituem o contrato do DTO, sem exigir propriedades de domínio que não pertencem à resposta.

Quando a ordem fizer parte do contrato, deve ser verificada explicitamente com uma comparação sensível à ordem.

Esses exemplos são propostas adicionais, não código narrado.

## 34. Limite do mock: não executa o filtro real

O Setup específico contribui para garantir que a chamada ao repositório seja compatível com a entidade autenticada, mas não executa a implementação de GetAll do EF Core.

O mock recebe uma lista já preparada e a devolve.

Se essa lista contiver uma despesa de outro usuário por erro de preparação, o mock não a filtrará automaticamente.

Um teste complementar poderia verificar a interação com o argumento esperado usando Verify e It.Is<User>, preservando o wrapper Mock<T>.

Para comprovar a filtragem real, é necessário exercitar o repositório com dados de proprietários diferentes.

## 35. Teste de integração: classe GetAllExpensesTest

O segundo teste é criado no projeto WebAPI.Test, na pasta Expenses/GetAll.

A classe reutiliza a infraestrutura da aula 198:

```csharp
public class GetAllExpensesTest : CashFlowClassFixture
{
    private const string METHOD = "api/expenses";

    private readonly string _token;

    public GetAllExpensesTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.GetToken();
    }

    // Success
}
```

O nome da classe e o identificador da constante são representativos.

A chamada ao construtor de base cria HttpClient. O getter disponibiliza a credencial preparada pela factory.

Não é necessário repetir a configuração de HttpClient em cada classe.

## 36. Ampliando CashFlowClassFixture: DoGet

O professor cria um método protegido:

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

A grafia de ChangeRequestCulture segue a reconstrução da aula 198. Os nomes dos parâmetros e o valor padrão en preservam a convenção anterior.

DoGet reutiliza os helpers privados da própria classe base.

Diferentemente de DoPost, não recebe um DTO de corpo.

GetAsync envia uma requisição GET e devolve a resposta HTTP.

## 37. GET versus POST nesta infraestrutura

| Aspecto | DoGet | DoPost |
|---|---|---|
| Verbo HTTP | GET | POST |
| URI | Obrigatória | Obrigatória |
| DTO de corpo | Não recebe | Recebe object |
| Token | Obrigatório na assinatura | Opcional |
| Cultura | Opcional | Opcional |
| Retorno | Task<HttpResponseMessage> | Task<HttpResponseMessage> |

A ausência de body no GET corresponde à prática normal de consulta e ao contrato do endpoint.

Não é uma proibição sintática absoluta de toda mensagem HTTP GET conter conteúdo. A semântica de conteúdo em GET não é genericamente definida, e não deve ser utilizado nesse endpoint sem um contrato explícito que o suporte.

Filtros de consulta podem ser representados por parâmetros de rota ou query string, quando previstos pela API.

## 38. Por que token é obrigatório em DoGet?

Na assinatura:

```csharp
string token
```

não existe valor padrão.

O consumidor precisa informar um argumento para chamar o método.

O professor escolhe essa regra porque os endpoints GET do CashFlow considerados nessa etapa exigem autenticação.

Não é uma regra universal de APIs REST. Outros projetos podem oferecer consultas públicas.

**Atenção:** argumento obrigatório não significa token válido. É possível fornecer uma string vazia, uma credencial inválida ou, dependendo da análise de nulabilidade, uma referência nula. A validação real continua ocorrendo no pipeline da aplicação.

Também não resolve o risco de Authorization residual da aula 198: se AuthorizeRequest retornar sem limpar o header, o cliente pode conservar uma credencial anterior. O código da aula não altera esse helper.

## 39. Teste HTTP Success

Reconstrução:

```csharp
[Fact]
public async Task Success()
{
    using var result = await DoGet(
        requestUri: METHOD,
        token: _token);

    result.StatusCode.Should()
        .Be(HttpStatusCode.OK);

    using var body = await result.Content
        .ReadAsStreamAsync();

    using var response =
        await JsonDocument.ParseAsync(body);

    var expenses = response.RootElement
        .GetProperty("expenses")
        .EnumerateArray();

    expenses.Should().NotBeNullOrEmpty();
}
```

O professor confirma o status 200, o acesso à propriedade expenses e a assertion de não vazio.

A forma de leitura via stream e os using são reconstrução e complemento de descarte adequado, conforme a aula 186.

O token permite que o endpoint recupere o usuário previamente preparado. A cultura não é fornecida explicitamente porque o helper possui o padrão inglês.

## 40. JSON expenses, camelCase e EnumerateArray

A propriedade C# é Expenses. Na resposta HTTP configurada no projeto, a convenção JSON é camelCase, resultando em expenses.

```csharp
response.RootElement.GetProperty("expenses")
```

GetProperty procura o nome exato. Uma propriedade ausente provoca exceção.

EnumerateArray disponibiliza a enumeração dos elementos do array JSON.

Seu resultado é JsonElement.ArrayEnumerator, uma struct que implementa interfaces de enumeração de JsonElement. Não é uma List<Expense>, nem uma coleção de DTOs desserializada.

A assertion de não vazio é útil para verificar que existe conteúdo. O aspecto de null é genérico da assertion de coleção; um JSON explicitamente null não se torna uma enumeração nula, pois EnumerateArray falha se o elemento não for um array.

O JsonDocument precisa permanecer válido enquanto seus elementos forem acessados.

## 41. Por que o banco de teste precisa de despesas?

Nas aulas anteriores, StartDatabase inseria apenas o usuário necessário ao login e à identificação da conta.

Agora o GET deve retornar pelo menos uma despesa.

O teste não deve depender de executar RegisterExpenseTest antes dele.

A factory precisa preparar explicitamente o estado necessário:

```text
Usuário fictício
    |
    +-- User.Id = 1
    |
    +-- Expense.UserId = 1
          Expense.Id = 1
```

Como o JWT é gerado para esse usuário, a consulta filtrada consegue localizar a despesa.

A inserção da despesa no seeding mantém o cenário independente de uma requisição POST de outro teste.

## 42. Refatorando StartDatabase

O professor separa a criação do usuário e da despesa:

```csharp
private void StartDatabase(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor)
{
    AddUsers(dbContext, passwordEncryptor);

    AddExpenses(dbContext);

    dbContext.SaveChanges();
}
```

A divisão organiza o seeding de entidades diferentes.

A narração confirma que o código anterior de usuário foi recortado para AddUsers, que AddExpenses é novo e que SaveChanges ocorre ao final de StartDatabase.

Os argumentos dos métodos auxiliares são reconstruídos para refletir as dependências que precisam utilizar.

## 43. AddUsers: preservando o comportamento anterior

Reconstrução baseada nas aulas 190 e 197:

```csharp
private void AddUsers(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor)
{
    _user = UserBuilder.Build();

    _password = _user.Password;

    _user.Password =
        passwordEncryptor.Encrypt(_password);

    dbContext.Users.Add(_user);
}
```

O código mantém a senha fictícia original disponível ao teste de login e armazena o hash gerado pelo serviço real.

O nome Encrypt é o contrato do curso; BCrypt produz hash de senha, não criptografia reversível.

A responsabilidade de SaveChanges é deslocada para o fim de StartDatabase.

O JWT continua sendo gerado para _user conforme a aula 197. A aula atual não demonstra alteração do gerador ou dos getters.

## 44. AddExpenses: uma entidade é suficiente para o cenário

```csharp
private void AddExpenses(CashFlowDbContext dbContext)
{
    var expense = ExpenseBuilder.Build(_user);

    dbContext.Expenses.Add(expense);
}
```

O professor utiliza Build em vez de Collection porque o teste de integração exige apenas que exista ao menos uma despesa.

A associação é preparada por ExpenseBuilder:

```csharp
.RuleFor(expense => expense.UserId,
    _ => user.Id)
```

O ID da despesa gerada é 1.

O usuário precisa ser criado antes da despesa para que _user esteja disponível. Como UserBuilder já atribui ID conhecido, ambas as entidades podem ser adicionadas antes da chamada única de SaveChanges nesse cenário.

Em um modelo com chaves geradas apenas durante persistência ou com relacionamentos diferentes, seria necessário avaliar a estratégia de associação.

## 45. SaveChanges e o ciclo de vida do seeding

```text
StartDatabase
    -> AddUsers
    -> AddExpenses
    -> SaveChanges
    -> token da conta (fluxo da aula 197)
```

Add prepara as entidades para persistência no contexto. SaveChanges confirma as alterações no provedor de teste.

O banco utilizado continua sendo o EF Core InMemory da factory.

Isso não equivale à execução de SQL ou à comprovação de constraints do MySQL.

A fixture compartilhada por classe e a configuração do banco determinam a duração desses dados. Não assumir que StartDatabase roda antes de cada método de teste.

A introdução de despesas no seeding comum pode influenciar testes futuros que esperem uma lista vazia, IDs específicos ou quantidades exatas. O arranjo deve declarar suas precondições.

A gravação atual não apresenta execução da suíte completa depois desse ajuste.

## 46. Resultado observado no teste de integração

O professor executa o teste em debug:

| Etapa | Resultado |
|---|---|
| DoGet com token | Requisição enviada |
| Status HTTP | 200 OK |
| RootElement.GetProperty("expenses") | Propriedade localizada |
| EnumerateArray | Array obtido |
| Assertion de coleção não vazia | Aprovada |

O teste é relatado como aprovado.

A factory prepara uma despesa, mas a assertion HTTP não exige exatamente um item. Não se deve confundir a quantidade inicial preparada com uma quantidade verificada na resposta.

## 47. Complemento: teste de isolamento entre proprietários

Para comprovar que a listagem não retorna despesas alheias, seria necessário preparar pelo menos duas contas e despesas distinguíveis:

| Despesa | Proprietário | Esperado ao autenticar a conta A |
|---|---|---|
| ID 10, título A | Conta A | Retornada |
| ID 20, título B | Conta B | Excluída |

Exemplo de assertion conceitual:

```csharp
var ids = response.RootElement
    .GetProperty("expenses")
    .EnumerateArray()
    .Select(element =>
        element.GetProperty("id").GetInt64())
    .ToArray();

ids.Should().BeEquivalentTo(
    new long[] { 10 });
```

Esse exemplo pressupõe que o banco do cenário contenha exatamente a despesa acessível de ID 10 e que a identidade A esteja autenticada.

A comparação do conjunto esperado detectaria tanto registros indevidos quanto ausência do registro correto.

Não basta verificar que ID 10 está presente, porque ID 20 ainda poderia vazar.

O professor não prepara duas contas ou escreve esse teste nesta aula.

## 48. Complemento: conta sem despesas

O contrato HTTP anterior da aula 109 retorna 204 No Content para a listagem vazia.

Um teste unitário complementar pode fornecer uma lista vazia ao CreateUseCase e verificar que a coleção do DTO está vazia:

```csharp
var user = UserBuilder.Build();

var useCase = CreateUseCase(
    user, new List<Expense>());

var result = await useCase.Execute();

result.Expenses.Should().BeEmpty();
```

Um teste HTTP de 204 deve preparar uma identidade sem despesas e verificar o status, sem tentar interpretar um corpo JSON que não existe.

Não utilizar Collection(user, count: 0), porque esse builder normaliza zero para 1.

Esses casos não foram executados pelo professor.

## 49. O que os dois testes comprovam?

| Comportamento | Unitário | Integração |
|---|---|---|
| Recuperar um resultado não nulo | Sim | Corpo examinado |
| Coleção possui itens | Sim | Sim |
| Todo item possui ID, título e valor conforme predicado | Sim | Não explicitamente |
| Correspondência exata com a coleção de entrada | Não | Não |
| Autenticação JWT real | Não | Exercitada |
| Consulta real no provedor InMemory | Não | Exercitada |
| Exclusão de despesas de outra conta | Não demonstrada | Não demonstrada |
| Listagem vazia | Não | Não |
| Restrições do MySQL | Não | Não |

A aprovação confirma os comportamentos cobertos pelas assertions, não a segurança completa da listagem.

São dois novos testes demonstrados individualmente. A última contagem global conhecida é 55 testes aprovados na aula 198. Embora a adição de dois métodos sugira um total de 57 se nada mais tiver mudado, a aula 199 não confirma esse total nem reexecuta toda a suíte.

## 50. Exercícios de revisão

1. Quais são as três dependências do caso de uso de listagem?
2. Por que Execute não recebe UserId?
3. Qual a finalidade de ExpensesReadOnlyRepositoryBuilder?
4. Qual a diferença entre Setup com user específico e It.IsAny<User>()?
5. Por que o builder utiliza return this?
6. Qual a diferença entre um request builder e ExpenseBuilder?
7. Por que Build recebe User?
8. O que PickRandom<PaymentType>() pretende fazer?
9. Um único parâmetro _ em uma lambda é sempre um discard?
10. O que é captura de variável?
11. Qual é o valor padrão de count?
12. Qual a diferença entre int e uint?
13. Qual o resultado de Collection(user, 0)?
14. Por que os IDs de Build são substituídos na coleção?
15. Qual a diferença entre expenseId++ e ++expenseId?
16. Qual a diferença entre Contain e OnlyContain?
17. NotBeNullOrEmpty comprova quantidade exata?
18. Quais são as três condições da assertion de cada item?
19. Qual a finalidade de DoGet?
20. Por que token é obrigatório em DoGet, mas opcional em DoPost?
21. Um parâmetro token obrigatório garante autenticação válida?
22. Por que GetProperty utiliza expenses em camelCase?
23. Qual é o tipo produzido por EnumerateArray?
24. Por que o seeding agora precisa de uma despesa?
25. Qual a diferença entre AddUsers, AddExpenses e SaveChanges?
26. Por que o teste de integração não deve depender de um teste de cadastro executado anteriormente?
27. Como comprovar que a listagem não retorna recursos de outra conta?
28. A suíte completa foi executada nesta aula?

## 51. Mapa mental e conclusão

```text
Listagem de despesas
  |
  +-- Teste unitário
  |     +-- UserBuilder
  |     +-- ExpenseBuilder.Collection(user, count = 2)
  |     |     +-- uint / zero -> 1
  |     |     +-- Build(user)
  |     |     +-- UserId = user.Id
  |     |     +-- Id = expenseId++
  |     +-- ExpensesReadOnlyRepositoryBuilder
  |     |     +-- Setup(GetAll(user))
  |     |     +-- ReturnsAsync(expenses)
  |     |     +-- return this / Build()
  |     +-- LoggedUserBuilder + MapperBuilder
  |     +-- Execute()
  |     +-- NotBeNull / NotBeNullOrEmpty / OnlyContain
  |
  +-- Teste de integração
  |     +-- CashFlowClassFixture
  |     +-- DoGet(uri, token, culture = "en")
  |     +-- JWT real / HTTP 200
  |     +-- JSON expenses / EnumerateArray
  |     +-- NotBeNullOrEmpty
  |
  +-- Seeding
  |     +-- AddUsers
  |     +-- AddExpenses -> Build(_user)
  |     +-- SaveChanges
  |
  +-- Resultados
        +-- Success unitário: aprovado
        +-- Success HTTP: aprovado
        +-- suíte completa: não reexecutada na gravação
```

A aula reutiliza a metodologia anterior e acrescenta duas utilidades importantes: um builder de entidades capaz de gerar coleções e um mock configurável do repositório de leitura.

Os conceitos de linguagem mais relevantes são parâmetros opcionais, uint, lambda com parâmetro não utilizado, captura de variável e pós-incremento.

A infraestrutura HTTP evolui para GET com token obrigatório, e o banco de teste passa a possuir uma despesa da conta autenticada.

Os dois testes relatados foram aprovados. Assertions de equivalência e testes com múltiplos proprietários são complementos úteis para proteger o contrato de listagem contra regressões que as assertions atuais não detectariam.

## Referências e continuidade

- [Aula 109 — DTOs e HTTP 200/204](109_Endpoint_GET_Todas_Despesas_ToListAsync_AutoMapper_Lista_200_204.md)
- [Aula 179 — UserBuilder e fluent interface](179_Testes_Unitarios_DoLoginUseCase_GetUserByEmail_UserBuilder_Bogus_Return_This_Fluent_Interface.md)
- [Aula 190 — Seeding](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md)
- [Aula 194 — Filtro de propriedade](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md)
- [Aula 196 — LoggedUserBuilder](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md)
- [Aula 198 — Classe base dos testes HTTP](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md)
- [Bogus — documentação do projeto](https://github.com/bchavez/Bogus)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart)
- [FluentAssertions — Collections](https://fluentassertions.com/collections/)
- [Microsoft Learn — Tipos numéricos integrais](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/builtin-types/integral-numeric-types)
- [Microsoft Learn — Operadores aritméticos e incremento](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/arithmetic-operators)
- [Microsoft Learn — Lambdas](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/lambda-expressions)
- [Microsoft Learn — Discards](https://learn.microsoft.com/en-us/dotnet/csharp/discards)
- [Microsoft Learn — HttpClient.GetAsync](https://learn.microsoft.com/pt-br/dotnet/api/system.net.http.httpclient.getasync)
- [Microsoft Learn — Testes de integração ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests)

As referências externas fundamentam os complementos e as distinções técnicas. A descrição das implementações e dos resultados do professor está delimitada pela transcrição do aluno.
