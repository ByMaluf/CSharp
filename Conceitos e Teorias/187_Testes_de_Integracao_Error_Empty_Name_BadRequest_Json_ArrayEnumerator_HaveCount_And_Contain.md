# Aula 187 — Teste de integração de erro no cadastro: BadRequest, errorMessages, EnumerateArray e assertions encadeadas

> **Objetivo:** implementar o primeiro cenário negativo de integração do cadastro, provocar um erro de validação controlado e verificar tanto o status HTTP 400 quanto a quantidade e o conteúdo das mensagens de erro retornadas no contrato JSON.
>
> **Pré-requisitos:** [Aula 71 — CultureMiddleware e Accept-Language](71_Middleware_de_cultura_Accept-Language_CultureInfo_e_RequestDelegate.md), [Aula 114 — ExceptionFilter e códigos HTTP](114_SOLID_OCP_Open_Closed_Principle_Polimorfismo_ExceptionFilter_StatusCode_GetErrors.md), [Aula 156 — RegisterUserValidator](156_Cadastro_User_RegisterUserUseCase_FluentValidation_Generics_PropertyValidator_SetValidator.md), [Aula 171 — Testes unitários do validator](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md), [Aula 177 — Teste unitário de nome vazio](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md) e [Aula 186 — Assertions do contrato JSON de sucesso](186_Testes_de_Integracao_RegisterUserTest_JsonDocument_ParseAsync_RootElement_GetProperty_GetString_Assertions.md).
>
> **Fonte:** transcrição colada diretamente pelo aluno, com início da última fala em 09min12s. O professor cria Error_Empty_Name, envia um request cujo Name é string.Empty, verifica BadRequest e errorMessages, utiliza EnumerateArray, HaveCount(1), And e Contain com uma expressão lambda, demonstra a aprovação do teste em debug e anuncia a verificação das traduções na próxima aula.
>
> **Fidelidade:** os identificadores transcritos foneticamente são normalizados para Should, HaveCount, And, Contain, JsonElement, RootElement, ErrorOnValidationException e ResourceErrorMessages.NAME_EMPTY. O nome do método Error_Empty_Name e a grafia da classe de recursos são reconstruções coerentes com a narração e as aulas anteriores. A aula menciona ReadAsStringAsync nesta gravação, enquanto a aula 186 utilizava ReadAsStreamAsync e ParseAsync; o código principal utiliza ReadAsStringAsync seguido de JsonDocument.Parse(string), combinação compatível com o tipo obtido. A linha exata do parsing não é integralmente lida. O teste aprovado é um resultado relatado pelo professor, não uma execução independente. A frase final sobre a necessidade de testes adicionais apresenta uma aparente inconsistência de transcrição; a posição predominante e reiterada do professor é não repetir obrigatoriamente todos os testes do validator na integração. Complementos técnicos estão identificados separadamente.

## 1. Do caminho feliz ao cenário negativo

Na aula 186, o teste Success foi concluído com três expectativas:

- HTTP 201 Created.
- Propriedade name correspondente ao nome enviado.
- Propriedade token não nula nem vazia.

O professor também confirmou, por inspeção do MySQL Workbench, que o usuário gerado naquela execução não apareceu no banco de desenvolvimento.

Agora a pergunta muda:

> Como a API se comporta quando recebe uma requisição inválida?

Uma aplicação não deve ser considerada correta apenas porque responde adequadamente a entradas válidas. Ela precisa rejeitar entradas inválidas segundo as regras de negócio e fornecer um contrato de erro consistente.

A aula implementa o cenário em que o nome do usuário está vazio.

## 2. Qual é a diferença entre um teste de sucesso e um teste de erro?

| Aspecto | Success | Error_Empty_Name |
|---|---|---|
| Entrada | Nome, e-mail e senha válidos | Nome vazio; demais campos inicialmente válidos |
| Regra de negócio | Cadastro permitido | Cadastro rejeitado |
| Status esperado | 201 Created | 400 Bad Request |
| Corpo esperado | name e token | errorMessages |
| Resultado esperado do teste | Aprovado | Aprovado |

O teste de erro não procura fazer a suíte ficar vermelha. Ele verifica se a aplicação reage da maneira esperada diante de uma situação inválida.

Se a API aceitar indevidamente um cadastro sem nome, o teste negativo deverá falhar.

O erro da operação de negócio é, portanto, o comportamento correto neste cenário.

## 3. Preparando uma única condição inválida

