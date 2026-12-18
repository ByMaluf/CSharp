# Aula 217 — Como recuperar uma despesa por ID com suas tags no CashFlow

> **Objetivo**  
> Diagnosticar por que a API devolve `200 OK` com `"tags": []` para uma despesa que possui duas tags no banco. Corrigir a consulta do EF Core, mapear as entidades para os códigos de resposta e compartilhar a consulta entre leitura e atualização sem perder o filtro de proprietário.
>
> **Resultado demonstrado**  
> O professor consulta a despesa **11**, um MacBook cadastrado na aula 216. Antes da correção, a entidade chega ao caso de uso com `Tags.Count == 0`. Após incluir a navegação no repositório, a coleção contém dois objetos e o Swagger mostra `"tags": [1, 8]`, correspondentes a Essencial e Educação. A listagem geral continua resumida.
>
> **Fonte e escopo**  
> Transcrição de aproximadamente 20min01s, com exemplos em C# reconstruídos a partir da fala e das aulas anteriores. A assinatura `GetById(User user, long id)` acompanha a aula 194. Os fragmentos JSON destacam os campos relevantes. As consultas SQL, os exemplos de projeção e os testes automatizados são complementos. A comparação entre junções foi verificada separadamente em SQLite em memória. Não houve execução independente da API, do EF Core ou do MySQL do curso.

**Leituras relacionadas**

- [Aula 111 — Resposta detalhada e FirstOrDefaultAsync](111_Endpoint_GET_Despesa_por_ID_FirstOrDefaultAsync_Nullable_e_AutoMapper.md)
- [Aula 116 — Implementação explícita de interfaces e rastreamento](116_Endpoint_PUT_Despesa_Parte_1_Implementacao_Explicita_Interfaces_UpdateOnly_Tracking.md)
- [Aula 194 — Filtro de proprietário nas consultas de despesas](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md)
- [Aula 200 — Testes de recuperação por ID](200_Testes_GetExpenseById_Nullable_Moq_NotFoundException_Cast_Enums_GetExpenseId_DateTime_Enum_IsDefined.md)
- [Aula 214 — A entidade Tag e a coleção Expense.Tags](214_Tags_Despesas_Enum_Tag_Entidade_Tag_ExpenseId_ICollection_Relacionamento_OneToMany_EF_Core.md)
- [Aula 215 — Tabela Tags e chave estrangeira ExpenseId](215_Migration_Tags_Expenses_DbSet_OnModelCreating_ToTable_ModelSnapshot_Up_Down_Cascade_MigrateAsync.md)
- [Aula 216 — Cadastro do MacBook com as tags 1 e 8](216_Cadastro_Despesas_Tags_RequestExpenseJson_FluentValidation_ForEach_IsInEnum_AutoMapper_ForMember_MapFrom_Distinct_EF_Core_HTTP201.md)

## 1. O caso do MacBook com duas tags invisíveis

O cadastro da aula anterior produziu uma despesa e duas linhas relacionadas. Ao abrir os detalhes do lançamento, o usuário espera encontrar as mesmas classificações que selecionou no cadastro.

**Dados conferidos na aula 216**

| Despesa | Proprietário | Valor | ID da ocorrência de tag | `Tag.Value` | Classificação |
|---|---:|---:|---:|---:|---|
| 11 · MacBook | 1 | R$ 3.600,00 | 1 | 1 | Essencial |
| 11 · MacBook | 1 | R$ 3.600,00 | 2 | 8 | Educação |

As linhas representam duas associações da mesma compra. A segunda linha revela uma distinção importante. O identificador da ocorrência é `2`, mas o código que representa Educação é `8`.

**Recorte da primeira resposta no Swagger, após preparar o DTO e o mapa**

```json
{
  "id": 11,
  "title": "MacBook",
  "tags": []
}
```

**Recorte da resposta após a correção no repositório**

```json
{
  "id": 11,
  "title": "MacBook",
  "tags": [1, 8]
}
```

Nos dois casos, o endpoint localiza a despesa. O código HTTP sozinho não distingue uma resposta completa de outra que perdeu as classificações. Para encontrar o defeito, precisamos observar a coleção **antes e depois do AutoMapper**.

## 2. Roteiro da gravação

| Trecho | O que acontece | Pergunta para acompanhar |
|---|---|---|
| 00:00–00:52 | Definição do escopo | Qual endpoint precisa exibir as tags? |
| 00:54–02:07 | Inclusão de `Tags` em `ResponseExpenseJson` | O que muda ao declarar `IList<T>`? |
| 02:07–06:02 | Mapeamento de entidade para resposta | Por que selecionar `tag.Value`? |
| 06:02–07:50 | Primeira chamada e depuração | Em qual ponto a coleção já está vazia? |
| 07:50–10:17 | Consulta no repositório | Como solicitar as tags ao EF Core? |
| 10:17–13:59 | Exemplos de `ThenInclude` | Quando avançar um nível ou abrir dois caminhos? |
| 14:00–16:25 | Extração de `GetFullExpense` | Como reutilizar a consulta e descobrir o tipo de retorno? |
| 16:25–18:40 | Execução adiada e rastreamento | Qual chamada efetivamente solicita os dados? |
| 18:40–20:01 | Segunda execução pelo Swagger | Quais valores confirmam a correção? |

## 3. O contrato da listagem e o contrato de detalhes

O professor mantém duas formas de consultar despesas. Na listagem, a pessoa procura um lançamento. Ao abrir um item, ela quer examinar seus dados completos.

| Operação | DTO utilizado | Conteúdo relevante |
|---|---|---|
| `GET /api/expenses` | `ResponseExpensesJson` com itens `ResponseShortExpenseJson` | Identificador, título e valor de cada despesa. |
| `GET /api/expenses/{id}` | `ResponseExpenseJson` | Dados detalhados da despesa e a nova coleção de códigos de tag. |

O exemplo concreto usa `GET /api/expenses/11` com a autenticação do proprietário. O ID da rota identifica a despesa. A identidade do usuário vem do serviço de usuário autenticado.

Essa decisão também orienta o repositório. A listagem pode continuar com sua consulta atual. A consulta de detalhes precisa carregar a coleção porque o mapa de saída vai percorrê-la.

## 4. Primeira mudança — acrescentar Tags ao DTO

O professor abre `ResponseExpenseJson` no projeto de comunicação. A nova propriedade recebe uma lista de valores do enum de comunicação.

```csharp
using System;
using System.Collections.Generic;
using CashFlow.Communication.Enums;

namespace CashFlow.Communication.Responses;

public class ResponseExpenseJson
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public PaymentType PaymentType { get; set; }
    public IList<Tag> Tags { get; set; } = [];
}
```

A alteração desta aula está na última propriedade. Os demais membros seguem o formato estudado na aula 111.

A expressão de coleção `[]`, disponível a partir do C# 12, inicializa a propriedade com uma coleção vazia compatível com seu tipo. Uma alternativa para projetos com versões anteriores da linguagem é a seguinte.

```csharp
public IList<Tag> Tags { get; set; } = new List<Tag>();
```

