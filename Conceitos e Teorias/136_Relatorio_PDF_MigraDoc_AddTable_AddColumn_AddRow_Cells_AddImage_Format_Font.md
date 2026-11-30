# Aula 136 — Relatório PDF (parte 9): tabelas, células, imagens e formatação da identificação do usuário

> **Continuação da aula 135:** o relatório PDF já é renderizado, salvo em memória e disponibilizado para download. No teste anterior, maio de 2024 possuía dez despesas, com total de 1456,30 e arquivo de 18.515 bytes.
>
> **Objetivo:** adicionar uma foto de perfil ao lado de uma saudação com o nome do usuário, utilizando uma tabela de duas colunas e uma linha.
>
> **Resultado demonstrado:** o professor adiciona a tabela antes do resumo financeiro, insere a foto por caminho físico, configura o texto da segunda célula e baixa novamente o PDF. Identifica falta de espaçamento entre a identificação e o resumo, além de texto espremido. A correção visual e a refatoração ficam para a próxima aula.
>
> **Fidelidade:** a transcrição de 14min18s foi lida integralmente. Em alguns momentos o professor menciona Excel, mas o contexto e as APIs demonstradas correspondem ao PDF produzido com MigraDoc. A família transcrita como Helloway continua identificada provavelmente como Raleway, conforme a aula 129. Os nomes das variáveis e constantes seguem as reconstruções anteriores. O caminho físico da imagem não foi fornecido literalmente; o exemplo usa um caminho fictício. A saudação foi transcrita como Hey Wellison Arley. O cenário de usuários, autenticação e despesas individuais é hipotético; nenhuma dessas funcionalidades é implementada nesta aula. As alternativas com imagens em memória e as recomendações de segurança são complementos, não código executado pelo professor.

## Índice

1. Contexto e objetivo
2. Personalização e cenário hipotético de usuários
3. Tabela como estrutura de layout
4. AddTable e ordem dos elementos
5. AddColumn e definição das colunas
6. AddRow e referências
7. Cells e indexadores
8. AddImage e caminho físico
9. Dimensão da imagem e tamanho do PDF
10. Texto e formatação da segunda célula
11. Código consolidado
12. Teste e problemas observados
13. Imagens em memória e alternativa Base64
14. Cuidados de produção e evolução do layout
15. Exercícios e revisão
16. Resumo e mapa mental

---

## 1. Contexto e objetivo

| Aula | Etapa |
|---|---|
| 128 | Endpoint PDF e consulta mensal |
| 129 | Fontes e Embedded Resources |
| 130 | PDFsharp-MigraDoc e IFontResolver |
| 131 | GetFont e leitura de streams |
| 132 | Document, metadados e estilo Normal |
| 133 | Section, PageSetup, A4 e margens |
| 134 | Parágrafo, string.Format e LINQ Sum |
| 135 | Renderização, MemoryStream e primeiro download |
| 136 | Tabela com imagem e saudação |

O PDF já contém o título do período e o total das despesas.

No template do Figma, entretanto, existe uma região de identificação acima desse resumo. Ela contém uma fotografia e um texto posicionados horizontalmente.

O objetivo da aula é aprender a construir essa estrutura com MigraDoc. A experiência servirá como preparação para tabelas mais elaboradas que apresentarão os detalhes das despesas.

## 2. Personalização e cenário hipotético de usuários

O professor pede que o aluno imagine uma aplicação com vários usuários cadastrados, cada um associado a suas próprias despesas.

Nesse cenário, a API poderia gerar um PDF personalizado para a pessoa que solicita o relatório:

- Recuperar despesas do período e do usuário correto.
- Obter o nome da pessoa.
- Obter a fotografia de perfil.
- Apresentar essas informações no documento.

O cenário é apresentado como motivação para a interface visual.

**Importante:** a aula não cria entidade User, relacionamento entre usuários e despesas, autenticação, autorização, storage de imagens ou consultas por usuário. O código usa uma fotografia local e uma saudação literal.

Em produção, filtrar despesas exclusivamente por mês não seria suficiente em um sistema multiusuário. O acesso aos dados precisaria ser limitado ao usuário autorizado. Essa é uma consideração complementar de segurança, não uma alteração do repositório atual.

