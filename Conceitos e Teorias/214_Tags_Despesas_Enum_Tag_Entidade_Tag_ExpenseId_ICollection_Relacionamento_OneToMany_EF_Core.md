# Aula 214 — Tags de despesas no CashFlow

> **Objetivo**  
> Modelar uma despesa que aceita zero, uma ou várias classificações predefinidas. Ao final, você deve conseguir distinguir os dois tipos chamados `Tag`, explicar por que `ExpenseId` é obrigatório em cada vínculo e identificar o que ainda falta para impedir repetições.
>
> **Resultado da aula**  
> O professor cria o enum `CashFlow.Domain.Enums.Tag`, a entidade `CashFlow.Domain.Entities.Tag` e a propriedade `Expense.Tags`. A coleção começa vazia. A criação da migration e a verificação do resultado ficam para a aula seguinte.
>
> **Fonte e escopo**  
> Transcrição de aproximadamente 7min19s. O professor cita saúde, lazer, educação e transporte. A lista completa exibida na tela, a grafia dos membros e os respectivos códigos numéricos não aparecem na fala. Os exemplos reconstroem o código em C# e usam valores ilustrativos. Os trechos sobre consultas, validação e índice único são complementos para estudo. Nenhum exemplo foi compilado ou executado durante a elaboração deste material.

**Leituras relacionadas**

- [Aula 87 — A entidade Expense e o enum PaymentType](87_Entidade_Expense_Domain_Entities_e_enum_PaymentType.md)
- [Aula 153 — User, relacionamento um para muitos e chave estrangeira](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md)
- [Aula 154 — Migrations e evolução do esquema](154_Entity_Framework_Core_Migrations_Dotnet_EF_Database_Update_Model_Snapshot_DbContext.md)
- [Aula 191 — Despesas do usuário autenticado](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md)
- [Aula 212 — Chaves estrangeiras e exclusão em cascata](212_Excluir_Conta_DeleteUserAccountUseCase_FindAsync_Remove_UnitOfWork_ForeignKey_OnDelete_Cascade_Restrict_SetNull_SetDefault.md)

## 1. Como classificar uma corrida de táxi até o hospital?

Imagine que você pagou R$ 38,00 por uma corrida até o hospital. Ao consultar o orçamento do mês, quer encontrar esse gasto tanto entre as despesas de **transporte** quanto entre as de **saúde**.

Se o sistema permitir apenas uma classificação, você terá de escolher qual informação perder. Se cadastrar a corrida duas vezes, o total do mês ficará R$ 38,00 acima do valor real.

A solução da aula mantém **uma única despesa de R$ 38,00 e duas tags**. O valor, a data e o título continuam na despesa. Cada tag registra uma maneira de classificar aquele gasto.

| Despesa | Valor | Tags |
|---|---:|---|
| 41 · Corrida até o hospital | R$ 38,00 | Transporte, Saúde |
| 42 · Consulta médica | R$ 150,00 | Saúde |
| 43 · Compra avulsa | R$ 12,00 | Nenhuma |

O total é **R$ 200,00**. Guarde esses três registros. Eles ajudam a entender a cardinalidade, a regra de duplicidade e uma armadilha em relatórios.

## 2. Roteiro da gravação

| Trecho | Assunto | Pergunta para orientar o estudo |
|---|---|---|
| 00:00–00:41 | Pedido do cliente | Quem define as classificações disponíveis? |
| 00:41–01:35 | Regras de associação | Quantas tags uma despesa aceita? |
| 01:35–02:13 | Enum no domínio | Onde ficam as opções? |
| 02:13–03:58 | Entidade e nomes em C# | Por que escrever `Enums.Tag Value`? |
| 03:58–05:24 | Identificação e persistência | Como distinguir duas ocorrências de Saúde? |
| 05:24–06:48 | Coleção na despesa | Qual tipo deve entrar em `ICollection<T>`? |
| 06:48–07:19 | Revisão e continuidade | O que falta verificar no banco? |

## 3. Regras de negócio e critérios de aceitação

O professor apresenta duas regras centrais. Classificar uma despesa é opcional e uma mesma despesa pode receber várias tags. Ao falar da segunda regra, ele antecipa que o sistema deverá impedir a repetição de uma classificação na mesma despesa.

| Situação | Aceitar? | Motivo |
|---|---|---|
| Cadastrar a despesa 43 sem tags | Sim | A quantidade mínima é zero. |
| Associar Saúde à despesa 42 | Sim | Uma classificação é suficiente. |
| Associar Saúde e Transporte à despesa 41 | Sim | As duas opções são distintas. |
| Associar Saúde duas vezes à despesa 41 | Não | A combinação de despesa e valor se repete. |
| Usar Saúde nas despesas 41 e 42 | Sim | Cada ocorrência pertence a uma despesa diferente. |
| Registrar uma tag sem despesa correspondente | Não | Cada ocorrência precisa de uma despesa. |

