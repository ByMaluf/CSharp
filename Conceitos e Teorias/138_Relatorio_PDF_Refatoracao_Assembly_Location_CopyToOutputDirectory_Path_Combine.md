# Aula 138 — Relatório PDF (parte 11): refatoração, arquivos de saída, Assembly.Location e Path.Combine

> **Contexto:** na aula 137, o professor corrigiu a largura da segunda coluna da identificação, centralizou a saudação verticalmente e acrescentou espaçamentos de 40 pontos ao parágrafo do resumo. O relatório já é gerado e baixado, mas Execute concentra muitos detalhes de composição e a foto depende de um caminho absoluto da máquina do professor.
>
> **Objetivos:** extrair métodos auxiliares, distribuir a imagem junto da aplicação e construir seu caminho em tempo de execução de forma independente do caminho de desenvolvimento.
>
> **Resultado observado:** dois métodos privados são extraídos, a imagem profilephoto.png é movida para Logo na raiz da Application, Copy to Output Directory é configurado como Copy Always, o caminho é construído com Assembly.Location, Path.GetDirectoryName e Path.Combine e o PDF é baixado e aberto com sucesso.
>
> **Fidelidade:** transcrição de 14min36s, lida integralmente. Os nomes CreateHeaderWithProfilePhotoAndName e CreateTotalExpensesSection são reconstruções dos nomes narrados. A capitalização dos identificadores auxiliares e do nome da imagem deve acompanhar o projeto real. O caminho absoluto original é apenas parcialmente narrado; os caminhos deste material são ilustrativos. Raleway segue como identificação provável da fonte transcrita foneticamente nas aulas anteriores. O professor utiliza uma imagem copiada para o diretório de saída, e não um Embedded Resource. Os complementos sobre MSBuild, publicação, nulidade e segurança são separados da implementação demonstrada.

## 1. Recapitulação

| Aula | Etapa |
|---|---|
| 129–131 | Fontes incorporadas, resolvedor de fontes e leitura de recursos |
| 132 | Document, metadados e fonte padrão |
| 133 | Section, configuração A4 e margens |
| 134 | Parágrafo, título localizado e LINQ Sum |
| 135 | Renderização e primeiro download válido |
| 136 | Tabela com foto e saudação |
| 137 | Larguras, alinhamento e espaçamento |
| 138 | Refatoração e localização portável da imagem |

Antes desta aula, Execute consulta as despesas, cria o documento, prepara a seção, configura a tabela de identificação, constrói o resumo e renderiza o PDF.

Além do crescimento do método, existe uma dependência de um caminho físico específico do computador do instrutor.

```csharp
row.Cells[0].AddImage(@"C:\Exemplo\perfil.png");
```

O caminho é fictício, como nos materiais anteriores. Um caminho dessa natureza não será automaticamente válido em outro computador.

A solução possui duas partes: organização do código e distribuição do arquivo de imagem.

## 2. Refatoração e responsabilidades

Refatorar significa reorganizar a estrutura interna do código sem pretender alterar seu comportamento observável.

O professor recorta os blocos existentes e os transfere para métodos privados, mantendo suas responsabilidades.

A extração é seguida de uma mudança adicional no carregamento da imagem. Essa segunda mudança altera a forma como o recurso é localizado, embora a apresentação pretendida permaneça a mesma.

### Antes

```text
Execute
  ├── Consultar despesas
  ├── Verificar lista vazia
  ├── Criar Document
  ├── Criar Section
  ├── Criar tabela, colunas e linha
  ├── Inserir imagem
  ├── Inserir e formatar saudação
  ├── Criar e formatar parágrafo
  ├── Calcular total
  ├── Inserir título e valor
  └── Renderizar
```

### Depois

```text
Execute
  ├── Consultar despesas
  ├── Verificar lista vazia
  ├── CreateDocument
  ├── CreatePage
  ├── CreateHeaderWithProfilePhotoAndName
  ├── Calcular total
  ├── CreateTotalExpensesSection
  └── RenderDocument
```