O professor reutiliza o builder de requests já existente:

```csharp
var request = RequestRegisterUserJsonBuilder.Build();

request.Name = string.Empty;
```

A primeira linha cria um request com dados que pretendem atender às regras de validação.

A segunda linha modifica apenas a propriedade Name, forçando um erro específico.

### Por que não criar um request inteiramente vazio?

Um objeto inteiramente vazio poderia provocar vários erros ao mesmo tempo, incluindo nome, e-mail e senha.

Isso dificultaria determinar se a resposta foi produzida especificamente pela regra de nome obrigatório.

Ao alterar apenas uma propriedade, o teste procura manter as demais condições válidas.

```text
Builder
  -> Name válido
  -> Email válido
  -> Password válida

Alteração controlada
  -> Name = ""
  -> Email permanece válido
  -> Password permanece válida
```

Essa estratégia já foi utilizada nos testes unitários do validator e do caso de uso.

**Complemento:** os dados gerados pelo Bogus são variáveis. A expectativa de exatamente um erro pressupõe que os demais campos sejam válidos e que o e-mail não coincida com um cadastro anterior no armazenamento compartilhado. Quando necessário, controlar deterministicamente os dados e o estado do banco torna o teste mais confiável.

## 4. string.Empty, string vazia, null e espaços em branco

O teste atual utiliza:

```csharp
request.Name = string.Empty;
```

string.Empty representa uma string de comprimento zero, equivalente a "".

Ela é diferente de null e de uma string contendo espaços.

| Valor | Significado |
|---|---|
| string.Empty ou "" | String existente com comprimento zero |
| null | Ausência de referência/valor textual |
| "   " | String existente contendo espaços |
| "Douglas" | String existente com conteúdo |

O professor testa especificamente o nome vazio nesta aula.

Outras entradas podem ser relevantes para a validação de campos obrigatórios, mas não foram executadas como cenários HTTP adicionais nesta gravação.

## 5. Enviando uma requisição inválida pelo HttpClient

A infraestrutura de integração permanece a mesma das aulas anteriores.

O HttpClient é criado pela CustomWebApplicationFactory, a API está hospedada com as configurações de Test e a persistência utiliza a estratégia InMemory preparada anteriormente.

O teste envia o request inválido ao endpoint de cadastro:

```csharp
var result = await _httpClient
    .PostAsJsonAsync(METHOD, request);
```

A constante METHOD representa a rota api/user adotada nas aulas anteriores.

O método PostAsJsonAsync não impede o envio de dados semanticamente inválidos. Ele serializa o objeto e envia a requisição.

É responsabilidade da aplicação interpretar a entrada e aplicar as regras do endpoint.

## 6. Fluxo interno esperado da requisição inválida

Conforme a arquitetura estudada, a requisição passa pelo controller e pelo caso de uso de cadastro.

```text
POST api/user
     |
     v
UserController
     |
     v
RegisterUserUseCase
     |
     v
RegisterUserValidator
     |
     +-- Name vazio -> ValidationFailure
     |
     v
Use Case interpreta o resultado
     |
     v
ErrorOnValidationException
     |
     v
ExceptionFilter / tratamento de erro
     |
     v
HTTP 400 + errorMessages
     |
     v
Assertions do teste
```

O professor explica que o validator não deve permitir o cadastro com nome vazio e que a resposta será BadRequest.

**Precisão:** o FluentValidation normalmente produz um ValidationResult ao executar Validate. No fluxo já estudado, o caso de uso interpreta os erros e lança ErrorOnValidationException. Não se deve atribuir necessariamente o lançamento dessa exceção customizada diretamente ao validator.

A camada HTTP traduz o erro de aplicação para o status e o corpo definidos pelo contrato do projeto.

## 7. Exceção interna versus resposta HTTP

A aula 177 verificava diretamente o comportamento do RegisterUserUseCase:

```csharp
var act = async () => await useCase.Execute(request);

await act.Should()
    .ThrowAsync<ErrorOnValidationException>();
```

No teste HTTP, a expectativa é diferente:

```csharp
var result = await _httpClient
    .PostAsJsonAsync(METHOD, request);

result.StatusCode.Should()
    .Be(HttpStatusCode.BadRequest);
```

| Teste unitário | Teste de integração HTTP |
|---|---|
| Invoca Execute diretamente | Envia uma requisição ao endpoint |
| Observa a exceção customizada | Observa a resposta HTTP |
| Verifica GetErrors da exceção | Verifica errorMessages no JSON |
| Não depende do pipeline HTTP | Exercita a integração com a camada HTTP |

