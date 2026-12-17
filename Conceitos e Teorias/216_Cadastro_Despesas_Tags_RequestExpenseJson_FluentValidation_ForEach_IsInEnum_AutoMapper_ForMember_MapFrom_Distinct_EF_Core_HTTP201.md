# Aula 216 — Cadastro de despesas com tags no CashFlow

> **Objetivo**  
> Acompanhar o caminho de `"tags": [1, 8]` desde a requisição HTTP até as duas linhas em `Tags`. Ao final, você deve conseguir explicar por que uma lista vazia é válida, como barrar um código inexistente e em que momento remover classificações repetidas.
>
> **Resultado demonstrado**  
> O professor registra uma despesa intitulada **MacBook**, com valor de **R$ 3.600,00**, tipo de pagamento `1` e classificações Essencial e Educação. A API responde `201 Created` com o título. No MySQL, a despesa recebe `Id = 11` e `UserId = 1`. As duas linhas de `Tags` têm `ExpenseId = 11` e valores `1` e `8`.
>
> **Fonte e escopo**  
> Transcrição de cerca de 19min10s. Os trechos de C# foram reconstruídos a partir da narração e das aulas anteriores. A grafia dos membros do enum, a chave do recurso de erro, a data do JSON e alguns nomes de classes auxiliares são ilustrativos. O professor demonstra o cadastro com dois valores distintos. Os testes de valores inválidos e repetidos apresentados neste material são propostas de estudo. Não houve compilação ou execução independente da API.

**Leituras relacionadas**

- [Aula 214 — O enum, a entidade Tag e a coleção Expense.Tags](214_Tags_Despesas_Enum_Tag_Entidade_Tag_ExpenseId_ICollection_Relacionamento_OneToMany_EF_Core.md)
- [Aula 215 — Criação da tabela Tags e da FK para Expenses](215_Migration_Tags_Expenses_DbSet_OnModelCreating_ToTable_ModelSnapshot_Up_Down_Cascade_MigrateAsync.md)
- [Aula 63 — FluentValidation e construção de regras](63_FluentValidation_RuleFor_sintaxe_fluente_e_ValidationResult.md)
- [Aula 68 — Mensagens de erro em arquivos de recursos](68_Resource_File_mensagens_de_erro_hardcoded_e_reutilizacao.md)
- [Aula 107 — Profile, CreateMap e registro do AutoMapper](107_AutoMapper_Profile_CreateMap_e_registro_DI_na_Application.md)
- [Aula 193 — Associação da despesa ao usuário autenticado](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md)
- [Aula 196 — Testes unitários do cadastro de despesas](196_Testes_Unitarios_RegisterExpenseUseCase_LoggedUserBuilder_ExpensesWriteOnlyRepositoryBuilder_Success_Error_Title_Empty.md)

## 1. Três entradas que exigem decisões diferentes

Imagine que o cliente envie os seguintes valores para classificar a compra de um computador.

| Entrada | Decisão esperada | O que deve chegar à persistência |
|---|---|---|
| `[]` | Aceitar a despesa sem classificações. | Uma despesa e nenhuma tag. |
| `[1, 8, 1]` | Aceitar a despesa e eliminar a repetição. | Uma despesa e duas tags distintas. |
| `[1, 25, 8]` | Rejeitar o cadastro porque `25` é inválido. | Nenhuma despesa nova e nenhuma tag nova. |

Nos três casos, considere os demais campos válidos. O primeiro exemplo testa a **opcionalidade**. O segundo testa a **unicidade dentro de uma despesa**. O terceiro testa a **validade das opções**.

Essa distinção resolve uma dúvida deixada na aula 214. O professor escolheu aceitar valores válidos repetidos e gravar cada classificação uma única vez. Um valor desconhecido, por outro lado, invalida a requisição inteira. Descartar silenciosamente o `25` alteraria a intenção do cliente sem avisá-lo.

## 2. Roteiro da gravação

| Trecho | Ponto da implementação | Pergunta para acompanhar |
|---|---|---|
| 00:00–02:10 | Enum e `RequestExpenseJson.Tags` | O que o cliente pode enviar? |
| 02:10–05:19 | Validação dos valores | Como um enum pode conter `25`? |
| 05:19–07:53 | `RuleFor`, `ForEach` e `IsInEnum` | Qual regra é executada para cada item? |
| 07:53–10:26 | Diferença entre origem e destino | Por que duas propriedades chamadas `Tags` ainda exigem configuração? |
| 10:26–12:57 | Mapeamento do elemento | Como um valor vira uma instância de `Tag`? |
| 12:57–15:59 | Remoção de duplicidades | Em qual coleção o `Distinct()` é aplicado? |
| 15:59–17:13 | Login e cadastro pelo Swagger | Quais valores foram enviados? |
| 17:13–18:05 | Depuração, gravação e resposta | Quando aparecem as duas entidades? |
| 18:05–18:58 | Inspeção do MySQL | Qual chave comprova a associação? |
| 18:58–19:10 | Próxima aula | O que ainda falta no GET por ID? |

## 3. Quais são as três alterações anunciadas?

O professor começa mostrando uma preparação já feita em `CashFlow.Communication`. Ele cria o enum usado na comunicação e acrescenta a lista de classificações à requisição. A seguir, conta três alterações no processamento.

| Etapa | Local | Responsabilidade |
|---|---|---|
| Preparação | `Communication.Enums.Tag` e `RequestExpenseJson` | Receber uma lista de códigos. |
| 1 | `ExpenseValidator` | Verificar se cada código pertence ao enum. |
| 2 | `AutoMapping`, mapa do elemento | Transformar um enum de comunicação em uma entidade de tag com `Value` preenchido. |
| 3 | `AutoMapping`, mapa da despesa | Selecionar os valores distintos da lista antes de criar as entidades. |

As alterações 2 e 3 aparecem nessa ordem na explicação. Ao mapear uma despesa, a seleção de valores distintos fornece os elementos que serão convertidos em entidades.

```mermaid
flowchart TD
    A["Receber a despesa"] --> B{"Todas as tags são válidas?"}
    B -->|Não| C["Interromper o cadastro"]
    B -->|Sim| D["Obter o usuário autenticado"]
    D --> E["Mapear valores distintos e salvar a despesa"]
```

Uma lista vazia segue o caminho de sucesso porque não contém nenhum item inválido. O fluxo pressupõe uma chamada autorizada ao endpoint.

## 4. Os códigos que a gravação confirma

