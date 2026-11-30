# Aula 139 — Relatório PDF (parte 12): CreateExpenseTable, foreach, chamadas encadeadas, ColorHelper e static readonly

> **Continuação da aula 138:** o relatório já é baixado com a identificação visual, foto distribuída no diretório de saída e resumo financeiro. Execute foi refatorado para delegar as etapas de composição a métodos privados.
>
> **Objetivo:** preparar a estrutura de uma tabela para cada despesa e centralizar as cores que serão utilizadas nas próximas etapas do layout.
>
> **Resultado demonstrado:** criação de CreateExpenseTable, quatro colunas com larguras e alinhamentos definidos, chamada do método dentro de foreach e apresentação de uma classe estática de cores com campos readonly.
>
> **Fidelidade:** material fundamentado na transcrição de 13min03s, lida integralmente. As larguras 195, 80, 120 e 120 são explícitas, assim como os alinhamentos Left, Center, Center e Right. O único hexadecimal enunciado é #DF340C; não há confirmação literal dos outros hexadecimais nem de todos os identificadores de campos. O nome ColorHelper é adotado conforme a narração, que alterna ColorHelper e ColorsHelper. As demais cores são descritas sem inventar valores. As linhas, os dados, as mesclagens e a aplicação das cores ainda não foram implementados. Nenhum teste de renderização é demonstrado nesta gravação. Complementos técnicos são identificados separadamente.

## 1. Contexto e estratégia de layout

O relatório PDF do CashFlow está sendo desenvolvido progressivamente:

| Aula | Etapa |
|---|---|
| 128–131 | Endpoint, consulta mensal, fontes incorporadas e resolvedor |
| 132–133 | Document, metadados, Section, A4 e margens |
| 134–135 | Resumo financeiro e renderização |
| 136–137 | Tabela de identificação e ajustes visuais |
| 138 | Refatoração e caminho da imagem |
| 139 | Estrutura das tabelas de despesas e paleta de cores |

O objetivo agora é exibir os dados individuais das despesas abaixo do resumo financeiro.

O professor mostra que o layout do Figma pode ser compreendido como uma tabela, mesmo que sua aparência final não seja a de uma grade tradicional.

Cada despesa terá uma tabela independente:

- Quatro colunas.
- Duas linhas quando não houver descrição.
- Três linhas quando houver descrição.
- Células mescladas futuramente para reproduzir o layout.

A descrição é opcional. O professor pretende evitar uma linha vazia desnecessária quando ela não estiver preenchida.

**Importante:** essas linhas e mesclagens são apenas o planejamento apresentado. Nesta aula, as tabelas ainda não recebem linhas.

## 2. Uma tabela para cada despesa

A consulta FilterByMonth já retorna uma lista de objetos Expense.

O professor decide percorrer a lista com foreach e criar uma tabela nova em cada iteração.

```text
Section
  ├── Tabela de identificação
  ├── Parágrafo do total
  ├── Tabela da despesa 1
  ├── Tabela da despesa 2
  ├── Tabela da despesa 3
  └── ...
```

O objetivo é permitir que cada despesa possua sua própria composição visual.

Não se trata de criar uma tabela de banco de dados. As tabelas são objetos do modelo lógico do documento MigraDoc.

Também não se trata de criar uma Section ou uma página física para cada despesa. Todas as chamadas recebem a seção existente; a paginação ocorrerá durante a renderização.

### Estrutura conceitual

```text
             195 pt     80 pt     120 pt    120 pt
          +-----------+--------+----------+----------+
Linha 0   | Célula 0  | Cél. 1 | Célula 2 | Célula 3 |
          +-----------+--------+----------+----------+
Linha 1   | Célula 0  | Cél. 1 | Célula 2 | Célula 3 |
          +-----------+--------+----------+----------+
Linha 2*  | Célula 0  | Cél. 1 | Célula 2 | Célula 3 |
          +-----------+--------+----------+----------+
          * linha opcional de descrição
```

O desenho representa a grade inicial, antes de qualquer mesclagem. Não é a reprodução exata da distribuição final de campos no Figma.

A primeira coluna estará associada ao título, à data e ao início da descrição, conforme a explicação do professor. A segunda deverá acomodar informações como a hora, a terceira também terá conteúdo centralizado e a última apresentará o valor monetário alinhado à direita. A distribuição precisa das linhas e células será ensinada posteriormente.

