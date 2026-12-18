# Aula 218 — Atualização de despesas com tags no CashFlow

> **Objetivo**  
> Entender por que o caso de uso limpa `expense.Tags` antes de aplicar os valores da requisição, como o EF Core identifica as ocorrências antigas e em quais situações vale a pena substituir toda a coleção.
>
> **Resultado demonstrado**  
> A despesa **11** passa de MacBook para MacBook Pro. O professor substitui as classificações Essencial e Educação, códigos `1` e `8`, por Lazer, código `7`. O Swagger exibe `204 No Content` e a consulta ao MySQL confirma uma única ocorrência de valor `7` ligada à mesma despesa.
>
> **Fonte e escopo**  
> Transcrição de aproximadamente 12min09s. A mudança demonstrada é uma linha em `UpdateExpenseUseCase.Execute`. A classe, os exemplos JSON e os nomes auxiliares foram reconstruídos com base na narração e nas aulas anteriores. A data usada nos exemplos é ilustrativa. As discussões sobre PATCH, concorrência, diagnóstico do rastreamento e testes são complementos. O experimento SQL da seção 22 foi executado em SQLite em memória. A API em C# e o MySQL da gravação não foram executados de forma independente.

**Leituras relacionadas**

- [Aula 117 — AutoMapper sobre uma entidade existente e Unit of Work](117_Endpoint_PUT_Despesa_Parte_2_AutoMapper_Map_Objeto_Existente_UnitOfWork.md)
- [Aula 193 — Atualização restrita ao proprietário da despesa](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md)
- [Aula 203 — Testes de atualização com DoPut e respostas 204, 400 e 404](203_Testes_UpdateExpenseUseCase_AutoMapper_Tipos_Referencia_Ref_DoPut_HTTP204_400_404.md)
- [Aula 214 — Diferença entre a opção de tag e a ocorrência persistida](214_Tags_Despesas_Enum_Tag_Entidade_Tag_ExpenseId_ICollection_Relacionamento_OneToMany_EF_Core.md)
- [Aula 215 — Chave estrangeira obrigatória e exclusão em cascata](215_Migration_Tags_Expenses_DbSet_OnModelCreating_ToTable_ModelSnapshot_Up_Down_Cascade_MigrateAsync.md)
- [Aula 216 — Validação dos códigos e remoção de repetições com Distinct](216_Cadastro_Despesas_Tags_RequestExpenseJson_FluentValidation_ForEach_IsInEnum_AutoMapper_ForMember_MapFrom_Distinct_EF_Core_HTTP201.md)
- [Aula 217 — GetFullExpense, Include e rastreamento na edição](217_Recuperar_Despesa_Por_ID_Tags_ResponseExpenseJson_AutoMapper_Select_Include_ThenInclude_GetFullExpense_IQueryable_AsNoTracking.md)

## 1. Uma linha para substituir as classificações

A alteração feita pelo professor aparece imediatamente antes do mapeamento.

```csharp
expense.Tags.Clear(); // Linha acrescentada na aula
_mapper.Map(request, expense);
```

Para visualizar o efeito, acompanhe a mesma compra em três pontos da execução.

| Momento | `expense.Id` | `expense.Tags.Count` | Valores em memória |
|---|---:|---:|---|
| Após a consulta ao repositório | 11 | 2 | `[1, 8]` |
| Logo após `Clear()` | 11 | 0 | `[]` |
| Depois de `Map(request, expense)` | 11 | 1 | `[7]` |

O ID da despesa permanece 11. O que muda é o conjunto de classificações associado a ela. A tabela acima descreve o que o professor observa **na memória da aplicação**. Para saber o que foi persistido, ele ainda executa o commit e consulta o MySQL.

Se o cliente envia `[7]`, ele quer **acrescentar** Lazer às duas opções existentes ou quer **terminar a edição apenas com Lazer**? O CashFlow adota a segunda interpretação.

## 2. Roteiro da gravação

| Trecho | O que o professor apresenta | Pergunta de revisão |
|---|---|---|
| 00:00–00:50 | Atualização da despesa por uma requisição completa | Por que reenviar campos que não mudaram? |
| 00:50–03:04 | Título obrigatório e descrição opcional | O que significa receber uma descrição nula? |
| 03:04–04:45 | Comparação entre duas coleções | Quais elementos entram, permanecem e saem? |
| 04:45–06:37 | Escolha de substituir todas as tags | Qual hipótese de uso justifica a decisão? |
| 06:37–08:18 | Inclusão de `expense.Tags.Clear()` | Por que a posição da linha importa? |
| 08:18–09:24 | Preparação do PUT no Swagger | Quais dados serão alterados na despesa 11? |
| 09:24–10:44 | Depuração de `Execute` | O que significa a sequência de contagens 2, 0 e 1? |
| 10:44–11:24 | Resposta 204 e consulta ao banco | Como conferir se os vínculos antigos saíram? |
| 11:24–12:09 | Revisão do fluxo | Quando a substituição integral continua adequada? |

## 3. Por que reenviar uma informação que continua igual?

O professor reduz o problema a uma despesa com dois campos. O título é obrigatório e a descrição pode ser nula. Suponha que a base tenha os seguintes valores.

```json
{
  "title": "MacBook",
  "description": "Computador para estudo"
}
```

Agora considere duas intenções legítimas do usuário.

**Intenção A — alterar o título e conservar a descrição**

```json
{
  "title": "MacBook Pro",
  "description": "Computador para estudo"
}
```

**Intenção B — alterar o título e limpar a descrição**

```json
{
  "title": "MacBook Pro",
  "description": null
}
```

O servidor consegue distinguir essas duas intenções pelos valores enviados. A dúvida surge quando alguém tenta expressar a intenção A enviando somente o título.

```json
{
  "title": "MacBook Pro"
}
```

Para o DTO simplificado da próxima seção, esse JSON pode gerar a mesma propriedade `Description == null` que a intenção B. Uma regra que ignore todo valor nulo impediria o usuário de limpar a descrição. Uma regra que sempre copie o valor nulo apagaria a descrição de quem só queria manter o texto.

No fluxo escolhido para o CashFlow, o cliente informa o **estado final desejado dos campos editáveis**. Para conservar a descrição, envia novamente o texto. Para apagá-la, envia `null`. O exemplo com dois campos isola o problema. A requisição real também contém data, valor, tipo de pagamento e tags.

## 4. Campo ausente e null explícito no JSON

Os dois documentos JSON são diferentes. É a conversão para um objeto simples que pode perder a informação sobre a presença da propriedade.

```csharp
using System.Text.Json;

var omitted = JsonSerializer.Deserialize<ExpenseEdit>(
    """{"title":"MacBook Pro"}""",
    new JsonSerializerOptions(JsonSerializerDefaults.Web));

var cleared = JsonSerializer.Deserialize<ExpenseEdit>(
    """{"title":"MacBook Pro","description":null}""",
    new JsonSerializerOptions(JsonSerializerDefaults.Web));

Console.WriteLine(omitted!.Description is null); // True
Console.WriteLine(cleared!.Description is null); // True

public class ExpenseEdit
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
}
```

