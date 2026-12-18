# Aula 219 — Testes de tags das despesas no CashFlow

> **Objetivo**  
> Preparar requisições e despesas com tags usando Bogus, garantir que os dados das duas contas de teste permaneçam separados e verificar três comportamentos. O validator deve rejeitar um código inexistente, o caso de uso deve devolver as classificações corretas e o GET por ID deve entregar o array de tags no JSON.
>
> **Resultado demonstrado**  
> O professor acrescenta um teste ao `ExpenseValidatorTest` e mostra **124 testes aprovados em 124 executados**. Em seguida, melhora dois testes de sucesso já existentes do GET por ID e demonstra que ambos passam individualmente. A gravação termina sem uma nova execução completa após essas duas melhorias.
>
> **Fonte e escopo**  
> Transcrição de aproximadamente 20min43s. Os exemplos em C# reconstroem a narração e as aulas anteriores. Os aliases, os nomes auxiliares, a chave do recurso de mensagem e alguns detalhes de inicialização são ilustrativos. A assinatura de `Make` foi conferida no código público do Bogus. O experimento relacional da seção 12 foi executado separadamente em SQLite em memória. Os projetos C#, a API e a suíte do professor não foram executados de forma independente.

**Leituras relacionadas**

- [Aula 77 — Bogus, builders e criação de requisições válidas](77_Integracao_do_Bogus_Builder_estatico_e_dados_aleatorios_nos_testes.md)
- [Aula 80 — Contagem e mensagem dos erros de validação](80_Testes_de_erro_Validator_ContainSingle_Contain_e_ResourceErrorMessages.md)
- [Aula 199 — ExpenseBuilder e preparação das despesas](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md)
- [Aula 200 — Cenários de sucesso e ausência no GET por ID](200_Testes_GetExpenseById_Nullable_Moq_NotFoundException_Cast_Enums_GetExpenseId_DateTime_Enum_IsDefined.md)
- [Aula 204 — Dados de teste para membro e administrador](204_Preparacao_Testes_Relatorios_FilterByMonth_It_IsAny_DateOnly_Roles_Seeding_IDs_FromQuery_HTTP.md)
- [Aula 216 — Validação e cadastro das tags](216_Cadastro_Despesas_Tags_RequestExpenseJson_FluentValidation_ForEach_IsInEnum_AutoMapper_ForMember_MapFrom_Distinct_EF_Core_HTTP201.md)
- [Aula 217 — Carregamento das tags e mapeamento para o JSON](217_Recuperar_Despesa_Por_ID_Tags_ResponseExpenseJson_AutoMapper_Select_Include_ThenInclude_GetFullExpense_IQueryable_AsNoTracking.md)
- [Aula 218 — Substituição das tags ao atualizar uma despesa](218_Atualizar_Despesa_Tags_Clear_UpdateExpenseUseCase_PUT_AutoMapper_EF_Core_ChangeTracker_Orfaos_HTTP204.md)

## 1. Como um teste pode passar mesmo que as tags tenham desaparecido?

Imagine que alguém remova `Include(e => e.Tags)` do repositório de leitura. A API ainda encontra a despesa e pode devolver `200 OK` com ID, título, descrição, data, valor e forma de pagamento corretos. A única diferença visível é `"tags": []`.

Se os testes anteriores verificarem apenas os seis campos antigos, todos poderão passar. Há ainda um segundo problema. Se a despesa usada no teste já tiver sido criada sem tags, uma coleção vazia será o resultado correto daquele cenário.

Por isso, a primeira mudança desta aula acontece nos **dados de entrada dos testes**. Para provar que a aplicação recupera uma classificação, é preciso começar com uma despesa que realmente possua uma classificação conhecida ou verificável.

| O que pode falhar | Preparação necessária | Verificação que revela a falha |
|---|---|---|
| O validator olha apenas a primeira posição. | Uma tag válida seguida de uma inválida. | A requisição deve produzir um erro referente à tag inválida. |
| O mapa seleciona `Tag.Id` em vez de `Tag.Value`. | Uma ocorrência cujo ID difere do código. | Comparar as classificações devolvidas com os valores das entidades. |
| A leitura deixa de carregar as associações. | Uma despesa persistida com pelo menos uma tag. | Inspecionar o array `tags` devolvido pelo GET. |
| Os dados do administrador acabam vinculados ao membro. | Duas despesas de proprietários diferentes. | Conferir os vínculos e, em um teste adicional, os códigos por conta. |

## 2. Roteiro da gravação

| Trecho | Alteração | Pergunta para acompanhar |
|---|---|---|
| 00:00–01:53 | Nova regra no `RequestExpenseJsonBuilder` | Como gerar uma lista com quantidade controlada? |
| 01:53–04:29 | Função anônima e `PickRandom<T>()` | Quem cria cada elemento da lista? |
| 04:29–07:27 | Preparação da entidade em `ExpenseBuilder` | Por que é necessário instanciar uma classe? |
| 07:27–11:17 | Ajuste de `CustomWebApplicationFactory` | Por que corrigir `ExpenseId` e `Id` separadamente? |
| 11:17–12:56 | Renomeação do teste de validação | Qual validator é compartilhado pelo cadastro e pela edição? |
| 12:56–16:07 | Novo teste de tag inválida | Como o valor `1000` chega a uma variável de enum? |
| 16:07–16:33 | Execução da suíte | Em que momento aparecem os 124 testes aprovados? |
| 16:33–19:16 | Melhoria no teste unitário do GET por ID | Como comparar entidades de tag com enums do contrato? |
| 19:16–20:43 | Melhoria no teste de integração | O que o array não vazio comprova? |

## 3. Um nome, três tipos e quatro coleções

A palavra `Tag` aparece nos projetos de comunicação e domínio. As declarações abaixo dão nomes locais aos três tipos que acompanham os exemplos da aula.

```csharp
using CommunicationTag = CashFlow.Communication.Enums.Tag;
using DomainTag = CashFlow.Domain.Enums.Tag;
using TagEntity = CashFlow.Domain.Entities.Tag;
```

| Local | Elemento da coleção | Exemplo |
|---|---|---|
| `RequestExpenseJson.Tags` | `CommunicationTag` | Uma opção enviada pelo cliente. |
| `Expense.Tags` | `TagEntity` | Um objeto que identifica a ocorrência e sua despesa. |
| `expense.Tags.Select(tag => tag.Value)` | `DomainTag` | O código de classificação guardado em cada ocorrência. |
| `ResponseExpenseJson.Tags` | `CommunicationTag` | A classificação exposta ao consumidor da API. |

A última etapa da integração trabalha com outra representação. Depois da serialização, o teste HTTP observa um array JSON. As opções aparecem como números no contrato demonstrado.

```mermaid
flowchart TD
    A["ExpenseBuilder cria a despesa"] --> B["Expense.Tags contém entidades"]
    B --> C["Select extrai os valores do domínio"]
    C --> D["O mapa preenche os enums de comunicação"]
    D --> E["O GET serializa os códigos em tags"]
```

