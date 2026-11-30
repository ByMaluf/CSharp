# Aula 134 — Relatório PDF (parte 7): AddParagraph, AddFormattedText, string.Format e LINQ Sum

> **Continuação da aula 133:** o documento MigraDoc já possui metadados, estilo Normal, uma Section com formato A4 e margens laterais de 40 pontos e verticais de 80 pontos.
>
> **Objetivo:** inserir as primeiras informações visíveis do relatório: o título localizado do total gasto no período e a soma dos valores das despesas.
>
> **Resultado:** criação de um parágrafo, inserção de dois textos formatados separados por uma quebra de linha, utilização de string.Format com um recurso localizado e cálculo do total por LINQ Sum.
>
> **Fidelidade:** o material se baseia na transcrição de 10min28s. Os identificadores ResourceReportGenerationMessages, TotalExpenseIn, CurrencySymbol e as constantes de FontHelper são reconstruídos conforme a narração e as aulas anteriores. Raleway permanece a identificação provável da fonte transcrita como hello. O símbolo é euro, colocado após o total, separado por espaço. A gravação não explicita uma máscara monetária com duas casas decimais nesta etapa. Os exemplos de tradução, despesas e valores abaixo são ilustrativos. Não houve renderização ou teste de download.

## Índice

1. Contexto e objetivo
2. Estrutura visual do template
3. AddParagraph e o tipo Paragraph
4. Localização com parâmetros nos arquivos .resx
5. string.Format e índices posicionais
6. Formatação de mês e ano
7. AddFormattedText e inicializadores de objeto
8. AddLineBreak e fluxo de conteúdo
9. LINQ Sum e agregação de despesas
10. Símbolo monetário e interpolação
11. Código consolidado da aula
12. Fluxo do caso de uso e estado da implementação
13. Complementos técnicos
14. Exercícios e perguntas de revisão
15. Resumo e mapa mental

---

## 1. Contexto e objetivo

O módulo PDF evoluiu em etapas:

| Aula | Conteúdo |
|---|---|
| 128 | Endpoint PDF, FromQuery, caso de uso e DI |
| 129 | Fontes, Google Fonts e Embedded Resource |
| 130 | PDFsharp-MigraDoc, IFontResolver e FontHelper |
| 131 | GetFont, Reflection, Stream e fallback |
| 132 | Document, metadados e estilo Normal |
| 133 | Section, PageSetup, A4 e margens |
| 134 | Parágrafos, texto formatado e total das despesas |

Até a aula anterior, o caso de uso construía o modelo de documento e uma seção, mas não havia nenhum conteúdo de relatório inserido.

Nesta aula, o professor utiliza a seção para adicionar textos. A escolha é começar com dois elementos simples antes de avançar para outros componentes do template.

A renderização será ensinada na próxima aula. Portanto, inserir conteúdo no modelo ainda não significa produzir um arquivo PDF válido.

## 2. Estrutura visual do template

O professor abre novamente o Figma e destaca a região de resumo financeiro.

Ela contém:

- Um título indicando o total gasto no mês e ano solicitados.
- Um valor que representa a soma das despesas do período.
- Duas fontes e tamanhos distintos para estabelecer hierarquia visual.

O professor acrescenta o ano ao título do template, que antes exibia apenas o mês.

Exemplo conceitual, não reprodução do valor exibido na gravação:

```text
Total gasto em maio de 2024

150,50 €
```

| Elemento | Variante tipográfica | Tamanho |
|---|---|---:|
| Título | Raleway Regular (identificação provável) | 15 |
| Total | Work Sans Black | 50 |

O total destacado não deve ser um número fixo copiado do template. Deve resultar da soma dos valores reais da lista de despesas.

A transcrição menciona que o total do exemplo do Figma corresponde à soma de seus itens, mas não fornece os números necessários para reconstruí-lo.

A área útil da seção A4 foi configurada na aula anterior. As posições exatas, a aparência final, os espaçamentos e eventuais cores não são validados nesta aula.

## 3. AddParagraph e o tipo Paragraph

No método Execute, o professor já possui:

```csharp
var document = CreateDocument(month);
var page = CreatePage(document);
```

A variável page é do tipo Section, apesar do nome escolhido.

Para acrescentar o primeiro bloco textual:

```csharp
var paragraph = page.AddParagraph();
```

AddParagraph adiciona um objeto Paragraph à coleção de elementos da seção e devolve sua referência.

### Hierarquia dos objetos