O cliente externo não precisa conhecer ErrorOnValidationException.

Ele precisa receber uma resposta compatível com o contrato divulgado pela API.

**Complemento:** HttpClient normalmente retorna HttpResponseMessage mesmo quando o servidor responde com 400. O código de status não provoca automaticamente uma exceção apenas por indicar erro. Uma chamada a EnsureSuccessStatusCode, por exemplo, alteraria esse comportamento e lançaria para respostas fora da faixa de sucesso. Essa chamada não faz parte do teste atual.

## 8. Assertion de HTTP 400 Bad Request

O professor altera a expectativa utilizada no teste de sucesso:

```csharp
result.StatusCode.Should()
    .Be(HttpStatusCode.BadRequest);
```

BadRequest representa o código HTTP 400.

O projeto decidiu utilizar esse status para erros de validação como nome vazio.

| Status recebido | Resultado da assertion |
|---|---|
| 400 Bad Request | Passa |
| 201 Created | Falha |
| 422 Unprocessable Content | Falha |
| 500 Internal Server Error | Falha |

A comparação exige exatamente o código definido pelo contrato.

Não basta verificar que a resposta indica algum erro, porque 500 representaria uma falha inesperada do servidor, e 422 seria outro contrato HTTP.

A escolha de 400 corresponde ao projeto CashFlow. Outras APIs podem adotar códigos e formatos diferentes para determinados tipos de entrada inválida.

## 9. O contrato JSON das respostas de erro

Além de BadRequest, a API deve devolver um objeto contendo as mensagens de validação.

Exemplo ilustrativo:

```json
{
  "errorMessages": [
    "MENSAGEM_DE_NOME_OBRIGATORIO"
  ]
}
```

O marcador não é a mensagem literal da aplicação. O professor recupera o texto esperado por meio do recurso ResourceErrorMessages.NAME_EMPTY.

A propriedade errorMessages representa uma coleção, e não uma única string.

Compare:

```json
{
  "errorMessages": "Mensagem de erro"
}
```

com:

```json
{
  "errorMessages": [
    "Mensagem de erro"
  ]
}
```

Os documentos possuem formatos diferentes. No primeiro, errorMessages é String; no segundo, Array.

A aula pretende verificar o segundo formato, conforme a resposta de erro estabelecida pelo projeto.

**Precisão:** esse é o formato customizado do CashFlow, não um formato obrigatório de respostas HTTP 400. A resposta padrão de validação de outros projetos ASP.NET Core pode utilizar ProblemDetails ou ValidationProblemDetails.

## 10. Lendo e interpretando o corpo da resposta

O professor menciona ReadAsStringAsync e a criação de um JsonDocument.

Uma reconstrução coerente é:

```csharp
var body = await result.Content.ReadAsStringAsync();

var response = JsonDocument.Parse(body);
```

ReadAsStringAsync retorna Task<string>.

Após await, body contém o texto da resposta.

JsonDocument.Parse recebe esse texto e produz uma representação navegável do JSON.

### Relação com a aula 186

Na aula anterior, o professor utilizou o caminho baseado em Stream:

```csharp
var body = await result.Content.ReadAsStreamAsync();

var response = await JsonDocument.ParseAsync(body);
```

As duas abordagens permitem examinar o documento.

| Entrada | Método de parsing |
|---|---|
| string | JsonDocument.Parse(string) |
| Stream | JsonDocument.ParseAsync(Stream) |

A linha exata do parsing nesta aula não foi integralmente narrada. A versão principal utiliza Parse porque o professor menciona explicitamente ReadAsStringAsync.

Não se deve utilizar diretamente ParseAsync(body) quando body é string, pois a sobrecarga em questão espera um Stream.

## 11. Acessando errorMessages com RootElement e GetProperty

O documento analisado disponibiliza sua raiz:

```csharp
response.RootElement
```

Como o contrato de erro utiliza um objeto JSON, o teste pode acessar a propriedade:

```csharp
response.RootElement.GetProperty("errorMessages")
```

O resultado é JsonElement.

O nome deve corresponder à grafia efetiva da resposta.

O professor recorda a política camelCase utilizada no curso:

```text
ErrorMessages -> errorMessages
```

GetProperty realiza comparação sensível a maiúsculas e minúsculas. Se a propriedade estiver ausente ou utilizar uma grafia diferente, a chamada falhará.