## 3. Tabela como estrutura de layout

Uma tabela não precisa servir apenas para apresentar dados tabulares com números e cabeçalhos. Também pode organizar elementos lado a lado no modelo de documento.

A estrutura escolhida pelo professor é:

```text
+----------------+----------------------------------+
| Foto de perfil | Hey Wellison Arley                |
+----------------+----------------------------------+

Total gasto em [mês e ano]
[valor] €
```

As linhas da representação indicam os limites conceituais das células. A aula não configura bordas visíveis.

| Conceito | Finalidade |
|---|---|
| Table | Agrupar colunas e linhas |
| Column | Definir estrutura vertical da tabela |
| Row | Representar uma linha |
| Cell | Representar a interseção de linha e coluna |
| Image | Representar uma imagem inserida |
| Paragraph | Representar conteúdo textual |

A tabela de identificação tem duas colunas e uma linha. A primeira célula recebe a fotografia; a segunda recebe a saudação.

O professor mantém o código diretamente em Execute para ensinar cada operação. A extração para métodos auxiliares foi anunciada para a próxima aula.

## 4. AddTable e ordem dos elementos

A criação ocorre imediatamente após CreatePage:

```csharp
var document = CreateDocument(month);
var page = CreatePage(document);

var table = page.AddTable();
```

A variável page representa uma Section, conforme a aula 133.

AddTable insere uma tabela na coleção de elementos da seção e retorna sua referência.

O local da chamada é importante. Como a tabela deve aparecer antes do resumo, ela é adicionada antes de page.AddParagraph(), que cria o parágrafo com o total.

```text
Section
    |
    +-- Table (identificação)
    |     +-- foto
    |     +-- saudação
    |
    +-- Paragraph (resumo)
          +-- título localizado
          +-- quebra de linha
          +-- total
```

A tabela está no corpo do documento. Não foi criada utilizando os mecanismos específicos de cabeçalhos repetidos por página, como Section.Headers. O termo cabeçalho visual descreve apenas sua função no template.

## 5. AddColumn e definição das colunas

O professor enfatiza que a estrutura de colunas deve ser definida antes de acrescentar linhas.

```csharp
table.AddColumn();
table.AddColumn();
```

Cada chamada acrescenta uma coluna e retorna uma referência ao objeto Column.

O instrutor não armazena os objetos retornados, pois não pretende configurar as larguras nesta primeira implementação.

A tabela possui, portanto, duas colunas com as configurações padrão da biblioteca.

### Por que definir as colunas primeiro?

Ao adicionar uma linha, o MigraDoc precisa conhecer a estrutura de células dessa linha. As colunas estabelecem essa estrutura.

A documentação oficial de tabelas do MigraDoc 6.1 confirma essa ordem de construção.

Não é necessário tratar AddColumn como uma instrução de banco de dados. Essa operação apenas modifica o modelo do documento em memória.

Referência: https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Tables.html

## 6. AddRow e referências

Após definir as duas colunas, o professor acrescenta uma linha:

```csharp
var row = table.AddRow();
```

AddRow retorna uma referência ao objeto Row recém-criado.

Ao contrário das referências de Column, a referência de Row é armazenada porque será utilizada para inserir conteúdo nas células.

```text
Table
    |
    +-- Columns
    |     +-- Column 0
    |     +-- Column 1
    |
    +-- Rows
          +-- Row 0
                +-- Cell 0
                +-- Cell 1
```

A chamada não cria uma linha de texto simples. Cria uma estrutura que permite armazenar diferentes elementos de documento.

### Tipos de referência

Ao receber a referência da tabela ou da linha, o desenvolvedor pode modificar o mesmo objeto que já pertence ao documento.

Não é necessário devolver novamente a tabela para a seção após preencher as células.

## 7. Cells e indexadores

O professor acessa as células por meio da propriedade Cells de Row.

```csharp
row.Cells[0]
row.Cells[1]
```

O indexador permite selecionar uma célula pelo índice iniciado em zero.

| Expressão | Elemento selecionado |
|---|---|
| row.Cells[0] | Primeira célula da linha |
| row.Cells[1] | Segunda célula da linha |

