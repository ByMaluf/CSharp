# Aula 137 — Relatório PDF (parte 10): largura de colunas, Unit, alinhamento vertical e espaçamento

> **Continuação da aula 136:** a identificação visual do usuário já foi adicionada ao relatório por meio de uma tabela com duas colunas e uma linha. A imagem fica na primeira célula e a saudação na segunda. O PDF foi gerado, mas o texto ficou espremido e faltou espaço entre a identificação e o resumo financeiro.
>
> **Objetivo:** corrigir a largura da segunda coluna, centralizar verticalmente a saudação e configurar os espaçamentos antes e depois do parágrafo que contém o total das despesas.
>
> **Resultado:** o professor realiza três ciclos de alteração, execução da API, download e inspeção visual. Considera o resultado alinhado ao template do Figma.
>
> **Fidelidade:** os exemplos foram reconstruídos a partir da transcrição de 7min09s. O código narrado utiliza strings com os valores 300 e 40. Os identificadores de fontes e recursos seguem as reconstruções das aulas anteriores; Raleway permanece a identificação provável da família transcrita foneticamente no curso. O caminho da imagem é fictício. Os esclarecimentos sobre unidades e largura padrão das colunas foram verificados na documentação oficial do MigraDoc 6.1.0 e são separados da explicação original. A versão histórica instalada é 6.1.0-preview-3. Não houve compilação independente do código.

## Índice

1. Recapitulação e problemas do layout
2. Largura da segunda coluna
3. Unit: pontos, centímetros e pixels
4. Alinhamento vertical
5. SpaceBefore e SpaceAfter
6. Relação entre espaçamento, margens e padding
7. Código consolidado
8. Testes incrementais pelo Swagger
9. Área útil e dimensionamento da tabela
10. Refatoração e Clean Code
11. Imagem incorporada: próxima etapa
12. Complementos técnicos e boas práticas
13. Exercícios e perguntas de revisão
14. Resumo e mapa mental

---

## 1. Recapitulação e problemas do layout

O módulo de PDF já dispõe de:

| Aula | Etapa |
|---|---|
| 128 | Endpoint PDF, caso de uso e FromQuery |
| 129 | Fontes e recursos incorporados |
| 130 | PDFsharp-MigraDoc e IFontResolver |
| 131 | GetFont e leitura de arquivos incorporados |
| 132 | Document, metadados e estilo Normal |
| 133 | Section, formato A4 e margens |
| 134 | Parágrafo, string.Format e LINQ Sum |
| 135 | Renderização e primeiro download |
| 136 | Tabela com foto de perfil e saudação |
| 137 | Larguras, alinhamento e espaçamento |

A estrutura visual desenvolvida até aqui pode ser representada assim:

```text
Section
  |
  +-- Table
  |     +-- Row
  |           +-- Cells[0]: imagem
  |           +-- Cells[1]: saudação
  |
  +-- Paragraph
        +-- título localizado do total gasto
        +-- quebra de linha
        +-- valor total
```

Na abertura do PDF da aula anterior, o professor observa que a saudação ocupa uma região estreita, fazendo com que o texto fique espremido.

Também observa falta de distância vertical entre a identificação e o resumo.

Nesta aula, ele ajusta primeiro a largura, depois o alinhamento vertical e, por fim, o espaçamento.

A estrutura básica é preservada. Não são adicionados novos dados, novas tabelas de despesas, relacionamentos de usuários ou alterações de persistência.

## 2. Largura da segunda coluna

Na aula 136, as colunas eram criadas sem largura explícita:

```csharp
var table = page.AddTable();

table.AddColumn();
table.AddColumn();

var row = table.AddRow();
```

O professor explica que a segunda coluna ficou estreita e decide informar uma largura de 300 para ela.

```csharp
var table = page.AddTable();

table.AddColumn();
table.AddColumn("300");

var row = table.AddRow();
```

A primeira coluna permanece sem medida explícita. A segunda recebe a largura personalizada.

O argumento é interpretado como Unit, por meio da conversão da string para o tipo de medida utilizado pela biblioteca.

### Resultado esperado

A segunda célula passa a ter maior espaço horizontal para acomodar o nome.

```text
Antes:
+----------+----------+
|   foto   | Hey ...  |
|          | nome ... |
+----------+----------+

Depois:
+----------+-----------------------------------+
|   foto   | Hey Wellison Arley                 |
+----------+-----------------------------------+
```

O desenho é ilustrativo e não reproduz uma captura do PDF.

