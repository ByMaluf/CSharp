# Aula 135 — Relatório PDF (parte 8): PdfDocumentRenderer, renderização, MemoryStream e download

> **Continuação da aula 134:** o documento MigraDoc já possui metadados, uma seção A4, margens, fonte padrão e um parágrafo com o título localizado e o total das despesas.
>
> **Objetivo:** renderizar o modelo de documento, salvar o PDF em memória, devolver seus bytes e testar a integração pelo Swagger.
>
> **Resultado demonstrado:** o professor solicita maio de 2024, recupera dez despesas, obtém o total de 1456,30, gera 18.515 bytes, baixa report.pdf e abre o arquivo. Confirma visualmente a quebra de linha e o funcionamento das fontes.
>
> **Fidelidade:** os códigos são reconstruídos da narração. O nome RenderDocument é adotado para o método auxiliar, cuja pronúncia foi transcrita como renderDocuments. Os nomes de recursos, constantes e classes internas seguem as reconstruções anteriores. Raleway continua sendo a identificação provável da fonte transcrita como Halloween/Helloway. Não se reproduz uma captura visual inexistente nem se afirma que todo o layout foi concluído. As melhorias de gerenciamento de recursos e testes são complementos, não alterações demonstradas.

## Índice

1. Contexto e objetivo
2. Modelo lógico versus PDF renderizado
3. Método auxiliar RenderDocument
4. PdfDocumentRenderer e inicializador de objeto
5. RenderDocument e processamento do layout
6. PdfDocument.Save e MemoryStream
7. ToArray e o retorno binário
8. Integração com Execute e ReportController
9. Código consolidado
10. Teste no Swagger e depuração
11. Resultados e limites da validação
12. Comparação Excel versus PDF
13. Complementos e boas práticas
14. Exercícios e perguntas de revisão
15. Resumo e mapa mental

---

## 1. Contexto e objetivo

Nas aulas anteriores, o professor construiu progressivamente a infraestrutura de geração de PDF:

| Aula | Etapa |
|---|---|
| 128 | Endpoint GET, FromQuery, caso de uso e DI |
| 129 | Tipografia e Embedded Resources |
| 130 | PDFsharp-MigraDoc, IFontResolver e FontHelper |
| 131 | GetFont, Reflection, streams e fallback |
| 132 | Document, metadados e estilo Normal |
| 133 | Section, PageSetup, A4 e margens |
| 134 | Parágrafos, texto formatado, string.Format e LINQ Sum |
| 135 | Renderização, serialização em memória e primeiro download |

Até a aula 134, o caso de uso criava uma representação lógica do documento, mas terminava com um array vazio provisório.

A aula atual substitui esse placeholder pelo resultado binário da renderização.

A regra de ausência de despesas permanece: se a consulta não recuperar registros, o caso de uso retorna um array vazio antes de construir o documento.

## 2. Modelo lógico versus PDF renderizado

O MigraDoc trabalha com um Document Object Model (DOM).

```text
Document
    |
    +-- Info (metadados)
    +-- Styles (estilos)
    +-- Section (configuração e conteúdo)
          |
          +-- Paragraph
                +-- Título do total
                +-- Quebra de linha
                +-- Total das despesas
```

Essa representação organiza o conteúdo, mas não corresponde diretamente aos bytes de um PDF.

É necessário transformar a estrutura em páginas e objetos gráficos compatíveis com o formato de arquivo.

| Etapa | Resultado |
|---|---|
| Construção do Document | Modelo lógico em memória |
| Renderização | Documento PDF estruturado, com layout calculado |
| Salvamento | Representação binária escrita em um stream |
| ToArray | Array de bytes devolvido ao chamador |
| Resposta HTTP | Arquivo entregue ao consumidor |

A separação ajuda a compreender por que criar um Document não basta para disponibilizar um download.

## 3. Método auxiliar RenderDocument

O professor cria um método privado que recebe Document e retorna byte[].

```csharp
private byte[] RenderDocument(Document document)
{
    // Renderizar e salvar o PDF.
}
```

A intenção é manter Execute legível, seguindo a organização já utilizada em CreateDocument e CreatePage.

| Método | Responsabilidade |
|---|---|
| Execute | Coordenar a consulta e a geração do relatório |
| CreateDocument | Configurar o modelo, metadados e estilo padrão |
| CreatePage | Adicionar a seção e configurar o layout de página |
| RenderDocument | Transformar o modelo em bytes de PDF |

RenderDocument não precisa receber o mês ou a lista de despesas diretamente. Essas informações já foram utilizadas na composição do Document.