Essa inicialização dá ao DTO recém-criado um estado utilizável. Se a despesa realmente não tem classificações, a API pode representar essa ausência com `"tags": []`. Um setter público ainda permite que outro código substitua a coleção. O inicializador por si só não garante o valor final em toda execução.

## 5. IList, List, ICollection e IEnumerable

Na gravação, o professor começa com `List<Tag>` e sugere declarar a propriedade como `IList<Tag>`. A escolha define quais operações o consumidor da propriedade pode usar diretamente.

| Tipo | O que a declaração oferece | Uso no exemplo |
|---|---|---|
| `IEnumerable<T>` | Percorrer a sequência. | Resultado de `Select(tag => tag.Value)` em memória. |
| `ICollection<T>` | Contagem e operações de coleção, como adicionar e remover, se a implementação permitir. | Navegação `Expense.Tags` no domínio. |
| `IList<T>` | Operações de coleção e acesso por posição, como `tags[0]`. | Propriedade da resposta detalhada. |
| `List<T>` | Implementação concreta, com métodos próprios como `Find` e `Sort`. | Uma implementação possível de `IList<T>`. |

```csharp
IList<int> codes = new List<int> { 1, 8 };

Console.WriteLine(codes.Count); // 2
Console.WriteLine(codes[1]);    // 8
```

A variável oferece o contrato de `IList<int>` e o objeto concreto é uma `List<int>`. Se o consumidor precisar de um método exclusivo de `List<T>`, a interface não o expõe diretamente.

A preferência por `IList<T>` é uma recomendação de estilo do professor. O requisito da API é devolver uma coleção de códigos. A troca de `List<T>` por `IList<T>` não faz nenhuma consulta ao banco e também não torna a coleção imutável.

## 6. Quais são os três tipos chamados Tag?

As classes de domínio e comunicação foram organizadas em namespaces diferentes. Leia os aliases abaixo como uma legenda para os próximos exemplos.

```csharp
using TagEntity = CashFlow.Domain.Entities.Tag;
using DomainTag = CashFlow.Domain.Enums.Tag;
using ResponseTag = CashFlow.Communication.Enums.Tag;
```

| Expressão | Tipo | Exemplo do MacBook |
|---|---|---|
| `expense.Tags` | `ICollection<TagEntity>` | Objetos das ocorrências 1 e 2. |
| `tag.Id` | `long` | Identificador da ocorrência, por exemplo `2`. |
| `tag.ExpenseId` | `long` | Identificador da compra, `11`. |
| `tag.Value` | `DomainTag` | Educação, código `8`. |
| `response.Tags` | `IList<ResponseTag>` | Classificações Essencial e Educação. |

As propriedades de origem e destino têm o mesmo nome, mas os elementos das coleções têm formatos diferentes. O objeto persistido possui identidade e vínculo com a despesa. O cliente precisa apenas da classificação.

### O que aconteceria se selecionássemos outra propriedade?

| Expressão sobre as duas ocorrências | Valores produzidos | Significado |
|---|---|---|
| `Select(tag => tag.Id)` | `[1, 2]` | Identificadores das linhas de tag. |
| `Select(tag => tag.ExpenseId)` | `[11, 11]` | Chave estrangeira da mesma compra. |
| `Select(tag => tag.Value)` | Códigos `[1, 8]` | Classificações que o contrato pede. |

Testar apenas uma ocorrência cujo ID coincida com o valor da classificação pode esconder uma seleção errada. A ocorrência 2, com valor 8, fornece um caso melhor para testar o mapa.

## 7. Segunda mudança — configurar o mapa de saída

O professor altera o mapa existente de `Expense` para `ResponseExpenseJson` no perfil do AutoMapper. Esse trecho deve ficar junto dos demais mapeamentos de entidade para resposta.

```csharp
CreateMap<Expense, ResponseExpenseJson>()
    .ForMember(
        dest => dest.Tags,
        config => config.MapFrom(
            source => source.Tags.Select(tag => tag.Value)));
```

Leia a expressão de dentro para fora.

1. `source` é a despesa que o repositório devolveu.
2. `source.Tags` fornece as ocorrências disponíveis nessa entidade.
3. `tag => tag.Value` extrai a classificação de cada ocorrência.
4. `MapFrom` indica ao AutoMapper qual sequência usar como fonte.
5. `dest => dest.Tags` escolhe o membro de `ResponseExpenseJson` que receberá os valores convertidos.

A configuração pode ser expressa em um perfil reduzido como este.

```csharp
using System.Linq;
using AutoMapper;
using CashFlow.Communication.Responses;
using CashFlow.Domain.Entities;

public class AutoMapping : Profile
{
    public AutoMapping()
    {
        CreateMap<Expense, ResponseExpenseJson>()
            .ForMember(
                dest => dest.Tags,
                options => options.MapFrom(
                    expense => expense.Tags.Select(tag => tag.Value)));
    }
}
```

No perfil completo, preserve as configurações de cadastro e de listagem. O exemplo mostra apenas o mapa que mudou. Se `CreateMap<Expense, ResponseExpenseJson>()` já existe, encadeie `ForMember` à configuração existente.

## 8. O que Select devolve e quem converte os enums?

No fluxo da aula, o repositório já devolveu um objeto `Expense` quando o AutoMapper começa a trabalhar. Nesse ponto, `expense.Tags` é uma coleção em memória.

```csharp
IEnumerable<DomainTag> values =
    expense.Tags.Select(tag => tag.Value);
```

A expressão produz uma sequência de `CashFlow.Domain.Enums.Tag`. A enumeração dessa sequência executa a seleção. Uma chamada a `ToList()` materializaria os resultados em uma lista. O AutoMapper consegue consumir a sequência diretamente e preencher a coleção de destino.

```mermaid
flowchart TD
    A["Duas entidades Tag da despesa 11"] --> B["Select extrai Tag.Value"]
    B --> C["Sequência de enums de domínio"]
    C --> D["AutoMapper preenche a coleção de comunicação"]
    D --> E["JSON com os códigos 1 e 8"]
```

Na demonstração, os dois enums têm definições correspondentes. O AutoMapper faz a conversão necessária entre os tipos e a configuração JSON utilizada na API representa os valores numericamente. Uma API configurada para serializar enums como strings produziria outro formato.

### Equivalente manual para estudo

```csharp
IList<ResponseTag> codes = expense.Tags
    .Select(tag => (ResponseTag)(int)tag.Value)
    .ToList();
```

O exemplo manual adota explicitamente a correspondência numérica usada no projeto. Ele ajuda a enxergar a conversão entre tipos distintos. O código do professor delega essa etapa ao AutoMapper.

**Limite do mapeamento.** Se `expense.Tags` contiver zero objetos, a expressão produzirá zero valores. Chamar `ToList()` ao final dessa expressão apenas materializaria o resultado vazio.

## 9. Como o GET se relaciona com o POST da aula 216?

