# Aula 141 — Relatório PDF (parte 14): segunda linha das despesas, Long Date, Short Time e valores monetários

> **Contexto:** a aula 140 implementou a primeira linha de cada tabela, com título mesclado, rótulo localizado de valor e uma linha vazia de separação. Agora o professor acrescenta uma segunda linha de conteúdo com data, hora e montante individual.
>
> **Resultado:** segunda linha com altura 25, data por extenso, hora em formato curto e valor com sinal de menos e símbolo de euro. Os três elementos são testados incrementalmente por downloads no Swagger. O tipo de pagamento permanece pendente.
>
> **Fidelidade:** transcrição de 12min26s, lida integralmente. O formato Long Date corresponde a D maiúsculo; Short Time corresponde a t minúsculo. A transcrição não distingue maiúsculas e minúsculas na letra T, por isso o código adota o especificador correto para a intenção explícita do professor. GreenDark é associado explicitamente a #D7E5E5. Os identificadores de fontes, recursos e métodos auxiliares seguem as reconstruções anteriores. A descrição opcional, o método de extensão para PaymentType e a refatoração não são implementados nesta aula. Os complementos técnicos são separados da implementação narrada.

## 1. Contexto e objetivo

A estrutura atual do relatório possui:

- Identificação visual com fotografia e saudação.
- Resumo com título localizado e soma das despesas.
- Uma tabela para cada despesa, criada dentro de foreach.
- Primeira linha com título nas células 0 a 2 mescladas e rótulo de valor na célula 3.
- Linha vazia de 30 pontos para separar as tabelas.

A segunda linha deve apresentar informações individuais da despesa. O professor consulta o template do Figma para identificar os campos e suas configurações.

| Índice | Informação | Origem |
|---:|---|---|
| 0 | Data por extenso | expense.Date |
| 1 | Hora | expense.Date |
| 2 | Tipo de pagamento | expense.PaymentType (pendente) |
| 3 | Valor | expense.Amount |

A terceira linha de conteúdo deverá apresentar a descrição, quando existir. Ela ainda não é criada.

## 2. AddRow e reutilização da variável

A nova linha é adicionada depois da primeira linha de conteúdo e antes da linha vazia de separação.

```csharp
row = table.AddRow();
row.Height = "25";
```

A variável row já foi declarada ao criar a primeira linha. O professor reutiliza essa variável, atribuindo-lhe a referência devolvida pela nova chamada.

```text
Antes:
row ──> Row 0 (título)

Depois:
Table
  ├── Row 0 (título)
  └── Row 1 (dados) <── row
```

A atribuição não sobrescreve a primeira linha dentro da tabela. Ela altera apenas a referência armazenada na variável local.

A linha anterior permanece na coleção Rows.

A medida 25 corresponde à altura pretendida no template. Conforme discutido na aula 140, Height sem uma regra de altura exata normalmente utiliza AtLeast, quando nenhuma outra regra estiver definida ou herdada. Assim, o conteúdo pode exigir uma linha maior.

As medidas numéricas sem unidade explícita são pontos tipográficos no MigraDoc, não pixels.

## 3. Data por extenso: DateTime.ToString("D")

A data é inserida na primeira célula da segunda linha.

```csharp
row.Cells[0].AddParagraph(
    expense.Date.ToString("D"));
```

Expense.Date é do tipo DateTime no modelo desenvolvido nas aulas anteriores.

ToString produz uma representação textual do valor. O formato D maiúsculo é um especificador padrão de data longa (Long Date).

Exemplo didático:

```csharp
var date = new DateTime(2024, 5, 15, 13, 45, 0);

var text = date.ToString("D");
```

Em uma cultura brasileira, uma representação típica seria:

```text
quarta-feira, 15 de maio de 2024
```

O exemplo de data é ilustrativo, não um registro recuperado do banco na aula.

### D versus d

| Formato | Significado | Exemplo típico pt-BR |
|---|---|---|
| D | Data longa | quarta-feira, 15 de maio de 2024 |
| d | Data curta | 15/05/2024 |

