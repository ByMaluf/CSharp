# Aula 198 — Refatoração dos testes de integração: CashFlowClassFixture, herança, DoPost, object e parâmetros opcionais e nomeados

> **Objetivo:** reduzir a duplicação dos testes HTTP do CashFlow, centralizando a criação do HttpClient, a configuração de autenticação e idioma e o envio de POST em uma classe base reutilizável. Compreender herança, inicialização de construtores, encapsulamento, parâmetros opcionais e argumentos nomeados e validar a refatoração com a suíte de regressão.
>
> **Pré-requisitos:** [Aula 36 — Herança entre classes](36_Heranca_entre_classes.md), [Aula 178 — Parâmetros opcionais](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md), [Aula 182 — HttpClient e PostAsJsonAsync](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md), [Aula 188 — Accept-Language](188_Testes_de_Integracao_Localizacao_AcceptLanguage_CultureInfo_ResourceManager_Theory_InlineData.md), [Aula 189 — ClassData](189_Testes_de_Integracao_ClassData_CultureInlineDataTest_IEnumerable_IEnumerator_Yield_Return.md), [Aula 190 — Factory e seeding](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md) e [Aula 197 — Cadastro de despesas autenticado](197_Testes_de_Integracao_RegisterExpenseTest_JWT_IAccessTokenGenerator_GetToken_AuthenticationHeaderValue_Bearer_HTTP401_201_400.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, conferida diretamente no arquivo, 392 linhas, última fala iniciada em 18min09s. O professor cria uma classe base para as fixtures, encapsula HttpClient, implementa DoPost com token e cultura opcionais, separa a preparação dos headers, refatora os testes de usuários, login e despesas, encontra cinco falhas por esquecer o token das despesas e confirma 55 de 55 testes aprovados depois da correção.
>
> **Fidelidade:** os exemplos são reconstruídos da narração e dos materiais anteriores, não extraídos do código visual. O nome fonético da classe é normalizado para CashFlowClassFixture, seguindo IClassFixture; os nomes auxiliares são adotados como AuthorizeRequest e ChangeRequestCulture, pois a transcrição oscila entre grafias fonéticas (inclusive country). Os parâmetros são reconstruídos como requestUri, request, token e culture, nessa ordem, confirmada pela explicação do professor. O método DoPost retorna Task<HttpResponseMessage>. Os nomes de campos, modificadores não verbalizados e getters existentes são representativos. Não se afirma que o professor tenha criado uma classe abstrata, implementado IDisposable, usado generics ou corrigido o vazamento de estado do header: essas alternativas são complementos identificados. Nenhum código foi compilado ou executado independentemente. Os 55 testes aprovados são o resultado relatado, não uma medida de cobertura.

## 1. Contexto: por que refatorar agora?

Na aula 197, os testes de cadastro de despesas passaram a enviar um JWT real emitido pela CustomWebApplicationFactory.

Cada classe de integração repetia parte da configuração de transporte:

```csharp
_httpClient = factory.CreateClient();
```

E, dependendo do cenário:

```csharp
_httpClient.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", _token);

_httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
    new StringWithQualityHeaderValue(cultureInfo));

var result = await _httpClient.PostAsJsonAsync(METHOD, request);
```

Já existem testes de cadastro de usuário, login e cadastro de despesa. A introdução de testes de GET, PUT e DELETE aumentaria a repetição.

A aula cria uma abstração para a infraestrutura HTTP dos testes, sem alterar os endpoints da aplicação.

## 2. Refatoração e evolução de software

O professor enfatiza que melhorias de código fazem parte do ciclo de vida do projeto.

À medida que requisitos e funcionalidades evoluem, uma implementação inicialmente adequada pode deixar de ser a melhor organização.

Refatoração é modificar a estrutura interna do código preservando seu comportamento observável pretendido.

| Alteração | Exemplo nesta aula |
|---|---|
| Refatoração estrutural | Mover a criação do HttpClient para uma classe base |
| Centralização de comportamento | Reutilizar a preparação dos headers |
| Correção de regressão | Restaurar o envio de token esquecido durante a mudança |
| Melhoria complementar | Limpar Authorization quando não houver token |

A última linha é uma proposta adicional discutida neste material, não uma alteração narrada.

A cultura padrão passa a ser explicitamente enviada como en quando omitida. Isso é uma mudança nos detalhes da requisição preparada pelo helper, ainda que o comportamento esperado dos testes existentes tenha sido preservado.

## 3. Débito técnico e custo de manutenção

O professor alerta sobre o acúmulo de pequenas decisões que dificultam manutenção futura.

Débito técnico é uma metáfora para o custo futuro associado a decisões técnicas que tornam alterações posteriores mais caras ou arriscadas.

A duplicação de uma configuração HTTP pode parecer inofensiva em três testes. Quando dezenas de testes copiam a mesma lógica, uma mudança de autenticação, cultura ou formato de requisição exige revisar vários pontos.

Consequências possíveis:

- Maior probabilidade de esquecer uma configuração.
- Divergência de comportamento entre classes.
- Dificuldade para compreender a intenção de cada teste.
- Maior custo de alteração e revisão.
- Fragilidade das futuras refatorações.

**Complemento:** nem toda duplicação precisa ser eliminada imediatamente, nem toda dívida precisa ser resolvida antes de qualquer feature. A prioridade depende do risco, frequência de alteração e custo de manutenção. O professor recomenda não normalizar o adiamento indefinido dessas melhorias.

## 4. DRY e abstração da infraestrutura de testes

DRY (Don't Repeat Yourself) busca evitar múltiplas representações desnecessárias do mesmo conhecimento.

Nesta aula, a regra comum é: preparar a autenticação e o idioma e realizar um POST JSON para a API de testes.

O objetivo não é esconder todas as linhas dos testes.

As assertions de sucesso, status HTTP, corpo JSON e mensagens de erro continuam específicas de cada cenário.

```text
Infraestrutura comum
    -> criar HttpClient
    -> configurar Authorization
    -> configurar Accept-Language
    -> enviar POST

Teste específico
    -> preparar request
    -> escolher token e cultura
    -> verificar status e conteúdo
```

Essa separação reduz ruído mantendo a intenção do teste visível.

## 5. Antes da refatoração: cada classe implementa IClassFixture

Representação da estrutura anterior:

```csharp
public class RegisterExpenseTest
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _httpClient;
    private readonly string _token;

    public RegisterExpenseTest(
        CustomWebApplicationFactory factory)
    {
        _httpClient = factory.CreateClient();
        _token = factory.GetToken();
    }

    // Cada teste configura seus headers e envia POST.
}
```

RegisterUserTest e DoLoginTest também criavam seu próprio campo HttpClient.

A repetição não está apenas nos métodos de teste, mas na própria composição das classes.

## 6. Criando CashFlowClassFixture

O professor cria uma classe base que passa a implementar a interface de fixture:

```csharp
public class CashFlowClassFixture
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _httpClient;

    public CashFlowClassFixture(
        CustomWebApplicationFactory factory)
    {
        _httpClient = factory.CreateClient();
    }
}
```

A declaração public e o nome do parâmetro são representativos.

A classe concentra a preparação do cliente e receberá métodos protegidos para operações HTTP.

Ela não substitui CustomWebApplicationFactory. Continua recebendo essa factory como dependência.

## 7. Diferença entre as duas classes

| Tipo | Responsabilidade |
|---|---|
| CustomWebApplicationFactory | Inicializar o host de teste, configurar serviços, banco em memória e dados iniciais |
| CashFlowClassFixture | Compartilhar a infraestrutura de envio HTTP entre classes de testes |
| RegisterExpenseTest | Definir os cenários e assertions do cadastro de despesas |

A factory continua produzindo o cliente e disponibilizando GetToken, GetEmail, GetName e GetPassword.

A classe base organiza o consumo do cliente.

O nome ClassFixture não significa que a nova classe seja uma segunda instância de CustomWebApplicationFactory.

## 8. Herança e implementação de interface

Antes:

```csharp
public class RegisterUserTest
    : IClassFixture<CustomWebApplicationFactory>
```

Depois:

```csharp
public class RegisterUserTest
    : CashFlowClassFixture
```

CashFlowClassFixture implementa IClassFixture<CustomWebApplicationFactory>, e a classe derivada herda essa relação.

A classe de testes continua participando da infraestrutura de fixture do xUnit.

Em C#, uma classe pode possuir uma única classe base direta e implementar diversas interfaces. O uso de dois-pontos pode indicar herança de classe ou implementação de interface, conforme o tipo informado.

Não é necessário repetir IClassFixture na declaração de todas as classes derivadas.

## 9. O grafo de tipos

```text
IClassFixture<CustomWebApplicationFactory>
                    ^
                    | implementa
          CashFlowClassFixture
                    ^
                    | herdam
       +------------+-------------+
       |            |             |
RegisterUserTest DoLoginTest RegisterExpenseTest
```

As classes derivadas reutilizam os métodos definidos na classe base.

CustomWebApplicationFactory é recebida pelo construtor e continua responsável pelo host de teste.

**Complemento:** IClassFixture é uma interface de marcação para o xUnit. Não é o método DoPost que cria a fixture. O framework identifica o contrato e fornece a instância conforme seu ciclo de vida.

## 10. Por que aparece erro no construtor da classe derivada?

Após trocar a declaração da classe, o professor identifica um erro de compilação.

A classe base possui um construtor que exige CustomWebApplicationFactory:

```csharp
public CashFlowClassFixture(
    CustomWebApplicationFactory factory)
```

Se a classe derivada não especificar como chamar esse construtor, o compilador tenta uma inicialização de base compatível, normalmente a chamada implícita sem argumentos.

Como não existe um construtor de base acessível sem argumentos nesse exemplo, a inicialização falha.

A solução é encaminhar a factory ao construtor base.

## 11. Inicializador de construtor : base(...)

```csharp
public RegisterExpenseTest(
    CustomWebApplicationFactory factory)
    : base(factory)
{
    _token = factory.GetToken();
}
```

base(factory) seleciona o construtor da classe base que recebe a factory.

O corpo do construtor de base é executado antes do corpo do construtor derivado.

No exemplo:

1. O xUnit fornece CustomWebApplicationFactory.
2. A classe derivada encaminha factory com base(factory).
3. CashFlowClassFixture cria HttpClient.
4. O corpo do construtor derivado recupera o JWT.
5. O teste está preparado para chamar DoPost.

Isso preserva a ordem importante estudada na aula 190: CreateClient inicializa o host e o seeding antes de GetToken recuperar o dado preparado.

## 12. Construtores não são herdados como métodos comuns

A herança não faz com que o construtor da classe base se torne automaticamente um construtor público com a mesma assinatura na derivada.

A classe derivada declara seu próprio construtor e pode encaminhar argumentos para base.

Compare:

| Sintaxe | Finalidade |
|---|---|
| : base(factory) | Chamar construtor da classe base |
| : this(factory, ...) | Encadear outro construtor da mesma classe |
| base.Metodo() | Acessar um membro de base acessível |

A aula utiliza a primeira forma.

Não se trata de chamar manualmente o construtor em uma linha do corpo do método.

## 13. Encapsulando HttpClient com private

O campo passa a existir somente na classe base:

```csharp
private readonly HttpClient _httpClient;
```

private impede o acesso direto ao campo pelas classes derivadas.

readonly impede a reatribuição ordinária do campo fora da inicialização ou do construtor, mas não torna o HttpClient imutável.

A classe base continua podendo configurar DefaultRequestHeaders e enviar requisições.

As classes de teste deixam de depender dos detalhes internos de configuração do cliente.

## 14. private, protected e public

| Modificador | Acesso neste cenário |
|---|---|
| private | Somente o código da classe que declara o membro, considerando as regras de tipos aninhados |
| protected | Classe que declara o membro e classes derivadas, observadas as regras de acesso protegido |
| public | Código que possa acessar o tipo |

O professor mantém HttpClient privado e disponibiliza DoPost como protected.

Isso permite que testes derivados executem requisições sem manipular diretamente o cliente.

Um membro protected não significa que qualquer objeto externo possa chamá-lo.

A classe base pode utilizar métodos auxiliares private para preparar os headers sem expor esses detalhes às derivadas.

## 15. Criando o método DoPost

A assinatura final reconstruída é:

```csharp
protected async Task<HttpResponseMessage> DoPost(
    string requestUri,
    object request,
    string token = "",
    string culture = "en")
```

Cada parâmetro tem uma responsabilidade:

| Parâmetro | Tipo | Obrigatório? | Finalidade |
|---|---|---|---|
| requestUri | string | Sim | Caminho do endpoint |
| request | object | Sim | Dados a serializar como JSON |
| token | string | Não; padrão vazio | Credencial Bearer |
| culture | string | Não; padrão en | Idioma solicitado |

DoPost é um helper da infraestrutura de testes; não é uma action do controller.

O professor corrige inicialmente o retorno Task para Task<HttpResponseMessage>, porque os consumidores precisam inspecionar a resposta.

## 16. Por que receber object?

Os endpoints recebem diferentes DTOs:

- Cadastro de usuário.
- Login.
- Cadastro de despesa.

O professor não deseja escrever um DoPost separado para cada tipo.

Como object (System.Object) é a raiz da hierarquia de tipos do sistema unificado do C#, referências a esses DTOs podem ser fornecidas ao mesmo parâmetro.

```csharp
object request = new RequestLoginJson();
```

O tipo estático da variável é object; o objeto continua tendo o tipo concreto RequestLoginJson em runtime.

O uso de object não transforma a instância em um DTO vazio.

**Precisão:** tipos por valor podem sofrer boxing ao serem convertidos para object. Os DTOs de classe utilizados aqui normalmente são passados por referência de objeto, sem esse boxing.

## 17. object, var e dynamic não são a mesma coisa

| Construção | Significado |
|---|---|
| object request | Tipo estático System.Object |
| var request = ... | Tipo estático inferido pelo compilador |
| dynamic request | Determinadas operações são resolvidas dinamicamente em runtime |

Com object, o compilador não permite acessar diretamente propriedades específicas de RequestLoginJson sem conversão ou outro mecanismo adequado.

Isso não impede a serialização, que pode utilizar metadados do tipo concreto.

O helper não precisa ler Title, Email ou Password: apenas encaminha o objeto à API de serialização.

## 18. PostAsJsonAsync e o tipo concreto do objeto

A chamada central é:

```csharp
return await _httpClient.PostAsJsonAsync(
    requestUri, request);
```

PostAsJsonAsync é um método de extensão genérico de System.Net.Http.Json.

Ao receber uma variável declarada como object, o tipo genérico pode ser inferido como object. Na configuração padrão de System.Text.Json, a serialização de um valor cuja declaração é object pode utilizar o tipo concreto em runtime.

Por isso, os DTOs concretos do curso podem ser serializados com suas propriedades.

Não se deve extrapolar isso como garantia de polimorfismo irrestrito em qualquer hierarquia, conversor, configuração de source generation ou ambiente AOT.

O professor confirma posteriormente a execução bem-sucedida dos testes com essa estratégia.

## 19. Alternativa complementar: helper genérico

Uma possibilidade é utilizar um parâmetro de tipo:

```csharp
protected async Task<HttpResponseMessage> DoPost<TRequest>(
    string requestUri,
    TRequest request,
    string token = "",
    string culture = "en")
{
    AuthorizeRequest(token);
    ChangeRequestCulture(culture);

    return await _httpClient.PostAsJsonAsync(
        requestUri, request);
}
```

O compilador normalmente infere TRequest a partir do argumento.

| object | TRequest |
|---|---|
| Aceita os DTOs através de um tipo comum | Preserva o tipo estático inferido |
| Simples, conforme o professor | Permite expressar restrições genéricas se necessárias |
| Não expressa o tipo específico no contrato | Explicita a parametrização por tipo |

Um método genérico sem restrição não garante por si só que o DTO seja correto para a rota.

Essa alternativa não foi implementada na aula. O código principal permanece com object.

## 20. Parâmetros obrigatórios e opcionais

No caso de uso de login e no cadastro público, não faz sentido exigir uma credencial previamente emitida como condição normal do teste.

Já o cadastro de despesas precisa de JWT.

O helper deve atender às duas situações.

```csharp
string token = ""
```

O valor padrão é uma string vazia.

Para a cultura:

```csharp
string culture = "en"
```

O professor escolhe inglês como padrão.

O consumidor pode omitir os dois argumentos ou informar apenas aquele que precisa alterar, utilizando argumentos nomeados.

## 21. Por que não utilizar string.Empty como valor padrão?

O professor destaca que a seguinte declaração não é aceita:

```csharp
// Exemplo incorreto:
string token = string.Empty
```

string.Empty é um campo estático somente leitura, não uma constante de compilação.

Para esse tipo de parâmetro opcional, o valor padrão deve ser uma expressão permitida pela linguagem, como uma constante string.

```csharp
// Correto:
string token = ""
```

Outra forma válida seria:

```csharp
private const string EmptyToken = "";

// Em uma assinatura:
string token = EmptyToken
```

A diferença não está no valor obtido em runtime: ambos representam a string vazia. Está nas regras de metadados e compilação de argumentos opcionais.

O erro de compilação associado a um valor padrão que não é constante é CS1736.

## 22. Parâmetro opcional não significa parâmetro anulável

Estas declarações representam conceitos distintos:

```csharp
string token = ""
string? token
string? token = null
```

A primeira permite omissão, mas comunica a expectativa de uma string não nula.

A segunda permite null na análise de nulabilidade, mas não permite omitir o argumento apenas por isso.

A terceira permite tanto omissão quanto um valor padrão nulo.

O código do professor utiliza a primeira forma.

String.IsNullOrWhiteSpace também aceita null em runtime, mas isso não altera o contrato anotado da assinatura do helper.

## 23. Argumentos opcionais: o que acontece na chamada?

Com a assinatura da aula:

```csharp
await DoPost(METHOD, request);
```

equivale conceitualmente a:

```csharp
await DoPost(METHOD, request, "", "en");
```

Para métodos C# chamados estaticamente dessa maneira, o compilador fornece os valores padrão dos argumentos omitidos.

**Complemento:** em APIs distribuídas entre assemblies, alterar o valor padrão pode exigir recompilar os consumidores para que as chamadas incorporem o novo padrão.

Nesta infraestrutura de testes, a principal vantagem é reduzir a repetição das informações que normalmente não variam.

## 24. AuthorizeRequest: separando a configuração de autenticação

O professor extrai um método privado:

```csharp
private void AuthorizeRequest(string token)
{
    if (string.IsNullOrWhiteSpace(token))
        return;

    _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);
}
```

O método não precisa retornar valor.

Se não houver token utilizável, o retorno antecipado evita a criação do AuthenticationHeaderValue.

Se houver conteúdo, o header é configurado.

Apesar do nome AuthorizeRequest, esse método apenas prepara a credencial. Quem autentica e autoriza a requisição é o pipeline da API.

## 25. IsNullOrWhiteSpace e guard clause

String.IsNullOrWhiteSpace retorna true para uma referência nula, uma string vazia ou uma string composta apenas por caracteres de espaço em branco.

| Entrada | Retorno | Comportamento no helper |
|---|---|---|
| null | true | Retorno antecipado |
| "" | true | Retorno antecipado |
| "   " | true | Retorno antecipado |
| "abc" | false | Configura o header |

A expressão "abc" é apenas ilustrativa; ter conteúdo não prova que o token seja um JWT válido.

O padrão que encerra cedo um caminho especial é conhecido como guard clause.

return dentro de um método void encerra aquele método. Não encerra automaticamente o método DoPost que o chamou.

## 26. Ressalva importante: token ausente não limpa Authorization anterior

**Correção técnica complementar, não observada como falha na aula.**

DefaultRequestHeaders persiste no HttpClient entre requisições.

No código ensinado, quando token é vazio, AuthorizeRequest retorna sem alterar o header.

Considere duas requisições sequenciais na mesma instância do cliente:

```csharp
await DoPost(
    "api/expenses", expenseRequest, token: validToken);

await DoPost(
    "api/login", loginRequest);
```

Na segunda chamada, token recebe "". Porém, AuthorizeRequest apenas retorna e pode deixar Authorization com a credencial anterior.

| Chamada | Token informado | Header após execução do helper original |
|---|---|---|
| 1 | JWT válido | Bearer JWT |
| 2 | Omitido | Pode continuar Bearer JWT |
| 3 | Novo JWT | Bearer novo JWT |

Isso não significa que o curso tenha demonstrado um vazamento entre usuários ou testes. É um risco de estado residual quando o mesmo cliente realiza múltiplas chamadas.

Como o xUnit cria uma nova instância da classe de teste por caso e o construtor cria um cliente, os cenários simples demonstrados podem não revelar o problema.

Uma chamada sem credencial deve representar explicitamente a ausência de Authorization, especialmente em testes de 401.

## 27. Alternativa complementar: tornar a configuração de Authorization determinística

Uma correção mantendo a arquitetura da aula:

```csharp
private void AuthorizeRequest(string token)
{
    _httpClient.DefaultRequestHeaders.Authorization =
        string.IsNullOrWhiteSpace(token)
            ? null
            : new AuthenticationHeaderValue(
                "Bearer", token);
}
```

Ou, preservando a guard clause:

```csharp
private void AuthorizeRequest(string token)
{
    if (string.IsNullOrWhiteSpace(token))
    {
        _httpClient.DefaultRequestHeaders.Authorization = null;
        return;
    }

    _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);
}
```

Agora cada chamada determina o estado do header, inclusive quando não há credencial.

A correção não valida assinatura ou expiração do JWT.

Essas variantes são propostas didáticas; o professor mantém o retorno antecipado sem limpeza no trecho narrado.

## 28. ChangeRequestCulture: centralizando Accept-Language

O segundo helper privado é reconstruído como:

```csharp
private void ChangeRequestCulture(string culture)
{
    _httpClient.DefaultRequestHeaders.AcceptLanguage.Clear();

    _httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
        new StringWithQualityHeaderValue(culture));
}
```

O professor demonstra explicitamente o uso de Clear antes de Add.

A intenção é manter apenas uma preferência de idioma por requisição preparada pelo helper.

A cultura não é a localização geográfica da pessoa. Uma tag como en expressa idioma; pt-BR expressa idioma e região.

O nome exato do método auxiliar não pode ser recuperado integralmente da transcrição fonética.

## 29. Por que limpar a coleção AcceptLanguage?

AcceptLanguage é uma coleção de valores, não uma propriedade string única.

Sem Clear:

```csharp
headers.AcceptLanguage.Add(
    new StringWithQualityHeaderValue("en"));

headers.AcceptLanguage.Add(
    new StringWithQualityHeaderValue("pt-BR"));
```

A coleção passa a conter duas preferências.

Isso pode ser perfeitamente válido no protocolo HTTP, que admite múltiplos idiomas e pesos de preferência.

Mas não atende à intenção deste helper, que recebe uma única cultura para um cenário determinístico.

Com Clear e Add:

```text
[en] -> Clear() -> [] -> Add(pt-BR) -> [pt-BR]
```

O estado anterior deixa de influenciar a preferência solicitada.

Não se trata de apagar todas as configurações do HttpClient, apenas os valores do header Accept-Language.

## 30. StringWithQualityHeaderValue e cultura padrão

O tipo utilizado já foi estudado na aula 188:

```csharp
new StringWithQualityHeaderValue("en")
```

É possível representar uma preferência com qualidade, por exemplo:

```csharp
new StringWithQualityHeaderValue("en", 0.8)
```

A segunda forma é um complemento; o professor não fornece pesos nesta aula.

Com culture = "en", o helper envia inglês mesmo quando o consumidor não passa explicitamente esse argumento.

Isso é uma decisão da infraestrutura de teste, não uma alteração da configuração padrão do middleware em produção.

O código não valida se a cultura fornecida está entre as quatro suportadas pela aplicação.

## 31. CashFlowClassFixture consolidada — versão narrada

```csharp
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

// Importar o namespace de CustomWebApplicationFactory.

public class CashFlowClassFixture
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _httpClient;

    public CashFlowClassFixture(
        CustomWebApplicationFactory factory)
    {
        _httpClient = factory.CreateClient();
    }

    protected async Task<HttpResponseMessage> DoPost(
        string requestUri,
        object request,
        string token = "",
        string culture = "en")
    {
        AuthorizeRequest(token);
        ChangeRequestCulture(culture);

        return await _httpClient.PostAsJsonAsync(
            requestUri, request);
    }

    private void AuthorizeRequest(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return;

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    private void ChangeRequestCulture(string culture)
    {
        _httpClient.DefaultRequestHeaders.AcceptLanguage.Clear();

        _httpClient.DefaultRequestHeaders.AcceptLanguage.Add(
            new StringWithQualityHeaderValue(culture));
    }
}
```

O código mantém o comportamento descrito pelo professor, inclusive a ressalva do header residual.

A ordem de chamadas dos dois helpers é reconstruída conforme a sequência da explicação; para as requisições sequenciais válidas mostradas, ambas precisam ocorrer antes de enviar POST.

## 32. Por que Task<HttpResponseMessage>?

A chamada PostAsJsonAsync devolve uma operação assíncrona que produz HttpResponseMessage.

A classe derivada precisa examinar StatusCode, Content e eventualmente outros headers.

| Retorno | Efeito |
|---|---|
| void | Não fornece tarefa aguardável nem resposta |
| Task | Fornece conclusão aguardável sem resultado |
| Task<HttpResponseMessage> | Fornece conclusão aguardável e resposta HTTP |

Por isso, o professor corrige o retorno do helper para Task<HttpResponseMessage>.

```csharp
var result = await DoPost(METHOD, request);
result.StatusCode.Should().Be(HttpStatusCode.Created);
```

O helper não chama EnsureSuccessStatusCode. Isso é importante porque os testes negativos precisam receber e verificar respostas como 400 ou 401, sem transformar automaticamente esses status em exceções do cliente.

## 33. async/await versus retornar Task diretamente

**Complemento de linguagem.**

O método poderia também retornar diretamente a tarefa:

```csharp
protected Task<HttpResponseMessage> DoPost(
    string requestUri,
    object request,
    string token = "",
    string culture = "en")
{
    AuthorizeRequest(token);
    ChangeRequestCulture(culture);

    return _httpClient.PostAsJsonAsync(
        requestUri, request);
}
```

Nos caminhos de sucesso, o consumidor continua aguardando a resposta.

Há diferenças potenciais no momento em que exceções síncronas dos helpers são propagadas e em como futuros blocos try/finally ou using precisam manter seu escopo durante a operação assíncrona.

Não se deve remover async/await indiscriminadamente.

O professor mantém async e return await na implementação narrada.

## 34. Argumentos posicionais: o erro silencioso

Considere:

```csharp
await DoPost(METHOD, request, culture);
```

O terceiro parâmetro da assinatura é token, não culture.

Como token e culture são strings, o compilador pode aceitar essa chamada.

Por exemplo, se culture contiver "pt-BR", o helper interpretará:

```text
requestUri = METHOD
request    = request
token      = "pt-BR"
culture    = "en"
```

O resultado é um header Bearer com valor de idioma e a preferência padrão en.

Isso pode produzir um erro de autenticação em um endpoint protegido ou uma mensagem em idioma diferente do esperado. Em endpoints públicos, uma credencial inválida nem sempre implica a mesma resposta; depende da configuração do pipeline.

O problema central é semântico, não de compatibilidade de tipos.

## 35. Argumentos nomeados: informando a intenção

A solução recomendada pelo professor é:

```csharp
await DoPost(
    requestUri: METHOD,
    request: request,
    culture: culture);
```

O argumento culture é associado pelo nome, permitindo omitir token.

A sintaxe é nomeDoParametro: expressão.

Ela não é a mesma sintaxe utilizada para declarar valores padrão, que usa =.

Compare:

```csharp
// Declaração de parâmetro opcional
string culture = "en"

// Argumento nomeado na chamada
culture: "pt-BR"
```

Os nomes precisam corresponder aos da assinatura. Renomear parâmetros públicos pode afetar consumidores que utilizam argumentos nomeados.

## 36. Exemplos de chamadas de DoPost

| Cenário | Chamada | Token | Cultura |
|---|---|---|---|
| Cadastro público com sucesso | DoPost(METHOD, request) | Vazio | en |
| Login localizado | DoPost(METHOD, request, culture: "fr") | Vazio | fr |
| Despesa com sucesso | DoPost(METHOD, request, token: _token) | JWT | en |
| Despesa inválida localizada | DoPost(METHOD, request, token: _token, culture: "pt-BR") | JWT | pt-BR |

O professor prefere nomear inclusive os argumentos obrigatórios:

```csharp
var result = await DoPost(
    requestUri: METHOD,
    request: request,
    token: _token,
    culture: culture);
```

Isso é particularmente útil quando há vários argumentos do mesmo tipo.

## 37. Refatorando RegisterUserTest

A classe passa a herdar CashFlowClassFixture.

```csharp
public class RegisterUserTest : CashFlowClassFixture
{
    public RegisterUserTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
    }

    // Preservar constantes e testes existentes.
}
```

O campo HttpClient e a chamada CreateClient da classe derivada são removidos.

No caminho feliz:

```csharp
var result = await DoPost(
    requestUri: METHOD,
    request: request);
```

No cenário de erro de nome vazio, parametrizado por cultura:

```csharp
var result = await DoPost(
    requestUri: METHOD,
    request: request,
    culture: culture);
```

A cultura padrão é suficiente para o sucesso. O erro informa explicitamente o idioma testado.

As assertions de HTTP 201, HTTP 400, JSON e mensagens localizadas permanecem conforme as aulas anteriores.

## 38. Refatorando DoLoginTest

A mesma estratégia é aplicada ao login:

```csharp
public class DoLoginTest : CashFlowClassFixture
{
    private readonly string _email;
    private readonly string _name;
    private readonly string _password;

    public DoLoginTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        _email = factory.GetEmail();
        _name = factory.GetName();
        _password = factory.GetPassword();
    }

    // Preservar os métodos de teste.
}
```

As credenciais fictícias permanecem preparadas pela factory.

O login não precisa enviar um JWT anterior para obter um JWT novo.

Sucesso:

```csharp
var result = await DoPost(
    requestUri: METHOD,
    request: request);
```

Credenciais inválidas e mensagem localizada:

```csharp
var result = await DoPost(
    requestUri: METHOD,
    request: request,
    culture: culture);
```

A refatoração não remove os testes de login nem substitui suas assertions pelo helper.

## 39. Refatorando RegisterExpenseTest

O teste de despesas conserva o campo token:

```csharp
public class RegisterExpenseTest : CashFlowClassFixture
{
    private const string METHOD = "api/expenses";

    private readonly string _token;

    public RegisterExpenseTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.GetToken();
    }

    // Métodos Success e Error_Title_Empty.
}
```

HttpClient passa a ser um detalhe interno da classe base.

O JWT permanece específico dos testes que precisam de autenticação.

O cenário de sucesso deve passar token: _token, e o cenário de título vazio deve passar token e culture.

## 40. Primeira execução de regressão: cinco falhas

Depois de alterar as três classes, o professor executa todos os testes pelo Test Explorer.

Cinco testes falham.

Ele identifica a causa: as chamadas DoPost do cadastro de despesas não estavam encaminhando o JWT.

O helper permite omitir o token porque atende também a endpoints públicos. Isso torna possível compilar uma chamada incorreta para um endpoint protegido.

O problema não é a remoção da autenticação da API.

A falha está na preparação da requisição de teste, que deixou de satisfazer uma precondição do endpoint.

A transcrição não repete o status efetivamente recebido nessa primeira execução; 401 é a consequência esperada pelo cenário da aula 197, não uma nova observação confirmada numericamente.

## 41. Corrigindo a regressão

Success passa a chamar:

```csharp
var result = await DoPost(
    requestUri: METHOD,
    request: request,
    token: _token);
```

Error_Title_Empty passa a chamar:

```csharp
var result = await DoPost(
    requestUri: METHOD,
    request: request,
    token: _token,
    culture: culture);
```

O cenário negativo precisa de token pelo mesmo motivo estudado na aula 197: o teste deseja alcançar a validação de negócio e receber HTTP 400, não ser bloqueado antecipadamente por falta de credencial.

A correção restaura o comportamento esperado antes da refatoração.

## 42. Resultado final: 55 testes aprovados

O professor executa novamente todos os testes.

| Etapa | Resultado relatado |
|---|---|
| Primeira execução após refatoração | Cinco falhas |
| Diagnóstico | Token não encaminhado nos testes de despesas |
| Correção | Argumento nomeado token: _token nos dois métodos |
| Segunda execução | 55 de 55 testes aprovados |

Os cinco casos são compatíveis com o cenário Success e as quatro culturas do Error_Title_Empty da aula 197.

A quantidade de 55 corresponde à suíte completa executada, incluindo testes unitários e de integração, não a 55 métodos distintos ou 55 testes exclusivamente de despesas.

Não foi apresentado relatório de cobertura.

## 43. Testes de regressão e refatoração segura

Uma suíte de regressão ajuda a identificar comportamentos existentes que deixaram de funcionar após uma alteração.

O exemplo da aula demonstra por que uma refatoração estrutural deve ser acompanhada de execução dos testes.

```text
Refatorar
   -> compilar
   -> executar testes
   -> identificar falha
   -> corrigir
   -> executar novamente
```

A compilação bem-sucedida não garante que todas as precondições dos testes estejam satisfeitas.

Os argumentos opcionais facilitam o uso do helper, mas também transferem ao consumidor a responsabilidade de informar a credencial quando exigida.

A aprovação da suíte demonstra que as assertions existentes passaram. Não garante ausência de falhas não cobertas, como estado residual de Authorization.

## 44. Ciclo de vida: fixture compartilhada não significa HttpClient global

**Complemento técnico.**

No padrão IClassFixture, o xUnit compartilha a fixture dentro de uma classe de teste e cria instâncias da classe de teste para cada caso.

O construtor base chama CreateClient para cada instância derivada.

Isso mantém a conveniência da fixture sem exigir um único HttpClient estático para todos os testes.

A classe base não cria automaticamente isolamento dos dados persistidos. A factory e o banco InMemory continuam seguindo as regras de ciclo de vida estudadas nas aulas 184 e 190.

Não se deve depender da ordem de execução dos casos de teste.

## 45. Complemento: headers por requisição e concorrência

A documentação oficial alerta que DefaultRequestHeaders não deve ser alterado enquanto existirem requisições pendentes.

Mesmo com a limpeza de Authorization, a configuração compartilhada do cliente não é uma escolha adequada para múltiplas requisições simultâneas com tokens ou culturas diferentes.

Uma alternativa é criar HttpRequestMessage para cada operação:

```csharp
protected async Task<HttpResponseMessage> DoPost(
    string requestUri,
    object request,
    string token = "",
    string culture = "en")
{
    using var message = new HttpRequestMessage(
        HttpMethod.Post, requestUri);

    message.Content = JsonContent.Create(request);

    if (!string.IsNullOrWhiteSpace(token))
    {
        message.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    message.Headers.AcceptLanguage.Add(
        new StringWithQualityHeaderValue(culture));

    return await _httpClient.SendAsync(message);
}
```

Nesse desenho, os headers variáveis pertencem à requisição, e não aos defaults do cliente. Pressupõe-se um cliente sem Authorization ou Accept-Language residuais nos defaults, pois estes ainda podem ser aplicados quando um header não está presente na mensagem.

O uso de using para a mensagem é compatível com o aguardo da operação no escopo. O consumidor permanece responsável pelo descarte da resposta quando apropriado.

A alternativa não foi implementada pelo professor e não substitui o código principal da aula.

## 46. Complemento: classe abstrata e composição

Uma classe base exclusivamente destinada à herança poderia ser declarada abstract:

```csharp
public abstract class CashFlowClassFixture
    : IClassFixture<CustomWebApplicationFactory>
```

Isso impede sua instanciação direta, explicitando que ela serve como infraestrutura para classes derivadas.

Também seria possível utilizar composição, com um objeto TestHttpClient ou métodos de extensão em vez de herança.

| Estratégia | Característica |
|---|---|
| Herança | Reutiliza métodos protegidos e centraliza o construtor |
| Composição | Permite combinar helpers sem ocupar a única classe base direta |
| Extensões | Podem oferecer operações reutilizáveis sobre um cliente recebido |

O professor escolhe herança. Não há necessidade de substituir essa escolha na reconstrução.

A aula não implementa descarte explícito do cliente na classe base. Em uma arquitetura real, é importante definir a responsabilidade pelo descarte de HttpClient, respostas e recursos da factory, sem descartar uma fixture compartilhada prematuramente.

## 47. Próximos verbos HTTP

O professor antecipa que os testes futuros usarão GET e DELETE, além dos demais fluxos de despesas.

Centralizar preparação de requisições permite reaproveitar a autenticação e a cultura em helpers como DoGet, DoPut ou DoDelete.

Entretanto, somente DoPost foi implementado nesta gravação.

Não se deve afirmar que já existe uma API genérica para todos os verbos ou antecipar assinaturas ainda não apresentadas.

## 48. Exercícios de revisão

1. Qual duplicação motivou a refatoração?
2. Qual a diferença entre CustomWebApplicationFactory e CashFlowClassFixture?
3. Por que IClassFixture é implementada pela classe base?
4. Como base(factory) preserva a inicialização da infraestrutura?
5. Por que o campo HttpClient é private?
6. Qual a finalidade de protected em DoPost?
7. Qual a diferença entre readonly e imutabilidade de objeto?
8. Por que o helper recebe object?
9. Qual seria a vantagem de uma versão genérica?
10. Quais parâmetros são obrigatórios e quais são opcionais?
11. Por que string.Empty não é aceito como valor padrão nessa assinatura?
12. Parâmetro opcional e anulável são a mesma coisa?
13. Qual o efeito de return em AuthorizeRequest?
14. Por que AcceptLanguage.Clear() é chamado antes de Add?
15. Qual o problema de DoPost(METHOD, request, culture)?
16. Como argumentos nomeados evitam esse erro?
17. Por que DoPost retorna Task<HttpResponseMessage>?
18. Por que testes de título vazio também precisam de JWT?
19. Qual a causa das cinco falhas iniciais?
20. Quantos testes foram aprovados após a correção?
21. Por que token omitido pode deixar Authorization residual no helper original?
22. Qual a diferença entre defaults do HttpClient e headers por requisição?
23. A aula implementou DoGet ou DoDelete?
24. Os 55 testes aprovados provam cobertura completa?

## 49. Mapa mental e conclusão

```text
Refatoração dos testes HTTP
  |
  +-- Motivação: DRY e manutenção
  |
  +-- CashFlowClassFixture
  |     +-- IClassFixture<CustomWebApplicationFactory>
  |     +-- HttpClient private readonly
  |     +-- construtor -> CreateClient()
  |     +-- DoPost protected
  |           +-- requestUri: string
  |           +-- request: object
  |           +-- token = ""
  |           +-- culture = "en"
  |           +-- AuthorizeRequest
  |           +-- ChangeRequestCulture
  |           |     +-- Clear / Add
  |           +-- Task<HttpResponseMessage>
  |
  +-- Classes derivadas
  |     +-- RegisterUserTest
  |     +-- DoLoginTest
  |     +-- RegisterExpenseTest
  |     +-- : base(factory)
  |
  +-- Argumentos nomeados
  |     +-- token: _token
  |     +-- culture: culture
  |
  +-- Regressão
  |     +-- cinco falhas: token omitido
  |     +-- correção
  |     +-- 55/55 aprovados
  |
  +-- Complementos
        +-- limpar Authorization residual
        +-- headers por requisição
        +-- generics e composição
```

A principal evolução é centralizar os detalhes de transporte sem retirar das classes de teste a responsabilidade de expressar a intenção de cada cenário.

A herança permite reutilizar a criação do cliente, enquanto private e protected definem quais detalhes ficam encapsulados.

Os argumentos nomeados tornam explícita a diferença entre token e cultura, evitando uma chamada válida para o compilador, mas incorreta semanticamente.

O resultado final relatado confirma os 55 testes existentes após a correção da regressão. A limpeza explícita do header Authorization permanece uma melhoria adicional recomendada para clientes reutilizados.

## Referências e continuidade

- [Aula 36 — Herança](36_Heranca_entre_classes.md)
- [Aula 178 — Parâmetros opcionais](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md)
- [Aula 182 — HttpClient](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md)
- [Aula 188 — Localização](188_Testes_de_Integracao_Localizacao_AcceptLanguage_CultureInfo_ResourceManager_Theory_InlineData.md)
- [Aula 189 — ClassData](189_Testes_de_Integracao_ClassData_CultureInlineDataTest_IEnumerable_IEnumerator_Yield_Return.md)
- [Aula 190 — Factory e usuário inicial](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md)
- [Aula 197 — JWT nos testes de integração](197_Testes_de_Integracao_RegisterExpenseTest_JWT_IAccessTokenGenerator_GetToken_AuthenticationHeaderValue_Bearer_HTTP401_201_400.md)
- [Microsoft Learn — Argumentos nomeados e opcionais](https://learn.microsoft.com/pt-br/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments)
- [Microsoft Learn — Erro CS1736](https://learn.microsoft.com/dotnet/csharp/language-reference/compiler-messages/cs1736)
- [Microsoft Learn — HttpClient.DefaultRequestHeaders](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpclient.defaultrequestheaders)
- [Microsoft Learn — PostAsJsonAsync](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.json.httpclientjsonextensions.postasjsonasync)
- [Microsoft Learn — System.Text.Json](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/overview)
- [Microsoft Learn — Testes de integração do ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests)
- [xUnit — Shared Context](https://xunit.net/docs/shared-context)

As referências externas complementam os conceitos; os resultados e a refatoração atribuídos ao professor são delimitados pela transcrição.