Na aula 214, os exemplos usaram códigos fictícios para explicar o modelo. Esta gravação fornece os primeiros valores concretos do contrato. **Para reproduzir esta aula, use os códigos abaixo no lugar da numeração ilustrativa anterior.**

| Código | Significado confirmado pela fala | Nome em C# adotado nos exemplos |
|---:|---|---|
| `0` | Saúde | `Health` |
| `1` | Essencial | `Essential` |
| `8` | Educação | `Education` |

O professor informa que as opções válidas cobrem **0 a 9**, inclusive. Ele não lê o nome dos outros sete membros. Os exemplos a seguir mostram apenas os três valores identificados.

```csharp
// Recorte didático. Preserve os dez membros reais do projeto.
namespace CashFlow.Communication.Enums;

public enum Tag
{
    Health = 0,
    Essential = 1,
    Education = 8
}
```

**Por que o recorte importa?** Se você compilar somente esse trecho, `IsInEnum()` reconhecerá apenas os três membros declarados. Para que o valor `9` seja válido como na aula, ele também precisa constar no enum completo da solução.

Outra consequência é que `0` representa uma opção legítima. O padrão numérico de um enum é zero. Com o catálogo desta aula, `[0]` significa Saúde, enquanto `[]` significa ausência de classificações. Criar uma entidade de tag com `Value` deixado no padrão pode atribuir Saúde sem intenção.

## 5. Três tipos chamados Tag

A palavra `Tag` passa a identificar três tipos no projeto. Para acompanhar os exemplos, imagine os seguintes aliases em um arquivo que utiliza as três representações.

```csharp
using RequestTag = CashFlow.Communication.Enums.Tag;
using DomainTag = CashFlow.Domain.Enums.Tag;
using TagEntity = CashFlow.Domain.Entities.Tag;
```

| Tipo | O que representa | Exemplo |
|---|---|---|
| `RequestTag` | Uma opção permitida no contrato de entrada | `RequestTag.Education` |
| `DomainTag` | Uma classificação reconhecida pelo domínio | `DomainTag.Education` |
| `TagEntity` | Uma ocorrência da classificação associada a uma despesa | `new TagEntity { Value = DomainTag.Education }` |

Mesmo que dois enums tenham o mesmo nome e os mesmos códigos, o compilador reconhece tipos distintos em namespaces diferentes. A propriedade `TagEntity.Value` é do tipo `DomainTag`.

O professor copia o enum do domínio para a camada de comunicação. Assim, os DTOs podem declarar suas opções com tipos do próprio projeto de contratos. Essa escolha exige manter as duas definições sincronizadas.

### Quando uma mudança pode passar despercebida?

Imagine que alguém altere o significado do código `8` apenas em `Communication`. O cliente envia um número válido, o validator aceita esse número e a aplicação pode persistir uma classificação diferente da pretendida. Verificar apenas que os dois enums têm dez membros não detecta a troca.

O projeto poderia adotar um contrato compartilhado ou uma conversão explícita entre catálogos independentes. Na arquitetura apresentada, a equipe optou por espelhar os dois enums. A seção 21 propõe um teste para detectar divergências.

## 6. A lista em RequestExpenseJson

Na comunicação, o cliente envia classificações. A API determina o proprietário, e o mecanismo de persistência associa os registros à despesa criada.

```csharp
using System;
using System.Collections.Generic;
using CashFlow.Communication.Enums;

namespace CashFlow.Communication.Requests;

public class RequestExpenseJson
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public PaymentType PaymentType { get; set; }

    public List<Tag> Tags { get; set; } = [];
}
```

A propriedade nova recebe `List<CashFlow.Communication.Enums.Tag>`. A expressão `[]` cria uma lista vazia para cada instância. Em projetos anteriores ao C# 12, a inicialização equivalente para essa propriedade pode ser escrita como `= new List<Tag>();`.

Compare a requisição com as propriedades relevantes da entidade de domínio.

```csharp
// Em CashFlow.Domain.Entities.Expense
public ICollection<Tag> Tags { get; set; } = new List<Tag>();
```

```csharp
// Em CashFlow.Domain.Entities.Tag
public long Id { get; set; }
public Enums.Tag Value { get; set; }
public long ExpenseId { get; set; }
public Expense Expense { get; set; } = null!;
```

A API recebe números como `1` e `8`. Os identificadores de ocorrência, as referências a objetos e a chave da despesa fazem parte da representação interna. O cliente não precisa conhecer essa estrutura para registrar um gasto.

## 7. Campo omitido, lista vazia e null

A inicialização em `RequestExpenseJson` resolve o caso de uma instância recém-criada. A desserialização do JSON merece atenção especial.

| JSON recebido | Comportamento relevante para a aula |
|---|---|
| `{}`, considerando apenas o campo de tags | Com a desserialização usual, o campo ausente preserva a lista inicializada. |
| `{"tags": []}` | A lista está presente e vazia. |
| `{"tags": [0]}` | Há uma classificação, Saúde. |
| `{"tags": null}` | O resultado depende da configuração do serializador e da validação de entrada. Um setter público pode receber `null`. |

A afirmação de que a lista “nunca será nula” precisa desse limite. O inicializador define o estado inicial. Ele não impede que outro código atribua `null` ou que um desserializador aceite um valor nulo explícito. Algumas configurações rejeitam esse JSON antes de chegar ao caso de uso.

### Complemento — se o contrato rejeitar null explícito

Uma opção é verificar a coleção como um todo e depois avaliar cada elemento.

```csharp
RuleFor(e => e.Tags).NotNull();

RuleForEach(e => e.Tags)
    .IsInEnum()
    .WithMessage(ResourceErrorMessages.TAG_TYPE_NOT_SUPPORTED);
```

`NotNull()` aceita uma lista vazia, enquanto `NotEmpty()` sobre a coleção exigiria pelo menos um elemento. A segunda exigência contrariaria a regra do CashFlow. A política para `null` explícito não foi demonstrada na gravação.

## 8. Como o valor 25 pode caber em um enum?

Um enum em C# tem um tipo integral subjacente. É possível representar um número dentro dos limites desse tipo sem haver um membro com aquele código.

```csharp
using System;
using RequestTag = CashFlow.Communication.Enums.Tag;

var education = (RequestTag)8;
var unknown = (RequestTag)25;

Console.WriteLine(Enum.IsDefined(typeof(RequestTag), education)); // True
Console.WriteLine(Enum.IsDefined(typeof(RequestTag), unknown));   // False
Console.WriteLine((int)unknown);                                 // 25
```