### Correção técnica: largura padrão não é AutoFit

O professor atribui o comportamento inicial a uma suposta escolha automática da menor largura possível. Também relaciona a primeira coluna aos 62 pixels de largura da imagem.

A documentação oficial de tabelas do MigraDoc 6.1.0 descreve um comportamento diferente:

- As colunas possuem largura fixa.
- A largura pode ser definida individualmente em AddColumn.
- Quando não informada, pode ser herdada da configuração de largura da coleção de colunas.
- Na ausência de uma largura definida ou herdada, utiliza-se a largura padrão de 2,5 cm.
- A altura das linhas, por outro lado, normalmente depende do conteúdo.

Portanto, a imagem de 62 × 62 pixels não estabelece automaticamente a largura da coluna em 62 unidades.

O teste demonstra que aumentar a largura da segunda coluna resolveu o problema visual de texto espremido. Ele não mede as larguras iniciais e não comprova um algoritmo de ajuste automático.

Referência: https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Tables.html

## 3. Unit: pontos, centímetros e pixels

O professor explica que utiliza uma string para permitir expressar medidas com unidades, como centímetros.

A decisão de utilizar "300" é preservada no código.

A unidade atribuída ao número precisa, entretanto, ser esclarecida.

A documentação oficial do MigraDoc 6.1.0 informa que uma string sem abreviação de unidade é interpretada em pontos tipográficos.

```csharp
table.AddColumn("300");
```

Isso representa 300 pontos, e não 300 pixels.

### Formas de especificar unidades

```csharp
table.AddColumn("300pt");
table.AddColumn("10cm");
table.AddColumn(Unit.FromPoint(300));
```

As três instruções são exemplos independentes, não chamadas que devam ser adicionadas juntas à tabela original.

A primeira e a terceira representam a mesma largura. A segunda representa uma largura diferente, expressa em centímetros.

### Conversão física

Um ponto tipográfico corresponde a 1/72 de polegada.

Uma polegada corresponde a 25,4 mm.

| Medida | Equivalência aproximada |
|---|---|
| 1 pt | 0,3528 mm |
| 40 pt | 14,11 mm |
| 80 pt | 28,22 mm |
| 300 pt | 105,83 mm |
| 2,5 cm | 70,87 pt |

### Diferença entre unidades de layout e pixels

| Unidade | Significado |
|---|---|
| pt | Unidade tipográfica e física utilizada no layout PDF |
| cm | Unidade física de comprimento |
| mm | Unidade física de comprimento |
| px | Unidade associada à representação raster ou a um sistema de coordenadas de interface |

O template do Figma utiliza dimensões aproximadas de 595 × 842, escolhidas na aula 133 para reproduzir as proporções de A4.

Utilizar os mesmos valores numéricos em pontos no MigraDoc é uma estratégia de reprodução do layout, mas não significa que pixels e pontos sejam universalmente equivalentes.

A imagem de 62 × 62 pixels tem dimensões de origem em pixels. Seu tamanho físico de renderização depende das propriedades da imagem, da resolução e do mecanismo de layout.

Referência oficial: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/Unit.html

## 4. Alinhamento vertical

Após configurar a largura da segunda coluna, o professor executa a API e abre o novo arquivo PDF.

O nome já possui espaço suficiente, mas está alinhado à parte superior da célula.

Para melhorar a apresentação, o instrutor acrescenta:

```csharp
row.Cells[1].VerticalAlignment =
    VerticalAlignment.Center;
```

O enum VerticalAlignment pertence ao namespace MigraDoc.DocumentObjectModel.Tables.

```csharp
using MigraDoc.DocumentObjectModel.Tables;
```

Cells[1] identifica a segunda célula, pois a indexação começa em zero.

### Valores do enum

| Valor | Posicionamento vertical |
|---|---|
| VerticalAlignment.Top | Parte superior |
| VerticalAlignment.Center | Centro vertical |
| VerticalAlignment.Bottom | Parte inferior |

A escolha do professor é Center.

### Comparação conceitual

```text
Top
+-----------------------+
| Hey Wellison Arley    |
|                       |
|                       |
+-----------------------+

Center
+-----------------------+
|                       |
| Hey Wellison Arley    |
|                       |
+-----------------------+

Bottom
+-----------------------+
|                       |
|                       |
| Hey Wellison Arley    |
+-----------------------+
```

A centralização vertical utiliza a região disponível da célula e não representa uma mudança na posição horizontal do texto.

### Alinhamento vertical versus horizontal