O teste unitário do caso de uso verifica o resultado até a etapa dos enums de comunicação. O teste de integração verifica a representação que chega ao cliente HTTP.

## 4. A regra nova do RequestExpenseJsonBuilder

O builder já preenchia dados básicos e sorteava um valor permitido de `PaymentType`. A diferença agora é que `Tags` recebe uma coleção. A expressão central da gravação pode ser escrita assim.

```csharp
.RuleFor(
    request => request.Tags,
    faker => faker.Make(1, () => faker.PickRandom<CommunicationTag>()))
```

Cada trecho responde a uma pergunta.

| Trecho | Significado |
|---|---|
| `request => request.Tags` | Qual propriedade do objeto o Bogus preencherá? |
| `faker => ...` | Como produzir a coleção atribuída a essa propriedade? |
| `Make(1, ...)` | Quantos elementos a coleção deve receber? |
| `() => ...` | Qual função produzirá cada elemento? |
| `PickRandom<CommunicationTag>()` | De qual enum sortear uma opção declarada? |

O número `1` de `Make(1, ...)` indica **quantidade**. Ele não fixa a classificação de código 1. A lista pode conter Saúde, Educação ou outra opção definida no enum. Na depuração do validator, o professor observa `Investment` como o valor sorteado.

### Detalhe de compatibilidade com o DTO

Na assinatura consultada do Bogus, `Make<T>(int count, Func<T> action)` declara retorno `IList<T>`. A reconstrução do DTO na aula 216 declara `List<Tag>`. Uma expressão cujo tipo estático é `IList<T>` não possui conversão implícita geral para `List<T>`.

Neste material, o builder consolidado usa `.ToList()` para compatibilidade com a propriedade concreta. Se a propriedade real for `IList<Tag>` ou `ICollection<Tag>`, a expressão direta é suficiente. A transcrição não identifica a versão instalada nem permite confirmar todas as declarações mostradas na tela.

## 5. Como a função anônima é executada

O professor contrasta um método nomeado com a função que fornece ao `Make`. A lambda interna não recebe parâmetros e devolve um elemento.

```csharp
var faker = new Bogus.Faker();

Func<CommunicationTag> generateTag =
    () => faker.PickRandom<CommunicationTag>();

var tags = faker.Make(1, generateTag);
```

`Func<CommunicationTag>` representa uma função sem argumentos cujo retorno é uma opção do enum. A variável `generateTag` armazena uma referência à função. O Bogus a chama para produzir os elementos.

### A mesma ideia com uma função local nomeada

```csharp
var faker = new Bogus.Faker();

CommunicationTag GenerateTag()
{
    return faker.PickRandom<CommunicationTag>();
}

var tags = faker.Make(1, GenerateTag);
```

Ao escrever `GenerateTag` sem parênteses como segundo argumento, fornecemos o método para chamadas posteriores. Escrever `GenerateTag()` executaria o método naquele instante e forneceria um único valor, incompatível com a função esperada por essa sobrecarga.

A lambda da aula usa o `faker` recebido pela expressão externa. Essa possibilidade de acessar uma variável do escopo externo é chamada de **captura**.

## 6. Quantidade de elementos e quantidade de valores distintos

Para entender o efeito do primeiro argumento, imagine uma implementação didática com um laço.

```csharp
static IList<T> MakeForStudy<T>(int count, Func<T> generate)
{
    var items = new List<T>();

    for (var i = 0; i < count; i++)
        items.Add(generate());

    return items;
}
```

O trecho ilustra a ideia para contagens não negativas. No código público consultado, a sobrecarga do Bogus usa uma sequência, uma seleção e a materialização em lista. A função fornecida é executada para cada item solicitado.

| Chamada | Execuções da função | Exemplo de resultado |
|---|---:|---|
| `Make(1, generateTag)` | 1 | `[8]` |
| `Make(3, generateTag)` | 3 | `[1, 8, 1]` |
| `Make(7, generateTag)` | 7 | `[7, 0, 1, 7, 8, 1, 0]` |

Os arrays são exemplos possíveis. Cada sorteio independente pode repetir uma opção anterior. `Make(7, ...)` produz sete elementos, mas pode produzir menos de sete opções distintas.

A escolha de um item permite que o cenário de sucesso exercite a coleção sem exigir coordenação de múltiplos IDs. Para testar repetições, o caminho mais previsível é atribuir valores deliberados, como `[7, 7]`, em um teste separado.

## 7. RequestExpenseJsonBuilder consolidado

O exemplo retoma o builder estudado na aula 77 e usa a nomenclatura atual do DTO. A mudança relevante está na última chamada a `RuleFor`.

```csharp
using System.Linq;
using Bogus;
using CashFlow.Communication.Requests;
using CommunicationPaymentType = CashFlow.Communication.Enums.PaymentType;
using CommunicationTag = CashFlow.Communication.Enums.Tag;

public class RequestExpenseJsonBuilder
{
    public static RequestExpenseJson Build()
    {
        return new Faker<RequestExpenseJson>()
            .RuleFor(r => r.Title,
                f => f.Commerce.ProductName())
            .RuleFor(r => r.Description,
                f => f.Commerce.ProductDescription())
            .RuleFor(r => r.Date,
                f => f.Date.Past())
            .RuleFor(r => r.Amount,
                f => f.Random.Decimal(1, 1000))
            .RuleFor(r => r.PaymentType,
                f => f.PickRandom<CommunicationPaymentType>())
            .RuleFor(r => r.Tags,
                f => f.Make(1, () => f.PickRandom<CommunicationTag>())
                      .ToList())
            .Generate();
    }
}
```

O builder cria um ponto de partida válido. Cada teste modifica apenas aquilo que deseja colocar à prova.

```csharp
var request = RequestExpenseJsonBuilder.Build();

request.Tags.Add((CommunicationTag)1000);
```

O uso de `Add` mantém a opção válida gerada pelo Bogus e acrescenta a inválida na segunda posição. Esse arranjo detecta um erro que escaparia de um teste com apenas um item inválido. Um validator que verificasse somente a primeira posição aceitaria a lista indevidamente.

## 8. ExpenseBuilder precisa criar uma entidade

O segundo builder produz `CashFlow.Domain.Entities.Expense`. A propriedade `Expense.Tags` é uma navegação de coleção. Cada elemento deve conter um objeto `CashFlow.Domain.Entities.Tag`.

```csharp
.RuleFor(
    expense => expense.Tags,
    faker => faker.Make(1, () => new TagEntity
    {
        Id = 1,
        Value = faker.PickRandom<DomainTag>(),
        ExpenseId = 1
    }))
```

Aqui a lambda devolve uma referência para uma instância nova. O sorteio ocorre **dentro da inicialização de `Value`**. A chamada `PickRandom<DomainTag>()` fornece a classificação, e `new TagEntity` cria a ocorrência que armazena essa classificação.

