# Aula 143 — Relatório PDF (parte 16): descrição opcional, IsNullOrWhiteSpace, MergeDown e localização pelo Postman

> **Continuação da aula 142:** o PDF já apresenta a identificação visual, o resumo financeiro e uma tabela por despesa. As duas primeiras linhas de conteúdo estão preenchidas, e a conversão de PaymentType é compartilhada entre Excel e PDF.
>
> **Objetivo:** inserir a terceira linha somente quando houver descrição, mesclar verticalmente a célula de valor quando necessário e verificar a localização do relatório.
>
> **Resultado:** o professor testa despesas com e sem descrição em maio de 2024, corrige o alinhamento do montante com MergeDown e gera o relatório de abril de 2024 pelo Postman com Accept-Language em português do Brasil. Considera concluída a implementação do relatório PDF.
>
> **Fidelidade:** material baseado na transcrição de 9min24s. A descrição utiliza Work Sans Regular, tamanho 10, texto preto, GreenLight, centralização vertical, LeftIndent de 20 e MergeRight de 2. MergeDown de 1 é aplicado à célula 3 da segunda linha somente dentro da condição que cria a descrição. O professor não configura explicitamente Height para a linha de descrição. Os nomes de variáveis e constantes seguem as reconstruções anteriores. O hexadecimal de GreenLight não é informado. O teste de localização comprova os textos observados em português do Brasil, mas não demonstra a implementação interna de todos os recursos de tradução. Exemplos adicionais e ressalvas são identificados como complementos.

## 1. Estado anterior e objetivo da última linha

A aula 142 reorganizou o foreach e introduziu PaymentTypeToString como extensão compartilhada.

Cada tabela de despesa possui quatro colunas:

| Índice | Largura | Alinhamento |
|---:|---:|---|
| 0 | 195 pt | Esquerda |
| 1 | 80 pt | Centro |
| 2 | 120 pt | Centro |
| 3 | 120 pt | Direita |

A primeira linha de conteúdo apresenta título e rótulo do valor. A segunda apresenta data, hora, tipo de pagamento e montante. Ao final, AddWhiteSpace adiciona uma linha vazia de 30 pontos sem bordas.

A nova linha de conteúdo deve ser inserida antes dessa linha de separação.

A descrição da despesa é opcional. Portanto, nem todas as tabelas precisam apresentar três linhas de conteúdo.

```text
Despesa sem descrição:
+-------------------------------------+------------+
| Título                              | Valor      |
+----------------+-------+------------+------------+
| Data           | Hora  | Pagamento  | Montante   |
+----------------+-------+------------+------------+

Despesa com descrição:
+-------------------------------------+------------+
| Título                              | Valor      |
+----------------+-------+------------+------------+
| Data           | Hora  | Pagamento  |            |
+----------------+-------+------------+ Montante   |
| Descrição                           |            |
+-------------------------------------+------------+
```

Os desenhos são esquemáticos e omitem a linha vazia de separação.

## 2. Preparação dos dados de teste no banco

Antes de implementar a condição, o professor modifica alguns registros diretamente no banco de dados, utilizando a opção Set Field to NULL.

Seleciona três despesas para ficarem sem descrição e aplica as alterações:

- Duas despesas no mês de maio.
- Uma despesa no mês de abril.

A narração menciona uma despesa de corte de cabelo durante a preparação dos dados. Posteriormente, o aluguel é utilizado como exemplo de despesa sem descrição no PDF.

A maioria das despesas permanece com descrição.

Essa preparação permite verificar os dois caminhos da lógica: criar a terceira linha ou omiti-la.

### NULL não é o mesmo que string vazia

No banco de dados, NULL representa ausência de valor. Uma string vazia é um valor textual de comprimento zero. Uma string com espaços também é um valor textual, embora possa não ter conteúdo útil para o relatório.

O professor escolhe uma condição que cobre esses três cenários.