**O que significa N?** A coleção admite vários elementos. Se o catálogo tiver dez opções distintas e a regra impedir repetição, uma despesa poderá ter no máximo dez classificações diferentes. O exemplo com quatro opções não estabelece o tamanho do catálogo real.

A aula define a regra de unicidade. A decisão de rejeitar uma solicitação duplicada ou de remover repetições antes de salvar continua em aberto.

## 4. A mudança no projeto de domínio

O trabalho se concentra em três arquivos do projeto `CashFlow.Domain`.

| Arquivo | Alteração | Responsabilidade |
|---|---|---|
| `Enums/Tag.cs` | Criar | Declarar as opções disponíveis. |
| `Entities/Tag.cs` | Criar | Representar uma ocorrência de uma opção em uma despesa. |
| `Entities/Expense.cs` | Alterar | Permitir navegar da despesa para as ocorrências associadas. |

Leia o nome completo de cada tipo quando encontrar `Tag` em um trecho de código. A pergunta útil é se aquele trecho precisa de uma **opção do catálogo** ou de um **objeto vinculado a uma despesa**.

## 5. O enum define as opções

Em C#, um `enum` é um tipo de valor que dá nomes a constantes integrais. Ele permite escrever algo como `Tag.Health` no lugar de espalhar números pelo código.

### `CashFlow.Domain/Enums/Tag.cs`

```csharp
namespace CashFlow.Domain.Enums;

public enum Tag
{
    Health = 1,
    Leisure = 2,
    Education = 3,
    Transport = 4
}
```

Os identificadores em inglês e os números de 1 a 4 foram escolhidos para o exemplo. Para desenvolver sobre um projeto existente, preserve os valores declarados no código desse projeto.

Uma forma de entender o papel do enum é compará-lo com `PaymentType`, estudado na aula 87.

| Característica | `Expense.PaymentType` | `Tag.Value` |
|---|---|---|
| Pergunta que responde | Como o gasto foi pago? | Qual classificação foi aplicada? |
| Exemplo | Cartão de crédito | Saúde |
| Onde a propriedade fica | Na própria despesa | Em cada ocorrência de tag |
| Quantidade por despesa neste modelo | Um valor | Zero a várias ocorrências |

No modelo da aula, cada propriedade de enum representa uma escolha. A multiplicidade vem da coleção que a despesa mantém.

## 6. Por que criar uma entidade se o enum já existe?

Volte às despesas 41 e 42. Ambas usam Saúde. O valor `Health` é igual nos dois casos, mas cada associação tem identidade e ciclo de vida próprios. Remover Saúde da corrida deve preservar Saúde na consulta.

A entidade permite expressar três informações separadas.

- `Id` identifica a ocorrência.
- `Value` indica qual opção foi escolhida.
- `ExpenseId` indica a qual despesa a ocorrência pertence.

**Precisão técnica.** O EF Core consegue persistir uma propriedade enum diretamente, como ocorre com `PaymentType`. Em uma configuração relacional comum, o valor é armazenado por meio do tipo numérico subjacente. Também é possível configurar conversão para texto. A necessidade de uma linha por associação decorre da estratégia escolhida para representar **várias classificações por despesa**.

Uma propriedade única como `public Enums.Tag Tag { get; set; }` dentro de `Expense` permitiria guardar uma escolha por vez. Atribuir uma segunda opção substituiria a primeira.

## 7. A classe que representa uma tag aplicada

### `CashFlow.Domain/Entities/Tag.cs`

```csharp
namespace CashFlow.Domain.Entities;

public class Tag
{
    public long Id { get; set; }
    public Enums.Tag Value { get; set; }

    public long ExpenseId { get; set; }
    public Expense Expense { get; set; } = null!;
}
```

Essa reconstrução utiliza `long` para acompanhar os exemplos anteriores de `Expense.Id`. A fala confirma a finalidade dos membros. O tipo numérico exato de `Tag.Id` e a sintaxe de inicialização da referência foram inferidos.

| Membro | Papel no modelo | Exemplo para a tag Saúde da corrida |
|---|---|---|
| `Id` | Chave primária da ocorrência | `102` |
| `Value` | Valor escalar do enum | `Enums.Tag.Health` |
| `ExpenseId` | Chave estrangeira que aponta para `Expense.Id` | `41` |
| `Expense` | Navegação de referência | Objeto que representa a corrida, quando disponível |

No modelo relacional proposto, a chave estrangeira armazena o identificador da despesa. A navegação permite acessar o objeto correspondente em C#. Ela não exige uma segunda coluna com uma cópia da despesa.

## 8. Como o compilador distingue os dois tipos chamados Tag?

Os dois arquivos podem se chamar `Tag.cs` porque estão em diretórios diferentes. Em C#, o que distingue esses tipos é o **namespace declarado**.

| Nome completo | Natureza | Exemplo de uso |
|---|---|---|
| `CashFlow.Domain.Enums.Tag` | Enum | `Enums.Tag.Health` |
| `CashFlow.Domain.Entities.Tag` | Classe | `new Tag { Value = Enums.Tag.Health }` dentro de `Entities` |

