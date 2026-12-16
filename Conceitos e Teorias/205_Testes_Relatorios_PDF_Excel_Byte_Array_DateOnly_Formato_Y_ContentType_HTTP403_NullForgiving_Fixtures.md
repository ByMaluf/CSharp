# Aula 205 — Testes de relatórios PDF e Excel: byte[], DateOnly, formatação Y, Content-Type, HTTP 403, null-forgiving e fixtures compartilhadas

> **Objetivo:** concluir os testes do fluxo de despesas, implementando testes unitários dos casos de uso de geração de PDF e Excel e testes de integração que verificam os endpoints, o acesso por role e o tipo de mídia das respostas. Compreender também a conversão e formatação de datas, a diferença entre coleções nulas e vazias, o operador null-forgiving e o compartilhamento de recursos no xUnit.
>
> **Pré-requisitos:** [Aula 122 — Excel, MemoryStream e download](122_Relatorio_Excel_Stream_MemoryStream_SaveAs_ToArray_Download_Swagger_Postman.md), [Aula 123 — FilterByMonth](123_Relatorio_Excel_FilterByMonth_DateTime_DaysInMonth_LINQ_Where_OrderBy_ThenBy.md), [Aula 128 — Endpoint PDF](128_Relatorio_PDF_Parte_1_Endpoint_GET_FromQuery_UseCase_DI_Application_Pdf.md), [Aula 195 — Roles e relatórios](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md), [Aula 198 — CashFlowClassFixture](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md), [Aula 199 — ExpenseBuilder, Collection e DoGet](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md), [Aula 201 — Identity Managers](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md), [Aula 202 — Fixtures, paralelismo e isolamento](202_Testes_DeleteExpense_NotThrowAsync_DoDelete_HTTP204_404_xUnit_Fixtures_Paralelismo_Isolamento.md), [Aula 203 — Testes da atualização](203_Testes_UpdateExpenseUseCase_AutoMapper_Tipos_Referencia_Ref_DoPut_HTTP204_400_404.md) e [Aula 204 — Preparação dos testes de relatórios](204_Preparacao_Testes_Relatorios_FilterByMonth_It_IsAny_DateOnly_Roles_Seeding_IDs_FromQuery_HTTP.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida integralmente (466 linhas contabilizadas por wc; última fala iniciada em 16min23s). O professor apresenta duas classes unitárias, com testes de sucesso com despesas e sucesso sem despesas, uma classe de integração com quatro testes (PDF/Excel para administrador e PDF/Excel para membro do time), demonstra dois cenários individualmente no debugger e executa toda a suíte, relatando 91 casos aprovados.
>
> **Fidelidade:** os nomes das classes, rotas, tipos de mídia, uso de DateOnly.FromDateTime(DateTime.Today), formatação Y, verificações de arrays e ContentType e os status 200/403 são confirmados pela narração ou pelas aulas anteriores. Nomes específicos dos campos, getters de data, métodos de teste, ordem de parâmetros dos construtores e detalhes de imports são reconstruídos conforme o padrão anterior. A propriedade Expense_Admin segue a nomenclatura da aula 204. O exemplo usa GetDate() para o método que recupera a data da despesa; a transcrição não confirma o nome literal nem o tipo exato do retorno, sendo DateTime coerente com a propriedade Date do domínio. A declaração using var para descartar respostas é uma escolha didática. Os exemplos adicionais de verificação de conteúdo, HTTP 204/401, cultura invariável e testes de propriedade não foram implementados pelo professor nesta gravação. Nenhum código foi compilado ou executado independentemente. Os 91 testes aprovados são o resultado demonstrado na aula.

## 1. O que será testado?

A aula anterior preparou três pontos:

- o método FilterByMonth do ExpensesReadOnlyRepositoryBuilder;
- usuários com roles diferentes, cada um com sua despesa no seeding;
- o parâmetro month pela query string nos dois endpoints de relatórios.

Agora essa infraestrutura será utilizada.

| Nível | PDF | Excel |
|---|---|---|
| Unitário | Sucesso e sucesso vazio | Sucesso e sucesso vazio |
| Integração | Admin recebe 200; membro recebe 403 | Admin recebe 200; membro recebe 403 |

São quatro métodos unitários e quatro métodos de integração apresentados. Nesta aula, os testes de integração de sucesso verificam o status e o tipo de mídia, mas não analisam o arquivo internamente.

## 2. Relembrando os casos de uso dos relatórios

O fluxo esperado dos dois casos de uso é semelhante:

```text
Execute(month)
    |
    +-- ILoggedUser.Get()
    |
    +-- IExpensesReadOnlyRepository.FilterByMonth(user, month)
    |
    +-- Sem despesas -> byte[] vazio
    |
    +-- Com despesas
            ├── PDF: construir e renderizar o documento
            └── Excel: construir e serializar a planilha
                 |
                 +-- byte[] do arquivo
```

A implementação do PDF utiliza a biblioteca discutida nas aulas de MigraDoc/PDFsharp; a do Excel utiliza ClosedXML.

O formato é diferente, mas o tipo de retorno de negócio é o mesmo.

## 3. Task<byte[]>: o contrato de retorno

As duas interfaces de relatório apresentam uma operação assíncrona cujo resultado é um array de bytes.

```csharp
public interface IGenerateExpensesReportExcelUseCase
{
    Task<byte[]> Execute(DateOnly month);
}

public interface IGenerateExpensesReportPdfUseCase
{
    Task<byte[]> Execute(DateOnly month);
}
```

Task permite aguardar a operação assíncrona. O tipo byte[] representa o conteúdo binário resultante.

Em uma resposta bem-sucedida, o array pode conter os dados serializados de um PDF ou de um XLSX.

Em um relatório sem despesas, o contrato estudado devolve um array vazio. Esse comportamento será verificado pelos testes Success_Empty.

## 4. O que é um byte[]?

Um byte representa um valor inteiro sem sinal de 8 bits, entre 0 e 255. Um array de bytes representa uma sequência desses valores.

```csharp
byte[] data = [37, 80, 68, 70, 45];
```

Esses cinco bytes correspondem aos caracteres ASCII de um início típico de PDF, %PDF-. Eles não constituem um PDF completo.

O array não carrega sozinho a semântica de arquivo PDF ou Excel. A interpretação depende da estrutura dos bytes e do formato esperado.

| Expressão | Significado |
|---|---|
| data.Length | Quantidade de bytes |
| data[0] | Primeiro byte, se existir |
| byte[] vazio | Zero bytes |
| byte[] nulo | Ausência de uma referência para o array |

Por isso, duas respostas byte[] podem conter formatos completamente diferentes.

## 5. Organização dos testes

Estrutura lógica reconstruída:

```text
UseCases.Test/
    Expenses/
        Reports/
            Pdf/
                GenerateExpensesReportPdfUseCaseTest.cs
            Excel/
                GenerateExpensesReportExcelUseCaseTest.cs

WebAPI.Test/
    GenerateExpensesReports/
        GenerateExpensesReportsTest.cs
```

Os testes unitários são separados pelo caso de uso que exercitam. Os testes de integração de ambos os relatórios ficam juntos em uma classe.

A justificativa da organização de integração é apresentada no final da aula: compartilhar o mesmo ambiente de teste e o seeding entre operações que apenas consultam despesas.

## 6. Dependências dos casos de uso

A narração confirma que os dois casos de uso recebem duas dependências:

| Dependência | Builder |
|---|---|
| IExpensesReadOnlyRepository | ExpensesReadOnlyRepositoryBuilder |
| ILoggedUser | LoggedUserBuilder |

O gerador real é executado; a leitura de dados e a recuperação do usuário são simuladas.

Não é necessário simular um HttpClient ou fazer uma chamada HTTP em um teste unitário do caso de uso.

Também não há necessidade de AutoMapper para o contrato de retorno descrito na aula: o resultado esperado é conteúdo binário, não um DTO de resposta.

## 7. Reutilizando FilterByMonth

O novo método implementado na aula 204:

```csharp
public ExpensesReadOnlyRepositoryBuilder FilterByMonth(
    User user,
    List<Expense> expenses)
{
    _repository
        .Setup(repo => repo.FilterByMonth(
            user,
            It.IsAny<DateOnly>()))
        .ReturnsAsync(expenses);

    return this;
}
```

Essa configuração devolve uma lista de despesas preparada pelo teste, desde que o argumento user corresponda ao esperado.

It.IsAny<DateOnly>() permite que qualquer DateOnly corresponda ao Setup.

O mock não consulta o banco e não filtra realmente as despesas por ano e mês. Ele entrega os dados controlados pelo teste.

## 8. CreateUseCase para Excel

```csharp
private GenerateExpensesReportExcelUseCase CreateUseCase(
    User user,
    List<Expense> expenses)
{
    var loggedUser = LoggedUserBuilder.Build(user);

    var repository =
        new ExpensesReadOnlyRepositoryBuilder()
            .FilterByMonth(user, expenses)
            .Build();

    return new GenerateExpensesReportExcelUseCase(
        repository,
        loggedUser);
}
```

A ordem dos argumentos do construtor é representativa e deve ser conferida no código da solução.

O helper constrói novas dependências simuladas para cada cenário. Isso evita que a configuração de um teste interfira na de outro.

## 9. CreateUseCase para PDF

```csharp
private GenerateExpensesReportPdfUseCase CreateUseCase(
    User user,
    List<Expense> expenses)
{
    var loggedUser = LoggedUserBuilder.Build(user);

    var repository =
        new ExpensesReadOnlyRepositoryBuilder()
            .FilterByMonth(user, expenses)
            .Build();

    return new GenerateExpensesReportPdfUseCase(
        repository,
        loggedUser);
}
```

O padrão é praticamente idêntico ao Excel. A diferença é a implementação real que será instanciada e executada.

A reutilização dos builders mantém a infraestrutura compartilhada, enquanto cada teste continua exercitando uma classe de produção específica.

## 10. Success — Excel

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var user = UserBuilder.Build();

    var expenses = ExpenseBuilder.Collection(user);

    var useCase = CreateUseCase(user, expenses);

    // Act
    var result = await useCase.Execute(
        DateOnly.FromDateTime(DateTime.Today));

    // Assert
    result.Should().NotBeNullOrEmpty();
}
```

O builder Collection gera uma coleção de despesas, conforme a aula 199. O repositório mockado é configurado para devolvê-la.

O caso de uso deve retornar dados binários, e a assertion rejeita tanto um resultado nulo quanto um resultado vazio.

É um teste básico de geração bem-sucedida (smoke test), não uma inspeção dos campos da planilha.

## 11. Success — PDF

```csharp
[Fact]
public async Task Success()
{
    var user = UserBuilder.Build();

    var expenses = ExpenseBuilder.Collection(user);

    var useCase = CreateUseCase(user, expenses);

    var result = await useCase.Execute(
        DateOnly.FromDateTime(DateTime.Today));

    result.Should().NotBeNullOrEmpty();
}
```

O corpo do teste pode ser igual ao do Excel porque o contrato dos dois casos de uso é o mesmo.

CreateUseCase, porém, devolve a instância de GenerateExpensesReportPdfUseCase na classe de testes do PDF.

Portanto, código semelhante não significa que o mesmo gerador esteja sendo testado duas vezes.

## 12. DateTime.Today: precisão sobre a hora

O professor comenta que DateTime.Today representa a data e a hora de hoje.

Mais precisamente:

| Expressão | Resultado |
|---|---|
| DateTime.Now | Data e horário locais atuais |
| DateTime.UtcNow | Data e horário atuais em UTC |
| DateTime.Today | Data local atual com horário 00:00:00 |
| DateOnly.FromDateTime(DateTime.Today) | Somente a data local do dia |

```csharp
var today = DateTime.Today;