**Complemento:** alterar diretamente registros no banco é uma estratégia de preparação de dados em ambiente de desenvolvimento. Não se deve confundir essa operação com uma alteração no código do CRUD, nas validações de entrada ou na regra de persistência. Nenhuma dessas mudanças é demonstrada.

## 3. string.IsNullOrWhiteSpace

A verificação proposta pelo professor utiliza um método estático de string:

```csharp
string.IsNullOrWhiteSpace(expense.Description)
```

O método devolve bool.

Seu resultado é true quando a entrada é:

- null.
- Uma string vazia.
- Uma string composta exclusivamente por caracteres classificados como whitespace.

A verificação também cobre tabulações e quebras de linha, além dos espaços comuns.

| Description | IsNullOrWhiteSpace |
|---|---|
| null | true |
| "" | true |
| " " | true |
| "   " | true |
| "\t\n" | true |
| "Compra de alimentos" | false |
| "  Compra  " | false |

O método não modifica a string, não grava dados no banco e não remove espaços automaticamente.

Ele apenas verifica se existe conteúdo textual que não seja whitespace.

### Comparação com IsNullOrEmpty

```csharp
string.IsNullOrEmpty("   ");       // false
string.IsNullOrWhiteSpace("   ");  // true
```

IsNullOrEmpty verifica apenas null ou comprimento zero. IsNullOrWhiteSpace também reconhece uma string composta por whitespace.

Para decidir se uma descrição merece uma linha visível no relatório, a segunda abordagem evita criar uma região vazia apenas porque o campo contém espaços.

## 4. Operador de negação e condição do if

O professor deseja criar a linha somente quando existir conteúdo.

Por isso, nega o resultado da verificação:

```csharp
if (!string.IsNullOrWhiteSpace(expense.Description))
{
    // Criar a linha de descrição.
}
```

O operador ! é a negação lógica de uma expressão booleana.

| Resultado do método | Resultado após ! | Ação |
|---|---|---|
| true | false | Não criar linha |
| false | true | Criar linha |

Por exemplo, se Description for null, IsNullOrWhiteSpace retorna true. A negação produz false e o bloco não é executado.

Se Description contiver uma descrição, o método retorna false. A negação produz true e a nova linha é adicionada.

### Fluxo da condição

```text
Description
     |
     v
IsNullOrWhiteSpace?
     |
  +--+--+
  |     |
 true  false
  |     |
Pular  Criar linha
  |     |
  |    Mesclar valor
  |     |
  +--+--+
     |
AddWhiteSpace(table)
```

### Complemento: nullable reference types

Se a propriedade estiver declarada como string?, ela pode conter null. IsNullOrWhiteSpace aceita essa entrada. Em versões modernas do .NET com análise de nulidade habilitada, a anotação do método permite ao compilador reconhecer que o argumento não é nulo no caminho em que o método retorna false.

Isso é diferente do operador null-forgiving pós-fixado, como directoryName! na aula 138. Aqui, ! aparece antes de uma expressão booleana e efetivamente inverte seu valor em execução.

## 5. Preservar a referência da segunda linha

Até a aula anterior, o professor reutilizava row para as duas primeiras linhas:

```csharp
var row = table.AddRow();
// Primeira linha.

row = table.AddRow();
// Segunda linha.
```

Nesta aula, ele deliberadamente cria outra variável:

```csharp
if (!string.IsNullOrWhiteSpace(expense.Description))
{
    var descriptionRow = table.AddRow();

    descriptionRow.Cells[0].AddParagraph(
        expense.Description);
}
```

O nome descriptionRow é uma reconstrução coerente com a expressão linha da descrição.

A diferença é fundamental para a etapa de mesclagem vertical: row precisa continuar referenciando a segunda linha, na qual o valor monetário já foi inserido.

```text
Table
  ├── Rows[0] — título
  ├── Rows[1] — dados    <── row
  └── Rows[2] — descrição <── descriptionRow
```