No namespace `CashFlow.Domain.Entities`, o nome simples `Tag` identifica a classe local. O compilador consegue resolver `Enums.Tag` pelo namespace pai `CashFlow.Domain` e chegar ao tipo declarado em `CashFlow.Domain.Enums`.

Uma pasta chamada `Enums` ajuda a organizar o projeto. Quem determina o namespace é a declaração no código. Se um arquivo for movido sem alterar essa declaração, o nome completo do tipo permanece o mesmo.

### O erro que pode passar pela compilação

```csharp
namespace CashFlow.Domain.Entities;

public class Tag
{
    public Tag Value { get; set; } = null!;
}
```

Esse código declara uma propriedade que referencia outra instância da própria classe. C# permite referências desse tipo. O problema é que `Value` passou a representar outra entidade e perdeu a função de guardar uma classificação.

### Alternativa com aliases

Em um arquivo que usa os dois tipos, dê um nome local a cada um.

```csharp
using TagEntity = CashFlow.Domain.Entities.Tag;
using TagValue = CashFlow.Domain.Enums.Tag;

var item = new TagEntity
{
    ExpenseId = 41,
    Value = TagValue.Health
};
```

O alias só muda a forma de escrever o nome naquele arquivo. A identidade do tipo continua a mesma.

## 9. Por que a propriedade recebeu o nome Value?

Há dois problemas de nomes diferentes na aula. Um envolve o **tipo** da propriedade. O outro envolve o **nome** dado à propriedade.

```csharp
// Exemplo propositalmente inválido dentro da classe Tag.
public Enums.Tag Tag { get; set; }
```

Mesmo com o tipo qualificado corretamente, a propriedade se chamaria `Tag` dentro da classe `Tag`. Isso gera o erro de compilação **CS0542**. Uma propriedade comum não pode ter o mesmo nome do tipo que a contém.

```csharp
public Enums.Tag Value { get; set; }
```

Leia a declaração da esquerda para a direita. `public` permite o acesso, `Enums.Tag` define os valores que a propriedade representa e `Value` dá nome ao membro.

| Declaração dentro da classe `Tag` | Resultado |
|---|---|
| `public Tag Value { get; set; } = null!;` | Compila, mas referencia a própria entidade. |
| `public Enums.Tag Tag { get; set; }` | Gera CS0542 pelo nome da propriedade. |
| `public Enums.Tag Value { get; set; }` | Usa o enum e um nome de membro válido. |

## 10. A cardinalidade vista pelos dois lados

```mermaid
erDiagram
    EXPENSE ||..o{ TAG : possui
    EXPENSE {
        long Id PK
        string Title
        decimal Amount
    }
    TAG {
        long Id PK
        long ExpenseId FK
        int Value
    }
```

O diagrama mostra um recorte conceitual. `int` ilustra o armazenamento numérico do enum do exemplo. A migration ainda precisa confirmar os tipos físicos.

- **Da despesa para as tags**, leia `0..N`. Uma despesa pode existir sem nenhuma ocorrência.
- **Da tag para a despesa**, leia `1`. Cada ocorrência persistida deve apontar para exatamente uma despesa existente.

No vocabulário do EF Core, `Expense` é a entidade principal e `Tag` é a dependente. Uma relação obrigatória para a dependente é compatível com uma coleção vazia na principal.

**Por que `ExpenseId` não precisa ser anulável?** Uma despesa sem tags é representada por zero linhas associadas. Não é preciso criar uma linha de tag com `ExpenseId = null` para indicar ausência de classificação.

## 11. Como os dados ficariam em tabelas?

Usando as três despesas da seção 1, poderíamos representar as associações assim.

**Despesas**

| Id | Title | Amount |
|---:|---|---:|
| 41 | Corrida até o hospital | 38,00 |
| 42 | Consulta médica | 150,00 |
| 43 | Compra avulsa | 12,00 |

**Ocorrências de tags**

| Id | ExpenseId | Value | Leitura do valor no exemplo |
|---:|---:|---:|---|
| 101 | 41 | 4 | Transporte |
| 102 | 41 | 1 | Saúde |
| 103 | 42 | 1 | Saúde |

A última coluna traduz o código para facilitar a leitura. Não faz parte das propriedades propostas para a tabela. Os IDs são fictícios.

Observe como responder a três perguntas diferentes.

1. **Quais são as tags da corrida?** Busque as linhas cujo `ExpenseId` é 41. Os valores são 4 e 1.
2. **Quais despesas receberam Saúde?** Busque as linhas cujo `Value` é 1. Os identificadores das despesas são 41 e 42.
3. **Como remover Saúde apenas da corrida?** Identifique a ocorrência 102 ou a combinação `(41, 1)`. A ocorrência 103 continua vinculada à consulta.

O `Id` de cada ocorrência pode ser diferente mesmo quando `Value` é igual. Esse detalhe explica por que uma chave primária em `Id`, sozinha, permite duplicidades de negócio.

## 12. Por que o relacionamento é um para muitos?