Console.WriteLine(today.TimeOfDay); // 00:00:00

var date = DateOnly.FromDateTime(today);
```

DateTime.Today ainda é um DateTime. Seu componente de hora é zerado.

DateOnly é o tipo exigido pelo parâmetro Execute do caso de uso.

## 13. DateOnly.FromDateTime

```csharp
var original = new DateTime(2024, 5, 17, 14, 30, 45);

DateOnly date = DateOnly.FromDateTime(original);

// date representa 17/05/2024, sem horário.
```

O método extrai a parte de data do DateTime informado. Não é uma operação de conversão entre fusos horários.

No teste:

```csharp
DateOnly.FromDateTime(DateTime.Today)
```

garante que o tipo de argumento seja correto, embora o valor do mês não seja determinante para o comportamento do mock apresentado.

## 14. Por que a data atual funciona no teste unitário?

Porque, na aula anterior, FilterByMonth foi configurado com It.IsAny<DateOnly>().

Mesmo que as despesas geradas pelo Bogus pertençam a meses diferentes, o mock devolve a lista recebida do builder.

```text
ExpenseBuilder.Collection(user)
    └── despesas fictícias (datas variadas)

Setup(..., It.IsAny<DateOnly>())
    └── retorna essas despesas independentemente do mês

Execute(DateOnly.FromDateTime(DateTime.Today))
    └── utiliza os dados fornecidos
```

Isso é aceitável para o objetivo básico do teste apresentado: verificar que o gerador produz bytes quando recebe despesas.

Se o objetivo incluir a correção do período e sua representação no arquivo, o mês e as datas dos dados devem ser controlados de forma coerente. O mock flexível poderia esconder um erro de encaminhamento de data.

## 15. Complemento: escolher uma data fixa em testes

Ao invés de depender do relógio:

```csharp
var month = new DateOnly(2024, 5, 1);