As duas variáveis referenciam objetos Row distintos, ambos pertencentes à mesma tabela.

Se row fosse reatribuída ao resultado da nova AddRow, ela passaria a apontar para a terceira linha. O acesso posterior a row.Cells[3] não atingiria a célula de valor original.

A reatribuição não excluiria a linha anterior, mas dificultaria o acesso à referência que o professor deseja preservar.

## 6. Inserção e formatação da descrição

O texto é inserido na primeira célula da nova linha:

```csharp
descriptionRow.Cells[0].AddParagraph(
    expense.Description);
```

O professor copia as configurações do título e adapta a fonte e o fundo conforme o Figma.

```csharp
descriptionRow.Cells[0].Format.Font = new Font
{
    Name = FontHelper.WORKSANS_REGULAR,
    Size = 10,
    Color = ColorHelper.Black
};
```

A descrição possui fonte menor do que os outros elementos para estabelecer uma hierarquia de informação.

| Região | Fonte | Tamanho |
|---|---|---:|
| Título da despesa | Raleway Black (identificação provável) | 14 |
| Data, hora e pagamento | Work Sans Regular | 12 |
| Valor monetário | Work Sans Regular | 14 |
| Descrição | Work Sans Regular | 10 |

O fundo da descrição utiliza a variante GreenLight:

```csharp
descriptionRow.Cells[0].Shading.Color =
    ColorHelper.GreenLight;
```

A cor exata não é fornecida na transcrição. Não se deve confundi-la com GreenDark, cujo hexadecimal #D7E5E5 foi confirmado na aula 141.

O professor mantém a centralização vertical e o recuo esquerdo:

```csharp
descriptionRow.Cells[0].VerticalAlignment =
    VerticalAlignment.Center;

descriptionRow.Cells[0].Format.LeftIndent = "20";
```

A configuração de alinhamento horizontal à esquerda é herdada da primeira coluna.

A gravação não mostra uma atribuição de Height para descriptionRow. Portanto, o código reconstruído não impõe a constante de 25 pontos à descrição. A altura resulta das configurações efetivas da tabela e do conteúdo.

**Complemento:** essa decisão permite que uma descrição extensa ocupe mais linhas de texto conforme o layout. Não houve teste sistemático de descrições longas.

## 7. MergeRight na terceira linha

Assim como no título, a descrição precisa ocupar as três primeiras colunas.

```csharp
descriptionRow.Cells[0].MergeRight = 2;
```

A célula de índice 0 se estende sobre as células de índices 1 e 2.

A região tem largura nominal de 395 pontos, resultante das colunas 195, 80 e 120.

```text
  Cells[0]       Cells[1]      Cells[2]       Cells[3]
+-------------+------------+--------------+------------+
|             |            |              |            |
+-------------+------------+--------------+------------+

Após MergeRight = 2:
+-----------------------------------------+------------+
| Descrição da despesa                    |            |
+-----------------------------------------+------------+
```

A quarta coluna permanece independente para acomodar a região do valor.

MergeRight indica a quantidade de células adicionais à direita, não o número total de células abrangidas.

A mesclagem desta linha é independente da mesclagem aplicada anteriormente ao título. Cada linha possui sua própria configuração.

## 8. Primeiro teste pelo Swagger

O professor executa a API e solicita o relatório de maio de 2024.

Após o download e abertura:

- As despesas com descrição apresentam uma terceira linha de conteúdo.
- A despesa de aluguel não apresenta essa linha, pois sua descrição está ausente.
- O valor monetário permanece na segunda linha, sem ocupar a região abaixo.

O último ponto não atende ao template: quando existe descrição, o montante deve ficar centralizado verticalmente em relação às duas linhas de detalhes.

A criação condicional da descrição funciona, mas é necessário ajustar a mesclagem vertical.