Execute passa a expressar a sequência de etapas, delegando os detalhes de cada bloco.

Isso retoma a discussão de Clean Code da aula 137. A vantagem não decorre simplesmente de reduzir o número de linhas: os métodos extraídos precisam representar operações coesas e possuir nomes que comuniquem suas intenções.

Não existe obrigação de transformar cada instrução em uma função independente.

## 3. Primeiro método: identificação visual

O primeiro bloco extraído é a tabela contendo a foto e a saudação.

```csharp
private void CreateHeaderWithProfilePhotoAndName(Section page)
{
    var table = page.AddTable();

    table.AddColumn();
    table.AddColumn("300");

    var row = table.AddRow();

    row.Cells[0].AddImage(@"C:\Exemplo\perfil.png");

    row.Cells[1].AddParagraph("Hey Wellison Arley");

    row.Cells[1].Format.Font = new Font
    {
        Name = FontHelper.RALEWAY_BLACK,
        Size = 16
    };

    row.Cells[1].VerticalAlignment =
        VerticalAlignment.Center;
}
```

Este trecho representa o momento imediatamente posterior à extração, antes da substituição do caminho absoluto.

### Por que receber Section?

A variável page foi criada no método Execute. O método auxiliar precisa de uma referência à mesma Section para adicionar a tabela.

Document e Section são objetos de referência. Ao passar page como parâmetro, o método recebe uma cópia da referência e pode modificar o objeto original.

Não é necessário utilizar ref nem retornar a Section.

### Por que void?

O objetivo do método é acrescentar elementos ao documento, não produzir outro valor para o chamador.

void indica que o método não devolve um resultado.

Isso não significa ausência de efeitos: a tabela é inserida na estrutura do documento.

A chamada fica:

```csharp
CreateHeaderWithProfilePhotoAndName(page);
```

O nome é reconstruído conforme a narração. Apesar de utilizar Header no identificador, a tabela permanece no corpo da seção, não em Section.Headers.

O texto da saudação continua literal e a fotografia continua fixa. Não há implementação de autenticação, consulta do usuário ou personalização dinâmica nesta aula.

## 4. Segundo método: resumo financeiro

O professor também recorta a construção do parágrafo que contém o título localizado e o total.

O método recebe três argumentos:

- Section page.
- DateOnly month.
- decimal totalExpenses.

```csharp
private void CreateTotalExpensesSection(
    Section page,
    DateOnly month,
    decimal totalExpenses)
{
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

    paragraph.AddFormattedText(
        $"{totalExpenses} {CurrencySymbol}",
        new Font
        {
            Name = FontHelper.WORKSANS_BLACK,
            Size = 50
        });
}
```

A aula mantém as configurações visuais das gravações anteriores.

### Por que receber o total e não a lista?

O professor deixa o cálculo em Execute:

```csharp
var totalExpenses = expenses.Sum(expense => expense.Amount);

CreateTotalExpensesSection(page, month, totalExpenses);
```

A responsabilidade do método auxiliar é apresentar o resultado, não consultar ou agregar despesas.

Receber apenas decimal torna explícito quais dados são necessários. O método não precisa depender da entidade Expense nem percorrer a coleção.

É uma decisão de separação de responsabilidades apropriada ao exemplo.

Como complemento, essa separação não exige que toda aplicação calcule totais no caso de uso. Se existirem regras monetárias complexas, elas podem pertencer a um componente de domínio apropriado.

A gravação não introduz novas regras financeiras, arredondamento ou conversão de moedas.

## 5. Referência ambígua: Font e namespaces

Durante a extração dos métodos, o Visual Studio adiciona diretivas using que provocam ambiguidade no tipo Font.

O professor identifica dois tipos com o mesmo nome, provenientes de MigraDoc.DocumentObjectModel e de um namespace relacionado a DocumentFormat, remove a diretiva desnecessária e corrige a referência.

O namespace completo do outro tipo não é reproduzido inequivocamente na narração.

### Por que isso acontece?