Cells é uma coleção da biblioteca; não precisa ser internamente uma List<Cell> para oferecer acesso por índice.

A primeira célula corresponde à coluna da foto. A segunda corresponde à coluna do texto.

Um índice inexistente não identifica uma célula válida. É preciso respeitar o número de colunas definidas.

## 8. AddImage e caminho físico

Para inserir a imagem na primeira célula:

```csharp
row.Cells[0].AddImage(
    @"C:\Exemplo\perfil.png");
```

O caminho acima é fictício. A gravação mostra o professor copiando o caminho completo da imagem em sua máquina, mas não informa textualmente o caminho nem a extensão efetivos.

A sobrecarga demonstrada recebe uma string identificada como filename.

### Procedimento demonstrado

1. Localizar a foto no Windows.
2. Abrir as propriedades do arquivo.
3. Conferir as dimensões na aba Detalhes.
4. Obter o caminho completo na aba Segurança.
5. Copiar o caminho.
6. Passá-lo a AddImage.

A sintaxe @"..." representa uma string literal verbatim em C#, útil para caminhos Windows por não exigir duplicação das barras invertidas.

Também seria possível representar o caminho com uma string comum e barras escapadas.

### Limitação descrita pelo professor

O instrutor observa que a API AddImage demonstrada recebe string, não byte[] ou MemoryStream diretamente.

A partir disso, considera um cenário em que seria necessário baixar a imagem para um arquivo temporário no servidor, fornecer o caminho e apagar o arquivo após a geração.

Essa abordagem é possível, mas **não é a única alternativa**. A documentação oficial do MigraDoc 6.1 apresenta o mecanismo de imagens sem arquivo físico por meio de uma string com prefixo base64:, discutido na seção 13.

O professor não utiliza essa alternativa na gravação e não implementa download ou exclusão de arquivos temporários.

## 9. Dimensão da imagem e tamanho do PDF

A imagem selecionada possui 62 × 62 pixels, conforme as propriedades observadas no Windows.

Essa é a dimensão do arquivo de origem em pixels, não uma configuração explícita de Width ou Height no MigraDoc.

A aula não atribui dimensões de renderização à imagem nem mede seu tamanho em bytes.

### Pixels versus unidades tipográficas

Uma imagem de 62 × 62 pixels não necessariamente ocupa 62 × 62 pontos no PDF.

O tamanho de exibição pode depender da resolução da imagem, das configurações do objeto Image e do mecanismo de renderização.

Para estabelecer dimensões físicas explicitamente, seria possível utilizar propriedades de largura e altura em unidades do MigraDoc. A aula ainda não configura essas propriedades.

### Impacto das imagens no tamanho final

O professor chama atenção para o custo de incluir imagens em documentos PDF:

- Aumento potencial do tamanho do arquivo.
- Maior tempo de transferência em redes lentas.
- Maior tráfego de saída da API.
- Possíveis custos de infraestrutura, dependendo do provedor e do plano.
- Maior consumo de memória durante a construção e renderização.

Uma foto pequena pode ter impacto limitado, mas imagens numerosas ou de alta resolução podem aumentar significativamente o documento.

A contribuição efetiva depende de compressão, formato, resolução, conteúdo e reaproveitamento dos dados das imagens.

O tamanho de 18.515 bytes observado na aula 135 pertence ao relatório anterior sem esta identificação. O professor não informa o novo tamanho do PDF na aula 136, portanto não é possível quantificar o aumento.

## 10. Texto e formatação da segunda célula

A saudação é inserida diretamente como argumento de AddParagraph:

```csharp
row.Cells[1].AddParagraph("Hey Wellison Arley");
```

O nome é a saudação transcrita na gravação. Não é recuperado do banco nem do usuário autenticado.

O professor menciona a possibilidade de traduzir a saudação como exercício, mas mantém o texto hardcoded.

### Configuração da fonte

A segunda célula deve apresentar a variante Black da família utilizada no título.

```csharp
row.Cells[1].Format.Font = new Font
{
    Name = FontHelper.RALEWAY_BLACK,
    Size = 16
};
```

Font pertence a MigraDoc.DocumentObjectModel.

O nome da constante é reconstruído conforme as aulas anteriores. Raleway é a identificação provável da família transcrita como Helloway.