O exemplo usa uma propriedade anulável sem valor inicial e o comportamento usual de `System.Text.Json`. As strings literais brutas delimitadas com três aspas são uma sintaxe do C# 11. A mesma situação pode ser reproduzida com strings escapadas.

### Complemento — como preservar a intenção em uma atualização parcial

Se o contrato exigir a distinção entre “manter”, “apagar” e “trocar”, a aplicação pode observar se o membro está presente antes de perder essa informação.

```csharp
using var body = JsonDocument.Parse(json);

if (body.RootElement.TryGetProperty("description", out var description))
{
    expense.Description = description.ValueKind switch
    {
        JsonValueKind.Null => null,
        JsonValueKind.String => description.GetString(),
        _ => throw new JsonException("Descrição inválida.")
    };
}
```

| Entrada | `TryGetProperty` | Efeito do exemplo parcial |
|---|---|---|
| `{}` | `false` | Preserva a descrição. |
| `{"description": null}` | `true` | Atribui `null`. |
| `{"description": "Presente"}` | `true` | Atribui o texto recebido. |

Essa é uma demonstração de leitura de JSON. A aplicação ainda precisaria validar a operação, restringir quais campos podem mudar e verificar o proprietário. O professor mantém o DTO do PUT existente.

## 5. PUT, PATCH e o alcance da substituição

O endpoint estudado é `PUT /api/expenses/{id}`. No CashFlow, a rota identifica a despesa e o corpo representa o conjunto de campos que o cliente pode editar. O proprietário vem da autenticação. A API conserva a identidade do lançamento e administra os identificadores internos das ocorrências.

| Aspecto | PUT demonstrado no CashFlow | Possível contrato parcial com PATCH |
|---|---|---|
| O cliente descreve | Como os dados editáveis devem ficar. | Quais mudanças deseja realizar, conforme o formato adotado. |
| Manter uma descrição | Reenviar o texto atual. | Omitir a operação sobre a descrição, se o formato definir isso. |
| Limpar a descrição | Enviar `null` para o campo opcional. | Usar a operação ou o valor definido para remoção pelo formato escolhido. |
| Manter as classificações | Reenviar os códigos que devem permanecer. | Deixar a coleção intocada, se o contrato permitir. |

O HTTP define a intenção de substituir o estado do recurso com PUT. A aplicação especifica quais propriedades são editáveis e o que fazer quando um campo é omitido. O verbo, sozinho, não obriga o desserializador a exigir todos os membros do JSON.

PATCH permite aplicar mudanças parciais, mas trocar o atributo do controller para `[HttpPatch]` sem mudar o contrato manteria a ambiguidade de `Description`. Um formato possível é o JSON Merge Patch, no qual a ausência de um membro preserva seu conteúdo, `null` indica remoção e um array fornecido substitui o array anterior. Uma API precisa decidir como essa remoção se traduz para a propriedade anulável do domínio.

## 6. Aplicando o mesmo raciocínio à lista de tags

A requisição construída na aula 216 inicializa a coleção.

```csharp
// Em CashFlow.Communication.Requests.RequestExpenseJson
public List<Tag> Tags { get; set; } = [];
```

Com a desserialização usual e sem tratamento adicional de presença, omitir `tags` preserva a lista vazia criada pelo inicializador. O código de atualização remove os vínculos anteriores e mapeia os valores da requisição.

Considere a despesa 11, que inicialmente possui `[1, 8]`. Cada linha abaixo é um cenário independente com os demais campos válidos.

| Campo enviado | Resultado esperado na estratégia estudada | Motivo |
|---|---|---|
| `"tags": [1, 8]` | `[1, 8]` | Os códigos permanecem, ainda que as ocorrências sejam recriadas. |
| `"tags": [7]` | `[7]` | Apenas Lazer integra o estado final pedido. |
| `"tags": [1, 7]` | `[1, 7]` | Essencial permanece como classificação e Lazer entra. |
| `"tags": [7, 7]` | `[7]` | O mapa da aula 216 elimina repetições. |
| `"tags": []` | `[]` | A despesa deve ficar sem classificações. |
| `"tags": [0]` | `[0]` | Zero representa Saúde. |
| Campo `tags` omitido | Pode resultar em `[]`. | O DTO inicializado não registra que o campo veio ausente. |
| `"tags": null` | Depende da política de entrada. | Nulo explícito pode ser rejeitado ou chegar ao DTO. A gravação não testa esse caso. |
| `"tags": [7, 25]` | A atualização deve ser recusada. | O código 25 está fora do enum demonstrado e a validação precede o `Clear`. |

**Implicação para o front-end.** Para editar apenas o título, carregue os detalhes antes de montar o formulário. A listagem resumida da aula 217 não fornece as classificações. Preencher o formulário com um item da listagem e inicializar `tags` como `[]` pode apagar vínculos válidos ao salvar.

## 7. Ocorrência de tag e classificação são coisas diferentes

A tabela `Tags` representa ocorrências ligadas a uma despesa. As opções disponíveis são valores predefinidos no enum.

| Campo | O que identifica | Exemplo antes do PUT |
|---|---|---|
| `Expenses.Id` | A despesa que está sendo editada. | 11 |
| `Expenses.UserId` | O proprietário. | 1 |
| `Tags.Id` | Uma ocorrência persistida. | 1 ou 2 |
| `Tags.ExpenseId` | A despesa à qual pertence a ocorrência. | 11 |
| `Tags.Value` | A opção escolhida. | 1 ou 8 |

A gravação acrescenta uma correspondência ao que já sabíamos do catálogo.

| Código | Classificação confirmada |
|---:|---|
| 0 | Saúde |
| 1 | Essencial |
| 7 | Lazer |
| 8 | Educação |

Quando o professor diz que as tags não estão associadas a outras informações, o detalhe relevante é que, no modelo apresentado, nenhuma outra funcionalidade depende da identidade individual das ocorrências. Elas possuem, sim, uma associação obrigatória com a despesa.

Excluir a ocorrência de Educação da despesa 11 mantém a opção Educação disponível no sistema e preserva as ocorrências de Educação que pertencem a outras despesas.

## 8. Comparar coleções ou substituir tudo?

Imagine que as classificações atuais sejam `[1, 8]` e que o usuário envie `[1, 7]`. Há duas formas de chegar ao mesmo conjunto final.

| Ação | Atualização por diferenças | Substituição da aula |
|---|---|---|
| Essencial, código 1 | Manter a ocorrência antiga. | Remover a ocorrência antiga e criar outra de valor 1. |
| Educação, código 8 | Remover. | Remover. |
| Lazer, código 7 | Inserir. | Inserir. |
| Total de ocorrências afetadas | Uma retirada e uma inclusão. | Duas retiradas e duas inclusões. |

A primeira estratégia precisa descobrir três conjuntos. Os códigos presentes apenas no estado antigo saem. Os presentes apenas no estado solicitado entram. Os comuns aos dois podem conservar a ocorrência original.