Duas bibliotecas podem declarar classes com o mesmo nome simples. Se ambas estiverem disponíveis no contexto, o compilador pode não conseguir determinar qual tipo deve ser utilizado.

O tipo desejado no relatório é:

```csharp
MigraDoc.DocumentObjectModel.Font
```

### Alternativas complementares

Remover a diretiva using desnecessária, como fez o professor.

Ou utilizar o nome qualificado:

```csharp
var font = new MigraDoc.DocumentObjectModel.Font
{
    Size = 16
};
```

Ou criar um alias quando os dois tipos realmente forem necessários:

```csharp
using ReportFont = MigraDoc.DocumentObjectModel.Font;
```

```csharp
var font = new ReportFont
{
    Size = 16
};
```

As duas últimas opções são exemplos adicionais. A aula resolve a ambiguidade removendo usings introduzidos pelo IDE.

Isso retoma a função da diretiva using estudada na aula 127: importar nomes de tipos de um namespace não é o mesmo que carregar ou instalar uma biblioteca.

## 6. Execute depois da refatoração

O fluxo fica mais conciso:

```csharp
public async Task<byte[]> Execute(DateOnly month)
{
    var expenses = await _repository.FilterByMonth(month);

    if (expenses.Count == 0)
        return [];

    var document = CreateDocument(month);
    var page = CreatePage(document);

    CreateHeaderWithProfilePhotoAndName(page);

    var totalExpenses = expenses.Sum(expense => expense.Amount);

    CreateTotalExpensesSection(page, month, totalExpenses);

    return RenderDocument(document);
}
```

A regra de retorno vazio permanece. A consulta mensal, a configuração de metadados, a criação da seção e a renderização não são modificadas.

A chamada da identificação continua antes do resumo. Essa ordem é importante porque os elementos são acrescentados ao fluxo do documento na sequência em que são criados.

Não há alteração no controller, na DI ou no contrato Task<byte[]>.

## 7. Organização da imagem no projeto

Depois da refatoração, o professor resolve o problema do caminho fixo da imagem.

Ele cria inicialmente uma pasta Logo dentro de UseCases/Expenses/Reports/Pdf, no projeto Application, e copia a fotografia de 62 × 62 pixels para essa pasta.

Estrutura inicial:

```text
CashFlow.Application/
└── UseCases/
    └── Expenses/
        └── Reports/
            └── Pdf/
                ├── Fonts/
                └── Logo/
                    └── profilephoto.png
```

Posteriormente, move Logo para a raiz da Application, ao lado das pastas UseCases e de AutoMapper.

Estrutura final conceitual:

```text
CashFlow.Application/
├── Logo/
│   └── profilephoto.png
├── UseCases/
│   └── Expenses/
│       └── Reports/
│           ├── Excel/
│           └── Pdf/
│               └── Fonts/
└── demais arquivos e pastas
```

A mudança reduz a quantidade de segmentos necessários para construir o caminho de acesso ao arquivo.

O instrutor utiliza a própria foto como exemplo de imagem fixa, imaginando que poderia ser o logotipo da empresa.

A imagem não é inserida dentro da DLL. Sua estratégia de distribuição é diferente da utilizada para as fontes.

## 8. Assembly.GetExecutingAssembly e Assembly.Location

O professor retoma Reflection, estudada na implementação de GetFont.

```csharp
using System.Reflection;
```

```csharp
var assembly = Assembly.GetExecutingAssembly();
```

O método devolve uma referência ao assembly que contém o código em execução.

Neste contexto, o código do caso de uso está na Application, portanto o professor recupera o assembly correspondente a CashFlow.Application.

Em seguida, consulta:

```csharp
var location = assembly.Location;
```

Location representa a localização do arquivo que contém o manifesto do assembly carregado, quando disponível.

### Resultado observado

O depurador mostra um caminho cuja estrutura termina em:

```text
src\CashFlow.API\bin\Debug\net8.0\CashFlow.Application.dll
```

A unidade de disco e os diretórios anteriores não são reproduzidos literalmente neste material. A transcrição informa o workspace do professor e a estrutura acima.