## 3. Método auxiliar CreateExpenseTable

O professor cria um método privado que recebe a seção e devolve uma Table.

```csharp
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
```

```csharp
private Table CreateExpenseTable(Section page)
{
    var table = page.AddTable();

    // Configurar colunas.

    return table;
}
```

É importante selecionar o tipo Table do namespace MigraDoc.DocumentObjectModel.Tables, pois outras bibliotecas utilizadas no projeto também podem declarar tipos com o mesmo nome.

Isso retoma o problema de ambiguidade do tipo Font encontrado na aula 138.

### Responsabilidade do método

CreateExpenseTable:

1. Adiciona uma nova tabela à Section recebida.
2. Configura as quatro colunas.
3. Devolve a referência à tabela configurada.

Ele ainda não recebe Expense, não preenche valores e não cria linhas.

A chamada AddTable modifica a seção existente. O retorno permite que o chamador configure a mesma tabela que já pertence ao documento.

## 4. Definir as colunas antes das linhas

Assim como na tabela de identificação, o professor começa com AddColumn.

A estrutura precisa ser conhecida antes de criar as linhas, pois cada linha deve possuir as células correspondentes às colunas da tabela.

```csharp
table.AddColumn("195");
table.AddColumn("80");
table.AddColumn("120");
table.AddColumn("120");
```

As strings representam medidas aceitas pelo tipo Unit. A narração fornece os valores; a forma textual segue a estratégia utilizada nas aulas 136 e 137.

### Larguras e alinhamentos

| Índice | Largura | Alinhamento horizontal |
|---:|---:|---|
| 0 | 195 pt | Left |
| 1 | 80 pt | Center |
| 2 | 120 pt | Center |
| 3 | 120 pt | Right |

A primeira coluna é a mais larga. A segunda é mais estreita. As duas últimas possuem a mesma largura.

**Precisão técnica:** o professor repete a explicação informal de que uma coluna sem largura explícita ocuparia o menor espaço possível. Conforme a documentação do MigraDoc, as colunas possuem largura definida, herdada ou padrão; a largura padrão indicada é 2,5 cm na ausência de outra configuração. Não se trata de AutoFit automático pelo menor conteúdo.

Essa ressalva já foi registrada na aula 137.

## 5. Dimensões do Figma e área útil do A4

O professor utiliza o template de 595 × 842, apresentado na aula 133.

As margens laterais foram configuradas como 40 pontos cada.

```text
Largura aproximada da página: 595 pt
Margem esquerda:               40 pt
Margem direita:                40 pt
Largura útil aproximada:      515 pt

Colunas: 195 + 80 + 120 + 120 = 515 pt
```

A soma das quatro larguras corresponde à região útil arredondada que o professor pretende ocupar.

As medidas nominais de uma folha A4 são 210 × 297 mm, aproximadamente 595,28 × 841,89 pontos.

A largura útil nominal, com margens laterais de 40 pontos, é aproximadamente 515,28 pontos.

### Unidades explícitas — complemento

Uma forma de comunicar diretamente a unidade é utilizar Unit.FromPoint:

```csharp
table.AddColumn(Unit.FromPoint(195));
table.AddColumn(Unit.FromPoint(80));
table.AddColumn(Unit.FromPoint(120));
table.AddColumn(Unit.FromPoint(120));
```

Esse trecho é uma alternativa, não quatro colunas adicionais.

As unidades de layout do MigraDoc não devem ser confundidas com pixels de imagens rasterizadas.

### Limites da estimativa

A soma das larguras não comprova que o posicionamento reproduzirá exatamente o Figma. Recuos, padding, bordas e posicionamento da tabela também influenciam o resultado.

O professor não renderiza essas novas tabelas nesta aula. A confirmação visual fica pendente.

## 6. Alinhamento horizontal com ParagraphAlignment

O professor começa demonstrando a referência devolvida por AddColumn.

```csharp
var column = table.AddColumn("195");

column.Format.Alignment = ParagraphAlignment.Left;
```

A propriedade Format permite definir a formatação que será aplicada conforme as regras de herança do documento.

ParagraphAlignment é um enum do MigraDoc.

| Valor | Intenção |
|---|---|
| Left | Alinhar à esquerda |
| Center | Centralizar horizontalmente |
| Right | Alinhar à direita |
| Justify | Justificar o texto; não utilizado nesta aula |