O cast cria uma representação do tipo `RequestTag`. A chamada a `Enum.IsDefined` indica se o número corresponde a um membro declarado.

Com o conversor numérico usual de `System.Text.Json`, um número representável pode chegar ao DTO mesmo sem um nome correspondente no enum. Um conversor personalizado pode rejeitá-lo antes. Também existem números negativos representáveis quando o tipo subjacente é `int`. A afirmação da aula sobre números positivos é um exemplo dessa possibilidade.

**Por que não testar apenas o intervalo de 0 a 9?** Suponha que uma versão futura retire o código `5` e preserve os demais. O número `5` continuaria no intervalo e, ainda assim, deixaria de ser uma opção. Validar a definição do enum acompanha o catálogo declarado.

## 9. Alteração 1 — validar cada item com FluentValidation

Dentro do construtor de `ExpenseValidator`, o professor acrescenta a seguinte regra às validações existentes.

```csharp
RuleFor(expense => expense.Tags)
    .ForEach(rule =>
    {
        rule.IsInEnum()
            .WithMessage(ResourceErrorMessages.TAG_TYPE_NOT_SUPPORTED);
    });
```

A transcrição menciona a mensagem em português **“Tag não suportada”**. A chave `TAG_TYPE_NOT_SUPPORTED` é uma reconstrução. Use o identificador efetivamente definido em `ResourceErrorMessages` na solução.

| Expressão | O que recebe ou seleciona |
|---|---|
| `RuleFor(expense => expense.Tags)` | A coleção da requisição que será validada. |
| `ForEach(rule => ...)` | Um construtor de regras para os elementos da coleção. |
| `rule.IsInEnum()` | Uma verificação de pertencimento ao enum para cada classificação. |
| `WithMessage(...)` | A mensagem utilizada quando a verificação falhar. |

O nome da API do FluentValidation é **`IsInEnum()`**. A fala transcrita como “isEnum” descreve esse validator.

Um detalhe útil para depuração é que a lambda de configuração recebe um objeto que define a regra. Quando `Validate(request)` é chamado, o FluentValidation aplica essa regra aos valores recebidos.

### Como a regra avalia `[1, 25, 8]`

| Posição | Valor | Existe no catálogo? |
|---|---:|---|
| `Tags[0]` | 1 | Sim, Essencial. |
| `Tags[1]` | 25 | Não. A validação falha. |
| `Tags[2]` | 8 | Sim, Educação. |

Uma única falha basta para tornar `IsValid` falso. A quantidade de erros coletados pode depender da política de interrupção da validação. O fluxo do caso de uso interrompe o cadastro quando encontra erros.

## 10. A regra no contexto de ExpenseValidator

Este recorte consolidado retoma as regras anteriores para mostrar onde a validação da lista se encaixa. Preserve as regras, as mensagens e o tratamento de datas reais do projeto.

```csharp
using System;
using CashFlow.Communication.Requests;
using CashFlow.Exception;
using FluentValidation;

public class ExpenseValidator : AbstractValidator<RequestExpenseJson>
{
    public ExpenseValidator()
    {
        RuleFor(e => e.Title)
            .NotEmpty()
            .WithMessage(ResourceErrorMessages.TITLE_REQUIRED);

        RuleFor(e => e.Amount)
            .GreaterThan(0)
            .WithMessage(ResourceErrorMessages.AMOUNT_GREATER_THAN_ZERO);

        RuleFor(e => e.Date)
            .LessThanOrEqualTo(DateTime.UtcNow)
            .WithMessage(ResourceErrorMessages.EXPENSE_CANNOT_BE_IN_FUTURE);

        RuleFor(e => e.PaymentType)
            .IsInEnum()
            .WithMessage(ResourceErrorMessages.PAYMENT_TYPE_INVALID);

        RuleFor(e => e.Tags)
            .ForEach(rule =>
            {
                rule.IsInEnum()
                    .WithMessage(ResourceErrorMessages.TAG_TYPE_NOT_SUPPORTED);
            });
    }
}
```

A regra de `PaymentType` examina uma propriedade escalar. A das tags precisa aplicar o mesmo tipo de verificação a cada item. Uma forma alternativa para a regra de elementos é `RuleForEach(e => e.Tags).IsInEnum()`. Escolha uma das formas para evitar mensagens duplicadas.

**Armadilha com o código zero.** Aplicar `NotEmpty()` a cada elemento de um enum pode rejeitar o valor padrão, que aqui representa Saúde. Verificar `IsInEnum()` aceita o zero quando existe um membro declarado com esse código.

## 11. Alteração 2 — ensinar o AutoMapper a construir uma tag

Imagine que a requisição tenha uma única classificação, `[8]`. A propriedade de origem se chama `Tags` e a de destino também. Ainda assim, o AutoMapper precisa responder a uma pergunta específica.

**Como transformar `RequestTag.Education` em um objeto `TagEntity` com a propriedade `Value` preenchida?**

```csharp
CreateMap<CashFlow.Communication.Enums.Tag, CashFlow.Domain.Entities.Tag>()
    .ForMember(
        dest => dest.Value,
        config => config.MapFrom(source => source));
```

O primeiro tipo de `CreateMap` é o tipo do elemento recebido. O segundo é o tipo de objeto que deve ser criado. O destino possui um membro chamado `Value`. A origem já é o próprio valor selecionado.

| Trecho | Significado neste mapa |
|---|---|
| `dest` | Uma entidade `CashFlow.Domain.Entities.Tag`. |
| `dest.Value` | A propriedade do tipo `CashFlow.Domain.Enums.Tag` que receberá a classificação. |
| `source` | Um único valor de `CashFlow.Communication.Enums.Tag`. |
| `source => source` | Usar diretamente o enum recebido como origem de `Value`. |

O último trecho costuma causar estranheza. Não há uma propriedade `source.Value` a extrair de um objeto de entrada. Nesse mapa, `source` representa diretamente uma opção, como Educação.

O AutoMapper ainda precisa converter o enum de comunicação para o enum de domínio ao preencher `Value`. A demonstração confirma o resultado com tipos que compartilham os mesmos códigos e significados. A expressão de identidade, por si só, não especifica um algoritmo de conversão entre quaisquer dois enums.

### Equivalente manual para entender a intenção

```csharp
using RequestTag = CashFlow.Communication.Enums.Tag;
using DomainTag = CashFlow.Domain.Enums.Tag;
using TagEntity = CashFlow.Domain.Entities.Tag;

static TagEntity MapTag(RequestTag source)
{
    return new TagEntity
    {
        Value = (DomainTag)(int)source
    };
}
```