var result = await useCase.Execute(month);
```

Uma data fixa torna o teste reproduzível, facilita a comparação de títulos e totais e evita mudanças de resultado na transição de meses.

Nesse exemplo, seria adequado também preparar despesas de maio de 2024.

Para testar código que realmente depende do relógio, considerar abstrair a fonte de tempo, por exemplo com TimeProvider quando suportado pelo projeto.

Essas alterações não são necessárias para reproduzir a demonstração básica do professor e não foram implementadas na gravação.

## 16. Success_Empty — Excel

```csharp
[Fact]
public async Task Success_Empty()
{
    var user = UserBuilder.Build();

    var expenses = new List<Expense>();

    var useCase = CreateUseCase(user, expenses);

    var result = await useCase.Execute(
        DateOnly.FromDateTime(DateTime.Today));

    result.Should().BeEmpty();
}
```

Agora o repositório é configurado para devolver uma lista válida, mas sem elementos.

O caso de uso deve concluir normalmente e devolver um array vazio.

A ausência de despesas não é uma falha técnica e não precisa ser representada como exceção.

## 17. Success_Empty — PDF

O professor adota uma sintaxe simplificada de inicialização em um dos cenários e mantém a sintaxe anterior no outro.

Uma reconstrução equivalente é:

```csharp
[Fact]
public async Task Success_Empty()
{
    var user = UserBuilder.Build();

    var useCase = CreateUseCase(user, []);

    var result = await useCase.Execute(
        DateOnly.FromDateTime(DateTime.Today));

    result.Should().BeEmpty();
}
```

A expressão de coleção vazia é convertida para o tipo List<Expense> esperado pelo parâmetro do helper.

O PDF deve obedecer ao mesmo contrato: ausência de despesas produz zero bytes.

## 18. Coleção nula versus coleção vazia

```csharp
List<Expense>? missing = null;

List<Expense> empty = new List<Expense>();
```

| Condição | O que significa |
|---|---|
| missing is null | A variável não referencia uma lista |
| empty.Count == 0 | Existe uma lista sem elementos |
| empty.Count > 0 | Existe uma lista com elementos |

Uma lista vazia é uma resposta legítima de uma operação como ToListAsync que não encontra registros.

Se o contrato retorna Task<List<Expense>> e o caso de uso acessa expenses.Count, configurar o mock para devolver null pode produzir NullReferenceException e representar uma situação que não faz parte do contrato normal.

Não se deve preencher o cenário de sucesso vazio com null simplesmente porque não há dados.

## 19. Por que o builder Collection não é usado no cenário vazio?

Na aula 199, ExpenseBuilder.Collection garantia uma coleção com pelo menos um elemento, normalizando a quantidade zero para um.

A intenção de Success_Empty é precisamente fornecer uma lista com zero despesas.

```csharp
var expenses = new List<Expense>();
```

Portanto, no teste de ausência de dados, construir a lista vazia explicitamente é mais direto e respeita o contrato.

Nem todo helper é adequado para todos os cenários. É preciso compreender seus invariantes antes de reutilizá-lo.

## 20. Sintaxe de inicialização simplificada: []

A sintaxe mostrada pela IDE é uma collection expression, introduzida no C# 12.

```csharp
List<Expense> first = new List<Expense>();

List<Expense> second = new();

List<Expense> third = [];
```

As três declarações criam listas vazias adequadas ao cenário.

Também é possível usar:

```csharp
byte[] bytes = [];

byte[] otherBytes = Array.Empty<byte>();
```

A expressão [] depende de um tipo de destino compatível. Em C# 12, não se pode utilizá-la simplesmente como var items = []; porque não há um tipo de destino inferível dessa expressão isolada.

Na chamada CreateUseCase(user, []), o tipo é determinado pelo parâmetro List<Expense>.

A sugestão do Visual Studio é uma possibilidade de simplificação; não é uma correção obrigatória de um erro.

## 21. O que as assertions unitárias comprovam?

| Assertion | Resultado esperado |
|---|---|
| NotBeNullOrEmpty() | Array não nulo, com pelo menos um byte |
| BeEmpty() | Coleção/array vazio; null não é uma coleção vazia válida para essa assertion |

Se Execute lançar uma exceção, o teste assíncrono falha antes mesmo de alcançar a assertion.

Por isso, Success_Empty significa uma execução bem-sucedida com ausência de bytes, e não uma execução que lançou um erro.

A assertion NotBeNullOrEmpty é adequada como teste inicial, mas aceitaria qualquer sequência de bytes não vazia, inclusive bytes que não representam um documento válido.

## 22. Complemento: validar o formato do arquivo

Uma melhoria simples para PDF seria verificar o prefixo esperado:

```csharp
var result = await useCase.Execute(month);

result.Should().NotBeNullOrEmpty();

var signature = Encoding.ASCII.GetString(
    result,
    0,
    Math.Min(result.Length, 5));

signature.Should().Be("%PDF-");
```

Adicionar System.Text para Encoding. A verificação do cabeçalho é somente uma evidência superficial; um arquivo corrompido pode começar com %PDF-.

Para Excel, não basta verificar um prefixo ZIP: XLSX é um pacote Office Open XML que utiliza estrutura ZIP, mas nem todo ZIP é uma planilha.

Uma verificação mais forte consiste em abrir o arquivo com uma biblioteca apropriada.

O professor não acrescenta essas assertions nesta aula.

## 23. Complemento: abrir e verificar o Excel

Como o projeto utiliza ClosedXML, um teste complementar pode abrir os bytes gerados:

```csharp
var result = await useCase.Execute(month);

result.Should().NotBeNullOrEmpty();

using var stream = new MemoryStream(result);

using var workbook = new XLWorkbook(stream);

workbook.Worksheets.Should().NotBeEmpty();
```

Importar ClosedXML.Excel.

Depois, conforme o layout do relatório estudado, verificar a existência da worksheet, os cabeçalhos, os títulos das despesas, os valores numéricos e o total.

Evitar comparar o arquivo XLSX inteiro byte a byte quando metadados, timestamps ou detalhes da serialização podem variar sem alterar o comportamento relevante.

Essa verificação seria além do teste básico apresentado pelo professor.

## 24. Complemento: verificar o conteúdo do PDF

Para um teste mais rigoroso, pode-se usar uma biblioteca capaz de abrir e interpretar o PDF gerado.

Possíveis verificações:

- abertura sem erro de formato;
- número de páginas esperado;
- nome do usuário no relatório;
- data de referência;
- títulos e valores das despesas;
- total calculado.

A leitura de texto de um PDF pode depender da codificação, do layout, das fontes e de como o documento foi montado. Comparações precisam considerar essas características.

O teste unitário da aula não confirma nenhum desses elementos. Ele confirma apenas o retorno de bytes não vazios.

## 25. Da unidade para a integração

No teste de integração, o caso de uso não recebe o repositório mockado configurado diretamente pelo teste.

```text
Teste de integração
    |
    +-- HttpClient / DoGet
    |
    +-- ASP.NET Core de testes
          ├── autenticação JWT
          ├── autorização por role
          ├── model binding de month
          ├── controller
          ├── caso de uso
          ├── repositório EF Core
          ├── banco EF Core InMemory
          └── geração do PDF/XLSX
                |
                +-- resposta HTTP
