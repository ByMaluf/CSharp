# Aula 140 — Relatório PDF (parte 13): primeira linha das despesas, MergeRight, Shading, Borders e LeftIndent

> **Contexto:** na aula 139, CreateExpenseTable passou a criar uma tabela por despesa, com quatro colunas de 195, 80, 120 e 120 pontos. Nesta aula, o professor preenche e formata a primeira linha de cada tabela.
>
> **Resultado:** título da despesa em uma célula mesclada, cabeçalho de valor localizado, cores de fundo, fonte Black de tamanho 14, centralização vertical, linha vazia para espaçamento e recuo de texto. O PDF é baixado e inspecionado em três etapas, e a paginação automática é observada.
>
> **Fidelidade:** transcrição de 14min42s, lida integralmente. A família transcrita como Halloway/Halloween continua identificada provavelmente como Raleway. Os nomes FontHelper.RALEWAY_BLACK, ColorHelper.RedLight/RedDark e ResourceReportGenerationMessages.Amount são reconstruídos; os nomes RedLight, RedDark, Black e White são narrados. A chave do cabeçalho é inferida da palavra valor e dos recursos anteriores. As medidas 25, 30 e 20 são explícitas. A gravação não permite confirmar se cada medida foi digitada como número ou string; os exemplos usam strings compatíveis com Unit, conforme as aulas anteriores. As correções sobre altura e mesclagem são complementos baseados na documentação oficial, não alterações feitas na gravação.

## 1. Objetivo e estado anterior

A tabela de cada despesa já possui quatro colunas, com alinhamentos Left, Center, Center e Right. O método CreateExpenseTable devolve a tabela adicionada à Section.

```csharp
foreach (var expense in expenses)
{
    var table = CreateExpenseTable(page);
}
```

Agora a primeira linha deve apresentar o título da despesa e o rótulo da coluna de valor.

| Coluna | Largura | Uso nesta aula |
|---|---:|---|
| 0 | 195 pt | Título, célula de origem da mesclagem |
| 1 | 80 pt | Incorporada à célula 0 |
| 2 | 120 pt | Incorporada à célula 0 |
| 3 | 120 pt | Rótulo localizado do valor |

A segunda linha de dados, o valor monetário individual e a descrição opcional ainda não são inseridos. O professor começa pela primeira linha para validar o estilo progressivamente.

## 2. AddRow e configuração da altura

Dentro do foreach, depois de criar a tabela:

```csharp
var row = table.AddRow();
row.Height = "25";
```

AddRow acrescenta uma linha à tabela e devolve a referência Row. As colunas já precisam estar definidas, pois determinam o conjunto de células que cada linha pode utilizar.

O professor consulta o Figma e encontra altura 25 para a primeira linha, indicando que pretende reutilizar esse valor nas próximas linhas de conteúdo.

Diferentemente de AddColumn, a chamada AddRow demonstrada não recebe a altura como argumento. A propriedade Height da linha recém-criada é configurada separadamente.

### Altura mínima versus altura fixa

**Complemento técnico:** segundo a documentação do MigraDoc, ao definir Height sem definir HeightRule, a regra padrão é AtLeast, desde que não exista outra regra herdada. Assim, 25 pontos representam uma altura mínima nesse contexto, e a linha pode crescer se o conteúdo precisar de mais espaço.

```csharp
row.Height = Unit.FromPoint(25);
row.HeightRule = RowHeightRule.AtLeast;
```

Para impor uma altura exata, a biblioteca oferece RowHeightRule.Exactly. Isso deve ser avaliado com cuidado, pois textos maiores podem ultrapassar os limites da célula. O professor não configura HeightRule nesta aula.

A atribuição de altura, portanto, não garante que todas as linhas do relatório tenham exatamente 25 pontos em qualquer cenário.

## 3. Inserir o título da despesa

A primeira célula recebe a propriedade Title da despesa atual:

```csharp
row.Cells[0].AddParagraph(expense.Title);
```

O foreach percorre a lista recuperada pelo repositório. Cada iteração cria uma nova tabela e adiciona o título do objeto correspondente.