Aqui a conversão numérica foi escrita explicitamente para tornar a relação visível. Com os catálogos sincronizados, `8` na comunicação resulta em `8` no domínio. O cast também aceitaria `25`, o que reforça a importância de validar a entrada antes do mapeamento.

## 12. Por que não criar um mapa entre List e ICollection?

O AutoMapper possui suporte para coleções. Com o mapeamento do elemento configurado, ele pode percorrer os elementos da origem e preencher uma coleção compatível no destino.

| Passo | Origem | Resultado |
|---|---|---|
| Primeiro item | `RequestTag.Essential` | Uma entidade com `Value = DomainTag.Essential` |
| Segundo item | `RequestTag.Education` | Outra entidade com `Value = DomainTag.Education` |
| Coleção | `List<RequestTag>` | `ICollection<TagEntity>` com dois objetos |

Criar um mapeamento apenas entre as coleções deixaria sem resposta como preencher cada `TagEntity.Value`. A configuração central é a do **elemento**.

Quando o cadastro mapeia uma requisição para uma despesa, o AutoMapper encontra a propriedade `Tags`, enumera os valores fornecidos pelo mapa da despesa e aplica o mapa do elemento a cada valor selecionado.

## 13. Alteração 3 — remover as repetições com Distinct

Valide mentalmente a entrada `[0, 0, 0]`. Cada item é Saúde e, portanto, todos os itens passam por `IsInEnum()`. Se o mapeamento criar uma entidade para cada entrada, a despesa ficará com três ocorrências da mesma classificação.

O professor altera o mapa existente de `RequestExpenseJson` para `Expense`.

```csharp
CreateMap<RequestExpenseJson, Expense>()
    .ForMember(
        dest => dest.Tags,
        config => config.MapFrom(source => source.Tags.Distinct()));
```

Nesse segundo mapa, o significado de `source` e `dest` mudou.

| Expressão | Mapa do elemento | Mapa da despesa |
|---|---|---|
| Tipo de `source` | `Communication.Enums.Tag` | `RequestExpenseJson` |
| Tipo de `dest` | `Domain.Entities.Tag` | `Domain.Entities.Expense` |
| Propriedade de destino | `dest.Value` | `dest.Tags` |
| Expressão de origem | `source => source` | `source => source.Tags.Distinct()` |

### Acompanhe o exemplo com repetição

```mermaid
flowchart TD
    A["Entrada com 1, 8, 1"] --> B["Distinct seleciona 1 e 8"]
    B --> C["Entidade com Value igual a 1"]
    B --> D["Entidade com Value igual a 8"]
    C --> E["Expense.Tags contém duas ocorrências"]
    D --> E
```

O resultado preserva as duas classificações distintas. Para a regra de negócio, o importante é a presença de cada opção uma única vez. A ordem de enumeração de `Distinct()` não deve ser usada como garantia de ordenação.

## 14. O que Distinct realmente faz?

No código em questão, `Enumerable.Distinct()` usa o comparador de igualdade padrão dos valores do enum. Ele retorna uma sequência `IEnumerable<T>` com execução adiada. A seleção acontece quando alguém percorre essa sequência.

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using RequestTag = CashFlow.Communication.Enums.Tag;

var tags = new List<RequestTag>
{
    (RequestTag)1,
    (RequestTag)8,
    (RequestTag)1
};

var distinctTags = tags.Distinct();
var materialized = distinctTags.ToList();

Console.WriteLine(tags.Count);         // 3
Console.WriteLine(materialized.Count); // 2
```

A lista original continua com três valores. `ToList()` materializa a sequência em outra lista. No mapa da aula, o próprio AutoMapper consome a sequência para construir a coleção de destino.

### Por que o momento da comparação importa?

Considere duas instâncias separadas da classe de domínio.

```csharp
var first = new TagEntity { Value = (DomainTag)1 };
var second = new TagEntity { Value = (DomainTag)1 };

var entities = new[] { first, second };

var byObject = entities.Distinct().Count();
var byValue = entities.Select(tag => tag.Value).Distinct().Count();
```

Com a igualdade padrão por referência da classe mostrada na aula, `byObject` vale 2 e `byValue` vale 1. Os dois objetos são instâncias diferentes, embora carreguem a mesma classificação.

Por isso, a solução compara os enums antes de instanciar entidades. Ela também evita criar objetos que seriam descartados em seguida.

### Limite da garantia

A expressão atua sobre as tags de uma única requisição de cadastro. Outros caminhos de escrita podem inserir duplicidades. Na aula 215, foi demonstrado um índice comum em `ExpenseId`. Um índice único composto em `(ExpenseId, Value)` serviria como proteção adicional no banco, caso a equipe decida implementá-lo. Nenhuma nova migration é apresentada nesta gravação.

## 15. Profile consolidado e validação da configuração

O exemplo reúne os dois mapas e o mapeamento de resposta já usado no fluxo de cadastro. Ao aplicar a mudança em um `Profile` existente, altere o `CreateMap<RequestExpenseJson, Expense>()` que já existe e preserve os demais mapas.

```csharp
using System.Linq;
using AutoMapper;
using CashFlow.Communication.Requests;
using CashFlow.Communication.Responses;
using CashFlow.Domain.Entities;
using RequestTag = CashFlow.Communication.Enums.Tag;
using TagEntity = CashFlow.Domain.Entities.Tag;