| Membro | Papel | Origem inicial no builder |
|---|---|---|
| `Tag.Id` | Chave primária da ocorrência de tag. | `1` como valor inicial. |
| `Tag.Value` | Opção de classificação da despesa. | Sorteio entre os membros do enum de domínio. |
| `Tag.ExpenseId` | Chave estrangeira que aponta para a despesa. | `1`, coerente com o ID inicial de `Expense`. |

Uma instância nova não implica uma chave primária nova. Duas chamadas a `new TagEntity { Id = 1 }` criam objetos diferentes em memória com o mesmo identificador lógico. A diferença se torna importante quando esses objetos chegam ao contexto do EF Core.

## 9. ExpenseBuilder consolidado

```csharp
using Bogus;
using CashFlow.Domain.Entities;
using DomainPaymentType = CashFlow.Domain.Enums.PaymentType;
using DomainTag = CashFlow.Domain.Enums.Tag;
using TagEntity = CashFlow.Domain.Entities.Tag;

public class ExpenseBuilder
{
    public static Expense Build(User user)
    {
        return new Faker<Expense>()
            .RuleFor(e => e.Id, _ => 1L)
            .RuleFor(e => e.UserId, _ => user.Id)
            .RuleFor(e => e.Title,
                f => f.Commerce.ProductName())
            .RuleFor(e => e.Description,
                f => f.Commerce.ProductDescription())
            .RuleFor(e => e.Date,
                f => f.Date.Past())
            .RuleFor(e => e.Amount,
                f => f.Random.Decimal(1, 1000))
            .RuleFor(e => e.PaymentType,
                f => f.PickRandom<DomainPaymentType>())
            .RuleFor(e => e.Tags,
                f => f.Make(1, () => new TagEntity
                {
                    Id = 1L,
                    Value = f.PickRandom<DomainTag>(),
                    ExpenseId = 1L
                }))
            .Generate();
    }
}
```

A assinatura acompanha a aula 199. A coleção de domínio foi declarada como `ICollection<Tag>` na aula 214. Como `IList<T>` estende `ICollection<T>`, o resultado de `Make` pode ser usado diretamente nesse caso.

O professor chega a experimentar outra quantidade durante a edição e volta para **uma tag por despesa**. A configuração final da factory depende dessa escolha. Para gerar mais de uma ocorrência por despesa, também será necessário mudar a estratégia de chaves da seção 13.

## 10. Por que o builder sozinho não resolve a preparação da API?

O mesmo `ExpenseBuilder` atende aos testes unitários e à preparação da base de testes de integração. Na aula 204, a factory passou a criar uma despesa para um membro do time e outra para um administrador.

Se as duas chamadas mantiverem os valores iniciais da tag e a factory alterar apenas o ID da despesa, o grafo de objetos ficará inconsistente antes de ser entregue ao contexto.

| Objeto preparado | `Expense.Id` | `Expense.UserId` | `Tag.Id` | `Tag.ExpenseId` |
|---|---:|---:|---:|---:|
| Despesa do membro | 1 | 1 | 1 | 1 |
| Despesa do administrador | 2 | 2 | 1 | 1 |

Há dois problemas independentes na segunda linha.

1. A tag está na coleção da despesa 2, mas o valor explícito de `ExpenseId` aponta para a despesa 1.
2. Duas instâncias diferentes de `Tag` receberam o mesmo `Id`.

**A chave estrangeira responde “de qual despesa é esta tag?”. A chave primária responde “qual ocorrência é esta?”.** Corrigir uma dessas perguntas ainda deixa a outra em aberto.

Uma classificação `Value = 8` pode estar presente nas duas despesas. É perfeitamente válido que tanto o membro quanto o administrador tenham gastos de Educação.

## 11. Ajuste de AddExpenses na CustomWebApplicationFactory

O professor já recebe `expenseId` na função de preparação. Ele acrescenta um parâmetro `long tagId` e percorre a coleção para ajustar os dois identificadores antes de adicionar a despesa ao contexto.

```csharp
private Expense AddExpenses(
    CashFlowDbContext dbContext,
    User user,
    long expenseId,
    long tagId)
{
    var expense = ExpenseBuilder.Build(user);
    expense.Id = expenseId;

    foreach (var tag in expense.Tags)
    {
        tag.ExpenseId = expenseId;
        tag.Id = tagId;
    }

    dbContext.Expenses.Add(expense);

    return expense;
}
```

### Chamadas para as duas contas

```csharp
var expenseTeamMember = AddExpenses(
    dbContext,
    userTeamMember,
    expenseId: 1,
    tagId: 1);

Expense_Team_Member =
    new ExpenseIdentityManager(expenseTeamMember);

var expenseAdmin = AddExpenses(
    dbContext,
    userAdmin,
    expenseId: 2,
    tagId: 2);

Expense_Admin =
    new ExpenseIdentityManager(expenseAdmin);

dbContext.SaveChanges();
```

A reconstrução preserva a organização de `StartDatabase` da aula 204. A fala confirma as duas chamadas com identificadores de tag diferentes. Os nomes locais e a posição do salvamento foram mantidos conforme o padrão anterior.

```mermaid
flowchart TD
    F["CustomWebApplicationFactory"] --> M["Membro com UserId 1"]
    F --> A["Administrador com UserId 2"]
    M --> D1["Despesa 1 e tag 1 com ExpenseId 1"]
    A --> D2["Despesa 2 e tag 2 com ExpenseId 2"]
```

O fato de `tagId` e `expenseId` coincidirem nos dois exemplos não cria uma regra do modelo. Poderíamos utilizar os pares `(expenseId: 1, tagId: 101)` e `(expenseId: 2, tagId: 205)`. O vínculo continuaria correto.

### Precisão técnica sobre o EF Core

O EF Core pode sincronizar chaves estrangeiras e navegações quando passa a rastrear entidades relacionadas. Essa sincronização é chamada de *relationship fixup*. Em um grafo conectado, uma FK inicialmente não preenchida pode ser ajustada pelo próprio EF.

Por isso, a frase da aula sobre a obrigatoriedade de preencher manualmente `ExpenseId` deve ser entendida no contexto da preparação escolhida. O ajuste explícito torna o cenário coerente antes do rastreamento. O resultado de entregar um grafo com navegação e FK contraditórias depende de como ele é construído e rastreado.

Já o conflito de duas instâncias com a mesma chave primária explícita pode ser percebido pelo próprio `DbContext` ao iniciar o rastreamento, antes de o provedor tentar inserir qualquer linha.

## 12. Experimento relacional — uma FK válida ainda pode apontar para a despesa errada

O experimento complementar utilizou SQLite em memória, chaves estrangeiras habilitadas e duas despesas preexistentes, 1 e 2. As colunas relevantes foram `Tags.Id` como chave primária e `Tags.ExpenseId` como referência obrigatória a `Expenses.Id`.

Cada cenário foi executado em uma base nova. As trincas abaixo seguem a ordem `(Tag.Id, Tag.ExpenseId, Tag.Value)`.