```text
Document
    |
    +-- Section (page)
           |
           +-- Paragraph
                  |
                  +-- Texto do título
                  +-- Quebra de linha
                  +-- Texto do total
```

O parágrafo é um elemento de conteúdo, e não outra Section.

A explicação do professor utiliza a expressão seção especial para textos em sentido informal. Tecnicamente, o método devolve Paragraph.

### Por que armazenar a referência?

Porque o mesmo parágrafo será utilizado para acrescentar vários elementos de texto.

```csharp
var paragraph = page.AddParagraph();

// Adicionar o primeiro texto.
// Adicionar uma quebra de linha.
// Adicionar o segundo texto.
```

A biblioteca organizará os elementos na ordem em que forem inseridos, conforme o fluxo de layout. Isso não significa que toda API do MigraDoc se limite a coordenadas verticais: existem outras estruturas e mecanismos de posicionamento.

Nesta aula, o professor trabalha com o fluxo de texto de cima para baixo.

## 4. Localização com parâmetros nos arquivos .resx

O professor prepara previamente uma nova chave nos recursos de geração de relatórios da camada Domain.

A chave é narrada como Total Expense In. Neste material, utiliza-se o identificador reconstruído TotalExpenseIn.

O diferencial é que o valor contém um marcador de substituição:

```text
Total gasto em {0}
```

O professor adiciona o marcador aos recursos dos quatro idiomas existentes:

| Cultura | Valor ilustrativo do recurso |
|---|---|
| Inglês (default) | Total expenses in {0} |
| Português do Brasil | Total gasto em {0} |
| Português de Portugal | Total gasto em {0} |
| Francês | Total dépensé en {0} |

Essas traduções representam o propósito da chave, não uma transcrição literal de todos os valores dos arquivos .resx.

### Por que incluir o período na própria mensagem?

Na aula 132, o título do documento era construído concatenando um prefixo localizado com o mês e o ano.

Nesta aula, o marcador permite que o texto localizado determine onde a informação dinâmica será inserida.

Isso facilita traduções em que a ordem das palavras ou a pontuação seja diferente.

Exemplo complementar:

```text
Total gasto em {0}
{0} — total das despesas
```

Ambos podem receber o mesmo argumento de data sem alterar a chamada de formatação.

A chave anterior ExpensesFor continua destinada aos metadados do documento. A nova chave TotalExpenseIn é utilizada no título visível do resumo.

## 5. string.Format e índices posicionais

O professor utiliza o método estático string.Format.

```csharp
var title = string.Format(
    ResourceReportGenerationMessages.TotalExpenseIn,
    month.ToString("Y"));
```

A primeira expressão fornece a string de formato. A segunda fornece o argumento que substituirá o marcador {0}.

Exemplo simplificado:

```csharp
var title = string.Format(
    "Total gasto em {0}",
    "maio de 2024");

// Total gasto em maio de 2024
```

O método retorna uma nova string. Não modifica o arquivo .resx nem a string original.

### Índices iniciados em zero

Os marcadores indicam posições dos argumentos de formatação.

```csharp
var result = string.Format(
    "{0} gastou {1} no período {2}.",
    "Cliente",
    150m,
    "maio de 2024");
```

| Marcador | Argumento |
|---|---|
| {0} | "Cliente" |
| {1} | 150m |
| {2} | "maio de 2024" |

O índice não conta a string base.

É possível fornecer strings, números, datas, booleanos e outros objetos compatíveis com as sobrecargas do método.

### A ordem dos marcadores pode variar — complemento

```csharp
var result = string.Format(
    "{1} — {0} — {1}",
    "Despesas",
    "Maio");

// Maio — Despesas — Maio
```

Os argumentos são selecionados pelo índice. Não é obrigatório que os marcadores apareçam em ordem crescente nem apenas uma vez.

### Erros comuns — complemento

```csharp
string.Format("Total: {1}", 100m);
```

Como somente o argumento de índice 0 foi fornecido, o marcador {1} é inválido e a formatação pode lançar FormatException.

Chaves literais devem ser escapadas por duplicação na formatação composta:

```csharp
var result = string.Format("Valor: {{ {0} }}", 100);
```

A presença de marcadores compatíveis em todas as traduções deve ser verificada para evitar falhas específicas de determinada cultura.

## 6. Formatação de mês e ano

O período chega ao caso de uso como DateOnly.

```csharp
month.ToString("Y")
```

O formato padrão Y (ou y) representa ano e mês de acordo com o padrão cultural aplicável.

Exemplos típicos, não testados na gravação:

| Cultura | Representação de maio de 2024 |
|---|---|
| pt-BR | maio de 2024 |
| en-US | May 2024 |
| fr-FR | mai 2024 |

A seleção de recursos localizados normalmente depende de CurrentUICulture, enquanto a formatação de datas normalmente depende de CurrentCulture.

Essa distinção foi discutida nas aulas anteriores. A configuração de cultura do CashFlow é reaproveitada; a gravação não modifica nem testa o middleware.

### Formatação composta diretamente no marcador — complemento

Também seria possível definir um recurso com:

```text
Total gasto em {0:Y}
```

E fornecer month diretamente:

```csharp
var title = string.Format(
    ResourceReportGenerationMessages.TotalExpenseIn,
    month);
```

Essa alternativa exige que o recurso contenha o formato Y ou que exista outra estratégia equivalente. O professor utiliza o marcador {0} e chama ToString("Y") antes de passá-lo.

Não se deve substituir silenciosamente o código original pela alternativa.

## 7. AddFormattedText e inicializadores de objeto

Depois de criar a string title, o professor adiciona o primeiro texto ao parágrafo:

```csharp
paragraph.AddFormattedText(title, new Font
{
    Name = FontHelper.RALEWAY_REGULAR,
    Size = 15
});
```

Font pertence ao namespace MigraDoc.DocumentObjectModel.

A primeira entrada é o texto, e a segunda fornece a configuração de fonte da execução de texto.

### Inicializador de objeto

A expressão new Font { ... } instancia um objeto e configura suas propriedades por meio de um inicializador.

Forma equivalente para entender a construção:

```csharp
var font = new Font();

font.Name = FontHelper.RALEWAY_REGULAR;
font.Size = 15;

paragraph.AddFormattedText(title, font);
```

O professor cria o objeto diretamente como argumento, pois não precisa manter uma variável separada para a fonte.

### Relação com o estilo Normal

A aula 132 definiu a fonte padrão como a variante Regular da família identificada provavelmente como Raleway.

Mesmo assim, o professor explicita a fonte e o tamanho 15 para o título, em conformidade com o template.

Essa formatação específica pode sobrescrever propriedades herdadas.

A utilização de FontHelper evita repetir o nome-base dos arquivos. O resolvedor das aulas 130 e 131 deverá converter o alias em dados de fonte quando a biblioteca precisar renderizar o texto.

O tamanho de fonte no MigraDoc utiliza medidas tipográficas. O número do template Figma orienta o tamanho escolhido, mas não comprova por si só uma correspondência visual exata.

## 8. AddLineBreak e fluxo de conteúdo

Entre o título e o total existe uma quebra de linha.

```csharp
paragraph.AddLineBreak();
```

O professor não cria um segundo parágrafo. Acrescenta a quebra dentro do mesmo Paragraph.

```text
Paragraph
    |
    +-- FormattedText: título
    +-- LineBreak
    +-- FormattedText: valor total
```

### Quebra de linha versus novo parágrafo

| Operação | Efeito conceitual |
|---|---|
| paragraph.AddLineBreak() | Iniciar outra linha dentro do parágrafo |
| page.AddParagraph() | Acrescentar outro parágrafo à seção |
| page.AddPageBreak() | Inserir uma quebra de página explícita |

Os parágrafos podem possuir configurações próprias de recuo, espaçamento e alinhamento. Uma quebra de linha não cria automaticamente um novo bloco com essas propriedades independentes.

A aula utiliza AddLineBreak para preservar a estrutura simples do resumo.

## 9. LINQ Sum e agregação de despesas

O repositório devolve as despesas referentes ao mês e ano solicitados.

```csharp
var expenses = await _repository.FilterByMonth(month);
```

O professor utiliza LINQ para obter o total:

```csharp
var totalExpenses = expenses.Sum(expense => expense.Amount);
```

O método Sum é uma operação de agregação. Ele aplica o seletor a cada elemento e soma os valores numéricos resultantes.

O seletor:

```csharp
expense => expense.Amount
```

É uma expressão lambda que recebe uma Expense e devolve seu Amount.

Como Amount é decimal no CashFlow, totalExpenses é inferido como decimal.

### Exemplo ilustrativo

| Despesa | Amount |
|---|---:|
| Alimentação | 25,50 |
| Transporte | 15,00 |
| Mercado | 110,00 |
| Total | 150,50 |

```csharp
var totalExpenses = expenses.Sum(expense => expense.Amount);
```

A expressão produz a soma dos montantes, não a quantidade de registros.