public class AutoMapping : Profile
{
    public AutoMapping()
    {
        CreateMap<RequestTag, TagEntity>()
            .ForMember(
                dest => dest.Value,
                config => config.MapFrom(source => source))
            .ForMember(dest => dest.Id, config => config.Ignore())
            .ForMember(dest => dest.ExpenseId, config => config.Ignore())
            .ForMember(dest => dest.Expense, config => config.Ignore());

        CreateMap<RequestExpenseJson, Expense>()
            .ForMember(
                dest => dest.Tags,
                config => config.MapFrom(source => source.Tags.Distinct()))
            .ForMember(dest => dest.Id, config => config.Ignore())
            .ForMember(dest => dest.UserId, config => config.Ignore())
            .ForMember(dest => dest.User, config => config.Ignore());

        CreateMap<Expense, ResponseRegisterExpenseJson>();
    }
}
```

**Complemento técnico.** Os `Ignore()` explicitam campos que o DTO não fornece e que o caso de uso ou o EF Core administra. A aula demonstra os dois `MapFrom`. As chamadas a `Ignore()` são um acréscimo para documentar o destino desses membros e ajudar na validação da configuração.

Se o projeto usa `AssertConfigurationIsValid()`, uma propriedade de destino sem correspondência pode gerar um erro de configuração, mesmo quando uma chamada isolada a `Map` consegue produzir o objeto desejado. Revise cada membro sem origem antes de ignorá-lo.

```csharp
var mapper = MapperBuilder.Build();
mapper.ConfigurationProvider.AssertConfigurationIsValid();
```

Esse comando verifica os mapas registrados no provedor. Complemente-o com asserções sobre os valores produzidos. Um mapa tecnicamente válido ainda pode atribuir uma classificação errada se os catálogos divergirem.

## 16. O caso de uso continua responsável pelo fluxo

Retomando as aulas 193 e 196, a estrutura do método de cadastro continua reconhecível.

```csharp
public async Task<ResponseRegisterExpenseJson> Execute(
    RequestExpenseJson request)
{
    Validate(request);

    var loggedUser = await _loggedUser.Get();

    var expense = _mapper.Map<Expense>(request);

    expense.UserId = loggedUser.Id;

    await _repository.Add(expense);
    await _unitOfWork.Commit();

    return _mapper.Map<ResponseRegisterExpenseJson>(expense);
}
```

| Linha | Pergunta respondida |
|---|---|
| `Validate(request)` | Podemos processar os dados recebidos, incluindo todos os códigos de tag? |
| `_loggedUser.Get()` | A quem pertence a nova despesa? |
| `_mapper.Map<Expense>(request)` | Qual entidade e quais classificações distintas devem ser gravadas? |
| `expense.UserId = loggedUser.Id` | Qual é a chave do proprietário? |
| `_repository.Add(expense)` | Qual conjunto de objetos novos o contexto deverá acompanhar? |
| `_unitOfWork.Commit()` | Em que momento as mudanças chegam ao banco? |
| Mapeamento de resposta | Quais campos o contrato expõe ao cliente? |

Se `Validate` sinalizar a falha com `ErrorOnValidationException`, o método para antes das chamadas ao repositório e ao commit. Pelo tratamento de validação já estudado no CashFlow, espera-se `400 Bad Request`. O professor reserva a demonstração do código inválido para os testes.

## 17. Como as tags recebem o ExpenseId?

O mapa do elemento preenche `Value`. No entanto, após o commit, as duas tags possuem `ExpenseId = 11`. A origem dessa informação é o relacionamento configurado nas aulas 214 e 215.

```mermaid
sequenceDiagram
    participant U as Caso de uso
    participant M as AutoMapper
    participant E as EF Core
    participant B as MySQL
    U->>M: Mapear a requisição
    M-->>U: Despesa com duas tags
    U->>E: Adicionar a despesa com o proprietário
    U->>E: Solicitar o commit
    E->>B: Inserir a despesa
    B-->>E: Chave gerada 11
    E->>B: Gravar as duas tags vinculadas a 11
    E-->>U: Persistência concluída
```

O diagrama mostra as dependências lógicas da operação. Ele não representa uma captura dos comandos SQL nem determina quantas viagens ao banco ocorreram.

Ao adicionar uma entidade nova com objetos novos alcançáveis pelas navegações, o EF Core pode rastrear o conjunto inteiro. Como as tags fazem parte de `expense.Tags`, o contexto reconhece a relação de cada dependente com a despesa principal.

Com a chave da despesa gerada pelo banco, o EF Core coordena a persistência e propaga a chave para as dependentes. Durante o rastreamento, podem existir valores temporários. Não dependa de um ID definitivo imediatamente após o AutoMapper.

| Informação | Quem a fornece neste fluxo |
|---|---|
| `Tags.Value` | A entrada validada e mapeada. |
| `Expenses.UserId` | O caso de uso, com a identidade autenticada. |
| `Expenses.Id` | A geração de chave da despesa na persistência. |
| `Tags.ExpenseId` | A associação reconhecida pelo EF Core. |
| `Tags.Id` | A geração de chave de cada ocorrência. |

Isso explica por que o caso de uso não precisa inserir manualmente cada tag, calcular o próximo ID ou fazer um commit separado só para descobrir a chave. Quando o provedor suporta transações, uma única chamada a `SaveChanges` normalmente aplica suas alterações em uma transação. Essa garantia pressupõe que o repositório e a unidade de trabalho compartilhem o mesmo contexto no fluxo apresentado.

## 18. Reprodução do cadastro no Swagger

O professor inicia a API, autentica-se e autoriza as chamadas protegidas no Swagger. Na operação de cadastro de despesas, utiliza a opção **Try it out** e envia duas classificações.

**Exemplo de requisição para `POST /api/expenses`**, seguindo a rota estudada anteriormente. A data e a descrição foram escolhidas para completar o exemplo. Use uma data válida para o ambiente em que estiver praticando.

```json
{
  "title": "MacBook",
  "description": "Computador para estudo",
  "date": "2025-01-15T12:00:00Z",
  "amount": 3600,
  "paymentType": 1,
  "tags": [1, 8]
}
```

A lista JSON usa colchetes, e os valores são números. O campo `paymentType` possui seu próprio enum. O código `1` nessa propriedade tem significado independente do código `1` em `tags`.

### Onde colocar breakpoints

| Ponto da execução | O que conferir |
|---|---|
| Entrada do caso de uso | `request.Tags` contém os códigos `1` e `8`. |
| Após a validação | O resultado é válido. |
| Depois do `Map<Expense>` | `expense.Tags.Count` vale 2 e os elementos são entidades. |
| Depois de associar o proprietário | `expense.UserId` corresponde ao usuário autenticado. |
| Depois do commit | A despesa tem a chave gerada pela persistência. |

Na gravação, o professor recebe **`201 Created`** e comenta que a resposta exibe o título. Ele menciona a possibilidade de acrescentar o ID posteriormente. A representação mínima descrita é a seguinte.

```json
{
  "title": "MacBook"
}
```

A resposta acima é uma reconstrução. O identificador `11` foi observado no banco. A aula não confirma a devolução desse campo ou da lista de tags no corpo do POST.

## 19. Conferência dos registros no MySQL

Estes são os valores relatados na demonstração. Os identificadores serão diferentes em outra base.

**Tabela `Expenses`**

| Id | Title | Amount | PaymentType | UserId |
|---:|---|---:|---:|---:|
| 11 | MacBook | 3600,00 | 1 | 1 |

**Tabela `Tags`**

| Id | Value | ExpenseId | Interpretação de Value |
|---:|---:|---:|---|
| 1 | 1 | 11 | Essencial |
| 2 | 8 | 11 | Educação |

A última coluna é uma legenda para estudo. O dado persistido nessa classificação é o código numérico. O `Id` da primeira tag coincidir com o valor de Essencial e com o ID do usuário é apenas uma coincidência. A segunda tag deixa isso evidente, pois `Id = 2` e `Value = 8`.

### Consulta complementar de leitura

```sql
SELECT
    e.Id AS ExpenseId,
    e.Title,
    e.UserId,
    t.Id AS TagId,
    t.`Value` AS TagValue