A última coluna, destinada ao montante financeiro, é alinhada à direita. Isso favorece a comparação visual de valores, embora não garanta alinhamento por separador decimal quando as representações textuais variam.

A propriedade Column.Format.Alignment não é equivalente a Cell.VerticalAlignment, utilizada na aula 137 para centralizar verticalmente a saudação.

São configurações de eixos e elementos diferentes.

## 7. Chamadas encadeadas e retorno de referências

O professor observa que não é necessário criar uma variável para cada coluna.

AddColumn devolve o objeto Column recém-adicionado, o que permite acessar diretamente suas propriedades.

```csharp
table.AddColumn("195").Format.Alignment =
    ParagraphAlignment.Left;
```

### Como interpretar a expressão?

```text
table
  |
  +-- AddColumn("195")
          |
          v
       Column
          |
          +-- Format
                  |
                  +-- Alignment = Left
```

Primeiro, o método adiciona a coluna e devolve sua referência.

Depois, a expressão acessa Format nessa instância e atribui o alinhamento.

### Equivalência

```csharp
var column = table.AddColumn("195");
column.Format.Alignment = ParagraphAlignment.Left;
```

```csharp
table.AddColumn("195").Format.Alignment =
    ParagraphAlignment.Left;
```

As duas formas têm a mesma intenção neste cenário.

A primeira favorece reutilizar a referência em várias configurações. A segunda é concisa quando apenas uma propriedade precisa ser alterada.

Não se deve executar os dois exemplos juntos, porque cada chamada AddColumn adicionaria uma nova coluna.

### Precisão terminológica

O instrutor chama essa forma de chamada encadeada. Tecnicamente, há uma invocação de método seguida de acessos a propriedades e atribuição.

Isso não significa necessariamente que toda a API seja uma Fluent API no sentido de retornar o próprio objeto para permitir uma cadeia de métodos. Aqui, AddColumn retorna Column, não Table.

## 8. Implementação consolidada de CreateExpenseTable

```csharp
private Table CreateExpenseTable(Section page)
{
    var table = page.AddTable();

    table.AddColumn("195").Format.Alignment =
        ParagraphAlignment.Left;

    table.AddColumn("80").Format.Alignment =
        ParagraphAlignment.Center;

    table.AddColumn("120").Format.Alignment =
        ParagraphAlignment.Center;

    table.AddColumn("120").Format.Alignment =
        ParagraphAlignment.Right;

    return table;
}
```

Este é o resultado principal da implementação atual.

Não há AddRow no método. A criação e o preenchimento das linhas serão implementados nas próximas aulas.

Os alinhamentos são aplicados às colunas como configuração de formatação. Elementos posteriores podem possuir formatação própria que sobrescreva a herdada.

## 9. foreach e integração com Execute

Depois de criar o resumo financeiro, o professor inicia o loop:

```csharp
foreach (var expense in expenses)
{
    var table = CreateExpenseTable(page);

    // Adicionar linhas e preencher a despesa futuramente.
}
```

Cada iteração chama CreateExpenseTable, que executa page.AddTable.

Portanto, não é a mesma tabela reutilizada para todas as despesas: uma nova instância é acrescentada ao documento em cada chamada.

### Exemplo conceitual

| Quantidade de despesas | Chamadas ao método | Tabelas de despesas criadas |
|---:|---:|---:|
| 1 | 1 | 1 |
| 3 | 3 | 3 |
| 10 | 10 | 10 |

A tabela de identificação existente é adicional e não entra nessa contagem.

Como o repositório já devolve uma lista materializada e ordenada por data e título, o foreach percorre as despesas nessa ordem, salvo alterações posteriores da lista.

A variável expense ainda não é utilizada para preencher os dados. Isso é intencional nesta etapa.

### Estado consolidado de Execute

```csharp
public async Task<byte[]> Execute(DateOnly month)
{
    var expenses = await _repository.FilterByMonth(month);

    if (expenses.Count == 0)
        return [];

    var document = CreateDocument(month);
    var page = CreatePage(document);

    CreateHeaderWithProfilePhotoAndName(page);

    var totalExpenses =
        expenses.Sum(expense => expense.Amount);

    CreateTotalExpensesSection(
        page, month, totalExpenses);

    foreach (var expense in expenses)
    {
        var table = CreateExpenseTable(page);

        // Próxima etapa: adicionar as linhas e os dados.
    }

    return RenderDocument(document);
}
```