CamelCase é uma política de serialização escolhida, não uma regra obrigatória do formato JSON.

## 12. EnumerateArray: percorrendo os elementos da coleção JSON

A nova operação apresentada é:

```csharp
var errors = response.RootElement
    .GetProperty("errorMessages")
    .EnumerateArray();
```

EnumerateArray retorna JsonElement.ArrayEnumerator.

Ele permite enumerar os valores contidos no array JSON.

```text
RootElement (Object)
  |
  +-- errorMessages (Array)
           |
           +-- elemento 0 (String)
           +-- elemento 1 (String), se existir
           +-- ...
```

A chamada também verifica indiretamente a categoria do elemento: se errorMessages não representar um array, EnumerateArray lança InvalidOperationException.

Assim, o teste não aceita indistintamente uma string, um objeto ou um array.

## 13. JsonElement.ArrayEnumerator não é uma List<string>

O professor descreve o resultado como uma lista para facilitar a compreensão.

Tecnicamente, ArrayEnumerator é uma struct que implementa IEnumerable<JsonElement> e IEnumerator<JsonElement>, além de suas interfaces não genéricas correspondentes.

| Tipo | O que representa |
|---|---|
| JsonElement | Um valor dentro do documento JSON |
| JsonElement.ArrayEnumerator | Um enumerador que também pode ser utilizado como sequência enumerável de elementos JSON |
| IEnumerable<JsonElement> | Contrato para percorrer os elementos |
| List<string> | Coleção materializada de strings, com operações próprias de lista |

O array recebido não foi desserializado em List<string>.

Cada elemento continua representado por JsonElement, independentemente de o contrato esperar mensagens textuais.

É por isso que precisamos chamar GetString sobre o elemento individual.

**Complemento:** EnumerateArray não precisa materializar previamente todos os elementos em uma nova lista de strings. Se for necessário obter essa lista, seria possível projetar os elementos com LINQ e materializar o resultado, como demonstrado posteriormente neste material.

## 14. HaveCount(1): verificando a quantidade exata de erros

O professor começa pela seguinte assertion:

```csharp
errors.Should().HaveCount(1);
```

HaveCount exige que a coleção enumerável possua exatamente a quantidade informada.

O cenário foi preparado para provocar apenas a regra de nome vazio.

| Quantidade retornada | Resultado |
|---|---|
| 0 | Falha |
| 1 | Passa nessa assertion |
| 2 | Falha |
| Mais de 2 | Falha |

Essa condição identifica erros adicionais inesperados ou a ausência completa de mensagens.

Contudo, uma lista com uma mensagem incorreta também passaria em HaveCount(1).

Por isso, a próxima assertion verifica o conteúdo.

## 15. Por que verificar a quantidade não basta?

Considere estas respostas ilustrativas:

```json
{
  "errorMessages": ["Nome obrigatório"]
}
```

```json
{
  "errorMessages": ["E-mail inválido"]
}
```

Ambas possuem exatamente um elemento.

A primeira representa o erro esperado; a segunda representa um erro diferente do que o cenário pretende provocar.

Uma assertion exclusivamente quantitativa não distingue esses resultados.

O professor acrescenta Contain para exigir que a mensagem esperada esteja entre os elementos retornados.

## 16. Encadeando assertions com And

O FluentAssertions permite escrever verificações encadeadas.

```csharp
errors.Should()
    .HaveCount(1)
    .And
    .Contain(error =>
        error.GetString()! ==
        ResourceErrorMessages.NAME_EMPTY);
```

And é um membro do mecanismo fluente de constraints utilizado para continuar a cadeia de assertions sobre a coleção.

Observe que a sintaxe utiliza:

```csharp
.And
```

e não:

```csharp
.And()
```

Também não é o operador lógico && da linguagem C#.

A primeira assertion verifica a quantidade. A segunda verifica a existência de um elemento que satisfaça o predicado.

Se ambas passarem, sabemos que a coleção possui exatamente um elemento e que esse elemento corresponde à mensagem esperada.

Uma forma conceitualmente equivalente seria escrever as duas assertions separadamente:

```csharp
errors.Should().HaveCount(1);

errors.Should().Contain(error =>
    error.GetString() ==
    ResourceErrorMessages.NAME_EMPTY);
```

O professor prefere a cadeia fluente para agrupar as condições relacionadas à mesma coleção.