No primeiro teste com depuração, o título observado é Mercado.

A chamada AddParagraph adiciona conteúdo textual ao modelo. Não modifica o objeto Expense nem seu valor armazenado no banco.

A coleção Cells mantém índices iniciados em zero. Neste caso, os índices existentes são 0, 1, 2 e 3.

## 4. Formatação da fonte do título

De acordo com o Figma, o título utiliza a variante Black, tamanho 14 e cor preta.

```csharp
row.Cells[0].Format.Font = new Font
{
    Name = FontHelper.RALEWAY_BLACK,
    Size = 14,
    Color = ColorHelper.Black
};
```

O inicializador configura simultaneamente as propriedades da instância Font.

| Propriedade | Responsabilidade |
|---|---|
| Name | Alias da fonte resolvida pelo FontResolver |
| Size | Tamanho tipográfico |
| Color | Cor do texto |

O nome FontHelper.RALEWAY_BLACK é reconstruído conforme as aulas anteriores. A fonte Black é uma face de peso elevado, não uma cor preta. Font.Name e Font.Color são configurações independentes.

O estilo de alinhamento horizontal à esquerda já foi definido na primeira coluna na aula 139. A célula pode herdar essa configuração, enquanto as propriedades de fonte são especificadas diretamente.

## 5. Shading.Color: cor de fundo

A primeira célula possui um fundo vermelho claro no template.

```csharp
row.Cells[0].Shading.Color = ColorHelper.RedLight;
```

Shading configura o preenchimento de fundo. É diferente de Format.Font.Color, que configura a cor dos caracteres.

| Expressão | Elemento visual |
|---|---|
| cell.Format.Font.Color | Texto |
| cell.Shading.Color | Fundo da célula |
| cell.Borders | Contorno da célula |

O ColorHelper foi apresentado na aula 139 como uma classe estática com campos static readonly Color. O professor reutiliza essa centralização em vez de repetir códigos hexadecimais.

O código hexadecimal exato de RedLight não foi narrado nesta aula. Na aula anterior apenas #DF340C foi explicitamente informado; não se deve atribuí-lo a uma constante específica sem confirmação visual.

Como complemento, Cell.Shading é apropriado para colorir a região da célula inteira, diferentemente da configuração de preenchimento de um parágrafo.

## 6. Centralização vertical

```csharp
row.Cells[0].VerticalAlignment =
    VerticalAlignment.Center;
```

O professor reutiliza a técnica da aula 137.

O alinhamento vertical organiza o texto dentro da altura disponível da célula. A centralização não muda o alinhamento horizontal da coluna.

```text
+------------------------------+
|                              |
| Mercado                      |
|                              |
+------------------------------+
```

Essa representação é conceitual. A posição final depende da altura da linha, das métricas da fonte e dos espaçamentos internos.

O enum VerticalAlignment pertence ao namespace MigraDoc.DocumentObjectModel.Tables.

## 7. MergeRight: mesclagem horizontal

A primeira coluna, isoladamente, possui 195 pontos. O título pode precisar de mais espaço.

O professor pretende mesclar as células das colunas 0, 1 e 2, preservando a coluna 3 para o rótulo de valor.

```csharp
row.Cells[0].MergeRight = 2;
```

### Como interpretar o valor 2?

MergeRight indica a quantidade de células adicionais à direita da célula de origem.

```text
Antes:

  195 pt       80 pt       120 pt       120 pt
+-----------+---------+-------------+-------------+
| Cells[0]  | Cells[1]| Cells[2]    | Cells[3]    |
+-----------+---------+-------------+-------------+

Depois de Cells[0].MergeRight = 2:

            395 pt                      120 pt
+-----------------------------------+-------------+
| Cells[0]: título                  | Cells[3]    |
+-----------------------------------+-------------+
```

São três células ocupando uma região combinada, não duas células no total.

A largura nominal combinada é 195 + 80 + 120 = 395 pontos.

### Os índices não mudam

A mesclagem é uma configuração de layout da linha. Não remove as colunas da tabela nem renumera as células restantes.

Por isso, para inserir o rótulo de valor, deve-se continuar acessando row.Cells[3], e não Cells[1].