Os nomes dos métodos anteriores seguem as reconstruções das aulas 132–138.

O retorno de RenderDocument já existia desde a aula 135. Nesta gravação, o professor não executa o endpoint após inserir o loop. Assim, não há evidência de que tabelas sem linhas sejam renderizadas adequadamente pelo pacote histórico.

## 10. ColorHelper e centralização da identidade visual

O professor mostra uma classe preparada previamente para centralizar a paleta de cores.

Assim como FontHelper contém os identificadores das fontes, ColorHelper contém valores do tipo Color.

As cores mencionadas são:

- Vermelho mais escuro.
- Vermelho mais claro.
- Verde mais escuro.
- Verde mais claro.
- Preto.
- Branco.

O único hexadecimal explicitamente lido na transcrição é #DF340C. A fala o associa a um dos vermelhos selecionados no Figma, sem permitir confirmar inequivocamente o nome exato do campo correspondente.

Não se deve inventar os outros códigos de cor ou apresentar uma paleta aproximada como se fosse a original do curso.

### Por que centralizar?

Repetir literais hexadecimais em vários pontos dificulta alterar a identidade visual e aumenta a possibilidade de erros de digitação.

Um identificador significativo permite utilizar a cor sem precisar memorizar seu valor.

```csharp
// Uso futuro, ilustrativo:
font.Color = ColorHelper.DarkRed;
```

O nome DarkRed é ilustrativo. A transcrição não confirma a grafia exata do campo.

A classe é apresentada na aula, mas as cores ainda não são aplicadas às tabelas das despesas.

## 11. Color.Parse, hexadecimal e struct

O tipo correto é:

```csharp
MigraDoc.DocumentObjectModel.Color
```

Não deve ser confundido com System.Drawing.Color, nem com outros tipos de cor oferecidos por bibliotecas gráficas.

O professor utiliza:

```csharp
Color.Parse("#DF340C")
```

Parse interpreta a representação textual e devolve uma instância do tipo Color.

### Entendendo o hexadecimal

No formato RGB #RRGGBB:

| Canal | Hexadecimal | Decimal |
|---|---|---:|
| Red | DF | 223 |
| Green | 34 | 52 |
| Blue | 0C | 12 |

Cada canal é representado por dois dígitos hexadecimais.

Esses valores são a decomposição do código explicitamente informado; não representam outros códigos do Figma.

Color é um struct, ou seja, um tipo de valor definido pela biblioteca.

A documentação oficial do MigraDoc descreve a criação de cores RGB por meio de Parse e outras APIs. Existem também cores predefinidas na classe Colors.

### Reconstrução mínima segura

```csharp
using MigraDoc.DocumentObjectModel;

public static class ColorHelper
{
    // Nome ilustrativo: confirmar no código do curso.
    public static readonly Color RedFromTemplate =
        Color.Parse("#DF340C");

    // Demais cores: preencher com os valores reais do Figma.
}
```

A gravação mostra seis cores, mas não transcreve todos os valores. Por isso, o código acima contém somente a cor confirmada.

Como complemento, caso se deseje representar preto e branco convencionais:

```csharp
public static readonly Color Black = Colors.Black;
public static readonly Color White = Colors.White;
```

Essas duas declarações são alternativas ilustrativas. Não afirmam que o professor tenha utilizado exatamente essa sintaxe.

## 12. static class e static readonly

O professor declara a classe de cores como estática para acessar seus membros sem criar uma instância.

```csharp
public static class ColorHelper
{
    public static readonly Color RedFromTemplate =
        Color.Parse("#DF340C");
}
```

O acesso pode ocorrer diretamente pelo nome do tipo:

```csharp
var color = ColorHelper.RedFromTemplate;
```

Uma classe estática não pode ser instanciada com new e seus membros são estáticos, conforme as regras do C#.

### O que static readonly significa?

- static: o campo pertence ao tipo, e não a uma instância específica.
- readonly: o campo só pode receber atribuições nos locais de inicialização permitidos pela linguagem.
- Color: tipo do valor armazenado.
- Color.Parse: expressão avaliada em tempo de execução durante a inicialização do tipo.

O campo não pode ser reatribuído livremente depois de inicializado.