### Por que a DLL da Application está na pasta da API?

A API é o projeto executado e depende da Application. No build demonstrado, os assemblies necessários são reunidos no diretório de saída utilizado para executar a API.

```text
Projeto Application
       |
       v
CashFlow.Application.dll
       |
       v
Diretório de saída da API
       |
       v
Execução da API e carregamento das dependências
```

Location identifica a DLL carregada, não a pasta de código-fonte original da Application.

Também não é equivalente ao diretório de trabalho do processo.

Como alternativa complementar, typeof de um tipo conhecido da Application pode identificar explicitamente seu assembly.

## 9. Diretórios de build: bin, Debug e net8.0

O professor abre o diretório indicado pelo depurador e mostra os arquivos compilados.

```text
CashFlow.API/
└── bin/
    └── Debug/
        └── net8.0/
            ├── CashFlow.API.dll
            ├── CashFlow.Application.dll
            ├── outras dependências
            └── arquivos de execução
```

| Segmento | Significado |
|---|---|
| bin | Diretório de saída convencional |
| Debug | Configuração de build utilizada |
| net8.0 | Target Framework .NET 8 |
| DLL | Assembly compilado ou dependência |

A estrutura pode variar conforme o SDK, o arquivo de projeto, o runtime e as configurações de build e publicação.

O Visual Studio coordena o build dos projetos necessários antes de iniciar a aplicação, conforme a configuração adotada.

### Precisões técnicas

- Nem todo projeto necessariamente produz apenas uma DLL; executáveis, arquivos de configuração e outros artefatos podem existir.
- bin é um diretório de saída de build, não um servidor por si só. O processo ASP.NET Core executa a aplicação e hospeda o servidor HTTP.
- Arquivos gerados podem ser recriados por um novo build. Apagar bin com a aplicação parada é diferente de excluir dados persistentes ou arquivos adicionados manualmente sem configuração de distribuição.
- Um build incremental não implica recompilar absolutamente tudo em cada F5.

O professor demonstra que a pasta de saída volta a existir após a exclusão e nova execução. Isso não constitui garantia para arquivos que não sejam produzidos ou copiados pelo build.

## 10. Copy to Output Directory

Inicialmente, a imagem não aparece no diretório de saída da API, embora esteja no Solution Explorer.

O professor seleciona a imagem e observa a propriedade Copy to Output Directory configurada como Do not copy.

Altera-a para Copy Always.

### Procedimento no Visual Studio

1. Selecionar profilephoto.png no Solution Explorer.
2. Abrir Properties.
3. Localizar Copy to Output Directory.
4. Trocar Do not copy por Copy Always.
5. Executar novamente a API.
6. Inspecionar o diretório de saída.

A imagem aparece inicialmente em uma hierarquia correspondente à localização da pasta Logo dentro de UseCases/Expenses/Reports/Pdf.

Depois de mover Logo para a raiz da Application, o professor verifica que Copy Always permanece selecionado e executa novamente.

O resultado observado passa a ser:

```text
CashFlow.API/bin/Debug/net8.0/
├── CashFlow.Application.dll
├── Logo/
│   └── profilephoto.png
└── demais arquivos
```

A pasta antiga também permanece naquele momento, como saída residual de um build anterior. O professor explica que ela pode ser removida e demonstra a recriação da saída em outro teste.

Essa observação é importante: mover um arquivo no código-fonte não garante que todos os artefatos antigos sejam imediatamente removidos.

### Copy Always não é a única opção

| Opção comum | Finalidade |
|---|---|
| Do not copy | Não copiar por essa configuração |
| Copy always | Copiar quando a etapa correspondente de build for executada |
| Copy if newer | Copiar quando necessário segundo a comparação de atualização utilizada pelo build |

Copy if newer corresponde à configuração PreserveNewest.

O professor utiliza Copy Always. Como complemento, PreserveNewest costuma ser suficiente para um recurso estático e evita cópias desnecessárias.