| Cenário | Registros tentados | Resultado observado |
|---|---|---|
| Chave primária repetida entre despesas | `(1, 1, 8)` e `(1, 2, 8)` | Violação de chave primária. |
| IDs únicos, ambas as FKs apontando para a despesa 1 | `(1, 1, 8)` e `(2, 1, 8)` | Inserção aceita. A despesa 1 ficou com duas tags e a 2 com zero. |
| FK para uma despesa inexistente | `(1, 1, 8)` e `(2, 99, 8)` | Violação de chave estrangeira. |
| Uma ocorrência por despesa | `(1, 1, 8)` e `(2, 2, 8)` | Inserção aceita. Cada despesa ficou com uma tag. |
| Duas tags da mesma despesa com ID repetido | `(1, 1, 8)` e `(1, 1, 7)` | Violação de chave primária. |

A segunda linha é a mais instrutiva. A despesa 1 existe. A FK aceita a referência. O banco não conhece a intenção de quem preparou a segunda tag. Um teste que verifique somente a ausência de exceções durante a inicialização da base deixaria esse erro passar.

### Consulta usada para conferir a distribuição

```sql
SELECT e.Id, e.UserId, COUNT(t.Id) AS TagCount
FROM Expenses AS e
LEFT JOIN Tags AS t ON t.ExpenseId = e.Id
GROUP BY e.Id, e.UserId
ORDER BY e.Id;
```

O `LEFT JOIN` mantém a despesa que não recebeu nenhuma ocorrência. `COUNT(t.Id)` conta apenas IDs de tags presentes. Se fosse usado `COUNT(*)`, a linha da despesa sem correspondência ainda contribuiria com uma unidade.

Esse experimento utilizou SQL direto e o esquema reduzido descrito acima, sem índice único composto em `(ExpenseId, Value)`. Ele verifica as restrições relacionais e a distribuição final. O comportamento específico do rastreamento do EF Core e do provedor em memória da suíte exige uma execução própria.

## 13. O limite de usar um único tagId por despesa

Na implementação da aula, o argumento `tagId` resolve o conflito entre as **duas chamadas** ao builder. Há uma condição importante. Cada despesa precisa ter apenas uma ocorrência para que todas as chaves sejam únicas com esse laço.

```csharp
foreach (var tag in expense.Tags)
{
    tag.ExpenseId = expenseId;
    tag.Id = tagId;
}
```

Se `Make(1, ...)` passar para `Make(3, ...)`, as três instâncias desse lote receberão o mesmo `tagId`. Ter um `foreach` garante que o código percorra todos os itens. A unicidade depende do valor atribuído em cada iteração.

### Complemento — reservar chaves por ocorrência

Uma alternativa para uma fixture com várias tags é controlar o próximo ID em um único escopo de preparação. A função local do exemplo captura o contador e o compartilha entre as despesas daquele lote.

```csharp
long nextTagId = 101;

void AssignKeys(Expense expense, long expenseId)
{
    expense.Id = expenseId;

    foreach (var tag in expense.Tags)
    {
        tag.ExpenseId = expense.Id;
        tag.Id = nextTagId++;
    }
}

var memberExpense = ExpenseBuilder.Build(userTeamMember);
var adminExpense = ExpenseBuilder.Build(userAdmin);

AssignKeys(memberExpense, 1);
AssignKeys(adminExpense, 2);
```

Os dois objetos devem receber as chaves antes de serem adicionados ao contexto. A faixa usada precisa estar livre na base de teste. O contador local funciona para esse lote sequencial e isolado. Não use esse exemplo como gerador de IDs de produção.

Também é possível deixar o provedor gerar as chaves quando o mapeamento e a forma de preparação permitirem. Nesse caso, os testes devem consultar os identificadores realmente gerados.

Uma segunda decisão permanece independente. Para criar várias classificações sem repetição de `Value` na mesma despesa, escolha códigos distintos deliberadamente. Um contador de IDs não impede que `PickRandom` sorteie a mesma opção mais de uma vez.

## 14. Por que renomear RegisterExpenseValidatorTest?

O mesmo `ExpenseValidator` valida a requisição utilizada no cadastro e na atualização. Um nome que mencione somente registro dá a impressão de que a classe é exclusiva de um fluxo.

| Item | Antes | Depois |
|---|---|---|
| Classe | `RegisterExpenseValidatorTest` | `ExpenseValidatorTest` |
| Arquivo | `RegisterExpenseValidatorTest.cs` | `ExpenseValidatorTest.cs` |
| Organização ilustrativa | `Expenses/Register/` | `Expenses/` |
| Escopo representado | Cadastro | Regras compartilhadas por cadastro e atualização |

Na gravação, o professor renomeia o arquivo, aceita a alteração do nome da classe, move o arquivo para a pasta de despesas e aceita o ajuste de namespace oferecido pelo Visual Studio. A pasta específica de registro fica vazia e é removida.

Mover um arquivo em C# não obriga o compilador a alterar seu namespace. O IDE pode oferecer essa refatoração. A vantagem aqui é deixar o nome da classe de teste coerente com o componente exercitado.

As regras compartilhadas podem ser testadas uma vez no validator. Os casos de uso continuam precisando de testes próprios para comportamento de autorização, persistência e tratamento dos erros de cada operação.

## 15. A regra que o teste novo precisa proteger

O professor retoma o validator ampliado na aula 216.

```csharp
RuleFor(expense => expense.Tags)
    .ForEach(rule =>
    {
        rule.IsInEnum()
            .WithMessage(ResourceErrorMessages.TAG_TYPE_NOT_SUPPORTED);
    });
```

A chave do recurso foi reconstruída. A mensagem observada no ambiente em português é **“Tag não suportada”**.

A regra permite uma coleção vazia e exige que cada item presente corresponda a um valor declarado no enum do contrato. A aula 216 informa que os códigos do catálogo estão entre 0 e 9. O valor escolhido para o cenário inválido é `1000`.

### Por que o cast compila?

```csharp
// Esta linha isolada não compila para uma lista de CommunicationTag.
request.Tags.Add(1000);
```

O método `Add` espera um elemento do tipo do enum. Para o inteiro 1000, a expressão precisa de uma conversão explícita.

```csharp
request.Tags.Add((CommunicationTag)1000);
```

O tipo subjacente do enum do exemplo comporta esse número. O cast cria um valor tipado que pode circular pelo programa mesmo sem corresponder a um membro nomeado.

```csharp
var code = (CommunicationTag)1000;

Console.WriteLine((int)code); // 1000
Console.WriteLine(Enum.IsDefined(typeof(CommunicationTag), code)); // False
```

É justamente esse caso que `IsInEnum()` cobre. A propriedade é do tipo correto em C#, mas o número não pertence ao catálogo aceito pelo CashFlow.

## 16. Novo teste — Error_Invalid_Tag