Os especificadores diferenciam maiúsculas e minúsculas. As saídas exatas dependem da cultura e dos dados de globalização disponíveis no ambiente.

O professor utiliza as sugestões de formatação apresentadas pelo Visual Studio para localizar Long Date. A data exibida como exemplo pelo IDE não é necessariamente a data de uma despesa real.

### Localização

O CashFlow já possui configuração de cultura para os relatórios. A chamada ToString("D") sem um IFormatProvider explícito utiliza a cultura atual de formatação.

A aula não altera o middleware nem testa diferentes idiomas nesta etapa.

## 4. Fonte e estilo da data

O Figma indica Work Sans Regular, tamanho 12 e cor preta.

```csharp
row.Cells[0].Format.Font = new Font
{
    Name = FontHelper.WORKSANS_REGULAR,
    Size = 12,
    Color = ColorHelper.Black
};
```

O alias da fonte será utilizado pelo resolvedor personalizado na renderização.

A fonte Regular se diferencia da variante Black utilizada no título da despesa. Isso estabelece uma hierarquia tipográfica entre cabeçalho e informações detalhadas.

A cor de fundo é configurada com Shading.Color:

```csharp
row.Cells[0].Shading.Color = ColorHelper.GreenDark;
```

O professor confirma explicitamente o hexadecimal dessa cor:

```text
GreenDark = #D7E5E5
```

RGB: vermelho 215, verde 229 e azul 229.

O nome GreenDark é relativo à outra variante mais clara da paleta. Não significa que a cor seja objetivamente um verde escuro de baixa luminosidade.

Esse hexadecimal complementa a informação da aula 139, na qual apenas #DF340C havia sido explicitado.

A cor de fundo é independente da cor do texto.

## 5. Alinhamento e recuo da data

```csharp
row.Cells[0].VerticalAlignment =
    VerticalAlignment.Center;

row.Cells[0].Format.LeftIndent = "20";
```

O alinhamento horizontal à esquerda já é configurado na coluna 0 por CreateExpenseTable.

VerticalAlignment.Center centraliza o conteúdo no eixo vertical da célula.

LeftIndent acrescenta 20 pontos de recuo ao texto. O professor reaproveita o mesmo valor da primeira linha, para manter a coerência visual do título e da data.

A configuração não altera a largura da coluna nem as margens da página.

### Primeiro teste

O professor executa a API, solicita maio de 2024 pelo Swagger, baixa o relatório e verifica que a data por extenso foi exibida corretamente.

Nenhuma nova contagem de despesas, data concreta de uma despesa ou tamanho do arquivo é informado nesse teste.

## 6. Hora: DateTime.ToString("t")

A segunda célula deve exibir a hora da mesma propriedade DateTime.

```csharp
row.Cells[1].AddParagraph(
    expense.Date.ToString("t"));
```

O especificador t minúsculo corresponde a Short Time, ou formato de hora curta.

A transcrição registra oralmente a letra T sem distinguir sua capitalização. Como o professor procura explicitamente Short Time e descreve uma hora sem segundos, o código utiliza t minúsculo.

### t versus T

| Formato | Significado | Exemplo típico pt-BR |
|---|---|---|
| t | Hora curta | 13:45 |
| T | Hora longa | 13:45:00 |

Em uma cultura como en-US, o mesmo valor pode aparecer como 1:45 PM no formato curto.

Não se deve usar T maiúsculo se a intenção for solicitar especificamente Short Time.

### Data e hora vêm da mesma propriedade

```csharp
var dateText = expense.Date.ToString("D");
var timeText = expense.Date.ToString("t");
```

As expressões não criam duas propriedades distintas na entidade. Elas extraem representações textuais diferentes do mesmo valor.

ToString não modifica DateTime nem converte automaticamente o horário para o fuso do usuário. Caso o sistema armazene horários UTC, uma eventual conversão de fuso deve seguir a política definida pela aplicação.

A aula não implementa essa conversão.

## 7. Formatação da hora

O estilo é igual ao da data, exceto pelo recuo esquerdo.