A segunda usa toda a lista recebida como fonte para reconstruir a coleção. A regra é simples o suficiente para dispensar comparações explícitas no caso de uso.

### Por que a demonstração com o MacBook não distingue essas estratégias?

A troca de `[1, 8]` por `[7]` não tem nenhuma classificação em comum. Ambas as estratégias acabam removendo as duas antigas e inserindo uma nova. Para descobrir se a implementação preserva uma ocorrência inalterada, precisamos repetir uma opção, por exemplo, trocar `[1, 8]` por `[1, 7]` e conferir o `Tags.Id` do valor 1.

## 9. O critério de escolha do professor

A hipótese apresentada é que o usuário registra muitas despesas e raramente volta a editar uma delas. O catálogo mostrado tem dez opções e o cadastro já evita códigos duplicados. O volume por lançamento é pequeno nesse modelo.

| Situação | Impacto na decisão |
|---|---|
| Classificações simples e poucas edições | A substituição integral mantém o caso de uso curto. |
| Muitas associações ou edições frequentes | Regravar tudo pode aumentar o trabalho do banco. |
| Outra tabela referencia `Tags.Id` | Apagar e recriar pode invalidar vínculos ou falhar por restrição de integridade. |
| A ocorrência guarda autor, data ou histórico próprio | Recriar pode descartar informações que deveriam ser preservadas. |
| A mesma lista é reenviada com frequência | Uma atualização por diferenças pode evitar escritas nas dependentes. |

A frequência de edição é uma avaliação do professor sobre o produto. A gravação não fornece métricas de utilização ou medição de desempenho. A escolha favorece simplicidade nas condições descritas e deve ser revista se os requisitos mudarem.

## 10. O fluxo de Execute e a posição exata do Clear

A atualização começa pela validação do corpo. Em seguida, o caso de uso obtém o usuário, consulta a despesa daquele proprietário com as tags e trata a ausência do recurso. Só depois modifica a coleção.

```mermaid
flowchart TD
    A["Validar a requisição"] --> B["Obter usuário e consultar a despesa com tags"]
    B --> C{"Despesa acessível?"}
    C -->|Não| D["Tratar como não encontrada"]
    C -->|Sim| E["Limpar, mapear e persistir"]
```

O diagrama começa assumindo uma chamada autenticada. Uma falha de validação encerra o processo já na primeira etapa.

### Mudança em relação à aula 203

```diff
 if (expense is null)
 {
     throw new NotFoundException(
         ResourceErrorMessages.ExpenseNotFound);
 }

+expense.Tags.Clear();
 _mapper.Map(request, expense);

 _repository.Update(expense);
 await _unitOfWork.Commit();
```

A posição da linha expressa a ordem das operações.

- **Depois da validação.** Uma tag inválida deve impedir qualquer mudança na entidade.
- **Depois da consulta e do tratamento de ausência.** O método precisa de uma despesa existente, permitida e carregada.
- **Antes do mapeamento.** A coleção antiga é esvaziada e o mapa preenche a coleção com a seleção solicitada.
- **Antes do commit.** O contexto consegue avaliar as alterações da despesa e de suas dependentes em uma mesma unidade de trabalho.

Se `Clear()` fosse executado depois do mapa, ele removeria justamente a tag de valor 7 recém-criada. Como a coleção vazia é permitida, isso poderia produzir um `204` com um estado final incorreto.

## 11. UpdateExpenseUseCase consolidado

A reconstrução abaixo usa as quatro dependências das aulas 193 e 203. O método auxiliar de validação ilustra a conversão de erros do FluentValidation para a exceção de validação da aplicação. O acréscimo da aula está destacado no método `Execute`.

```csharp
public class UpdateExpenseUseCase : IUpdateExpenseUseCase
{
    private readonly IExpensesUpdateOnlyRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILoggedUser _loggedUser;

    public UpdateExpenseUseCase(
        IExpensesUpdateOnlyRepository repository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILoggedUser loggedUser)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _loggedUser = loggedUser;
    }

    public async Task Execute(long id, RequestExpenseJson request)
    {
        Validate(request);

        var loggedUser = await _loggedUser.Get();

        var expense = await _repository.GetById(loggedUser, id);

        if (expense is null)
        {
            throw new NotFoundException(
                ResourceErrorMessages.ExpenseNotFound);
        }

        expense.Tags.Clear(); // Alteração da aula 218

        _mapper.Map(request, expense);

        _repository.Update(expense);

        await _unitOfWork.Commit();
    }

    private static void Validate(RequestExpenseJson request)
    {
        var result = new ExpenseValidator().Validate(request);

        if (result.IsValid)
            return;

        var messages = result.Errors
            .Select(error => error.ErrorMessage)
            .ToList();

        throw new ErrorOnValidationException(messages);
    }
}
```

O trecho pressupõe os namespaces da aplicação, AutoMapper, LINQ e os contratos da solução. O nome do recurso de erro e a assinatura exata do construtor da exceção devem seguir o projeto existente.

### Onde está a autorização de acesso à despesa?

O caso de uso passa `loggedUser` e `id` ao repositório. A consulta filtra a compra pelo identificador e pelo proprietário autenticado. Se o registro pertencer a outra pessoa, o filtro não retorna a entidade e o código não alcança `Clear()`.

Isso preserva o comportamento de recurso não encontrado adotado nas aulas anteriores. O corpo da requisição não escolhe o proprietário da despesa.

## 12. Por que a alteração depende do Include da aula 217?

O repositório já tinha uma consulta compartilhada pelos caminhos de leitura e edição.

```csharp
private IIncludableQueryable<Expense, ICollection<Tag>> GetFullExpense()
{
    return _dbContext.Expenses
        .Include(expense => expense.Tags);
}

async Task<Expense?> IExpensesUpdateOnlyRepository.GetById(
    User user, long id)
{
    return await GetFullExpense()
        .FirstOrDefaultAsync(expense =>
            expense.Id == id && expense.UserId == user.Id);
}
```

`Tag` representa a entidade. O tipo `IIncludableQueryable` pertence a `Microsoft.EntityFrameworkCore.Query`. O método de edição preserva o rastreamento padrão do contexto no projeto.

O `Include` carrega os vínculos antigos. O rastreamento permite ao EF Core acompanhar a mudança de relacionamento. As duas decisões cumprem funções distintas.

| Consulta em um contexto novo | Coleção antes de `Clear()` | Risco para a estratégia da aula |
|---|---|---|
| Com `Include` e rastreamento padrão | Duas entidades antigas conhecidas pelo contexto. | O contexto tem a informação necessária para detectar a remoção. |
| Sem `Include` e sem outra forma de carregar as tags | A coleção pode estar vazia mesmo com duas linhas no banco. | O código pode acrescentar a nova classificação e deixar as antigas persistidas. |
| Com `Include` e `AsNoTracking()` | A coleção pode conter as duas entidades, mas elas chegaram desconectadas. | Depois de esvaziá-la, anexar apenas o estado final não informa ao contexto quais dependentes antigas desapareceram. |

### Por que Update não resolve sozinho?