Não é obrigatório utilizar Copy Always para qualquer arquivo acessado pela aplicação. O requisito é garantir que a estratégia escolhida disponibilize o arquivo no local esperado durante a execução.

## 11. Copy to Output Directory versus Embedded Resource

As aulas 129 e 131 configuraram as fontes como recursos incorporados.

A imagem da aula 138 é tratada de outra forma.

| Característica | Fontes | Imagem da aula 138 |
|---|---|---|
| Configuração | Embedded Resource | Copy to Output Directory |
| Localização em execução | Recurso do assembly | Arquivo separado |
| Acesso | GetManifestResourceStream | Caminho físico |
| Nome utilizado | Identificador de manifesto | Segmentos de diretório e nome de arquivo |
| Distribuição | Dentro do assembly | Ao lado dos assemblies, na pasta Logo |
| API consumidora | GetFont retorna byte[] | AddImage recebe string |

```text
Embedded Resource                Copy to Output Directory
       |                                    |
       v                                    v
Application.dll                   Logo/profilephoto.png
  └── bytes TTF                             |
       |                                    |
       v                                    v
GetManifestResourceStream           Path.Combine(...)
       |                                    |
       v                                    v
IFontResolver.GetFont                  AddImage(...)
```

O uso de Assembly.GetExecutingAssembly nos dois contextos não torna as estratégias equivalentes.

A aula anterior anunciou a possibilidade de inserir uma imagem no projeto. Nesta gravação, a implementação concreta usa cópia para a saída, e não alteração da Build Action para Embedded Resource.

## 12. Path.GetDirectoryName

Assembly.Location termina com o nome CashFlow.Application.dll.

O professor precisa somente do diretório que contém a DLL.

```csharp
var directoryName = Path.GetDirectoryName(assembly.Location);
```

Path pertence a System.IO.

Exemplo ilustrativo:

```text
Entrada:
D:\Workspace\CashFlow\src\CashFlow.API\bin\Debug\net8.0\CashFlow.Application.dll

Saída:
D:\Workspace\CashFlow\src\CashFlow.API\bin\Debug\net8.0
```

O método extrai a parte de diretório de um caminho. Não cria a pasta, não abre a DLL e não confirma que o caminho exista.

O professor coloca outro breakpoint e verifica que o nome da DLL deixou de fazer parte do resultado.

### Nulidade

A assinatura admite resultado nulo em determinadas entradas. Em um caminho de DLL válido como o observado, espera-se obter a pasta correspondente.

A gravação utiliza o operador ! posteriormente para informar ao compilador que o resultado será não nulo.

Essa suposição está apoiada no ambiente demonstrado, não é uma garantia universal.

## 13. Path.Combine e portabilidade

O próximo passo é acrescentar a pasta Logo e o nome do arquivo.

```csharp
var pathFile = Path.Combine(
    directoryName!,
    "Logo",
    "profilephoto.png");
```

A chamada combina os segmentos em um caminho adequado às convenções de separação do ambiente.

### Windows — exemplo

```text
D:\Workspace\CashFlow\src\CashFlow.API\bin\Debug\net8.0\Logo\profilephoto.png
```

### Linux — exemplo de uma implantação convencional

```text
/app/Logo/profilephoto.png
```

Os dois exemplos são ilustrativos. A gravação testa apenas o ambiente local Windows.

A portabilidade vem da obtenção dinâmica da pasta de execução e da composição de segmentos relativos, em vez da dependência de um endereço absoluto da máquina do desenvolvedor.

### Por que evitar concatenação manual?

```csharp
var pathFile = directoryName + "\\Logo\\profilephoto.png";
```

Esse exemplo utiliza explicitamente separadores Windows.

A composição com Path.Combine é mais adequada quando os mesmos segmentos precisam funcionar em ambientes com convenções diferentes.

### Limites de Path.Combine

O método não verifica a existência do arquivo, não valida autorização de acesso e não garante que os segmentos possuam a capitalização correta.