O cenário começa com uma requisição válida. Depois, o teste adiciona um único elemento inválido e observa três aspectos do resultado.

```csharp
using FluentAssertions;
using Xunit;
using CommunicationTag = CashFlow.Communication.Enums.Tag;

// Dentro de ExpenseValidatorTest
[Fact]
public void Error_Invalid_Tag()
{
    // Arrange
    var validator = new ExpenseValidator();
    var request = RequestExpenseJsonBuilder.Build();

    request.Tags.Add((CommunicationTag)1000);

    // Act
    var result = validator.Validate(request);

    // Assert
    result.IsValid.Should().BeFalse();

    result.Errors.Should().ContainSingle();

    result.Errors.Should().Contain(error =>
        error.ErrorMessage == ResourceErrorMessages.TAG_TYPE_NOT_SUPPORTED);
}
```

A estrutura utiliza o padrão **Arrange, Act, Assert**. O arranjo isola a entrada inválida. A ação executa o código de produção. As verificações descrevem o resultado esperado.

| Verificação | Qual erro ela detecta? |
|---|---|
| `IsValid.Should().BeFalse()` | A requisição inválida foi aceita. |
| `Errors.Should().ContainSingle()` | O validator gerou erros adicionais para dados que deveriam ser válidos. |
| `Errors.Should().Contain(...)` | O único erro retornado se refere a outra regra ou mensagem. |

Na execução mostrada, a lista inicia com `Investment`. Depois do `Add`, a lista contém `Investment` e o número 1000. A primeira opção é válida e a segunda gera exatamente um erro.

### Complemento — confirmar também a posição que falhou

Se o projeto preservar os caminhos de propriedade padrão do FluentValidation, é possível verificar a posição do elemento inválido.

```csharp
var error = result.Errors.Should().ContainSingle().Which;

error.PropertyName.Should().Be("Tags[1]");
error.ErrorMessage.Should().Be(
    ResourceErrorMessages.TAG_TYPE_NOT_SUPPORTED);
```

O índice 1 corresponde ao segundo elemento. Essa asserção depende da configuração do caminho da propriedade. Se o nome for traduzido ou sobrescrito pela aplicação, ajuste a expectativa. A gravação confirma a quantidade e a mensagem do erro, sem demonstrar essa verificação de índice.

## 17. A suíte passa com 124 testes. O que ainda falta?

O professor executa a suíte completa depois de preparar os builders, corrigir a factory e acrescentar `Error_Invalid_Tag`. Os grupos de casos de uso, API e validators passam. O Test Explorer mostra **124 de 124**.

Em seguida, ele volta a dois testes de sucesso do GET por ID. Ambos já passavam, mas ainda não verificavam diretamente a coleção de classificações.

| Momento | Verificação observada |
|---|---|
| Aproximadamente 16min07s a 16min33s | Suíte completa com 124 testes aprovados. |
| Aproximadamente 18min49s a 19min16s | Execução individual do teste do caso de uso com a nova comparação de tags. |
| Aproximadamente 19min47s a 20min24s | Execução individual do teste HTTP com a nova verificação do array. |

Uma nova asserção acrescentada ao corpo de um teste existente amplia o que esse teste observa. Ela não cria, por si só, um novo caso no Test Explorer. A gravação mostra um teste novo no validator e duas melhorias em métodos existentes.

## 18. Melhoria no teste unitário do GET por ID

O método de sucesso da aula 200 verificava ID, título, descrição, data, valor e forma de pagamento. Agora o `ExpenseBuilder` também fornece uma ocorrência de tag. O teste pode comparar a classificação esperada com o resultado do caso de uso.

A primeira ideia é garantir que a resposta tenha elementos.

```csharp
result.Tags.Should().NotBeNullOrEmpty();
```

Essa verificação detecta o desaparecimento de todas as tags. Ainda assim, uma resposta com a classificação errada passaria. O professor acrescenta uma asserção de equivalência.

```csharp
result.Tags.Should()
    .NotBeNullOrEmpty()
    .And.BeEquivalentTo(expense.Tags.Select(tag => tag.Value));
```

O encadeamento `.And` permite continuar verificando a coleção que aparece antes de `Should()`. O termo de comparação é calculado a partir da entidade preparada pelo teste.

### Por que não usar diretamente expense.Tags?

```csharp
// Comparação inadequada para as coleções deste modelo.
result.Tags.Should().BeEquivalentTo(expense.Tags);
```

Essa chamada pode compilar porque a biblioteca oferece uma API de comparação estrutural capaz de receber objetos de tipos diferentes. Durante a asserção, porém, haveria uma lista de enums de comunicação de um lado e uma coleção de entidades completas do outro.

Uma entidade contém `Id`, `ExpenseId`, `Value` e uma navegação para a despesa. Um enum de comunicação representa somente a classificação. A operação `Select` escolhe o membro que tem o significado esperado.

```csharp
IEnumerable<DomainTag> expected =
    expense.Tags.Select(tag => tag.Value);
```

O retorno é uma sequência de enums do domínio. A seleção pode ser enumerada diretamente pela asserção. Para obter uma cópia independente dos valores em um momento específico, materialize com `ToArray()` ou `ToList()`.

## 19. BeEquivalentTo entre enums de projetos diferentes

Na execução do professor, a despesa chega com uma ocorrência de Saúde. O código dessa classificação é 0, conforme a aula 216. A propriedade é `DomainTag` na entidade e `CommunicationTag` na resposta.

| Lado da comparação | Tipo dos elementos | Exemplo |
|---|---|---|
| `result.Tags` | Enum de comunicação | Saúde, código 0 |
| `expense.Tags` | Entidade de domínio | Objeto com chave, despesa e classificação |
| `expense.Tags.Select(t => t.Value)` | Enum de domínio | Saúde, código 0 |

Por padrão, a comparação de equivalência do Fluent Assertions considera os valores numéricos subjacentes dos membros de enum. Isso permite comparar enums de tipos diferentes quando seus valores correspondem. Essa regra pertence à operação de equivalência da biblioteca. Ela não torna os tipos intercambiáveis em uma atribuição comum do C#.

### Três detalhes para interpretar a asserção

1. **Enum e inteiro são representações diferentes.** Evite presumir que um enum será equivalente a um inteiro bruto. Se a intenção é conferir os códigos, converta os dois lados explicitamente.
2. **A ordem costuma ser ignorada por `BeEquivalentTo` em coleções como estas.** Para um conjunto de classificações sem ordenação contratada, esse comportamento é adequado.
3. **A equivalência pelo número não garante que os nomes mantenham o mesmo significado.** Se o projeto exigir correspondência dos catálogos por nome e código, use um teste específico dos dois enums.

Uma comparação numérica explícita, útil para diagnosticar divergências, pode ser escrita assim.

```csharp
var expectedCodes = expense.Tags
    .Select(tag => (int)tag.Value)
    .OrderBy(code => code)
    .ToArray();

var actualCodes = result.Tags
    .Select(tag => (int)tag)
    .OrderBy(code => code)
    .ToArray();

actualCodes.Should().Equal(expectedCodes);
```

