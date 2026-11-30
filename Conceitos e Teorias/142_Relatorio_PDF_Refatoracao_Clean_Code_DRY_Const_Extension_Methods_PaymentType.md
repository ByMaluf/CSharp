# Aula 142 — Relatório PDF (parte 15): refatoração, constantes, Clean Code, DRY e Extension Methods

> **Contexto:** a aula 141 acrescentou data longa, hora curta e valor à segunda linha de cada despesa. O tipo de pagamento ficou pendente para evitar duplicar a conversão já existente no relatório Excel.
>
> **Objetivo:** reorganizar o foreach do caso de uso PDF, centralizar configurações repetidas, extrair métodos auxiliares e compartilhar a conversão de PaymentType por meio de um método de extensão.
>
> **Resultado:** o professor extrai cinco métodos privados, substitui a altura repetida de 25 por uma constante int, cria uma classe de extensões no Domain, adapta o Excel, preenche a célula de pagamento do PDF e valida o resultado no Swagger com maio de 2024.
>
> **Fidelidade:** transcrição de 13min41s, lida integralmente. AddExpenseTitle e SetStyleBaseForExpenseInformation são nomes narrados; AddHeaderForAmount, AddExpenseAmount, AddWhiteSpace e EXPENSE_TABLE_ROW_HEIGHT são reconstruções coerentes com a fala. A narração oscila entre PaymentType e PaymentsType; adotamos PaymentTypeExtensions e PaymentTypeToString, compatíveis com o tipo de domínio das aulas anteriores. A classe de recursos, os nomes de campos de FontHelper e ColorHelper e o membro de transferência eletrônica seguem reconstruções anteriores. Raleway permanece a identificação provável da fonte. A refatoração e o teste PDF são demonstrados; a descrição opcional e a validação das traduções pelo Postman permanecem pendentes. O código não foi compilado independentemente.

## 1. Recapitulação: o problema de manutenção

Nas aulas 139–141, o professor implementou progressivamente as tabelas das despesas.

Cada tabela possui quatro colunas:

| Índice | Largura | Alinhamento | Conteúdo da segunda linha |
|---|---:|---|---|
| 0 | 195 pt | Left | Data longa |
| 1 | 80 pt | Center | Hora curta |
| 2 | 120 pt | Center | Tipo de pagamento |
| 3 | 120 pt | Right | Valor |

A primeira linha contém o título mesclado nas três primeiras células e o cabeçalho localizado do valor na última célula. Uma linha vazia de 30 pontos separa as tabelas.

O problema é que Execute voltou a acumular muitos detalhes de apresentação após a refatoração da aula 138.

Além de repetir a altura 25, o código repete configurações de fonte, cor e alinhamento para células semelhantes.

A aula 142 melhora a estrutura antes de acrescentar a descrição opcional.

## 2. Refatoração e Clean Code

Refatoração é a reorganização da estrutura interna do código sem a intenção de alterar o comportamento observável existente.

Nesta aula, há duas operações relacionadas, mas distintas:

- Refatorar a construção das tabelas e mover a conversão do Excel para uma extensão compartilhada.
- Acrescentar uma funcionalidade que ainda não existia: exibir o tipo de pagamento no PDF.

A segunda operação é uma alteração funcional. Não se deve chamar toda a aula de refatoração pura.

### Antes

```text
foreach (expense)
  ├── Criar tabela
  ├── Criar linha de título
  ├── Configurar título detalhadamente
  ├── Configurar cabeçalho de valor detalhadamente
  ├── Criar segunda linha
  ├── Configurar data detalhadamente
  ├── Configurar hora detalhadamente
  ├── Configurar valor detalhadamente
  └── Criar linha vazia
```

### Depois

```text
foreach (expense)
  ├── Criar tabela
  ├── Criar primeira linha
  │   ├── AddExpenseTitle
  │   └── AddHeaderForAmount
  ├── Criar segunda linha
  │   ├── Inserir data e aplicar estilo base
  │   ├── Inserir hora e aplicar estilo base
  │   ├── Converter pagamento e aplicar estilo base
  │   └── AddExpenseAmount
  └── AddWhiteSpace
```