As próximas linhas podem utilizar a grade original de quatro colunas sem repetir a mesclagem.

Como complemento, não se deve preencher as células cobertas pela mesclagem esperando que seus conteúdos sejam concatenados automaticamente. O conteúdo destinado à região mesclada deve ser inserido na célula de origem.

A biblioteca também oferece MergeDown para mesclagem vertical; esse recurso não é demonstrado na aula.

## 8. Cabeçalho localizado do valor

O professor copia as configurações pertinentes e adapta o índice para 3.

```csharp
row.Cells[3].AddParagraph(
    ResourceReportGenerationMessages.Amount);

row.Cells[3].Format.Font = new Font
{
    Name = FontHelper.RALEWAY_BLACK,
    Size = 14,
    Color = ColorHelper.White
};

row.Cells[3].Shading.Color = ColorHelper.RedDark;

row.Cells[3].VerticalAlignment =
    VerticalAlignment.Center;
```

A chave Amount é uma reconstrução consistente com o cabeçalho de valor já utilizado nos recursos do Excel. Confirme a propriedade real no código do curso.

O rótulo não é o valor monetário individual da despesa. Ele identifica a região que receberá o montante na próxima linha.

O professor utiliza a mesma variante tipográfica e tamanho do título, mas muda a cor do texto para branco e o fundo para vermelho escuro.

A coluna 3 mantém o alinhamento horizontal à direita configurado anteriormente.

### Comparação das duas regiões

| Configuração | Título (célula 0) | Rótulo (célula 3) |
|---|---|---|
| Texto | expense.Title | Recurso localizado de valor |
| Fonte | Black | Black |
| Tamanho | 14 | 14 |
| Texto | Preto | Branco |
| Fundo | RedLight | RedDark |
| VerticalAlignment | Center | Center |
| MergeRight | 2 | Sem mesclagem |

O instrutor observa o rótulo em inglês, aparentemente Amount, no PDF do teste. Menciona testar as traduções posteriormente pelo Postman. Não realiza esse teste de localização nesta aula.

## 9. Edição simultânea de índices no Visual Studio

Ao copiar várias linhas que acessam Cells[0], o professor demonstra como alterar os índices simultaneamente.

Ele posiciona o cursor próximo do índice 0, mantém Alt pressionado, clica e arrasta verticalmente para selecionar as posições correspondentes e substitui por 3. Pressiona Esc para sair da edição múltipla.

É uma técnica de seleção em bloco ou edição com múltiplos cursores, conforme a configuração do IDE.

Não é um recurso da linguagem C#. O código produzido continua utilizando indexadores comuns.

A disponibilidade dos atalhos pode depender da versão, do sistema operacional e do mapeamento de teclado.

É importante revisar a seleção antes de editar: substituir ocorrências indiscriminadamente poderia alterar uma medida, uma cor ou outro índice que deveria permanecer intacto.

## 10. Primeiro teste: preenchimento e formatação

O professor executa a API com F5 e coloca um breakpoint dentro do loop.

No depurador:

- A lista contém dez despesas.
- A primeira tabela é criada.
- A primeira linha recebe altura 25.
- O título observado é Mercado.
- A fonte, o fundo e o alinhamento são definidos.
- A mesclagem é realizada.
- O rótulo de valor é inserido na célula 3.

Após continuar a execução, o arquivo é baixado pelo Swagger e aberto.

O resultado confirma a primeira linha preenchida e formatada. Porém, as tabelas aparecem juntas, sem o espaçamento desejado.

O professor não registra um novo tamanho em bytes do PDF, nem fornece os títulos das demais despesas.

## 11. Linha vazia para separar tabelas

No Figma, a distância desejada entre blocos de despesas é 30 unidades.

O professor escolhe acrescentar uma linha vazia no final da tabela:

```csharp
row = table.AddRow();

row.Height = "30";

row.Borders.Visible = false;
```

O método AddRow cria outra instância Row. O professor reutiliza a variável row para guardar a nova referência.

A linha anterior não é substituída ou excluída da tabela.