Uma mesma classificação pode aparecer em várias despesas. Isso dá a impressão de que o modelo exige duas tabelas de entidades independentes ligadas por uma terceira tabela. Para decidir, observe o que uma linha de `Tag` representa.

| Pergunta | Modelo da aula | Possível modelo com catálogo no banco |
|---|---|---|
| Onde ficam as opções? | No enum em C#. | Em uma tabela de categorias. |
| O que representa Saúde? | Uma constante repetível em várias ocorrências. | Uma linha de catálogo com identidade própria. |
| Como vincular duas despesas a Saúde? | Duas ocorrências com o mesmo `Value` e `ExpenseId` diferentes. | Dois vínculos que apontam para a mesma categoria. |
| Qual é a relação entre entidades? | `Expense` 1:N `Tag`. | `Expense` N:N `Category` por meio dos vínculos. |

A segunda alternativa faria sentido se o cliente precisasse cadastrar categorias personalizadas, renomeá-las ou administrar suas cores sem atualizar o código. O pedido apresentado define opções preestabelecidas e o professor opta pelo enum.

## 13. A coleção dentro de Expense

A alteração central em `CashFlow.Domain/Entities/Expense.cs` é uma propriedade de navegação de coleção.

```csharp
public ICollection<Tag> Tags { get; set; } = new List<Tag>();
```

| Parte | Significado |
|---|---|
| `ICollection<Tag>` | Interface que oferece operações como `Add`, `Remove` e `Count`. |
| `Tag` | Entidade do namespace `CashFlow.Domain.Entities`. |
| `Tags` | Nome da propriedade de navegação na despesa. |
| `new List<Tag>()` | Implementação concreta que cria uma coleção vazia para cada nova instância. |

Uma `ICollection<Enums.Tag>` conteria somente os valores do enum. No desenho da aula, cada elemento também oferece `Id`, `ExpenseId` e `Expense`. Por isso a navegação usa a entidade.

A narração explica a inicialização, mas não expõe a sintaxe exata usada na tela. Em projetos com C# 12 ou superior, a expressão de coleção `= [];` também pode inicializar essa propriedade.

## 14. Classe Expense consolidada

A reconstrução reúne os campos da aula 87, o vínculo com o usuário e a coleção desta aula. Os membros já existentes devem ser preservados ao aplicar a alteração na solução.

```csharp
using System;
using System.Collections.Generic;
using CashFlow.Domain.Enums;

namespace CashFlow.Domain.Entities;

public class Expense
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public PaymentType PaymentType { get; set; }

    public long UserId { get; set; }
    public User User { get; set; } = null!;

    public ICollection<Tag> Tags { get; set; } = new List<Tag>();
}
```

Apesar do `using CashFlow.Domain.Enums;`, nesse arquivo a declaração de `Tag` no namespace atual tem precedência sobre o tipo importado. Em outro namespace que importe simultaneamente `Entities` e `Enums`, o nome simples pode ficar ambíguo. Nesse caso, use os aliases da seção 8.

A cadeia de relacionamentos agora permite partir do usuário, identificar uma despesa dele e examinar as classificações atribuídas a ela. O vínculo da tag com o proprietário passa pela despesa.

## 15. Coleção vazia, referência nula e dados ausentes

Considere uma despesa recém-criada.

```csharp
var expense = new Expense();

Console.WriteLine(expense.Tags.Count); // 0
Console.WriteLine(expense.Tags.Any()); // False
```

O exemplo utiliza LINQ para `Any()`. A inicialização permite consultar a coleção e adicionar elementos imediatamente. Ela também elimina o aviso de propriedade de referência não anulável sem inicialização, quando as referências anuláveis estão habilitadas.

| Expressão | Efeito em tempo de execução |
|---|---|
| `new List<Tag>()` | Cria uma coleção utilizável, inicialmente sem elementos. |
| `null!` | Mantém o valor nulo e suprime o aviso do compilador para aquela expressão. |
| `new Expense()` em `Tag.Expense` | Criaria outra despesa, mesmo sem haver dados de uma despesa correspondente. |

Há uma razão para tratar a coleção e a referência de modo diferente. Uma lista vazia é um estado válido de uma despesa. Criar uma despesa fictícia para preencher a navegação de uma tag inventaria uma associação.

**Limite do inicializador.** Com `get; set;` público é possível substituir a coleção posteriormente. O inicializador estabelece o estado inicial. Uma opção de encapsulamento, caso o projeto só precise alterar os elementos, é expor a coleção com `get;` e sem setter público.

```csharp
public ICollection<Tag> Tags { get; } = new List<Tag>();
```

Mesmo nessa variante, `Tags.Add(...)` continua permitido. A ausência do setter restringe a substituição da coleção inteira.

## 16. Montando o exemplo em memória

O trecho a seguir usa as classes reconstruídas para representar a corrida. Os IDs servem para reproduzir os dados da tabela. Na criação de novos registros, respeite a estratégia de geração de chaves da aplicação.

