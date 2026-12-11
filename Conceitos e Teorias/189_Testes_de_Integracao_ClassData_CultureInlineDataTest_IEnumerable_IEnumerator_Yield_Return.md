# Aula 189 — Centralização de culturas com ClassData: IEnumerable<object[]>, IEnumerator, GetEnumerator e yield return

> **Objetivo:** refatorar o teste de integração localizado para reutilizar uma fonte de dados centralizada, compreender como o xUnit recebe conjuntos de argumentos de uma classe enumerável e aprofundar o funcionamento dos iteradores em C#.
>
> **Pré-requisitos:** [Aula 71 — Middleware de cultura](71_Middleware_de_cultura_Accept-Language_CultureInfo_e_RequestDelegate.md), [Aula 171 — Theory e InlineData](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md), [Aula 187 — Arrays JSON e assertions](187_Testes_de_Integracao_Error_Empty_Name_BadRequest_Json_ArrayEnumerator_HaveCount_And_Contain.md) e [Aula 188 — Testes de localização](188_Testes_de_Integracao_Localizacao_AcceptLanguage_CultureInfo_ResourceManager_Theory_InlineData.md).
>
> **Fonte:** transcrição TXT enviada pelo aluno, 551 linhas, início da última fala em 15min41s, conferida no arquivo original. O professor cria CultureInlineDataTest na pasta InlineData de WebAPI.Test, implementa IEnumerable<object[]>, implementa os dois GetEnumerator, explica arrays de argumentos heterogêneos, utiliza yield return para fornecer quatro culturas, substitui InlineData por ClassData(typeof(...)) e relata a aprovação das quatro execuções.
>
> **Fidelidade:** o código é reconstruído a partir da narração, com a ordem de produção fr, pt-BR, pt-PT e en descrita pelo professor. A grafia dos identificadores e a organização seguem as aulas anteriores. A demonstração temporária com parâmetros string, int e bool não é parte da implementação final. A classe centraliza dados de teste, não altera automaticamente as culturas realmente suportadas pela API. As explicações sobre descoberta de testes, máquina de estados, boxing, execução diferida e memória são complementos técnicos identificados separadamente. A versão do xUnit não foi informada. Os quatro casos aprovados são resultados relatados na gravação; não houve compilação ou execução independente.

## 1. Retomando o problema da aula 188

Na aula anterior, Error_Empty_Name foi convertido de Fact para Theory.

```csharp
[Theory]
[InlineData("fr")]
[InlineData("en")]
[InlineData("pt-BR")]
[InlineData("pt-PT")]
public async Task Error_Empty_Name(string cultureInfo)
{
    // Envia a cultura pelo Accept-Language
    // e compara a mensagem de erro localizada.
}
```

A mesma função passou a ser executada para quatro culturas, verificando HTTP 400, a quantidade de mensagens e a correspondência com o recurso NAME_EMPTY.

A implementação funciona, mas o professor identifica um problema de manutenção: outros testes de erro provavelmente precisarão repetir exatamente as mesmas quatro culturas.

Se o suporte a um idioma mudar, será necessário localizar todos esses atributos e atualizar cada método.

O objetivo agora é refatorar a origem dos dados, mantendo a lógica HTTP e as assertions já implementadas.

## 2. Centralização e o princípio DRY

Imagine três testes que utilizam as mesmas culturas:

```text
Error_Empty_Name      -> fr, pt-BR, pt-PT, en
Futuro teste A        -> fr, pt-BR, pt-PT, en
Futuro teste B        -> fr, pt-BR, pt-PT, en
```

Se um novo idioma for incluído, será necessário alterar cada lista. Uma omissão poderia deixar parte da suíte sem executar a nova cultura.

A refatoração concentra o conjunto de dados em uma classe:

```text
CultureInlineDataTest
        |
        +-- Error_Empty_Name
        +-- Futuro teste A
        +-- Futuro teste B
```