FROM Expenses AS e
LEFT JOIN Tags AS t ON t.ExpenseId = e.Id
WHERE e.Id = 11 AND e.UserId = 1
ORDER BY t.Id;
```

Substitua os IDs pelos registros de teste que você tem autorização para consultar. A junção usa `t.ExpenseId = e.Id`. O filtro de usuário explicita o proprietário do registro observado.

O `LEFT JOIN` também retorna a despesa quando ela ainda não tem tags, com as colunas da dependente em `NULL`. Se o resultado mostrar duas linhas para o MacBook, isso representa duas associações de uma única despesa. Somar o valor da despesa em cada linha dessa junção contaria R$ 7.200,00 para uma compra de R$ 3.600,00.

### Como investigar duplicidades

```sql
SELECT
    ExpenseId,
    `Value` AS TagValue,
    COUNT(*) AS Occurrences
FROM Tags
GROUP BY ExpenseId, `Value`
HAVING COUNT(*) > 1;
```

O agrupamento considera o par que a regra protege. Agrupar apenas por `Value` incluiria classificações válidas usadas em despesas diferentes. Um resultado vazio indica que a consulta não encontrou pares repetidos nos dados atuais. Essa observação não cria uma garantia de unicidade para gravações futuras.

## 20. O que foi demonstrado e o que ainda vale testar?

A demonstração cobre o caminho de sucesso de `[1, 8]`. Esse exemplo comprova que as duas classificações chegaram à tabela vinculadas à despesa correta. Ele também passaria se a chamada a `Distinct()` fosse removida, pois a entrada já era distinta.

A matriz abaixo separa as hipóteses. Considere um usuário autenticado, os demais campos válidos e o enum completo da gravação.

| Tags | Esperado no cadastro | Resultado esperado em `Tags` | Situação |
|---|---|---|---|
| `[1, 8]` | `201` | Duas ocorrências vinculadas à mesma despesa. | Demonstrado |
| Campo omitido | `201` com o inicializador preservado | Nenhuma ocorrência. | Proposto |
| `[]` | `201` | Nenhuma ocorrência. | Proposto |
| `[0]` | `201` | Uma ocorrência de Saúde. | Proposto |
| `[9]` | `201` | Uma ocorrência da opção 9. | Proposto com o enum completo |
| `[0, 0, 0]` | `201` | Uma única ocorrência de Saúde. | Proposto |
| `[1, 8, 1]` | `201` | Duas ocorrências, com valores 1 e 8. | Proposto |
| `[1, 25, 8]` | `400` | Nenhuma gravação dessa requisição. | Proposto |
| `[-1]` | `400` | Nenhuma gravação dessa requisição. | Proposto |
| `null` explícito | Depende do contrato e da configuração da API. | Definir a política antes de fixar a asserção. | Em aberto |

Uma boa estratégia é perguntar qual defeito cada teste detecta. O caso `[0]` encontra uma validação que proíbe o valor padrão. O caso `[1, 25, 8]` encontra uma implementação que olha somente para o primeiro item. O caso `[1, 8, 1]` comprova a eliminação de uma repetição não consecutiva.

## 21. Complemento — testes unitários direcionados

Os exemplos usam xUnit, os aliases da seção 5 e os builders descritos na aula 196. A grafia de `RequestRegisterExpenseJsonBuilder` e os namespaces devem ser ajustados à versão do projeto. As expressões de coleção usam C# 12.

### 21.1. Proteger os códigos do contrato

```csharp
[Fact]
public void Tags_Should_Keep_The_Same_Codes_And_Names()
{
    var communication = Enum.GetNames<RequestTag>()
        .ToDictionary(
            name => name,
            name => (int)Enum.Parse<RequestTag>(name));

    var domain = Enum.GetNames<DomainTag>()
        .ToDictionary(
            name => name,
            name => (int)Enum.Parse<DomainTag>(name));

    Assert.Equal(communication.Count, domain.Count);

    foreach (var item in communication)
    {
        Assert.True(domain.TryGetValue(item.Key, out var code));
        Assert.Equal(item.Value, code);
    }
}
```

O teste pressupõe que os dois catálogos devem espelhar nomes e códigos. Ele percorre os nomes para detectar tanto membros ausentes quanto uma troca de números. Se as duas camadas mudarem juntas de forma incompatível com clientes antigos, esse teste pode continuar passando. Nesse caso, acrescente testes dos códigos de contrato que precisam permanecer estáveis.

### 21.2. Aceitar coleção vazia e Saúde

```csharp
[Fact]
public void Should_Accept_Empty_Tags_And_Health()
{
    var validator = new ExpenseValidator();
    var request = RequestRegisterExpenseJsonBuilder.Build();

    request.Tags = [];
    Assert.True(validator.Validate(request).IsValid);

    request.Tags = [(RequestTag)0];
    Assert.True(validator.Validate(request).IsValid);
}
```

O builder deve fornecer os demais campos válidos. O teste diferencia ausência de classificação de uma classificação cujo código é zero.

### 21.3. Detectar um valor inválido no meio da sequência

```csharp
[Theory]
[InlineData(25)]
[InlineData(-1)]
[InlineData(10)]
public void Should_Reject_An_Undefined_Tag(int invalidCode)
{
    var request = RequestRegisterExpenseJsonBuilder.Build();
    request.Tags = [(RequestTag)1, (RequestTag)invalidCode, (RequestTag)8];

    var result = new ExpenseValidator().Validate(request);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, error =>
        error.PropertyName.StartsWith(nameof(request.Tags)) &&
        error.ErrorMessage == ResourceErrorMessages.TAG_TYPE_NOT_SUPPORTED);
}
```

O cast é intencional. Ele representa o cenário discutido na gravação em que uma entrada numérica chega à aplicação sem corresponder a um membro. O teste procura um erro relacionado à propriedade de tags e à mensagem esperada. Apenas verificar `IsValid == false` poderia mascarar uma falha em outro campo.

### 21.4. Provar que a repetição foi retirada do destino

```csharp
[Fact]
public void Should_Map_One_Entity_Per_Distinct_Tag()
{
    var request = RequestRegisterExpenseJsonBuilder.Build();
    request.Tags = [(RequestTag)1, (RequestTag)8, (RequestTag)1];

    var mapper = MapperBuilder.Build();
    var expense = mapper.Map<Expense>(request);

    var actual = expense.Tags
        .Select(tag => (int)tag.Value)
        .OrderBy(value => value)
        .ToArray();

    Assert.Equal(new[] { 1, 8 }, actual);
    Assert.Equal(3, request.Tags.Count);
}
```

A ordenação serve apenas para comparar os resultados sem depender da ordem da coleção. A asserção verifica quantidade e valores. **Evite usar `Distinct()` em `actual`**. Se o teste remover as repetições antes de comparar, ele poderá passar mesmo que o mapa tenha criado três entidades.

## 22. Complemento — validar o efeito da gravação

O teste do mapper confirma o estado da despesa em memória. Para verificar se o vínculo sobrevive ao commit, o teste de integração precisa observar também os registros persistidos.

1. Prepare um usuário e um título exclusivo para o cenário em uma base de teste isolada.
2. Envie o POST autenticado com `[1, 8, 1]`.
3. Confira o retorno `201 Created` e o título esperado.
4. Abra outro contexto de leitura, com acesso à mesma base, para consultar os dados gravados.
5. Localize a despesa pelo usuário e pelo título exclusivo do cenário. O POST demonstrado ainda não fornece o ID.
6. Confira se há exatamente duas tags, se os valores são `1` e `8` e se cada FK corresponde à chave gerada.

```csharp
// Trecho de asserção com um contexto de verificação separado.
var saved = await verificationContext.Expenses
    .AsNoTracking()
    .Include(expense => expense.Tags)
    .SingleAsync(expense =>
        expense.UserId == testUser.Id &&
        expense.Title == uniqueTitle);