A assinatura é síncrona, diferentemente de Execute, que utiliza await para a consulta ao repositório. A gravação não introduz processamento assíncrono na etapa de renderização.

## 4. PdfDocumentRenderer e inicializador de objeto

O professor instancia o renderizador fornecido pelo MigraDoc.

```csharp
using MigraDoc.Rendering;
```

```csharp
var renderer = new PdfDocumentRenderer
{
    Document = document
};
```

PdfDocumentRenderer é o componente que recebe o modelo de documento e coordena sua renderização em PDF.

O inicializador de objeto configura a propriedade Document imediatamente após a criação da instância.

Forma equivalente, para fins didáticos:

```csharp
var renderer = new PdfDocumentRenderer();

renderer.Document = document;
```

A variável document é o parâmetro do método auxiliar. A propriedade Document indica qual modelo deverá ser renderizado.

A inicialização do renderer, isoladamente, ainda não escreve o arquivo no stream.

### Distinção entre os dois tipos

| Tipo | Papel |
|---|---|
| MigraDoc.DocumentObjectModel.Document | Representar conteúdo e configurações |
| MigraDoc.Rendering.PdfDocumentRenderer | Coordenar a renderização desse modelo |

O pacote utilizado no curso foi PDFsharp-MigraDoc 6.1.0-preview-3, instalado na aula 130. Exemplos de outras versões podem possuir diferenças de API.

## 5. RenderDocument e processamento do layout

A chamada principal é:

```csharp
renderer.RenderDocument();
```

Nesse momento, o renderizador processa o conteúdo e as configurações do modelo.

Conceitualmente, isso envolve layout e paginação, tratamento de textos e seleção de fontes para construir a representação PDF.

As configurações anteriores passam a ter efeito no documento renderizado:

- Formato A4 e margens da Section.
- Estilos do documento.
- Texto localizado do total gasto.
- Quebra de linha entre título e valor.
- Variantes tipográficas e tamanhos definidos.
- Resolução de fontes por meio de IFontResolver, quando necessária.

A chamada não significa necessariamente que um arquivo físico tenha sido criado. O PDF resultante ainda será salvo no destino escolhido.

### Relação com o resolvedor de fontes

```text
FontHelper
    |
    v
Alias da variante
    |
    v
IFontResolver.ResolveTypeface
    |
    v
FontResolverInfo
    |
    v
IFontResolver.GetFont
    |
    v
Recurso TTF incorporado
    |
    v
Dados tipográficos para renderização
```

Esse fluxo integra as aulas 129 a 131 com a geração real do documento.

O teste atual confirma visualmente que as fontes utilizadas funcionam no relatório. Não há inspeção técnica do PDF para determinar se todas as fontes foram incorporadas integralmente ou em subconjuntos, nem teste de todos os aliases ou caracteres disponíveis.

## 6. PdfDocument.Save e MemoryStream

Após renderizar, o professor cria um MemoryStream.

```csharp
var file = new MemoryStream();
```

Em seguida, salva o documento PDF resultante:

```csharp
renderer.PdfDocument.Save(file);
```

A propriedade PdfDocument permite acessar a representação PDF produzida pelo renderer.

Save escreve essa representação no stream fornecido.

Como o destino é um MemoryStream, não há necessidade de criar previamente um arquivo físico em um caminho do servidor.

### Relação com a aula 122

O relatório Excel já utilizava uma estratégia semelhante:

```csharp
var file = new MemoryStream();

workbook.SaveAs(file);

return file.ToArray();
```

No PDF, o objeto que fornece a operação de salvamento é diferente:

```csharp
var file = new MemoryStream();

renderer.PdfDocument.Save(file);

return file.ToArray();
```

O padrão arquitetural é o mesmo: produzir os bytes em memória e entregá-los ao controller.

MemoryStream pertence a System.IO, namespace que pode estar disponível por implicit usings.

## 7. ToArray e o retorno binário

O método auxiliar termina com:

```csharp
return file.ToArray();
```

MemoryStream.ToArray cria um array contendo uma cópia dos dados do stream.

O array é adequado ao contrato Task<byte[]> do caso de uso.

### Sequência completa

```text
Document
    |
    v
PdfDocumentRenderer
    |
    v
RenderDocument()
    |
    v
PdfDocument
    |
    v
Save(MemoryStream)
    |
    v
ToArray()
    |
    v
byte[]
```

ToArray não depende da posição atual de leitura do MemoryStream. Não é necessário retornar Position a zero antes dessa chamada.

Essa característica não deve ser confundida com uma leitura por Stream.Read ou CopyTo, nas quais a posição atual da origem importa.

### Método completo conforme a aula