Um segmento absoluto posterior pode descartar a parte anterior do caminho. Portanto, não se deve usar Combine como mecanismo de segurança para aceitar caminhos arbitrários fornecidos por usuários.

Nesta aula, Logo e profilephoto.png são constantes de caminho controladas pelo desenvolvedor.

Em sistemas com arquivos que distinguem maiúsculas e minúsculas, o código deve usar exatamente os nomes presentes na saída.

## 14. Código final da identificação

A implementação reconstruída após a mudança de caminho:

```csharp
using System.Reflection;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;

// Dentro do caso de uso PDF:

private void CreateHeaderWithProfilePhotoAndName(Section page)
{
    var table = page.AddTable();

    table.AddColumn();
    table.AddColumn("300");

    var row = table.AddRow();

    var assembly = Assembly.GetExecutingAssembly();

    var directoryName =
        Path.GetDirectoryName(assembly.Location);

    var pathFile = Path.Combine(
        directoryName!,
        "Logo",
        "profilephoto.png");

    row.Cells[0].AddImage(pathFile);

    row.Cells[1].AddParagraph("Hey Wellison Arley");

    row.Cells[1].Format.Font = new Font
    {
        Name = FontHelper.RALEWAY_BLACK,
        Size = 16
    };

    row.Cells[1].VerticalAlignment =
        VerticalAlignment.Center;
}
```

O código pressupõe que profilephoto.png foi distribuído na pasta Logo do diretório da DLL e que a capitalização corresponde aos arquivos reais.

A gravação não estabelece tratamento específico quando o arquivo estiver ausente.

O operador ! não executa validação de nulidade. Apenas suprime uma advertência do compilador. Caso o valor seja realmente nulo, a composição do caminho poderá falhar.

O trecho acima preserva a estratégia demonstrada e as configurações visuais da aula 137.

## 15. Teste e depuração

O professor realiza diversos ciclos de build e inspeção.

| Etapa | Evidência na gravação |
|---|---|
| Consultar Assembly.Location | Caminho da DLL da Application dentro da saída da API |
| Inspecionar saída inicial | A imagem ainda não estava presente |
| Configurar Copy Always | Hierarquia com a imagem passa a aparecer na saída |
| Mover Logo para a raiz | Pasta Logo aparece diretamente na saída |
| Consultar Path.GetDirectoryName | Caminho sem o nome da DLL |
| Consultar Path.Combine | Caminho completo até Logo/profilephoto.png |
| Recriar saída | Pasta e imagem são novamente geradas ou copiadas pelo build |
| Gerar relatório | Download e abertura bem-sucedidos |

O período é narrado com transcrição irregular, incluindo expressões como 22405. Pelo contexto dos testes anteriores e da gravação, trata-se provavelmente de maio de 2024. Não há nova contagem de despesas ou verificação numérica do total.

O resultado confirma a geração local com o novo caminho e a refatoração.

Não foram demonstrados testes em Linux, macOS, contêineres ou cloud. Também não há comparação automatizada antes e depois da refatoração.

## 16. Complementos técnicos: MSBuild e publicação

Os exemplos abaixo não foram escritos pelo professor. Servem para compreender e aprimorar a configuração.

### 16.1 Configuração no .csproj

Em um projeto SDK-style, uma imagem incluída como item None pode receber metadados de cópia:

```xml
<ItemGroup>
  <None Update="Logo/profilephoto.png">
    <CopyToOutputDirectory>Always</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

Esse é um exemplo equivalente à configuração de saída, caso o arquivo esteja classificado como None. Se estiver classificado como Content, deve-se ajustar o item correspondente.

Update modifica metadados de um item já incluído, evitando acrescentar uma segunda inclusão desnecessária.

O conteúdo literal do .csproj do professor não é mostrado na narração.

### 16.2 Build não é publish

A saída de desenvolvimento e a saída de publicação são etapas relacionadas, mas distintas.

Para um arquivo estático, pode ser conveniente declarar explicitamente as duas políticas:

```xml
<ItemGroup>
  <None Update="Logo/profilephoto.png">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    <CopyToPublishDirectory>PreserveNewest</CopyToPublishDirectory>
  </None>