Os dois arrays são ordenados antes da comparação posicional. Isso preserva a quantidade de ocorrências. Aplicar `Distinct()` no resultado do teste poderia esconder um defeito que produzisse códigos duplicados.

## 20. Teste de sucesso do caso de uso consolidado

O exemplo preserva os seis campos anteriores e acrescenta a verificação das classificações.

```csharp
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;
using CommunicationPaymentType = CashFlow.Communication.Enums.PaymentType;

// Dentro de GetExpenseByIdUseCaseTest
[Fact]
public async Task Success()
{
    // Arrange
    var loggedUser = UserBuilder.Build();
    var expense = ExpenseBuilder.Build(loggedUser);
    var useCase = CreateUseCase(loggedUser, expense);

    // Act
    var result = await useCase.Execute(expense.Id);

    // Assert
    result.Should().NotBeNull();
    result.Id.Should().Be(expense.Id);
    result.Title.Should().Be(expense.Title);
    result.Description.Should().Be(expense.Description);
    result.Date.Should().Be(expense.Date);
    result.Amount.Should().Be(expense.Amount);

    result.PaymentType.Should().Be(
        (CommunicationPaymentType)expense.PaymentType);

    result.Tags.Should()
        .NotBeNullOrEmpty()
        .And.BeEquivalentTo(expense.Tags.Select(tag => tag.Value));
}
```

O helper `CreateUseCase` segue a aula 200. Ele prepara o usuário autenticado e configura o repositório simulado para devolver a entidade criada no arranjo. O mapper utilizado pelo caso de uso converte essa entidade em `ResponseExpenseJson`.

O teste oferece uma boa verificação do comportamento do caso de uso e do mapa com uma coleção já disponível. Uma alteração na consulta real do EF Core que deixe de carregar `Tags` ainda pode passar despercebida nesse nível, pois o mock entrega a despesa pronta.

### Complemento — evitar que o acaso esconda um campo incorreto

Imagine que o programador escreva `Select(tag => tag.Id)` no lugar de `Select(tag => tag.Value)` e faça uma conversão para o enum de resposta. Se o builder sortear exatamente o código 1 para a tag de ID 1, o teste pode passar.

Uma forma de proteger a distinção é adicionar um cenário com dados fixos. Coloque estas linhas no arranjo, antes de construir o caso de uso.

```csharp
var tag = expense.Tags.Single();

tag.Id = 2;
tag.Value = (DomainTag)8;
```

Depois de executar, verifique o valor definido pelo cenário.

```csharp
result.Tags.Select(code => (int)code)
    .Should().Equal(8);
```

O ID da ocorrência é 2 e a classificação Educação é 8. Se o mapa confundir os dois campos, a asserção falhará em todas as execuções desse cenário.

## 21. Melhoria no teste HTTP com EnumerateArray

O professor altera também o teste de integração do endpoint `GET /api/expenses/{id}`. Depois de obter o `RootElement` do JSON, ele verifica a propriedade `tags`.

```csharp
root.GetProperty("tags")
    .EnumerateArray()
    .Should().NotBeNullOrEmpty();
```

A expressão reúne verificações de natureza diferente.

| Trecho | O que acontece |
|---|---|
| `GetProperty("tags")` | Procura a propriedade com esse nome exato no objeto JSON. Se estiver ausente, a leitura falha. |
| `EnumerateArray()` | Exige um valor JSON do tipo array e devolve um enumerador dos elementos. Se o valor for `null` ou outro tipo, a leitura falha. |
| `NotBeNullOrEmpty()` | Exige pelo menos um item na coleção examinada pelo teste. |

`EnumerateArray()` retorna uma estrutura `JsonElement.ArrayEnumerator` que implementa a enumeração de elementos JSON. A ausência do campo e o `null` explícito falham antes da asserção final. A contribuição decisiva da última linha é detectar o array vazio.

### Qual resposta passa nessa verificação?

Suponha que a despesa preparada tenha exatamente a classificação Educação, código 8. Os fragmentos abaixo mostram apenas o campo de interesse.

| Resposta parcial | Resultado da expressão da aula | O que aprendemos |
|---|---|---|
| `{}` | Falha ao localizar a propriedade. | O contrato omitiu o campo. |
| `{"tags":null}` | Falha ao enumerar. | O valor não é um array. |
| `{"tags":8}` | Falha ao enumerar. | O contrato devolveu um número isolado. |
| `{"tags":[]}` | Falha na asserção. | A coleção esperada veio vazia. |
| `{"tags":[8]}` | Passa. | O array possui um elemento. |
| `{"tags":[7]}` | Também passa. | A asserção não compara o código. |
| `{"tags":[8,8]}` | Também passa. | A asserção não verifica duplicidade. |
| `{"tags":["texto"]}` | Também passa. | O tipo de cada item ainda não é conferido. |

O teste ensinado protege contra a regressão principal da aula 217. Quando o objetivo for comprovar o contrato completo, vale acrescentar verificações de tipo, quantidade e valor.

## 22. Teste de integração consolidado

O exemplo usa a organização das aulas 200 e 204 para obter o token e a despesa do mesmo membro do time.

```csharp
using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;
using CommunicationPaymentType = CashFlow.Communication.Enums.PaymentType;

public class GetExpenseByIdTest : CashFlowClassFixture
{
    private const string METHOD = "api/expenses";

    private readonly string _token;
    private readonly long _expenseId;

    public GetExpenseByIdTest(CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.User_Team_Member.GetToken();
        _expenseId = factory.Expense_Team_Member.GetId();
    }

    [Fact]
    public async Task Success()
    {
        using var result = await DoGet(
            requestUri: $"{METHOD}/{_expenseId}",
            token: _token);

        result.StatusCode.Should().Be(HttpStatusCode.OK);

        using var body = await result.Content.ReadAsStreamAsync();
        using var response = await JsonDocument.ParseAsync(body);
        var root = response.RootElement;

        root.GetProperty("id").GetInt64()
            .Should().Be(_expenseId);

        root.GetProperty("title").GetString()
            .Should().NotBeNullOrWhiteSpace();

        root.GetProperty("description").GetString()
            .Should().NotBeNullOrWhiteSpace();

        root.GetProperty("date").GetDateTime()
            .Should().BeOnOrBefore(DateTime.UtcNow);

        root.GetProperty("amount").GetDecimal()
            .Should().BeGreaterThan(0m);

        var paymentType = root.GetProperty("paymentType").GetInt32();
        Enum.IsDefined(typeof(CommunicationPaymentType), paymentType)
            .Should().BeTrue();

        root.GetProperty("tags")
            .EnumerateArray()
            .Should().NotBeNullOrEmpty();
    }
}
```

As diretivas dos namespaces internos de testes foram omitidas. O método de leitura do corpo segue a reconstrução anterior. O `JsonDocument` permanece vivo enquanto o teste acessa o `RootElement` e enumera o array.