```text
Antes da reatribuição:
row ---> primeira linha (título e valor)

Depois da reatribuição:
row ---> nova linha vazia

A tabela continua contendo ambas as linhas.
```

### Borders.Visible

A atribuição false indica que as bordas da linha de espaçamento não devem ser exibidas. A intenção é que ela seja percebida apenas como espaço vazio.

A linha continua existindo no modelo do documento e participa do layout e da paginação.

Em configurações mais complexas, bordas explicitamente definidas em células e regras de herança podem influenciar o resultado. A aula não define essas bordas adicionais.

### Altura da linha vazia

O valor 30 é interpretado em pontos quando não há outra unidade. Não se deve confundir a medida de layout com pixels do Figma.

A mesma ressalva sobre HeightRule vale para esta linha: Height sem Exactly não significa necessariamente altura rígida em todos os cenários.

Na implementação futura, as linhas de dados e descrição deverão ficar antes da linha de separação para preservar sua função.

## 12. Segundo teste: espaçamento e paginação

Após adicionar a linha vazia, o professor volta a executar a API e baixa o PDF.

O espaçamento entre as tabelas fica visivelmente adequado.

O professor também observa uma quebra de página automática: o conteúdo não cabe todo na página inicial, e o MigraDoc passa parte dele para outra página.

Essa é a primeira confirmação prática, nesta gravação, da explicação sobre paginação automática dada na aula 133.

A quantidade exata de páginas não é informada além da observação de que uma nova página foi criada.

Como complemento, uma linha vazia também consome espaço. Em relatórios longos, é importante avaliar se ela pode cair isoladamente em outra página. O teste não demonstra esse problema.

Ainda existe um detalhe visual a corrigir: o título está próximo demais da borda esquerda da região colorida.

## 13. LeftIndent: recuo do texto

O professor consulta o Figma e identifica uma distância pretendida de 20 unidades à esquerda do título.

Ajusta então a formatação da célula de índice 0:

```csharp
row.Cells[0].Format.LeftIndent = "20";
```

Essa instrução precisa ser aplicada enquanto row se refere à primeira linha, antes de reutilizá-la para a linha vazia.

LeftIndent adiciona recuo esquerdo aos parágrafos que herdam a configuração da célula.

```text
Sem recuo:
|Mercado                          |

Com recuo:
|    Mercado                      |
```

O recuo não é um deslocamento da tabela inteira e não altera a largura das colunas.

### Diferença entre margem, padding e recuo

| Conceito | Aplicação |
|---|---|
| PageSetup.LeftMargin | Margem da região de conteúdo da página |
| Table.Rows.LeftIndent | Posicionamento horizontal da tabela |
| LeftPadding | Espaço interno da célula/coluna, conforme a API |
| Cell.Format.LeftIndent | Recuo do texto herdado pelo parágrafo |
| FirstLineIndent | Recuo específico da primeira linha de um parágrafo |

A aula utiliza Cell.Format.LeftIndent, não uma alteração na margem A4, nem uma configuração de padding.

O espaço aparente entre o texto e a borda pode incluir o padding já existente na tabela. Por isso, a medida de recuo não constitui uma medição exata de toda a distância visual.

No terceiro teste, o professor solicita maio de 2024 (202405 na transcrição), baixa e abre o novo PDF e aprova o resultado.

## 14. Código consolidado da aula

Reconstrução do trecho dentro de Execute, depois da identificação e do resumo:

```csharp
foreach (var expense in expenses)
{
    var table = CreateExpenseTable(page);

    var row = table.AddRow();
    row.Height = "25";

    row.Cells[0].AddParagraph(expense.Title);

    row.Cells[0].Format.Font = new Font
    {
        Name = FontHelper.RALEWAY_BLACK,
        Size = 14,
        Color = ColorHelper.Black
    };

    row.Cells[0].Shading.Color = ColorHelper.RedLight;

    row.Cells[0].VerticalAlignment =
        VerticalAlignment.Center;

    row.Cells[0].MergeRight = 2;
    row.Cells[0].Format.LeftIndent = "20";

    row.Cells[3].AddParagraph(
        ResourceReportGenerationMessages.Amount);

    row.Cells[3].Format.Font = new Font
    {
        Name = FontHelper.RALEWAY_BLACK,
        Size = 14,
        Color = ColorHelper.White
    };

    row.Cells[3].Shading.Color = ColorHelper.RedDark;

    row.Cells[3].VerticalAlignment =
        VerticalAlignment.Center;

    // As futuras linhas de conteúdo entram antes daqui.

    row = table.AddRow();
    row.Height = "30";
    row.Borders.Visible = false;
}

return RenderDocument(document);
```