Imagine que o contexto só conheça a despesa 11 e uma entidade nova de valor 7. As ocorrências antigas de valores 1 e 8 não aparecem no grafo recebido. Uma chamada a `Update` sobre esse grafo não exige que o EF consulte o banco e descubra automaticamente todas as linhas que ficaram de fora.

Para essa estratégia funcionar, o contexto precisa conhecer os vínculos anteriores. Há outras formas de implementar substituição, inclusive comandos explícitos no repositório. A aula resolve o problema com `Include` e uma consulta rastreada.

## 13. O que Clear faz na memória?

A navegação da entidade é uma coleção de objetos.

```csharp
public ICollection<Tag> Tags { get; set; } = new List<Tag>();
```

No caso da implementação mutável usada aqui, `Clear()` remove todos os elementos da coleção. O objeto da despesa continua existindo. A coleção permanece utilizável e a nova contagem é zero.

```csharp
var before = expense.Tags.ToArray();

expense.Tags.Clear();

Console.WriteLine(before.Length);       // 2 no exemplo da aula
Console.WriteLine(expense.Tags.Count);  // 0
```

O array `before` preserva referências às instâncias antigas. Esse exemplo permite enxergar por que esvaziar a coleção não destrói imediatamente os objetos. O rastreador do EF Core também pode continuar mantendo referências a eles até concluir o salvamento.

**O banco ainda não recebeu um comando de exclusão por causa dessa linha.** A execução de `Clear()` altera a coleção em memória. A detecção de mudanças e a persistência são etapas posteriores do fluxo. Se o código parar antes de salvar e o contexto for descartado, a limpeza isolada não altera o banco.

## 14. Como uma tag removida da coleção pode virar um DELETE?

A migration da aula 215 definiu `Tags.ExpenseId` como chave estrangeira obrigatória. Cada ocorrência precisa de uma despesa. Quando a associação é rompida, o EF Core precisa resolver o que acontecerá com a dependente que ficou sem o vínculo obrigatório.

No modelo rastreado da aula, com o comportamento usual de exclusão de órfãos e sem reatribuição a outra despesa, o EF Core trata as ocorrências antigas como candidatas à exclusão. Esse comportamento é conhecido como **exclusão de órfãos** (*orphan deletion*).

```mermaid
flowchart TD
    A["Despesa 11 rastreada com duas ocorrências"] --> B["Clear rompe os vínculos em memória"]
    B --> C["O EF detecta a mudança na relação obrigatória"]
    C --> D["Ocorrências antigas ficam marcadas para exclusão"]
    D --> E["SaveChanges envia as alterações ao banco"]
```

Um relacionamento opcional poderia permitir que a FK fosse alterada para `NULL`. Um relacionamento obrigatório configurado para impedir a exclusão automática pode exigir reatribuição ou remoção explícita e gerar erro se ficar inválido. A simples presença de uma coleção C# não define toda a política de persistência.

### Exclusão de órfãos e ON DELETE CASCADE

| Pergunta | Atualizar as tags da despesa 11 | Excluir a despesa 11 |
|---|---|---|
| O registro em `Expenses` permanece? | Sim. | Não. |
| O que acontece com a relação? | O código remove os elementos da navegação. | A entidade principal é excluída. |
| Qual é o mecanismo relevante? | Detecção das relações rompidas e tratamento das dependentes órfãs pelo EF Core. | A política de exclusão em cascata, que pode ser aplicada pelo EF ou pela FK do banco conforme o fluxo. |
| O banco recebe exclusão da linha principal? | Não. | Sim, se for uma exclusão física. |

O MySQL não dispara `ON DELETE CASCADE` simplesmente porque o título mudou ou porque um programa C# esvaziou uma lista. A ação da FK exige a exclusão da linha referenciada. Na atualização demonstrada, a compra continua cadastrada com o mesmo ID.

## 15. O que o AutoMapper reconstrói?

A chamada trabalha sobre a instância que já foi carregada.

```csharp
_mapper.Map(request, expense);
```

O primeiro argumento fornece os dados de entrada. O segundo é o destino existente. O mapa da aula 216 trata a conversão de opções do contrato em entidades e remove os códigos repetidos antes de criar as ocorrências.

```csharp
using RequestTag = CashFlow.Communication.Enums.Tag;
using TagEntity = CashFlow.Domain.Entities.Tag;

// Recorte das configurações dentro do Profile
CreateMap<RequestTag, TagEntity>()
    .ForMember(
        dest => dest.Value,
        config => config.MapFrom(source => source));

CreateMap<RequestExpenseJson, Expense>()
    .ForMember(
        dest => dest.Tags,
        config => config.MapFrom(source => source.Tags.Distinct()));
```

O recorte mostra os membros relevantes. Preserve as demais configurações do perfil, especialmente as que mantêm a identidade e o proprietário sob controle da aplicação.

Se a entrada for `[7, 7]`, ambas as opções representam Lazer. O `Distinct()` produz um valor para o mapa de elemento e a coleção recebe uma ocorrência. Essa etapa trata a repetição na entrada. Ela não é responsável por comparar as linhas antigas do banco com a nova seleção.

### Afinal, a chamada explícita a Clear é indispensável?

A documentação do AutoMapper informa que, ao mapear para uma coleção de destino existente, o comportamento padrão limpa a coleção antes de preenchê-la. Sob essa configuração, o `expense.Tags.Clear()` explícito **pode ser redundante**.

A linha permanece no exemplo porque é a implementação escolhida e demonstrada pelo professor. Ela deixa explícita a intenção de substituir a coleção. A gravação confirma que o fluxo funciona com essa chamada. Não há uma comparação executada com e sem ela que demonstre sua necessidade técnica no perfil real.

Se a aplicação usar um mapeamento personalizado que preserve ou reconcilie elementos, limpar manualmente a coleção antes do mapa poderá interferir nessa estratégia. Uma forma de decidir é executar os mesmos testes de persistência em duas versões isoladas do código e comparar os vínculos finais e os comandos emitidos.

## 16. A nova entidade aparece com Id igual a zero

O professor observa que a ocorrência recém-mapeada tem `Id = 0`. No contexto de uma chave numérica gerada pelo banco, zero é o valor padrão antes de atribuir uma chave definitiva.

| Propriedade | Valor relevante | Interpretação |
|---|---:|---|
| `expense.Id` | 11 | O lançamento já existe. |
| `expense.UserId` | 1 | O lançamento pertence à conta autenticada. |
| `newTag.Id` | 0 antes da geração da chave | Nova ocorrência no cenário demonstrado. |
| `newTag.Value` | 7 | A classificação escolhida é Lazer. |
| `newTag.ExpenseId` | 11 após a persistência | A nova ocorrência aponta para a mesma despesa. |

Quando o EF Core identifica uma nova dependente nessa coleção, pode rastreá-la como `Added` e sincronizar sua FK com a chave da principal. A chave definitiva da ocorrência é obtida de acordo com o mapeamento de geração de valores. O rastreador pode manter valores temporários internamente.