```csharp
using System;
using System.Linq;
using CashFlow.Domain.Entities;
using TagEntity = CashFlow.Domain.Entities.Tag;
using TagValue = CashFlow.Domain.Enums.Tag;

var expense = new Expense
{
    Id = 41,
    Title = "Corrida até o hospital",
    Amount = 38m
};

foreach (var value in new[] { TagValue.Transport, TagValue.Health })
{
    expense.Tags.Add(new TagEntity
    {
        ExpenseId = expense.Id,
        Expense = expense,
        Value = value
    });
}

Console.WriteLine(expense.Tags.Count); // 2
Console.WriteLine(expense.Tags.All(t => t.Expense == expense)); // True

foreach (var tag in expense.Tags)
{
    Console.WriteLine($"{tag.ExpenseId} - {tag.Value}");
}
```

O exemplo percorre objetos comuns em memória. Ele preenche os dois sentidos da relação explicitamente e omite os dados de cadastro irrelevantes para a demonstração. Não há chamada ao repositório ou ao banco.

**Experimento.** Acrescente `TagValue.Health` novamente ao array. O `Count` passará para 3 porque a lista aceita novas instâncias. A regra de negócio continua exigindo apenas uma ocorrência de Saúde para essa despesa.

## 17. O que a chave estrangeira garante?

Em condições usuais, o EF Core reconhece `Expense.Tags` como navegação de coleção, `Tag.Expense` como a referência inversa e `Tag.ExpenseId` como uma chave estrangeira compatível com `Expense.Id`.

A configuração abaixo explicita a mesma intenção para estudo. O professor não escreve essa configuração na gravação.

```csharp
// Em OnModelCreating, se for necessário configurar a relação explicitamente.
modelBuilder.Entity<CashFlow.Domain.Entities.Tag>()
    .HasOne(tag => tag.Expense)
    .WithMany(expense => expense.Tags)
    .HasForeignKey(tag => tag.ExpenseId)
    .IsRequired();
```

Leia cada chamada como uma frase. Uma ocorrência tem uma despesa. Essa despesa pode ter várias ocorrências. A coluna de ligação é `ExpenseId`. Toda ocorrência precisa de uma despesa.

| Mecanismo | O que ele protege | O que ainda pode ocorrer |
|---|---|---|
| `long ExpenseId` | A variável não comporta `null`. | O valor padrão pode ser `0`. |
| Coluna `NOT NULL` | A coluna exige um valor. | Um número pode apontar para uma despesa inexistente. |
| FK aplicada no banco | O identificador deve apontar para uma despesa existente. | Uma opção pode se repetir na mesma despesa. |
| Autorização na aplicação | Restringe operações às despesas permitidas para a conta. | A autorização por si só não verifica unicidade. |

Uma chave estrangeira válida também pode apontar para uma despesa de outra pessoa. Por isso, ao implementar a API, a consulta deve continuar respeitando o usuário autenticado, como na aula 191.

## 18. Complemento — quando a coleção contém todas as tags?

O professor apresenta a propriedade como o caminho para acessar as tags da despesa. Ao trabalhar com o EF Core, é preciso distinguir **ter uma navegação no modelo** de **ter carregado seus dados em uma consulta**.

Considere uma nova instância do contexto, sem carregamento automático ou preguiçoso e sem entidades relacionadas previamente rastreadas. Uma consulta que busca apenas a despesa pode deixar a coleção inicializada vazia, mesmo que haja linhas relacionadas no banco.

### Carregamento antecipado

```csharp
var expense = await context.Expenses
    .Include(e => e.Tags)
    .SingleOrDefaultAsync(e =>
        e.Id == expenseId && e.UserId == loggedUser.Id);
```

Com `using Microsoft.EntityFrameworkCore;`, `Include` solicita os dados relacionados na consulta. O filtro limita a busca à despesa do usuário autenticado. Verifique se `expense` é nula antes de acessar suas propriedades.

### Carregamento explícito

Se a aplicação já recuperou uma despesa rastreada e só depois percebeu que precisa das tags, pode carregá-las separadamente.

```csharp
if (expense is not null)
{
    await context.Entry(expense)
        .Collection(e => e.Tags)
        .LoadAsync();
}
```

Os trechos são alternativas. O segundo pressupõe que `expense` tenha sido obtida sem incluir a coleção.

### Projeção para uma tela de consulta

Se a tela só precisa do título e das opções escolhidas, projete os valores necessários.

```csharp
var result = await context.Expenses
    .Where(e => e.Id == expenseId && e.UserId == loggedUser.Id)
    .Select(e => new
    {
        e.Title,
        Tags = e.Tags.Select(t => t.Value).ToList()
    })
    .SingleOrDefaultAsync();
```

Aqui o próprio `Select` descreve quais dados relacionados devem fazer parte do resultado. A tradução final depende do provedor e da versão do EF Core. Os exemplos usam nomes ilustrativos para o contexto e as variáveis.

**Cuidado no diagnóstico.** Em consultas rastreadas, o EF Core pode conectar entidades que já estão no mesmo contexto. Uma coleção com algum elemento também pode estar incompleta. Para tomar uma decisão de negócio, consulte os vínculos necessários de maneira explícita.