| Decisão | Cadastro da despesa | Recuperação por ID |
|---|---|---|
| Origem | `RequestExpenseJson` | `Expense` |
| Entrada de tags | Enums do contrato de comunicação. | Ocorrências de `Domain.Entities.Tag`. |
| Operação central | `source.Tags.Distinct()` antes de criar as ocorrências. | `source.Tags.Select(tag => tag.Value)`. |
| Destino | Coleção de entidades associadas à despesa. | Lista de enums de comunicação em `ResponseExpenseJson`. |

`Distinct` decide quantos valores diferentes serão processados no cadastro. `Select` transforma cada elemento no valor correspondente durante a leitura. Com uma sequência que contenha duas ocorrências de Essencial, `Select` sozinho retornará dois valores de Essencial.

A aula não acrescenta `Distinct()` ao GET. Aplicá-lo como tentativa de corrigir uma coleção vazia não teria efeito. Também poderia ocultar duplicidades persistidas que merecem investigação na gravação.

## 10. Primeira execução — por que a resposta ainda vem vazia?

Após configurar o DTO e o mapa, o professor coloca um breakpoint em `GetExpenseByIdUseCase`, autentica a chamada no Swagger e consulta o ID 11. O servidor responde com sucesso, mas a lista de tags vem vazia.

O método abaixo retoma a estrutura das aulas 194 e 200. Os dois pontos indicados nos comentários são suficientes para separar um problema de consulta de um problema de mapeamento.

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

    // A. Inspecione expense.Tags.Count e os valores da entidade.
    var response = _mapper.Map<ResponseExpenseJson>(expense);

    // B. Inspecione response.Tags.Count e os códigos de comunicação.
    return response;
}
```

A variável intermediária `response` foi incluída para facilitar a inspeção. A mensagem de erro segue a nomenclatura ilustrativa das aulas anteriores.

| O que verificar | Primeira execução | Interpretação |
|---|---|---|
| O proprietário foi recuperado? | Sim. | A consulta pode usar a identidade autenticada. |
| A despesa foi localizada? | Sim, ID 11. | O ramo de recurso ausente não foi acionado. |
| Existem linhas em `Tags` para essa despesa? | Sim, duas. | Os vínculos persistidos existem. |
| Quantos elementos chegam ao ponto A? | Zero. | A coleção já está vazia antes do mapeamento. |
| O que aparece no Swagger? | `"tags": []` | A resposta reflete o que o mapa recebeu. |

O ponto A muda a investigação. Para descobrir por que as ocorrências não chegaram à entidade, o próximo arquivo a abrir é `ExpensesRepository`.

## 11. Consulta original e a diferença entre vazia e não carregada

Na aula 214, a coleção foi inicializada na entidade para permitir seu uso assim que um objeto `Expense` for criado.

```csharp
public ICollection<Tag> Tags { get; set; } = new List<Tag>();
```

Agora observe a consulta de leitura anterior à correção.

```csharp
async Task<Expense?> IExpensesReadOnlyRepository.GetById(
    User user, long id)
{
    return await _dbContext.Expenses
        .AsNoTracking()
        .FirstOrDefaultAsync(expense =>
            expense.Id == id && expense.UserId == user.Id);
}
```

Ela informa qual despesa buscar e para qual usuário. No cenário mostrado, não existe uma instrução de carregamento das tags, uma projeção que as consulte ou outro mecanismo configurado para preenchê-las.

Uma coleção inicializada pode apresentar `Count == 0` em duas situações com sentidos diferentes.

| Estado no banco | O que a consulta pediu | O que a aplicação pode observar |
|---|---|---|
| Nenhuma ocorrência associada. | Despesa e todas as tags. | Coleção vazia, resultado esperado. |
| Duas ocorrências associadas. | Somente a despesa, sem carregamento adicional. | Coleção inicializada e vazia, como no defeito da aula. |
| Duas ocorrências associadas. | Despesa e todas as tags. | Coleção com duas entidades. |

Essa análise pressupõe o contexto da gravação. Em outros projetos, `AutoInclude`, carregamento sob demanda ou entidades previamente rastreadas podem mudar o resultado observado. Uma coleção em memória, isoladamente, não prova que a consulta recuperou tudo.

## 12. Terceira mudança — solicitar a navegação com Include

O professor acrescenta uma chamada antes de `AsNoTracking()`.

```csharp
async Task<Expense?> IExpensesReadOnlyRepository.GetById(
    User user, long id)
{
    return await _dbContext.Expenses
        .Include(expense => expense.Tags)
        .AsNoTracking()
        .FirstOrDefaultAsync(expense =>
            expense.Id == id && expense.UserId == user.Id);
}
```

`Include(expense => expense.Tags)` solicita o carregamento antecipado, conhecido como **eager loading**, da navegação `Tags` junto com o resultado da consulta de despesas.

O EF Core já conhece a associação entre `Tags.ExpenseId` e `Expenses.Id`. Por isso a consulta em C# pode referenciar a navegação, sem repetir a condição de junção ou declarar no contexto uma propriedade pública `DbSet<Tag> Tags`.

### Por que manter o filtro de proprietário?

Na aula 216, o MacBook ficou vinculado ao usuário 1. Se outra pessoa autenticada informar o ID 11, o predicado precisa continuar exigindo `expense.UserId == user.Id`. Adicionar o `Include` amplia os dados de uma despesa autorizada, sem alterar quais despesas podem ser selecionadas.

No fluxo implementado anteriormente, a ausência de uma despesa acessível leva a `NotFoundException` e ao tratamento de `404 Not Found`. Essa regra vem das aulas anteriores. A demonstração da aula 217 usa o proprietário correto.

## 13. Como visualizar a consulta no banco

Uma forma de entender o efeito do carregamento é escrever uma consulta SQL equivalente para inspecionar os dados. O exemplo abaixo é didático e não representa uma captura do SQL emitido pelo EF Core.

```sql
SELECT
    e.Id AS ExpenseId,
    e.Title,
    t.Id AS TagId,
    t.`Value` AS TagValue