```csharp
private byte[] RenderDocument(Document document)
{
    var renderer = new PdfDocumentRenderer
    {
        Document = document
    };

    renderer.RenderDocument();

    var file = new MemoryStream();

    renderer.PdfDocument.Save(file);

    return file.ToArray();
}
```

A gravação não explicita using no MemoryStream. A melhoria de descarte determinístico está apresentada separadamente na seção 13.

## 8. Integração com Execute e ReportController

O segundo return [] do caso de uso era temporário.

Antes:

```csharp
// Depois da composição do documento.
return [];
```

Depois:

```csharp
return RenderDocument(document);
```

A condição de ausência de despesas continua intacta:

```csharp
var expenses = await _repository.FilterByMonth(month);

if (expenses.Count == 0)
    return [];
```

Agora existe uma distinção funcional entre os caminhos:

| Condição | Resultado |
|---|---|
| Nenhuma despesa | Array vazio |
| Despesas existentes e geração bem-sucedida | Bytes de um PDF |
| Falha durante a geração | Exceção, conforme o tratamento da aplicação |

Não se deve confundir uma exceção de geração com ausência de despesas.

O ReportController não precisa mudar sua estrutura:

```csharp
var file = await useCase.Execute(month);

if (file.Length > 0)
    return File(
        file,
        MediaTypeNames.Application.Pdf,
        "report.pdf");

return NoContent();
```

O código acima retoma a implementação da aula 128. File entrega os bytes com o tipo application/pdf e o nome report.pdf.

O retorno não vazio possibilita HTTP 200 e download; o array vazio continua conduzindo a NoContent, HTTP 204.

A aula atual testa o caminho com despesas, não o caminho de ausência de registros.

## 9. Código consolidado

Reconstrução do trecho central da Application, com as alterações das aulas 134 e 135:

```csharp
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;

// Dentro do caso de uso PDF:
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

    return RenderDocument(document);
}

private byte[] RenderDocument(Document document)
{
    var renderer = new PdfDocumentRenderer
    {
        Document = document
    };

    renderer.RenderDocument();

    var file = new MemoryStream();

    renderer.PdfDocument.Save(file);

    return file.ToArray();
}
```

Os nomes internos seguem as reconstruções anteriores. A gravação atual confirma a chamada do novo método em substituição ao retorno provisório, e acompanha o conteúdo já existente no depurador.

Não há refatoração do resolvedor de fontes, do cálculo do total, das traduções ou das margens nesta aula.

## 10. Teste no Swagger e depuração

O professor coloca um breakpoint no caso de uso, executa a API com F5 e abre o Swagger.

### 10.1 Requisição

Seleciona o GET de PDF, utiliza Try it out e informa:

```http
GET /api/report/pdf?month=2024-05
```

A rota é representada conforme a reconstrução da aula 128; o valor 2024-05 é explicitamente narrado.

### 10.2 Consulta ao repositório

O debugger mostra dez despesas.

A condição expenses.Count == 0 é falsa, permitindo continuar a geração.

### 10.3 Configuração do documento

O professor acompanha CreateDocument e confirma a atribuição do título, autor e fonte padrão.

O título é narrado como Despesas para maio de 2024.

O instrutor observa Arial como fonte padrão anterior à alteração e substitui essa configuração pela variante Regular selecionada no curso.

### 10.4 Configuração da seção

O professor acompanha CreatePage, AddSection, Clone, A4 e as margens configuradas anteriormente.

### 10.5 Conteúdo e totalização

O texto localizado do título é narrado como Total gasto em maio de 2024.

O cálculo por Sum produz:

```text
1456,30
```

O valor é apresentado em euros no relatório.

### 10.6 Renderização

O professor acompanha a criação de PdfDocumentRenderer, RenderDocument, MemoryStream e Save.

O resultado observado possui 18.515 bytes.

Esse tamanho pertence ao arquivo gerado no teste. Não é um tamanho fixo para relatórios PDF.

### 10.7 Download

Ao retornar para o controller, o professor continua a execução e observa Download File disponível no Swagger.

Baixa report.pdf e abre o arquivo com duplo clique.

O professor confirma que o documento contém o título e o total, com a quebra de linha e a aparência das fontes escolhidas.

## 11. Resultados e limites da validação

| Verificação | Resultado |
|---|---|
| Período enviado | 2024-05 |
| Quantidade de despesas recuperadas | 10 |
| Total observado | 1456,30 |
| Símbolo monetário | Euro |
| Bytes gerados | 18.515 |
| Nome do arquivo | report.pdf |
| Download | Demonstrado |
| Abertura do PDF | Demonstrada |
| Quebra de linha | Aprovada pelo professor |
| Fontes do resumo | Aprovadas visualmente |
| Detalhes individuais de despesas | Ainda não adicionados |
| Foto e nome do usuário | Próxima etapa |
| Testes automatizados | Não demonstrados |