```csharp
row.Cells[1].VerticalAlignment =
    VerticalAlignment.Center;
```

Essa instrução configura o eixo vertical.

Já uma configuração como:

```csharp
row.Cells[1].Format.Alignment =
    ParagraphAlignment.Center;
```

controlaria o alinhamento horizontal dos parágrafos que herdassem essa configuração.

A segunda instrução é somente um exemplo complementar. A aula não centraliza horizontalmente o nome.

O professor realiza outro download e confirma que o texto ficou centralizado verticalmente.

## 5. SpaceBefore e SpaceAfter

O professor retorna ao Figma para consultar a distância entre o bloco de identificação e o resumo financeiro.

Utilizando Alt para inspecionar os espaçamentos, identifica o valor 40 antes do resumo e 40 depois dele.

O resumo foi construído em um único Paragraph, contendo dois trechos de texto separados por AddLineBreak.

```csharp
var paragraph = page.AddParagraph();
```

O professor configura a formatação desse parágrafo:

```csharp
paragraph.Format.SpaceBefore = "40";
paragraph.Format.SpaceAfter = "40";
```

As propriedades SpaceBefore e SpaceAfter são do tipo Unit.

Como as strings não indicam unidade explicitamente, correspondem a 40 pontos cada, conforme a documentação da biblioteca.

### SpaceBefore

Controla o espaço anterior ao parágrafo.

No layout atual, o parágrafo aparece depois da tabela de identificação. O professor utiliza essa propriedade para afastar o resumo da foto e da saudação.

### SpaceAfter

Controla o espaço posterior ao parágrafo.

Essa configuração prepara a distância desejada para os próximos elementos do relatório, que ainda serão inseridos.

### Representação do layout pretendido

```text
+-----------------------------------------+
| [foto]   Hey Wellison Arley             |
+-----------------------------------------+

               40 pt

Total gasto em maio de 2024
1456,30 €

               40 pt

[Detalhes das despesas — próxima etapa]
```

O valor de 1456,30 é o observado na aula 135 e serve apenas como referência ilustrativa. A aula 137 não volta a inspecionar a soma nem a quantidade de registros.

### Precisão sobre a paginação e os espaçamentos

SpaceBefore e SpaceAfter não funcionam necessariamente como duas distâncias que sempre se somam.

A documentação oficial descreve que, entre dois parágrafos consecutivos na mesma página, prevalece o maior valor entre SpaceAfter do primeiro e SpaceBefore do segundo.

Também existem regras específicas nos limites das páginas, como a desconsideração de SpaceBefore para o primeiro parágrafo de uma página.

Essas regras são complementos importantes para quando o relatório crescer.

Nesta aula, o professor confirma visualmente o espaço antes do resumo. O espaço posterior é configurado, mas ainda não existe a tabela de detalhes para validar completamente a distância até ela.

Referência: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/Paragraph.html

## 6. Relação entre espaçamento, margens e padding

O projeto já configurou margens de página na aula 133.

Agora utiliza espaçamentos de parágrafo.

São conceitos distintos:

| Configuração | Aplicação |
|---|---|
| PageSetup.LeftMargin | Limite lateral da região de conteúdo |
| PageSetup.TopMargin | Limite superior da região de conteúdo |
| Column.Width | Largura da coluna |
| Cell.VerticalAlignment | Posição vertical do conteúdo da célula |
| SpaceBefore | Espaço anterior ao parágrafo |
| SpaceAfter | Espaço posterior ao parágrafo |
| Padding | Espaço interno de uma região, quando suportado pela estrutura |

A aula não modifica as margens A4 e não define padding adicional para as células.

O objetivo de SpaceBefore não é deslocar todo o documento, mas criar distância entre elementos específicos do fluxo de conteúdo.

## 7. Código consolidado

Reconstrução da etapa atual do caso de uso:

```csharp
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;

// Dentro do caso de uso PDF:
private const string CurrencySymbol = "€";

public async Task<byte[]> Execute(DateOnly month)
{
    var expenses = await _repository.FilterByMonth(month);

    if (expenses.Count == 0)
        return [];

    var document = CreateDocument(month);
    var page = CreatePage(document);

    // Identificação do usuário.
    var table = page.AddTable();

    table.AddColumn();
    table.AddColumn("300");

    var row = table.AddRow();

    // Caminho fictício: substituir pelo caminho utilizado no curso.
    row.Cells[0].AddImage(@"C:\Exemplo\perfil.png");

    row.Cells[1].AddParagraph("Hey Wellison Arley");

    row.Cells[1].Format.Font = new Font
    {
        Name = FontHelper.RALEWAY_BLACK,
        Size = 16
    };

    row.Cells[1].VerticalAlignment =
        VerticalAlignment.Center;

    // Resumo financeiro.
    var paragraph = page.AddParagraph();

    paragraph.Format.SpaceBefore = "40";
    paragraph.Format.SpaceAfter = "40";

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

    return RenderDocument(document);
}
```