```csharp
// Não compila fora dos locais de inicialização permitidos:
ColorHelper.RedFromTemplate = Colors.Blue;
```

**Precisão terminológica:** a declaração mostrada é um campo, não uma propriedade, embora o professor utilize informalmente o termo propriedade.

## 13. const versus readonly

Esta aula retoma as constantes de FontHelper e CurrencySymbol.

```csharp
public const string CurrencySymbol = "€";
```

Por que não utilizar a mesma estratégia com Color?

```csharp
// Inválido:
public const Color Red = Color.Parse("#DF340C");
```

Há dois impedimentos:

1. Color é um struct definido pela biblioteca, não um tipo permitido para essa declaração const.
2. Uma chamada de método como Color.Parse não é uma expressão constante de compilação.

### Comparação

| Aspecto | const | readonly | static readonly |
|---|---|---|---|
| Valor conhecido em compilação | Sim | Não é exigido | Não é exigido |
| Associação | Tipo, implicitamente | Instância | Tipo |
| Inicialização | Na declaração, por expressão constante | Declaração ou construtor de instância | Declaração ou construtor estático |
| Reatribuição após inicialização | Não | Não, pelos meios comuns da linguagem | Não, pelos meios comuns da linguagem |
| Permite Color.Parse | Não | Sim | Sim |
| Uso sem instanciar o tipo | Sim | Não | Sim |

### Nuance importante: structs não são todos proibidos como const

A explicação do professor associa a impossibilidade de const ao fato de Color ser struct.

A afirmação precisa é que o C# restringe os tipos de constantes. Alguns tipos de valor, como int, decimal e enums, podem ser constantes; o struct personalizado Color não pode.

```csharp
public const int ColumnWidth = 195;
public const decimal ExampleAmount = 150.50m;
```

Os dois exemplos são válidos.

### Construtor estático — complemento

O professor explica que readonly admite inicialização no construtor. Para um campo static readonly, o construtor aplicável é o estático, e não um construtor de instância.

```csharp
public static class ColorHelper
{
    public static readonly Color RedFromTemplate;

    static ColorHelper()
    {
        RedFromTemplate = Color.Parse("#DF340C");
    }
}
```

Essa alternativa é equivalente quanto à intenção de inicializar a cor. A gravação utiliza a inicialização diretamente na declaração, sem declarar um construtor estático explícito.

### readonly não garante imutabilidade profunda

Em um campo de tipo de referência, readonly impede substituir a referência após a inicialização, mas não torna automaticamente imutável o objeto referenciado.

```csharp
public static readonly List<string> Items = new();

// A referência não pode ser reatribuída livremente,
// mas a lista ainda pode aceitar alterações:
Items.Add("Exemplo");
```

Esse exemplo complementar demonstra por que readonly não deve ser confundido com imutabilidade universal.

### Diferença de versionamento — complemento

Valores const podem ser incorporados ao código compilado do consumidor. Ao alterar uma constante pública de uma biblioteca, consumidores previamente compilados podem continuar utilizando o valor antigo até serem recompilados.

Um campo static readonly é acessado em tempo de execução. Essa diferença pode ser relevante para bibliotecas distribuídas separadamente.

## 14. Próximas etapas e boas práticas

A gravação termina após preparar as tabelas e a paleta.

| Funcionalidade | Estado |
|---|---|
| Uma tabela por despesa | Implementada |
| Quatro colunas | Implementadas |
| Larguras | Definidas |
| Alinhamento horizontal | Configurado |
| foreach | Implementado |
| ColorHelper | Apresentado pelo professor |
| Adicionar linhas | Pendente |
| Preencher título, data, hora, pagamento e valor | Pendente |
| Descrição opcional | Planejada |
| Mesclar células | Planejado |
| Aplicar cores | Pendente |
| Renderizar e validar novas tabelas | Não demonstrado |

O professor anuncia que começará a inserir informações na próxima aula.

### Referências técnicas consultadas

- MigraDoc — Tables: https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Tables.html
- MigraDoc — Unit: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/Unit.html
- MigraDoc — Colors: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/Colors.html
- Microsoft Learn — const: https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/keywords/const
- Microsoft Learn — readonly: https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/keywords/readonly
- Microsoft Learn — construtores estáticos: https://learn.microsoft.com/pt-br/dotnet/csharp/programming-guide/classes-and-structs/static-constructors