### Diferença em relação à aula 134

Na aula anterior, foi utilizado AddFormattedText(texto, fonte) em um parágrafo.

Nesta aula, o professor utiliza AddParagraph(texto) na célula e depois configura a fonte no formato dessa célula.

| Abordagem | Local da configuração |
|---|---|
| AddFormattedText(texto, fonte) | Trecho de texto |
| cell.Format.Font | Formatação padrão da célula |
| paragraph.Format.Font | Formatação de um parágrafo específico |

A última é uma alternativa complementar.

A formatação da célula pode ser herdada por seus elementos textuais, segundo as regras de estilos e formatação direta do MigraDoc. Uma propriedade explicitamente configurada no parágrafo ou em um trecho pode sobrescrever o valor herdado.

Referências: https://docs.pdfsharp.net/MigraDoc/DOM/Formats/Font.html e https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Tables.html

## 11. Código consolidado

Reconstrução das operações narradas e integração com o código anterior:

```csharp
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;

// Dentro do caso de uso do relatório PDF:

public async Task<byte[]> Execute(DateOnly month)
{
    var expenses = await _repository.FilterByMonth(month);

    if (expenses.Count == 0)
        return [];

    var document = CreateDocument(month);
    var page = CreatePage(document);

    // Identificação visual do usuário.
    var table = page.AddTable();

    table.AddColumn();
    table.AddColumn();

    var row = table.AddRow();

    // Caminho fictício, substituir pelo arquivo real.
    row.Cells[0].AddImage(@"C:\Exemplo\perfil.png");

    row.Cells[1].AddParagraph("Hey Wellison Arley");

    row.Cells[1].Format.Font = new Font
    {
        Name = FontHelper.RALEWAY_BLACK,
        Size = 16
    };

    // Resumo desenvolvido na aula 134.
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

    return RenderDocument(document);
}
```

O método RenderDocument continua a implementação da aula 135. CreateDocument, CreatePage, o repositório, a constante CurrencySymbol e o FontHelper já existiam.

A transcrição não demonstra extração de um novo método para a tabela nesta aula.

O código é uma reconstrução didática e não foi compilado de forma independente neste material.

## 12. Teste e problemas observados

O professor executa a API com F5, abre o Swagger, solicita o mês 5 e baixa o PDF.

O ano não é repetido explicitamente nesse trecho. O teste anterior utilizou maio de 2024; não se deve tratar o ano ou os valores do teste anterior como novamente inspecionados na aula 136.

O instrutor comenta que esqueceu o breakpoint, mas o arquivo foi disponibilizado para download e aberto com duplo clique.

| Verificação | Resultado |
|---|---|
| Geração do PDF | Demonstrada |
| Download e abertura | Demonstrados |
| Imagem de perfil | Inserida |
| Saudação | Inserida |
| Tabela posicionada antes do resumo | Implementada |
| Espaçamento desejado entre identificação e resumo | Não atingido |
| Texto da saudação | Espremido |
| Novo tamanho binário | Não informado |
| Refatoração | Pendente |

### Problema 1: falta de espaçamento

O professor observa que a identificação ficou próxima demais do resumo financeiro.

No Figma, o espaçamento pretendido entre os elementos é de 40 unidades.

A aula não acrescenta essa distância no código. O ajuste é anunciado para a próxima gravação.

### Problema 2: texto espremido

A saudação não dispõe do espaço visual desejado.

O professor mantém as colunas sem larguras específicas nesta etapa. Isso é um ponto relevante a investigar, mas a transcrição não apresenta uma análise conclusiva da causa nem a solução efetivamente adotada.

Não se deve antecipar a correção da próxima aula como se já tivesse ocorrido.

## 13. Imagens em memória e alternativa Base64

**Complemento verificado na documentação oficial do MigraDoc 6.1.**

Embora AddImage receba uma string e não disponibilize, na API demonstrada, uma sobrecarga direta que receba MemoryStream ou byte[], é possível fornecer o conteúdo da imagem sem escrever um arquivo físico.

O mecanismo utiliza uma string com o prefixo especial base64:.