## 17. Contain e expressões lambda

A chamada apresentada utiliza uma expressão lambda:

```csharp
error => error.GetString()! ==
         ResourceErrorMessages.NAME_EMPTY
```

A expressão representa uma condição sobre cada elemento da coleção.

Nesse contexto:

- error representa um JsonElement.
- GetString tenta recuperar o valor textual desse elemento.
- ResourceErrorMessages.NAME_EMPTY fornece a mensagem esperada.
- A comparação == produz um booleano.

Contain exige que pelo menos um elemento satisfaça essa condição.

Exemplo equivalente de raciocínio, usando LINQ como ilustração:

```csharp
bool found = errors.Any(error =>
    error.GetString() ==
    ResourceErrorMessages.NAME_EMPTY);
```

Esse trecho é um complemento conceitual. O teste efetivamente ensinado utiliza FluentAssertions. Além de expressar a expectativa, a biblioteca fornece informações próprias de falha de assertion.

## 18. HaveCount e Contain: o significado conjunto

As duas condições possuem papéis complementares.

| Conteúdo da coleção | HaveCount(1) | Contain(mensagem esperada) | Resultado conjunto |
|---|---|---|---|
| Apenas a mensagem esperada | Passa | Passa | Passa |
| Nenhuma mensagem | Falha | Falha | Falha |
| Apenas outra mensagem | Passa | Falha | Falha |
| Mensagem esperada e outra mensagem | Falha | Passa | Falha |
| Duas mensagens esperadas iguais | Falha | Passa | Falha |

A tabela representa os resultados lógicos de cada condição, consideradas isoladamente. Em uma execução normal do teste encadeado, uma assertion anterior que lance uma exceção pode impedir a avaliação da seguinte.

A exigência de exatamente um erro é coerente com a preparação de uma única condição inválida.

## 19. GetString retorna string? e o operador null-forgiving

O professor observa um aviso de nulabilidade e acrescenta o operador ! após GetString:

```csharp
error.GetString()!
```

Esse operador é chamado null-forgiving operator.

Ele informa à análise de nulabilidade do compilador que a expressão deve ser tratada como não nula naquele ponto.

### O que ! não faz

O operador não:

- Transforma null em string vazia.
- Garante que o valor seja não nulo em execução.
- Lança uma exceção automaticamente se o valor for null.
- Modifica o JSON recebido.
- Substitui uma assertion de nulidade.

Seu efeito está relacionado à análise estática do código.

Exemplo:

```csharp
string? value = null;

string text = value!;
```

Apesar de a atribuição suprimir o aviso correspondente, text continua recebendo null em runtime.

Se uma operação posterior tentar acessar text.Length, poderá ocorrer NullReferenceException.

No teste do professor, a expressão compara o resultado de GetString com uma mensagem esperada.

Quando a mensagem esperada é uma string não nula, a igualdade já pode lidar com null sem dereferenciar a string.

```csharp
error.GetString() == ResourceErrorMessages.NAME_EMPTY
```

Essa comparação é suficiente do ponto de vista lógico para rejeitar null nesse cenário. O operador ! não é necessário para tornar a comparação segura. Sua presença segue a reconstrução da escolha narrada pelo professor.

Não é possível confirmar qual diagnóstico específico foi exibido pela IDE, pois a transcrição não mostra o código do warning.

## 20. Como o teste reage a propriedades e tipos incompatíveis?

Considerando HTTP 400 e uma mensagem esperada não nula:

| Corpo ou situação | Resultado esperado |
|---|---|
| errorMessages com uma mensagem correta | Passa |
| errorMessages ausente | GetProperty falha |
| errorMessages como string | EnumerateArray falha |
| errorMessages como objeto | EnumerateArray falha |
| errorMessages como null | EnumerateArray falha |
| errorMessages como array vazio | HaveCount falha |
| Array com duas mensagens | HaveCount falha |
| Array com uma mensagem diferente | Contain falha |
| Array com um elemento null | GetString retorna null; a comparação não corresponde |
| Array com um número | GetString lança InvalidOperationException |
| JSON malformado | Parsing falha |

A matriz é uma análise complementar; não corresponde a múltiplas execuções realizadas na gravação.

Ela mostra que uma sequência pequena de verificações pode detectar diferentes violações de estrutura, quantidade, tipo e valor.

## 21. ResourceErrorMessages.NAME_EMPTY e localização