```csharp
row.Cells[1].Format.Font = new Font
{
    Name = FontHelper.WORKSANS_REGULAR,
    Size = 12,
    Color = ColorHelper.Black
};

row.Cells[1].Shading.Color = ColorHelper.GreenDark;

row.Cells[1].VerticalAlignment =
    VerticalAlignment.Center;
```

O professor não copia LeftIndent para a segunda célula.

Por quê? CreateExpenseTable já configura a coluna 1 com ParagraphAlignment.Center:

```csharp
table.AddColumn("80").Format.Alignment =
    ParagraphAlignment.Center;
```

A formatação horizontal herdada deve centralizar a hora. Acrescentar o mesmo recuo usado na data poderia deslocar a região de texto desnecessariamente.

### Alinhamentos distintos

- Horizontal: configuração da coluna, Center.
- Vertical: configuração da célula, Center.

A centralização em um eixo não configura automaticamente o outro.

O professor utiliza novamente Alt e seleção em bloco no Visual Studio para substituir os índices 0 por 1 nas instruções copiadas.

### Segundo teste

Um novo relatório é gerado para maio de 2024. O professor abre o PDF e confirma visualmente o alinhamento da hora.

## 8. Valor individual da despesa

O professor pula temporariamente a célula de índice 2, reservada ao tipo de pagamento, e implementa a última célula.

O valor deve conter o sinal de menos, a representação de Amount, um espaço e o símbolo monetário.

```csharp
row.Cells[3].AddParagraph(
    $"-{expense.Amount} {CurrencySymbol}");
```

A constante CurrencySymbol contém o símbolo de euro, conforme as aulas anteriores.

Exemplo ilustrativo:

```csharp
decimal amount = 25.50m;
const string CurrencySymbol = "€";

var text = $"-{amount} {CurrencySymbol}";
```

Em uma cultura que utiliza vírgula como separador decimal, a representação pode ser -25,50 €.

### Interpolação e significado do sinal

O sinal de menos é um caractere literal inserido antes do valor.

Isso não altera a propriedade expense.Amount e não transforma o valor armazenado em número negativo.

O relatório apresenta despesas como saídas financeiras. O exemplo pressupõe que Amount contenha uma magnitude positiva.

Se Amount já fosse negativo, concatenar outro sinal poderia produzir uma representação como --25,50 €. Por isso, em uma aplicação real, a convenção de sinal deve ser consistente com o domínio.

A aula não altera a validação de Amount nem introduz uma regra de conversão de moeda.

## 9. Estilo do montante

O montante utiliza Work Sans Regular, com tamanho maior que os textos de data e hora:

```csharp
row.Cells[3].Format.Font = new Font
{
    Name = FontHelper.WORKSANS_REGULAR,
    Size = 14,
    Color = ColorHelper.Black
};

row.Cells[3].Shading.Color = ColorHelper.White;

row.Cells[3].VerticalAlignment =
    VerticalAlignment.Center;
```

A coluna 3 já possui alinhamento horizontal à direita, definido na aula 139.

| Propriedade | Data | Hora | Valor |
|---|---|---|---|
| Fonte | Work Sans Regular | Work Sans Regular | Work Sans Regular |
| Tamanho | 12 | 12 | 14 |
| Cor do texto | Preto | Preto | Preto |
| Fundo | GreenDark | GreenDark | White |
| Horizontal | Left | Center | Right |
| Vertical | Center | Center | Center |
| Recuo esquerdo explícito | 20 | Não | Não |

O valor monetário recebe maior destaque tipográfico, embora continue utilizando a variante Regular.

### Terceiro teste

O professor executa novamente a API, solicita 2024-05, baixa e abre o relatório.

Confirma que data, hora e valor estão sendo exibidos corretamente no cenário testado.

O tipo de pagamento ainda não foi inserido. Portanto, a segunda linha está parcialmente preenchida, apesar de a narração considerar bem-sucedida essa etapa.

## 10. Código consolidado da segunda linha

Trecho reconstruído para inserir dentro do foreach, após a configuração da primeira linha e antes da linha vazia:

```csharp
row = table.AddRow();
row.Height = "25";

// Coluna 0 — data por extenso.
row.Cells[0].AddParagraph(expense.Date.ToString("D"));

row.Cells[0].Format.Font = new Font
{
    Name = FontHelper.WORKSANS_REGULAR,
    Size = 12,
    Color = ColorHelper.Black
};

row.Cells[0].Shading.Color = ColorHelper.GreenDark;
row.Cells[0].VerticalAlignment = VerticalAlignment.Center;
row.Cells[0].Format.LeftIndent = "20";

// Coluna 1 — hora curta.
row.Cells[1].AddParagraph(expense.Date.ToString("t"));

row.Cells[1].Format.Font = new Font
{
    Name = FontHelper.WORKSANS_REGULAR,
    Size = 12,
    Color = ColorHelper.Black
};

row.Cells[1].Shading.Color = ColorHelper.GreenDark;
row.Cells[1].VerticalAlignment = VerticalAlignment.Center;

// Coluna 2 — tipo de pagamento.
// Pendente: será implementado na próxima aula.

// Coluna 3 — valor da despesa.
row.Cells[3].AddParagraph(
    $"-{expense.Amount} {CurrencySymbol}");

row.Cells[3].Format.Font = new Font
{
    Name = FontHelper.WORKSANS_REGULAR,
    Size = 14,
    Color = ColorHelper.Black
};

row.Cells[3].Shading.Color = ColorHelper.White;
row.Cells[3].VerticalAlignment = VerticalAlignment.Center;

// Linha de separação, mantida da aula 140.
row = table.AddRow();
row.Height = "30";
row.Borders.Visible = false;
```

Os nomes das constantes e a forma exata de atribuição das medidas são reconstruídos. A biblioteca utiliza Unit; também é possível expressar explicitamente as medidas com Unit.FromPoint.

O código não deve ser inserido depois da linha vazia, pois esta deve permanecer no final de cada tabela.

Nenhuma compilação independente foi executada para este material.

## 11. Estrutura de cada tabela após a aula

```text
          195 pt          80 pt       120 pt      120 pt
       +--------------------------------------+-----------+
Row 0  | Título da despesa (MergeRight = 2)    | Valor     |
       +------------------+----------+--------+-----------+
Row 1  | Data por extenso | Hora     | Pendente | -25,50 € |
       +------------------+----------+--------+-----------+
Row 2  | Linha vazia de separação — 30 pt                 |
       +--------------------------------------------------+
```

O desenho é conceitual e utiliza valor ilustrativo. A linha vazia não precisa ter suas células mescladas para cumprir a função de espaçamento.

A mesclagem configurada na Row 0 não se propaga automaticamente para a Row 1. A segunda linha continua utilizando quatro células independentes.

A expressão segunda linha refere-se à segunda linha de conteúdo. Com a separação, cada tabela possui atualmente três linhas físicas.

Se a descrição for adicionada em uma futura terceira linha de conteúdo, ela deverá anteceder a linha vazia.

## 12. PaymentType e a refatoração planejada

O professor explica por que ainda não preenche a célula 2.

PaymentType é um enum do domínio. Na aula 125, o relatório Excel utilizou um método privado de conversão para devolver uma string legível.

Uma reconstrução do conceito anterior:

```csharp
private string ConvertPaymentType(PaymentType paymentType)
{
    return paymentType switch
    {
        PaymentType.Cash => "Dinheiro",
        PaymentType.CreditCard => "Cartão de crédito",
        PaymentType.DebitCard => "Cartão de débito",
        _ => string.Empty
    };
}
```

Este fragmento demonstra apenas parte da conversão da aula 125. O relatório anterior também previa transferência bancária. Consulte a implementação completa daquele material para os demais membros.

Copiar o mesmo método para o caso de uso PDF duplicaria a lógica de apresentação.

A intenção anunciada é extrair a conversão para um método de extensão do enum, que poderá ser utilizado por ambos os relatórios.

### Antecipação conceitual — não implementada

Em C#, um método de extensão permite escrever uma chamada com aparência de método de instância, embora seja declarado como método estático.

Exemplo meramente ilustrativo de assinatura:

```csharp
public static string ToDisplayText(this PaymentType paymentType)
{
    // Conversão compartilhada a ser definida.
    throw new NotImplementedException();
}
```

Esse fragmento não é o código da próxima aula. O professor ainda não define o nome, a classe, o namespace nem a implementação da extensão.

O objetivo é evitar duplicação, mantendo uma estratégia única de conversão para texto.

A localização da forma de pagamento também deve ser distinguida da conversão técnica de enum. As traduções efetivas e seus recursos ainda precisam ser definidos ou verificados.

## 13. Duplicação de código e coesão

O professor observa que Execute voltou a crescer depois das novas linhas.

Principalmente, as configurações de fonte, fundo e alinhamento da data e da hora são idênticas.

Isso cria duplicação de código e dificulta alterações futuras: ao mudar o estilo compartilhado, seria preciso localizar e modificar todos os trechos equivalentes.

A refatoração é anunciada para a próxima aula, não realizada nesta.

### Possível direção — complemento

Uma função auxiliar poderia concentrar a formatação comum de uma célula de detalhes, recebendo a célula e as configurações necessárias.

```csharp
private void ApplyDetailStyle(Cell cell)
{
    cell.Format.Font = new Font
    {
        Name = FontHelper.WORKSANS_REGULAR,
        Size = 12,
        Color = ColorHelper.Black
    };

    cell.Shading.Color = ColorHelper.GreenDark;
    cell.VerticalAlignment = VerticalAlignment.Center;
}
```

O exemplo é uma proposta didática independente. Não prevê a assinatura que será adotada no curso.

É importante não extrair abstrações que escondam diferenças significativas, como a fonte de tamanho 14 e o fundo branco do montante.

Também pode ser útil separar a construção de cada linha em métodos coesos, preservando a ordem dos elementos.

## 14. Complementos técnicos

### Formatação monetária

A interpolação simples de decimal não garante duas casas decimais para todos os valores.

Se houver necessidade de escala visual fixa:

```csharp
$"-{expense.Amount:F2} {CurrencySymbol}"
```

Para agrupamento de milhares, N2 é outra opção. Ambos dependem da cultura de formatação. O professor não adiciona esses especificadores nesta gravação.

A apresentação da moeda não realiza conversão cambial. O euro continua sendo a moeda fixa didática do relatório.

### Cultura explícita

Para testes determinísticos, pode-se fornecer um CultureInfo:

```csharp
using System.Globalization;

var culture = CultureInfo.GetCultureInfo("pt-BR");

var dateText = expense.Date.ToString("D", culture);
var timeText = expense.Date.ToString("t", culture);
```

Esse exemplo não substitui o middleware existente. Ele ilustra a possibilidade de controlar a cultura diretamente.

Os formatos de data e hora são específicos do padrão cultural. A renderização em diferentes idiomas deve ser validada, sobretudo porque a largura da coluna de data é fixa.

### Textos longos e altura das linhas

A data longa pode ocupar mais espaço em determinados idiomas. A célula de data possui largura nominal de 195 pontos e recuo de 20 pontos.

A altura pretendida de 25 pontos não garante que todas as datas caibam em uma única linha. O MigraDoc pode ajustar a altura conforme suas regras de layout.

O teste do professor confirma o cenário mostrado, mas não todas as culturas, datas ou horários.

### Referências para aprofundamento

- Formatos padrão de data e hora: https://learn.microsoft.com/dotnet/standard/base-types/standard-date-and-time-format-strings
- Formatos numéricos padrão: https://learn.microsoft.com/dotnet/standard/base-types/standard-numeric-format-strings
- Métodos de extensão: https://learn.microsoft.com/dotnet/csharp/programming-guide/classes-and-structs/extension-methods
- Tabelas MigraDoc: https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Tables.html

Os links são referências de estudo. A implementação principal é fundamentada na gravação fornecida.

## 15. Exercícios e perguntas de revisão

### Exercício 1 — Formatos de data e hora

Qual diferença existe entre D, d, t e T?