</ItemGroup>
```

Essa alternativa precisa ser validada com a estrutura real da solução e seus projetos referenciados.

O professor utiliza Copy Always e afirma que o mesmo mecanismo funcionará em produção. É preciso qualificar essa afirmação: a implantação deve efetivamente incluir a imagem e disponibilizá-la no caminho esperado. O teste local não comprova que uma imagem foi publicada em cloud.

### 16.3 Publicação em arquivo único

Segundo a documentação do .NET, Assembly.Location pode retornar string vazia para assemblies incluídos em uma publicação single-file.

Logo, a estratégia de derivar o diretório a partir da DLL não é universal.

Quando o contrato de distribuição coloca recursos externos ao lado da aplicação, uma alternativa é utilizar:

```csharp
var pathFile = Path.Combine(
    AppContext.BaseDirectory,
    "Logo",
    "profilephoto.png");
```

Essa abordagem também exige que o arquivo realmente esteja disponível na pasta correspondente. Em publicações single-file, pode ser necessário configurar a imagem para permanecer externa ao bundle.

Não há mudança para AppContext.BaseDirectory na gravação.

### 16.4 Diagnóstico explícito de ausência

Um código de produção pode fornecer uma mensagem mais clara quando o arquivo não existir:

```csharp
var directoryName =
    Path.GetDirectoryName(
        Assembly.GetExecutingAssembly().Location);

if (string.IsNullOrWhiteSpace(directoryName))
    throw new InvalidOperationException(
        "Não foi possível determinar o diretório da Application.");

var pathFile = Path.Combine(
    directoryName,
    "Logo",
    "profilephoto.png");

if (!File.Exists(pathFile))
    throw new FileNotFoundException(
        "Imagem do relatório não encontrada.",
        pathFile);

row.Cells[0].AddImage(pathFile);
```

Esse exemplo é complementar. A verificação de existência ajuda no diagnóstico, mas não elimina a possibilidade de o arquivo ser removido ou tornar-se inacessível antes da leitura.

### 16.5 Imagens estáticas versus dados de usuários

A pasta Logo é adequada a um recurso fixo distribuído com a aplicação.

Em uma aplicação multiusuário, fotografias individuais podem vir de armazenamento de objetos ou outra estratégia autorizada.

O mecanismo Base64 discutido como complemento na aula 136 pode ser relevante para dados já disponíveis em memória, respeitando a versão do MigraDoc utilizada.

A aula atual não implementa nenhum desses fluxos. Não é recomendável armazenar indiscriminadamente arquivos de usuários no diretório bin da aplicação.

### Referências oficiais consultadas

- Itens MSBuild: https://learn.microsoft.com/pt-br/visualstudio/msbuild/common-msbuild-project-items
- Propriedades do SDK .NET: https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props
- Path.GetDirectoryName: https://learn.microsoft.com/pt-br/dotnet/api/system.io.path.getdirectoryname
- Limitação de Assembly.Location em single-file: https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/warnings/il3000
- Publicação single-file: https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file

## 17. Exercícios e perguntas de revisão

### Exercício 1 — extração de métodos

Identifique quais parâmetros são necessários para os blocos de identificação e resumo.

**Resposta:** a identificação recebe Section. O resumo recebe Section, DateOnly e decimal com o total calculado.

### Exercício 2 — tipos de referência

Por que um método void consegue acrescentar elementos à seção existente?

**Resposta:** ele recebe uma referência ao mesmo objeto Section e modifica sua estrutura.

### Exercício 3 — ambiguidade

Se dois namespaces oferecem Font, como indicar explicitamente qual classe deve ser utilizada?

```csharp
var font = new MigraDoc.DocumentObjectModel.Font();
```

### Exercício 4 — caminho do assembly

Qual diferença existe entre assembly.Location e Path.GetDirectoryName(assembly.Location)?

**Resposta:** a primeira expressão contém a localização do arquivo do assembly; a segunda extrai a parte de diretório.

### Exercício 5 — construir o caminho

```csharp
var pathFile = Path.Combine(
    directoryName!,
    "Logo",
    "profilephoto.png");