### Importância do teste

Até este ponto, a estrutura do PDF havia sido construída sem renderização.

O teste atual confirma que as peças desenvolvidas nas aulas anteriores conseguem trabalhar em conjunto no ambiente demonstrado.

Contudo, não comprova que todos os cenários possíveis estejam funcionando.

Não foram realizados testes de requisições consecutivas, concorrência, ausência de recursos, todas as culturas, todos os tamanhos de documento ou grande volume de dados.

Também não há comparação pixel a pixel com o Figma, inspeção dos metadados no leitor ou medição de desempenho.

O PDF está funcional em sua primeira versão, mas o relatório visual completo ainda não foi construído.

## 12. Comparação Excel versus PDF

| Aspecto | Excel | PDF |
|---|---|---|
| Biblioteca | ClosedXML | PDFsharp-MigraDoc |
| Modelo | XLWorkbook/IXLWorksheet | Document/Section |
| Construção | Células | Elementos de documento |
| Etapa explícita de renderização do curso | Não | PdfDocumentRenderer.RenderDocument |
| Salvamento | workbook.SaveAs(file) | renderer.PdfDocument.Save(file) |
| Destino | MemoryStream | MemoryStream |
| Resultado | file.ToArray() | file.ToArray() |
| Nome do arquivo | report.xlsx | report.pdf |
| Consulta | FilterByMonth | FilterByMonth |

A reutilização de MemoryStream e byte[] permite manter uma estratégia de entrega semelhante, apesar das diferenças internas entre os formatos.

O PDF produzido agora contém apenas um resumo do total; o Excel já possui as linhas das despesas individuais.

## 13. Complementos e boas práticas

Os itens abaixo são aprofundamentos, não mudanças efetuadas na gravação.

### 13.1 Descarte do MemoryStream

Na aula 127, foi estudado IDisposable e using.

Uma variante do método que explicita o ciclo de vida do stream seria:

```csharp
private byte[] RenderDocument(Document document)
{
    var renderer = new PdfDocumentRenderer
    {
        Document = document
    };

    renderer.RenderDocument();

    using var file = new MemoryStream();

    renderer.PdfDocument.Save(file);

    return file.ToArray();
}
```

O array retornado é independente do stream. O descarte do MemoryStream não invalida a cópia criada por ToArray.

É importante consultar o contrato da versão da biblioteca para verificar a propriedade e o descarte dos demais objetos envolvidos. Não se deve pressupor que todo objeto implemente IDisposable.

### 13.2 Uso de memória

MemoryStream mantém o documento binário em memória e ToArray cria uma cópia do conteúdo.

Essa abordagem é conveniente para documentos pequenos, como o relatório demonstrado, mas o consumo de memória pode aumentar para relatórios extensos ou muitas gerações concorrentes.

O tamanho de 18.515 bytes é o tamanho do resultado salvo, não uma medição da memória total consumida durante a geração.

Em outra arquitetura, poderia ser considerado retornar um stream, mas isso exigiria definir sua propriedade, seu ciclo de vida e o contrato HTTP correspondente.

### 13.3 Configuração global de fontes

A ressalva da aula 130 permanece: GlobalFontSettings.FontResolver é uma configuração global da biblioteca e deve ser estabelecida antes do uso das fontes, evitando reinstalação em cada requisição.

O teste de um único download não verifica o comportamento de múltiplos casos de uso Scoped criados sucessivamente.

### 13.4 Validação do arquivo gerado

O fato de um array ter comprimento maior que zero não comprova sozinho a validade de um PDF.

O professor realiza uma verificação funcional adicional ao abrir o arquivo no leitor.

Em testes automatizados, pode-se verificar o contrato HTTP, o tipo de mídia, a presença de um PDF legível e, quando apropriado, seu conteúdo e metadados.

A presença de um prefixo %PDF- pode ser uma verificação inicial, mas não é validação completa da estrutura.

### 13.5 Localização e precisão monetária

A aula 134 utilizou interpolação simples do total com euro como sufixo.

O teste atual apresenta 1456,30, mas não prova que a interpolação sempre produza duas casas decimais para qualquer valor.

Formatos como F2 ou N2 continuam sendo alternativas complementares, caso o contrato de apresentação exija escala fixa.

### 13.6 Referências para aprofundamento