O professor executa esse teste com breakpoint, verifica o status de sucesso e confirma que a nova asserção passa.

**Cuidado com o alcance do teste.** A descrição e as tags são opcionais no produto. O builder deste cenário prepara uma descrição preenchida e uma tag. As duas verificações refletem o estado escolhido para a fixture. Uma despesa criada legitimamente sem tags deve ter outro cenário, esperando `[]`.

## 23. Complemento — conferir o conteúdo exato do array

Para garantir que os códigos recebidos pertencem à despesa consultada, registre a expectativa quando preparar os dados. A comparação mais simples usa um cenário determinístico.

```csharp
// Na preparação de uma fixture dedicada, antes de Add e SaveChanges.
var expense = ExpenseBuilder.Build(user);
var tag = expense.Tags.Single();

tag.Id = 101;
tag.ExpenseId = expense.Id;
tag.Value = (DomainTag)8;
```

Use uma chave que esteja livre nessa base. Se a factory reatribuir IDs, faça os ajustes finais no ponto de preparação apropriado. O que o GET deve devolver é o código 8.

```csharp
// No teste HTTP, com a resposta ainda aberta.
var tags = root.GetProperty("tags");

tags.ValueKind.Should().Be(JsonValueKind.Array);

var codes = tags.EnumerateArray()
    .Select(element => element.GetInt32())
    .ToArray();

codes.Should().Equal(8);
```

`GetInt32()` exige um valor numérico compatível com um inteiro de 32 bits. O resultado `[8, 8]` também falha porque o teste espera exatamente um elemento.

### Mantendo o sorteio do Bogus

Se a intenção for usar o valor gerado, capture os códigos antes de enviar a requisição. Esse exemplo pressupõe acesso à entidade de teste durante a preparação.

```csharp
var expectedCodes = expense.Tags
    .Select(tag => (int)tag.Value)
    .OrderBy(code => code)
    .ToArray();
```

Transporte uma cópia desses valores para o teste, por exemplo, através de um método de leitura apropriado no `ExpenseIdentityManager`. O acesso adicional aos códigos é uma proposta de extensão do manager, sem assumir que ele já a implementa.

```csharp
var actualCodes = root.GetProperty("tags")
    .EnumerateArray()
    .Select(element => element.GetInt32())
    .OrderBy(code => code)
    .ToArray();

actualCodes.Should().Equal(expectedCodes);
```

Assim, o valor esperado vem da preparação conhecida e os dados observados vêm da resposta HTTP. Se o teste calcular o resultado esperado lendo o mesmo JSON que está tentando validar, ele poderá confirmar o próprio erro.

### Um cenário específico para isolar proprietários

Atribua Educação, código 8, à despesa do membro e Lazer, código 7, à despesa do administrador. Atribua IDs de ocorrência distintos e ligue cada uma à despesa correta. Use o token correspondente em cada GET.

| Credencial usada | Despesa consultada | Resultado esperado segundo o contrato de proprietário |
|---|---|---|
| Membro | Despesa do membro | `200` e `[8]` |
| Administrador | Despesa do administrador | `200` e `[7]` |
| Membro | Despesa do administrador | `404` |
| Administrador | Despesa do membro | `404` no fluxo individual restrito ao proprietário |

As duas últimas linhas aplicam a política de consulta individual das aulas anteriores. Um papel administrativo usado em relatórios não concede automaticamente permissão para acessar o detalhe de qualquer despesa.

## 24. O que cada teste protege e quais lacunas permanecem?

```mermaid
flowchart TD
    A["Comportamento das tags"] --> B["Validator"]
    A --> C["Caso de uso"]
    A --> D["Integração HTTP"]
    B --> E["Recusar o código 1000"]
    C --> F["Comparar classificações"]
    D --> G["Localizar o array com elementos"]
```

| Teste da aula | Defeito que pode detectar | Complemento recomendado |
|---|---|---|
| `Error_Invalid_Tag` | Validator aceita um código desconhecido na segunda posição. | Fixar cenários com lista vazia, código 0 e outros códigos desconhecidos. |
| `GetExpenseByIdUseCaseTest.Success` | O mapa devolve classificações diferentes das presentes na entidade. | Garantir que o ID preparado seja diferente do código e testar mais de um valor. |
| `GetExpenseByIdTest.Success` | O GET de uma despesa com tags omite a coleção ou devolve um array vazio. | Conferir os códigos, a quantidade de ocorrências e a separação por proprietário. |

### Casos úteis para completar a cobertura

- **Despesa sem tags.** Preparar uma coleção vazia e esperar `200` com `"tags": []`. A mudança no builder padrão tornou ainda mais importante ter um teste explícito desse caminho.
- **Saúde.** Fixar o código `0` e conferir que o validator e o mapa o preservam.
- **Repetição no cadastro.** Enviar `[7, 7]` e conferir se o estado gravado contém uma única ocorrência de Lazer.
- **Substituição na atualização.** Começar com `[1, 8]`, enviar `[7]`, aguardar `204` e confirmar a seleção no GET posterior.
- **Persistência real.** Conferir as chaves e a tradução de consultas com uma base de teste isolada do mesmo provedor usado pela aplicação. O provedor EF Core InMemory não reproduz todas as restrições e particularidades de SQL relacional.

Se uma fixture for compartilhada por testes que modificam ou excluem despesas, isole os registros de cada cenário ou restaure o estado entre execuções. Uma verificação de leitura que depende de outra classe rodar por último torna o resultado sensível à ordem dos testes.

As melhorias de cobertura acima são propostas adicionais. O encerramento apresentado pelo professor inclui a preparação dos builders, a correção das chaves na factory, o novo teste do validator e as duas extensões do GET por ID.

## 25. Exercícios de revisão

1. Por que preparar uma despesa sem tags não é suficiente para descobrir a falta de `Include` no GET por ID?
2. O número 1 em `faker.Make(1, ...)` determina qual opção do enum será escolhida?
3. Se o código utilizar `Make(7, () => faker.PickRandom<CommunicationTag>())`, quantas vezes a função será chamada? Os valores serão necessariamente diferentes?
4. Qual é a diferença entre passar `GenerateTag` e `GenerateTag()` como argumento?
5. Por que o builder da entidade precisa usar `new TagEntity` e o builder da requisição pode retornar diretamente o enum?
6. O que distingue `Tag.Id`, `Tag.ExpenseId` e `Tag.Value`?
7. Se a despesa do membro for 1 e a do administrador for 2, por que atribuir `ExpenseId = 1` às duas tags pode passar pela restrição de FK e ainda gerar uma preparação incorreta?
8. Por que o conflito de duas entidades com a mesma chave pode surgir antes de `SaveChanges`?
9. Como adaptar o laço da factory para uma despesa com três ocorrências?
10. Qual mudança na produção motivou a renomeação para `ExpenseValidatorTest`?
11. Por que o cast `(CommunicationTag)1000` compila sem tornar 1000 uma classificação válida?
12. Qual vantagem existe em acrescentar a opção inválida depois de uma válida?
13. O que `ContainSingle()` acrescenta à verificação de `IsValid == false`?
14. Por que `result.Tags` deve ser comparado com `expense.Tags.Select(tag => tag.Value)`?
15. Como o Fluent Assertions consegue considerar equivalentes dois enums de tipos diferentes?
16. A resposta `{"tags":[7]}` passaria no teste de integração da aula se a classificação esperada fosse 8? Como detectar essa troca?
17. Por que exigir uma lista não vazia nesse teste não contradiz a regra de tags opcionais?
18. Qual foi a sequência de execuções demonstrada depois do novo teste de validação?