## 19. Complemento — como impedir tags repetidas?

Imagine a inclusão da linha 104 na tabela de ocorrências da seção 11.

| Id | ExpenseId | Value | Decisão |
|---:|---:|---:|---|
| 102 | 41 | 1 | Saúde na corrida. Aceita. |
| 103 | 42 | 1 | Saúde na consulta. Aceita. |
| 104 | 41 | 1 | Saúde novamente na corrida. Repetida. |

A chave primária `104` é inédita e a despesa `41` existe. As verificações de chave primária e estrangeira seriam satisfeitas. A regra violada diz respeito ao par **`(ExpenseId, Value)`**.

### Verificação na aplicação

Se o contrato receber uma sequência de opções, a aplicação pode detectar repetições antes de montar as entidades. O exemplo adota a política de rejeitar repetições para demonstrar a validação. A aula ainda não define a política da API.

```csharp
using System;
using System.Collections.Generic;
using TagValue = CashFlow.Domain.Enums.Tag;

static bool AreTagsValid(IEnumerable<TagValue> values)
{
    var seen = new HashSet<TagValue>();

    foreach (var value in values)
    {
        if (!Enum.IsDefined(typeof(TagValue), value))
            return false;

        if (!seen.Add(value))
            return false;
    }

    return true;
}
```

O método recebe uma sequência não nula. Uma sequência vazia é válida. Se a API permitir omitir o campo ou enviar `null`, o contrato deverá definir como tratar essas situações. Em uma atualização parcial, omitir o campo pode ter um significado diferente de enviar uma lista vazia.

| Entrada ilustrativa | Resultado | Explicação |
|---|---|---|
| `[]` | `true` | A classificação é opcional. |
| `[Health, Transport]` | `true` | Ambas as opções existem e são distintas. |
| `[Health, Health]` | `false` | A segunda chamada a `Add` devolve `false`. |
| `[(TagValue)999]` | `false` | O enum do exemplo não declara o valor 999. |

O `HashSet<TagValue>` compara os valores do enum dentro dessa entrada. Trocar a navegação por uma coleção de entidades `HashSet<TagEntity>` com igualdade por referência ainda permitiria duas instâncias diferentes com o mesmo `Value`. A comparação precisa considerar a informação que a regra protege.

A validação local não conhece os registros salvos fora daquela sequência. Se a operação apenas acrescenta tags, também é necessário considerar as associações existentes.

### Garantia no banco relacional

Um índice único composto pode proteger a combinação mesmo quando duas requisições concorrentes tentam gravar o mesmo valor.

```csharp
modelBuilder.Entity<CashFlow.Domain.Entities.Tag>()
    .HasIndex(tag => new { tag.ExpenseId, tag.Value })
    .IsUnique();
```

Esse trecho é uma proposta adicional. Para que o banco imponha a regra, o índice precisa existir no esquema aplicado. Se já houver repetições em uma base existente, elas devem ser resolvidas antes da criação do índice.

| Índice único sobre | Consequência |
|---|---|
| `ExpenseId` | Limitaria cada despesa a uma única ocorrência. |
| `Value` | Impediria usar Saúde em duas despesas diferentes. |
| `ExpenseId, Value` | Permitiria diferentes opções na mesma despesa e a mesma opção em despesas diferentes. |

Um índice comum sobre `ExpenseId` pode ajudar na busca das linhas filhas. Ele não proíbe repetições do par.

## 20. Complemento — cuidados com os códigos do enum

Se o armazenamento for numérico, o banco pode conter `1` onde o código lê `Health`. Alterar o significado de `1` para `Leisure` em uma versão futura faria registros de saúde aparecerem como lazer, sem que nenhuma linha fosse editada.

Por isso, ao persistir códigos de enum, convém atribuir valores explícitos, mantê-los estáveis e planejar uma migração de dados quando a interpretação de um valor precisar mudar.

Outro detalhe é o valor padrão. No enum ilustrativo, o primeiro membro vale 1, mas `default(Enums.Tag)` vale zero. Assim, uma ocorrência criada sem preencher `Value` pode carregar um código sem membro correspondente.

- Uma despesa sem classificações possui **zero objetos** na coleção.
- Uma despesa com `new Tag()` em sua coleção possui **um objeto** cujo valor ainda pode ser inválido.

A validação com [`Enum.IsDefined`, estudada na aula 58](58_Validacao_de_Request_String_IsNullOrWhiteSpace_DateTime_Compare_e_Enum_IsDefined.md), ajuda a identificar códigos que não pertencem às opções previstas.

## 21. Aplicação prática — como evitar somar a mesma despesa duas vezes?

Retome os três gastos da seção 1. Um relatório por tag pode responder quanto foi gasto em cada classificação.

| Recorte | Despesas consideradas | Total |
|---|---|---:|
| Saúde | 41 e 42 | R$ 188,00 |
| Transporte | 41 | R$ 38,00 |
| Sem classificação | 43 | R$ 12,00 |
| Todas as despesas, uma vez por ID | 41, 42 e 43 | **R$ 200,00** |