```

A infraestrutura integra mais camadas reais da aplicação.

A expressão oral "banco real na memória" significa, neste contexto, que o teste trabalha com o DbContext e o armazenamento de teste em vez de simular diretamente o repositório. O provedor InMemory, contudo, não é equivalente a um SGBD relacional de produção.

## 26. Reutilizando a preparação da Aula 204

A factory passa a disponibilizar:

| Manager | Dados |
|---|---|
| User_Team_Member | Usuário e token do membro |
| User_Admin | Usuário e token do administrador |
| Expense_Team_Member | Despesa associada ao membro |
| Expense_Admin | Despesa associada ao admin |

As despesas são geradas pelo Bogus e inseridas no banco de testes.

O método GetId já disponibilizava a identificação da despesa. Agora o sucesso de relatório exige conhecer também seu período.

## 27. Por que não usar DateTime.Today na integração?

O builder de despesas utiliza uma regra como:

```csharp
.RuleFor(expense => expense.Date, faker => faker.Date.Past())
```

Isso produz uma data anterior, que pode pertencer a outro mês.

Exemplo:

```text
Mês atual: dezembro
Despesa do admin: setembro
GET /api/report/pdf?month=dezembro
    -> nenhuma despesa do admin naquele mês
    -> 204, conforme o contrato de relatório vazio
```

Nesse cenário, esperar 200 seria um erro no teste.

Diferentemente da unidade com It.IsAny<DateOnly>(), o teste de integração executa a consulta de despesas do mês solicitado. Por isso, a data precisa corresponder ao seeding real.

## 28. Novo getter no ExpenseIdentityManager

A aula acrescenta um método ao manager para expor a data real da despesa.

```csharp
public class ExpenseIdentityManager
{
    private readonly Expense _expense;

    public ExpenseIdentityManager(Expense expense)
    {
        _expense = expense;
    }

    public long GetId() => _expense.Id;

    public DateTime GetDate() => _expense.Date;
}
```

GetDate é uma normalização representativa da descrição oral. O retorno DateTime acompanha o tipo da entidade nas aulas anteriores.

A ideia é recuperar precisamente a data gerada, em vez de tentar adivinhar seu mês.

```csharp
var expenseDate = factory.Expense_Admin.GetDate();
```

O getter não cria uma nova despesa nem consulta outra tabela. Ele expõe um dado da entidade armazenada no manager.

## 29. FilterByMonth seleciona um período, não um único dia

O parâmetro month é um DateOnly, mesmo que represente um mês inteiro para o caso de uso.

O repositório estudado utiliza seu ano e mês para calcular o intervalo e filtrar as despesas.

```text
Data informada: 2024-05-17
Mês de referência: maio de 2024

Início do período: 2024-05-01 00:00:00
Fim exclusivo do período: 2024-06-01 00:00:00
```

A forma com fim exclusivo é um exemplo de intervalo robusto, já discutido anteriormente; não afirma que o professor alterou o filtro nesta aula.

O ponto fundamental é que uma data pertencente ao mês da despesa permite solicitar o período correto.

## 30. Formatação com Y na interpolação de strings

O professor utiliza o especificador de formato padrão Y ao construir a URI:

```csharp
var date = new DateTime(2024, 5, 17, 14, 30, 0);

var month = $"{date:Y}";
```

Esse trecho utiliza a sintaxe {expressão:formato}.

No caso de DateTime, Y corresponde ao padrão de ano e mês da cultura usada na formatação.

A mesma intenção pode ser escrita explicitamente como:

```csharp
var month = date.ToString("Y");
```

Em uma interpolação comum que gera string e não recebe outro provedor de formato, utiliza-se normalmente CultureInfo.CurrentCulture.

Assim, Y não significa devolver literalmente o valor numérico do ano, nem representa o padrão yyyy-MM.

## 31. d, D, y, Y e formatos customizados

Os especificadores padrão têm distinções importantes.

Para 17 de maio de 2024, exemplos típicos:

| Formato | Finalidade | Exemplo en-US | Exemplo pt-BR |
|---|---|---|---|
| d | Data curta | 5/17/2024 | 17/05/2024 |
| D | Data longa | Friday, May 17, 2024 | sexta-feira, 17 de maio de 2024 |
| Y ou y | Ano e mês | May 2024 | maio de 2024 |
| yyyy-MM-dd | Formato personalizado numérico | 2024-05-17 | 2024-05-17 |
| yyyy-MM | Ano e mês numéricos | 2024-05 | 2024-05 |

Os formatos culturais apresentados são exemplos, não garantias literais em todos os ambientes; os padrões podem variar com as configurações e dados de globalização.

Quando y aparece sozinho, é um especificador padrão equivalente a Y. Em uma expressão de formato personalizada, como yyyy, os caracteres minúsculos y representam componentes do ano.

Diferentes formatos de apresentação não alteram a data original.

## 32. Por que apenas o ano e o mês bastaram na demonstração?

O professor informa que a API consegue converter o valor textual de ano e mês em DateOnly, assumindo o primeiro dia do mês na situação demonstrada.

Então, por exemplo, uma string como May 2024 pode ser interpretada como 2024-05-01 em uma configuração de parsing compatível.

O repositório não precisa do dia exato da despesa, pois filtra o mês completo.

**Precisão técnica:** esse resultado depende do formato, da cultura e do mecanismo de binding/parsing. Não é uma garantia universal de que DateOnly aceitará qualquer combinação textual de ano e mês.

O professor testou e demonstrou que a configuração utilizada na aula aceita a requisição gerada. Para um contrato HTTP robusto, convém declarar um formato de data inequívoco.

## 33. Complemento: cultura da query string e formato invariável

O ASP.NET Core MVC utiliza, por padrão, provedores de rota e query string com cultura invariável. O header Accept-Language pode selecionar o idioma da aplicação, mas não torna automaticamente toda conversão de query string dependente desse idioma.

Considere:

```csharp
var date = new DateTime(2024, 5, 17);

// Resultado dependente da cultura:
var displayMonth = date.ToString("Y");

// Resultado estável para a API:
var apiMonth = new DateOnly(date.Year, date.Month, 1)
    .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
```

Uma opção mais robusta seria:

```csharp
var uri = $"api/report/pdf?month={apiMonth}";
```

Isso transmite 2024-05-01, que representa claramente o primeiro dia do período.

Separar:

- **formatação para humanos:** Y, D e outros padrões culturais;
- **formatação para integração:** formato numérico acordado no contrato, cultura invariável e codificação adequada da URL.

O código principal da aula mantém Y para reproduzir a demonstração; a alternativa invariável é um complemento identificado.

## 34. Construção da URL e codificação de query

A URI contém a base, o segmento do formato e o parâmetro month.

```csharp
private const string METHOD = "api/report";

var uri = $"{METHOD}/pdf?month={expenseDate:Y}";
```

Em uma cultura cujo padrão Y inclui espaços ou caracteres especiais, é importante codificar corretamente os valores da query.

Uma forma de fazê-lo de maneira explícita seria:

```csharp
var month = expenseDate.ToString("Y");