## 9. MergeDown: mesclagem vertical

O professor mantém a referência row da segunda linha para acessar a última célula:

```csharp
row.Cells[3].MergeDown = 1;
```

MergeDown indica quantas células adicionais abaixo da célula de origem serão abrangidas.

Nesse caso, a célula de valor da segunda linha é mesclada com a célula correspondente da terceira linha.

```text
Antes:

+-------------------------------------+------------+
| Data | Hora | Pagamento             | Montante   |
+-------------------------------------+------------+
| Descrição                           |            |
+-------------------------------------+------------+

Depois:

+-------------------------------------+------------+
| Data | Hora | Pagamento             |            |
+-------------------------------------+ Montante   |
| Descrição                           |            |
+-------------------------------------+------------+
```

O valor monetário já possui VerticalAlignment.Center, aplicado por AddExpenseAmount na aula 142. Ao aumentar a região vertical da célula mediante a mesclagem, o texto passa a ser centralizado dentro da área combinada.

MergeDown sozinho não define a centralização. A configuração de alinhamento anterior continua sendo necessária.

### MergeRight versus MergeDown

| Propriedade | Direção | Exemplo desta aula |
|---|---|---|
| MergeRight | Horizontal | descriptionRow.Cells[0].MergeRight = 2 |
| MergeDown | Vertical | row.Cells[3].MergeDown = 1 |

Ambas utilizam a quantidade de células adicionais na direção indicada.

O valor MergeDown = 1 abrange duas linhas na mesma coluna: a célula de origem e uma abaixo.

A mesclagem não renumera os índices nem elimina fisicamente as linhas da tabela.

## 10. Por que MergeDown precisa estar dentro do if?

A terceira linha de conteúdo somente existe quando a descrição está preenchida.

Portanto:

```csharp
if (!string.IsNullOrWhiteSpace(expense.Description))
{
    var descriptionRow = table.AddRow();

    // Inserir e formatar a descrição.

    row.Cells[3].MergeDown = 1;
}
```

Se a mesclagem fosse executada incondicionalmente, ela não corresponderia ao layout de despesas sem descrição.

Além disso, como a tabela contém uma linha vazia de separação, a mesclagem poderia atingir essa linha caso não houvesse uma linha de descrição entre a segunda linha e o espaçamento.

O professor evita esse problema vinculando as duas operações à mesma condição.

A condição expressa uma regra de composição:

> Se houver descrição, criar a terceira linha e ampliar verticalmente a célula de valor.

Se não houver descrição, não criar a terceira linha e manter o montante apenas na segunda.

## 11. Código consolidado da implementação atual

O trecho abaixo reúne a refatoração da aula 142 e a implementação da aula 143:

```csharp
foreach (var expense in expenses)
{
    var table = CreateExpenseTable(page);

    // Primeira linha: título e cabeçalho do valor.
    var row = table.AddRow();
    row.Height = EXPENSE_TABLE_ROW_HEIGHT;

    AddExpenseTitle(row.Cells[0], expense.Title);
    AddHeaderForAmount(row.Cells[3]);

    // Segunda linha: dados da despesa.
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

    // Terceira linha: descrição opcional.
    if (!string.IsNullOrWhiteSpace(expense.Description))
    {
        var descriptionRow = table.AddRow();

        descriptionRow.Cells[0].AddParagraph(
            expense.Description);

        descriptionRow.Cells[0].Format.Font = new Font
        {
            Name = FontHelper.WORKSANS_REGULAR,
            Size = 10,
            Color = ColorHelper.Black
        };

        descriptionRow.Cells[0].Shading.Color =
            ColorHelper.GreenLight;

        descriptionRow.Cells[0].VerticalAlignment =
            VerticalAlignment.Center;

        descriptionRow.Cells[0].MergeRight = 2;
        descriptionRow.Cells[0].Format.LeftIndent = "20";

        // A referência row continua sendo a segunda linha.
        row.Cells[3].MergeDown = 1;
    }

    // Separação visual entre as tabelas.
    AddWhiteSpace(table);
}

return RenderDocument(document);
```