Somar os três primeiros subtotais produz R$ 238,00. A diferença é exatamente o preço da corrida, que pertence a dois grupos. A unicidade de `(ExpenseId, Value)` não elimina essa sobreposição legítima.

Se a pergunta for “quanto gastei em Saúde **ou** Transporte?”, o resultado esperado é R$ 188,00. Uma forma de preservar uma linha por despesa é iniciar a consulta pelas despesas e filtrar pela existência de uma classificação.

```csharp
// TagValue é o alias de CashFlow.Domain.Enums.Tag.
var total = await context.Expenses
    .Where(e => e.UserId == loggedUser.Id)
    .Where(e => e.Tags.Any(t =>
        t.Value == TagValue.Health || t.Value == TagValue.Transport))
    .SumAsync(e => e.Amount);
```

O exemplo considera apenas os dados da seção 1 para esse usuário. `Any` responde se existe pelo menos uma classificação aceita. A corrida atende às duas condições e participa uma única vez da soma.

**E se usarmos `Distinct()` nos valores monetários?** Duas despesas diferentes podem custar R$ 38,00 cada. Eliminar valores monetários repetidos faria um gasto legítimo desaparecer. A unidade a preservar é a identidade da despesa.

## 22. O que revisar na próxima migration?

As classes descrevem o modelo em C#. A migration permitirá conferir como esse modelo será representado no banco. A gravação termina antes de o professor gerar a migration.

| Ponto de revisão | Pergunta para a próxima aula |
|---|---|
| Descoberta da entidade | O EF Core reconheceu `Tag` por meio da navegação em `Expense`? |
| Tabela | Qual nome o modelo atribuiu à tabela de ocorrências? |
| Chave primária | Como o banco gerará o identificador de uma tag? |
| Campo `Value` | Qual é a representação escolhida para o enum? |
| Chave estrangeira | `ExpenseId` aponta para a chave correta e impede valores nulos? |
| Exclusão | O que acontece com as tags quando a despesa é excluída? |
| Índices | Há um índice de busca ou também uma restrição de unicidade? |
| Compatibilidade | As despesas existentes permanecem válidas sem tags? |

Na aula 212, o relacionamento entre usuários e despesas foi observado no banco. A nova relação entre despesas e tags tem sua própria chave estrangeira. O EF Core costuma configurar exclusão em cascata para relações obrigatórias por convenção. A confirmação para este projeto depende da configuração e da migration efetivamente aplicada.

### Cenários para conferir depois da implementação

| Ação | O que observar |
|---|---|
| Consultar uma despesa antiga sem tags | A despesa continua acessível com zero ocorrências. |
| Salvar Saúde e Transporte na mesma despesa | As duas ocorrências apontam para a mesma despesa. |
| Reabrir a despesa em outro contexto com `Include` | Os valores vêm da persistência, sem depender dos objetos montados antes. |
| Aplicar Saúde a outra despesa | As duas despesas podem compartilhar a classificação. |
| Tentar repetir Saúde na primeira despesa | A regra deve impedir que a repetição seja persistida quando implementada. |
| Excluir uma despesa com tags | O resultado corresponde à política de exclusão definida no esquema. |

Esses são cenários de verificação propostos. O professor não executa uma suíte de testes nesta aula.

## 23. Exercícios de revisão

Tente responder usando as três despesas da seção 1 antes de consultar o gabarito.

1. Qual problema surgiria se a corrida fosse cadastrada como duas despesas diferentes, uma de Saúde e outra de Transporte?
2. Quantas linhas de tag são necessárias para representar a despesa 43?
3. Por que `ExpenseId` pode ser obrigatório mesmo que a classificação seja opcional?
4. Qual é a diferença entre `CashFlow.Domain.Enums.Tag` e `CashFlow.Domain.Entities.Tag`?
5. Dentro da classe `Tag`, o que significa declarar `public Tag Value { get; set; }`?
6. Qual é o problema com `public Enums.Tag Tag { get; set; }` nessa mesma classe?
7. Mover `Enums/Tag.cs` para outra pasta altera automaticamente o nome completo do enum em C#?
8. Por que a coleção de `Expense` recebe a entidade em vez do enum?
9. Duas linhas com IDs 102 e 104, ambas com `ExpenseId = 41` e `Value = 1`, violam qual regra?
10. Que problema um índice único somente em `Value` criaria?
11. O que acontece se `Value` não for preenchido e o enum ilustrativo começar em 1?
12. Ao obter `Tags.Count == 0` logo após consultar uma despesa, o que falta verificar antes de concluir que não há tags?
13. Por que duas entidades distintas com `Value = Health` podem coexistir em um conjunto que usa igualdade por referência?
14. Em qual cenário seria interessante substituir as opções fixas por um catálogo de categorias no banco?
15. Qual é o resultado da soma dos gastos de Saúde ou Transporte no exemplo e por quê?
16. Quais mudanças foram feitas nesta aula e quais dependem das próximas etapas?