Os namespaces de MigraDoc.DocumentObjectModel e MigraDoc.DocumentObjectModel.Tables já são utilizados pelo projeto.

O código preserva a criação de tabela por despesa e as configurações visuais narradas. A posição exata das atribuições e os identificadores internos são reconstruídos. Nenhuma compilação independente foi executada.

### Alternativa de legibilidade — complemento

Para evitar repetir row.Cells[0], seria possível armazenar sua referência:

```csharp
var titleCell = row.Cells[0];

titleCell.AddParagraph(expense.Title);
titleCell.MergeRight = 2;
titleCell.Format.LeftIndent = Unit.FromPoint(20);
```

Esse fragmento ilustra a mesma técnica de referências utilizada em AddColumn nas aulas anteriores. Não substitui a implementação completa nem representa uma refatoração realizada pelo professor.

## 15. Estado do relatório e testes

| Etapa | Resultado |
|---|---|
| Quatro colunas por despesa | Implementado na aula anterior |
| Primeira linha de conteúdo | Implementada |
| Título da despesa | Inserido |
| Rótulo localizado do valor | Inserido |
| Fontes e cores | Configuradas |
| MergeRight | Implementado |
| Recuo esquerdo | Implementado |
| Linha vazia de 30 pontos | Implementada |
| Download pelo Swagger | Bem-sucedido |
| Paginação automática | Observada |
| Segunda linha com dados | Pendente |
| Descrição opcional | Pendente |
| Traduções pelo Postman | Apenas anunciadas |
| Testes automatizados | Não demonstrados |

A expressão primeira linha significa a primeira linha de conteúdo. Fisicamente, cada tabela já contém outra linha, vazia, destinada ao espaçamento.

O professor anuncia que a próxima aula implementará a segunda linha de conteúdo.

O teste manual confirma o cenário apresentado, mas não comprova que nomes muito extensos, culturas diferentes e todas as quantidades de despesas sejam exibidos corretamente.

## 16. Complementos técnicos e referências

### Unidades explícitas

O MigraDoc utiliza Unit para medidas. Para comunicar a intenção sem depender da conversão implícita, pode-se utilizar:

```csharp
row.Height = Unit.FromPoint(25);
row.Cells[0].Format.LeftIndent = Unit.FromPoint(20);
```

Na linha de separação, a altura correspondente é Unit.FromPoint(30).

### Coesão e refatoração futura

O foreach agora volta a concentrar detalhes de layout. Em uma etapa posterior, pode ser útil extrair um método para preencher a primeira linha de cada despesa. A aula não realiza essa extração.

### Paginação de blocos

Em uma tabela com várias linhas por despesa, pode ser desejável manter linhas relacionadas juntas durante a paginação. O MigraDoc oferece Row.KeepWith para configurar agrupamentos de linhas. É uma alternativa a investigar em futuras etapas, não uma solução aplicada nesta aula.

### Referências consultadas

- Tabelas, altura e mesclagem: https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Tables.html
- Preenchimento e Shading: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/ShadingAndFillFormat.html
- Bordas: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/BordersAndLineFormat.html
- Formatação e recuos de parágrafos: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/Paragraph.html

A documentação complementa o material da gravação. O pacote utilizado pelo professor é PDFsharp-MigraDoc 6.1.0-preview-3; diferenças entre versões devem ser verificadas no projeto instalado.

## 17. Exercícios e perguntas de revisão

### Exercício 1 — Mesclagem

Uma tabela possui quatro colunas. O que acontece com row.Cells[0].MergeRight = 2?