Os métodos e a constante anteriores são reconstruídos conforme as aulas 138–142. O professor não realiza uma nova extração de método para a descrição nesta gravação.

O trecho não é uma classe completa e depende dos componentes implementados nas aulas anteriores. Não foi compilado independentemente.

## 12. Segundo teste: descrição com e sem mesclagem

O professor executa novamente a API, solicita 2024-05, baixa e abre o relatório.

Confirma visualmente dois comportamentos:

| Situação | Resultado |
|---|---|
| Despesa com descrição | Terceira linha criada e valor centralizado na região vertical combinada |
| Despesa sem descrição, como aluguel | Somente duas linhas de conteúdo; valor permanece na segunda linha |

Essa inspeção verifica tanto o caminho verdadeiro quanto o falso da condição com os dados preparados anteriormente.

A linha vazia de separação continua presente em ambos os casos. Assim, fisicamente a tabela contém três linhas quando não há descrição e quatro quando há descrição, contando a separação. O professor utiliza duas ou três linhas para se referir às linhas de conteúdo.

## 13. Teste de localização pelo Postman

Depois de testar maio pelo Swagger, o professor utiliza o Postman para solicitar abril de 2024.

A API recebe o período e o cabeçalho de preferência de idioma.

Requisição reconstruída conforme o endpoint da aula 128:

```http
GET /api/report/pdf?month=2024-04
Accept-Language: pt-BR
```

O caminho do endpoint segue a reconstrução anterior; abril e português do Brasil são explicitamente indicados.

### Procedimento

1. Selecionar a requisição de relatório PDF.
2. Alterar o período para abril de 2024.
3. Configurar Accept-Language para pt-BR.
4. Utilizar a opção Send and Download.
5. Salvar o relatório, substituindo o report.pdf anterior.
6. Abrir o arquivo e conferir os textos.

O professor observa os seguintes conteúdos em português:

- Total gasto em abril de 2024.
- Valor.
- Cartão de débito.
- Cartão de crédito.
- Transferência eletrônica.

O relatório é considerado correto pelo instrutor.

### O que esse teste comprova?

Comprova que, no cenário observado, a API gera o relatório de abril e apresenta os textos mencionados em português do Brasil.

A gravação não mostra uma nova edição dos arquivos de recursos ou do método PaymentTypeToString. Portanto, não é possível concluir, a partir deste teste isolado, que todos os rótulos de pagamento sejam efetivamente selecionados por cultura.

Na aula 142, o corpo do conversor foi movido do Excel para a extensão. A reconstrução anterior continha textos em português. A expressão Transferência eletrônica é a observada pelo professor no PDF atual; a aula anterior utilizava uma reconstrução de rótulo como Transferência bancária. Não se deve tratar a reconstrução anterior como prova do literal efetivo.

## 14. Accept-Language, cultura e internacionalização

**Complemento técnico para interpretar o teste.**

Accept-Language é um cabeçalho HTTP que comunica as preferências linguísticas do cliente. Ele não traduz automaticamente textos da aplicação.

O servidor precisa interpretar a preferência e aplicar sua política de localização.

No .NET, dois conceitos relevantes são:

| Propriedade | Finalidade |
|---|---|
| CurrentCulture | Padrões culturais de formatação de data, hora e números |
| CurrentUICulture | Seleção de recursos textuais localizados |

O CashFlow já utiliza arquivos .resx para mensagens e relatórios, conforme as aulas anteriores.

O formato month.ToString("Y"), os formatos D e t e a interpolação de valores podem depender da cultura de formatação.

A seleção de rótulos de recursos depende da cultura de interface e da disponibilidade de traduções.

Se PaymentTypeToString retornar strings literais, essas strings não se tornam localizadas apenas porque Accept-Language foi enviado.