Há duas razões para evitar a regra genérica “zero sempre significa INSERT”. A primeira é que o comportamento depende da configuração da chave e do estado da entidade. A segunda é que **`Tag.Value = 0` é uma classificação válida**, Saúde. A interpretação da chave primária não se aplica ao código da classificação.

O professor confirma a gravação de `Value = 7` para `ExpenseId = 11`. Ele não informa o novo valor definitivo de `Tags.Id`.

## 17. Inspecionando o ChangeTracker

A tabela abaixo descreve o estado esperado para esse modelo após o EF Core detectar as mudanças e antes de salvar. É uma explicação técnica complementar. O professor mostra a coleção no depurador, sem apresentar uma captura do `ChangeTracker`.

| Objeto rastreado | Estado esperado | Justificativa |
|---|---|---|
| Despesa 11 | `Modified` | O título, o valor e outros campos mudaram. |
| Antiga ocorrência Essencial | `Deleted` | O vínculo obrigatório foi removido sem reatribuição. |
| Antiga ocorrência Educação | `Deleted` | O mesmo tratamento vale para a segunda dependente. |
| Nova ocorrência Lazer | `Added` | A entidade foi criada pelo mapa e associada à despesa. |

A detecção baseada em snapshots pode ocorrer na chamada a `SaveChanges`. A configuração do momento de exclusão de órfãos também influencia quando os estados aparecem. Portanto, `Tags.Count == 0` logo após o `Clear` não prova que o rastreador já atualizou todos os estados.

Em ambiente de desenvolvimento, uma forma de conferir a interpretação do contexto é executar o seguinte trecho na infraestrutura, usando a mesma instância do contexto que fará o commit.

```csharp
_dbContext.ChangeTracker.DetectChanges();
var details = _dbContext.ChangeTracker.DebugView.LongView;
```

Inspecione `details` no depurador. Confira a identidade da despesa, os valores antigos e novos, as chaves estrangeiras e os estados das dependentes. A chamada a `DetectChanges()` força a detecção naquele ponto e pode antecipar o momento em que os estados ficam visíveis.

Esse diagnóstico pertence à infraestrutura. O caso de uso continua dependente dos contratos de repositório e unidade de trabalho.

## 18. Do repositório ao commit

O código já existente termina com as seguintes chamadas.

```csharp
_repository.Update(expense);
await _unitOfWork.Commit();
```

A primeira mantém o contrato de atualização do repositório. Uma entidade carregada e rastreada pelo mesmo contexto normalmente pode ter suas alterações detectadas ao salvar, mesmo sem chamar `DbSet.Update` explicitamente. O projeto conserva sua abstração, e a aula não altera a implementação desse método.

A unidade de trabalho concentra o salvamento. Na configuração usual do EF Core com provedor transacional, as mudanças de uma única chamada a `SaveChangesAsync()` são aplicadas em uma transação.

```mermaid
sequenceDiagram
    participant U as Caso de uso
    participant R as Repositório
    participant C as Contexto EF Core
    participant B as Banco
    U->>R: Buscar despesa do usuário com tags
    R->>C: Executar consulta rastreada
    C->>B: Consultar o lançamento e vínculos
    B-->>C: Despesa 11 com valores 1 e 8
    C-->>R: Entidade rastreada
    R-->>U: Mesma instância de Expense
    U->>U: Limpar e mapear a seleção 7
    U->>R: Informar a atualização
    U->>C: Solicitar salvamento via unidade de trabalho
    C->>B: Persistir a despesa e suas dependentes
    B-->>C: Confirmar a operação
    C-->>U: Concluir o commit
```

O diagrama representa as responsabilidades lógicas. A gravação não mostra a ordem dos comandos SQL, o número de idas ao banco ou os lotes gerados pelo provedor.

### O que acontece se a inclusão da nova tag falhar?

Se as remoções e a inclusão fizerem parte da mesma chamada transacional e ocorrer uma falha, a reversão preserva os dados anteriores no banco. Separar as remoções e inclusões em dois commits independentes criaria o risco de salvar uma despesa sem as classificações que deveriam substituí-las.

A reversão do banco não restaura automaticamente a lista de objetos C# que o programa alterou. Para investigar o estado persistido após uma falha, faça uma leitura em um novo contexto e trate o ciclo de vida da unidade de trabalho que falhou.

## 19. Reprodução no Swagger e confirmação no MySQL

O professor autoriza a requisição com o token da conta proprietária e informa o ID 11 no endpoint de atualização.

| Campo | Antes | Depois |
|---|---|---|
| ID da despesa | 11 | 11 |
| ID do proprietário | 1 | 1 |
| Título | MacBook | MacBook Pro |
| Descrição | Texto anterior sem relevância para o exemplo | Presente |
| Valor | R$ 3.600,00 | R$ 3.700,00 |
| Tipo de pagamento | 1 | 0 |
| Tags | `[1, 8]` | `[7]` |

### Corpo ilustrativo de `PUT /api/expenses/11`

```json
{
  "title": "MacBook Pro",
  "description": "Presente",
  "date": "2025-01-15T12:00:00Z",
  "amount": 3700,
  "paymentType": 0,
  "tags": [7]
}
```

A data completa não é lida na transcrição. Se o objetivo for conservar a data existente, reenvie a data real obtida no GET. Os campos `paymentType` e `tags` utilizam enums diferentes.

### Pontos de depuração

| Ponto | O que observar |
|---|---|
| Depois de `Validate(request)` | O corpo e o código 7 foram aceitos. |
| Depois de `GetById` | A despesa correta contém duas ocorrências. |
| Depois de `Clear()` | A coleção está vazia. |
| Depois do mapa | Uma ocorrência de Lazer, ainda sem chave definitiva. |
| Depois de `Commit()` | A execução conclui sem exceção e o endpoint devolve `204 No Content`. |

O status `204` indica sucesso sem corpo de resposta. A seguir, o professor executa novamente a consulta de tags no Workbench. Os valores 1 e 8 saíram e o valor 7 aparece ligado à despesa 11.

Uma consulta de leitura para reproduzir a conferência é a seguinte.

```sql
SELECT
    e.Id AS ExpenseId,
    e.UserId,
    e.Title,
    e.Amount,
    t.Id AS TagId,
    t.`Value` AS TagValue
FROM Expenses AS e
LEFT JOIN Tags AS t ON t.ExpenseId = e.Id
WHERE e.Id = 11 AND e.UserId = 1
ORDER BY t.Id;
```

O `LEFT JOIN` permite inspecionar também o cenário em que a despesa permanece e todas as classificações foram removidas. Nesse caso, a linha da despesa aparece com os campos da tag nulos.

Outra conferência possível é chamar `GET /api/expenses/11` e verificar o array `[7]`. O professor confirma a mudança pelo MySQL. O GET posterior é uma proposta para automatizar a verificação.

## 20. E se o cliente enviar exatamente as mesmas tags?

Considere duas requisições completas idênticas, ambas solicitando `[7]` para a despesa 11. Sob a estratégia demonstrada, o sistema pode retirar a ocorrência atual e criar outra de valor 7 em cada chamada.