var uri = $"{METHOD}/pdf?month={Uri.EscapeDataString(month)}";
```

Isso cuida da codificação do valor, mas não resolve a ambiguidade cultural do formato Y. Combinar formato invariável e construção/codificação apropriada da query oferece uma solução mais estável.

Utilizar QueryHelpers.AddQueryString é outra possibilidade quando a referência correspondente está disponível no projeto.

## 35. Preparando GenerateExpensesReportsTest

Relembrando o helper DoGet:

```csharp
protected async Task<HttpResponseMessage> DoGet(
    string requestUri,
    string token,
    string culture = "en")
{
    AuthorizeRequest(token);

    ChangeRequestCulture(culture);

    return await _httpClient.GetAsync(requestUri);
}
```

A nova classe pode reutilizar a fixture e guardar as credenciais e a data da despesa do administrador:

```csharp
public class GenerateExpensesReportsTest
    : CashFlowClassFixture
{
    private const string METHOD = "api/report";

    private readonly string _adminToken;
    private readonly string _teamMemberToken;
    private readonly DateTime _expenseDate;

    public GenerateExpensesReportsTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        _adminToken = factory.User_Admin.GetToken();
        _teamMemberToken =
            factory.User_Team_Member.GetToken();

        _expenseDate = factory.Expense_Admin.GetDate();
    }

    // Os quatro métodos de teste.
}
```

Os identificadores dos campos e getters são representativos. O ponto confirmado é a utilização do token da role apropriada e da data que existe no banco para a despesa de referência.

A base api/report vem das rotas do controller: pdf e excel são segmentos adicionais.

## 36. Success_Pdf — integração

```csharp
[Fact]
public async Task Success_Pdf()
{
    using var result = await DoGet(
        requestUri: $"{METHOD}/pdf?month={_expenseDate:Y}",
        token: _adminToken);

    result.StatusCode.Should().Be(HttpStatusCode.OK);

    result.Content.Headers.ContentType
        .Should().NotBeNull();

    result.Content.Headers.ContentType!.MediaType
        .Should().Be(MediaTypeNames.Application.Pdf);
}
```

Imports comuns:

```csharp
using System.Net;
using System.Net.Mime;
using FluentAssertions;
using Xunit;
```

O teste utiliza a despesa inserida para o administrador e sua credencial válida.

Espera HTTP 200 e a declaração de media type application/pdf.

## 37. Success_Excel — integração

```csharp
[Fact]
public async Task Success_Excel()
{
    using var result = await DoGet(
        requestUri: $"{METHOD}/excel?month={_expenseDate:Y}",
        token: _adminToken);

    result.StatusCode.Should().Be(HttpStatusCode.OK);

    result.Content.Headers.ContentType
        .Should().NotBeNull();

    result.Content.Headers.ContentType!.MediaType
        .Should().Be(MediaTypeNames.Application.Octet);
}
```

A estrutura acompanha o teste PDF, mas alteram-se:

- a rota do endpoint para excel;
- a expectativa de media type para application/octet-stream.

O professor utiliza a constante Application.Octet porque ela corresponde ao contrato implementado no controller do CashFlow.

## 38. De onde vem o Content-Type?

O controller utiliza o retorno de arquivo do ASP.NET Core:

```csharp
// PDF
return File(
    file,
    MediaTypeNames.Application.Pdf,
    "report.pdf");

// Excel
return File(
    file,
    MediaTypeNames.Application.Octet,
    "report.xlsx");
```

File fornece ao framework os bytes, o tipo de mídia e o nome sugerido para download.

A propriedade result.Content.Headers.ContentType representa o cabeçalho Content-Type do conteúdo da resposta HTTP.

```text
HttpResponseMessage
├── StatusCode
├── Headers
└── Content
    ├── Headers
    │   └── ContentType
    │       └── MediaType
    └── bytes do conteúdo
```

Content-Type descreve o formato anunciado para a representação. Não é uma inspeção do conteúdo.

## 39. MediaTypeNames.Application.Pdf e Octet

| Constante ou tipo | Valor | Significado |
|---|---|---|
| MediaTypeNames.Application.Pdf | application/pdf | Representação PDF |
| MediaTypeNames.Application.Octet | application/octet-stream | Conteúdo binário genérico |
| Media type específico XLSX | application/vnd.openxmlformats-officedocument.spreadsheetml.sheet | Planilha Office Open XML |

O uso de application/octet-stream pode ser válido para oferecer um arquivo binário para download, mas não identifica especificamente uma planilha XLSX.

**Complemento:** um contrato mais descritivo para o Excel poderia utilizar o tipo de mídia registrado para XLSX.

Se o controller for alterado, o teste deve acompanhar conscientemente o novo contrato; não basta trocar apenas a assertion.

No material desta aula, mantém-se Application.Octet porque é o comportamento realmente demonstrado.

## 40. Por que comparar MediaType e não o ContentType inteiro?

ContentType é representado por MediaTypeHeaderValue e pode incluir parâmetros, por exemplo:

```text
Content-Type: text/plain; charset=utf-8
```

MediaType é somente a parte que identifica o formato, neste exemplo text/plain.

Comparar a propriedade MediaType permite testar o tipo central sem exigir que outros parâmetros do cabeçalho sejam idênticos.

O controller dos relatórios fornece valores simples como application/pdf e application/octet-stream.

A comparação das constantes evita duplicar strings literais, mas ainda depende de o valor anunciado corresponder à intenção do contrato.

## 41. Por que ContentType é nullable?

Nem toda resposta HTTP possui um cabeçalho Content-Type.

A propriedade pode ser null, inclusive em respostas sem representação ou quando o servidor não preencheu o cabeçalho.

```csharp
result.Content.Headers.ContentType
    .Should().NotBeNull();
```

Essa assertion torna explícito que o cenário de sucesso de download espera um tipo de mídia anunciado.

Se o valor for null, FluentAssertions falha nessa linha. A execução normal do teste não deve prosseguir para MediaType.

A análise estática do compilador, entretanto, não necessariamente reconhece que uma chamada de assertion de uma biblioteca estabelece uma condição de nulabilidade para um acesso posterior à propriedade.

## 42. O operador null-forgiving: !

```csharp
result.Content.Headers.ContentType!.MediaType
    .Should().Be(MediaTypeNames.Application.Pdf);
```

O operador ! pós-fixado informa ao compilador que o desenvolvedor assume que a expressão anterior não é nula.

A instrução não adiciona verificação em runtime. Por exemplo:

```csharp
string? value = null;

// O operador não cria uma instância de string.
Console.WriteLine(value!.Length);
```

Esse acesso continua podendo lançar NullReferenceException.

No caso do teste, o professor utiliza ! após já ter afirmado NotBeNull com FluentAssertions.

Isso elimina o aviso de nulabilidade que aparece na IDE, sem alterar o valor da propriedade.

## 43. Complemento: uma alternativa sem suprimir o aviso

Armazenar o cabeçalho em variável local e usar acesso condicional:

```csharp
var contentType = result.Content.Headers.ContentType;

contentType.Should().NotBeNull();

(contentType?.MediaType)
    .Should().Be(MediaTypeNames.Application.Pdf);
```

A segunda assertion recebe o tipo de mídia ou null. A primeira garante que a ausência do cabeçalho produza uma mensagem de falha específica.

Outra possibilidade é usar Assert.NotNull(contentType) do xUnit, quando a versão utilizada possui anotação de nulabilidade adequada, ou um guard explícito:

```csharp
var contentType = result.Content.Headers.ContentType
    ?? throw new InvalidOperationException(
        "A resposta de sucesso não possui Content-Type.");