```

Explique por que essa expressão não depende de um diretório absoluto de desenvolvimento.

### Exercício 6 — distribuição dos recursos

Explique por que Copy Always não equivale a Embedded Resource.

**Resposta:** a cópia disponibiliza um arquivo separado na saída; a incorporação armazena o recurso no assembly.

### Perguntas de revisão

1. Quais dois blocos são extraídos de Execute?
2. Qual tipo de retorno possuem os métodos auxiliares?
3. Por que ambos recebem Section?
4. Onde o cálculo de Sum permanece?
5. Qual parâmetro do resumo representa o valor calculado?
6. Por que houve ambiguidade em Font?
7. Qual namespace contém o tipo Font desejado?
8. Qual problema existe no caminho absoluto da imagem?
9. Em qual pasta a imagem fica inicialmente?
10. Para onde Logo é movida?
11. Qual é o nome da imagem narrado?
12. Qual é sua dimensão de origem?
13. Qual método recupera o assembly em execução?
14. O que Assembly.Location representa?
15. Por que a DLL aparece na saída da API?
16. O que significam bin, Debug e net8.0?
17. Por que a imagem não aparecia inicialmente na saída?
18. Qual propriedade o professor altera?
19. Qual opção escolhe?
20. Copy Always é a única estratégia para arquivos estáticos?
21. Qual a diferença entre saída de build e saída de publish?
22. Por que um diretório antigo pode permanecer após mover o arquivo?
23. O que Path.GetDirectoryName devolve?
24. Qual a finalidade de Path.Combine?
25. Path.Combine verifica a existência do arquivo?
26. O que o operador ! faz?
27. A imagem foi incorporada à DLL?
28. Qual limitação existe em publicações single-file?
29. O professor testou em cloud?
30. Qual foi o resultado final do download local?

## 18. Resumo e mapa mental

```text
                    AULA 138
                        |
           +------------+------------+
           |                         |
       Refatoração             Imagem portável
           |                         |
  Execute coordenador           Application/Logo
           |                         |
   +-------+-------+          profilephoto.png
   |               |                 |
 Identificação    Resumo        Copy Always
   |               |                 |
 Section       Section + data    Saída da API
                  + total            |
                                     |
                       Assembly.GetExecutingAssembly
                                     |
                             Assembly.Location
                                     |
                          Path.GetDirectoryName
                                     |
                             Path.Combine
                                     |
                              AddImage(pathFile)
                                     |
                           PDF baixado e aberto
```

| Conceito | Implementação da aula |
|---|---|
| Refatoração | Dois métodos privados void |
| Total | Sum permanece em Execute |
| Ambiguidade de Font | Remoção de usings desnecessários |
| Imagem | profilephoto.png, 62 × 62 px |
| Organização final | Logo na raiz da Application |
| Configuração | Copy to Output Directory: Copy Always |
| Assembly | GetExecutingAssembly |
| Localização | Assembly.Location |
| Diretório | Path.GetDirectoryName |
| Composição | Path.Combine |
| Nulidade | Null-forgiving operator |
| Teste | Download local e abertura bem-sucedidos |
| Publicação cloud | Não testada |
| Embedded Resource para imagem | Não utilizado |

**Conclusão:** a aula 138 reorganiza o caso de uso e elimina o caminho de desenvolvimento fixo da imagem. A identificação e o resumo passam a ser métodos auxiliares, enquanto Execute continua coordenando a consulta, a composição e a renderização. A imagem é distribuída como arquivo separado, por meio da configuração Copy Always. A localização do assembly permite encontrar a pasta de execução e Path.Combine constrói o caminho até Logo/profilephoto.png. O teste local confirma o funcionamento. O material distingue essa estratégia dos recursos incorporados das fontes e registra as ressalvas sobre publicação, single-file, nulidade e a disponibilidade física do recurso.