O usuário continua vendo apenas Lazer. A tabela pode mostrar identificadores de ocorrência diferentes. Essa distinção separa **o resultado pretendido da operação** da quantidade de comandos emitidos para produzi-lo.

O método PUT tem semântica idempotente. Repetir uma requisição idêntica deve produzir o mesmo efeito pretendido sobre o recurso. Se o contrato expõe a despesa e os códigos das classificações, manter esses códigos pode satisfazer esse requisito mesmo que a persistência recrie registros auxiliares.

A avaliação muda se o cliente puder referenciar diretamente cada ocorrência por ID, se os vínculos tiverem vida própria ou se a repetição disparar efeitos de negócio adicionais. Nesses casos, a mudança de identidade passa a ser observável e precisa ser considerada no desenho da operação.

### Custo em alterações de vínculos

A tabela considera o número de ocorrências removidas e inseridas. Ela não mede comandos SQL, lotes ou tempo de execução.

| Estado inicial | Estado pedido | Substituição integral | Atualização por diferenças |
|---|---|---|---|
| `[1, 8]` | `[7]` | 2 remoções e 1 inclusão | 2 remoções e 1 inclusão |
| `[1, 8]` | `[1, 7]` | 2 remoções e 2 inclusões | 1 remoção e 1 inclusão |
| `[1, 8]` | `[1, 8]` | 2 remoções e 2 inclusões | Nenhuma mudança de vínculo |
| `[1, 8]` | `[]` | 2 remoções | 2 remoções |

## 21. Complemento — quando vale preservar as ocorrências existentes?

Imagine que agora cada tag possua uma data de inclusão que precisa ser preservada. Ao editar `[1, 8]` para `[1, 7]`, a ocorrência de Essencial deve permanecer com o mesmo ID e a mesma data.

Nesse cenário, o programa pode trabalhar com os valores que entram, permanecem e saem. O método a seguir ilustra essa alternativa para uma coleção já carregada, com valores previamente validados e sem duplicidades preexistentes.

```csharp
using System.Collections.Generic;
using System.Linq;
using CashFlow.Domain.Entities;
using DomainTag = CashFlow.Domain.Enums.Tag;
using RequestTag = CashFlow.Communication.Enums.Tag;
using TagEntity = CashFlow.Domain.Entities.Tag;

static void SyncTags(Expense expense, IEnumerable<RequestTag> requested)
{
    var desired = requested
        .Select(code => (DomainTag)(int)code)
        .ToHashSet();

    foreach (var current in expense.Tags.ToList())
    {
        if (!desired.Contains(current.Value))
            expense.Tags.Remove(current);
    }

    var existing = expense.Tags
        .Select(tag => tag.Value)
        .ToHashSet();

    foreach (var code in desired.Except(existing))
    {
        expense.Tags.Add(new TagEntity
        {
            Value = code,
            Expense = expense,
            ExpenseId = expense.Id
        });
    }
}
```

O primeiro `ToHashSet()` reúne os códigos desejados. O `ToList()` dentro do laço cria uma cópia das referências para que seja possível remover itens da coleção original durante a iteração. `Except` encontra os valores que ainda precisam entrar.

### Como integrar a alternativa sem desfazer o próprio trabalho

O mapa da aula 216 também é usado pelo cadastro. Se o alterarmos globalmente para ignorar `Tags`, o POST pode deixar de criar as classificações. Se executarmos o mapa normal de coleção depois de `SyncTags`, ele poderá substituir novamente os objetos que acabamos de preservar.

Uma possibilidade é reservar um DTO ou mapa específico para edição, com a propriedade de tags ignorada nesse mapa, ou copiar explicitamente os campos escalares no fluxo alternativo.

```csharp
// Alternativa ao par Clear + Map, após validação e autorização.
expense.Title = request.Title;
expense.Description = request.Description;
expense.Date = request.Date;
expense.Amount = request.Amount;
expense.PaymentType = (CashFlow.Domain.Enums.PaymentType)(int)request.PaymentType;

SyncTags(expense, request.Tags);
```

Esse código pressupõe os códigos de enum alinhados nas duas camadas. Ele substitui a estratégia demonstrada e exige testes próprios. O professor mantém a versão simples no CashFlow.

## 22. Experimento complementar — repetição, coleção vazia e rollback

Para separar o efeito da substituição das particularidades do ORM, o experimento utilizou uma base SQLite em memória, chaves estrangeiras habilitadas e IDs de ocorrência autoincrementados. A despesa 11 começou com `[1, 8]`. Uma segunda despesa, ID 12, pertencia a outra conta e tinha a classificação 1.

O experimento usou SQL explícito para atualizar o título, remover as ocorrências da despesa 11 e inserir os novos valores dentro de uma transação. Os resultados abaixo foram observados nesse ambiente isolado.

| Etapa | Linhas da despesa 11 no formato `(Id, Value)` | O que foi conferido |
|---|---|---|
| Estado inicial | `(1, 1)` e `(2, 8)` | Duas classificações anteriores. |
| Substituir por `[7]` | `(4, 7)` | Lazer passa a ser a única classificação. |
| Repetir `[7]` | `(5, 7)` | Mesmo código, nova identidade de ocorrência. |
| Tentar inserir 1 e, em seguida, um valor nulo inválido | `(5, 7)` após a reversão | A violação de `NOT NULL` interrompeu a operação e a transação foi revertida. |
| Substituir por `[]` | Nenhuma ocorrência | O registro da despesa 11 permaneceu na tabela principal. |
| Substituir por `[0]` | `(6, 0)` | A opção de código zero foi gravada. |

A ocorrência `(3, 1)` da despesa de controle permaneceu inalterada. Isso também explica por que a primeira nova ocorrência da despesa 11 recebeu ID 4.

A tentativa com valor nulo foi forçada diretamente no banco para exercitar a transação. Ela não representa uma requisição aceita pelo validator. O experimento comprova os resultados do SQL executado em SQLite. O comportamento do AutoMapper, a detecção de órfãos pelo EF Core e a tradução dos comandos para MySQL exigem testes da aplicação real.

## 23. Complemento — testes de regressão para a aula 203

O teste de integração anterior verificava `204 No Content`. Se a API respondesse 204 deixando as tags antigas no banco, essa única verificação continuaria passando. Há duas maneiras complementares de observar a mudança.

### 23.1. Teste unitário da instância alterada

O exemplo aproveita o padrão de builders e o método `CreateUseCase(user, expense)` da aula 203. Adapte os namespaces ao projeto. Os aliases evitam confundir o enum de comunicação, o enum de domínio e a entidade.