Para evitar escrever manualmente a mensagem esperada, o professor consulta o RegisterUserValidator e utiliza o mesmo recurso associado à regra de nome vazio.

```csharp
ResourceErrorMessages.NAME_EMPTY
```

O identificador segue a convenção reconstruída nas aulas 171 e 177.

Os resource files da aplicação já foram estudados no contexto da localização e do CultureMiddleware.

A vantagem de reutilizar o recurso é evitar duplicar um texto que pode variar conforme a cultura e os arquivos de tradução.

### Ressalva sobre a independência da expectativa

Ao utilizar o mesmo recurso da aplicação, o teste verifica se a API selecionou e devolveu a mensagem correspondente à regra esperada.

Entretanto, essa estratégia não comprova de forma independente que o texto do recurso está traduzido corretamente. Uma tradução incorreta no próprio arquivo pode ser compartilhada tanto pelo resultado quanto pela expectativa.

Além disso, a cultura utilizada para resolver o recurso no teste precisa ser coerente com a cultura aplicada à requisição.

Na próxima aula, o professor pretende controlar o idioma da chamada e verificar a tradução devolvida.

## 22. Implementação consolidada do teste de erro

Reconstrução da função adicionada à classe RegisterUserTest:

```csharp
[Fact]
public async Task Error_Empty_Name()
{
    // Arrange
    var request = RequestRegisterUserJsonBuilder.Build();
    request.Name = string.Empty;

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

    errors.Should()
        .HaveCount(1)
        .And
        .Contain(error =>
            error.GetString()! ==
            ResourceErrorMessages.NAME_EMPTY);
}
```

Os namespaces relevantes incluem:

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;
```

Os namespaces dos builders e recursos devem corresponder à organização real da solução.

O campo _httpClient, a constante METHOD e o construtor da classe permanecem como nas aulas anteriores.

Esse trecho é uma reconstrução do código narrado; não foi compilado independentemente. A escolha de Parse(string) preserva a leitura com ReadAsStringAsync mencionada pelo professor.

## 23. Complemento: descarte de recursos e alternativas de assertion

Como explicado na aula 186, HttpResponseMessage e JsonDocument implementam IDisposable.

É possível explicitar o descarte no código:

```csharp
using var result = await _httpClient
    .PostAsJsonAsync(METHOD, request);

result.StatusCode.Should().Be(HttpStatusCode.BadRequest);

var body = await result.Content.ReadAsStringAsync();

using var response = JsonDocument.Parse(body);
```

Os JsonElements associados ao documento devem ser utilizados enquanto ele estiver disponível.

Outra possibilidade é utilizar GetArrayLength para verificar diretamente o comprimento e acessar o único elemento:

```csharp
var errors = response.RootElement
    .GetProperty("errorMessages");

errors.GetArrayLength().Should().Be(1);

errors[0].GetString()
    .Should().Be(ResourceErrorMessages.NAME_EMPTY);
```

Também seria possível utilizar LINQ para obter uma sequência de strings:

```csharp
var messages = response.RootElement
    .GetProperty("errorMessages")
    .EnumerateArray()
    .Select(error => error.GetString())
    .ToArray();

messages.Should()
    .ContainSingle()
    .Which.Should().Be(ResourceErrorMessages.NAME_EMPTY);