contentType.MediaType.Should()
    .Be(MediaTypeNames.Application.Pdf);
```

As alternativas acima são complementos. O professor utilizou FluentAssertions com NotBeNull e, depois, null-forgiving.

## 44. Autenticação e autorização no relatório

Relembrando a regra de acesso implementada na aula 195:

```csharp
[Authorize(Roles = Roles.ADMIN)]
public class ReportController : ControllerBase
{
    // Endpoints PDF e Excel.
}
```

Autenticação verifica a identidade apresentada pelo token.

Autorização avalia se essa identidade satisfaz a política exigida pela rota.

O membro do time tem um JWT válido, mas não possui a role de administrador. Esse é exatamente o cenário de autorização negativa que se quer testar.

## 45. Error_Forbidden_Pdf

```csharp
[Fact]
public async Task Error_Forbidden_Pdf()
{
    using var result = await DoGet(
        requestUri: $"{METHOD}/pdf?month={_expenseDate:Y}",
        token: _teamMemberToken);

    result.StatusCode.Should()
        .Be(HttpStatusCode.Forbidden);
}
```

A rota e o período continuam válidos. A mudança intencional é o token do usuário membro do time.

Com as regras do CashFlow, o resultado esperado é HTTP 403 Forbidden.

A escolha de uma data de referência válida é mantida por consistência; no fluxo padrão de autorização, o pedido é bloqueado antes da execução da action.

## 46. Error_Forbidden_Excel

```csharp
[Fact]
public async Task Error_Forbidden_Excel()
{
    using var result = await DoGet(
        requestUri: $"{METHOD}/excel?month={_expenseDate:Y}",
        token: _teamMemberToken);

    result.StatusCode.Should()
        .Be(HttpStatusCode.Forbidden);
}
```

O mesmo requisito protege o Excel.

É importante testar ambos os endpoints: uma alteração de configuração poderia, por exemplo, permitir acesso indevido em um formato enquanto o outro continua protegido.

A forma exata de nomear os testes negativos é ilustrativa. A transcrição confirma dois métodos que esperam 403 com token de membro.

## 47. HTTP 200, 204, 401 e 403

| Status | Significado no contrato estudado |
|---|---|
| 200 OK | Administrador autenticado recebe um relatório disponível |
| 204 No Content | Consulta autorizada sem bytes de relatório |
| 401 Unauthorized | Credencial ausente ou inválida, no esquema JWT configurado |
| 403 Forbidden | Usuário autenticado sem a permissão exigida |

A aula verifica diretamente 200 e 403 para PDF e Excel. Os cenários HTTP 204 e 401 são complementares nesta gravação, mesmo que o contrato já os preveja.

Embora o nome de 401 seja Unauthorized, na prática do esquema estudado ele é o desafio de autenticação. O 403 corresponde à autenticação reconhecida com autorização insuficiente.

Não confundir 403 com o cenário unitário de lista vazia, que é uma conclusão normal do caso de uso.

## 48. O que 403 comprova e o que não comprova?

No ambiente e configuração demonstrados, o status 403 é evidência de que o sistema rejeitou a requisição autenticada do membro sem a role esperada.

O comportamento normal do middleware de autorização ASP.NET Core é impedir a execução do endpoint quando a política não é satisfeita.

Todavia, uma assertion de status HTTP, isoladamente, não inspeciona todas as chamadas internas nem prova ausência absoluta de efeitos colaterais.

Se o contrato exigir comprovação direta de que o caso de uso não foi chamado, seria possível instrumentar uma dependência de teste e verificar a ausência de invocações.

Isso seria um complemento, não uma verificação realizada pelo professor.

## 49. Resultado do debug

O professor demonstra dois testes individualmente antes da execução da suíte.

| Teste demonstrado | Evidência relatada |
|---|---|
| Negativo com token do membro | Status 403 Forbidden |
| Sucesso Excel com token admin | Status 200 OK e ContentType não nulo, MediaType application/octet-stream |

No teste Excel, remove temporariamente o operador ! para mostrar o aviso de nulabilidade e o recoloca após a explicação.

Não são mostrados, individualmente, todos os outros métodos no debugger. Eles integram a execução completa apresentada ao final.

## 50. Complemento: HTTP 204 para relatórios sem despesas

Os testes unitários Success_Empty verificam byte[] vazio. Na camada HTTP, o controller deve transformar esse resultado em NoContent.

Exemplo de cenário adicional:

```csharp
// Escolher um mês comprovadamente vazio no seeding.
var emptyMonth = new DateOnly(2000, 1, 1)
    .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

using var result = await DoGet(
    requestUri: $"{METHOD}/pdf?month={emptyMonth}",
    token: _adminToken);

result.StatusCode.Should()
    .Be(HttpStatusCode.NoContent);

var bytes = await result.Content.ReadAsByteArrayAsync();

bytes.Should().BeEmpty();
```

O mês de janeiro de 2000 é apenas ilustrativo: o teste deve garantir que efetivamente não existam despesas naquele período.

Não se deve exigir que Content-Type exista em uma resposta 204 sem conteúdo.

Esse teste também pode ser aplicado ao Excel. Nenhum dos dois foi implementado nesta aula.

## 51. Complemento: HTTP 401 sem credencial

Para testar autenticação, utilizar uma requisição que não inclua o token ou que contenha credencial inválida.

O helper DoGet exige um parâmetro token. Isso não significa que o valor recebido seja automaticamente válido.

É necessário verificar que o cliente realmente esteja sem um header Authorization quando esse for o objetivo do cenário; a versão de AuthorizeRequest discutida na aula 198 não limpava necessariamente um header antigo ao receber string vazia.

Uma solução de teste pode usar um novo HttpClient sem credenciais para enviar o GET ou configurar explicitamente a ausência de Authorization.

Esse cenário é complementar; os dois testes negativos apresentados são de 403 para um membro autenticado.

## 52. Complemento: validar os bytes recebidos pela API

O teste de integração apresentado verifica os metadados da resposta, mas não verifica se o corpo contém dados.

Uma melhoria seria, após as assertions existentes:

```csharp
var file = await result.Content.ReadAsByteArrayAsync();