<details>
<summary><strong>Gabarito comentado — 16 respostas</strong></summary>

1. **Duplicação do gasto.** A corrida acrescentaria R$ 76,00 ao orçamento, embora o pagamento real tenha sido de R$ 38,00. Duas tags preservam um único lançamento.
2. **Zero.** A própria ausência de linhas vinculadas representa uma despesa sem classificações.
3. **A obrigatoriedade vale para a dependente.** Uma ocorrência precisa de uma despesa. A despesa pode existir sozinha.
4. **Opção e ocorrência.** O enum identifica uma classificação disponível. A entidade liga essa classificação a uma despesa específica e dá identidade à ocorrência.
5. **Uma referência à própria classe.** O nome simples resolve para a entidade local. Qualifique o tipo como `Enums.Tag` para armazenar a classificação.
6. **Erro CS0542.** O nome da propriedade coincide com o da classe que a declara. `Value` resolve esse conflito.
7. **Não.** A declaração de namespace é que define o nome completo. Uma ferramenta pode oferecer uma refatoração ao mover o arquivo.
8. **A navegação precisa dos vínculos.** Cada elemento carrega a opção, a chave própria e a referência à despesa.
9. **Unicidade do par.** Os IDs distinguem as linhas, mas ambas descrevem Saúde aplicada à mesma corrida.
10. **Unicidade global indevida.** Apenas uma despesa em toda a tabela poderia usar Saúde. O escopo correto inclui `ExpenseId`.
11. **O valor inicial será zero.** Um enum pode conter um número sem membro correspondente. Nesse exemplo, a validação precisa rejeitar zero.
12. **O carregamento dos dados.** Confira se a consulta realmente buscou a coleção completa para aquela despesa, considerando os filtros aplicáveis.
13. **Identidade de objeto.** Duas instâncias ocupam referências diferentes. Para detectar repetição de classificação, compare os valores dentro da mesma despesa.
14. **Categorias administráveis.** Um catálogo persistido atenderia, por exemplo, a opções que cada usuário pudesse criar e renomear.
15. **R$ 188,00.** A corrida de R$ 38,00 e a consulta de R$ 150,00 entram uma vez cada. A compra avulsa fica fora do filtro.
16. **Modelo de domínio criado.** Foram apresentados o enum, a entidade e a coleção inicializada. A migration e sua verificação ficaram para a próxima aula. O tratamento das duplicidades foi anunciado.

</details>

## 24. Mapa mental e conclusão

```mermaid
mindmap
  root((Tags de despesas))
    Opções predefinidas
      Enum no domínio
      Códigos estáveis
    Ocorrência
      Id da tag
      Value do enum
      ExpenseId obrigatório
      Navegação Expense
    Despesa
      Coleção de entidades
      Zero ou várias tags
      Inicialização vazia
    Unicidade
      Uma vez por despesa
      Mesmo valor em outras despesas
    Próxima etapa
      Gerar migration
      Conferir esquema
      Verificar persistência
```

Volte à corrida de R$ 38,00. `Enums.Tag.Health` responde **qual classificação foi escolhida**. A ocorrência 102 responde **onde essa classificação foi aplicada**. A coleção `Expense.Tags` reúne as duas ocorrências da corrida. A compra avulsa continua válida com uma coleção vazia.

Essa distinção resolve a principal dúvida da aula. Uma despesa pode existir sem classificações e cada classificação aplicada precisa de uma despesa.

### Referências técnicas

- [Microsoft Learn — Tipos de enumeração em C#](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/enum)
- [Microsoft Learn — Namespaces e organização de arquivos](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/program-structure/namespaces)
- [Microsoft Learn — Aliases com a diretiva using](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/using-directive)
- [Microsoft Learn — Erro de compilação CS0542](https://learn.microsoft.com/en-us/dotnet/csharp/misc/cs0542)
- [Microsoft Learn — Expressões de coleção em C#](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions)
- [Microsoft Learn — Operador de supressão de avisos de nulidade](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/null-forgiving)
- [EF Core — Relacionamentos um para muitos](https://learn.microsoft.com/en-us/ef/core/modeling/relationships/one-to-many)
- [EF Core — Navegações de referência e de coleção](https://learn.microsoft.com/en-us/ef/core/modeling/relationships/navigations)
- [EF Core — Convenções de descoberta de relacionamentos](https://learn.microsoft.com/en-us/ef/core/modeling/relationships/conventions)
- [EF Core — Conversão de valores](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions)
- [EF Core — Carregamento antecipado com Include](https://learn.microsoft.com/en-us/ef/core/querying/related-data/eager)
- [EF Core — Carregamento explícito](https://learn.microsoft.com/en-us/ef/core/querying/related-data/explicit)
- [EF Core — Consultas eficientes e projeções](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying)
- [EF Core — Índices compostos e unicidade](https://learn.microsoft.com/en-us/ef/core/modeling/indexes)
- [EF Core — Visão geral das migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