A moeda continua fixa em euro. Selecionar pt-BR não converte o valor para reais, nem altera automaticamente a constante CurrencySymbol.

A aula não testa todos os idiomas, cabeçalhos ausentes, fallback cultural ou conversões de moeda.

## 15. Resultado final do módulo de relatório PDF

| Aula | Implementação |
|---|---|
| 128 | Endpoint, DateOnly, DI e retorno de arquivo |
| 129–131 | Tipografia, recursos incorporados, resolvedor de fontes |
| 132–133 | Document, metadados, estilo Normal e Section A4 |
| 134 | Resumo localizado e soma das despesas |
| 135 | Renderização em PDF e MemoryStream |
| 136–137 | Foto, saudação, tabela e ajustes de layout |
| 138 | Refatoração e imagem distribuída no diretório de saída |
| 139 | Tabelas individuais e ColorHelper |
| 140 | Primeira linha, MergeRight e separação |
| 141 | Data, hora e montante |
| 142 | Refatoração e extensão de PaymentType |
| 143 | Descrição opcional, MergeDown e teste em pt-BR |

Fluxo geral consolidado:

```text
Requisição HTTP
       |
ReportController
       |
Use case PDF
       |
FilterByMonth(month)
       |
Há despesas?
   |          |
  Não        Sim
   |          |
byte[] vazio  Document + Section
   |          |
HTTP 204      Identificação + resumo
              |
              foreach (expense)
              |
              Título + data + hora + pagamento + valor
              |
              Descrição presente?
                |              |
               Não            Sim
                |              |
                |          Terceira linha
                |          MergeRight = 2
                |          MergeDown = 1
                |              |
                +--------------+
                        |
                  AddWhiteSpace
                        |
                  RenderDocument
                        |
                   MemoryStream
                        |
                      byte[]
                        |
                  File(report.pdf)
```

O professor considera o relatório finalizado e permite que os alunos personalizem cores e fontes.

A conclusão diz respeito ao escopo visual e funcional desenvolvido no curso. Não implica que todos os requisitos de um sistema de produção, incluindo autenticação, autorização, testes automatizados e escalabilidade, tenham sido implementados.

## 16. Complementos e cuidados

- A validação da descrição é uma condição de apresentação, não uma mudança no banco de dados ou no domínio. Espaços antes ou depois de texto existente continuam preservados.
- Uma descrição longa pode aumentar a altura da linha e afetar a paginação. O curso não demonstra testes de volume ou textos extensos nesta gravação.
- A mesclagem deve alcançar uma célula existente na direção desejada. Não deve ser aplicada sobre a linha vazia por engano.
- A refatoração anterior pode ser estendida futuramente com um método auxiliar para a descrição, mas isso não é feito nesta aula.
- Testes automatizados úteis poderiam verificar despesas sem descrição, vazias, com whitespace e com texto, além da leitura do PDF e da seleção de culturas.
- As imagens e a saudação continuam fixas. O professor não implementou obtenção real do perfil de um usuário autenticado neste módulo.
- O teste de abril não informa quantidade de despesas, total monetário, tamanho do arquivo ou número exato de páginas.

### Referências para aprofundamento

- String.IsNullOrWhiteSpace: https://learn.microsoft.com/dotnet/api/system.string.isnullorwhitespace
- Operadores booleanos do C#: https://learn.microsoft.com/dotnet/csharp/language-reference/operators/boolean-logical-operators
- Tabelas e mesclagem do MigraDoc: https://docs.pdfsharp.net/MigraDoc/DOM/Contents/Tables.html
- Localização do ASP.NET Core: https://learn.microsoft.com/aspnet/core/fundamentals/localization

As referências são indicações para estudo complementar. A implementação narrada é a base deste documento.

## 17. Exercícios e revisão

### Exercício 1 — Condição