```csharp
using RequestTag = CashFlow.Communication.Enums.Tag;
using DomainTag = CashFlow.Domain.Enums.Tag;
using TagEntity = CashFlow.Domain.Entities.Tag;

[Fact]
public async Task Should_Replace_Expense_Tags()
{
    var user = UserBuilder.Build();
    var expense = ExpenseBuilder.Build(user);
    var request = RequestExpenseJsonBuilder.Build();

    expense.Tags.Clear();
    expense.Tags.Add(new TagEntity
    {
        Id = 1, Value = (DomainTag)1,
        ExpenseId = expense.Id, Expense = expense
    });
    expense.Tags.Add(new TagEntity
    {
        Id = 2, Value = (DomainTag)8,
        ExpenseId = expense.Id, Expense = expense
    });

    request.Tags = [(RequestTag)7, (RequestTag)7];
    var originalOwner = expense.UserId;
    var originalId = expense.Id;
    var useCase = CreateUseCase(user, expense);

    await useCase.Execute(originalId, request);

    var tag = Assert.Single(expense.Tags);
    Assert.Equal(7, (int)tag.Value);
    Assert.Equal(originalId, expense.Id);
    Assert.Equal(originalOwner, expense.UserId);
}
```

A chamada a `Clear()` dentro da preparação do teste serve apenas para controlar o estado produzido pelo builder antes de adicionar as duas ocorrências conhecidas. O teste usa `[7, 7]` para verificar a substituição e a eliminação de repetições no mapa real.

O mock precisa devolver a mesma instância de despesa que o teste inspeciona. Esse teste consegue verificar a coleção em memória e a preservação do proprietário. Ele não comprova por si só que as linhas antigas foram excluídas pelo banco.

### 23.2. Teste de integração com PUT seguido de GET

Prepare uma despesa exclusiva do cenário com os códigos 1 e 8 já persistidos. A fixture precisa fornecer um token do proprietário, o ID correto e um estado isolado dos demais testes. Os helpers `DoPut` e `DoGet` seguem os exemplos das aulas anteriores.

```csharp
[Fact]
public async Task Should_Persist_Only_The_Requested_Tag()
{
    var uri = $"api/expenses/{_expenseId}";

    async Task<int[]> ReadCodes()
    {
        using var response = await DoGet(
            requestUri: uri,
            token: _token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(body);

        var root = document.RootElement;
        Assert.Equal(_expenseId, root.GetProperty("id").GetInt64());

        return root.GetProperty("tags")
            .EnumerateArray()
            .Select(tag => tag.GetInt32())
            .OrderBy(code => code)
            .ToArray();
    }

    Assert.Equal(new[] { 1, 8 }, await ReadCodes());

    var request = RequestExpenseJsonBuilder.Build();
    request.Title = "MacBook Pro";
    request.Description = "Presente";
    request.Amount = 3700m;
    request.Tags = [(RequestTag)7];

    using var updated = await DoPut(
        requestUri: uri,
        request: request,
        token: _token);

    Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
    Assert.Equal(new[] { 7 }, await ReadCodes());
}
```

O trecho pressupõe xUnit, `System.Net`, `System.Text.Json`, `System.Linq`, `System.Threading.Tasks`, o alias `RequestTag` e os helpers do projeto. As expressões de coleção usam C# 12.

A primeira leitura confirma a pré-condição. A segunda detecta tanto `[1, 8, 7]` quanto `[]` ou `[7, 7]`. Ordenar os valores deixa o teste independente da ordem. Usar `Distinct()` na asserção esconderia repetições indevidas.

Se a regra a verificar for a recriação das próprias linhas, o GET público é insuficiente. Ele expõe os valores, sem os IDs das ocorrências. Nesse caso, consulte os registros em um novo contexto de teste antes e depois de repetir uma classificação em comum.

### 23.3. Outros cenários úteis

| Cenário | Resultado a conferir |
|---|---|
| Enviar `[]` | `204`, despesa existente e GET com array vazio. |
| Enviar `[0]` | Uma ocorrência de Saúde. |
| Enviar `[1, 7]` com estado inicial `[1, 8]` | Valores finais 1 e 7, cada um uma única vez. |
| Enviar `[7, 25]` | Erro de validação conforme a API e preservação de todos os dados anteriores. |
| Tentar editar despesa de outra conta | `404` conforme o fluxo de autorização estudado e preservação dos vínculos da outra conta. |
| Repetir o mesmo PUT | Mesmo estado funcional no GET seguinte. |
| Omitir `tags` ou enviar `null` | Conferir a política definida pelo contrato e pela configuração real do servidor. |

O status HTTP `400` é o esperado para as falhas de validação tratadas pelo CashFlow. A demonstração desta aula executa apenas o cenário de sucesso com `204`. Os testes propostos não foram executados em C#.

## 24. Dois riscos práticos para quem implementa o formulário

### Perder classificações ao usar um resumo incompleto

O botão de edição pode estar na tela de listagem, onde as tags não estão disponíveis. Se o formulário preencher apenas o que já recebeu e enviar uma lista vazia por conveniência, o servidor poderá entender que o usuário pediu a remoção de todas as classificações.

Uma sequência compatível com o contrato atual é carregar o detalhe pelo ID, preencher os campos editáveis, manter os valores que a pessoa não alterou e montar o PUT completo somente depois que os dados tiverem sido carregados.

### Sobrescrever alterações de outra sessão

Imagine duas abas abertas com a mesma despesa. A primeira muda as tags de `[1, 8]` para `[7]`. A segunda ainda guarda `[1, 8]` e envia uma alteração de título com os valores antigos. Sem controle de versão, a segunda gravação pode restaurar as classificações antigas.

Uma transação protege a aplicação conjunta das operações de cada salvamento. Ela não resolve sozinha o conflito entre duas versões de um formulário. Como evolução, a API pode usar concorrência otimista com um token de versão ou um contrato HTTP com `ETag` e `If-Match`. O controle precisa refletir também alterações apenas nos vínculos caso elas façam parte da versão da despesa.

Esses dois riscos são complementos de projeto. O professor não implementa versionamento nem altera o formulário na gravação.

## 25. Exercícios de revisão

1. Por que o cliente reenvia a descrição atual quando deseja alterar apenas o título?
2. Qual informação pode desaparecer ao desserializar um campo ausente e um campo explicitamente nulo em uma propriedade `string?`?
3. Uma despesa possui `[1, 8]`. Qual o risco de montar o PUT a partir de uma listagem que não traz tags?
4. Qual é a diferença entre enviar `[]` e `[0]`?
5. Para a entrada `[1, 7]` e o estado anterior `[1, 8]`, qual ocorrência uma atualização por diferenças conseguiria preservar?
6. Por que o exemplo `[1, 8]` para `[7]` não permite concluir, apenas pelo estado final, qual estratégia foi usada?
7. Quais hipóteses levaram o professor a optar pela substituição integral?
8. Por que `Clear()` deve vir depois do tratamento da despesa ausente e antes do mapeamento?
9. Qual risco existe ao executar `Clear()` em uma navegação que nunca foi carregada?
10. O que distingue a remoção de órfãos da exclusão em cascata da despesa?
11. Em que momento o banco é efetivamente alterado nesse fluxo?
12. Por que `Id = 0` e `Value = 0` têm interpretações diferentes?
13. Como `Distinct()` e `Clear()` contribuem para resultados diferentes no mesmo caso de uso?
14. O comportamento padrão do AutoMapper permite afirmar que o `Clear()` explícito é sempre necessário?
15. Uma nova ocorrência recebeu outro ID depois de repetir o PUT. Isso basta para provar que houve quebra de idempotência?
16. Por que um teste que verifica apenas `204` pode passar mesmo com a coleção incorreta?
17. Qual teste distingue a preservação de uma ocorrência da sua recriação com o mesmo valor?
18. Como duas sessões com formulários completos podem sobrescrever os dados uma da outra?