FROM Expenses AS e
LEFT JOIN Tags AS t ON t.ExpenseId = e.Id
WHERE e.Id = 11 AND e.UserId = 1
ORDER BY t.Id;
```

| ExpenseId | Title | TagId | TagValue |
|---:|---|---:|---:|
| 11 | MacBook | 1 | 1 |
| 11 | MacBook | 2 | 8 |

A consulta relacional apresenta duas linhas porque a mesma despesa tem duas ocorrências. Ao materializar o resultado de uma consulta de entidade com a coleção incluída, o EF Core organiza os dados em uma despesa que contém duas tags.

### Por que usar LEFT JOIN no exemplo?

Uma despesa sem classificações continua sendo um lançamento válido. A junção externa preserva a linha da despesa mesmo quando não existe uma tag correspondente. Nesse caso, os dados da dependente aparecem como `NULL` na linha SQL e a coleção da despesa fica vazia.

**Experimento complementar verificado em SQLite em memória.** Foram preparados o MacBook da demonstração, uma despesa sem tags e uma despesa de outra conta. Variando os parâmetros do filtro e o tipo de junção, foram obtidos os seguintes resultados.

| ID consultado | Usuário da consulta | Dados do cenário | Linhas com `LEFT JOIN` | Linhas com `INNER JOIN` |
|---:|---:|---|---:|---:|
| 11 | 1 | Duas classificações | 2 | 2 |
| 12 | 1 | Sem classificação | 1 | 0 |
| 13 | 1 | Pertence à conta 2 | 0 | 0 |
| 13 | 2 | Uma classificação, código 0 | 1 | 1 |
| 11 | 2 | Pertence à conta 1 | 0 | 0 |
| 99 | 1 | ID inexistente | 0 | 0 |

A despesa 12 evidencia o risco de usar uma junção interna nesse exemplo. Ela desapareceria do resultado mesmo pertencendo ao usuário consultado. Os IDs 12, 13 e 99 pertencem ao experimento complementar.

Essa verificação cobre a lógica relacional das junções e dos filtros. O SQL do provedor de produção e a materialização feita pelo EF Core precisam de verificação própria.

### Uma sutileza sobre FirstOrDefaultAsync

O operador escolhe a primeira **despesa** que atende ao filtro. A consulta deve preservar as tags dessa despesa. Se alguém acrescentar `LIMIT 1` ao final da junção manual acima, receberá apenas uma linha e perderá a segunda ocorrência.

O provedor pode, por exemplo, limitar a seleção da entidade principal em uma subconsulta e só depois associar as dependentes. Esse é um dos motivos para evitar tratar a consulta manual como reprodução literal do SQL da ferramenta.

## 14. Include significa obrigatoriamente um único JOIN?

A aula explica o custo da operação usando o exemplo de uma junção. A ideia central é que carregar entidades relacionadas exige buscar e organizar dados adicionais. A forma exata da consulta depende do provedor, da configuração e da estratégia adotada.

| Estratégia | Como os dados são obtidos | Quando considerar |
|---|---|---|
| Consulta única, `AsSingleQuery()` | No cenário relacional típico, uma instrução SQL combina principal e dependentes por junções. | Uma despesa com uma coleção pequena, como no exemplo. |
| Consulta dividida, `AsSplitQuery()` | O EF pode emitir comandos adicionais para as coleções incluídas. | Várias coleções volumosas que causam repetição excessiva de dados. |

Com uma despesa contendo duas tags, o custo é pequeno no exemplo. Agora imagine uma consulta que também inclua três anexos da mesma despesa. Em uma consulta única com duas coleções irmãs, cada tag pode ser combinada com cada anexo, produzindo seis linhas para uma única despesa.

Uma consulta dividida pode reduzir a repetição de colunas e linhas, mas envolve comandos adicionais e pode observar mudanças concorrentes entre eles. A escolha deve considerar o SQL e as medições do caso concreto. O professor não altera a estratégia de consulta nesta aula.

### A brincadeira sobre um EF “preguiçoso”

O professor usa essa expressão para explicar a economia de trabalho quando dados relacionados não são solicitados. **Lazy loading** tem um significado técnico específico. É o carregamento que pode disparar uma consulta quando uma navegação é acessada, desde que o mecanismo esteja habilitado.

| Modalidade | Quando os dados relacionados são solicitados |
|---|---|
| Antecipada | A consulta inicial declara `Include(e => e.Tags)`. |
| Explícita | O código chama, por exemplo, `context.Entry(expense).Collection(e => e.Tags).LoadAsync()` sobre uma despesa rastreada. |
| Sob demanda | O acesso à navegação pode iniciar um carregamento se a aplicação tiver configurado esse recurso. |

Uma navegação que permanece vazia após o acesso não demonstra que o carregamento sob demanda esteja ativo. A correção efetiva da aula utiliza carregamento antecipado.

## 15. Quando utilizar ThenInclude

`Include` inicia um caminho a partir da entidade principal. `ThenInclude` continua o caminho a partir da navegação escolhida no passo anterior. Quando o passo anterior é uma coleção, a próxima expressão recebe um dos seus elementos.

| Membro | Natureza | O que fazer |
|---|---|---|
| `Expense.Amount` | Valor escalar | Disponível ao materializar a entidade normalmente. |
| `Expense.PaymentType` | Enum escalar | Pode ser lido diretamente. |
| `Expense.Tags` | Navegação de coleção | `Include(e => e.Tags)`. |
| `Tag.Value` | Enum escalar | Ler ou projetar `tag.Value` após obter a tag. |
| `Tag.Category`, se existisse | Navegação para outra entidade | `ThenInclude(tag => tag.Category)` se a categoria fosse necessária. |

No CashFlow atual, para responder com os códigos `1` e `8` basta carregar `Expense.Tags`. Um trecho como `ThenInclude(tag => tag.Value)` seria inadequado, pois `Value` é um campo escalar.

### Exemplo hipotético com dois caminhos

Imagine outro sistema no qual cada ocorrência de tag tenha duas navegações adicionais. Uma aponta para a categoria cadastrada e a outra para o usuário que aplicou a classificação.

```mermaid
flowchart TD
    E["Expense"] --> T["Tags"]
    T --> C["Category"]
    T --> U["AppliedBy"]
```

```csharp
// Modelo hipotético. Esses dois membros não fazem parte de Tag no CashFlow.
var expense = await context.Expenses
    .Include(e => e.Tags)
        .ThenInclude(tag => tag.Category)
    .Include(e => e.Tags)
        .ThenInclude(tag => tag.AppliedBy)
    .AsNoTracking()
    .FirstOrDefaultAsync(e =>
        e.Id == expenseId && e.UserId == loggedUser.Id);
```

Depois de `ThenInclude(tag => tag.Category)`, o próximo `ThenInclude` continuaria a partir de `Category`. Para acessar outra navegação da própria tag, a expressão precisa voltar ao caminho `Expense.Tags`. Por isso o `Include` inicial aparece duas vezes.

O EF Core costuma combinar os caminhos comuns ao gerar o SQL. Duas chamadas que começam pela mesma propriedade não garantem duas junções independentes com a mesma tabela.

### E a propriedade Tag.Expense utilizada na explicação?

O professor usa a referência à despesa para ilustrar o encadeamento e remove o exemplo ao final. Na relação real, `Tag.Expense` é a navegação inversa de `Expense.Tags`. O EF Core pode ligar os dois lados ao materializar o relacionamento, processo conhecido como *relationship fixup*.

Voltar de `Expense` para `Tags` e imediatamente de volta à mesma `Expense` é redundante para obter os códigos. O EF Core pode rejeitar um caminho circular em uma consulta sem rastreamento. Para aprender o encadeamento, é mais claro avançar até uma entidade diferente, como no exemplo hipotético.

## 16. Por que o repositório tem dois métodos GetById?

A classe `ExpensesRepository` atende a contratos diferentes. O projeto já utilizava implementações explícitas para separar a consulta destinada à leitura daquela que prepara uma alteração.

| Contrato | Objetivo | Política adotada |
|---|---|---|
| `IExpensesReadOnlyRepository.GetById` | Consultar uma despesa e montar a resposta. | Usar `AsNoTracking()`. |
| `IExpensesUpdateOnlyRepository.GetById` | Recuperar a despesa e suas associações para uma alteração. | Manter o rastreamento padrão do contexto. |

Os dois métodos precisam conhecer a mesma composição da despesa. Se simplesmente copiássemos `Include(e => e.Tags)`, uma futura inclusão teria de ser mantida nos dois locais.

Outra solução seria chamar o método de leitura dentro do de atualização. No desenho atual, isso faria o fluxo de edição receber uma entidade consultada sem rastreamento. O professor extrai apenas o trecho comum e deixa a escolha do rastreamento para cada método.

A implementação explícita explica a presença do nome da interface na declaração. O método selecionado depende do tipo de referência pelo qual o consumidor acessa o repositório.

```csharp
// Dentro de um exemplo que já recebeu as duas interfaces por injeção.
var forReading = await readRepository.GetById(user, id);
var forEditing = await updateRepository.GetById(user, id);
```

As duas variáveis representam chamadas alternativas para fins de comparação. O endpoint GET utiliza apenas o contrato de leitura.

## 17. Extraindo a consulta para GetFullExpense

O método privado criado na aula concentra a seleção da entidade de origem e das navegações necessárias.

```csharp
using System.Collections.Generic;
using CashFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