<details>
<summary><strong>Gabarito comentado — 18 respostas</strong></summary>

1. **O resultado vazio seria legítimo.** Uma despesa com uma associação previamente gravada permite observar se a consulta perdeu os dados.
2. **O argumento indica quantidade.** Quem escolhe a opção é a função passada ao `Make`.
3. **Sete chamadas.** Cada execução pode sortear uma opção já selecionada. Sete elementos não garantem sete códigos distintos.
4. **Referência e invocação.** `GenerateTag` fornece a função ao `Make`. `GenerateTag()` executa a função imediatamente e devolve seu resultado.
5. **Os elementos têm tipos diferentes.** O contrato de entrada recebe classificações. A entidade precisa de ocorrências com identificador e vínculo com a despesa.
6. **Identidade, vínculo e classificação.** `Id` identifica a linha de tag, `ExpenseId` referencia a despesa e `Value` indica a opção escolhida.
7. **A despesa 1 existe.** A FK verifica a existência da linha referenciada. A intenção de destinar a segunda ocorrência à despesa 2 precisa estar refletida nos dados de teste.
8. **O contexto resolve identidade durante o rastreamento.** Duas instâncias do mesmo tipo com a mesma chave explícita podem conflitar quando o contexto começa a acompanhá-las.
9. **Atribuir um ID distinto a cada ocorrência.** Um contador compartilhado por todo o lote da fixture ou a geração de chaves pelo provedor pode resolver a identidade. Os códigos distintos precisam ser tratados separadamente.
10. **A regra é compartilhada.** O mesmo `ExpenseValidator` atende ao cadastro e à atualização.
11. **Conversão não verifica pertencimento.** O tipo integral subjacente suporta 1000, mas o catálogo não define essa opção. `IsInEnum()` faz a validação necessária.
12. **Exercitar a iteração.** A entrada válida na posição zero não pode esconder um erro na posição um.
13. **Cardinalidade exata do erro.** A asserção detecta falhas adicionais na preparação ou em outras regras. A mensagem identifica qual validação falhou.
14. **O contrato contém classificações.** O `Select` extrai o enum guardado em cada entidade e permite comparar valores de significado correspondente.
15. **Equivalência por valor subjacente.** Na configuração padrão documentada, a biblioteca pode comparar os códigos numéricos de membros de enum de tipos diferentes.
16. **Sim.** O teste da aula exige um array com itens. Para detectar o código incorreto, leia os números com `GetInt32()` e compare a coleção completa com a expectativa conhecida.
17. **A fixture escolheu uma despesa com tag.** O teste verifica a preservação dessa associação. O cenário sem classificações deve aceitar o array vazio.
18. **Primeiro houve a execução completa de 124 testes aprovados.** Depois, o professor acrescentou as duas verificações e executou individualmente o teste do caso de uso e o teste HTTP. Ambos passaram.

</details>

## 26. Mapa mental e conclusão

```mermaid
mindmap
  root((Testes de tags))
    Bogus
      Make controla a quantidade
      PickRandom escolhe a opção
      Lambda produz o elemento
    Dados de integração
      Uma despesa por conta
      Chave própria da ocorrência
      ExpenseId correto
    Validator
      Opção válida seguida de 1000
      Um erro esperado
    GET por ID
      Select extrai Value
      BeEquivalentTo compara enums
      EnumerateArray verifica o JSON
```

A maneira mais rápida de revisar esta aula é introduzir três defeitos mentalmente. Se o validator parar de examinar a segunda posição, o teste com `1000` deve falhar. Se o mapa devolver o ID da linha em vez da classificação, a comparação com `Value` deve acusar a troca quando os números forem distintos. Se a consulta deixar de trazer as associações, o GET da despesa preparada com uma tag deve denunciar o array vazio.

Cada um desses testes depende de um dado preparado de forma intencional. O Bogus reduz o trabalho de criar o restante do objeto. Os valores que distinguem sucesso de falha merecem ser escolhidos pelo próprio teste.

### Referências técnicas

- [Bogus — Repositório oficial e geração de dados](https://github.com/bchavez/Bogus)
- [Bogus — Implementação de Faker.Make e PickRandom no arquivo Faker.cs](https://github.com/bchavez/Bogus/blob/master/Source/Bogus/Faker.cs)
- [C# — Expressões lambda, funções anônimas e captura](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/lambda-expressions)
- [C# — Enums, casts e verificação dos membros definidos](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/enum)
- [FluentValidation — Regras para os elementos de coleções](https://docs.fluentvalidation.net/en/latest/collections.html)
- [FluentValidation — Validação de enums com IsInEnum](https://docs.fluentvalidation.net/en/latest/built-in-validators.html)
- [Fluent Assertions — Asserções de coleções](https://fluentassertions.com/collections/)
- [Fluent Assertions — Equivalência de objetos, enums e coleções](https://fluentassertions.com/objectgraphs/)
- [LINQ — Projeção de sequências com Enumerable.Select](https://learn.microsoft.com/en-us/dotnet/api/system.linq.enumerable.select?view=net-10.0)
- [EF Core — Resolução de identidade e chaves primárias](https://learn.microsoft.com/en-us/ef/core/change-tracking/identity-resolution)
- [EF Core — Sincronização de navegações e chaves estrangeiras](https://learn.microsoft.com/en-us/ef/core/change-tracking/relationship-changes)
- [EF Core — Carregamento de dados relacionados com Include](https://learn.microsoft.com/en-us/ef/core/querying/related-data/eager)
- [EF Core — Escolha da estratégia de testes](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
- [xUnit — Compartilhamento do contexto de testes](https://xunit.net/docs/shared-context)
- [System.Text.Json — JsonElement.GetProperty](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.getproperty?view=net-10.0)
- [System.Text.Json — JsonElement.EnumerateArray](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.enumeratearray?view=net-10.0)
- [System.Text.Json — Estrutura JsonElement.ArrayEnumerator](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.arrayenumerator?view=net-10.0)
- [System.Text.Json — JsonElement.GetInt32](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.getint32?view=net-10.0)
- [System.Text.Json — Descarte de JsonDocument](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsondocument.dispose?view=net-10.0)
- [SQLite — Restrições de chave estrangeira](https://www.sqlite.org/foreignkeys.html)