file.Should().NotBeNullOrEmpty();
```

Uma resposta poderia, em tese, devolver 200 e declarar application/pdf com um corpo incorreto ou vazio.

Para maior confiança, abrir o conteúdo com um leitor apropriado, verificar a estrutura do documento e validar os dados.

Também pode-se verificar Content-Disposition e o nome esperado do arquivo, considerando as propriedades FileName e FileNameStar conforme o contrato e a codificação.

Não inferir que o arquivo é válido unicamente porque o Content-Type foi declarado corretamente.

## 53. Complemento: teste de isolamento por proprietário no relatório

A role ADMIN permite gerar o relatório, mas não autoriza automaticamente consultar despesas de outros usuários no CashFlow.

Um teste robusto de integração poderia:

1. preparar uma despesa do administrador com título e valor conhecidos;
2. preparar outra despesa, pertencente ao membro, no mesmo mês;
3. chamar o endpoint com o token de admin;
4. abrir o relatório;
5. verificar a presença da própria despesa e a ausência da despesa do membro;
6. verificar que os totais incluem apenas as despesas permitidas.

Apenas esperar HTTP 200 não detecta uma consulta que devolve todas as despesas do banco.

Preparar os dois usuários e suas despesas na aula 204 possibilita esse cenário, mas o professor ainda não o implementa no conjunto de assertions da aula 205.

## 54. Por que uma única classe de integração?

O professor opta por GenerateExpensesReportsTest contendo os testes dos dois formatos.

A geração de um relatório utiliza a mesma infraestrutura HTTP, os mesmos dados de teste e operações de leitura.

Na configuração estudada, a classe herda CashFlowClassFixture, que implementa:

```csharp
IClassFixture<CustomWebApplicationFactory>
```

O xUnit cria uma instância da fixture para compartilhar entre os testes da classe. Não é necessário iniciar outra factory simplesmente para chamar uma rota diferente do mesmo controller.

```text
Uma classe de integração
    └── CustomWebApplicationFactory
        ├── host de testes
        ├── seeding
        ├── ambiente de armazenamento de teste
        ├── Success_Pdf
        ├── Success_Excel
        ├── Error_Forbidden_Pdf
        └── Error_Forbidden_Excel