// Dentro de ExpensesRepository
private IIncludableQueryable<Expense, ICollection<Tag>> GetFullExpense()
{
    return _dbContext.Expenses
        .Include(expense => expense.Tags);
}
```

O tipo acima é inferido a partir da assinatura de `Include` e da declaração de `Expense.Tags` como `ICollection<Tag>`. Se o tipo declarado dessa propriedade mudar, o segundo argumento genérico também poderá mudar.

| Parte da assinatura | Significado |
|---|---|
| `Expense` | Entidade principal que a consulta produzirá. |
| `ICollection<Tag>` | Tipo da navegação incluída no último passo. |
| `IIncludableQueryable<TEntity, TProperty>` | Interface de consulta que preserva a informação da navegação para permitir `ThenInclude`. |
| `IQueryable<Expense>` | Contrato mais geral que permite continuar compondo a consulta de despesas. |

O nome `GetFullExpense` pode dar a impressão de que uma despesa já foi recuperada. Observe que o método não recebe ID nem usuário e não chama uma operação terminal. Ele devolve **uma consulta que ainda será filtrada e executada**.

### A técnica do Visual Studio

Durante a extração, o professor começa com `void` e escreve um `return` com a expressão de consulta. Essa declaração provisória gera um erro porque um método `void` não pode devolver aquele valor. Ele abre as ações rápidas do editor, aceita a sugestão para corrigir o retorno e organiza as diretivas `using`.

Uma alternativa é deixar o compilador inferir o tipo de uma variável local e consultá-lo no editor.

```csharp
var query = _dbContext.Expenses.Include(e => e.Tags);
```

Ao passar o ponteiro sobre `var` ou `query`, o editor pode mostrar o tipo inferido. A palavra `var` é válida para essa variável local. O método comum precisa declarar um tipo de retorno.

### Complemento — quando retornar apenas IQueryable

Se os chamadores precisarem aplicar filtros e decidir o rastreamento, uma assinatura mais geral também funciona.

```csharp
private IQueryable<Expense> GetFullExpense()
{
    return _dbContext.Expenses.Include(e => e.Tags);
}
```

Essa versão preserva o `Include` já configurado, mas o tipo de retorno deixa de informar qual foi a última navegação. O chamador perde a possibilidade de continuar diretamente com um `ThenInclude` a partir desse retorno. A opção é útil se os caminhos de carregamento devem permanecer inteiramente dentro do método privado.

As duas assinaturas são alternativas. Use apenas uma delas no repositório.

## 18. Repositório após a refatoração

O trecho abaixo reúne os três métodos envolvidos. Foram omitidos o construtor e os demais membros da classe, que continuam atendendo aos contratos existentes. `Tag` refere-se à entidade de domínio.

```csharp
// Usings relevantes no arquivo do repositório
using System.Collections.Generic;
using System.Threading.Tasks;
using CashFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

// Membros dentro da classe ExpensesRepository
private IIncludableQueryable<Expense, ICollection<Tag>> GetFullExpense()
{
    return _dbContext.Expenses
        .Include(expense => expense.Tags);
}

async Task<Expense?> IExpensesReadOnlyRepository.GetById(
    User user, long id)
{
    return await GetFullExpense()
        .AsNoTracking()
        .FirstOrDefaultAsync(expense =>
            expense.Id == id && expense.UserId == user.Id);
}

async Task<Expense?> IExpensesUpdateOnlyRepository.GetById(
    User user, long id)
{
    return await GetFullExpense()
        .FirstOrDefaultAsync(expense =>
            expense.Id == id && expense.UserId == user.Id);
}
```

```mermaid
flowchart TD
    A["GetFullExpense inclui Tags"] --> B["Leitura com AsNoTracking"]
    A --> C["Atualização com rastreamento padrão"]
    B --> D["Filtrar por ID e proprietário e executar"]
    C --> D
    D --> E["Despesa com tags ou null"]
```

O diagrama apresenta dois caminhos alternativos. Cada chamada passa por uma das implementações. O corpo do método privado fica restrito ao repositório, pois sua consulta inicial ainda não contém o filtro de proprietário.

**Ponto de revisão de código.** Se alguém criar um terceiro consumidor de `GetFullExpense()`, deverá aplicar os filtros de acesso antes de materializar o resultado. O nome do método não implica que essa verificação já tenha ocorrido.

## 19. Include e AsNoTracking resolvem problemas diferentes

`Include` responde a **quais entidades relacionadas devem ser carregadas**. `AsNoTracking` responde a **como o contexto deve acompanhar as entidades materializadas pela consulta**.

A comparação abaixo considera uma despesa com duas classificações, um contexto novo com rastreamento padrão habilitado e ausência de carregamento adicional.

| Consulta | Tags no resultado esperado | O contexto passa a rastrear as entidades retornadas? |
|---|---:|---|
| Sem `Include`, com `AsNoTracking` | 0 | Não. |
| Com `Include` e `AsNoTracking` | 2 | Não. |
| Sem `Include`, com rastreamento padrão | 0 | Sim, a despesa. |
| Com `Include` e rastreamento padrão | 2 | Sim, a despesa e as tags. |

A segunda linha é a solução do GET. A quarta representa o caminho de atualização adotado pelo professor.

### A ordem das chamadas

As duas expressões seguintes produzem a mesma intenção de leitura neste cenário.

```csharp
var queryA = _dbContext.Expenses
    .Include(e => e.Tags)
    .AsNoTracking();

var queryB = _dbContext.Expenses
    .AsNoTracking()
    .Include(e => e.Tags);