```csharp
byte[] imageBytes = /* bytes da imagem já obtidos */;

string imageSource =
    "base64:" + Convert.ToBase64String(imageBytes);

row.Cells[0].AddImage(imageSource);
```

O exemplo é um fragmento ilustrativo: imageBytes precisa receber os bytes de uma imagem válida e suportada pela biblioteca.

A string não é um caminho físico nesse caso. Ela codifica os dados binários que a biblioteca deverá interpretar.

### Comparação

| Abordagem | Entrada de AddImage | Arquivo físico obrigatório? |
|---|---|---|
| Caminho local | Caminho para imagem | Sim, nessa estratégia |
| Imagem sem arquivo | String base64: seguida dos dados codificados | Não |
| Passar MemoryStream diretamente | Stream | Não é a assinatura demonstrada |

A documentação consultada corresponde à versão 6.1.0. O curso instala 6.1.0-preview-3; a compatibilidade exata desse mecanismo com a versão histórica utilizada deve ser verificada no projeto. Não houve execução independente dessa alternativa.

Base64 não comprime os dados. Sua representação textual é maior que os bytes originais e pode acrescentar alocações durante a geração, embora não implique necessariamente que o arquivo PDF final armazene a imagem como texto Base64.

Não confundir o prefixo específico base64: do MigraDoc com uma data URI de navegador.

Referência oficial: https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Images.html — seção Fileless images.

## 14. Cuidados de produção e evolução do layout

Os itens abaixo são complementos. Nenhum deles foi implementado pelo professor nesta aula.

### 14.1 Largura das colunas

Uma futura correção pode definir larguras explicitamente por meio de AddColumn com Unit.

```csharp
table.AddColumn(Unit.FromPoint(80));
table.AddColumn(Unit.FromPoint(435));
```

Esses valores são apenas exemplos que totalizam 515 pontos, aproximadamente a largura útil estabelecida na aula 133. Não correspondem a uma decisão do professor.

Padding, posicionamento da tabela, recuos e propriedades dos elementos também precisam ser considerados. A soma das larguras, isoladamente, não garante a reprodução exata do template.

### 14.2 Alinhamento

O MigraDoc oferece propriedades de formatação para tabelas, linhas e células. Uma possibilidade de ajuste é alinhar verticalmente o conteúdo da célula do nome.

```csharp
row.Cells[1].VerticalAlignment =
    MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;
```

Esse exemplo ilustra um recurso disponível, mas não foi demonstrado no código desta aula.

### 14.3 Caminhos temporários

Se uma aplicação escolher utilizar arquivos temporários, deve evitar nomes compartilhados entre requisições, validar o formato e o tamanho da imagem e garantir sua limpeza mesmo em caso de falhas.

Um caminho fixo do computador do desenvolvedor não constitui uma estratégia portátil de publicação.

Também é necessário manter a imagem acessível durante a renderização, e não apagá-la logo após adicionar sua referência ao modelo.

### 14.4 Segurança e privacidade

Em um relatório personalizado, o nome e a fotografia devem corresponder ao usuário autorizado a acessar as despesas.

Não se deve confiar em um identificador ou caminho fornecido pelo cliente sem validação e autorização. O servidor deve impedir acesso indevido a arquivos e aos dados de outras pessoas.

Se imagens remotas forem aceitas futuramente, é importante controlar origens permitidas, limites de tamanho, tempos de espera e riscos de requisições do servidor a endereços indevidos.

### 14.5 Otimização de imagens

Usar imagens adequadas às dimensões de exibição, evitar resolução desnecessária e avaliar compressão pode reduzir o tamanho do documento.

A escolha deve ser baseada em medições do PDF real, e não apenas na dimensão em pixels.

O custo de tráfego dependerá das condições comerciais e técnicas da infraestrutura utilizada. A aula não fornece preços, métricas ou benchmarks.

### 14.6 Refatoração e localização

O código de identificação poderá ser extraído para um método auxiliar, seguindo CreateDocument, CreatePage e RenderDocument.

A saudação também poderá ser armazenada nos recursos localizados, por exemplo com um marcador de substituição para o nome. Isso retomaria string.Format da aula 134.

Essas mudanças não são parte da implementação demonstrada.

## 15. Exercícios e revisão

### Exercício 1 — Estrutura da tabela