### Equivalente com foreach

```csharp
decimal totalExpenses = 0m;

foreach (var expense in expenses)
{
    totalExpenses += expense.Amount;
}
```

Esse exemplo é complementar. A aula utiliza Sum.

### LINQ to Objects versus consulta ao banco

A consulta FilterByMonth já materializa uma List<Expense> por meio de ToListAsync.

Assim, o Sum da aula atua sobre os objetos em memória, não gera uma nova consulta SQL SUM.

A operação percorre a lista uma vez, com complexidade temporal O(n) para n despesas, e não precisa construir uma nova lista intermediária.

Uma agregação no banco seria outra estratégia, útil quando somente o total fosse necessário. Aqui, a lista já será aproveitada para construir os detalhes do futuro relatório.

Para uma sequência decimal vazia, Sum retorna zero. O caso de uso, entretanto, já retorna [] antes de criar o documento quando a lista está vazia.

## 10. Símbolo monetário e interpolação

O professor recupera a abordagem didática da aula 126: uma constante para o símbolo monetário.

Reconstrução:

```csharp
private const string CurrencySymbol = "€";
```

O nome literal da constante é impreciso na transcrição, mas o símbolo euro é confirmado.

O valor numérico é interpolado, seguido de um espaço e do símbolo:

```csharp
paragraph.AddFormattedText(
    $"{totalExpenses} {CurrencySymbol}",
    new Font
    {
        Name = FontHelper.WORKSANS_BLACK,
        Size = 50
    });
```

### Diferença em relação ao Excel

| Excel (aula 126) | PDF (aula 134) |
|---|---|
| Célula recebe valor numérico | Parágrafo recebe uma representação textual |
| NumberFormat.Format configura apresentação | Interpolação produz o texto |
| Máscara inclui prefixo negativo e duas casas decimais | Não é narrada uma máscara numérica específica nesta aula |
| Símbolo aparece como prefixo na máscara reconstruída | Símbolo aparece após o total, separado por espaço |

Não se deve transportar automaticamente a máscara do Excel para o PDF. O código narrado nesta aula utiliza a interpolação do total e do símbolo.

### Precisão sobre as casas decimais

A interpolação simples de decimal não garante exatamente duas casas decimais para todos os valores.

Se totalExpenses for 150m, por exemplo, a representação pode ser 150, em vez de 150,00.

Para exigir duas casas decimais, uma melhoria seria:

```csharp
$"{totalExpenses:F2} {CurrencySymbol}"
```

Ou, para incluir agrupamento de milhares:

```csharp
$"{totalExpenses:N2} {CurrencySymbol}"
```

Esses formatos são complementos técnicos, não alterações demonstradas.

O símbolo fixo não realiza conversão de moeda. O professor reconhece novamente que uma aplicação real poderia armazenar a moeda associada às despesas.

## 11. Código consolidado da aula

O trecho central do caso de uso fica assim, considerando as reconstruções dos nomes:

```csharp
using MigraDoc.DocumentObjectModel;

private const string CurrencySymbol = "€";

public async Task<byte[]> Execute(DateOnly month)
{
    var expenses = await _repository.FilterByMonth(month);

    if (expenses.Count == 0)
        return [];

    var document = CreateDocument(month);
    var page = CreatePage(document);

    var paragraph = page.AddParagraph();

    var title = string.Format(
        ResourceReportGenerationMessages.TotalExpenseIn,
        month.ToString("Y"));

    paragraph.AddFormattedText(title, new Font
    {
        Name = FontHelper.RALEWAY_REGULAR,
        Size = 15
    });

    paragraph.AddLineBreak();

    var totalExpenses =
        expenses.Sum(expense => expense.Amount);

    paragraph.AddFormattedText(
        $"{totalExpenses} {CurrencySymbol}",
        new Font
        {
            Name = FontHelper.WORKSANS_BLACK,
            Size = 50
        });

    // A renderização será implementada na próxima aula.

    return [];
}
```

System.Linq precisa estar disponível para Sum, seja por using explícito ou implicit usings.

CreateDocument e CreatePage continuam os métodos auxiliares das aulas 132 e 133. O resolvedor de fontes e o repositório não são modificados.

Os nomes da classe de recursos, da nova chave e das constantes devem ser ajustados ao código real do projeto.

O código representa o estado didático da implementação. Não foi compilado nem executado por este material.

## 12. Fluxo do caso de uso e estado da implementação