Assert.Equal(2, saved.Tags.Count);
Assert.All(saved.Tags, tag => Assert.Equal(saved.Id, tag.ExpenseId));

var codes = saved.Tags
    .Select(tag => (int)tag.Value)
    .OrderBy(code => code)
    .ToArray();

Assert.Equal(new[] { 1, 8 }, codes);
```

O título exclusivo é um recurso do teste. O CashFlow não precisa exigir títulos únicos para todas as despesas. Evite buscar simplesmente a “última despesa” porque outra execução pode ter inserido um registro no mesmo intervalo.

Para o cenário de erro, envie `[1, 25, 8]` com outro título exclusivo, confira a resposta de validação e verifique que nenhuma despesa daquele cenário foi criada. Para comprovar constraints do MySQL, use uma base relacional de teste com o esquema aplicado. O provedor EF Core InMemory não reproduz todas as regras de uma FK relacional.

## 23. Dois cuidados ao reutilizar o mapa

### Consultar uma despesa por ID

O cadastro começa em um DTO com enums e produz entidades. Uma consulta de detalhes parte das entidades persistidas e precisa produzir um DTO de resposta. A lista de classificações pode exigir tanto o carregamento dos dados quanto uma transformação na direção de saída.

O professor encerra a aula anunciando um ajuste no GET por ID. A consulta com `Include` na seção anterior é um exemplo de verificação independente. A implementação do endpoint será tratada na sequência do curso.

### Atualizar uma despesa existente

O mesmo `RequestExpenseJson` foi usado na atualização estudada na [aula 203](203_Testes_UpdateExpenseUseCase_AutoMapper_Tipos_Referencia_Ref_DoPut_HTTP204_400_404.md). Há uma diferença importante entre criar uma entidade e mapear sobre uma instância existente.

```csharp
var created = mapper.Map<Expense>(request);
mapper.Map(request, existingExpense);
```

Por padrão, ao mapear para uma coleção de destino existente, o AutoMapper limpa a coleção antes de preenchê-la. Se a coleção já estiver rastreada pelo EF Core, a substituição pode afetar os vínculos existentes. O efeito final depende do carregamento, do rastreamento, da configuração do relacionamento e da operação escolhida.

No cadastro, omitir `tags` significa iniciar sem classificações. Na atualização, a equipe precisa decidir se omitir o campo preserva as tags ou substitui a coleção por uma vazia. Um inicializador que transforma ausência em lista vazia pode esconder essa diferença. A gravação não define esse contrato de atualização.

## 24. Diagnóstico rápido

| Sintoma | O que investigar primeiro |
|---|---|
| `[0]` é rejeitado, mas `[1]` passa. | Verifique se há `NotEmpty()` no elemento ou se Saúde foi cadastrada com outro código. |
| `[1, 25, 8]` chega à persistência. | Confira se o caso de uso executa o validator e se a regra percorre todos os itens. |
| O AutoMapper falha ao preencher `Expense.Tags`. | Confira se o mapa registrado parte do enum de comunicação e chega à entidade de domínio. |
| Dois objetos com o mesmo `Value` são gravados. | Observe se `Distinct()` atua sobre os enums antes da criação das entidades. |
| O POST retorna `201`, mas a classificação está errada. | Compare os códigos dos enums e examine `Tag.Value` imediatamente após o mapeamento. |
| A tabela contém linhas, mas a consulta devolve uma coleção vazia. | Verifique carregamento ou projeção das tags e o mapa de resposta. |
| Uma atualização sem o campo `tags` remove associações. | Revise o contrato de atualização e o mapeamento para a coleção existente. |

## 25. Exercícios de revisão

1. Qual é a diferença entre enviar `[]` e `[0]`?
2. Quais códigos a gravação confirma para Saúde, Essencial e Educação?
3. Por que a comunicação e o domínio podem ter enums de mesmo nome e ainda representar tipos diferentes?
4. Um cast de `25` para o enum prova que esse código é permitido?
5. O que a regra `RuleFor(e => e.Tags).ForEach(...)` consegue verificar que uma simples validação de coleção preenchida não consegue?
6. Qual falha surgiria se o validator exigisse `NotEmpty()` para cada enum da coleção?
7. Qual é o comportamento escolhido para `[1, 8, 1]` e para `[1, 25, 8]`?
8. Por que a origem do primeiro `MapFrom` é escrita como `source => source`?
9. No segundo mapa, que tipo de objeto a variável `source` representa?
10. Por que o AutoMapper precisa do mapa do elemento mesmo quando as propriedades se chamam `Tags`?
11. A chamada a `Distinct()` modifica a lista recebida? Quando os valores distintos são produzidos?
12. O que pode acontecer se a aplicação executar `Distinct()` somente depois de criar as entidades?
13. Quem decide `UserId`, `Tag.Value` e `Tag.ExpenseId` no cadastro?
14. Por que a API consegue gravar as duas tags sem solicitar ao cliente o ID da nova despesa?
15. O exemplo do professor com `[1, 8]` comprova que repetições são removidas?
16. No teste do mapper, por que usar `OrderBy` é aceitável e aplicar `Distinct` no resultado pode ocultar um defeito?
17. O que a resposta `201` demonstrada contém e onde o professor encontra o ID 11?
18. Por que a ausência do campo `tags` pode merecer tratamento diferente no cadastro e na atualização?

<details>
<summary><strong>Gabarito comentado — 18 respostas</strong></summary>

1. **Nenhuma tag ou uma tag.** A coleção vazia representa uma despesa sem classificação. O zero é a opção Saúde.
2. **Saúde = 0, Essencial = 1 e Educação = 8.** Os outros sete nomes não foram transcritos. O intervalo informado é de 0 a 9.
3. **Identidade de tipo.** Cada enum é declarado em um namespace e projeto próprios. Nomes e números equivalentes permitem estabelecer uma correspondência, mas a linguagem ainda distingue os tipos.
4. **Não.** O cast representa o número no tipo enum. `IsInEnum()` ou `Enum.IsDefined` verifica se existe um membro correspondente no catálogo comum da aula.
5. **Validade individual.** Uma coleção pode estar preenchida e conter um código desconhecido. A regra aplicada por item detecta essa situação.
6. **Rejeição indevida de Saúde.** Para um enum cujo valor padrão é zero, `NotEmpty()` pode rejeitar uma opção válida.
7. **Normalização e erro são decisões diferentes.** O primeiro caso produz duas tags. No segundo, a presença de 25 invalida o cadastro inteiro.
8. **O elemento já contém a informação de origem.** A propriedade de destino é `Value` e o próprio enum fornecido é a expressão de origem.
9. **Uma instância de `RequestExpenseJson`.** Por isso a expressão pode acessar `source.Tags`.
10. **Os elementos têm representações distintas.** Um lado fornece opções de comunicação. O outro precisa de objetos com `Value` e vínculo à despesa.
11. **A lista inicial permanece intacta.** `Distinct` retorna uma sequência de execução adiada, percorrida pelo AutoMapper ou por outra operação de enumeração.
12. **Duas instâncias podem ser consideradas diferentes.** A igualdade por referência não compara automaticamente a propriedade `Value`.
13. **O usuário vem da identidade autenticada.** O mapa preenche `Value` a partir do código validado. O EF Core sincroniza a chave da despesa com a FK das tags vinculadas.
14. **As entidades estão relacionadas em memória.** A persistência coordena a geração da chave principal e sua utilização nas linhas dependentes.
15. **Não.** Os valores já eram distintos. Uma entrada com repetição é necessária para observar a diferença.
16. **Ordenar preserva a quantidade de elementos.** Remover duplicidades dentro da asserção pode corrigir artificialmente o erro que o teste deveria detectar.
17. **O retorno exibe o título.** O identificador 11 foi conferido no MySQL e reaparece em `Tags.ExpenseId` nas duas linhas.
18. **Uma despesa existente pode ter vínculos que devem ser preservados.** O contrato de atualização precisa dizer se omissão e lista vazia significam a mesma coisa.

</details>

## 26. Mapa mental e conclusão

```mermaid
mindmap
  root((Cadastro com tags))
    Contrato
      Lista opcional
      Saúde vale zero
      Códigos alinhados
    Validação
      ForEach
      IsInEnum
      Código inválido interrompe
    Mapeamento
      Distinct nos valores
      Entidade para cada opção
      Value no domínio
    Persistência
      Proprietário autenticado
      Despesa e dependentes
      Chave estrangeira
    Verificação
      HTTP 201 com título
      Despesa 11
      Valores 1 e 8