O código reúne o conteúdo já construído nas aulas anteriores e as três alterações desta gravação.

O posicionamento exato das atribuições dentro do método é reconstruído didaticamente. Os métodos auxiliares CreateDocument, CreatePage e RenderDocument continuam como nas aulas 132, 133 e 135.

A saudação segue o texto transcrito na aula 136. Não há autenticação ou obtenção real da identidade do usuário.

### Alterações desta aula isoladamente

```csharp
table.AddColumn("300");

row.Cells[1].VerticalAlignment =
    VerticalAlignment.Center;

paragraph.Format.SpaceBefore = "40";
paragraph.Format.SpaceAfter = "40";
```

## 8. Testes incrementais pelo Swagger

O professor não altera todos os aspectos de uma vez.

Ele executa o sistema após cada conjunto de mudanças, baixa o resultado e verifica o efeito visual.

### Primeiro teste: largura

- Configura 300 para a segunda coluna.
- Executa a API.
- Envia 2024-05 pelo Swagger.
- Baixa e abre o PDF.
- Confirma que o nome já não está espremido.
- Identifica que o alinhamento permanece no topo.

### Segundo teste: centralização vertical

- Acrescenta VerticalAlignment.Center na segunda célula.
- Executa novamente a API.
- Envia 2024-05.
- Baixa e abre o PDF.
- Confirma que a saudação está alinhada no centro vertical.
- Identifica que ainda é necessário separar a identificação do resumo.

### Terceiro teste: espaçamento

- Acrescenta SpaceBefore e SpaceAfter com valor 40.
- Executa novamente a API.
- Envia 2024-05.
- Baixa e abre o PDF.
- Considera os espaçamentos e o layout atual adequados ao template.

### Resultados observados

| Verificação | Resultado |
|---|---|
| Período | Maio de 2024 |
| Largura da segunda coluna | Ajuste aprovado visualmente |
| Alinhamento vertical | Aprovado |
| Espaço antes do resumo | Aprovado |
| Espaço depois do resumo | Configurado; próximo bloco ainda ausente |
| Geração e download | Funcionaram nos três ciclos |
| Testes automatizados | Não demonstrados |
| Novo tamanho do PDF | Não informado |
| Refatoração | Anunciada para a próxima aula |

As execuções são testes manuais feitos pelo professor. Não constituem evidência de que todos os cenários de layout, paginação ou concorrência foram validados.

## 9. Área útil e dimensionamento da tabela

**Complemento técnico.**

A página A4 configurada na aula 133 possui largura aproximada de 595,28 pontos.

Com duas margens laterais de 40 pontos, a região nominal de conteúdo possui aproximadamente 515,28 pontos de largura.

Considerando a largura padrão de 2,5 cm para a primeira coluna e 300 pontos para a segunda, a soma nominal das colunas seria aproximadamente:

```text
Primeira coluna: 70,87 pt
Segunda coluna: 300,00 pt
Total:          370,87 pt
```

Esse cálculo é uma estimativa fundamentada nas configurações documentadas, não uma medição do PDF produzido pelo professor.

A posição efetiva da tabela, o padding, os recuos e outros aspectos do layout precisam ser considerados.

O dimensionamento de colunas pode ser mais explícito em um relatório com textos longos ou culturas diferentes.

```csharp
table.AddColumn(Unit.FromCentimeter(2.5));
table.AddColumn(Unit.FromPoint(300));
```

Esse exemplo torna a largura de ambas as colunas explícita, mas não foi a forma adotada pelo professor.

Uma saudação muito longa ainda pode ocupar várias linhas, mesmo com largura de 300 pontos.

O teste atual valida o texto utilizado na gravação, não todos os nomes possíveis.

## 10. Refatoração e Clean Code

Ao concluir os ajustes, o professor observa que Execute está ficando cada vez maior.

O método reúne atualmente:

- Consulta de despesas.
- Verificação de ausência de registros.
- Criação do documento.
- Criação da seção.
- Construção da tabela de identificação.
- Inserção da foto e da saudação.
- Construção e formatação do resumo.
- Cálculo do total.
- Renderização.