```

Ambas ainda precisam do filtro da despesa e do proprietário antes da execução. A equivalência não autoriza reordenar indiscriminadamente todos os operadores LINQ.

Há uma sutileza de tipos. Se for necessário usar `ThenInclude`, mantenha-o imediatamente após o `Include` ou `ThenInclude` que fornece a navegação de partida. `AsNoTracking()` devolve `IQueryable<TEntity>` e, se colocado no meio dessa cadeia, pode impedir a resolução do próximo `ThenInclude`.

### Por que omitir AsNoTracking no fluxo de edição?

O contexto padrão acompanha as entidades consultadas e pode detectar mudanças antes de salvar. Se o projeto tiver alterado o padrão global para `NoTracking`, a ausência de `AsNoTracking()` será insuficiente para garantir o rastreamento. Nesse caso, avalie o uso explícito de `AsTracking()` na consulta de edição.

Também é possível anexar entidades desconectadas em operações específicas. A escolha da aula simplifica o trabalho com uma despesa já carregada e seus vínculos. A gravação não demonstra a atualização dessas tags.

## 20. Em qual linha o banco é consultado?

Em uma consulta EF Core, o tipo de retorno de cada etapa ajuda a separar a construção da execução.

```csharp
var withTags = GetFullExpense();

var readOnly = withTags.AsNoTracking();

var filtered = readOnly.Where(expense =>
    expense.Id == id && expense.UserId == user.Id);

var expense = await filtered.FirstOrDefaultAsync();
```

| Variável | Tipo relevante | O que aconteceu |
|---|---|---|
| `withTags` | `IIncludableQueryable<Expense, ICollection<Tag>>` | A consulta conhece a navegação necessária. |
| `readOnly` | `IQueryable<Expense>` | O rastreamento foi desabilitado para a consulta. |
| `filtered` | `IQueryable<Expense>` | A expressão contém as restrições de ID e proprietário. |
| `expense` | `Expense?` | A execução produziu a despesa ou `null`. |

`FirstOrDefaultAsync()` inicia a execução da consulta. O `await` aguarda o resultado de `Task<Expense?>`. No exemplo do repositório, o predicado foi passado diretamente a `FirstOrDefaultAsync`. Aqui ele foi separado com `Where` para facilitar a leitura das etapas.

A chamada a `ToListAsync()` usada em uma listagem também materializa resultados, agora em uma coleção. Outras operações, como `AnyAsync`, `CountAsync` ou a enumeração da consulta, também podem provocar execução. Inspecionar uma consulta no depurador com uma visualização que a enumere pode disparar SQL antes da linha que se pretendia estudar.

### Por que GetFullExpense não precisa ser async?

O método apenas combina a origem com o carregamento desejado. Não há resultado de banco para aguardar nesse trecho. Essa composição permite que `GetById` acrescente os filtros e a política de rastreamento no mesmo objeto de consulta antes da execução.

Materializar todas as despesas com `ToListAsync()` dentro do método privado e aplicar o filtro de proprietário depois transferiria dados desnecessários e deslocaria a filtragem para a memória. Mantenha o filtro na consulta executada pelo provedor.

### Dois usos diferentes de Select

| Expressão | Onde o trabalho é descrito |
|---|---|
| `expense.Tags.Select(t => t.Value)` no mapa da aula | LINQ sobre objetos já materializados. A coleção precisa estar disponível. |
| `context.Expenses.Select(e => new { e.Id, ... })` antes de executar | Expressão de consulta que o provedor tenta traduzir para buscar os dados solicitados. |

Ambas podem adiar trabalho até a enumeração. Somente a segunda, nesse exemplo, ainda faz parte da consulta ao banco.

## 21. Segunda execução no Swagger

O professor inicia a API com F5 e repete a consulta à despesa 11 usando a conta proprietária. Agora o caminho de leitura passa por `GetFullExpense`.

| Etapa para reproduzir | O que observar |
|---|---|
| Autorizar a chamada no Swagger e executar o GET com ID 11. | A chamada chega a `GetExpenseByIdUseCase`. |
| Avançar com F10 até obter a identidade autenticada. | O serviço fornece o proprietário. |
| Entrar no repositório com F11. | O método selecionado pertence ao contrato de leitura. |
| Entrar em `GetFullExpense()`. | A expressão inclui `Expense.Tags`. |
| Executar `FirstOrDefaultAsync` após `AsNoTracking()`. | A despesa retorna com duas ocorrências. |
| Inspecionar os valores e continuar com F5. | O Swagger mostra os códigos `1` e `8`. |

O dado decisivo é a mudança de `Tags.Count` de zero para dois **na entidade devolvida pelo repositório**. A seguir, a presença dos valores `1` e `8` no corpo confirma que o mapa selecionou as classificações esperadas.

A ordem `[1, 8]` foi observada na demonstração. Sem uma ordenação contratada, um teste que receba `[8, 1]` deve comparar os valores sem depender da posição. Se a interface exigir uma sequência específica, defina explicitamente o critério de ordenação.

## 22. Complemento — como inspecionar a consulta e avaliar uma projeção

Para examinar o SQL associado à expressão de leitura, use `ToQueryString()` antes de executar a consulta. O exemplo pressupõe um provedor relacional compatível.

```csharp
var query = GetFullExpense()
    .AsNoTracking()
    .Where(e => e.Id == id && e.UserId == user.Id);

var sqlForDebugging = query.ToQueryString();
var result = await query.FirstOrDefaultAsync();
```

Compare a expressão com e sem `Include`. Procure a referência à tabela `Tags` e confirme que o filtro de proprietário continua presente.

`ToQueryString()` serve para depuração. A saída representa a expressão naquele ponto. Como `FirstOrDefaultAsync()` vem depois, o comando final pode incluir uma limitação de linhas que ainda não aparece na string. Para observar os comandos efetivamente enviados, consulte os logs de banco do EF Core no ambiente de desenvolvimento. Evite divulgar credenciais e parâmetros sensíveis.

### Alternativa de leitura quando só interessam os códigos

Em uma consulta dedicada ao retorno de poucos campos, uma projeção pode pedir os códigos diretamente ao provedor.

```csharp
var detail = await _dbContext.Expenses
    .Where(e => e.Id == id && e.UserId == user.Id)
    .Select(e => new
    {
        e.Id,
        e.Title,
        Tags = e.Tags.Select(tag => (int)tag.Value).ToList()
    })
    .FirstOrDefaultAsync();
```

Esse exemplo produz um objeto anônimo com três campos. A navegação `e.Tags` aparece dentro da própria projeção e informa ao provedor quais dados relacionados são necessários. A consulta não precisa materializar todo o grafo de entidades com `Include` para depois extrair os códigos.

A versão do curso entrega `Expense` pelo contrato do repositório e realiza o mapeamento no caso de uso. Usar a projeção acima exigiria decidir onde ficará o contrato desse resultado e verificar a tradução no provedor utilizado. Ela também não substitui a necessidade de uma entidade rastreada no fluxo de edição da aula.

## 23. Complemento — testes que detectam o defeito original

A gravação termina com uma verificação manual no Swagger. Os testes abaixo são propostas para estender o material da aula 200. Eles pressupõem os helpers, os namespaces e uma fixture compatíveis com a solução.

### 23.1. Teste do mapa com ID diferente do código

Use as duas ocorrências observadas no cadastro. O segundo objeto é indispensável neste exemplo porque seu `Id` e seu `Value` são diferentes.

```csharp
using System.Linq;
using CashFlow.Communication.Responses;
using CashFlow.Domain.Entities;
using Xunit;
using DomainTag = CashFlow.Domain.Enums.Tag;
using TagEntity = CashFlow.Domain.Entities.Tag;

