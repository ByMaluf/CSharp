# Aula 188 — Testes de integração de localização: Accept-Language, CultureInfo, ResourceManager, Theory e InlineData

> **Objetivo:** ampliar o teste de integração de nome vazio para verificar se a API devolve a mensagem de erro no idioma solicitado, compreender como configurar o header Accept-Language no HttpClient, recuperar explicitamente recursos localizados e parametrizar a mesma função de teste para as quatro culturas suportadas.
>
> **Pré-requisitos:** [Aula 69 — Localização da API e resource files](69_Localizacao_da_API_Resource_Files_culturas_e_tags.md), [Aula 70 — Recursos padrão e fallback](70_Resource_default_fallback_de_cultura_e_preparacao_para_middleware.md), [Aula 71 — CultureMiddleware e CultureInfo](71_Middleware_de_cultura_Accept-Language_CultureInfo_e_RequestDelegate.md), [Aula 73 — Validação de culturas](73_Validacao_de_cultura_suportada_CultureInfo_GetCultures_LINQ_Exists_e_short-circuit.md), [Aula 171 — Theory, InlineData e Bogus](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md) e [Aula 187 — Teste HTTP de nome vazio](187_Testes_de_Integracao_Error_Empty_Name_BadRequest_Json_ArrayEnumerator_HaveCount_And_Contain.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 326 linhas, com início da última fala em 11min56s, conferida no arquivo original. O professor acrescenta Accept-Language ao cliente HTTP, recupera a mensagem localizada com ResourceManager.GetString e CultureInfo, executa o cenário francês, substitui Fact por Theory com quatro InlineData e relata a aprovação dos quatro casos. Ao final, anuncia a centralização das culturas para evitar duplicação nos futuros testes.
>
> **Fidelidade:** os identificadores transcritos foneticamente como acceptedLanguage, string withQualifyHeaderValue e nameEmbed são normalizados para AcceptLanguage, StringWithQualityHeaderValue e NAME_EMPTY, seguindo as APIs do .NET e a convenção dos materiais anteriores. Os códigos são reconstruídos, não extraídos do projeto original. O parâmetro cultureInfo é representado como string, e as tags fr, en, pt-BR e pt-PT seguem as culturas anunciadas e as aulas anteriores. A ordem dos atributos é ilustrativa; o professor relata uma ordem de execução diferente da ordem em que os introduz. A leitura e o parsing do JSON preservam a reconstrução da aula 187. As mensagens literais não são inventadas: quando necessário, os exemplos são identificados como ilustrativos. As quatro aprovações correspondem à execução relatada pelo professor; não houve compilação independente. Os complementos sobre fallback, headers compartilhados, independência das expectativas e cobertura de localização foram separados do conteúdo da aula. A classe centralizada de dados de cultura ainda não foi implementada.

## 1. Retomando o cenário de erro

Na aula 187, o teste Error_Empty_Name foi criado para enviar um nome vazio e exigir:

1. HTTP 400 Bad Request.
2. Um documento JSON contendo errorMessages.
3. Exatamente uma mensagem de erro.
4. Uma mensagem correspondente a ResourceErrorMessages.NAME_EMPTY.

O teste original pode ser resumido assim:

```csharp
errors.Should()
    .HaveCount(1)
    .And
    .Contain(error =>
        error.GetString()! ==
        ResourceErrorMessages.NAME_EMPTY);
```

Essa verificação confirma a resposta de validação esperada, mas não controla explicitamente o idioma solicitado ao servidor.

O projeto CashFlow possui localização das mensagens de erro. Portanto, existe outro comportamento que pode ser exercitado pela integração HTTP: a seleção da cultura apropriada para cada requisição.

A aula modifica o mesmo teste, mantendo a entrada inválida, o status e a estrutura JSON esperados.

## 2. O que é localização?

Localização, frequentemente abreviada como L10n, consiste em adaptar os recursos apresentados aos usuários conforme idioma, região e convenções culturais.

No CashFlow, a localização é aplicada principalmente às mensagens de erro disponíveis em resource files.

Internacionalização (i18n), por outro lado, descreve a preparação arquitetural para suportar diferentes culturas sem precisar reescrever a lógica da aplicação.

O projeto já havia preparado essa infraestrutura:

- Arquivos de recursos com mensagens traduzidas.
- Uma classe de acesso aos recursos.
- CultureMiddleware para determinar a cultura de uma requisição.
- Regras de validação que recuperam mensagens por meio dos recursos.

Nesta aula, o objetivo não é implementar traduções novas. É testar a integração entre as traduções existentes, o middleware e a resposta HTTP.

## 3. Culturas suportadas pelo projeto

O professor identifica quatro idiomas/culturas disponíveis:

| Tag | Cultura | Recurso esperado |
|---|---|---|
| en | Inglês | Recurso padrão em inglês |
| fr | Francês | Recurso localizado em francês |
| pt-BR | Português do Brasil | Recurso localizado para o Brasil |
| pt-PT | Português de Portugal | Recurso localizado para Portugal |

O inglês é apresentado como idioma padrão.

A cultura fr identifica o francês sem restringi-lo a uma região específica. A tag en segue o mesmo raciocínio para o inglês.

As tags pt-BR e pt-PT distinguem variantes regionais do português.

**Precisão:** idioma e cultura não são exatamente sinônimos. Uma cultura pode incluir informações de região, convenções de formatação e outros aspectos além da língua utilizada.

A aula trabalha com essas quatro tags, sem introduzir novas traduções.

## 4. Relembrando CultureMiddleware

Nas aulas 71 a 73, o projeto implementou um middleware que consulta o header da requisição, identifica uma cultura e configura o contexto cultural da execução.

O fluxo esperado pode ser representado assim:

```text
Cliente HTTP
    |
    +-- Accept-Language: fr
    |
    v
CultureMiddleware
    |
    +-- identifica a cultura solicitada
    +-- seleciona uma cultura apropriada
    |
    v
Validator / Use Case
    |
    +-- recupera o recurso localizado
    |
    v
ExceptionFilter
    |
    v
HTTP 400 + errorMessages em francês
```

O middleware deve executar antes dos componentes que precisam consumir os recursos localizados.

A aula não altera a implementação do middleware. Ela utiliza a infraestrutura existente para validar seu comportamento por meio de uma requisição de teste.

**Complemento:** a passagem pelo middleware não implica que o teste exercite todas as suas possíveis entradas. Uma requisição que contém apenas uma tag válida não verifica, por exemplo, múltiplas preferências, tags inválidas ou fallback para culturas não suportadas.

## 5. Accept-Language: como o cliente informa o idioma?

Accept-Language é um header HTTP de requisição que comunica as preferências linguísticas do cliente.

Exemplo:

```http
POST /api/user HTTP/1.1
Host: localhost
Content-Type: application/json
Accept-Language: fr
```

Nesse exemplo, o consumidor informa que prefere uma resposta em francês.

A API pode utilizar esse valor ao selecionar mensagens localizadas.

O header não modifica o conteúdo JSON enviado no corpo da requisição. Ele é um metadado associado à comunicação HTTP.

A entrada de cadastro continua inválida da mesma maneira:

```json
{
  "name": "",
  "email": "usuario@example.com",
  "password": "SenhaValida1!"
}
```

Os dados acima são fictícios e servem para ilustrar a separação entre o cabeçalho e o corpo.

## 6. Onde configurar o header no HttpClient?

O professor utiliza o cliente HTTP já criado pela fixture:

```csharp
_httpClient.DefaultRequestHeaders.AcceptLanguage
```

DefaultRequestHeaders disponibiliza os cabeçalhos que serão utilizados por padrão nas requisições enviadas pelo cliente.

A propriedade AcceptLanguage representa uma coleção de valores tipados do header Accept-Language.

É possível adicionar uma preferência por meio de Add:

```csharp
_httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
    new StringWithQualityHeaderValue("fr"));
```

Essa instrução precisa ser executada antes de PostAsJsonAsync.

A propriedade C# chama-se AcceptLanguage, sem hífen. O nome do header no protocolo é Accept-Language, com hífen.

Os tipos de headers HTTP estão disponíveis no namespace:

```csharp
using System.Net.Http.Headers;
```

A aula demonstra a importação desse namespace para evitar escrever o nome completamente qualificado da classe.

## 7. StringWithQualityHeaderValue

A classe StringWithQualityHeaderValue representa um valor textual que pode possuir um fator de qualidade associado.

```csharp
new StringWithQualityHeaderValue("fr")
```

No cenário do curso, basta fornecer uma tag.

O resultado pretendido na requisição é:

```http
Accept-Language: fr
```

**Complemento:** o fator de qualidade, identificado por q no protocolo HTTP, permite expressar prioridades entre preferências.

Exemplo ilustrativo:

```csharp
var languages = _httpClient
    .DefaultRequestHeaders.AcceptLanguage;

languages.Add(new StringWithQualityHeaderValue("fr"));
languages.Add(new StringWithQualityHeaderValue("en", 0.8));
```

Isso pode produzir:

```http
Accept-Language: fr, en;q=0.8
```

A preferência pelo francês possui prioridade superior à preferência pelo inglês.

Valores q variam de 0 a 1; quando omitidos, a preferência possui qualidade padrão de 1. O valor 0 indica que a opção não é aceitável.

A aula não utiliza fatores de qualidade nem verifica se o middleware implementa integralmente a negociação com múltiplas preferências. Portanto, esse exemplo não deve ser interpretado como uma funcionalidade já testada no CashFlow.

## 8. DefaultRequestHeaders: configurações compartilhadas do cliente

A chamada utilizada pelo professor:

```csharp
_httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
    new StringWithQualityHeaderValue(cultureInfo));
```

adiciona um valor à coleção de idiomas do cliente.

Ela não necessariamente substitui os valores anteriormente inseridos.

Se a mesma instância de HttpClient for reutilizada para enviar várias requisições com culturas distintas, existe a possibilidade de acumular preferências:

```text
Primeira configuração: fr
Segunda configuração: fr, pt-BR
Terceira configuração: fr, pt-BR, en
```

No modelo de teste estudado, a classe RegisterUserTest normalmente possui uma nova instância para cada caso de teste, e o construtor chama CreateClient() para obter um novo cliente. A factory pode ser compartilhada, mas isso não significa que todos os casos utilizem a mesma instância de HttpClient.

**Complemento:** caso se reutilize um cliente em cenários sequenciais, uma alternativa é limpar a coleção antes de adicionar a preferência:

```csharp
_httpClient.DefaultRequestHeaders.AcceptLanguage.Clear();
_httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
    new StringWithQualityHeaderValue(cultureInfo));
```

Não é adequado modificar DefaultRequestHeaders enquanto requisições daquele cliente estão em andamento. Em cenários concorrentes, prefira cabeçalhos definidos individualmente em HttpRequestMessage.

O professor não acrescenta Clear nesta aula. A observação é relevante para futuras refatorações e reutilização da infraestrutura.

## 9. Primeiro cenário: francês fixo

Antes de parametrizar o teste, o professor escolhe apenas o idioma francês.

A alteração inicial ocorre na preparação:

```csharp
var request = RequestRegisterUserJsonBuilder.Build();
request.Name = string.Empty;

_httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
    new StringWithQualityHeaderValue("fr"));

var result = await _httpClient.PostAsJsonAsync(
    METHOD, request);
```

O resultado continua sendo uma resposta de erro de validação.

A diferença é que o cliente agora expressa uma preferência linguística explícita.

O teste precisa, portanto, comparar a mensagem devolvida com a versão francesa do recurso correspondente.

## 10. Por que ResourceErrorMessages.NAME_EMPTY não é suficiente?

Na aula anterior, o professor utilizava diretamente:

```csharp
ResourceErrorMessages.NAME_EMPTY
```

Essa propriedade fortemente tipada recupera um recurso conforme a cultura usada pelo mecanismo de recursos.

Na demonstração, o professor explica que a máquina está configurada em inglês. Assim, a propriedade direta poderia retornar o texto inglês, enquanto a API acabaria de receber uma requisição solicitando francês.

O problema é que o idioma da expectativa do teste não deve depender acidentalmente da cultura do processo que executa a suíte.

### Precisão sobre cultura padrão

O acesso ao recurso pode depender de CultureInfo.CurrentUICulture e, conforme a implementação da classe gerada, de uma propriedade Culture explicitamente configurada.

Não é correto afirmar que a expressão sempre utilizará o idioma do sistema operacional. Esse idioma pode influenciar a cultura padrão, mas a aplicação e o código de testes podem alterá-la.

O professor resolve o problema informando explicitamente a cultura na consulta ao ResourceManager.

## 11. CurrentCulture e CurrentUICulture

A aula retoma um conceito importante para entender o funcionamento da localização.

| Propriedade | Finalidade |
|---|---|
| CultureInfo.CurrentCulture | Influencia formatação, parsing e convenções culturais para números, datas e outras operações |
| CultureInfo.CurrentUICulture | Influencia a escolha de recursos de interface e mensagens localizadas |

Exemplo ilustrativo:

```csharp
var culture = new CultureInfo("pt-BR");

CultureInfo.CurrentCulture = culture;
CultureInfo.CurrentUICulture = culture;
```

Essa configuração poderia afetar as operações executadas no contexto cultural correspondente.

O middleware do curso já utiliza a cultura recebida para configurar a execução da API.

No teste, porém, não é necessário modificar a cultura corrente para recuperar a mensagem esperada: a sobrecarga de GetString que recebe CultureInfo permite selecionar explicitamente o recurso.

Essa escolha evita introduzir uma alteração de cultura no próprio fluxo de teste apenas para construir sua expectativa.

## 12. CultureInfo: representando uma cultura

O professor utiliza:

```csharp
new CultureInfo("fr")
```

CultureInfo pertence ao namespace:

```csharp
using System.Globalization;
```

A classe disponibiliza informações sobre culturas e suas convenções.

Exemplos:

```csharp
var french = new CultureInfo("fr");
var english = new CultureInfo("en");
var brazilianPortuguese = new CultureInfo("pt-BR");
var europeanPortuguese = new CultureInfo("pt-PT");
```

Instanciar CultureInfo não configura automaticamente a cultura atual da aplicação. A instância representa a cultura solicitada.

Neste teste, ela é fornecida ao ResourceManager para selecionar a tradução correspondente.

**Complemento:** uma tag inválida ou indisponível no ambiente de execução pode provocar CultureNotFoundException. A aula utiliza somente as tags conhecidas do projeto.

## 13. ResourceManager: recuperando recursos explicitamente

O professor utiliza a propriedade ResourceManager da classe de recursos:

```csharp
ResourceErrorMessages.ResourceManager
```

ResourceManager pertence ao namespace System.Resources e fornece mecanismos para localizar e recuperar recursos.

A classe fortemente tipada gerada a partir dos arquivos .resx disponibiliza acesso ao gerenciador, conforme o código utilizado no curso.

A operação escolhida é:

```csharp
var expectedMessage = ResourceErrorMessages
    .ResourceManager
    .GetString("NAME_EMPTY", new CultureInfo("fr"));
```

A variável expectedMessage representa o texto esperado para o erro de nome vazio na cultura francesa.

Não é necessário conhecer ou copiar manualmente o texto francês para o método de teste.

## 14. GetString: os dois parâmetros

A sobrecarga utilizada pode ser compreendida da seguinte maneira:

```csharp
string? GetString(string name, CultureInfo? culture);
```

| Parâmetro | Finalidade |
|---|---|
| name | Nome da chave do recurso |
| culture | Cultura solicitada para localização do recurso |

A chave deve ser o identificador do recurso, não o texto traduzido.

Correto para a intenção do curso:

```csharp
.GetString("NAME_EMPTY", new CultureInfo("fr"));
```

Inadequado:

```csharp
.GetString("The name cannot be empty",
    new CultureInfo("fr"));
```

O segundo exemplo procuraria uma chave com o texto inteiro, que não é o identificador utilizado no projeto.

**Complemento:** quando a chave não é localizada após o processo de busca, GetString pode retornar null. Também pode lançar exceções em situações como recursos ausentes ou inválidos. A solicitação explícita de uma cultura não garante, sozinha, a existência da tradução.

## 15. ResourceManager.GetString versus JsonElement.GetString

Os dois métodos possuem o mesmo nome, mas pertencem a tipos diferentes e resolvem problemas diferentes.

| Método | Responsabilidade |
|---|---|
| ResourceManager.GetString | Localizar uma string de recurso, possivelmente localizada |
| JsonElement.GetString | Recuperar a string contida em um elemento JSON |

No teste, ambos são utilizados:

```csharp
var expectedMessage = ResourceErrorMessages
    .ResourceManager
    .GetString("NAME_EMPTY", new CultureInfo(cultureInfo));

errors.Should()
    .HaveCount(1)
    .And
    .Contain(error =>
        error.GetString()! == expectedMessage);
```

O primeiro método produz a expectativa.

O segundo recupera o valor efetivamente devolvido pela API.

A comparação conecta as duas fontes de informação.

## 16. Fallback de recursos

**Aprofundamento técnico.**

Quando a cultura solicitada não possui determinado recurso, o ResourceManager pode procurar uma tradução em uma cultura pai e, finalmente, no recurso padrão.

Exemplo conceitual:

```text
pt-BR
  |
  +-- busca recurso específico pt-BR
  |
  +-- busca recurso pai pt, se disponível
  |
  +-- busca recurso padrão
```

A resolução concreta depende dos recursos disponíveis e de como a aplicação os empacota.

Isso significa que:

```csharp
.GetString("NAME_EMPTY", new CultureInfo("pt-BR"))
```

não garante que a string tenha sido obtida especificamente de um arquivo pt-BR.

Se o recurso localizado estiver ausente, o valor pode vir de uma cultura de fallback.

É importante distinguir:

- A cultura solicitada.
- A cultura efetivamente selecionada pelo middleware.
- O recurso efetivamente localizado.
- O texto final devolvido ao consumidor.

Essa diferença será relevante para avaliar a cobertura real dos testes de tradução.

## 17. Comparando a mensagem recebida com a expectativa

O professor substitui a comparação direta com ResourceErrorMessages.NAME_EMPTY por uma variável auxiliar:

```csharp
var expectedMessage = ResourceErrorMessages
    .ResourceManager
    .GetString("NAME_EMPTY", new CultureInfo("fr"));

errors.Should()
    .HaveCount(1)
    .And
    .Contain(error =>
        error.GetString()! == expectedMessage);
```

O status HTTP esperado permanece 400.

A quantidade de mensagens permanece exatamente uma.

O que passa a variar é o texto esperado, conforme o idioma.

```text
Idioma solicitado ao servidor: fr
              |
              +-- API retorna a mensagem de nome vazio
              |
              +-- teste consulta NAME_EMPTY em fr
              |
              v
Comparação entre mensagem recebida e esperada
```

Não é necessário adicionar uma nova assertion separada exclusivamente para o idioma. A comparação de texto já é utilizada como evidência de localização.

**Ressalva:** como a expectativa é calculada com a mesma infraestrutura de recursos, essa evidência não é uma validação independente da correção linguística de cada tradução.

## 18. Depurando o primeiro cenário localizado

O professor coloca breakpoints no teste e no CultureMiddleware.

A execução relatada é:

1. O builder gera um request com dados preenchidos.
2. Name é alterado para string.Empty.
3. O cliente adiciona Accept-Language com francês.
4. A requisição POST é enviada.
5. O breakpoint no middleware é atingido.
6. A cultura solicitada é identificada como francesa.
7. A resposta retorna HTTP 400 Bad Request.
8. O JSON contém a mensagem de erro em francês.
9. O teste consulta o recurso NAME_EMPTY para CultureInfo("fr").
10. A comparação das mensagens passa.
11. O teste é aprovado.

O professor descreve a mensagem como a tradução francesa do erro de nome vazio.

A transcrição não reproduz com segurança o texto francês literal do arquivo de recursos. Portanto, este resumo não inventa a frase.

O sucesso desse cenário é relatado pelo professor; não houve reprodução independente.

## 19. De Fact para Theory

Após validar o francês, o professor identifica que manter o idioma fixo limita a cobertura.

Como a mesma regra de negócio precisa ser exercitada para quatro culturas, o teste é convertido para uma Theory.

Antes:

```csharp
[Fact]
public async Task Error_Empty_Name()
{
    // Idioma fixo.
}
```

Depois:

```csharp
[Theory]
[InlineData("fr")]
[InlineData("en")]
[InlineData("pt-BR")]
[InlineData("pt-PT")]
public async Task Error_Empty_Name(string cultureInfo)
{
    // Idioma fornecido como parâmetro.
}
```

Essa técnica já havia sido utilizada em testes unitários do validator, especialmente para testar várias entradas com a mesma estrutura de verificação.

Agora ela é reutilizada em integração HTTP.

## 20. Fact, Theory e InlineData

| Elemento | Finalidade |
|---|---|
| Fact | Identificar um método de teste sem dados parametrizados externamente |
| Theory | Identificar um método cujo comportamento será exercitado com dados de teste |
| InlineData | Fornecer uma linha de dados diretamente por atributo |

Cada InlineData representa uma entrada para o método.

No exemplo, o método possui um único parâmetro string.

| Linha de dados | Parâmetro recebido |
|---|---|
| [InlineData("fr")] | cultureInfo = "fr" |
| [InlineData("en")] | cultureInfo = "en" |
| [InlineData("pt-BR")] | cultureInfo = "pt-BR" |
| [InlineData("pt-PT")] | cultureInfo = "pt-PT" |

O corpo do método é reutilizado.

O xUnit executa a teoria com cada linha de dados, normalmente apresentando os casos individualmente ao executor.

**Precisão:** a ordem dos atributos não deve ser interpretada como garantia da ordem de execução. Os casos devem ser independentes e não depender de qual cultura foi executada antes.

## 21. Utilizando o mesmo parâmetro nos dois pontos necessários

A cultura recebida pelo método precisa ser utilizada:

1. No header enviado à API.
2. Na recuperação da mensagem esperada.

```csharp
_httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
    new StringWithQualityHeaderValue(cultureInfo));
```

```csharp
var expectedMessage = ResourceErrorMessages
    .ResourceManager
    .GetString("NAME_EMPTY", new CultureInfo(cultureInfo));
```

Por exemplo, quando o xUnit executa a linha pt-BR:

```text
cultureInfo = "pt-BR"
    |
    +-- Accept-Language: pt-BR
    |
    +-- ResourceManager.GetString("NAME_EMPTY",
                                CultureInfo("pt-BR"))
```

Se apenas o header fosse parametrizado e a expectativa continuasse fixa em francês, os casos restantes poderiam falhar por comparar textos de culturas diferentes.

O professor mantém o mesmo parâmetro nos dois pontos para que a comparação seja consistente.

**Complemento de nomenclatura:** embora cultureInfo seja o nome sugerido oralmente, o parâmetro é string, não CultureInfo. Nomes como cultureName ou cultureTag também poderiam tornar o tipo mais explícito. Essa renomeação não foi realizada pelo professor.

## 22. Implementação consolidada do teste parametrizado

Reconstrução do código ao final da aula:

```csharp
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

// Importar os namespaces dos builders e recursos.

[Theory]
[InlineData("fr")]
[InlineData("en")]
[InlineData("pt-BR")]
[InlineData("pt-PT")]
public async Task Error_Empty_Name(string cultureInfo)
{
    // Arrange
    var request = RequestRegisterUserJsonBuilder.Build();
    request.Name = string.Empty;

    _httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
        new StringWithQualityHeaderValue(cultureInfo));

    // Act
    var result = await _httpClient
        .PostAsJsonAsync(METHOD, request);

    // Assert
    result.StatusCode.Should()
        .Be(HttpStatusCode.BadRequest);

    var body = await result.Content.ReadAsStringAsync();
    var response = JsonDocument.Parse(body);

    var errors = response.RootElement
        .GetProperty("errorMessages")
        .EnumerateArray();

    var expectedMessage = ResourceErrorMessages
        .ResourceManager
        .GetString("NAME_EMPTY", new CultureInfo(cultureInfo));

    errors.Should()
        .HaveCount(1)
        .And
        .Contain(error =>
            error.GetString()! == expectedMessage);
}
```

O trecho representa um método dentro de RegisterUserTest, não uma classe ou projeto completo.

O construtor, a fixture CustomWebApplicationFactory, o campo _httpClient e a constante METHOD permanecem conforme as aulas anteriores.

A forma de parsing segue a reconstrução da aula 187. O professor não lê novamente a linha exata de parsing nesta transcrição.

A variável expectedMessage é posicionada antes das assertions que a utilizam. A ordem dos InlineData é ilustrativa.

## 23. Arrange, Act e Assert na teoria localizada

| Fase | Operações |
|---|---|
| Arrange | Gerar dados válidos, esvaziar Name e definir Accept-Language |
| Act | Enviar POST para o endpoint |
| Assert | Verificar HTTP 400, interpretar o JSON e comparar a mensagem localizada |

A operação de construção da expectativa também pode ser realizada no Arrange, desde que a cultura do teste já esteja disponível.

A posição exata da variável auxiliar é uma decisão de organização; o comportamento esperado não muda.

O teste continua verificando o mesmo erro de validação. A parametrização amplia a cobertura de localização sem criar quatro funções quase idênticas.

## 24. Resultado das quatro execuções

O professor relata a execução dos casos em inglês, português de Portugal, português do Brasil e francês.

| Cultura | Status esperado | Quantidade de erros | Resultado relatado |
|---|---|---|---|
| en | 400 Bad Request | 1 | Aprovado |
| pt-PT | 400 Bad Request | 1 | Aprovado |
| pt-BR | 400 Bad Request | 1 | Aprovado |
| fr | 400 Bad Request | 1 | Aprovado |

Para cada cultura, a mensagem esperada é recuperada do recurso NAME_EMPTY correspondente.

O professor menciona em inglês o texto The name cannot be empty e descreve as mensagens em português e francês. Os textos não são reproduzidos como um catálogo literal de traduções, porque a gravação não apresenta todas as frases com precisão suficiente.

Ao final, o professor relata quatro casos aprovados, correspondentes às quatro execuções da mesma Theory.

A aula não demonstra uma execução conjunta com o teste Success. Portanto, não se deve afirmar que toda a suíte possui cinco casos verdes a partir dessa execução específica.

## 25. O que esse teste verifica e o que ele não garante?

| Verificação | Situação |
|---|---|
| Envio de uma preferência linguística pelo cliente HTTP | Implementado |
| Passagem pelo middleware | Observada na depuração do francês |
| HTTP 400 | Assertion |
| Existência e estrutura do array errorMessages | Verificadas pelo acesso e enumeração |
| Quantidade de uma mensagem | Assertion |
| Igualdade com o recurso recuperado para a cultura solicitada | Assertion |
| Execução das quatro culturas | Relatada como aprovada |
| Traduções linguisticamente corretas | Não validadas independentemente |
| Existência de cada tradução específica, sem fallback | Não comprovada |
| Seleção de cultura quando o header está ausente | Não testada |
| Cultura não suportada ou inválida | Não testada |
| Múltiplos idiomas com fatores q | Não testados |
| Isolamento de culturas em requisições concorrentes | Não testado |

A aula verifica um caminho de integração representativo para cada cultura anunciada.

O teste não é uma auditoria completa de localização, negociação HTTP ou internacionalização.

## 26. Risco de utilizar o mesmo recurso como expectativa

**Complemento técnico: independência do oráculo de teste.**

Um oráculo de teste é a referência usada para decidir se o comportamento observado está correto.

No curso, a referência é:

```csharp
ResourceErrorMessages.ResourceManager.GetString(
    "NAME_EMPTY", new CultureInfo(cultureInfo))
```

Essa abordagem reduz duplicação dos textos e facilita acompanhar alterações intencionais de mensagens.

No entanto, existem limitações.

### Tradução incorreta compartilhada

Se o arquivo francês possuir uma mensagem incorreta, tanto a API quanto o teste podem recuperar esse mesmo texto.

A comparação pode passar, embora a tradução seja linguisticamente inadequada.

### Fallback compartilhado

Se o recurso francês estiver ausente, o ResourceManager pode devolver o recurso padrão.

Caso a API também utilize esse fallback, a igualdade pode passar, mesmo que uma tradução francesa específica não exista.

### Expectativa nula

GetString pode retornar null quando a chave não é localizada. Uma comparação com um elemento JSON null poderia passar se a expectativa também fosse null.

Por isso, uma melhoria complementar é garantir que a mensagem esperada exista e esteja preenchida:

```csharp
expectedMessage.Should().NotBeNullOrWhiteSpace();
```

Essa assertion não foi acrescentada na gravação.

Também não garante que o recurso tenha sido encontrado especificamente na cultura solicitada; apenas impede que uma expectativa ausente ou vazia seja aceita.

## 27. Como fortalecer a verificação de localização?

As estratégias a seguir são complementos, não implementações realizadas nesta aula.

| Estratégia | O que acrescenta |
|---|---|
| Comparação com recurso localizado | Verifica a correspondência com a configuração de mensagens do projeto |
| Expectativas literais revisadas | Permite detectar alterações de tradução independentes do recurso usado pelo servidor |
| Verificação de disponibilidade do recurso específico | Detecta ausência de tradução mascarada por fallback |
| Assertions de cultura ou metadados HTTP | Podem verificar a cultura selecionada, quando a API oferece um contrato observável para isso |
| Testes de fallback | Exercitam ausência de header, culturas desconhecidas e recursos ausentes |
| Testes concorrentes | Podem detectar vazamento de estado cultural entre requisições |

Não é necessário aplicar todas essas técnicas em cada teste.

A escolha depende dos riscos da aplicação, do contrato definido e da responsabilidade de cada suíte.

O objetivo do professor nesta etapa é verificar a integração das mensagens de erro já existentes.

## 28. Complemento: cabeçalhos por requisição

Para um cliente que envia requisições com diferentes culturas, pode ser útil evitar modificar os cabeçalhos padrão.

Exemplo ilustrativo:

```csharp
using var message = new HttpRequestMessage(
    HttpMethod.Post, METHOD);

message.Content = JsonContent.Create(request);

message.Headers.AcceptLanguage.Add(
    new StringWithQualityHeaderValue(cultureInfo));

using var result = await _httpClient.SendAsync(message);
```

Nesse caso, a preferência é aplicada à mensagem HTTP específica.

Isso favorece a independência entre requisições que compartilham o mesmo cliente.

A implementação principal do professor permanece mais simples e utiliza DefaultRequestHeaders.

O exemplo acima não é uma solicitação para modificar a suíte atual; é uma alternativa para situações futuras em que o ciclo de vida do cliente seja diferente.

## 29. Problema de manutenção: culturas duplicadas em InlineData

O professor identifica outra oportunidade de melhoria.

A lista de culturas está declarada diretamente sobre o método Error_Empty_Name:

```csharp
[InlineData("fr")]
[InlineData("en")]
[InlineData("pt-BR")]
[InlineData("pt-PT")]
```

Futuramente, outros testes de integração de erro também poderão precisar executar as mesmas culturas.

Se a lista for copiada para vários métodos, alterações de suporte a idiomas precisarão ser replicadas.

Exemplo:

```text
Error_Empty_Name:
  en, fr, pt-BR, pt-PT

Futuro teste de erro A:
  en, fr, pt-BR, pt-PT

Futuro teste de erro B:
  en, fr, pt-BR, pt-PT
```

Se o projeto acrescentar italiano ou japonês, todos esses locais poderão precisar ser revisados.

Se remover um idioma, uma lista esquecida poderá continuar executando um cenário que deixou de fazer parte do suporte pretendido.

O problema não é que InlineData seja inadequado. Ele é conveniente para pequenos conjuntos de dados específicos de um teste.

O problema ocorre quando o mesmo conjunto representa uma política compartilhada por diversos testes.

## 30. Próxima etapa: centralizar os dados das culturas

O professor anuncia que pretende concentrar as culturas suportadas em uma classe e alterar a origem dos dados utilizados pelas teorias.

```text
Classe centralizada de culturas
        |
        +-- Error_Empty_Name
        |
        +-- futuro teste de erro A
        |
        +-- futuro teste de erro B
```

A ideia é permitir que uma alteração na lista seja refletida nos testes que reutilizam essa fonte.

Essa abordagem se relaciona ao princípio DRY e aos mecanismos de data-driven tests oferecidos pelo xUnit.

**Complemento:** o xUnit oferece fontes reutilizáveis como MemberData e ClassData, além de InlineData. A escolha do mecanismo, a assinatura da classe e o código efetivo ficam para a próxima aula. Não se deve atribuir antecipadamente uma implementação específica ao professor.

Também é importante distinguir centralizar a lista de casos de teste de compartilhar automaticamente uma lista dinâmica da aplicação. Se o teste descobrir os idiomas somente a partir do mesmo código que está sendo testado, uma remoção acidental de cultura pode reduzir silenciosamente a cobertura. A lista de testes deve refletir o contrato que se deseja proteger.

A gravação termina sem criar a classe centralizada.

## 31. Complemento: descarte dos recursos de resposta

Conforme estudado nas aulas 186 e 187, HttpResponseMessage e JsonDocument implementam IDisposable.

Uma versão complementar pode explicitar o descarte:

```csharp
using var result = await _httpClient
    .PostAsJsonAsync(METHOD, request);

result.StatusCode.Should().Be(HttpStatusCode.BadRequest);

var body = await result.Content.ReadAsStringAsync();

using var response = JsonDocument.Parse(body);
```

A enumeração de JsonElements deve ocorrer enquanto o documento correspondente estiver disponível.

O recurso expectedMessage é uma string e não exige esse mecanismo de descarte.

A transcrição desta aula não confirma uma refatoração de descarte; o código principal preserva o padrão reconstruído anteriormente.

## 32. Exercícios de revisão

1. Por que um teste de erro HTTP também pode verificar localização?
2. Quais são as quatro culturas utilizadas no curso?
3. Qual é a diferença entre idioma e cultura?
4. Qual a responsabilidade do CultureMiddleware?
5. Para que serve o header Accept-Language?
6. Qual a diferença entre Accept-Language e AcceptLanguage?
7. O que DefaultRequestHeaders representa?
8. Para que serve StringWithQualityHeaderValue?
9. O que representa o fator q de um header de preferência linguística?
10. Por que configurar a cultura antes do envio da requisição?
11. Qual a diferença entre CurrentCulture e CurrentUICulture?
12. O que new CultureInfo("fr") representa?
13. Por que acessar diretamente ResourceErrorMessages.NAME_EMPTY pode não produzir a mensagem esperada?
14. Quais são os parâmetros de ResourceManager.GetString utilizados na aula?
15. Qual a diferença entre ResourceManager.GetString e JsonElement.GetString?
16. O que é fallback de recursos?
17. Qual a diferença entre Fact e Theory?
18. O que cada InlineData fornece?
19. Por que utilizar cultureInfo tanto no header quanto no ResourceManager?
20. Quais resultados foram relatados nas quatro execuções?
21. Por que o teste não garante a qualidade independente da tradução?
22. Qual risco existe se expectedMessage for null?
23. Por que adicionar repetidamente valores em DefaultRequestHeaders pode ser problemático em um cliente compartilhado?
24. Que problema de manutenção o professor identifica nos InlineData?
25. A classe centralizada de culturas já foi implementada?

## 33. Resumo e mapa mental

```text
Teste localizado de nome vazio
  |
  +-- Theory
  |     +-- InlineData("fr")
  |     +-- InlineData("en")
  |     +-- InlineData("pt-BR")
  |     +-- InlineData("pt-PT")
  |
  +-- Arrange
  |     +-- builder de request
  |     +-- Name = string.Empty
  |     +-- DefaultRequestHeaders.AcceptLanguage.Add(...)
  |           +-- StringWithQualityHeaderValue(cultureInfo)
  |
  +-- Act
  |     +-- POST api/user
  |     +-- CultureMiddleware
  |     +-- validação e localização dos recursos
  |
  +-- Assert
  |     +-- HTTP 400
  |     +-- JsonDocument
  |     +-- errorMessages.EnumerateArray()
  |     +-- expectedMessage
  |     |     +-- ResourceManager.GetString
  |     |     +-- NAME_EMPTY
  |     |     +-- new CultureInfo(cultureInfo)
  |     +-- HaveCount(1).And.Contain(...)
  |
  +-- Resultado relatado
  |     +-- quatro casos aprovados
  |
  +-- Próxima aula
        +-- centralizar a lista de culturas
        +-- reutilizar os dados nos futuros testes
```

A principal evolução desta aula é testar a localização da resposta por meio do mesmo contrato HTTP utilizado por um consumidor da API.

O cliente envia Accept-Language; o middleware seleciona a cultura; a mensagem de erro é comparada com um recurso recuperado explicitamente para a cultura correspondente.

A passagem de Fact para Theory evita escrever quatro métodos separados e permite executar a mesma estrutura para en, fr, pt-BR e pt-PT.

O professor relata a aprovação das quatro culturas e identifica a necessidade de centralizar os dados de teste em uma próxima etapa.

## Referências e continuidade

- [Aula 69 — Localização da API](69_Localizacao_da_API_Resource_Files_culturas_e_tags.md)
- [Aula 70 — Fallback de recursos](70_Resource_default_fallback_de_cultura_e_preparacao_para_middleware.md)
- [Aula 71 — CultureMiddleware](71_Middleware_de_cultura_Accept-Language_CultureInfo_e_RequestDelegate.md)
- [Aula 72 — Registro do middleware e testes HTTP manuais](72_Registro_do_CultureMiddleware_Accept-Language_Postman_e_limites_do_ExceptionFilter.md)
- [Aula 73 — Validação de culturas](73_Validacao_de_cultura_suportada_CultureInfo_GetCultures_LINQ_Exists_e_short-circuit.md)
- [Aula 171 — Theory e InlineData](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md)
- [Aula 187 — Teste de integração de nome vazio](187_Testes_de_Integracao_Error_Empty_Name_BadRequest_Json_ArrayEnumerator_HaveCount_And_Contain.md)
- [Microsoft Learn — ResourceManager.GetString](https://learn.microsoft.com/pt-br/dotnet/api/system.resources.resourcemanager.getstring)
- [Microsoft Learn — ResourceManager e fallback de recursos](https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-resources-resourcemanager)
- [Microsoft Learn — CultureInfo](https://learn.microsoft.com/pt-br/dotnet/api/system.globalization.cultureinfo)
- [Microsoft Learn — HttpRequestHeaders.AcceptLanguage](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.headers.httprequestheaders.acceptlanguage)
- [Microsoft Learn — StringWithQualityHeaderValue](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.headers.stringwithqualityheadervalue)
- [Microsoft Learn — HttpClient.DefaultRequestHeaders](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpclient.defaultrequestheaders)
- [xUnit — Getting Started v2, Facts e Theories](https://xunit.net/docs/getting-started/v2/getting-started)
- [xUnit — Theory Data Attributes](https://xunit.net/docs/getting-started/v3/theory-data-attributes) (leitura complementar; a versão do pacote utilizada pelo professor não foi confirmada)
- [RFC 9110 — HTTP Semantics, Accept-Language](https://www.rfc-editor.org/rfc/rfc9110#section-12.5.4)

As referências externas fundamentam os complementos técnicos; a implementação narrada e o resultado das execuções são provenientes da transcrição.