```

Para revisar o fluxo, acompanhe a entrada `[1, 8, 1]`. O validator aceita os três códigos. O mapa da despesa seleciona os dois valores distintos. O mapa do elemento produz duas entidades. Quando o contexto salva a despesa, as duas ocorrências recebem a mesma chave estrangeira.

Agora troque o último `1` por `25`. O cadastro deve parar na validação. A diferença entre os dois resultados resume a decisão da aula. **A API aceita uma classificação repetida sem duplicar a gravação e rejeita uma classificação desconhecida antes de salvar a despesa.**

### Referências técnicas

- [C# — Tipos de enumeração e valores sem membro declarado](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/enum)
- [C# — Expressões de coleção](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions)
- [System.Text.Json — Nulabilidade e propriedades ausentes](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations)
- [Código-fonte do .NET — Conversão de enums no System.Text.Json](https://source.dot.net/System.Text.Json/System/Text/Json/Serialization/Converters/Value/EnumConverter.cs.html)
- [FluentValidation — Regras para coleções, ForEach e RuleForEach](https://docs.fluentvalidation.net/en/latest/collections.html)
- [FluentValidation — Validadores IsInEnum e NotEmpty](https://docs.fluentvalidation.net/en/latest/built-in-validators.html)
- [AutoMapper — Coleções e mapeamento dos elementos](https://docs.automapper.io/en/stable/Lists-and-arrays.html)
- [AutoMapper — Configuração de membros com MapFrom](https://docs.automapper.io/en/stable/Projection.html)
- [AutoMapper — Validação de configuração e Ignore](https://docs.automapper.io/en/stable/Configuration-validation.html)
- [LINQ — Enumerable.Distinct, igualdade e execução adiada](https://learn.microsoft.com/en-us/dotnet/api/system.linq.enumerable.distinct?view=net-10.0)
- [EF Core — Inserção de entidades relacionadas](https://learn.microsoft.com/en-us/ef/core/saving/related-data)
- [EF Core — Navegações e sincronização das chaves estrangeiras](https://learn.microsoft.com/en-us/ef/core/change-tracking/relationship-changes)
- [EF Core — Transações em SaveChanges](https://learn.microsoft.com/en-us/ef/core/saving/transactions)
- [EF Core — Índices compostos e unicidade](https://learn.microsoft.com/en-us/ef/core/modeling/indexes)
- [EF Core — Consultas com Include](https://learn.microsoft.com/en-us/ef/core/querying/related-data/eager)