// Método dentro da classe de testes que possui acesso a MapperBuilder.
[Fact]
public void Should_Map_Tag_Values_Instead_Of_Row_Ids()
{
    var expense = new Expense { Id = 11, Title = "MacBook" };

    expense.Tags.Add(new TagEntity
    {
        Id = 1,
        ExpenseId = expense.Id,
        Expense = expense,
        Value = (DomainTag)1
    });

    expense.Tags.Add(new TagEntity
    {
        Id = 2,
        ExpenseId = expense.Id,
        Expense = expense,
        Value = (DomainTag)8
    });

    var mapper = MapperBuilder.Build();
    var response = mapper.Map<ResponseExpenseJson>(expense);

    var codes = response.Tags
        .Select(tag => (int)tag)
        .OrderBy(code => code)
        .ToArray();

    Assert.Equal(new[] { 1, 8 }, codes);
}
```

O teste falha se a resposta contiver `[1, 2]`, `[11, 11]` ou uma coleção vazia. Ele também verifica a multiplicidade, pois o resultado não aplica `Distinct()` antes da comparação.

**O que esse teste não alcança?** A despesa foi montada com as tags prontas. Mesmo que alguém apague `Include` do repositório, o mapa continua recebendo duas entidades nesse teste. Para reproduzir a falha original, precisamos passar pela consulta real.

### 23.2. Teste de integração da resposta HTTP

Prepare uma despesa pertencente à conta representada por `_token`. Grave duas tags com códigos conhecidos, 1 e 8. Use o identificador realmente gerado na fixture, representado por `_expenseId`. A requisição deve consultar os dados em outro escopo de contexto, sem depender da instância usada na preparação.

```csharp
[Fact]
public async Task Should_Return_The_Stored_Tag_Codes()
{
    using var result = await DoGet(
        requestUri: $"api/expenses/{_expenseId}",
        token: _token);

    Assert.Equal(HttpStatusCode.OK, result.StatusCode);

    using var body = await result.Content.ReadAsStreamAsync();
    using var document = await JsonDocument.ParseAsync(body);

    var root = document.RootElement;
    Assert.Equal(_expenseId, root.GetProperty("id").GetInt64());

    var tags = root.GetProperty("tags");
    Assert.Equal(JsonValueKind.Array, tags.ValueKind);

    var codes = tags.EnumerateArray()
        .Select(tag => tag.GetInt32())
        .OrderBy(code => code)
        .ToArray();

    Assert.Equal(new[] { 1, 8 }, codes);
}
```

O exemplo usa `System.Net`, `System.Text.Json`, `System.Linq`, `System.Threading.Tasks` e xUnit. O método `DoGet` segue o helper da aula 200. Se a fixture existente preparar uma despesa sem classificações, adicione um cenário específico com duas tags antes de aplicar essa asserção.

A primeira resposta da aula passaria na verificação de status, de ID e de tipo de JSON. Ela falharia na comparação dos códigos. É essa última asserção que protege o comportamento recuperado na aula.

### 23.3. Cenários de regressão

| Cenário | O que verificar | Erro que pode revelar |
|---|---|---|
| Despesa do proprietário com tags 1 e 8 | `200`, ID correto e exatamente os dois códigos. | Carregamento ausente ou seleção da propriedade errada. |
| Despesa do proprietário sem tags | `200` e array vazio. | Junção que exclui lançamentos sem classificação ou resposta nula. |
| Despesa com a tag Saúde | `200` e `[0]`. | Descarte indevido do código zero. |
| ID pertencente a outra conta | `404` conforme o contrato atual. | Falta do filtro de proprietário. |
| ID inexistente | `404`. | Tratamento incorreto do resultado nulo. |
| Consulta de listagem | O formato resumido permanece estável. | Alteração acidental do contrato de listagem. |
| Consulta pelo repositório de atualização | Tags carregadas e alteração acompanhada pelo contexto esperado. | Uso indevido de `AsNoTracking` no trecho compartilhado. |

Para validar a tradução SQL e o comportamento da base de produção, execute os testes com uma instância isolada do mesmo provedor MySQL. O provedor EF Core InMemory pode ajudar em testes de aplicação, mas não comprova a tradução relacional dessas consultas.

## 24. Roteiro de diagnóstico para uma coleção vazia

Diante de um `200 OK` com o campo `tags` inesperado, verifique o caminho dos dados nesta ordem.

| Evidência | Próximo passo |
|---|---|
| A resposta nem contém a propriedade `tags`. | Confirme o DTO usado no endpoint e a configuração de serialização. |
| A consulta SQL não encontra ocorrências para a despesa. | Verifique a conexão, a conta, o ID e a persistência do cadastro. |
| A tabela contém as ocorrências, mas `expense.Tags.Count` é zero antes do mapa. | Revise o `GetById` da interface efetivamente chamada e o carregamento da navegação. |
| A entidade contém duas tags e o DTO fica vazio. | Confira o perfil registrado e o mapa `Expense` para `ResponseExpenseJson`. |
| O DTO contém `[1, 2]` para o MacBook. | Verifique se alguém selecionou `tag.Id` no lugar de `tag.Value`. |
| O DTO contém `[1, 8]`, mas o JSON apresenta outro formato. | Examine a serialização de enums, os nomes das propriedades e o objeto retornado pelo controller. |
| O resultado muda quando outras consultas são executadas antes. | Repita em um contexto novo e investigue rastreamento, carregamento automático e sincronização das navegações. |

A regra prática é procurar o primeiro ponto em que os dados observados divergem do estado esperado. No caso da gravação, a divergência já existia no retorno do repositório.

## 25. Exercícios de revisão

1. Por que o professor acrescenta `Tags` ao `ResponseExpenseJson` e mantém a listagem resumida?
2. Qual diferença existe entre declarar uma propriedade como `IList<Tag>` e inicializá-la com `new List<Tag>()`?
3. Uma propriedade inicializada com `[]` prova que a consulta carregou as tags? Justifique.
4. A ocorrência de tag tem `Id = 2`, `ExpenseId = 11` e `Value = 8`. Qual número deve aparecer na resposta e por quê?
5. Qual é o tipo da sequência produzida por `expense.Tags.Select(tag => tag.Value)` antes da conversão para o contrato de comunicação?
6. Por que adicionar `ToList()` ao final do `Select` em memória não corrige a primeira resposta?
7. Qual observação no breakpoint indicou que o problema precisava ser investigado antes do AutoMapper?
8. Uma despesa tem duas tags. Por que uma junção pode retornar duas linhas enquanto o endpoint devolve um objeto?
9. Qual problema uma junção interna pode causar para uma despesa sem classificações?
10. Qual é a diferença entre solicitar `Include` e utilizar lazy loading?
11. Quando faz sentido usar `ThenInclude`? Por que `Tag.Value` não precisa dele?
12. Se uma tag tivesse duas navegações independentes, como solicitar ambas a partir da despesa?
13. O que o segundo parâmetro genérico de `IIncludableQueryable<Expense, ICollection<Tag>>` representa?
14. Por que o professor extrai `GetFullExpense()` e mantém `AsNoTracking()` no método de leitura?
15. É possível trazer as tags com `AsNoTracking()`? O que muda se ele vier antes de `Include`?
16. Em qual etapa a consulta ao banco é disparada e que papel o `await` desempenha?
17. Por que um teste de mapa que prepara `expense.Tags` manualmente pode passar mesmo que o GET esteja com defeito?
18. Que verificações devem ser acrescentadas ao teste HTTP para detectar o problema sem depender da ordem dos códigos?

<details>
<summary><strong>Gabarito comentado — 18 respostas</strong></summary>

1. **Os contratos atendem a necessidades diferentes.** A listagem identifica os lançamentos. O detalhe deve mostrar as classificações daquela compra específica.
2. **Contrato e implementação.** `IList<Tag>` define as operações acessíveis pela propriedade. `new List<Tag>()` cria um objeto concreto compatível com esse contrato.
3. **Não.** O inicializador cria uma coleção utilizável mesmo quando a consulta busca apenas as colunas da despesa.
4. **8.** O cliente precisa da classificação Educação. O código 2 identifica a linha dependente e 11 identifica a despesa.
5. **`IEnumerable<CashFlow.Domain.Enums.Tag>`.** Cada elemento é o valor de domínio extraído de uma ocorrência.
6. **A fonte já está vazia.** Materializar uma sequência sem elementos produz uma lista vazia. O mapa em memória não altera a consulta já executada.
7. **A entidade possuía zero tags antes do mapa.** Como o banco continha duas linhas, o repositório passou a ser o ponto prioritário de investigação.
8. **A relação é um para muitos.** O resultado relacional combina a mesma despesa com cada ocorrência. O EF Core reúne as dependentes na navegação da entidade principal.
9. **A despesa pode desaparecer.** Sem uma linha associada, a junção interna não produz um par. A junção externa preserva a principal.
10. **O momento de solicitar os dados muda.** `Include` declara antecipadamente o que deve ser carregado. Lazy loading depende de configuração e pode consultar o banco ao acessar a propriedade.
11. **Para avançar por outra navegação.** O código da classificação já é um valor escalar da entidade carregada. Ele pode ser lido diretamente.
12. **Defina dois caminhos com a mesma raiz.** Comece ambos com `Include(e => e.Tags)` e direcione cada `ThenInclude` para a navegação correspondente.
13. **O tipo da última propriedade incluída.** A informação permite que a chamada seguinte saiba de onde continuar o caminho.
14. **A composição da despesa é compartilhada.** O rastreamento muda conforme o propósito da operação. Colocar `AsNoTracking` no método comum também afetaria a consulta de edição.
15. **Sim.** O rastreamento e o carregamento são decisões independentes. No exemplo simples, a troca de posição conserva o resultado. Ao encadear níveis, mantenha `ThenInclude` junto do caminho anterior.
16. **`FirstOrDefaultAsync` inicia a execução.** `await` aguarda o resultado assíncrono. `ToListAsync` também materializaria uma consulta, com retorno de coleção.
17. **O teste entrega as tags prontas.** Ele não passa pela consulta de persistência que deveria preencher a navegação.
18. **Compare o ID, o tipo do campo e o conjunto de valores com a quantidade correta.** Ordene os códigos e compare o array completo com `[1, 8]`. Assim, a ordem não interfere e elementos ausentes, extras ou repetidos continuam detectáveis.

</details>

## 26. Mapa mental e conclusão

```mermaid
mindmap
  root((Despesa por ID))
    Contrato de detalhes
      IList de enums
      Coleção vazia é válida
    Consulta
      ID e proprietário
      Include de Tags
      ThenInclude para novos níveis
    Reutilização
      GetFullExpense
      Leitura sem rastreamento
      Edição rastreada
    Execução
      FirstOrDefaultAsync
      Entidade ou null
    Resposta
      Select de Value
      AutoMapper
      Códigos 1 e 8