```

Essa variante exige System.Linq quando o namespace não estiver disponível por implicit usings.

As alternativas são complementos didáticos. O professor mantém EnumerateArray, HaveCount, And e Contain.

## 24. Depuração e resultado demonstrado

O professor executa Debug Test, utilizando o atalho Ctrl+R, Ctrl+T conforme a configuração do Visual Studio apresentada no curso.

A sequência relatada é:

1. O builder gera um request para um usuário fictício.
2. Name é alterado para string.Empty.
3. E-mail e senha permanecem preenchidos.
4. O POST é enviado.
5. A resposta retorna BadRequest, código 400.
6. O corpo é analisado como JSON.
7. A propriedade errorMessages é identificada como array.
8. A quantidade esperada de um elemento é verificada.
9. A mensagem corresponde ao recurso de nome vazio.
10. O teste fica verde.

A aula demonstra o teste de erro aprovado segundo o relato do professor.

A gravação não apresenta uma nova consulta ao banco para comprovar que nenhum registro foi persistido durante a operação inválida, nem uma assertion automatizada de ausência de gravação.

Também não apresenta uma execução conjunta de toda a suíte, métricas de cobertura ou resultados dos testes de localização.

## 25. É necessário repetir todas as validações nos testes de integração?

O professor apresenta uma estratégia de distribuição de responsabilidades entre as categorias de testes.

Os testes unitários anteriores verificaram regras de validação de nome, e-mail e senha. Os testes de casos de uso verificaram o comportamento de negócio diante de condições inválidas.

O objetivo principal da integração HTTP é observar se essas partes trabalham juntas e produzem a resposta adequada.

| Nível | Exemplos de responsabilidades |
|---|---|
| Validator | Exercitar entradas vazias, formatos inválidos e demais regras |
| Use Case | Verificar decisões de negócio e tratamento do resultado da validação |
| Integração HTTP | Exercitar roteamento, composição, status, tratamento de erro e contrato JSON |

A posição predominante do professor é que não é obrigatório reproduzir todas as combinações de validação já cobertas pelos testes unitários.

Ele deixa a decisão de acrescentar outros cenários HTTP a critério do aluno.

**Ressalva:** a transcrição contém, perto do encerramento, a expressão eu acho necessário, seguida novamente de uma afirmação de que não precisa repetir os casos. O sentido reiterado da explicação é evitar repetição indiscriminada, não estabelecer uma proibição de novos testes de integração.

## 26. Complemento: cobertura de riscos e pirâmide de testes

A estratégia apresentada se relaciona à ideia de utilizar muitos testes rápidos e focados para regras isoladas, complementados por testes de integração direcionados às fronteiras entre componentes.

```text
          Testes mais amplos
        ---------------------
        Integração / HTTP
      -------------------------
      Testes unitários de
      regras e casos de uso
```

O desenho representa uma orientação geral, não uma proporção obrigatória.

A repetição de cenários pode ser útil quando há riscos específicos na fronteira HTTP. Por exemplo:

- O serializer pode interpretar campos ausentes de maneira diferente de campos vazios.
- O model binding pode rejeitar uma entrada antes de ela chegar ao Use Case.
- O tratamento de exceções pode mapear diferentes falhas para diferentes respostas.
- Regras de autorização e localização dependem do pipeline HTTP.
- Restrições de unicidade e concorrência podem exigir um banco relacional apropriado.

Assim, a seleção de testes deve considerar riscos, contratos e componentes exercitados.

A aula não fornece uma medição de cobertura. Não é possível afirmar que todas as possibilidades de validação estejam comprovadamente cobertas apenas pela fala do professor.

## 27. Próxima etapa: tradução das mensagens de erro

O professor anuncia uma evolução para a próxima aula.

Como as requisições passam pelo CultureMiddleware, será possível informar um idioma no contexto HTTP e verificar se a API devolve a mensagem traduzida.

O projeto já estudou o header Accept-Language e o uso de CultureInfo em aulas anteriores.

Fluxo pretendido:

```text
Requisição HTTP
  |
  +-- informação de idioma
  |
  v
CultureMiddleware
  |
  v
Validação e recurso localizado
  |
  v
Resposta HTTP
  |
  v