- MigraDoc: https://docs.pdfsharp.net/
- MemoryStream.ToArray: https://learn.microsoft.com/dotnet/api/system.io.memorystream.toarray
- Stream: https://learn.microsoft.com/dotnet/api/system.io.stream
- Instrução using: https://learn.microsoft.com/dotnet/csharp/language-reference/statements/using

Os links são referências de estudo, não alegação de teste independente ou consulta a uma versão atual da biblioteca.

## 14. Exercícios e perguntas de revisão

### Exercício 1 — Instanciar o renderer

```csharp
var renderer = new PdfDocumentRenderer
{
    Document = document
};
```

Explique a finalidade da propriedade Document.

**Resposta:** indicar ao renderizador o modelo lógico que deve ser convertido em PDF.

### Exercício 2 — Renderizar e salvar

```csharp
renderer.RenderDocument();

var file = new MemoryStream();

renderer.PdfDocument.Save(file);
```

Qual é a diferença entre RenderDocument e Save?

**Resposta:** RenderDocument processa o modelo e produz a representação PDF; Save escreve a representação no destino fornecido.

### Exercício 3 — Retornar os bytes

```csharp
return file.ToArray();
```

É necessário criar um arquivo físico para utilizar ToArray?

**Resposta:** não. O MemoryStream contém os dados em memória.

### Exercício 4 — Remover o placeholder

Substitua o retorno provisório no caminho com despesas:

```csharp
return RenderDocument(document);
```

O retorno vazio da lista sem despesas deve permanecer.

### Exercício 5 — Descarte

Refatore o MemoryStream com using var e explique por que o array retornado continua válido.

**Resposta:** ToArray fornece uma cópia independente; o stream pode ser descartado na saída do escopo.

### Perguntas de revisão

1. Qual é o objetivo da aula 135?
2. Qual tipo representa o modelo lógico do relatório?
3. Qual classe coordena a renderização?
4. Em qual namespace está PdfDocumentRenderer?
5. Qual propriedade associa o Document ao renderer?
6. Qual método realiza a renderização?
7. Renderizar e salvar são a mesma etapa?
8. Qual propriedade permite acessar o PDF produzido?
9. Qual objeto recebe os bytes durante o salvamento?
10. Qual método recupera o array de bytes?
11. É necessário criar um arquivo físico nesse fluxo?
12. Qual retorno provisório é substituído?
13. O que acontece se não existirem despesas?
14. Qual período foi enviado ao Swagger?
15. Quantas despesas foram recuperadas?
16. Qual total foi observado?
17. Quantos bytes foram produzidos?
18. Qual foi o nome do arquivo baixado?
19. Quais características foram confirmadas visualmente?
20. O tamanho observado é fixo para todos os relatórios?
21. Qual diferença existe entre o tamanho do arquivo e o consumo de memória da renderização?
22. Por que uma única requisição não valida concorrência?
23. Qual etapa visual ainda precisa ser implementada?
24. Qual próxima etapa o professor anuncia?

## 15. Resumo e mapa mental

```text
                 AULA 135 — RENDERIZAÇÃO DO PDF
                                |
                   FilterByMonth(2024-05)
                                |
                      10 despesas recuperadas
                                |
                        CreateDocument
                                |
                          CreatePage
                                |
                     Título + total: 1456,30 €
                                |
                    RenderDocument(document)
                                |
                     new PdfDocumentRenderer
                                |
                       RenderDocument()
                                |
                     PdfDocument.Save(file)
                                |
                          MemoryStream
                                |
                           ToArray()
                                |
                        18.515 bytes
                                |
                      ReportController
                                |
                        report.pdf
                                |
                     Download e abertura
                                |
                 Primeira versão funcional
```

| Conceito | Síntese |
|---|---|
| Document | Modelo lógico |
| PdfDocumentRenderer | Renderizador |
| RenderDocument() | Processamento do modelo |
| PdfDocument.Save | Escrita binária |
| MemoryStream | Destino em memória |
| ToArray | Cópia dos bytes |
| Controller | Entrega do arquivo |
| Primeiro teste | Bem-sucedido |
| Relatório completo | Ainda em construção |

**Conclusão:** a aula 135 conecta as etapas anteriores e produz o primeiro PDF válido do módulo. O professor configura PdfDocumentRenderer, chama RenderDocument, salva o resultado em MemoryStream e retorna file.ToArray(). O teste de maio de 2024 recupera dez despesas, totaliza 1456,30 e gera um arquivo de 18.515 bytes, baixado e aberto com sucesso. A implementação inicial das fontes e a quebra de linha funcionam no cenário observado. A próxima aula continuará a construção do layout, acrescentando a foto e o nome exibido no template.