Isso se relaciona ao DRY (Don't Repeat Yourself): evitar que um mesmo conhecimento seja representado de maneira independente em diversos pontos do código.

**Ressalva:** a fonte centralizada representa a matriz de culturas dos testes. Adicionar japonês nessa classe não cria traduções, não modifica o middleware nem habilita suporte ao japonês na API. Essas mudanças precisam ocorrer na aplicação também. A classe apenas determina quais dados serão fornecidos aos testes que a utilizam.

## 3. Criando CultureInlineDataTest

O professor cria no projeto WebAPI.Test uma pasta chamada InlineData e adiciona a classe CultureInlineDataTest.

```text
WebAPI.Test/
    CustomWebApplicationFactory.cs
    InlineData/
        CultureInlineDataTest.cs
    Users/
        Register/
            RegisterUserTest.cs
```

A classe é alterada de internal para public.

O nome CultureInlineDataTest segue o curso, embora a classe seja utilizada com ClassData, e não mais com InlineData. O nome é uma convenção do projeto, não uma exigência do xUnit.

A classe não contém um método de teste marcado com Fact ou Theory. Sua finalidade é fornecer dados para outras teorias.

## 4. IEnumerable<T>: o contrato de uma sequência enumerável

A nova classe implementa:

```csharp
public class CultureInlineDataTest : IEnumerable<object[]>
{
    // Implementação da enumeração.
}
```

IEnumerable<T> é uma interface genérica de System.Collections.Generic.

Seu contrato permite obter um enumerador capaz de percorrer uma sequência de elementos do tipo T.

É útil imaginar uma coleção de valores, como faz o professor. Entretanto, implementar IEnumerable<T> não transforma automaticamente uma classe em List<T>.

| Tipo | Responsabilidade |
|---|---|
| IEnumerable<T> | Permitir a enumeração de elementos |
| IEnumerator<T> | Manter o estado de uma enumeração em andamento |
| List<T> | Coleção materializada, com operações como Add, Count e acesso por índice |
| T[] | Array de elementos do tipo T |

Uma sequência enumerável pode produzir valores dinamicamente. Ela não precisa manter previamente todos os elementos em uma lista.

Essa distinção é central para compreender por que yield return é útil.

## 5. Por que IEnumerable<object[]> e não IEnumerable<string>?

Cada execução de uma Theory pode receber mais de um argumento.

Por exemplo, considere este teste ilustrativo, independente da API:

```csharp
[Theory]
[InlineData("fr", 7, true)]
public void Example(
    string culture,
    int quantity,
    bool enabled)
{
    // Exemplo de argumentos heterogêneos.
}
```

A linha de dados contém três argumentos, na ordem definida pelo método.

Se a fonte de dados devolvesse apenas strings, não representaria diretamente esse conjunto heterogêneo.

O tipo object permite armazenar referências a objetos de diferentes tipos e também valores de tipos como int e bool por meio de boxing.

O array object[] representa uma linha completa de argumentos:

```csharp
new object[] { "fr", 7, true }
```

A sequência IEnumerable<object[]> representa várias dessas linhas.

O professor demonstra temporariamente essa possibilidade e depois retorna à assinatura original, com apenas um argumento de cultura.

## 6. Entendendo as duas dimensões dos dados

A estrutura pode ser visualizada assim:

```text
IEnumerable<object[]>
   |
   +-- object[] { "fr" }     -> execução 1
   +-- object[] { "pt-BR" }  -> execução 2
   +-- object[] { "pt-PT" }  -> execução 3
   +-- object[] { "en" }     -> execução 4
```

Cada array possui apenas um elemento porque Error_Empty_Name recebe uma única string.

Com três parâmetros, cada array poderia conter três elementos:

```csharp
new object[] { "fr", 7, true }
new object[] { "en", 12, false }
```

A sequência externa representa os casos; o array interno representa os argumentos daquele caso.

**Precisão:** não são necessariamente duas listas materializadas em memória, nem um array bidimensional rectangular como object[,]. Trata-se de uma sequência cujos elementos são arrays independentes.

| Elemento | Significado |
|---|---|
| T de IEnumerable<T> | object[] |
| Uma linha de dados | Um conjunto de argumentos |
| Um elemento do array | Um argumento do método |
| Quatro linhas | Quatro casos da Theory |

## 7. Quantidade, posição e tipos dos argumentos

Uma fonte de dados deve fornecer argumentos compatíveis com a assinatura do teste.

Para:

```csharp
public void Example(string culture, int quantity, bool enabled)
```

uma linha compatível é:

```csharp
new object[] { "fr", 7, true }
```

Exemplos problemáticos:

| Linha | Problema para a assinatura acima |
|---|---|
| new object[] { "fr" } | Argumentos insuficientes |
| new object[] { "fr", true, 7 } | Tipos em posições incompatíveis |
| new object[] { "fr", 7, true, "extra" } | Argumentos excedentes |
| new object[] { "fr", 7, true } | Compatível |

A resolução pode envolver conversões suportadas pelo framework, parâmetros opcionais e outras regras que dependem da versão. Para o caso simples do curso, respeitar quantidade, ordem e tipos é a forma correta de fornecer os dados.

O professor utiliza apenas uma string em cada linha definitiva.

## 8. System.Object e boxing

**Aprofundamento.**

Em C#, object é o alias de System.Object.

Valores de tipos por referência, como string, podem ser armazenados em uma variável object. Valores de tipos por valor, como int e bool, podem ser convertidos para object por boxing.

```csharp
object name = "fr";
object quantity = 7;
object enabled = true;
```

Os valores 7 e true sofrem boxing nessa conversão.

O array object[] permite reunir esses argumentos sem exigir que sejam do mesmo tipo concreto.

Porém, essa flexibilidade reduz a verificação estática dos argumentos de cada linha. O compilador não garante, apenas pela declaração object[], que cada posição corresponda ao tipo esperado pelo método da Theory.

Para a lista de quatro culturas, o custo de boxing não é relevante, pois os argumentos utilizados são strings.

A aula não introduz fontes de dados fortemente tipadas; elas são mencionadas apenas como alternativa posterior.

## 9. Por que precisamos implementar dois GetEnumerator?

IEnumerable<T> herda a interface não genérica System.Collections.IEnumerable.

As duas interfaces disponibilizam GetEnumerator, com tipos de retorno diferentes.

```csharp
public IEnumerator<object[]> GetEnumerator()
{
    // Enumerador genérico.
}

IEnumerator IEnumerable.GetEnumerator()
{
    // Enumerador não genérico.
    return GetEnumerator();
}
```

O primeiro retorna um enumerador tipado para arrays de objetos.

O segundo satisfaz o contrato não genérico e delega ao primeiro, aproveitando o fato de IEnumerator<T> também implementar IEnumerator.

Essa delegação evita manter duas implementações diferentes para a mesma sequência.

Os namespaces relevantes são:

```csharp
using System.Collections;
using System.Collections.Generic;
```

O segundo pode já estar disponível por implicit usings, dependendo do projeto.

## 10. Implementação explícita de interface

O método não genérico é declarado assim:

```csharp
IEnumerator IEnumerable.GetEnumerator()
```

O prefixo IEnumerable identifica a interface cujo membro está sendo implementado explicitamente.

Não se coloca public na declaração explícita.

Isso permite que a classe exponha diretamente o GetEnumerator genérico e, ao mesmo tempo, satisfaça o contrato da interface não genérica.

Exemplo de consumo conceitual:

```csharp
var data = new CultureInlineDataTest();

IEnumerator<object[]> genericEnumerator =
    data.GetEnumerator();

IEnumerator nonGenericEnumerator =
    ((IEnumerable)data).GetEnumerator();
```

Ambas as chamadas utilizam a mesma lógica de produção dos dados.

Essa implementação não é uma sobrecarga comum baseada apenas no tipo de retorno. O nome qualificado da interface resolve a necessidade de implementar os dois contratos.

## 11. Expression-bodied member: a sintaxe =>

O professor simplifica o método explícito de uma linha.

Antes:

```csharp
IEnumerator IEnumerable.GetEnumerator()
{
    return GetEnumerator();
}
```

Depois:

```csharp
IEnumerator IEnumerable.GetEnumerator()
    => GetEnumerator();
```

A segunda forma é um membro com corpo de expressão.

Ela preserva a mesma finalidade: devolver o resultado da chamada ao GetEnumerator genérico.

**Distinção:** apesar de utilizar =>, essa declaração não é uma expressão lambda. É a implementação de um método com corpo de expressão.

Em uma lambda, por exemplo error => error.GetString(), o operador separa parâmetros do corpo de uma função anônima. Neste método, o nome e o contrato já foram declarados na assinatura.

## 12. O problema de utilizar apenas return

O professor demonstra o raciocínio de produzir uma linha de dados por vez.

Uma função comum com return termina sua execução quando devolve o resultado:

```csharp
static int GetNumber()
{
    return 1;
    // As instruções posteriores não serão executadas
    // nesse fluxo.
}
```

Além disso, em um GetEnumerator com retorno IEnumerator<object[]>, simplesmente retornar new object[] { "fr" } não satisfaz o tipo de retorno: o array é uma linha de dados, não o enumerador da sequência de linhas.

Uma implementação convencional poderia criar uma coleção e devolver seu enumerador. A aula escolhe outra técnica: um bloco iterador com yield return.

## 13. yield return: fornecendo um elemento por vez

O código apresentado é:

```csharp
public IEnumerator<object[]> GetEnumerator()
{
    yield return new object[] { "fr" };
    yield return new object[] { "pt-BR" };
    yield return new object[] { "pt-PT" };
    yield return new object[] { "en" };
}
```

Cada yield return produz um elemento do tipo esperado, object[], e suspende a execução do iterador.

Quando o consumidor solicita o próximo elemento, o iterador retoma a execução após o ponto em que foi suspenso.

Dessa forma, os quatro valores podem ser fornecidos sem declarar previamente uma List<object[]>.

A palavra yield modifica o comportamento do bloco: ele passa a ser um iterador, cuja implementação é produzida pelo compilador.

Um método iterador pode retornar tipos como IEnumerable<T> ou IEnumerator<T>, conforme a assinatura e a finalidade.

## 14. IEnumerable<T>, IEnumerator<T> e o funcionamento de foreach

**Aprofundamento.**

IEnumerable<T> fornece acesso a um enumerador. IEnumerator<T> mantém o estado da enumeração.

| Membro | Responsabilidade |
|---|---|
| GetEnumerator() | Obter um enumerador |
| MoveNext() | Avançar até o próximo elemento, indicando se existe um valor |
| Current | Acessar o elemento atual |
| Dispose() | Encerrar o uso do enumerador e liberar recursos quando aplicável |

Quando escrevemos:

```csharp
foreach (var row in new CultureInlineDataTest())
{
    Console.WriteLine(row[0]);
}
```

o mecanismo de enumeração pode ser entendido conceitualmente como:

```csharp
using var enumerator =
    new CultureInlineDataTest().GetEnumerator();

while (enumerator.MoveNext())
{
    object[] row = enumerator.Current;
    Console.WriteLine(row[0]);
}
```

O compilador traduz foreach conforme as regras da linguagem e o tipo enumerado. O exemplo acima ilustra o caminho baseado nas interfaces genéricas utilizadas nesta aula.

Nesse consumo direto, os valores aparecem na ordem fr, pt-BR, pt-PT e en.

Current só deve ser utilizado em uma posição válida após MoveNext retornar true.

## 15. Execução diferida: quando o código do iterador roda?

A criação do enumerador não executa imediatamente todo o bloco que contém yield return.

A produção dos elementos acontece conforme o consumidor avança a enumeração.

```text
GetEnumerator()
   -> obtém enumerador

MoveNext() #1
   -> executa até yield return fr
   -> Current = ["fr"]

MoveNext() #2
   -> retoma após o primeiro yield
   -> Current = ["pt-BR"]

MoveNext() #3
   -> Current = ["pt-PT"]

MoveNext() #4
   -> Current = ["en"]

MoveNext() #5
   -> false (fim)
```

O professor explica o processo por meio da analogia de devolver um valor e continuar quando o consumidor precisar de outro.

**Precisão importante:** a retomada é acionada por MoveNext, não pelo término de uma função de teste específica.

O consumidor pode pedir todos os elementos antes de executar qualquer teste, interromper a enumeração no primeiro valor ou enumerar novamente a fonte.

Essa propriedade é conhecida como execução diferida (deferred execution). Ela não é exclusiva de LINQ; yield return é um mecanismo direto da linguagem para implementar iteradores.

## 16. A máquina de estados gerada pelo compilador

**Complemento conceitual.**

Para permitir suspender e retomar o bloco iterador, o compilador gera uma estrutura que conserva o estado necessário entre chamadas.

Ela mantém informações como:

- A posição atual da execução.
- O elemento disponibilizado por Current.
- Variáveis locais que precisam sobreviver à suspensão.
- Referências necessárias ao funcionamento do iterador.

O programador escreve yield return; o compilador cuida do mecanismo de estado.

Não é necessário criar manualmente um campo de índice, implementar MoveNext e construir toda a máquina de estados neste exemplo.

**Distinção de async/await:** ambos podem envolver transformação em máquinas de estados, mas yield return produz elementos de uma sequência e await aguarda uma operação assíncrona. O iterador da aula é síncrono. Ele não cria tarefas nem executa testes em paralelo por si só.

## 17. return, yield return e yield break

| Instrução | Comportamento |
|---|---|
| return valor | Encerra o método comum devolvendo um resultado |
| yield return valor | Disponibiliza um elemento e suspende o iterador |
| yield break | Encerra antecipadamente a enumeração |
| Fim do bloco iterador | Indica que não há mais elementos |

Exemplo complementar:

```csharp
static IEnumerable<int> GetNumbers()
{
    yield return 1;
    yield return 2;
    yield break;
}
```

A enumeração fornece 1 e 2, depois termina.

A implementação do curso não precisa de yield break explícito, porque o fim de GetEnumerator já encerra a sequência.

## 18. yield return e consumo de memória

O professor apresenta yield return como uma forma de evitar manter uma lista completa de dados na memória.

Essa é uma vantagem possível: os valores são produzidos sob demanda, em vez de todos serem necessariamente materializados antes do consumo.

Comparação ilustrativa:

```csharp
var rows = new List<object[]>
{
    new object[] { "fr" },
    new object[] { "pt-BR" },
    new object[] { "pt-PT" },
    new object[] { "en" }
};
```

Na versão com yield, os arrays são criados conforme o enumerador avança.

**Ressalvas:**

- O iterador e seus elementos também utilizam memória.
- A enumeração pode ser repetida, produzindo novamente os dados.
- O consumidor pode materializar a sequência, por exemplo por ToList.
- O xUnit pode enumerar dados na fase de descoberta e armazenar casos para execução.
- Com quatro strings, a diferença de desempenho não é uma justificativa relevante sem medição.

O benefício principal do código nesta aula é a simplicidade da fonte de dados reutilizável, não uma economia de memória comprovada.

## 19. Implementação consolidada de CultureInlineDataTest

Reconstrução do arquivo WebAPI.Test/InlineData/CultureInlineDataTest.cs:

```csharp
using System.Collections;
using System.Collections.Generic;

namespace WebAPI.Test.InlineData;

public class CultureInlineDataTest : IEnumerable<object[]>
{
    public IEnumerator<object[]> GetEnumerator()
    {
        yield return new object[] { "fr" };
        yield return new object[] { "pt-BR" };
        yield return new object[] { "pt-PT" };
        yield return new object[] { "en" };
    }

    IEnumerator IEnumerable.GetEnumerator()
        => GetEnumerator();
}
```

O namespace é reconstruído segundo a pasta criada. Deve ser conferido na solução real.

A classe é pública, possui construtor público sem parâmetros implícito e implementa a interface enumerável exigida pelo formato tradicional de ClassData apresentado.

A ordem dos yields segue a sequência narrada pelo professor.

O código fornece apenas os dados das culturas; não executa requisições HTTP nem contém assertions.

## 20. Substituindo InlineData por ClassData

Antes:

```csharp
[Theory]
[InlineData("fr")]
[InlineData("en")]
[InlineData("pt-BR")]
[InlineData("pt-PT")]
public async Task Error_Empty_Name(string cultureInfo)
{
    // Implementação existente.
}
```

Depois:

```csharp
[Theory]
[ClassData(typeof(CultureInlineDataTest))]
public async Task Error_Empty_Name(string cultureInfo)
{
    // A mesma implementação existente.
}
```

ClassData informa ao xUnit que os argumentos da teoria devem ser recuperados de uma classe.

O framework instancia e enumera a fonte de dados para obter as linhas de argumentos.

A troca altera a origem dos dados, não a regra do teste.

O atributo Theory permanece, porque o método ainda é parametrizado.

## 21. typeof: fornecendo o tipo da fonte de dados

A expressão:

```csharp
typeof(CultureInlineDataTest)
```

produz um objeto System.Type que representa o tipo CultureInlineDataTest.

Ela não cria uma instância da classe.

| Expressão | Resultado |
|---|---|
| typeof(CultureInlineDataTest) | Metadados do tipo |
| new CultureInlineDataTest() | Uma instância da classe |
| data.GetType() | Tipo concreto da instância data |
| nameof(CultureInlineDataTest) | String com o nome do identificador |

O ClassData tradicional recebe o tipo da classe. A infraestrutura do xUnit é responsável por obter uma instância apropriada e enumerar os dados.

O professor não passa new CultureInlineDataTest() como argumento do atributo.

A classe precisa satisfazer as condições do mecanismo de dados da versão utilizada. Na implementação tradicional do curso, uma classe pública, concreta, enumerável e com construtor público sem parâmetros atende ao formato demonstrado.

## 22. InlineData, ClassData e MemberData

| Fonte | Origem dos argumentos | Utilização típica |
|---|---|---|
| InlineData | Valores declarados diretamente no atributo | Pequeno conjunto específico de um teste |
| ClassData | Classe reutilizável que produz linhas de dados | Matriz compartilhada entre teorias |
| MemberData | Membro estático que disponibiliza os dados | Reutilização de propriedades, campos ou métodos de dados |

A aula implementa ClassData. MemberData é uma alternativa complementar, não um mecanismo utilizado pelo professor nesta gravação.

A versão do xUnit do curso não foi confirmada. Versões recentes oferecem outros formatos de linhas e fontes assíncronas, mas a reconstrução utiliza a sintaxe tradicional compatível com o código narrado.

A decisão deve considerar legibilidade, manutenção e segurança de tipos, não uma hierarquia universal de superioridade entre os atributos.

## 23. Teste de integração consolidado

O corpo do teste permanece como na aula 188. A alteração é a substituição da lista de atributos de dados por ClassData.

```csharp
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using WebAPI.Test.InlineData;
using Xunit;

// Importar os namespaces reais do builder e dos recursos.

[Theory]
[ClassData(typeof(CultureInlineDataTest))]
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
    result.StatusCode.Should().Be(HttpStatusCode.BadRequest);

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

O método pertence à classe RegisterUserTest já configurada nas aulas anteriores.

O construtor, a fixture, a constante METHOD e o cliente permanecem inalterados. A leitura JSON e os identificadores seguem a reconstrução anterior, sem afirmar que o professor releu cada linha nesta aula.

As observações anteriores sobre descarte de recursos, validação de expectedMessage e cabeçalhos compartilhados continuam aplicáveis.

## 24. Enumeração dos dados versus execução dos testes

Este é um dos pontos mais importantes da aula.

O professor observa que as linhas são produzidas em uma ordem, mas a execução dos testes ocorre em outra.

| Etapa | Ordem |
|---|---|
| Produção dos dados pelos yields | fr, pt-BR, pt-PT, en |
| Execução observada no debugger | en, pt-PT, pt-BR, fr |

Não há contradição.

```text
CultureInlineDataTest
    |
    +-- produz quatro linhas de argumentos
    |
    v
Infraestrutura xUnit
    |
    +-- descobre/prepara casos de teste
    |
    +-- executa os casos conforme suas regras
```

O enumerador fornece os valores em sua ordem lógica. O executor de testes não precisa utilizar essa mesma ordem para executar os métodos.

Dependendo da versão, do runner e das opções de descoberta, o xUnit pode enumerar os dados antes da execução propriamente dita.

Por isso, não se deve interpretar yield return como um mecanismo que espera Error_Empty_Name terminar antes de produzir a próxima cultura.

A existência de quatro linhas significa quatro conjuntos de argumentos para a teoria. Não significa que o compilador tenha criado quatro cópias do código-fonte ou que necessariamente existam quatro threads.

## 25. Por que os testes não devem depender da ordem?

Cada caso deve preparar suas próprias condições e verificar seu comportamento independentemente dos demais.

Exemplos de dependência indevida:

- O teste em francês pressupor que o caso inglês já inseriu um registro.
- A cultura do teste anterior permanecer ativa por estado compartilhado.
- Um cliente HTTP compartilhar headers acumulados entre culturas.
- O resultado depender de uma determinada ordem de limpeza do banco.

A classe de dados centralizada não resolve automaticamente esses problemas.

A infraestrutura InMemory pode compartilhar estado conforme o ciclo de vida da fixture, e a cultura precisa ser configurada corretamente para cada requisição.

Na estrutura estudada, RegisterUserTest normalmente recebe uma nova instância para cada caso e cria um HttpClient no construtor, enquanto a factory pode ser compartilhada.

A recomendação de independência vale tanto para os testes unitários quanto para os testes de integração.

## 26. Resultado da refatoração

O professor executa novamente a teoria em debug e observa as quatro culturas.

| Cultura | Expectativa preservada | Resultado relatado |
|---|---|---|
| en | HTTP 400 e erro de nome vazio localizado | Aprovado |
| pt-PT | HTTP 400 e erro de nome vazio localizado | Aprovado |
| pt-BR | HTTP 400 e erro de nome vazio localizado | Aprovado |
| fr | HTTP 400 e erro de nome vazio localizado | Aprovado |

A refatoração preserva o comportamento da aula 188 e reduz a repetição da fonte de dados.

O professor relata quatro casos de integração passando.

Não há demonstração de novos idiomas habilitados, remoção real de suporte, nova consulta ao banco ou execução completa de toda a suíte.

## 27. Como adicionar ou remover uma cultura?

O professor exemplifica que basta alterar a fonte centralizada para atualizar os testes que a utilizam.

Exemplo hipotético:

```csharp
yield return new object[] { "ja" };
```

Se esse yield for acrescentado à classe, as teorias que utilizam ClassData(typeof(CultureInlineDataTest)) passarão a receber uma linha adicional quando seus dados forem enumerados.

Se uma linha for removida, deixará de fornecer aquele caso.

**Distinção importante:**

| Mudança | Efeito |
|---|---|
| Adicionar ja na fonte de testes | Inclui um cenário de teste com essa tag |
| Adicionar recursos japoneses na API | Disponibiliza traduções conforme a configuração |
| Alterar política de culturas da API | Modifica o suporte efetivo da aplicação |
| Remover uma cultura apenas dos testes | Reduz a cobertura, sem necessariamente alterar a API |

Não foram acrescentadas nem removidas culturas na implementação final da aula. Japonês, espanhol e italiano são possibilidades futuras mencionadas pelo professor.

## 28. Complemento: segurança de tipos e evolução das fontes de dados

A técnica com object[] permite diferentes combinações de argumentos, mas a validação estática dos tipos é limitada.

O xUnit também oferece TheoryData<T> para representar dados fortemente tipados em versões que suportam essa API.

Exemplo ilustrativo de alternativa, não implementada na aula:

```csharp
public class CultureTheoryData : TheoryData<string>
{
    public CultureTheoryData()
    {
        Add("fr");
        Add("pt-BR");
        Add("pt-PT");
        Add("en");
    }
}
```

Essa abordagem expressa diretamente que cada linha contém uma string. A escolha depende da versão do xUnit e dos objetivos do código.

O formato IEnumerable<object[]> continua sendo importante para aprender enumeração, implementação explícita de interfaces e iteradores, que são o foco conceitual do professor.

Não há necessidade de trocar a implementação do curso por uma API mais recente apenas por existir uma alternativa.

## 29. Limites da centralização e qualidade da cobertura

Centralizar a matriz de culturas reduz a duplicação, mas não elimina todas as responsabilidades de manutenção.

A fonte deve ser revisada quando o contrato de idiomas mudar.

Se os testes derivarem automaticamente suas culturas exclusivamente da mesma implementação que deveriam verificar, uma remoção acidental do suporte pode simplesmente retirar um caso da suíte e mascarar o problema.

Uma lista de expectativas independente pode ser útil para proteger o contrato definido para a API.

Também permanecem as limitações da aula 188: comparar a mensagem retornada com o mesmo ResourceManager pode não detectar tradução incorreta ou fallback compartilhado.

A refatoração resolve a manutenção dos dados de teste, não a totalidade da validação de localização.

## 30. Exercício prático e questões de revisão

Considere:

```csharp
static IEnumerable<string> GetValues()
{
    Console.WriteLine("A");
    yield return "fr";

    Console.WriteLine("B");
    yield return "en";

    Console.WriteLine("C");
}
```

Se um consumidor executar apenas o primeiro MoveNext, será exibido A e Current conterá fr. B e C ainda não serão executados. Quando solicitar outro elemento, será exibido B e Current conterá en. A terceira tentativa de avanço exibirá C e retornará false.

O exercício demonstra que a retomada está associada ao consumo da sequência.

Questões:

1. Por que a repetição de InlineData pode dificultar a manutenção?
2. Qual é a finalidade da classe CultureInlineDataTest?
3. Implementar IEnumerable<T> torna uma classe obrigatoriamente uma List<T>?
4. Qual a diferença entre IEnumerable<T> e IEnumerator<T>?
5. O que representa um object[] nesse teste?
6. Por que a sequência externa possui quatro elementos, mas cada array interno possui apenas um?
7. Como fornecer dados para um método que recebe string, int e bool?
8. O que é boxing e por que pode ocorrer em object[]?
9. Por que são implementados dois GetEnumerator?
10. O que significa a declaração explícita IEnumerator IEnumerable.GetEnumerator()?
11. A sintaxe => do método explícito é uma lambda?
12. Qual a diferença entre return e yield return?
13. O que provoca a retomada do código após yield return?
14. Qual a finalidade de Current e MoveNext?
15. O que yield break faz?
16. A utilização de yield return elimina toda alocação de memória?
17. Qual a diferença entre InlineData e ClassData?
18. O que typeof(CultureInlineDataTest) retorna?
19. Por que a ordem dos testes pode diferir da ordem dos dados?
20. Adicionar uma cultura em CultureInlineDataTest habilita automaticamente sua tradução na API?
21. Quais quatro casos foram relatados como aprovados?

## 31. Mapa mental e conclusão

```text
Refatoração das teorias de localização
  |
  +-- Problema
  |     +-- InlineData repetidos
  |     +-- manutenção distribuída
  |
  +-- CultureInlineDataTest
  |     +-- classe pública
  |     +-- IEnumerable<object[]>
  |           +-- cada array = argumentos de um caso
  |           +-- GetEnumerator genérico
  |           +-- implementação explícita não genérica
  |
  +-- Iterador
  |     +-- yield return ["fr"]
  |     +-- yield return ["pt-BR"]
  |     +-- yield return ["pt-PT"]
  |     +-- yield return ["en"]
  |     +-- MoveNext / Current
  |     +-- execução diferida
  |
  +-- xUnit
  |     +-- Theory
  |     +-- ClassData(typeof(CultureInlineDataTest))
  |     +-- quatro casos
  |     +-- ordem de execução independente da enumeração
  |
  +-- Resultado
        +-- quatro culturas aprovadas segundo o professor
        +-- mesmas assertions HTTP
        +-- fonte de dados reutilizável
```

A aula demonstra como uma classe enumerável pode fornecer os conjuntos de argumentos de uma teoria do xUnit.

A principal evolução arquitetural é a centralização das culturas testadas, permitindo reutilizar a fonte em futuros testes de integração.

O conceito fundamental de C# é o iterador: yield return disponibiliza um elemento e suspende o bloco até a próxima solicitação do enumerador. A ordem de enumeração não determina a ordem em que o framework executa os testes.

O professor conclui a refatoração e relata que as quatro culturas continuam passando. Nenhum novo idioma é efetivamente introduzido nesta gravação.

## Referências e continuidade

- [Aula 171 — Theory, InlineData e Bogus](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md)
- [Aula 187 — EnumerateArray e assertions de erro](187_Testes_de_Integracao_Error_Empty_Name_BadRequest_Json_ArrayEnumerator_HaveCount_And_Contain.md)
- [Aula 188 — Localização HTTP e culturas parametrizadas](188_Testes_de_Integracao_Localizacao_AcceptLanguage_CultureInfo_ResourceManager_Theory_InlineData.md)
- [Microsoft Learn — Instrução yield](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/statements/yield)
- [Microsoft Learn — Iteradores em C#](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/building-software/iterators)
- [Microsoft Learn — Especificação da linguagem, instruções](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/statements)
- [Microsoft Learn — IEnumerable<T>](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.ienumerable-1)
- [Microsoft Learn — IEnumerator<T>](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.ienumerator-1)
- [Microsoft Learn — Implementação explícita de interface](https://learn.microsoft.com/pt-br/dotnet/csharp/programming-guide/interfaces/explicit-interface-implementation)
- [xUnit — Regra xUnit1007, classes utilizadas com ClassData](https://xunit.net/xunit.analyzers/rules/xUnit1007)
- [xUnit — Theory Data Attributes](https://xunit.net/docs/getting-started/v3/theory-data-attributes) (complemento sobre versões modernas, sem atribuir a versão v3 ao curso)

As referências externas fundamentam as explicações complementares. A implementação e os resultados relatados são baseados na transcrição fornecida.