Crie uma tabela com duas colunas e uma linha.

```csharp
var table = page.AddTable();

table.AddColumn();
table.AddColumn();

var row = table.AddRow();
```

Explique por que as colunas devem preceder a linha.

### Exercício 2 — Indexadores

Qual célula recebe a imagem?

**Resposta:** row.Cells[0]. A segunda célula é row.Cells[1].

### Exercício 3 — Formatação

```csharp
row.Cells[1].Format.Font = new Font
{
    Name = FontHelper.RALEWAY_BLACK,
    Size = 16
};
```

Explique a diferença entre configurar o formato de uma célula e configurar um trecho individual de texto.

### Exercício 4 — Recursos localizados

Como exercício complementar, imagine um recurso com valor Olá, {0}. Use string.Format para inserir o nome de uma pessoa.

### Exercício 5 — Imagem sem arquivo

Com base na documentação oficial, explique a função de Convert.ToBase64String e do prefixo base64: na entrada de AddImage.

### Perguntas de revisão

1. Qual elemento visual é acrescentado nesta aula?
2. Por que utilizar uma tabela para posicionar foto e texto lado a lado?
3. Quantas colunas e linhas são criadas?
4. Qual objeto devolve AddTable?
5. Qual operação deve anteceder AddRow?
6. Por que armazenar a referência da linha?
7. Qual índice corresponde à primeira célula?
8. Qual método adiciona uma imagem?
9. Qual dimensão possui a imagem original?
10. Dimensão em pixels equivale necessariamente a pontos?
11. Qual tipo de argumento a API AddImage demonstrada recebe?
12. Por que um caminho físico fixo é inadequado para produção?
13. A biblioteca possui uma alternativa para imagens em memória?
14. Qual método adiciona a saudação?
15. Qual variante e tamanho são utilizados?
16. A saudação é recuperada de um usuário autenticado?
17. Qual propriedade configura a fonte da célula?
18. Por que a tabela precisa ser adicionada antes do resumo?
19. Quais problemas visuais foram encontrados?
20. Qual espaçamento o professor deseja reproduzir?
21. O novo tamanho do PDF é informado?
22. A aula implementa armazenamento de imagens ou autenticação?
23. Qual etapa foi anunciada para a próxima aula?

## 16. Resumo e mapa mental

```text
                     AULA 136 — IDENTIFICAÇÃO
                                |
                         CreatePage(document)
                                |
                           page.AddTable()
                                |
                       AddColumn() duas vezes
                                |
                            AddRow()
                                |
               +----------------+----------------+
               |                                 |
           Cells[0]                          Cells[1]
               |                                 |
           AddImage                         AddParagraph
               |                                 |
         Foto 62 × 62 px                    Saudação literal
               |                                 |
         Caminho local                      Format.Font
               |                                 |
               |                         Black / tamanho 16
               +----------------+----------------+
                                |
                        Resumo das despesas
                                |
                       RenderDocument(document)
                                |
                       Download e abertura
                                |
                    Ajustes visuais pendentes
```

| Conceito | Estado |
|---|---|
| AddTable | Implementado |
| AddColumn | Duas chamadas, sem largura personalizada |
| AddRow | Uma linha |
| Cells | Acesso por índices 0 e 1 |
| AddImage | Caminho físico local |
| Imagem | 62 × 62 pixels na origem |
| Saudação | Literal, sem localização |
| Fonte | Black, tamanho 16 |
| Download | Validado pelo professor |
| Distância entre identificação e resumo | Ajuste pendente |
| Texto espremido | Ajuste pendente |
| Refatoração | Próxima aula |
| Base64 | Alternativa complementar documentada, não testada |

**Conclusão:** a aula 136 ensina a utilizar tabelas como estrutura de layout no MigraDoc. A foto e a saudação são inseridas em uma linha com duas células, antes do resumo financeiro. O professor gera e abre o PDF, identificando problemas de espaçamento e distribuição do texto. A implementação é mantida em Execute para fins didáticos. O material também esclarece que o MigraDoc documenta uma estratégia de imagens sem arquivo via Base64, distinguindo-a do caminho físico utilizado no curso. A correção visual e a refatoração ficam para a próxima aula.