Assertion da mensagem no idioma esperado
```

A aula 187 não implementa parâmetros de cultura, Theory, InlineData, alteração de headers ou assertions de idiomas específicos.

A implementação efetiva deve ser acompanhada na próxima gravação. A menção acima apenas conecta a nova etapa ao middleware de cultura estudado anteriormente.

## 28. Situação dos testes de integração ao final da aula

| Cenário ou etapa | Situação |
|---|---|
| Infraestrutura de hospedagem HTTP | Preparada |
| Ambiente Test e EF Core InMemory | Configurados nas aulas anteriores |
| Success: HTTP 201 | Aprovado na aula 186 |
| Success: name e token | Aprovado na aula 186 |
| Error_Empty_Name: HTTP 400 | Aprovado segundo o professor |
| Error_Empty_Name: exatamente uma mensagem | Aprovado segundo o professor |
| Error_Empty_Name: mensagem de nome vazio | Aprovado segundo o professor |
| Ausência de persistência no cenário negativo | Sem assertion específica |
| Traduções de mensagens via HTTP | Pendente |
| Outros cenários HTTP de cadastro | Não implementados nesta aula |
| Execução conjunta e cobertura | Não demonstradas |

O novo teste complementa o caminho feliz com um exemplo representativo de erro de validação.

## 29. Exercícios de revisão

1. Qual é a diferença entre testar uma exceção do Use Case diretamente e testar uma resposta HTTP?
2. Por que alterar apenas request.Name depois de utilizar o builder?
3. Qual a diferença entre string.Empty, null e uma string contendo espaços?
4. Qual status HTTP o projeto espera no cenário de nome vazio?
5. Por que apenas a assertion de status não é suficiente?
6. Qual a diferença entre uma propriedade JSON do tipo String e uma do tipo Array?
7. Qual é a função de ReadAsStringAsync?
8. Qual método de parsing deve ser utilizado quando o JSON está representado por uma string?
9. O que EnumerateArray retorna?
10. Por que JsonElement.ArrayEnumerator não é uma List<string>?
11. O que HaveCount(1) verifica?
12. Uma coleção com uma mensagem incorreta pode passar em HaveCount(1)?
13. Para que serve And no FluentAssertions?
14. O que Contain verifica quando recebe um predicado?
15. Qual o tipo do parâmetro error na lambda do teste?
16. O que GetString retorna para um valor JSON null?
17. O operador null-forgiving modifica o valor em runtime?
18. Por que reutilizar ResourceErrorMessages.NAME_EMPTY?
19. Utilizar o mesmo recurso da aplicação comprova independentemente a tradução?
20. É necessário repetir toda a matriz de validações nos testes HTTP? Justifique.
21. Qual é a próxima melhoria anunciada pelo professor?

## 30. Resumo e mapa mental

```text
RegisterUserTest.Error_Empty_Name()
  |
  +-- Arrange
  |     +-- RequestRegisterUserJsonBuilder.Build()
  |     +-- request.Name = string.Empty
  |
  +-- Act
  |     +-- POST api/user
  |
  +-- Assert
  |     +-- HttpStatusCode.BadRequest
  |     +-- Content.ReadAsStringAsync()
  |     +-- JsonDocument.Parse()
  |     +-- RootElement
  |     +-- GetProperty("errorMessages")
  |     +-- EnumerateArray()
  |           +-- HaveCount(1)
  |           +-- And
  |           +-- Contain(error => ...)
  |                 +-- GetString()
  |                 +-- ResourceErrorMessages.NAME_EMPTY
  |
  +-- Conceitos
  |     +-- JSON ArrayEnumerator
  |     +-- expressão lambda
  |     +-- assertions encadeadas
  |     +-- null-forgiving operator
  |
  +-- Resultado relatado
  |     +-- HTTP 400
  |     +-- uma mensagem correta
  |     +-- teste aprovado
  |
  +-- Próxima aula
        +-- testar a localização das mensagens por HTTP
```

A principal evolução é verificar a resposta de erro como um consumidor da API, em vez de observar diretamente a exceção interna do caso de uso.

O teste força uma única entrada inválida, exige HTTP 400 e examina a estrutura, a quantidade e o conteúdo de errorMessages.

O professor demonstra a aprovação do cenário e anuncia que utilizará a infraestrutura HTTP para testar as traduções das mensagens na próxima aula.

## Referências e continuidade

- [Aula 69 — Localização e resource files](69_Localizacao_da_API_Resource_Files_culturas_e_tags.md)
- [Aula 71 — Middleware de cultura e Accept-Language](71_Middleware_de_cultura_Accept-Language_CultureInfo_e_RequestDelegate.md)
- [Aula 114 — ExceptionFilter e status HTTP](114_SOLID_OCP_Open_Closed_Principle_Polimorfismo_ExceptionFilter_StatusCode_GetErrors.md)
- [Aula 156 — RegisterUserValidator](156_Cadastro_User_RegisterUserUseCase_FluentValidation_Generics_PropertyValidator_SetValidator.md)
- [Aula 171 — Testes unitários de validação](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md)
- [Aula 177 — Teste unitário de nome vazio](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md)
- [Aula 186 — Teste de sucesso e JsonDocument](186_Testes_de_Integracao_RegisterUserTest_JsonDocument_ParseAsync_RootElement_GetProperty_GetString_Assertions.md)
- [Microsoft Learn — JsonElement.ArrayEnumerator](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.arrayenumerator?view=net-10.0)
- [Microsoft Learn — JsonElement.EnumerateArray](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.enumeratearray)
- [Microsoft Learn — JsonElement.GetString](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonelement.getstring)
- [Microsoft Learn — Operador null-forgiving](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/operators/null-forgiving)
- [FluentAssertions — Collections](https://fluentassertions.com/collections/)

As referências externas são complementares e não substituem a transcrição do curso.