**Resposta:** a primeira célula passa a abranger também as duas células seguintes, ocupando as colunas 0, 1 e 2. A última célula continua acessível pelo índice 3.

### Exercício 2 — Altura

Qual a diferença entre configurar Height = 25 e exigir RowHeightRule.Exactly?

**Resposta:** quando nenhuma outra regra é definida ou herdada, Height utiliza AtLeast e pode crescer com o conteúdo. Exactly exige uma altura fixa, com risco de conteúdo ultrapassar a região.

### Exercício 3 — Cores

Qual a diferença entre Format.Font.Color e Shading.Color?

**Resposta:** a primeira determina a cor do texto; a segunda, a cor de fundo da célula.

### Exercício 4 — Referência reutilizada

Depois de row = table.AddRow(), a primeira linha deixa de existir?

**Resposta:** não. A variável passa a referenciar outra instância, mas ambas continuam pertencendo à tabela.

### Exercício 5 — Recuo

Como acrescentar 20 pontos de recuo esquerdo ao texto da primeira célula?

```csharp
row.Cells[0].Format.LeftIndent = Unit.FromPoint(20);
```

### Perguntas de revisão

1. Qual é a finalidade da primeira linha de conteúdo?
2. Qual método cria a linha?
3. Por que as colunas devem ser criadas primeiro?
4. Qual altura é escolhida?
5. Height implica altura exata?
6. Como acessar o título da despesa atual?
7. Qual variante e tamanho de fonte são usados?
8. Qual propriedade configura a cor dos caracteres?
9. Qual propriedade configura o fundo?
10. Quais cores são usadas no título e no rótulo?
11. Qual alinhamento vertical é escolhido?
12. O que MergeRight representa?
13. Quantas células são abrangidas por MergeRight = 2?
14. Qual a largura nominal da região mesclada?
15. O índice 3 muda após a mesclagem?
16. Por que utilizar um recurso localizado no cabeçalho?
17. Qual técnica do Visual Studio altera vários índices simultaneamente?
18. Quantas despesas foram recuperadas no primeiro teste?
19. Qual título foi observado?
20. Qual problema visual apareceu inicialmente?
21. Qual estratégia cria espaço entre tabelas?
22. Qual altura é utilizada para a linha vazia?
23. Qual a função de Borders.Visible = false?
24. Reutilizar uma variável Row exclui a linha anterior?
25. Qual propriedade cria recuo esquerdo do título?
26. Qual valor de recuo é escolhido?
27. A paginação automática foi observada?
28. Os valores individuais já foram preenchidos?
29. As traduções foram testadas pelo Postman?
30. Qual a próxima etapa?

## 18. Resumo e mapa mental

```text
                    AULA 140 — PRIMEIRA LINHA
                                |
                       foreach (expense)
                                |
                     CreateExpenseTable(page)
                                |
                         table.AddRow()
                          Height = 25
                                |
             +------------------+------------------+
             |                                     |
          Cells[0]                             Cells[3]
             |                                     |
        expense.Title                        Rótulo localizado
        Black / 14                           Black / 14
        Texto preto                          Texto branco
        Fundo RedLight                       Fundo RedDark
        Vertical Center                      Vertical Center
        MergeRight = 2                       Índice 3 mantido
        LeftIndent = 20
             |                                     |
             +------------------+------------------+
                                |
                  Nova linha vazia: Height = 30
                      Borders.Visible = false
                                |
                      RenderDocument(document)
                                |
                   Download e paginação observados
                                |
                    Próxima aula: segunda linha
```

**Conclusão:** a aula 140 preenche a primeira linha de conteúdo de cada despesa, combinando as três primeiras células para o título e preservando a quarta para o cabeçalho do valor. São aplicados fonte, cores, alinhamento vertical e recuo. Uma linha vazia sem bordas cria o espaçamento entre tabelas. Os testes manuais confirmam a geração, a mesclagem, o espaçamento e a paginação automática no cenário apresentado. As próximas etapas preencherão os dados individuais e a descrição opcional. As cores não informadas, os identificadores reconstruídos e a semântica de altura mínima permanecem explicitamente distinguidos da narração.