O objetivo não é simplesmente diminuir a quantidade de linhas do projeto. Os detalhes continuam existindo, mas são agrupados em operações menores, com responsabilidades e nomes significativos.

DRY (Don't Repeat Yourself) é um conceito complementar que ajuda a entender a motivação: conhecimentos e regras compartilhados devem ter uma representação centralizada quando isso reduz inconsistências. Não significa extrair automaticamente qualquer sequência de instruções parecidas.

## 3. Eliminar o número mágico 25

O professor começa pela altura das linhas de conteúdo.

Antes:

```csharp
var row = table.AddRow();
row.Height = "25";

// ...

row = table.AddRow();
row.Height = "25";
```

Depois:

```csharp
private const int EXPENSE_TABLE_ROW_HEIGHT = 25;
```

```csharp
var row = table.AddRow();
row.Height = EXPENSE_TABLE_ROW_HEIGHT;

// ...

row = table.AddRow();
row.Height = EXPENSE_TABLE_ROW_HEIGHT;
```

O nome da constante é reconstruído a partir da descrição de altura da linha da tabela de despesas.

A medida possui significado de layout e deve permanecer consistente nas linhas de conteúdo.

### Por que const int?

- O valor é conhecido em tempo de compilação.
- Não deve ser alterado durante a execução.
- Pode ser compartilhado por diferentes instruções do caso de uso.
- Possui um nome que comunica sua finalidade.

Não é preciso declarar static junto de const; constantes são implicitamente associadas ao tipo.

O professor recomenda nomes em maiúsculas para constantes. Isso é uma convenção de estilo, não uma exigência do C#. A convenção PascalCase também é válida e comum no ecossistema .NET.

### Unidades

O MigraDoc utiliza Unit. A constante int representa o valor numérico utilizado na conversão para a medida de layout.

Uma alternativa complementar mais explícita seria:

```csharp
row.Height = Unit.FromPoint(EXPENSE_TABLE_ROW_HEIGHT);
```

A medida é em pontos tipográficos, não pixels.

Como explicado na aula 140, configurar Height não garante uma altura rígida quando a regra efetiva é AtLeast.

A linha vazia permanece com altura 30: ela possui finalidade diferente da altura de conteúdo. O professor não centraliza esse valor nesta gravação.

## 4. AddExpenseTitle: receber a célula e o título

O professor recorta o bloco que configura a primeira célula da primeira linha.

```csharp
private void AddExpenseTitle(Cell cell, string expenseTitle)
{
    cell.AddParagraph(expenseTitle);

    cell.Format.Font = new Font
    {
        Name = FontHelper.RALEWAY_BLACK,
        Size = 14,
        Color = ColorHelper.Black
    };

    cell.Shading.Color = ColorHelper.RedLight;

    cell.VerticalAlignment =
        VerticalAlignment.Center;

    cell.MergeRight = 2;
    cell.Format.LeftIndent = "20";
}
```

Chamada:

```csharp
AddExpenseTitle(row.Cells[0], expense.Title);
```

### Por que receber Cell diretamente?

Antes, todas as instruções dependiam de row.Cells[0].

Ao receber a célula selecionada, o método não precisa conhecer a variável row nem o índice usado pelo chamador.

Isso reduz a dependência do método em relação à estrutura externa.

O índice continua importante: o chamador precisa fornecer a primeira célula de uma linha com pelo menos outras duas células à direita, porque o método aplica MergeRight = 2.

A extração não torna o método automaticamente aplicável a qualquer célula de qualquer tabela.

### Por que receber string e não Expense?

O método necessita somente do título. Receber a propriedade específica comunica sua dependência e evita acoplá-lo desnecessariamente à entidade inteira.

### Por que void?

O método altera a célula existente. Não precisa retornar outro objeto.

Cell é um tipo de referência: a passagem normal do argumento copia a referência, não clona a célula. Modificações no objeto são observáveis pelo chamador.

O método não precisa de ref para alterar propriedades da célula.

## 5. AddHeaderForAmount: cabeçalho localizado

O segundo método extraído configura o cabeçalho do valor.

```csharp
private void AddHeaderForAmount(Cell cell)
{
    cell.AddParagraph(
        ResourceReportGenerationMessages.Amount);

    cell.Format.Font = new Font
    {
        Name = FontHelper.RALEWAY_BLACK,
        Size = 14,
        Color = ColorHelper.White
    };

    cell.Shading.Color = ColorHelper.RedDark;

    cell.VerticalAlignment =
        VerticalAlignment.Center;
}
```

Chamada:

```csharp
AddHeaderForAmount(row.Cells[3]);
```

O nome do método é uma reconstrução do nome narrado.

O professor não passa uma string como segundo parâmetro porque o texto é determinado pelo próprio método, a partir dos recursos de localização.

O texto é fixo no sentido de representar sempre o rótulo de valor, mas sua tradução pode variar conforme a cultura. Não é o montante de uma despesa.

As configurações visuais permanecem as da aula 140:

| Elemento | Título | Cabeçalho de valor |
|---|---|---|
| Fonte | Black | Black |
| Tamanho | 14 | 14 |
| Texto | Preto | Branco |
| Fundo | RedLight | RedDark |
| Mesclagem | MergeRight = 2 | Não |
| Alinhamento vertical | Center | Center |

A configuração horizontal é herdada das respectivas colunas.

## 6. SetStyleBaseForExpenseInformation

Data, hora e tipo de pagamento devem utilizar o mesmo estilo básico.

O professor extrai apenas as configurações comuns:

```csharp
private void SetStyleBaseForExpenseInformation(Cell cell)
{
    cell.Format.Font = new Font
    {
        Name = FontHelper.WORKSANS_REGULAR,
        Size = 12,
        Color = ColorHelper.Black
    };

    cell.Shading.Color = ColorHelper.GreenDark;

    cell.VerticalAlignment =
        VerticalAlignment.Center;
}
```

A cor GreenDark corresponde ao hexadecimal #D7E5E5 confirmado na aula 141.

O método não adiciona conteúdo textual e não altera o alinhamento horizontal.

### Reutilização para data

```csharp
row.Cells[0].AddParagraph(expense.Date.ToString("D"));

SetStyleBaseForExpenseInformation(row.Cells[0]);

row.Cells[0].Format.LeftIndent = "20";
```

### Reutilização para hora

```csharp
row.Cells[1].AddParagraph(expense.Date.ToString("t"));

SetStyleBaseForExpenseInformation(row.Cells[1]);
```

O recuo esquerdo de 20 pontos permanece específico da data. Não faz parte do estilo compartilhado, pois as demais colunas são centralizadas horizontalmente.

A letra D maiúscula representa Long Date; t minúscula representa Short Time, conforme a precisão técnica da aula 141.

### Reutilização para pagamento

O mesmo método será chamado para a célula 2 depois de implementar a extensão do enum.

```csharp
SetStyleBaseForExpenseInformation(row.Cells[2]);
```

O método concentra uma regra visual comum. Se o tamanho de fonte ou a cor de fundo das informações mudar, basta alterar essa implementação.

O professor também ensina que information, nesse sentido do inglês, é um substantivo incontável: não se utiliza informations como plural comum. Isso explica o nome escolhido para o método.

## 7. AddExpenseAmount: apresentação do valor individual

O montante tem um estilo distinto da data e da hora.

```csharp
private void AddExpenseAmount(Cell cell, decimal amount)
{
    cell.AddParagraph(
        $"-{amount} {CurrencySymbol}");

    cell.Format.Font = new Font
    {
        Name = FontHelper.WORKSANS_REGULAR,
        Size = 14,
        Color = ColorHelper.Black
    };

    cell.Shading.Color = ColorHelper.White;

    cell.VerticalAlignment =
        VerticalAlignment.Center;
}
```

Chamada:

```csharp
AddExpenseAmount(row.Cells[3], expense.Amount);
```

O nome e o identificador do parâmetro são reconstruídos.

O método recebe decimal, tipo já empregado para valores financeiros no CashFlow. Mantém a interpolação do sinal de menos e do símbolo de euro.

O sinal é parte do texto exibido e não modifica Amount no objeto ou no banco.

A coluna 3 mantém ParagraphAlignment.Right.

Não se utiliza SetStyleBaseForExpenseInformation nessa célula porque seu tamanho é 14 e seu fundo é branco, enquanto o estilo comum usa tamanho 12 e GreenDark.

Como complemento, F2 ou N2 podem ser usados quando a representação exigir duas casas decimais. A aula não acrescenta um formato monetário novo.

## 8. AddWhiteSpace: espaçamento entre despesas

O professor extrai também a construção da linha vazia.

```csharp
private void AddWhiteSpace(Table table)
{
    var row = table.AddRow();

    row.Height = "30";
    row.Borders.Visible = false;
}
```

Chamada:

```csharp
AddWhiteSpace(table);
```

A responsabilidade do método é adicionar a linha de espaçamento ao final da tabela.

Ele recebe Table porque precisa criar uma nova Row. Os métodos anteriores recebem Cell porque configuram células existentes.

### Escopo de variáveis

No foreach original, o professor reutilizava a variável row:

```csharp
row = table.AddRow();
```

Dentro de AddWhiteSpace, aquela variável local não está disponível. Por isso, declara uma nova variável:

```csharp
var row = table.AddRow();
```

Essa declaração não entra em conflito com a variável row do método Execute, porque os dois métodos possuem escopos distintos.

O retorno de AddRow é guardado para configurar Height e Borders.

A futura linha opcional da descrição precisará ser inserida antes de AddWhiteSpace.

## 9. A recorrência de namespaces ambíguos

Durante as extrações, o Visual Studio adiciona diretivas using que provocam erros de ambiguidade.

A aula retoma o problema observado na refatoração anterior. Há nomes de tipos, como Cell, Table e Font, que podem aparecer em mais de uma biblioteca.

Os tipos de interesse são os do MigraDoc:

```csharp
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
```

O professor remove os usings indevidos e utiliza Ctrl+R, Ctrl+G para organizar ou remover importações desnecessárias, conforme o mapeamento do Visual Studio.

A transcrição não identifica inequivocamente todos os namespaces conflitantes nem o código de erro.

Como complemento, quando os dois tipos forem realmente necessários, é possível usar nome completamente qualificado ou alias:

```csharp
using ReportCell = MigraDoc.DocumentObjectModel.Tables.Cell;
```

Os atalhos de seleção em bloco com Alt e de mover linhas com Alt + seta são recursos do editor, não sintaxe C#.

## 10. O problema da conversão de PaymentType

Na aula 125, o Excel ganhou um método privado ConvertPaymentType, que transforma valores do enum de domínio em textos legíveis.

Exemplo conceitual da implementação anterior:

```csharp
private string ConvertPaymentType(PaymentType paymentType)
{
    return paymentType switch
    {
        PaymentType.Cash => "Dinheiro",
        PaymentType.CreditCard => "Cartão de crédito",
        PaymentType.DebitCard => "Cartão de débito",
        PaymentType.ElectronicTransfer =>
            "Transferência bancária",
        _ => string.Empty
    };
}
```

O membro ElectronicTransfer e os rótulos são reconstruídos conforme a aula 125. A gravação atual não volta a enumerar todos os casos da expressão switch.

O PDF também precisa de uma string para apresentar a forma de pagamento.

Copiar ConvertPaymentType criaria duas implementações da mesma conversão, sujeitas a divergências futuras.

O professor opta por mover a implementação existente para uma classe de métodos de extensão na camada Domain.

Não é implementada uma nova tradução nesta gravação: o corpo existente é transferido, com ajuste do nome do parâmetro.

## 11. Extension Methods: conceito e sintaxe

Um método de extensão permite chamar um método estático utilizando a sintaxe de acesso a um membro de uma instância ou valor de determinado tipo.

Na sintaxe tradicional utilizada no C# 12 do curso, ele é declarado em uma classe estática não genérica e não aninhada, com um primeiro parâmetro marcado por this.

```csharp
public static class PaymentTypeExtensions
{
    public static string PaymentTypeToString(
        this PaymentType paymentType)
    {
        // Conversão.
    }
}
```

Elementos da declaração:

| Elemento | Finalidade |
|---|---|
| public static class | Classe que agrupa métodos compartilhados |
| public static string | Método estático acessível e com retorno textual |
| this PaymentType | Define o tipo receptor da extensão |
| paymentType | Parâmetro que recebe o valor |
| PaymentTypeToString | Nome da operação |

Public permite o acesso a partir da camada Application. O modificador public não é um requisito universal de todo método de extensão: sua acessibilidade depende de onde será utilizado.

A linguagem exige static para essa forma tradicional de método.

O professor relembra DependencyInjectionExtension, utilizada anteriormente para acrescentar métodos convenientes a IServiceCollection.

### Sintaxe de chamada

```csharp
var text = expense.PaymentType.PaymentTypeToString();
```

A forma estática equivalente é:

```csharp
var text = PaymentTypeExtensions.PaymentTypeToString(
    expense.PaymentType);
```

Na sintaxe de extensão, o valor à esquerda do ponto é passado como primeiro argumento.

Isso explica por que não se passa novamente expense.PaymentType entre os parênteses.

### O que um método de extensão não faz?

Ele não modifica a declaração original do enum, não acrescenta um membro de instância aos seus metadados e não requer herança.

A resolução ocorre em compilação, com base nos tipos e namespaces disponíveis.

Se existir um método de instância aplicável com o mesmo nome, ele tem precedência sobre métodos de extensão.

Esse mecanismo é útil para enums, porque é possível associar operações de conveniência ao tipo sem modificar sua definição.

## 12. Organização da extensão no Domain

O professor cria a pasta Extensions no projeto Domain.

```text
CashFlow.Domain/
├── Entities/
├── Enums/
│   └── PaymentType.cs
├── Extensions/
│   └── PaymentTypeExtensions.cs
└── Reports/
    └── recursos localizados
```

A localização de alguns diretórios é representativa da organização estudada. O ponto confirmado é a pasta Extensions na raiz do Domain.

Reconstrução:

```csharp
using CashFlow.Domain.Enums;

namespace CashFlow.Domain.Extensions;

public static class PaymentTypeExtensions
{
    public static string PaymentTypeToString(
        this PaymentType paymentType)
    {
        return paymentType switch
        {
            PaymentType.Cash => "Dinheiro",
            PaymentType.CreditCard => "Cartão de crédito",
            PaymentType.DebitCard => "Cartão de débito",
            PaymentType.ElectronicTransfer =>
                "Transferência bancária",
            _ => string.Empty
        };
    }
}
```

A transcrição alterna nomes no singular e plural; confirme a grafia real da classe, do enum e dos membros antes de compilar. Os textos acima retomam a reconstrução da aula 125, não uma nova leitura visual do switch.

O professor recorta o corpo de ConvertPaymentType do Excel e ajusta a variável do switch, pois o nome do parâmetro anterior era diferente.

### Dependência entre camadas

Application já referencia Domain. Portanto, ambos os casos de uso podem acessar a mesma extensão sem criar uma dependência entre o relatório Excel e o relatório PDF.

```text
Application
  ├── Relatório Excel ────────┐
  └── Relatório PDF ──────────┤
                             v
                     Domain.Extensions
                   PaymentTypeToString()
                             |
                             v
                         PaymentType
```

**Ressalva arquitetural — complemento:** o professor escolhe Domain para a conversão compartilhada. Em uma arquitetura que pretende manter o domínio independente da apresentação, uma conversão para rótulos localizados pode pertencer a Application ou a um componente específico de apresentação. A decisão depende das responsabilidades definidas para cada camada. Não é obrigatório colocar métodos de extensão de enums no Domain.

## 13. Adaptar o relatório Excel

O método privado ConvertPaymentType deixa de ser necessário no caso de uso Excel.

Antes:

```csharp
worksheet.Cell($"C{row}").Value =
    ConvertPaymentType(expense.PaymentType);
```

Depois:

```csharp
using CashFlow.Domain.Extensions;
```

```csharp
worksheet.Cell($"C{row}").Value =
    expense.PaymentType.PaymentTypeToString();
```

A coluna C e a construção do endereço da célula seguem a aula 125.

O professor remove o método antigo e altera a chamada para a nova extensão. O restante da geração do Excel não é modificado na gravação.

A alteração busca preservar o texto que a conversão anterior produzia. Não há novo download do Excel para comprovar regressão nesta aula.

## 14. Preencher o tipo de pagamento no PDF

O caso de uso PDF também precisa importar o namespace:

```csharp
using CashFlow.Domain.Extensions;
```

O professor observa que, nesse momento, o IDE não adiciona automaticamente a diretiva necessária e a inclui manualmente.

A segunda linha recebe:

```csharp
row.Cells[2].AddParagraph(
    expense.PaymentType.PaymentTypeToString());

SetStyleBaseForExpenseInformation(row.Cells[2]);
```

O índice 2 corresponde à terceira coluna. O professor ajusta os índices do trecho copiado para evitar preencher outra célula.

A forma de pagamento agora herda o alinhamento horizontal centralizado definido em CreateExpenseTable.

Seu estilo é o mesmo da data e da hora: Work Sans Regular, tamanho 12, texto preto, fundo GreenDark e alinhamento vertical centralizado.

| Campo | Célula | Fonte | Fundo | Horizontal |
|---|---:|---|---|---|
| Data | 0 | Regular 12 | GreenDark | Left |
| Hora | 1 | Regular 12 | GreenDark | Center |
| Pagamento | 2 | Regular 12 | GreenDark | Center |
| Valor | 3 | Regular 14 | White | Right |

A data ainda possui o recuo de 20 pontos.

## 15. Código consolidado do foreach

A estrutura de Execute permanece a das aulas anteriores.

```csharp
private const int EXPENSE_TABLE_ROW_HEIGHT = 25;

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

    CreateTotalExpensesSection(page, month, totalExpenses);

    foreach (var expense in expenses)
    {
        var table = CreateExpenseTable(page);

        var row = table.AddRow();
        row.Height = EXPENSE_TABLE_ROW_HEIGHT;

        AddExpenseTitle(row.Cells[0], expense.Title);
        AddHeaderForAmount(row.Cells[3]);

        row = table.AddRow();
        row.Height = EXPENSE_TABLE_ROW_HEIGHT;

        row.Cells[0].AddParagraph(
            expense.Date.ToString("D"));

        SetStyleBaseForExpenseInformation(row.Cells[0]);
        row.Cells[0].Format.LeftIndent = "20";

        row.Cells[1].AddParagraph(
            expense.Date.ToString("t"));

        SetStyleBaseForExpenseInformation(row.Cells[1]);

        row.Cells[2].AddParagraph(
            expense.PaymentType.PaymentTypeToString());

        SetStyleBaseForExpenseInformation(row.Cells[2]);

        AddExpenseAmount(row.Cells[3], expense.Amount);

        // Descrição opcional: etapa futura.

        AddWhiteSpace(table);
    }

    return RenderDocument(document);
}
```

Os métodos privados extraídos estão apresentados nas seções 4–8. CreateDocument, CreatePage, CreateHeaderWithProfilePhotoAndName, CreateTotalExpensesSection, CreateExpenseTable e RenderDocument continuam conforme as aulas anteriores.

Os identificadores e a ordem exata de algumas atribuições são reconstruídos da narração. O trecho é destinado ao estudo e precisa acompanhar os nomes reais do projeto.

### Resultado estrutural

```text
+-------------------------------------+------------+
| Título                              | Valor      |
+----------------+-------+------------+------------+
| Data por ext.  | Hora  | Pagamento  | -25,50 €   |
+----------------+-------+------------+------------+

                 30 pt de espaço

[Próxima despesa]
```

Valor meramente ilustrativo. Cada tabela agora possui duas linhas de conteúdo completas e uma linha vazia de separação. A descrição opcional ainda não existe.

## 16. Teste e limites da validação

O professor executa a API com F5, abre o Swagger, solicita o período 2024-05, gera o relatório, baixa e abre o arquivo.

O resultado visual é aprovado, com o tipo de pagamento inserido.

| Verificação | Estado |
|---|---|
| Altura das linhas centralizada | Implementada |
| Métodos auxiliares privados | Extraídos |
| Estilo comum de data, hora e pagamento | Compartilhado |
| Extensão de PaymentType | Criada |
| Excel adaptado para extensão | Implementado; novo download não demonstrado |
| Tipo de pagamento no PDF | Inserido e validado visualmente |
| Período do teste | Maio de 2024 |
| Descrição opcional | Pendente |
| Traduções pelo Postman | Anunciadas para aulas posteriores |
| Testes automatizados | Não demonstrados |

O professor não relata uma nova contagem de registros, valor total ou tamanho do PDF. Os números observados na aula 135 não devem ser apresentados como nova medição desta gravação.

Também não executa testes de culturas distintas nem valida todos os membros do enum.

## 17. Complementos técnicos e boas práticas

### 17.1 Uma conversão compartilhada não garante localização

Mover o switch para uma extensão evita duplicação entre os relatórios, mas não traduz automaticamente seus resultados.

Se o método contém strings literais em português, continua produzindo essas strings, independentemente da cultura atual.

Uma implementação futura pode retornar valores de recursos localizados, conforme a estrutura de internacionalização do projeto. A transcrição atual não confirma a substituição dos rótulos por recursos.

### 17.2 Valores desconhecidos do enum

O caso _ => string.Empty retoma a política apresentada na aula 125.

Um enum pode conter valores numéricos sem membro nomeado. A política de fallback deve ser escolhida conscientemente.

Uma string vazia pode ocultar uma inconsistência de dados; um texto localizado de pagamento desconhecido ou uma exceção podem ser alternativas, dependendo do contrato desejado.

O professor não altera essa política na gravação.

### 17.3 Visibilidade e testabilidade

O método de extensão público permite testar a conversão sem construir uma planilha ou um PDF.

Testes sugeridos:

- Cada membro válido de PaymentType produz o texto esperado.
- O comportamento para valores não reconhecidos está definido.
- O Excel e o PDF usam a mesma conversão.
- A geração mantém estilos e alinhamentos após a refatoração.
- A localização é verificada quando o switch passar a usar recursos.

Nenhum desses testes automatizados é implementado na aula.

### 17.4 Extração de métodos e abstrações

O estilo compartilhado cria um ponto único de alteração para três células com o mesmo propósito.

Não se deve generalizar excessivamente a formatação criando um método com muitos parâmetros opcionais se isso comprometer a compreensão.

Também não é necessário transformar cada método auxiliar privado em serviço com DI.

A refatoração atual mantém a estrutura e as dependências existentes do caso de uso.

### Referências para aprofundamento

- Métodos de extensão: https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/extension-methods
- Constantes: https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/const
- Switch expression: https://learn.microsoft.com/dotnet/csharp/language-reference/operators/switch-expression
- Namespaces e using: https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/using-directive
- Tabelas MigraDoc: https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Tables.html

Os links são referências para estudo. Os exemplos acompanham a sintaxe tradicional do C# utilizada no curso.

## 18. Exercícios e revisão

### Exercício 1 — Número mágico

Por que substituir 25 por uma constante?

**Resposta:** explicitar a finalidade da medida e centralizar sua alteração nas linhas de conteúdo.

### Exercício 2 — Receber Cell

Por que AddExpenseTitle pode receber Cell em vez de Row e índice?

**Resposta:** o chamador seleciona a célula; o método pode concentrar-se em configurá-la, sem conhecer a variável externa.

### Exercício 3 — Estilo compartilhado

Quais propriedades devem ficar no método SetStyleBaseForExpenseInformation?

**Resposta:** fonte Work Sans Regular tamanho 12, cor preta, fundo GreenDark e alinhamento vertical Center. O recuo esquerdo da data permanece específico.

### Exercício 4 — Extensão

Crie um método de extensão para um enum fictício:

```csharp
public enum Status
{
    Pending,
    Completed
}

public static class StatusExtensions
{
    public static string ToDisplayText(this Status status)
    {
        return status switch
        {
            Status.Pending => "Pendente",
            Status.Completed => "Concluído",
            _ => string.Empty
        };
    }
}
```

Uso:

```csharp
var text = Status.Pending.ToDisplayText();
```

Esse exemplo é independente do CashFlow e demonstra o mecanismo.

### Exercício 5 — Forma estática equivalente

Reescreva:

```csharp
expense.PaymentType.PaymentTypeToString()
```

Resposta:

```csharp
PaymentTypeExtensions.PaymentTypeToString(
    expense.PaymentType)
```

### Perguntas de revisão

1. Qual problema de manutenção motivou a aula?
2. O que caracteriza uma refatoração?
3. A inclusão do pagamento no PDF é uma refatoração pura?
4. Por que centralizar a altura 25?
5. Constantes precisam ser declaradas com static?
6. Nomes em maiúsculas são obrigatórios?
7. Quais métodos auxiliares são extraídos?
8. Por que AddExpenseTitle recebe Cell e string?
9. Por que AddHeaderForAmount recebe apenas Cell?
10. Qual é o propósito do estilo base compartilhado?
11. Por que LeftIndent não fica nesse estilo?
12. Por que o valor possui método separado?
13. Por que AddWhiteSpace recebe Table?
14. Por que var row precisa ser declarado dentro de AddWhiteSpace?
15. O que provoca ambiguidade nos tipos importados?
16. Qual era o problema de duplicar ConvertPaymentType?
17. Em qual camada o professor cria Extensions?
18. Quais modificadores são utilizados na classe de extensão?
19. Qual é a finalidade de this no primeiro parâmetro?
20. Um método de extensão modifica o tipo original?
21. Como chamar a extensão na forma estática?
22. Qual namespace deve ser importado?
23. Como o Excel passa a utilizar a conversão?
24. Qual célula do PDF recebe a forma de pagamento?
25. A extensão garante tradução automática?
26. Qual período foi testado?
27. O Excel foi novamente baixado?
28. A descrição opcional foi implementada?
29. Houve testes de tradução pelo Postman?
30. Quais benefícios de manutenção foram obtidos?

## 19. Resumo e mapa mental

```text
                     AULA 142
                         |
           +-------------+-------------+
           |                           |
       Refatoração                Extension Method
           |                           |
       const int                 Domain.Extensions
       altura = 25                     |
           |                    PaymentTypeExtensions
           |                           |
    Métodos privados           static string + this
           |                           |
    +------+-------+           PaymentTypeToString
    |      |       |                   |
  título  estilo  espaço          +----+----+
  valor   comum   branco          |         |
  header                        Excel       PDF
    |                             |         |
    +-----------------------------+---------+
                         |
                 foreach organizado
                         |
             segunda linha completa
                         |
             Swagger: maio de 2024
                         |
              download e abertura
                         |
        Próxima etapa: descrição opcional
          e validação das traduções
```

**Conclusão:** a aula 142 reorganiza a construção das tabelas, dá significado à altura de 25 pontos e centraliza o estilo das informações de data, hora e pagamento. A conversão de PaymentType deixa de ser um método privado do Excel e passa a uma extensão compartilhada na camada Domain. O PDF utiliza essa extensão para completar a terceira célula da segunda linha. O professor valida a geração e abertura do relatório para maio de 2024. A descrição opcional e os testes de tradução continuam pendentes. Os nomes reconstruídos e os complementos arquiteturais foram explicitamente diferenciados do que foi demonstrado.