```text
Execute(month)
    |
    v
FilterByMonth(month)
    |
    v
Existem despesas?
    | não -> return []
    |
   sim
    |
    v
CreateDocument(month)
    |
    v
CreatePage(document)
    |
    v
AddParagraph()
    |
    +-- string.Format(recurso, month.ToString("Y"))
    +-- AddFormattedText(título, fonte Regular 15)
    +-- AddLineBreak()
    +-- Sum(expense => expense.Amount)
    +-- AddFormattedText(total + moeda, fonte Black 50)
    |
    v
Modelo com conteúdo textual
    |
    v
Renderização e serialização (próxima aula)
```

A implementação atual já contém os primeiros textos visíveis no modelo, mas a biblioteca ainda não foi instruída a renderizá-lo e salvar seus bytes.

| Verificação | Estado |
|---|---|
| Recursos localizados com marcador | Preparados |
| Parágrafo | Criado |
| Título do total | Adicionado ao modelo |
| Soma de despesas | Implementada |
| Total com símbolo de euro | Adicionado ao modelo |
| Quebra de linha | Implementada |
| Renderização | Pendente |
| Download de PDF válido | Pendente |
| Aparência comparada ao Figma | Pendente |
| Testes automatizados | Não demonstrados |

O professor informa expressamente que a próxima gravação ensinará a renderizar, recuperar os bytes e testar o resultado.

Não há valores concretos do banco nem resultado visual confirmado nesta aula.

## 13. Complementos técnicos

Os pontos abaixo aprofundam o assunto sem atribuir novas implementações à gravação.

### 13.1 Cultura e representação monetária

N2 formata o número com duas casas decimais e agrupamento conforme a cultura.

C2 utiliza o formato monetário da cultura fornecida, inclusive seu símbolo e posição.

Cuidado: utilizar a cultura pt-BR com C2 pode apresentar R$, ainda que a despesa esteja denominada em euros.

A cultura e a moeda são conceitos diferentes. Para reproduzir fielmente uma moeda específica, a aplicação deve utilizar uma estratégia que respeite o código monetário, o valor e a cultura de apresentação.

### 13.2 Precisão financeira

Decimal é adequado para representar montantes financeiros em muitos cenários, por evitar as aproximações binárias típicas de double em frações decimais simples.

Isso não elimina a necessidade de regras de arredondamento, validação de escala e tratamento de limites.

A soma de despesas com moedas diferentes não deve ser interpretada automaticamente como um total em euros.

A aula pressupõe uma única moeda didática.

### 13.3 Reutilizar estilos específicos

Quando o layout evoluir, pode ser útil definir estilos nomeados para títulos e totais, em vez de construir novos objetos Font em cada chamada.

Na aula atual, a formatação direta favorece a familiarização com a API.

### 13.4 Validar traduções

Testes de recursos podem verificar se cada cultura possui a chave TotalExpenseIn e aceita o argumento esperado.

Uma mensagem sem {0} pode deixar de mostrar o período mesmo sem lançar exceção. Uma mensagem com um índice inexistente pode falhar na formatação.

O uso de recursos não garante, por si só, que as traduções estejam completas ou consistentes.

### 13.5 Paginação e tamanho da fonte

O tamanho 50 cria destaque visual, mas o texto pode ficar largo quando o total possuir muitos dígitos.

Será necessário testar o layout com valores grandes, diferentes culturas e símbolos monetários. A seção A4 possui largura útil aproximada de 515 pontos, conforme a aula 133.

O MigraDoc realizará o layout durante a renderização; não se pode afirmar que o texto caberá exatamente no template sem testar.

### Referências oficiais para aprofundamento

- Formatação composta do .NET: https://learn.microsoft.com/dotnet/standard/base-types/composite-formatting
- LINQ Enumerable.Sum: https://learn.microsoft.com/dotnet/api/system.linq.enumerable.sum
- Formatos padrão de data e hora: https://learn.microsoft.com/dotnet/standard/base-types/standard-date-and-time-format-strings
- Formatos numéricos: https://learn.microsoft.com/dotnet/standard/base-types/standard-numeric-format-strings
- Documentação MigraDoc: https://docs.pdfsharp.net/

As referências são sugestões de estudo. O conteúdo principal está fundamentado na transcrição fornecida; os complementos não representam novas ações executadas pelo professor.

## 14. Exercícios e perguntas de revisão

### Exercício 1 — Parágrafo

Adicione um parágrafo à seção:

```csharp
var paragraph = page.AddParagraph();
```

### Exercício 2 — Formatação composta