Qual expressão deve ser utilizada para criar a descrição somente quando houver conteúdo?

```csharp
if (!string.IsNullOrWhiteSpace(expense.Description))
{
    // Criar descrição.
}
```

### Exercício 2 — Referências

Por que não reutilizar row ao criar a descrição?

**Resposta:** row precisa continuar referenciando a segunda linha para aplicar MergeDown à célula de valor.

### Exercício 3 — Mesclagem

Qual a diferença entre MergeRight = 2 e MergeDown = 1?

**Resposta:** a primeira abrange a célula atual e duas à direita; a segunda abrange a célula atual e uma abaixo.

### Exercício 4 — Descrição opcional

Se a descrição for composta somente por três espaços, a linha deverá existir?

**Resposta:** não, porque IsNullOrWhiteSpace retorna true e sua negação resulta em false.

### Exercício 5 — Localização

Qual cabeçalho foi utilizado no teste com o Postman?

```http
Accept-Language: pt-BR
```

Ele comunica a preferência de idioma, mas depende da configuração de localização do servidor.

### Perguntas de revisão

1. Por que o professor altera três descrições no banco?
2. Quantas despesas sem descrição são preparadas em maio e abril?
3. Qual método verifica null, vazio e whitespace?
4. O que o operador ! faz nessa condição?
5. Qual diferença existe entre IsNullOrEmpty e IsNullOrWhiteSpace?
6. Qual variável mantém a referência da segunda linha?
7. Por que criar descriptionRow?
8. Qual índice recebe a descrição?
9. Qual fonte e tamanho são utilizados?
10. Qual cor de fundo é escolhida?
11. O hexadecimal de GreenLight foi informado?
12. Qual recuo é configurado?
13. Quantas células são abrangidas por MergeRight = 2?
14. Qual é a célula de origem de MergeDown?
15. Por que MergeDown precisa estar dentro do if?
16. Qual configuração centraliza o valor na região combinada?
17. Qual comportamento foi observado no aluguel?
18. Qual mês foi testado pelo Swagger?
19. Qual mês foi testado pelo Postman?
20. Qual idioma foi solicitado no Postman?
21. O que Send and Download permite fazer?
22. Accept-Language traduz automaticamente textos literais?
23. Selecionar português do Brasil altera a moeda fixa?
24. O módulo de PDF foi considerado concluído?
25. Quais testes e funcionalidades de produção ainda não foram demonstrados?

## 18. Resumo e mapa mental

```text
                    AULA 143 — FINALIZAÇÃO DO PDF
                                  |
                    Description possui conteúdo?
                                  |
                       !IsNullOrWhiteSpace
                                  |
                     +------------+------------+
                     |                         |
                    Não                       Sim
                     |                         |
              Manter duas linhas        descriptionRow
                     |                         |
                     |                 AddParagraph
                     |                 Work Sans Regular 10
                     |                 GreenLight
                     |                 LeftIndent 20
                     |                 MergeRight = 2
                     |                         |
                     |                 row.Cells[3]
                     |                 MergeDown = 1
                     |                         |
                     +------------+------------+
                                  |
                           AddWhiteSpace
                                  |
                        RenderDocument
                                  |
                  Swagger — maio de 2024
                                  |
                  Postman — abril de 2024
                     Accept-Language: pt-BR
                                  |
                     RELATÓRIO PDF CONCLUÍDO
```

**Conclusão:** a aula 143 encerra o desenvolvimento do relatório PDF. A condição com IsNullOrWhiteSpace impede a criação de linhas de descrição sem conteúdo. Uma variável separada preserva a referência da segunda linha, permitindo mesclar verticalmente o valor somente quando houver descrição. Os testes de maio confirmam os dois caminhos do layout, e o teste de abril pelo Postman confirma a apresentação em português do Brasil no cenário observado. O professor considera finalizado o relatório e deixa a personalização visual a critério do aluno.