**Resposta:** D é data longa; d é data curta; t é hora curta; T é hora longa.

### Exercício 2 — Referência da linha

Ao executar row = table.AddRow(), a linha anterior é excluída?

**Resposta:** não. A variável passa a apontar para outra linha, enquanto a tabela mantém as duas.

### Exercício 3 — Alinhamento

Por que a data recebe LeftIndent de 20 pontos e a hora não?

**Resposta:** a data está alinhada à esquerda e precisa de recuo; a hora utiliza alinhamento horizontal centralizado, já definido na coluna.

### Exercício 4 — Cor

Qual hexadecimal foi confirmado para GreenDark?

**Resposta:** #D7E5E5.

### Exercício 5 — Valor

O código abaixo modifica a propriedade Amount?

```csharp
$"-{expense.Amount} {CurrencySymbol}"
```

**Resposta:** não. Ele cria uma string com sinal e símbolo monetário.

### Perguntas de revisão

1. Quais quatro informações estão previstas na segunda linha?
2. Quais três são implementadas nesta aula?
3. Qual método adiciona outra linha?
4. Qual altura é escolhida?
5. Reatribuir row modifica a primeira linha?
6. Qual propriedade contém a data e a hora?
7. Qual especificador representa Long Date?
8. Qual especificador representa Short Time?
9. Qual diferença existe entre t e T?
10. Qual fonte é usada na data e na hora?
11. Qual tamanho de fonte é escolhido para essas duas células?
12. Qual cor de fundo é utilizada?
13. Qual hexadecimal foi confirmado?
14. Qual alinhamento vertical é utilizado?
15. Por que a hora não recebe recuo esquerdo?
16. Qual índice corresponde ao valor?
17. Qual tamanho de fonte é utilizado no montante?
18. Qual fundo é escolhido para o montante?
19. Como o sinal de menos é inserido?
20. Alterar a apresentação altera o valor no banco?
21. A interpolação simples garante duas casas decimais?
22. Por que o tipo de pagamento ainda não é preenchido?
23. Qual estratégia de conversão o professor pretende compartilhar?
24. Qual problema de manutenção foi identificado?
25. Quando será necessária uma terceira linha de conteúdo?
26. Os testes de cultura e nomes longos foram realizados?
27. Qual foi o resultado dos downloads manuais?

## 16. Resumo e mapa mental

```text
                     AULA 141 — SEGUNDA LINHA
                                |
                         table.AddRow()
                          Height = 25
                                |
       +-------------+------------+-------------+------------+
       |             |            |             |            |
     Cells[0]     Cells[1]     Cells[2]      Cells[3]
       |             |            |             |
    Date:D        Date:t       PaymentType     Amount
    Regular 12    Regular 12    Pendente       Regular 14
    GreenDark     GreenDark                   White
    LeftIndent 20 Center                     Right
       |             |                          |
       +-------------+--------------------------+
                                |
                      Linha vazia de 30 pt
                                |
                         RenderDocument
                                |
                  Downloads e inspeções aprovados
                                |
                     Próxima aula: extensão do enum
                        + refatoração de estilos
```

| Etapa | Estado |
|---|---|
| Data por extenso | Implementada e testada |
| Hora curta | Implementada e testada |
| Valor com sinal e euro | Implementado e testado |
| GreenDark | #D7E5E5 confirmado |
| Tipo de pagamento | Pendente |
| Método de extensão | Anunciado |
| Refatoração | Anunciada |
| Descrição opcional | Pendente |
| Testes automatizados | Não demonstrados |

**Conclusão:** a aula 141 amplia o relatório PDF com a segunda linha de conteúdo de cada despesa. O professor utiliza DateTime.ToString para exibir data longa e hora curta, formata as células com Work Sans Regular e reutiliza os alinhamentos previamente configurados nas colunas. O montante é apresentado com sinal de menos e símbolo de euro. Três testes manuais confirmam o resultado visual. O tipo de pagamento fica pendente para evitar duplicação da conversão do Excel; a próxima aula deverá introduzir uma extensão para o enum e refatorar o código repetido. A descrição opcional permanece como etapa futura.