```

A correção pode ser lembrada com duas perguntas. **O repositório trouxe as ocorrências?** No exemplo do MacBook, `Include(e => e.Tags)` fez a coleção passar de zero para duas entidades. **O mapa escolheu o dado certo de cada ocorrência?** Com `Select(tag => tag.Value)`, o cliente recebeu Essencial e Educação pelos códigos `1` e `8`.

Essas perguntas também orientam os testes. Um teste do mapa protege a escolha do campo. Um teste que executa o GET com dados previamente gravados protege o caminho completo até o JSON.

### Referências técnicas

- [EF Core — Carregamento antecipado, Include e caminhos relacionados](https://learn.microsoft.com/en-us/ef/core/querying/related-data/eager)
- [EF Core — Sobrecargas de ThenInclude](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.entityframeworkqueryableextensions.theninclude?view=efcore-10.0)
- [EF Core — Interface IIncludableQueryable](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.query.iincludablequeryable-2?view=efcore-10.0)
- [EF Core — Consultas com e sem rastreamento](https://learn.microsoft.com/en-us/ef/core/querying/tracking)
- [EF Core — Navegações inversas e sincronização de relações](https://learn.microsoft.com/en-us/ef/core/change-tracking/relationship-changes)
- [EF Core — Consultas únicas e divididas](https://learn.microsoft.com/en-us/ef/core/querying/single-split-queries)
- [EF Core — Carregamento sob demanda](https://learn.microsoft.com/en-us/ef/core/querying/related-data/lazy)
- [EF Core — Carregamento explícito](https://learn.microsoft.com/en-us/ef/core/querying/related-data/explicit)
- [EF Core — Construção e execução das consultas](https://learn.microsoft.com/en-us/ef/core/querying/how-query-works)
- [EF Core — Execução assíncrona](https://learn.microsoft.com/en-us/ef/core/miscellaneous/async)
- [EF Core — Finalidade de ToQueryString](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.entityframeworkqueryableextensions.toquerystring?view=efcore-10.0)
- [EF Core — Registro dos comandos executados](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/simple-logging)
- [EF Core — Projeções e consultas eficientes](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying)
- [EF Core — Estratégias para testar consultas](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
- [AutoMapper — Listas e coleções](https://docs.automapper.io/en/stable/Lists-and-arrays.html)
- [AutoMapper — Projeção de membros com MapFrom](https://docs.automapper.io/en/stable/Projection.html)
- [LINQ — Enumerable.Select e execução adiada](https://learn.microsoft.com/en-us/dotnet/api/system.linq.enumerable.select?view=net-10.0)
- [.NET — Interface IList](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.ilist-1?view=net-10.0)
- [C# — Expressões de coleção](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions)
- [C# — Implementação explícita de interfaces](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/interfaces/explicit-interface-implementation)
- [System.Text.Json — Personalização da serialização de enums](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/customize-properties)
- [EF Core — Ciclo em caminho de inclusão sem rastreamento](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.diagnostics.corestrings.includewithcycle?view=efcore-10.0)
- [Visual Studio — Ações rápidas e correções sugeridas](https://learn.microsoft.com/en-us/visualstudio/ide/quick-actions?view=vs-2022)