```

Essa organização procura reduzir custos de inicialização, preparação e descarte.

## 55. Fixture compartilhada não significa instância de teste compartilhada

O xUnit cria novas instâncias da classe de teste para cada teste, enquanto a class fixture pode ser compartilhada por essas instâncias.

```text
Instância de teste 1 ─┐
Instância de teste 2 ─┤
Instância de teste 3 ─┼─> mesma class fixture
Instância de teste 4 ─┘
```

Portanto:

- os campos privados da classe de teste são inicializados em cada instância;
- a factory pode ser compartilhada;
- o armazenamento de teste pode persistir durante o ciclo de vida da fixture;
- não é obrigatório que o HttpClient seja a mesma instância entre os testes;
- cada requisição pode ter seu próprio escopo de DI e DbContext.

Ter duas classes com IClassFixture normalmente cria duas instâncias de fixture. Se haverá dois bancos independentes, depende da implementação da factory, dos nomes/raízes do InMemory e dos recursos compartilhados. Não é uma garantia automática do xUnit.

## 56. Leitura compartilhada, efeitos colaterais e paralelismo

Os quatro testes deste grupo consultam dados para gerar relatórios e verificam autorização. Isso torna o compartilhamento de um seeding adequado ao desenho mostrado.

Contudo, compartilhar uma fixture não exige que os testes dependam da ordem em que são executados.

Na configuração usual do xUnit do curso, métodos da mesma coleção de testes não executam em paralelo entre si; coleções distintas podem executar em paralelo, conforme a versão e as configurações. Por padrão, cada classe integra sua própria coleção quando não há agrupamento explícito.

| Estratégia | Vantagem | Atenção |
|---|---|---|
| Uma classe com fixture | Reutiliza ambiente | Evitar dependência de estado alterado |
| Classes separadas | Organização por formato | Pode duplicar custos de inicialização |
| Collection fixture | Compartilha fixture entre classes agrupadas | Pode restringir paralelismo; exige cuidado com estado |
| Fixture nova por cenário quando necessário | Forte isolamento | Maior custo de inicialização |

Agrupar PDF e Excel é uma decisão razoável para esse contexto, não uma regra universal.

Se no futuro os relatórios passarem a modificar estados persistentes, será preciso revisar a estratégia de isolamento.

## 57. Complemento: parametrizar cenários repetidos

A estrutura de sucesso e erro é bastante semelhante para os dois formatos. Uma alternativa seria usar Theory, preservando a parametrização clara:

```csharp
[Theory]
[InlineData("pdf", "application/pdf")]
[InlineData("excel", "application/octet-stream")]
public async Task Success(
    string format,
    string expectedMediaType)
{
    using var result = await DoGet(
        requestUri: $"{METHOD}/{format}?month={_expenseDate:Y}",
        token: _adminToken);

    result.StatusCode.Should().Be(HttpStatusCode.OK);

    result.Content.Headers.ContentType.Should().NotBeNull();

    result.Content.Headers.ContentType!.MediaType
        .Should().Be(expectedMediaType);
}
```

Da mesma forma, um teste de autorização poderia receber o segmento pdf ou excel.

O professor utiliza quatro métodos separados, facilitando a demonstração. A parametrização é uma alternativa de organização, não uma alteração comprovada da aula.

A quantidade de métodos de teste pode ser reduzida sem reduzir a quantidade de casos executados: cada linha de InlineData gera um caso.

## 58. O que os oito novos métodos realmente cobrem?

| Evidência | Cobertura | Limite |
|---|---|---|
| Unitário com despesas — PDF/Excel | Geração de algum conteúdo binário | Não valida estrutura, dados ou aparência |
| Unitário sem despesas — PDF/Excel | Array vazio conforme contrato | Não valida tradução para HTTP 204 |
| Integração admin — PDF/Excel | HTTP 200 e Content-Type | Não abre ou analisa corpo do arquivo |
| Integração membro — PDF/Excel | HTTP 403 com token esperado | Não instrumenta dependências nem inspeciona arquivo |

Ainda há valor nesses testes básicos: detectam regressões importantes de execução, contrato e autorização.

É igualmente importante compreender seus limites para não assumir que uma suíte verde comprova toda a corretude dos relatórios.

## 59. Resultado final da execução

A contagem demonstrada na aula anterior à preparação era de 83 casos aprovados (aula 203). A aula 204 não informou nova execução completa.

Na aula 205, o professor informa:

| Informação | Resultado demonstrado |
|---|---:|
| Total de testes | 91 |
| Aprovados | 91 |
| Reprovados | 0 |

A diferença de oito casos em relação aos 83 coincide com quatro métodos de teste unitário e quatro de integração apresentados, todos sem parametrização verbalizada.

O Test Explorer confirma a aprovação dos grupos de UseCases, WebAPI e Validators.

Os números são da demonstração em vídeo/transcrição, não de uma execução independente desta documentação.

## 60. Exercícios de revisão

1. Qual é a diferença entre byte[] vazio e byte[] nulo?
2. Por que os testes de relatório sem despesas são chamados de Success_Empty?
3. Por que o mock de FilterByMonth aceita DateTime.Today convertido para DateOnly, mesmo quando as despesas pertencem a outro mês?
4. Por que DateTime.Today não garante sucesso no teste de integração?
5. O que DateOnly.FromDateTime faz? Ele converte fusos horários?
6. O que significa a expressão [] passada ao CreateUseCase? Por que var x = []; não funciona sem tipo alvo em C# 12?
7. Qual a diferença entre os formatos D, Y e yyyy-MM-dd?
8. Por que Y pode causar problemas em uma query string?
9. O que NotBeNullOrEmpty prova sobre um relatório PDF?
10. Qual é o papel de Content-Type.MediaType?
11. Por que application/octet-stream não identifica especificamente XLSX?
12. O que o operador ! faz após a assertion NotBeNull?
13. Qual status é esperado para um membro autenticado que não possui a role ADMIN?
14. Por que 403 difere de 401?
15. Por que o professor reuniu PDF e Excel em uma classe de integração?
16. Por que 91 testes aprovados não garantem que todos os relatórios estejam corretos?
17. Como fortalecer a verificação de isolamento por proprietário?

### Respostas comentadas

1. O primeiro existe e tem comprimento zero; o segundo não referencia um array.
2. Ausência de dados é um retorno legítimo do caso de uso, sem exceção.
3. It.IsAny<DateOnly>() corresponde a qualquer data do tipo, devolvendo a lista previamente configurada.
4. A consulta de integração usa a data real persistida, que pode estar em outro mês.
5. Extrai a parte de calendário do DateTime informado, sem realizar conversão de fuso.
6. É uma expressão de coleção vazia, convertida para List<Expense> a partir do tipo esperado. Isoladamente não tem tipo natural que permita essa inferência em C# 12.
7. D é data longa dependente de cultura; Y é ano e mês dependente de cultura; yyyy-MM-dd é um formato numérico personalizado.
8. Produz texto de mês/ano dependente de cultura, que pode conter espaços e não ser aceito pelo parser invariável da API.
9. Que existe pelo menos um byte e o array não é nulo; não prova validade estrutural nem conteúdo correto.
10. Identificar o tipo de mídia declarado pela resposta, sem interpretar os bytes.
11. Porque octet-stream é um tipo binário genérico; XLSX possui um tipo de mídia específico.
12. Suprime o aviso estático de nulabilidade; não valida nem corrige o valor em runtime.
13. 403 Forbidden, na configuração JWT e política do CashFlow.
14. 401 está associado à falta de autenticação válida; 403 indica insuficiência de autorização no cenário apresentado.
15. Para aproveitar a mesma fixture e o mesmo ambiente de teste, já que os cenários são essencialmente de leitura.
16. Testes passam quando as expectativas escritas são satisfeitas; comportamentos não verificados podem permanecer incorretos.
17. Criar despesas de usuários distintos no mesmo mês, gerar o relatório do admin e inspecionar a presença/ausência das despesas e o total.

## 61. Mapa mental e conclusão

```text
Testes de relatórios (PDF e Excel)
├── Unitários
│   ├── LoggedUserBuilder
│   ├── ExpensesReadOnlyRepositoryBuilder
│   │   └── FilterByMonth(user, It.IsAny<DateOnly>())
│   ├── Success
│   │   └── ExpenseBuilder.Collection -> NotBeNullOrEmpty
│   └── Success_Empty
│       └── new List<Expense>() ou [] -> BeEmpty
├── Datas
│   ├── DateTime.Today -> meia-noite local
│   ├── DateOnly.FromDateTime -> data
│   ├── Y -> mês e ano culturais
│   └── yyyy-MM-dd invariável -> opção para API
├── Integração
│   ├── Factory com admin e membro
│   ├── Expense_Admin.GetDate() -> mês efetivamente persistido
│   ├── GET /api/report/pdf?month=...
│   │   ├── admin -> 200 + application/pdf
│   │   └── membro -> 403
│   ├── GET /api/report/excel?month=...
│   │   ├── admin -> 200 + application/octet-stream
│   │   └── membro -> 403
│   └── ContentType.NotBeNull() + !
├── Organização
│   ├── duas classes unitárias
│   └── uma classe de integração com fixture compartilhada
└── Resultado demonstrado: 91/91 aprovados
```

A aula encerra a jornada de testes do fluxo de despesas e demonstra que operações de geração de documentos podem ser testadas por seu resultado binário e pelo contrato HTTP.

O principal aprendizado é compreender o nível de evidência de cada assertion. Testar que bytes existem é diferente de comprovar que um documento é válido, contém informações corretas e não divulga dados de outro usuário. Testar 403 é diferente de testar o sucesso da geração. E fazer um teste unitário com uma data flexível é diferente de consultar uma base de teste que realmente filtra por mês.

## Referências e continuidade

- [Aula 122 — Relatório Excel e File](122_Relatorio_Excel_Stream_MemoryStream_SaveAs_ToArray_Download_Swagger_Postman.md)
- [Aula 123 — FilterByMonth](123_Relatorio_Excel_FilterByMonth_DateTime_DaysInMonth_LINQ_Where_OrderBy_ThenBy.md)
- [Aula 128 — Relatório PDF e FromQuery](128_Relatorio_PDF_Parte_1_Endpoint_GET_FromQuery_UseCase_DI_Application_Pdf.md)
- [Aula 195 — Autorização de relatórios](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md)
- [Aula 199 — ExpenseBuilder e DoGet](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md)
- [Aula 201 — Identity Managers](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md)
- [Aula 202 — Fixtures e isolamento](202_Testes_DeleteExpense_NotThrowAsync_DoDelete_HTTP204_404_xUnit_Fixtures_Paralelismo_Isolamento.md)
- [Aula 204 — Preparação dos testes de relatório](204_Preparacao_Testes_Relatorios_FilterByMonth_It_IsAny_DateOnly_Roles_Seeding_IDs_FromQuery_HTTP.md)
- [Microsoft Learn — DateTime.Today](https://learn.microsoft.com/dotnet/api/system.datetime.today)
- [Microsoft Learn — DateOnly.FromDateTime](https://learn.microsoft.com/dotnet/api/system.dateonly.fromdatetime)
- [Microsoft Learn — Formatos padrão de data e hora](https://learn.microsoft.com/dotnet/standard/base-types/standard-date-and-time-format-strings)
- [Microsoft Learn — Formatos personalizados de data e hora](https://learn.microsoft.com/dotnet/standard/base-types/custom-date-and-time-format-strings)
- [Microsoft Learn — Expressões de coleção](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/collection-expressions)
- [Microsoft Learn — Operador null-forgiving](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/null-forgiving)
- [Microsoft Learn — Model binding: globalização das rotas e query strings](https://learn.microsoft.com/aspnet/core/mvc/models/model-binding#globalization-behavior-of-model-binding-route-data-and-query-strings)
- [Microsoft Learn — MediaTypeNames.Application.Octet](https://learn.microsoft.com/dotnet/api/system.net.mime.mediatypenames.application.octet)
- [IANA — Registro de media types](https://www.iana.org/assignments/media-types/media-types.xhtml)
- [Microsoft Learn — Autorização por roles](https://learn.microsoft.com/aspnet/core/security/authorization/roles)
- [Microsoft Learn — Autenticação JWT e respostas 401/403](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication)
- [Microsoft Learn — Estratégias de teste do EF Core](https://learn.microsoft.com/ef/core/testing/choosing-a-testing-strategy)
- [xUnit — Compartilhamento de contexto entre testes](https://xunit.net/docs/shared-context)
- [xUnit — Execução de testes em paralelo](https://xunit.net/docs/running-tests-in-parallel)