O instrutor recomenda a leitura de Clean Code e anuncia que vai separar as operações em métodos menores com nomes significativos.

**A refatoração não é realizada nesta gravação.**

### Motivação

Um método longo pode dificultar a identificação das diferentes etapas do fluxo.

Extrair blocos coesos para métodos auxiliares pode permitir que Execute descreva a operação em nível mais alto, enquanto os detalhes permanecem em funções específicas.

Como exemplo complementar de direção possível:

```csharp
var document = CreateDocument(month);
var page = CreatePage(document);

// Nomes ilustrativos, não implementados nesta aula:
AddUserIdentification(page);
AddExpensesSummary(page, month, expenses);

return RenderDocument(document);
```

Os nomes AddUserIdentification e AddExpensesSummary são propostas didáticas. Não representam os nomes que o professor necessariamente utilizará na próxima aula.

Métodos menores não são um objetivo isolado: as extrações devem manter coesão, reduzir complexidade desnecessária e expressar responsabilidades claras.

Não existe uma quantidade universal de linhas que garanta qualidade de código.

## 11. Imagem incorporada: próxima etapa

A foto atual depende de um caminho físico fixo.

O professor apresenta outra hipótese: e se a imagem fosse o logotipo da empresa ou do projeto?

Nesse caso, poderia fazer sentido incorporar o arquivo da imagem ao assembly, assim como ocorreu com os arquivos de fonte.

O instrutor anuncia que ensinará a sintaxe para recuperar essa imagem de dentro do projeto.

### Relação com as aulas anteriores

| Recurso | Estratégia discutida |
|---|---|
| Fontes TTF | Embedded Resource e GetManifestResourceStream |
| Foto de perfil atual | Caminho físico local |
| Logotipo fixo | Possibilidade de recurso incorporado, ainda não implementada |

A aula 136 já apresentou, como complemento documentado, o mecanismo de imagens sem arquivo físico com prefixo base64: do MigraDoc.

Nesta aula, o professor não demonstra leitura do recurso, conversão Base64 ou alteração de Build Action para uma imagem.

Não se deve confundir a intenção anunciada com código já concluído.

## 12. Complementos técnicos e boas práticas

### 12.1 Unidades explícitas

A mesma intenção das strings pode ser expressa por Unit.FromPoint:

```csharp
table.AddColumn(Unit.FromPoint(300));

paragraph.Format.SpaceBefore = Unit.FromPoint(40);
paragraph.Format.SpaceAfter = Unit.FromPoint(40);
```

Essa variante facilita reconhecer a unidade ao ler o código. Não corresponde a uma alteração efetuada na gravação.

### 12.2 Constantes para medidas reutilizáveis

Uma aplicação pode centralizar medidas que representem um padrão visual compartilhado.

```csharp
private const int UserNameColumnWidth = 300;
private const int SummarySpacing = 40;
```

A decisão de extrair constantes depende do significado e da reutilização dos valores.

A aula 126 já havia introduzido const para o símbolo monetário. Nesta aula, os valores 300 e 40 são atribuídos diretamente.

### 12.3 Testes de layout

Para evoluir o relatório, seria útil verificar nomes extensos, idiomas diferentes, variações de imagem, totais com muitos dígitos e relatórios com várias páginas.

Também será necessário observar a distância entre o resumo e a futura tabela de despesas.

Nenhum desses testes adicionais foi executado durante a aula.

### 12.4 Versão da biblioteca

As correções sobre Unit, larguras padrão e espaçamento foram fundamentadas na documentação do MigraDoc 6.1.0.

O pacote utilizado no curso é uma prévia dessa versão, PDFsharp-MigraDoc 6.1.0-preview-3.

A documentação é referência para os conceitos. Eventuais diferenças da prévia devem ser verificadas no projeto instalado.

### Referências oficiais consultadas

- Tabelas e largura de colunas: https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Tables.html
- Unidades: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/Unit.html
- Formatação de parágrafos: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/Paragraph.html

## 13. Exercícios e perguntas de revisão

### Exercício 1 — definir a largura

Qual instrução modifica a segunda coluna?

```csharp
table.AddColumn();
table.AddColumn("300");
```

### Exercício 2 — interpretar a unidade

O que significa "300" em um parâmetro Unit do MigraDoc?

**Resposta:** 300 pontos tipográficos quando nenhuma unidade é informada, conforme a documentação 6.1.0.