```csharp
var title = string.Format(
    "Total gasto em {0}",
    "maio de 2024");
```

**Resultado:** Total gasto em maio de 2024.

### Exercício 3 — Ordem dos índices

```csharp
var text = string.Format(
    "{1} / {0}",
    "Maio",
    2024);
```

**Resultado:** 2024 / Maio.

### Exercício 4 — Somar os montantes

Considere um array decimal:

```csharp
decimal[] amounts = [20m, 30.50m, 100m];

var total = amounts.Sum();
```

**Resultado:** 150,50 como valor decimal.

### Exercício 5 — Seletor de propriedades

```csharp
var total = expenses.Sum(expense => expense.Amount);
```

Explique por que usar Count não atenderia ao mesmo objetivo.

**Resposta:** Count informa a quantidade de elementos; Sum agrega valores numéricos.

### Exercício 6 — Quebra de linha

Qual instrução foi utilizada entre os dois textos?

```csharp
paragraph.AddLineBreak();
```

### Exercício 7 — Formatar o valor

Como garantir duas casas decimais sem trocar o símbolo fixo?

```csharp
$"{totalExpenses:F2} {CurrencySymbol}"
```

Esse exercício aplica uma melhoria que ainda não é demonstrada na gravação.

### Perguntas de revisão

1. Quais textos são inseridos no relatório nesta aula?
2. Por que o ano foi acrescentado ao título?
3. Qual tipo é retornado por AddParagraph?
4. Qual diferença existe entre Paragraph e Section?
5. Qual método adiciona texto com configuração específica de fonte?
6. Qual variante é escolhida para o título?
7. Qual é o tamanho dessa fonte?
8. Qual variante é escolhida para o valor total?
9. Qual é o tamanho da fonte do total?
10. Qual chave localizada foi acrescentada?
11. Qual é o significado do marcador {0}?
12. O primeiro argumento após a string base corresponde a qual índice?
13. Os marcadores precisam aparecer em ordem crescente?
14. Qual erro pode ocorrer se um marcador indicar um argumento inexistente?
15. Por que utilizar um marcador dentro do recurso localizado?
16. O que representa o formato Y?
17. Qual método insere uma quebra de linha?
18. Qual operação LINQ soma os valores?
19. O que expense => expense.Amount representa?
20. Qual é o tipo inferido para totalExpenses?
21. O Sum desta aula é executado no banco ou em memória?
22. Qual símbolo monetário é utilizado?
23. Em que posição do texto o símbolo aparece?
24. A interpolação simples garante duas casas decimais?
25. Alterar o símbolo realiza conversão cambial?
26. O professor gera ou baixa um PDF nesta gravação?
27. Qual etapa será ensinada na próxima aula?

## 15. Resumo e mapa mental

| Elemento | Implementação |
|---|---|
| Parágrafo | page.AddParagraph() |
| Recurso | TotalExpenseIn (identificador reconstruído) |
| Marcador | {0} |
| Formatação | string.Format |
| Período | month.ToString("Y") |
| Título | AddFormattedText, Regular, tamanho 15 |
| Quebra | AddLineBreak() |
| Total | expenses.Sum(expense => expense.Amount) |
| Tipo do total | decimal |
| Moeda | Euro, como sufixo separado por espaço |
| Texto do valor | AddFormattedText, Work Sans Black, tamanho 50 |
| Renderização | Próxima aula |

```text
                 AULA 134 — CONTEÚDO DO PDF
                              |
                         AddParagraph
                              |
           +------------------+-------------------+
           |                                      |
       Título localizado                    Total das despesas
           |                                      |
       Recurso {0}                         LINQ Sum(Amount)
           |                                      |
       string.Format                           decimal
           |                                      |
       month.ToString("Y")                 Interpolação + euro
           |                                      |
       Regular, 15                         Work Sans Black, 50
           |                                      |
           +------------- AddLineBreak -----------+
                              |
                  Modelo Document com conteúdo
                              |
                  Próxima aula: renderizar e testar
```

**Conclusão:** a aula 134 inicia a composição textual do relatório PDF. O professor utiliza um parágrafo com duas execuções de texto formatado, separadas por uma quebra de linha. A mensagem localizada recebe dinamicamente mês e ano por string.Format, enquanto LINQ Sum calcula o total real das despesas. O valor é apresentado com o símbolo de euro e uma fonte de destaque. O material preserva a implementação narrada e separa as alternativas de formatação numérica, validação de recursos e estilos reutilizáveis. A renderização e a validação visual ainda estão pendentes.