<details>
<summary><strong>Gabarito comentado — 18 respostas</strong></summary>

1. **Para comunicar o estado final desejado.** A descrição pode ser apagada de forma legítima. Reenviar o texto informa ao servidor que ele deve permanecer.
2. **A presença da propriedade.** Os dois documentos JSON podem deixar `Description` com o mesmo valor nulo no DTO. Uma operação parcial precisa conservar essa informação por algum mecanismo.
3. **Apagar classificações sem intenção.** Uma lista inicializada como vazia pode chegar ao mapeamento e substituir os vínculos anteriores. Use a consulta detalhada para preencher o formulário.
4. **Ausência de classificações e Saúde.** A primeira entrada deixa a despesa sem tags. A segunda cria uma ocorrência válida de código zero.
5. **A ocorrência de Essencial, código 1.** Esse valor está nas duas seleções. A estratégia diferencial pode conservar inclusive seu ID original.
6. **Não há valores em comum.** Tanto a substituição integral quanto a comparação por diferenças precisam retirar 1 e 8 e criar 7.
7. **Edições pouco frequentes, coleção pequena e ocorrências sem dependências próprias relevantes.** Nesse cenário, o professor prioriza uma regra curta e previsível.
8. **A despesa precisa existir e ser acessível.** Se o mapa vier primeiro, o `Clear` seguinte apagará as próprias ocorrências solicitadas.
9. **As linhas antigas podem permanecer.** A coleção vazia em memória não representa obrigatoriamente uma despesa sem classificações no banco.
10. **A identidade da principal permanece na remoção de órfãos.** O EF trata o vínculo obrigatório rompido. A ação `ON DELETE CASCADE` do banco entra em jogo quando a linha principal é excluída.
11. **No salvamento da unidade de trabalho.** A alteração da coleção ocorre em memória. O contexto detecta e persiste as mudanças no fluxo de commit.
12. **São propriedades diferentes.** Uma chave numérica gerada com valor inicial zero pode indicar uma entidade nova. O código zero da classificação representa Saúde.
13. **Atuam em entradas distintas.** `Clear()` esvazia as ocorrências atuais da entidade. `Distinct()` elimina repetições nos novos códigos recebidos.
14. **Não.** O mapeamento padrão para uma coleção existente já pode esvaziá-la. Uma comparação com o perfil e o ORM reais permite verificar se a linha explícita é redundante nessa configuração.
15. **Não necessariamente.** Se o estado pretendido é a mesma despesa com os mesmos códigos e a identidade auxiliar não faz parte do contrato, o efeito funcional pode permanecer idêntico.
16. **O status não mostra os vínculos finais.** Um GET posterior ou uma consulta independente ao banco revela tags indevidas, ausentes ou duplicadas.
17. **Mantenha uma classificação comum e compare os IDs físicos.** Por exemplo, passe de `[1, 8]` para `[1, 7]` e confira a ocorrência de `Value = 1` antes e depois.
18. **A segunda sessão pode reenviar uma versão antiga dos campos que não editou.** Uma verificação de versão pode detectar o conflito antes de substituir a seleção atual.

</details>

## 26. Mapa mental e conclusão

```mermaid
mindmap
  root((Atualizar uma despesa))
    Contrato
      Reenviar campos preservados
      Distinguir nulo de ausência
      Informar a seleção final
    Consulta
      Usuário autenticado
      Incluir as tags
      Rastrear as entidades
    Substituição
      Clear remove vínculos em memória
      Distinct trata códigos repetidos
      AutoMapper cria ocorrências
    Persistência
      Órfãos antigos
      Nova ocorrência
      Commit da unidade de trabalho
    Conferência
      HTTP 204
      Despesa 11 preservada
      Lazer com código 7
```

O fluxo pode ser revisado seguindo três números. **Dois** vínculos foram carregados pelo repositório. **Zero** permaneceram na coleção imediatamente após a limpeza. **Uma** ocorrência de Lazer apareceu depois do mapeamento. O professor confirmou a persistência no MySQL ao consultar novamente as linhas da despesa 11.

Essa solução funciona porque o cliente informa a seleção final, o contexto conhece as ocorrências antigas e a aplicação pode recriá-las sem perder uma identidade de negócio relevante. Se algum desses pressupostos mudar, vale revisar a estratégia antes de reaproveitar a mesma linha de código em outro relacionamento.

### Referências técnicas

- [.NET — ICollection.Clear](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.icollection-1.clear?view=net-10.0)
- [AutoMapper — Comportamento ao mapear coleções existentes](https://docs.automapper.io/en/stable/Lists-and-arrays.html)
- [LINQ — Enumerable.Distinct](https://learn.microsoft.com/en-us/dotnet/api/system.linq.enumerable.distinct?view=net-10.0)
- [System.Text.Json — Campos ausentes e valores nulos explícitos](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations)
- [System.Text.Json — JsonElement.TryGetProperty](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.trygetproperty?view=net-10.0)
- [RFC 9110 — Semântica de PUT](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.3.4)
- [RFC 5789 — PATCH no protocolo HTTP](https://www.rfc-editor.org/rfc/rfc5789.html)
- [RFC 7396 — JSON Merge Patch](https://www.rfc-editor.org/rfc/rfc7396.html)
- [EF Core — Carregamento de navegações com Include](https://learn.microsoft.com/en-us/ef/core/querying/related-data/eager)
- [EF Core — Consultas com e sem rastreamento](https://learn.microsoft.com/en-us/ef/core/querying/tracking)
- [EF Core — Alterações de relacionamentos e exclusão de órfãos](https://learn.microsoft.com/en-us/ef/core/change-tracking/relationship-changes)
- [EF Core — Exclusão em cascata e remoção da coleção](https://learn.microsoft.com/en-us/ef/core/saving/cascade-delete)
- [EF Core — Detecção de mudanças](https://learn.microsoft.com/en-us/ef/core/change-tracking/change-detection)
- [EF Core — Inspeção do ChangeTracker em depuração](https://learn.microsoft.com/en-us/ef/core/change-tracking/debug-views)
- [EF Core — Valores temporários de chaves](https://learn.microsoft.com/en-us/ef/core/change-tracking/miscellaneous)
- [EF Core — Entidades desconectadas e atualização de grafos](https://learn.microsoft.com/en-us/ef/core/saving/disconnected-entities)
- [EF Core — Transações e SaveChanges](https://learn.microsoft.com/en-us/ef/core/saving/transactions)
- [MySQL — Ações de integridade referencial](https://dev.mysql.com/doc/refman/8.4/en/create-table-foreign-keys.html)
- [EF Core — Tratamento de conflitos de concorrência](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)
- [RFC 9110 — Requisições condicionais com If-Match](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.1.1)
- [EF Core — Estratégias de testes de persistência](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