As referências complementam as explicações de API e linguagem. O pacote histórico do curso é PDFsharp-MigraDoc 6.1.0-preview-3. Nenhum exemplo adicional foi executado independentemente.

## 15. Exercícios e revisão

### Exercício 1 — Larguras

Quais valores definem a estrutura das quatro colunas?

**Resposta:** 195, 80, 120 e 120 pontos, totalizando 515 pontos.

### Exercício 2 — Encadeamento

Reescreva o trecho sem uma variável intermediária:

```csharp
var column = table.AddColumn("195");
column.Format.Alignment = ParagraphAlignment.Left;
```

**Resposta:**

```csharp
table.AddColumn("195").Format.Alignment =
    ParagraphAlignment.Left;
```

### Exercício 3 — Uma tabela por despesa

Onde deve ser chamada CreateExpenseTable?

**Resposta:** dentro do foreach, depois de criar o resumo financeiro, para acrescentar uma nova tabela em cada iteração.

### Exercício 4 — Constante ou campo readonly?

Por que a declaração abaixo não é válida?

```csharp
public const Color Red = Color.Parse("#DF340C");
```

**Resposta:** Color é um tipo não permitido em const e a chamada Parse não é uma expressão constante de compilação. Uma solução é static readonly.

### Exercício 5 — Construtor estático

Em que locais um campo static readonly pode receber atribuição?

**Resposta:** no inicializador do próprio campo ou no construtor estático do tipo que o declara.

### Perguntas de revisão

1. Por que o professor utiliza uma tabela para cada despesa?
2. Quantas colunas cada tabela possui?
3. Quantas linhas estão previstas?
4. Quando a terceira linha será necessária?
5. Qual tipo é devolvido por CreateExpenseTable?
6. Em qual namespace está Table?
7. Por que adicionar as colunas antes das linhas?
8. Quais são as quatro larguras?
9. Qual é a relação entre sua soma e as margens A4?
10. Uma coluna sem largura explícita utiliza AutoFit?
11. O que AddColumn retorna?
12. O que significa acessar Format.Alignment diretamente após AddColumn?
13. Quais alinhamentos são escolhidos?
14. Qual a diferença entre alinhamento horizontal e vertical?
15. Onde o foreach é acrescentado?
16. Uma tabela é reaproveitada para todas as despesas?
17. O código já preenche os dados de Expense?
18. Qual é a finalidade de ColorHelper?
19. Quais seis cores são mencionadas?
20. Qual hexadecimal é explicitamente informado?
21. Qual namespace contém Color?
22. O que Color.Parse retorna?
23. Por que Color não pode ser declarado const?
24. Por que uma chamada Parse não pode inicializar const?
25. Qual diferença existe entre static readonly e readonly de instância?
26. O que readonly impede?
27. readonly garante imutabilidade profunda?
28. A tabela já possui linhas e células mescladas?
29. Houve teste de renderização nesta gravação?
30. Qual é a próxima etapa?

## 16. Resumo e mapa mental

```text
                     AULA 139 — TABELAS E CORES
                                  |
                      Execute(month) após resumo
                                  |
                           foreach (expense)
                                  |
                       CreateExpenseTable(page)
                                  |
                          page.AddTable()
                                  |
        +--------------+-----------+----------+-----------+
        |              |           |          |
     195 pt          80 pt       120 pt     120 pt
      Left           Center      Center      Right
        |              |           |          |
        +--------------+-----------+----------+
                                  |
                         return table
                                  |
                   Próxima aula: linhas e dados

                           ColorHelper
                                  |
                           static class
                                  |
                         static readonly Color
                                  |
                         Color.Parse("#DF340C")
                                  |
                    Inicialização em execução
                                  |
                        Aplicação futura das cores
```

**Conclusão:** a aula 139 prepara a estrutura de apresentação das despesas individuais. Cada iteração do foreach adicionará uma tabela com quatro colunas cuja largura total é de 515 pontos. Os alinhamentos são configurados diretamente por chamadas encadeadas, sem variáveis intermediárias. O professor também apresenta uma paleta centralizada em ColorHelper, utilizando campos static readonly porque Color.Parse é avaliado em execução e Color não é um tipo permitido em const. A descrição opcional, as linhas, a mesclagem, os valores e a aplicação da paleta ficam para as próximas aulas. Somente #DF340C foi confirmado na transcrição; os demais valores devem ser obtidos no template original.