### Exercício 3 — centralizar verticalmente

```csharp
row.Cells[1].VerticalAlignment =
    VerticalAlignment.Center;
```

Explique por que isso não equivale a centralizar horizontalmente o texto.

### Exercício 4 — configurar espaçamento

```csharp
paragraph.Format.SpaceBefore = "40";
paragraph.Format.SpaceAfter = "40";
```

A primeira propriedade configura o espaço anterior ao parágrafo; a segunda configura o posterior.

### Exercício 5 — tornar as unidades explícitas

Reescreva as medidas com Unit.FromPoint.

```csharp
table.AddColumn(Unit.FromPoint(300));
paragraph.Format.SpaceBefore = Unit.FromPoint(40);
paragraph.Format.SpaceAfter = Unit.FromPoint(40);
```

### Exercício 6 — analisar a refatoração

Identifique dois blocos coesos em Execute que poderiam ser extraídos para métodos auxiliares.

**Resposta possível:** construção da identificação e construção do resumo financeiro. A refatoração efetiva ficará para a próxima aula.

### Perguntas de revisão

1. Quais problemas visuais foram observados na aula 136?
2. Qual coluna recebe uma largura personalizada?
3. Qual valor o professor informa?
4. Qual é o tipo de medida utilizado pela API?
5. Uma string sem unidade representa pixels?
6. Qual é a largura padrão documentada quando nenhuma largura é definida ou herdada?
7. A imagem de 62 × 62 pixels determina automaticamente a largura da primeira coluna?
8. Qual diferença existe entre largura de coluna e altura de linha?
9. Qual célula recebe a saudação?
10. Qual propriedade permite centralizá-la verticalmente?
11. Quais valores existem no enum VerticalAlignment?
12. Qual a diferença entre alinhamento vertical e horizontal?
13. Qual propriedade cria espaço antes do parágrafo?
14. Qual propriedade cria espaço depois dele?
15. Quais valores são escolhidos?
16. Por que esses espaços são diferentes das margens da página?
17. Os espaços entre dois parágrafos consecutivos são sempre somados?
18. Qual período foi solicitado nos testes?
19. Quantos ciclos de alteração e validação foram realizados?
20. A tabela de despesas individuais já foi adicionada?
21. O novo tamanho binário foi informado?
22. Por que o professor deseja refatorar Execute?
23. A refatoração foi executada nesta aula?
24. Qual possibilidade de uso de imagem o professor anuncia?
25. A imagem já foi incorporada como recurso nesta gravação?

## 14. Resumo e mapa mental

| Elemento | Estado |
|---|---|
| Segunda coluna | AddColumn("300") |
| Unidade implícita | Ponto tipográfico |
| Alinhamento | Cells[1].VerticalAlignment = Center |
| Espaço anterior | SpaceBefore = "40" |
| Espaço posterior | SpaceAfter = "40" |
| Validação | Três downloads manuais no Swagger |
| Período testado | 2024-05 |
| Foto | Caminho físico mantido |
| Nome | Saudação hardcoded mantida |
| Refatoração de Execute | Próxima aula |
| Imagem incorporada | Próxima aula |
| Detalhes das despesas | Pendentes |

```text
                  AULA 137 — AJUSTES DE LAYOUT
                                |
                       Tabela de identificação
                                |
                 +--------------+--------------+
                 |                             |
            AddColumn()                 AddColumn("300")
            Foto de perfil               Nome / saudação
                 |                             |
                 |                     VerticalAlignment
                 |                          Center
                 +--------------+--------------+
                                |
                         SpaceBefore = 40
                                |
                      Paragraph do resumo
                       Título + valor total
                                |
                         SpaceAfter = 40
                                |
                   Futuras despesas individuais
                                |
                  Renderização e download válidos
                                |
                      Próxima etapa anunciada
                   Refatoração + imagem incorporada
```

**Conclusão:** a aula 137 corrige três problemas de apresentação do relatório PDF. O professor aumenta a largura da segunda coluna, centraliza verticalmente a saudação e configura espaços antes e depois do parágrafo de resumo. Cada mudança é acompanhada de uma nova geração e inspeção do documento. O material conserva a implementação original, mas esclarece que as medidas sem unidade são pontos tipográficos e que as colunas possuem largura fixa, não ajuste automático pelo menor conteúdo. A refatoração do caso de uso e a recuperação de uma imagem incorporada são anunciadas para a próxima aula, sem serem implementadas nesta gravação.
