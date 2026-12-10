# Aula 186 — Conclusão do teste de integração de cadastro: JsonDocument, ParseAsync, RootElement e assertions do contrato JSON

> **Objetivo:** ampliar o teste HTTP de sucesso do cadastro para verificar o contrato JSON devolvido pela API, compreender a leitura da resposta como Stream, navegar em JsonDocument e confirmar a execução do cenário utilizando o banco InMemory sem inserir o novo usuário no MySQL de desenvolvimento.
>
> **Pré-requisitos:** [Aula 176 — Teste unitário do cadastro](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md), [Aula 182 — Primeiro teste HTTP](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md), [Aula 183 — Ambiente de testes](183_Testes_de_Integracao_CustomWebApplicationFactory_ConfigureWebHost_UseEnvironment_AppSettings_Test_JWT.md), [Aula 184 — EF Core InMemory](184_Testes_de_Integracao_EFCore_InMemory_ConfigureServices_AddDbContext_ServiceProvider_Isolamento.md) e [Aula 185 — Configuração condicional de migrations e MySQL](185_Testes_de_Integracao_ConfigurationExtensions_IsTestEnvironment_InMemoryTest_GetValue_Migrations_AddDbContext.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 356 linhas, início da última fala em 11min43s, conferida diretamente no arquivo enviado. O professor compara desserialização tipada e inspeção direta do JSON, utiliza ReadAsStreamAsync, JsonDocument.ParseAsync, RootElement, GetProperty e GetString, acrescenta assertions de name e token, depura a execução e consulta novamente a tabela Users no MySQL Workbench.
>
> **Fidelidade:** os nomes transcritos foneticamente são normalizados para RegisterUserTest, ReadFromJsonAsync, ReadAsStreamAsync, JsonDocument, RootElement e os demais identificadores de C#. O professor descreve a leitura como Stream na implementação e, posteriormente, refere-se oralmente a uma string durante o debug; o código reconstruído segue a primeira descrição, coerente com ParseAsync(Stream). O DTO ResponseRegisteredUserJson e a rota api/user seguem os materiais anteriores. A assertion do token é reconstruída como NotBeNullOrEmpty(), de acordo com a fala. Não há confirmação literal de todos os modificadores, namespaces ou declarações de descarte. Os complementos sobre IDisposable, exceções, contrato HTTP, tipos JSON e isolamento são separados do código narrado. O teste verde e a consulta ao MySQL são resultados relatados pelo professor; não foram reproduzidos independentemente.

## 1. Retomando a evolução dos testes de integração

Na aula 182, o primeiro teste de integração do cadastro verificava somente HTTP 201 Created. Embora tenha passado, gravou um usuário no banco MySQL de desenvolvimento.

Nas aulas seguintes, o professor preparou uma infraestrutura diferente:

| Aula | Evolução |
|---|---|
| 181 | Criação de WebAPI.Test e configuração de IClassFixture |
| 182 | HttpClient, POST e assertion de HTTP 201 |
| 183 | CustomWebApplicationFactory e ambiente Test |
| 184 | Configuração inicial do EF Core InMemory |
| 185 | Registro condicional do MySQL e execução condicional de migrations |
| 186 | Assertions do JSON e execução do teste com a configuração em memória |

O objetivo agora é verificar se a configuração anterior funciona e ampliar a qualidade da verificação realizada pelo teste.

## 2. Por que verificar apenas o status HTTP é insuficiente?

Até este momento, o método Success tinha esta estrutura:

```csharp
var request = RequestRegisterUserJsonBuilder.Build();

var result = await _httpClient
    .PostAsJsonAsync(METHOD, request);

result.StatusCode.Should().Be(HttpStatusCode.Created);
```

Esse teste verifica uma parte importante do contrato: o endpoint deve responder com 201 Created quando recebe dados válidos.

Entretanto, uma resposta 201 ainda pode apresentar problemas:

- Não conter corpo.
- Omitir o nome ou o token.
- Retornar o nome de outra pessoa.
- Retornar o token como um número.
- Retornar um token vazio.
- Utilizar uma estrutura JSON incompatível com os consumidores.

Por exemplo, a resposta abaixo poderia passar na assertion de status, embora não cumpra o contrato esperado:

```json
{
  "message": "Usuário criado"
}
```

O código de status e o corpo da resposta são dimensões complementares da interface HTTP.

## 3. Qual é o contrato de resposta do cadastro?

O UserController retorna Created e um objeto de resposta que será serializado como JSON.

Conforme os materiais anteriores, esse objeto é representado por ResponseRegisteredUserJson, contendo Name e Token.

Exemplo conceitual:

```csharp
public class ResponseRegisteredUserJson
{
    public string Name { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}
```

Na configuração usual do ASP.NET Core, as propriedades são serializadas em camelCase:

```json
{
  "name": "Bruce",
  "token": "TOKEN_FICTICIO"
}
```

TOKEN_FICTICIO é um marcador didático, não um token válido e não o valor exibido pelo professor.

A aula busca comprovar três expectativas:

1. O status HTTP é 201 Created.
2. A propriedade name existe e contém o mesmo nome enviado na requisição.
3. A propriedade token existe e contém uma string não nula e não vazia.

O professor não acrescenta, nesta aula, uma assertion específica para o header Content-Type, Location, assinatura JWT ou persistência automatizada.

## 4. Primeira alternativa: desserializar a resposta para um DTO

O professor apresenta uma abordagem que considera funcional, embora não seja a escolhida para o curso:

```csharp
var response = await result.Content
    .ReadFromJsonAsync<ResponseRegisteredUserJson>();
```

ReadFromJsonAsync é um método de extensão de HttpContent disponibilizado por System.Net.Http.Json.

A operação lê o conteúdo JSON e tenta construir um objeto do tipo informado.

Em seguida, seria possível escrever:

```csharp
response.Should().NotBeNull();
response!.Name.Should().Be(request.Name);
response.Token.Should().NotBeNullOrEmpty();
```

Esse segundo trecho é um complemento ilustrativo. O professor apresenta e descarta a desserialização antes de desenvolver as assertions nessa abordagem.

### Serialização versus desserialização

| Operação | Transformação |
|---|---|
| Serialização | Objeto C# em uma representação JSON |
| Desserialização tipada | JSON em um objeto de um tipo .NET |
| Parsing de documento JSON | JSON em uma representação navegável de sua estrutura |

Na requisição, PostAsJsonAsync serializa o DTO enviado. Na resposta, ReadFromJsonAsync poderia realizar a operação inversa.

## 5. Por que o professor prefere inspecionar diretamente o JSON?

O professor utiliza a perspectiva de um consumidor externo da API.

Um site, aplicativo mobile ou Postman recebe bytes, cabeçalhos e um documento JSON. Não precisa conhecer a classe C# interna utilizada para construir aquela resposta.

O teste de integração pode, portanto, observar o contrato externo da API de maneira mais direta, verificando os nomes e tipos das propriedades do documento retornado.

```text
API
  |
  +-- DTO interno
  |
  +-- serialização
          |
          v
      JSON HTTP
          |
          v
      Consumidor externo
```

O ponto é reduzir o acoplamento do teste de resposta ao mesmo tipo utilizado pelo servidor.

Se o servidor e o teste compartilham exatamente a mesma definição de DTO, algumas alterações no contrato podem afetar simultaneamente os dois lados. Além disso, opções de desserialização podem aceitar diferenças de capitalização ou ignorar campos adicionais.

### Ressalva técnica

Desserializar respostas em testes de integração não é uma prática incorreta por definição. Pode ser bastante útil quando se pretende verificar um contrato tipado ou o comportamento de um cliente .NET.

O importante é escolher conscientemente o que se pretende detectar e quais dependências o teste deve ter.

Um DTO independente, um schema JSON ou um cliente gerado a partir de OpenAPI também podem representar contratos externos. O professor escolhe JsonDocument para verificar diretamente as propriedades retornadas.

O próprio teste continua reutilizando RequestRegisterUserJsonBuilder para preparar a entrada. Assim, a opção de inspecionar o JSON de saída não elimina todo acoplamento aos tipos da aplicação.

## 6. Comparando as duas abordagens

| Aspecto | ReadFromJsonAsync<T> | JsonDocument |
|---|---|---|
| Representação obtida | Objeto do tipo T | Documento JSON navegável |
| Dependência de DTO | Sim, do tipo escolhido | Não precisa de DTO de resposta |
| Verificação de nomes externos | Indireta, conforme configuração do serializer | Explícita por nome de propriedade |
| Verificação de tipos | Conversão conforme regras do serializer | Inspeção explícita do tipo JSON |
| Legibilidade | Conveniente para contratos tipados | Conveniente para assertions pontuais de estrutura |
| Propriedades adicionais | Podem ser ignoradas, conforme opções | Podem ser inspecionadas |
| Recursos | Depende do objeto e da leitura | JsonDocument precisa ser descartado |

A escolha de JsonDocument não impede o uso de desserialização em outros testes. São técnicas distintas que podem coexistir.

## 7. HttpResponseMessage.Content

O método PostAsJsonAsync retorna HttpResponseMessage após await.

A propriedade Content permite acessar o corpo da resposta:

```csharp
HttpContent content = result.Content;
```

Ela não corresponde diretamente ao DTO enviado pelo controller.

A resposta HTTP possui componentes diferentes:

```text
HttpResponseMessage
   |
   +-- StatusCode
   +-- Headers
   +-- Content
          |
          +-- Headers do conteúdo
          +-- dados do corpo da resposta
```

É possível acessar o conteúdo como string, bytes, Stream ou objeto desserializado, dependendo da API escolhida.

O professor opta por obter um Stream e fornecer esse fluxo ao parser JSON.

## 8. ReadAsStreamAsync: lendo o corpo da resposta

A primeira linha da nova implementação é:

```csharp
var body = await result.Content.ReadAsStreamAsync();
```

ReadAsStreamAsync disponibiliza o conteúdo HTTP como Stream.

Sua assinatura simplificada retorna Task<Stream>. Após await, body representa um fluxo de dados.

### O que é Stream?

Stream é uma abstração de uma sequência de bytes que pode ser lida ou escrita conforme as capacidades da implementação.

Exemplos de origens de streams incluem memória, arquivos e comunicação de rede.

Neste teste, o Stream representa os bytes do corpo da resposta HTTP.

Ele não é, por si só, um objeto JSON, uma string ou uma instância de ResponseRegisteredUserJson.

**Precisão:** obter um Stream não garante que a resposta nunca tenha sido armazenada em memória. O comportamento de buffering depende da implementação de HttpContent, do cliente e das opções utilizadas. A aula não configura streaming de resposta sem buffering.

## 9. ReadAsStreamAsync versus ReadAsStringAsync

**Complemento conceitual.**

O conteúdo HTTP poderia ser lido como texto:

```csharp
var json = await result.Content.ReadAsStringAsync();
```

Nesse caso, json seria uma string que poderia ser analisada com JsonDocument.Parse(json).

A implementação narrada utiliza:

```csharp
var body = await result.Content.ReadAsStreamAsync();

var response = await JsonDocument.ParseAsync(body);
```

| Método | Valor obtido após await |
|---|---|
| ReadAsStringAsync | string |
| ReadAsStreamAsync | Stream |
| ReadFromJsonAsync<T> | Objeto desserializado do tipo T, ou null conforme o tipo e conteúdo |

A fala posterior do professor durante a depuração utiliza a palavra string, mas a sequência de implementação explicitamente seleciona ReadAsStreamAsync e ParseAsync. Por isso, a reconstrução mantém Stream.

## 10. JsonDocument e System.Text.Json

JsonDocument pertence ao namespace System.Text.Json:

```csharp
using System.Text.Json;
```

A classe fornece uma representação navegável e somente leitura de um documento JSON.

Em vez de converter a resposta para o DTO específico do servidor, permite examinar a própria estrutura JSON.

Por exemplo:

```json
{
  "name": "Bruce",
  "token": "TOKEN_FICTICIO"
}
```

A estrutura possui um objeto raiz com duas propriedades, ambas com valores do tipo string.

**Precisão:** JsonDocument não exige que o elemento raiz seja um objeto. Um documento JSON também pode representar um array, um número, uma string, um booleano ou null. Para este endpoint, o contrato esperado é um objeto.

## 11. JsonDocument.ParseAsync

O professor realiza o parsing da resposta:

```csharp
var response = await JsonDocument.ParseAsync(body);
```

O método interpreta os dados JSON codificados em UTF-8 presentes no Stream e produz um JsonDocument.

Sua assinatura simplificada é:

```csharp
Task<JsonDocument> ParseAsync(Stream utf8Json);
```

A API também possui parâmetros opcionais para configurações do documento e cancelamento.

A execução aguarda o parsing antes de acessar o documento.

```text
Stream contendo bytes JSON
          |
          v
JsonDocument.ParseAsync()
          |
          v
JsonDocument
          |
          v
Navegação nos elementos
```

Se o corpo não representar um documento JSON válido, o parser pode lançar JsonException, fazendo o teste falhar antes das assertions de propriedades.

Isso é útil porque a existência de um status 201 não garante que o corpo possa ser interpretado como JSON.

## 12. JsonDocument versus JsonElement

| Tipo | Responsabilidade |
|---|---|
| JsonDocument | Representar e gerenciar o documento JSON analisado |
| JsonElement | Representar um valor ou elemento dentro desse documento |
| JsonValueKind | Enum que identifica a categoria JSON de um elemento |

JsonDocument disponibiliza RootElement, uma propriedade do tipo JsonElement.

Cada JsonElement pode representar:

- Object
- Array
- String
- Number
- True
- False
- Null

O enum também possui Undefined, correspondente a um elemento não inicializado.

A navegação precisa respeitar a categoria do elemento. Não é possível consultar propriedades de um número como se ele fosse um objeto JSON.

## 13. RootElement: acessando a raiz

Depois do parsing, o professor utiliza:

```csharp
response.RootElement
```

Para o JSON do cadastro:

```text
RootElement (Object)
    |
    +-- name  (String)
    |
    +-- token (String)
```

RootElement não é uma lista de todas as propriedades nem uma operação de busca recursiva.

Ele representa o valor raiz do documento. No caso de um objeto, é possível acessar suas propriedades imediatamente.

Se o JSON fosse:

```json
{
  "user": {
    "name": "Bruce"
  }
}
```

a navegação até name exigiria primeiro acessar user:

```csharp
response.RootElement
    .GetProperty("user")
    .GetProperty("name");
```

Esse exemplo é complementar; o contrato narrado para o cadastro contém name e token diretamente na raiz.

## 14. GetProperty: acessando uma propriedade por nome

A linha utilizada para localizar o nome é:

```csharp
response.RootElement.GetProperty("name")
```

O método recebe o nome exato da propriedade e retorna o JsonElement correspondente.

Por exemplo, para:

```json
{
  "name": "Bruce",
  "token": "TOKEN_FICTICIO"
}
```

GetProperty("name") retorna o elemento JSON que representa "Bruce".

Se a propriedade não existir, GetProperty lança KeyNotFoundException. Se o elemento atual não for um objeto, lança InvalidOperationException.

Um documento descartado também não pode ser acessado normalmente.

Assim, mesmo sem escrever uma assertion separada de existência, o teste não pode passar normalmente se name ou token estiverem ausentes.

**Complemento:** GetProperty realiza busca apenas no objeto atual, com comparação ordinal e sensível a maiúsculas e minúsculas. Se houver propriedades duplicadas com o mesmo nome, ele retorna a última ocorrência. Portanto, essa operação não garante que o documento não contenha nomes duplicados.

## 15. PascalCase, camelCase e o contrato JSON

O professor chama atenção para a diferença entre a propriedade C# Name e a propriedade JSON name.

| Propriedade C# | Nome JSON em camelCase |
|---|---|
| Name | name |
| Token | token |
| FullName | fullName |
| UserIdentifier | userIdentifier |

PascalCase inicia cada palavra com maiúscula, inclusive a primeira.

camelCase utiliza inicial minúscula e maiúsculas no início das palavras subsequentes.

A política web convencional do System.Text.Json utiliza camelCase, mas essa configuração pode ser alterada pela aplicação.

GetProperty não converte automaticamente Name para name:

```csharp
response.RootElement.GetProperty("name"); // Nome correto
response.RootElement.GetProperty("Name"); // Falha se existir só name
```

O teste precisa utilizar os nomes efetivamente estabelecidos pelo contrato HTTP.

**Precisão:** não é uma exigência universal do JSON utilizar camelCase. É uma política de nomenclatura comum em APIs ASP.NET Core. Configurações do serializer e atributos como JsonPropertyName podem produzir outros nomes.

## 16. GetString: lendo o valor do elemento

GetProperty retorna JsonElement, não string.

Para recuperar o valor textual, o professor utiliza:

```csharp
response.RootElement
    .GetProperty("name")
    .GetString();
```

GetString retorna string? porque um valor JSON null é uma possibilidade válida para essa operação.

| Valor JSON | Comportamento de GetString |
|---|---|
| "Bruce" | Retorna a string Bruce |
| "" | Retorna uma string vazia |
| null | Retorna null |
| 123 | Lança InvalidOperationException |
| true | Lança InvalidOperationException |
| {} | Lança InvalidOperationException |
| [] | Lança InvalidOperationException |

GetString não converte automaticamente um número, booleano ou objeto para sua representação textual.

**Distinção:** GetRawText() pode devolver o texto JSON bruto de um valor. GetString() obtém o conteúdo textual de um elemento String ou retorna null para um elemento Null.

A verificação de nulidade continua sendo responsabilidade das assertions ou de outra validação explícita.

## 17. Assertion do nome retornado

O professor compara o nome recebido com o enviado na requisição:

```csharp
response.RootElement
    .GetProperty("name")
    .GetString()
    .Should()
    .Be(request.Name);
```

A expressão pode ser lida em etapas:

```csharp
JsonElement root = response.RootElement;
JsonElement nameProperty = root.GetProperty("name");
string? actualName = nameProperty.GetString();

actualName.Should().Be(request.Name);
```

A expectativa não é um nome fixo, porque o request é gerado pelo Bogus.

O teste utiliza o valor do próprio request como referência.

Se a requisição enviar Bruce, o valor retornado precisa ser Bruce.

Isso verifica não apenas que existe uma propriedade name, mas que seu valor corresponde à operação realizada.

## 18. Assertion do token

O professor duplica a estrutura anterior e altera a propriedade consultada:

```csharp
response.RootElement
    .GetProperty("token")
    .GetString()
    .Should()
    .NotBeNullOrEmpty();
```

O objetivo é verificar que a API fornece um token como string, sem ser nulo ou vazio.

O método GetProperty exige que a propriedade exista. GetString exige que o tipo seja String ou Null. A assertion seguinte rejeita null e string vazia.

### NotBeNullOrEmpty versus NotBeNullOrWhiteSpace

| Valor | NotBeNullOrEmpty | NotBeNullOrWhiteSpace |
|---|---|---|
| null | Falha | Falha |
| "" | Falha | Falha |
| "   " | Passa | Falha |
| "token" | Passa | Passa |

A aula descreve a primeira assertion. A segunda é uma possível verificação mais restritiva, apresentada somente como complemento.

A narração não mostra uma verificação de espaços em branco nem uma validação criptográfica do JWT.

## 19. O que a assertion do token realmente prova?

A presença de uma string não nula e não vazia é uma verificação mínima do contrato de resposta.

Ela não comprova:

- Que a string possui formato JWT.
- Que a assinatura é válida.
- Que o token foi emitido para o usuário cadastrado.
- Que os claims estão corretos.
- Que o token não está expirado.
- Que a API aceitará esse token em um endpoint protegido.

O professor considera suficiente a verificação mínima para o cenário apresentado.

Isso não significa que seja impossível testar a validade do token. Testes específicos podem validar assinatura, issuer, audience, expiração e claims conforme a configuração adotada, ou utilizar o token em um endpoint autorizado.

Esses testes adicionais não foram implementados nesta aula.

**Atenção:** não se deve registrar tokens reais em arquivos de estudo, logs públicos ou repositórios. Os exemplos utilizam marcadores fictícios.

## 20. Matriz de falhas que o teste consegue identificar

Considerando request.Name igual a Bruce e HTTP 201 Created:

| Corpo da resposta | Resultado esperado |
|---|---|
| {"name":"Bruce","token":"abc"} | Passa |
| {"name":"Outro","token":"abc"} | Falha na assertion de name |
| {"Name":"Bruce","token":"abc"} | Falha em GetProperty("name") |
| {"token":"abc"} | Falha por ausência de name |
| {"name":"Bruce"} | Falha por ausência de token |
| {"name":"Bruce","token":123} | Falha em GetString |
| {"name":"Bruce","token":null} | Falha em NotBeNullOrEmpty |
| {"name":"Bruce","token":""} | Falha em NotBeNullOrEmpty |
| {"name":"Bruce","token":"   "} | Pode passar na verificação adotada |
| [] | Falha ao consultar uma propriedade no array |
| texto não JSON | Falha no parsing |

Essa tabela é um conjunto de exemplos de revisão, não uma relação de cenários efetivamente executados pelo professor.

Se o status for diferente de 201, a primeira assertion falhará antes das verificações de JSON.

## 21. Implementação consolidada do teste Success

Reconstrução do código narrado:

```csharp
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

// Importar os namespaces de CustomWebApplicationFactory
// e RequestRegisterUserJsonBuilder.

public class RegisterUserTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string METHOD = "api/user";
    private readonly HttpClient _httpClient;

    public RegisterUserTest(
        CustomWebApplicationFactory webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact]
    public async Task Success()
    {
        var request = RequestRegisterUserJsonBuilder.Build();

        var result = await _httpClient
            .PostAsJsonAsync(METHOD, request);

        result.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await result.Content.ReadAsStreamAsync();

        var response = await JsonDocument.ParseAsync(body);

        response.RootElement
            .GetProperty("name")
            .GetString()
            .Should()
            .Be(request.Name);

        response.RootElement
            .GetProperty("token")
            .GetString()
            .Should()
            .NotBeNullOrEmpty();
    }
}
```

A constante, o construtor e a rota seguem as aulas anteriores. O código não foi compilado independentemente e os namespaces do projeto devem ser conferidos na solução real.

O professor amplia o teste sem alterar o contrato do UserController nem introduzir um DTO específico para desserialização de resposta.

## 22. Organizando o teste com Arrange, Act e Assert

| Fase | Operações |
|---|---|
| Arrange | Preparar o request válido com Bogus e utilizar o cliente criado pela fixture |
| Act | Enviar POST com PostAsJsonAsync |
| Assert | Verificar 201, analisar o corpo e comparar name e token |

A leitura e o parsing do corpo são operações de preparação das assertions sobre a resposta já recebida.

A divisão AAA não exige que cada fase seja limitada a uma única linha.

A execução de um teste HTTP envolve dados de entrada, o transporte da requisição, a infraestrutura de hospedagem, os serviços da aplicação e o contrato de saída.

## 23. Complemento: descarte de HttpResponseMessage, Stream e JsonDocument

A transcrição não confirma a utilização de using nas variáveis da resposta.

Como melhoria técnica separada, é importante considerar o ciclo de vida dos recursos.

JsonDocument implementa IDisposable. Seu descarte libera recursos utilizados pela representação do documento. Um JsonElement associado ao documento não deve ser utilizado depois que o documento é descartado, salvo se for clonado quando necessário.

HttpResponseMessage também implementa IDisposable. Stream oferece suporte ao descarte.

Uma versão com descarte explícito pode ser organizada assim:

```csharp
using var result = await _httpClient
    .PostAsJsonAsync(METHOD, request);

result.StatusCode.Should().Be(HttpStatusCode.Created);

using var body = await result.Content.ReadAsStreamAsync();
using var response = await JsonDocument.ParseAsync(body);

response.RootElement.GetProperty("name").GetString()
    .Should().Be(request.Name);

response.RootElement.GetProperty("token").GetString()
    .Should().NotBeNullOrEmpty();
```

Essa alteração não muda as expectativas funcionais das assertions. Ela controla o descarte dos recursos ao sair do escopo.

O HttpClient possui ciclo de vida associado à infraestrutura de testes; não deve ser recriado ou descartado arbitrariamente no meio de uma operação que ainda precisa dele.

Este exemplo é complementar e não representa uma refatoração demonstrada na gravação.

## 24. Complemento: TryGetProperty e ValueKind

GetProperty é suficiente quando a ausência de uma propriedade obrigatória deve fazer o teste falhar.

Outra possibilidade é tornar a verificação de existência e tipo mais explícita:

```csharp
var root = response.RootElement;

root.ValueKind.Should().Be(JsonValueKind.Object);

root.TryGetProperty("name", out var name)
    .Should().BeTrue();

name.ValueKind.Should().Be(JsonValueKind.String);

name.GetString().Should().Be(request.Name);
```

TryGetProperty retorna um booleano indicando se a propriedade foi encontrada e entrega o JsonElement pelo parâmetro out.

Ele também realiza comparação sensível a maiúsculas e minúsculas e exige que o elemento atual seja um objeto.

A vantagem é poder produzir uma falha de assertion mais direcionada à condição que se pretende verificar.

A abordagem original é compacta e válida para o objetivo do curso.

**Complemento:** se o contrato exigir rejeitar propriedades adicionais, impedir duplicidades ou validar uma estrutura mais ampla, será necessário acrescentar verificações específicas, por exemplo com EnumerateObject ou uma estratégia de validação de schema. GetProperty isoladamente não cobre essas regras.

## 25. Depuração do teste com o ambiente InMemory

O professor coloca breakpoints na factory, no Program.cs, no teste e na API.

A execução utiliza Debug Test no Visual Studio, também acessível pelo atalho Ctrl+R, Ctrl+T conforme a configuração demonstrada.

A sequência relatada é:

1. A factory prepara o ambiente de teste e constrói o provider.
2. O startup identifica o modo de teste por IsTestEnvironment.
3. A chamada de migration é ignorada.
4. O método Success começa.
5. O builder gera uma requisição para um usuário fictício chamado Bruce.
6. O cliente envia o POST para a API.
7. O breakpoint no endpoint confirma a chegada dos dados.
8. A resposta retorna com status Created.
9. O documento JSON apresenta name e token.
10. A comparação de name com request.Name passa.
11. A verificação de token passa.
12. O teste é apresentado como aprovado.

O exemplo não reproduz e-mail, senha ou JWT específicos da demonstração.

Esse é o primeiro teste de integração relatado como aprovado depois das mudanças de ambiente e persistência das aulas 183 a 185.

## 26. Conferência manual no MySQL Workbench

Na aula 182, o teste anterior havia introduzido um usuário no MySQL de desenvolvimento.

Agora o professor consulta novamente a tabela Users, atualiza o resultado no Workbench e verifica que continuam existindo os três registros anteriores.

O usuário Bruce, gerado pelo novo teste, não aparece na consulta.

| Observação | Resultado relatado |
|---|---|
| Registros antes da nova consulta | 3 |
| Registros depois da atualização | 3 |
| Novo usuário fictício na consulta | Não encontrado |
| Teste HTTP | Aprovado |
| Assertions de name e token | Aprovadas |

O conjunto formado pela configuração InMemory, pela depuração e pela ausência do novo usuário no MySQL é consistente com o objetivo de evitar a gravação no banco de desenvolvimento.

**Limite da evidência:** a consulta manual não constitui uma assertion automatizada de isolamento. A demonstração também não inspeciona diretamente o provedor efetivo ou o registro armazenado no InMemory por meio de uma assertion específica.

Ela comprova o resultado observado nessa execução, não a impossibilidade de acesso a outros bancos em qualquer configuração futura.

## 27. O que ainda não foi testado?

| Verificação | Situação na aula |
|---|---|
| Status HTTP exatamente 201 | Assertion aprovada |
| Corpo analisável como JSON | Parsing concluído |
| Existência das propriedades name e token | Verificada pelo acesso |
| Nome correspondente ao request | Assertion aprovada |
| Token string não nula nem vazia | Assertion aprovada |
| Ausência do novo usuário no MySQL consultado | Conferência manual |
| Provedor efetivo inspecionado automaticamente | Não demonstrado |
| Registro consultado diretamente no InMemory | Não demonstrado |
| Validação criptográfica do JWT | Não implementada |
| Content-Type e demais headers | Sem assertion específica |
| Isolamento entre múltiplos testes | Ainda não demonstrado |
| Cenários HTTP de erro | Próxima etapa |

A aula conclui o cenário de sucesso de acordo com o escopo proposto pelo professor.

Ela não comprova cobertura integral de todos os contratos, persistência ou regras de autenticação.

## 28. Exercícios de revisão

1. Por que verificar somente o status 201 não é suficiente para validar o contrato de saída do endpoint?
2. Qual a diferença entre ReadFromJsonAsync<T> e JsonDocument.ParseAsync?
3. Por que o professor prefere não compartilhar o DTO de resposta na assertion?
4. Desserializar para um DTO em testes de integração é sempre incorreto? Justifique.
5. Qual a finalidade de HttpResponseMessage.Content?
6. O que ReadAsStreamAsync retorna após await?
7. Qual a função de JsonDocument?
8. Qual a diferença entre JsonDocument e JsonElement?
9. O que RootElement representa?
10. O que acontece se GetProperty receber um nome inexistente?
11. GetProperty diferencia name de Name?
12. Por que o curso utiliza name no JSON em vez de Name?
13. O que GetString retorna quando o valor JSON é null?
14. GetString converte automaticamente um número em string?
15. Por que o nome recebido é comparado com request.Name?
16. Qual a diferença entre NotBeNullOrEmpty e NotBeNullOrWhiteSpace?
17. Uma string não vazia garante que o JWT é válido?
18. Por que JsonDocument deve ser descartado?
19. Qual a diferença entre GetProperty e TryGetProperty?
20. O que a conferência manual do MySQL demonstra? O que ela não garante?

## 29. Resumo e mapa mental

```text
RegisterUserTest.Success()
  |
  +-- Arrange
  |     +-- RequestRegisterUserJsonBuilder.Build()
  |
  +-- Act
  |     +-- HttpClient.PostAsJsonAsync()
  |
  +-- Assert
  |     +-- StatusCode == 201 Created
  |     +-- Content.ReadAsStreamAsync()
  |     +-- JsonDocument.ParseAsync()
  |     +-- RootElement
  |           +-- GetProperty("name")
  |           |     +-- GetString()
  |           |     +-- Be(request.Name)
  |           |
  |           +-- GetProperty("token")
  |                 +-- GetString()
  |                 +-- NotBeNullOrEmpty()
  |
  +-- Ambiente
  |     +-- CustomWebApplicationFactory
  |     +-- Test / InMemoryTest
  |     +-- EF Core InMemory
  |     +-- MySQL e migrations normais ignorados
  |
  +-- Resultado relatado
  |     +-- teste aprovado
  |     +-- novo usuário ausente do MySQL consultado
  |
  +-- Próximas etapas
        +-- testes de erro
        +-- novas assertions conforme o contrato
```

A principal evolução consiste em ampliar a verificação do teste HTTP para observar o documento JSON efetivamente recebido pelo consumidor.

JsonDocument permite examinar propriedades, tipos e valores sem desserializar a resposta para o DTO interno da API.

O teste de sucesso passa a verificar status, nome e presença mínima do token. A execução relatada pelo professor também indica que a configuração InMemory evita a inserção do novo usuário no banco MySQL consultado.

Os cenários de erro do cadastro serão abordados na próxima aula.

## Referências e continuidade

- [Aula 176 — Teste unitário do cadastro](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md)
- [Aula 182 — HttpClient e primeiro teste HTTP](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md)
- [Aula 183 — CustomWebApplicationFactory](183_Testes_de_Integracao_CustomWebApplicationFactory_ConfigureWebHost_UseEnvironment_AppSettings_Test_JWT.md)
- [Aula 184 — EF Core InMemory](184_Testes_de_Integracao_EFCore_InMemory_ConfigureServices_AddDbContext_ServiceProvider_Isolamento.md)
- [Aula 185 — Migrations e registro condicional de MySQL](185_Testes_de_Integracao_ConfigurationExtensions_IsTestEnvironment_InMemoryTest_GetValue_Migrations_AddDbContext.md)
- [Microsoft Learn — DOM JSON com System.Text.Json](https://learn.microsoft.com/pt-br/dotnet/standard/serialization/system-text-json/use-dom)
- [Microsoft Learn — JsonDocument](https://learn.microsoft.com/pt-br/dotnet/api/system.text.json.jsondocument)
- [Microsoft Learn — JsonElement.GetProperty](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.getproperty)
- [Microsoft Learn — JsonElement.GetString](https://learn.microsoft.com/pt-br/dotnet/api/system.text.json.jsonelement.getstring)
- [Microsoft Learn — JsonElement.TryGetProperty](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.trygetproperty)
- [Microsoft Learn — Políticas de nomenclatura JSON](https://learn.microsoft.com/pt-br/dotnet/standard/serialization/system-text-json/customize-properties)
- [Microsoft Learn — Opções web do JsonSerializer](https://learn.microsoft.com/pt-br/dotnet/standard/serialization/system-text-json/configure-options)

As referências externas fundamentam os complementos técnicos e não substituem a transcrição do curso.
