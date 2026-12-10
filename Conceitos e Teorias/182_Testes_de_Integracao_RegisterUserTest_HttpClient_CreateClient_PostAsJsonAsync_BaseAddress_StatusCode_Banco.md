# Aula 182 — Primeiro teste de integração do cadastro: HttpClient, PostAsJsonAsync, BaseAddress, HTTP 201 e isolamento do banco

> **Objetivo:** implementar o cenário de sucesso do endpoint de cadastro, compreender como a WebApplicationFactory fornece um HttpClient preparado para testes, enviar uma requisição JSON, verificar o status HTTP 201 Created e identificar o risco de utilizar o banco de desenvolvimento sem isolamento.
>
> **Pré-requisitos:** [Aula 181 — Infraestrutura dos testes de integração](181_Testes_de_Integracao_WebAPI_xUnit_IClassFixture_WebApplicationFactory_Program_Partial.md), [Aula 19 — Status Code](19_StatusCode.md), [Aula 171 — Builders de request e Bogus](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md), [Aula 160 — Persistência de usuários e Unit of Work](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md) e [Aula 176 — Teste unitário do cadastro](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md).
>
> **Fonte:** transcrição fornecida pelo aluno, 428 linhas, com início da última fala em 16min23s. O professor apresenta HttpClient, utiliza CreateClient no construtor de RegisterUserTest, reutiliza RequestRegisterUserJsonBuilder, explica a composição da URI, demonstra uma alteração temporária na rota do controller, verifica HttpStatusCode.Created, depura o cadastro e confirma no MySQL Workbench que o usuário foi efetivamente persistido no banco de desenvolvimento. A configuração de banco em memória fica para a próxima aula.
>
> **Fidelidade:** os exemplos são reconstruídos com base na narração. A rota api/user, o status Created, o nome METHOD da constante (grafia ilustrativa) e os métodos principais correspondem ao conteúdo explicado. O endereço https://localhost:7133 é um exemplo da execução local, não o endereço confirmado do cliente de teste. O professor menciona uma alteração temporária do prefixo api na rota, mas a narração não confirma expressamente quando ele é restaurado; o teste final é representado pela rota originalmente ensinada, que precisa corresponder ao controller efetivamente configurado. O resultado verde e a gravação no banco são relatados pelo professor, não verificados por execução independente. Os complementos técnicos foram separados do conteúdo da aula e conferidos com a documentação Microsoft sobre hospedagem de testes, resolução de URI e estratégias de banco. Nenhuma configuração de banco foi alterada e nenhum exemplo foi compilado ou executado por este resumo.

## 1. Retomando a infraestrutura preparada na aula 181

Na aula anterior foi criado o projeto WebAPI.Test, que possui referências para CashFlow.API e CommonTestUtilities.

Também foi preparada a classe RegisterUserTest, utilizando o mecanismo de fixtures do xUnit:

```csharp
public class RegisterUserTest
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Success()
    {
        // A implementação começa nesta aula.
    }
}
```

No Program.cs da aplicação, a declaração public partial class Program permite referenciar publicamente o tipo Program a partir do projeto de testes.

Agora o objetivo deixa de ser apenas preparar a infraestrutura e passa a ser executar o primeiro cenário de integração HTTP.

O caminho feliz consiste em cadastrar um usuário válido e verificar se a API responde com HTTP 201 Created.

## 2. Teste unitário versus teste de integração do cadastro

O caso de uso de cadastro já possui um teste unitário de sucesso, estudado na aula 176.

Naquele teste:

```csharp
var result = await useCase.Execute(request);
```

A chamada era feita diretamente ao caso de uso, com dependências controladas.

No novo teste, a entrada será a interface HTTP da aplicação.

| Aspecto | Teste unitário do cadastro | Teste de integração desta aula |
|---|---|---|
| Entrada | Execute(request) | POST para o endpoint de cadastro |
| Dependências | Mapper real e serviços simulados | Serviços registrados na aplicação hospedada |
| Resultado observado | DTO de resposta | HttpResponseMessage |
| Assertion principal | Nome e token | HTTP 201 Created |
| Persistência | Simulada | Real no banco de desenvolvimento, problema identificado nesta aula |

Essa diferença permite exercitar o caminho desde a requisição HTTP até a regra de negócio e a infraestrutura.

O teste de integração não torna os testes unitários desnecessários. Cada categoria fornece evidências sobre um escopo diferente.

## 3. HttpClient: o cliente HTTP do .NET

A classe HttpClient disponibiliza operações para enviar requisições HTTP e receber as respectivas respostas.

O professor a compara ao uso de Postman ou Swagger: o teste atua como consumidor da API.

Exemplo inicial, apresentado para conhecer a classe:

```csharp
var httpClient = new HttpClient();
```

O namespace da classe é System.Net.Http.

Entre as operações disponíveis estão:

| Operação | Método HTTP |
|---|---|
| GetAsync | GET |
| PostAsync | POST |
| PutAsync | PUT |
| DeleteAsync | DELETE |
| SendAsync | Método definido em HttpRequestMessage |

Também existem extensões úteis para trabalhar com JSON, como PostAsJsonAsync.

No cenário de cadastro, o método HTTP apropriado é POST, conforme o contrato do UserController.

**Precisão:** HttpClient é o cliente, não o servidor. Ele envia a requisição; a aplicação hospedada pelo ambiente de teste é responsável por processá-la.

A instanciação direta com new HttpClient() é demonstrada inicialmente, mas não será utilizada na versão final do teste.

## 4. RequestRegisterUserJsonBuilder: reutilizando a entrada

A operação de cadastro recebe um objeto RequestRegisterUserJson no corpo da requisição.

O curso já possui um builder para esse DTO, implementado com Bogus:

```csharp
var request = RequestRegisterUserJsonBuilder.Build();
```

O builder fornece os dados necessários para o cenário de sucesso: nome, e-mail e senha.

Exemplo fictício de JSON que poderia ser gerado:

```json
{
  "name": "Ana",
  "email": "ana@example.com",
  "password": "SenhaDeTeste1!"
}
```

Não se trata dos dados literais observados na gravação.

O projeto WebAPI.Test referencia CommonTestUtilities justamente para reutilizar utilitários como esse.

**Ponto importante:** o DTO em memória ainda não é uma requisição HTTP. É necessário serializar seu conteúdo e enviá-lo pelo cliente.

## 5. PostAsJsonAsync: enviando um objeto como JSON

O método escolhido pelo professor é PostAsJsonAsync.

```csharp
var result = await _httpClient.PostAsJsonAsync(METHOD, request);
```

Esse método de extensão está disponível no namespace System.Net.Http.Json:

```csharp
using System.Net.Http.Json;
```

A sobrecarga simplificada recebe dois argumentos relevantes para o exemplo:

| Argumento | Finalidade |
|---|---|
| requestUri | Endereço absoluto ou relativo da requisição |
| value | Objeto a ser serializado no corpo JSON |

O retorno é Task<HttpResponseMessage>.

Ao utilizar await, o teste recebe a mensagem de resposta HTTP.

PostAsJsonAsync realiza a preparação do conteúdo JSON, incluindo sua identificação como conteúdo do tipo application/json, e envia uma requisição POST.

Não é necessário construir manualmente a string JSON no código apresentado.

**Complemento:** existem outras sobrecargas para controlar opções de serialização, informações de tipo e cancelamento. O professor utiliza a forma simples.

## 6. PostAsync versus PostAsJsonAsync

**Aprofundamento conceitual.**

PostAsync permite enviar conteúdo HTTP previamente preparado. PostAsJsonAsync facilita a serialização de objetos como JSON.

Exemplo equivalente em intenção, utilizando conteúdo explícito:

```csharp
using System.Net.Http.Json;

using var content = JsonContent.Create(request);
var response = await _httpClient.PostAsync(METHOD, content);
```

A forma escolhida na aula é mais direta:

```csharp
var response = await _httpClient.PostAsJsonAsync(METHOD, request);
```

| Método | Entrada de conteúdo |
|---|---|
| PostAsync | HttpContent preparado pelo código chamador |
| PostAsJsonAsync | Objeto a ser serializado como JSON |

PostAsJsonAsync não é uma função diferente do protocolo HTTP. Trata-se de uma conveniência da biblioteca .NET para construir o corpo JSON de um POST.

A escolha não dispensa a API de possuir um endpoint capaz de receber e processar esse formato.

## 7. O que significa requestUri?

O professor executa a API manualmente e utiliza Swagger para identificar a URL de uma requisição.

Exemplo do ambiente local demonstrado:

```text
https://localhost:7133/api/user
```

Podemos decompor esse endereço:

| Componente | Exemplo | Significado |
|---|---|---|
| Esquema | https | Protocolo empregado |
| Host | localhost | Nome da máquina local |
| Porta | 7133 | Porta da execução local demonstrada |
| Caminho | /api/user | Rota do endpoint |

A porta pode variar conforme a configuração de execução do projeto.

O requestUri recebido pelo HttpClient representa o endereço do recurso que será solicitado.

Ele pode ser uma URI absoluta ou uma referência relativa a um endereço base configurado.

**Complemento:** URL é uma forma de URI que identifica a localização de um recurso. Para este cenário, a distinção terminológica não altera a maneira de utilizar PostAsJsonAsync.

## 8. Por que não fixar a URL do Swagger no teste?

Uma tentativa seria escrever:

```csharp
await httpClient.PostAsJsonAsync(
    "https://localhost:7133/api/user",
    request);
```

O problema apontado pelo professor é que a URL observada no Swagger pertence à execução manual da API naquele ambiente.

O teste de integração possui sua própria infraestrutura de hospedagem, preparada por WebApplicationFactory<Program>.

Não há motivo para presumir que ela utilize a porta 7133.

Uma URL local fixa pode introduzir dependência desnecessária de uma instância externa da API ou de uma configuração particular da máquina.

**Precisão:** na configuração convencional com TestServer, as requisições podem ser encaminhadas em memória por um handler associado ao cliente. Nesse caso, não é necessário que exista uma porta TCP real escutando no endereço apresentado em BaseAddress.

Usar new HttpClient() separadamente não conecta automaticamente o cliente ao TestServer da fixture.

A solução escolhida é solicitar o cliente à própria factory.

## 9. CreateClient: obtendo o cliente apropriado ao ambiente de testes

Na classe RegisterUserTest, o professor cria um campo privado readonly para armazenar o cliente:

```csharp
private readonly HttpClient _httpClient;
```

Em seguida, recebe a fixture no construtor:

```csharp
public RegisterUserTest(
    WebApplicationFactory<Program> webApplicationFactory)
{
    _httpClient = webApplicationFactory.CreateClient();
}
```

Esse é o primeiro uso efetivo da factory configurada na aula 181.

O xUnit fornece a fixture associada à classe de testes por meio do mecanismo IClassFixture.

O método CreateClient retorna um HttpClient preparado para interagir com a aplicação hospedada.

O cliente deixa de ser criado dentro do método Success porque a classe passa a recebê-lo já configurado no construtor.

## 10. Entendendo a colaboração entre xUnit, factory e cliente

```text
xUnit
  |
  +-- gerencia a fixture WebApplicationFactory<Program>
       |
       +-- inicializa a infraestrutura da aplicação
       |
       +-- CreateClient()
             |
             v
        HttpClient
             |
             v
        POST api/user
             |
             v
        Pipeline HTTP da API hospedada
```

| Componente | Responsabilidade |
|---|---|
| IClassFixture<T> | Integra uma fixture ao ciclo de vida da classe de testes |
| WebApplicationFactory<Program> | Prepara a hospedagem e fornece clientes |
| TestServer | Processa as requisições em memória na hospedagem convencional |
| HttpClient | Envia requisições e recebe respostas |
| Program | Identifica a aplicação testada |

O fato de o cliente ser obtido pela factory não significa que o banco de dados seja automaticamente substituído.

Essa separação entre hospedagem HTTP e infraestrutura de persistência é central para compreender o problema identificado no encerramento.

## 11. BaseAddress: o endereço base do cliente

O professor demonstra a propriedade HttpClient.BaseAddress.

```csharp
Uri? baseAddress = _httpClient.BaseAddress;
```

Quando o cliente possui um endereço base, pode receber uma URI relativa em uma operação HTTP.

Exemplo ilustrativo:

```csharp
httpClient.BaseAddress = new Uri("https://localhost:7133/");

await httpClient.PostAsJsonAsync("api/user", request);
```

A URI resultante é:

```text
https://localhost:7133/api/user
```

No código principal da aula, não é necessário definir BaseAddress manualmente: a factory já prepara o cliente.

**Complemento verificado na documentação:** na configuração padrão convencional da WebApplicationFactory, o endereço base normalmente é http://localhost. Ele pode ser alterado pelas opções de criação do cliente. Portanto, não se deve confundir o endereço de teste com o endereço HTTPS e a porta exibidos no Swagger.

A factory também pode ser configurada com opções específicas quando o cenário exige controlar redirecionamentos ou HTTPS. Isso não é realizado na gravação.

## 12. A importância das barras na resolução de URIs

O professor utiliza a rota relativa api/user sem a barra inicial.

Isso funciona quando o endereço base representa a raiz do host, como ocorre no exemplo.

**Complemento técnico:** a presença ou ausência de barras pode alterar a resolução da URI quando o endereço base inclui um caminho.

| BaseAddress | requestUri | URI resultante |
|---|---|---|
| https://example.com/ | api/user | https://example.com/api/user |
| https://example.com/ | /api/user | https://example.com/api/user |
| https://example.com/v1/ | api/user | https://example.com/v1/api/user |
| https://example.com/v1/ | /api/user | https://example.com/api/user |
| https://example.com/v1 | api/user | https://example.com/api/user |

A barra inicial faz a referência partir da raiz do host. Uma referência sem barra inicial segue as regras de resolução relativa ao caminho base.

Quando a base possui um segmento final sem barra, esse segmento pode ser substituído na combinação.

Portanto, não é rigoroso afirmar que o HttpClient apenas concatena strings ou acrescenta uma barra em qualquer situação. Ele resolve referências de URI.

Essa distinção está documentada na propriedade HttpClient.BaseAddress.

## 13. A rota api/user pertence ao controller, não ao endereço base

O professor compara as URLs dos endpoints de cadastro e login exibidas no Swagger:

```text
https://localhost:7133/api/user
https://localhost:7133/api/login
```

O esquema, o host e a porta são comuns. Os caminhos identificam endpoints diferentes.

O prefixo api faz parte da configuração de roteamento da aplicação.

Exemplo representativo:

```csharp
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    // Ações do controller.
}
```

Nesse exemplo, o token [controller] identifica o nome lógico do controller, resultando em uma rota correspondente a User.

O professor demonstra temporariamente a remoção do prefixo api no UserController e observa que o Swagger deixa de exibir esse prefixo para os endpoints daquele controller, enquanto outros controllers mantêm suas rotas.

Isso ilustra que a rota é configurada na aplicação, e não adicionada automaticamente por HttpClient.

**Ressalva:** o professor comenta sua preferência pessoal por não utilizar o prefixo api e menciona uma possível refatoração futura. Não há uma regra geral que torne esse prefixo incorreto. Alterar rotas existentes pode modificar o contrato consumido por clientes; a rota do teste deve acompanhar a configuração efetiva da API.

## 14. Centralizando a rota em uma constante

Como os futuros testes de cadastro utilizarão o mesmo endpoint, o professor extrai a rota para uma constante.

```csharp
private const string METHOD = "api/user";
```

Assim, os métodos podem reutilizar:

```csharp
await _httpClient.PostAsJsonAsync(METHOD, request);
```

O objetivo é evitar a repetição do literal em cada cenário de sucesso ou erro.

### const versus readonly

| Modificador | Característica |
|---|---|
| const | Valor constante conhecido em tempo de compilação |
| readonly | Campo cuja atribuição é restrita aos contextos permitidos, como o construtor |

Uma string literal de rota pode ser const.

Já o HttpClient é obtido durante a criação da classe de testes, por isso é armazenado em um campo readonly.

**Complemento de nomenclatura:** METHOD é um nome reconstruído da convenção narrada. Como o valor representa o caminho do endpoint, e não o verbo HTTP POST, nomes como ROUTE ou Endpoint também seriam semanticamente claros. Essa renomeação não foi demonstrada.

## 15. HttpResponseMessage: o resultado de uma requisição HTTP

O método PostAsJsonAsync retorna uma Task<HttpResponseMessage>.

```csharp
HttpResponseMessage result =
    await _httpClient.PostAsJsonAsync(METHOD, request);
```

Diferentemente do teste unitário do caso de uso, result não é diretamente o DTO ResponseRegisteredUserJson.

É uma representação da resposta HTTP.

| Propriedade | Finalidade |
|---|---|
| StatusCode | Código de status HTTP |
| Content | Conteúdo da resposta |
| Headers | Cabeçalhos da resposta |
| IsSuccessStatusCode | Indicação de status na faixa 200–299 |

O professor utiliza StatusCode nesta aula.

**Complemento:** receber uma resposta 400 ou 404 normalmente não faz PostAsJsonAsync lançar uma exceção simplesmente por causa do código HTTP. O resultado continua disponível para análise. Operações como EnsureSuccessStatusCode podem lançar quando o status não representa sucesso, e falhas de comunicação também podem gerar exceções.

Em testes de endpoints, muitas vezes é necessário verificar códigos de erro diretamente, em vez de converter automaticamente toda resposta não bem-sucedida em exceção.

## 16. A diferença entre HttpStatusCode e StatusCodes

Ao escrever a assertion, o professor inicialmente tenta utilizar uma constante StatusCodes, mas percebe uma diferença de tipos.

```csharp
result.StatusCode
```

A propriedade é do tipo System.Net.HttpStatusCode, um enum.

Compare:

```csharp
HttpStatusCode.Created
```

e:

```csharp
StatusCodes.Status201Created
```

| Elemento | Namespace | Tipo do valor |
|---|---|---|
| HttpStatusCode.Created | System.Net | HttpStatusCode |
| StatusCodes.Status201Created | Microsoft.AspNetCore.Http | int |

Ambos representam numericamente 201, mas possuem tipos diferentes.

A forma adequada para comparar diretamente a propriedade da resposta é:

```csharp
result.StatusCode.Should().Be(HttpStatusCode.Created);
```

O namespace necessário para o enum é:

```csharp
using System.Net;
```

**Complemento:** se a intenção fosse comparar valores numéricos, seria possível converter explicitamente o enum:

```csharp
((int)result.StatusCode).Should().Be(
    StatusCodes.Status201Created);
```

Porém, o professor opta por comparar os valores do próprio enum, preservando a compatibilidade de tipos e a legibilidade.

## 17. Por que verificar exatamente 201 Created?

O UserController foi implementado para retornar uma resposta de criação após concluir o cadastro.

HTTP 201 Created indica que a requisição resultou na criação de um ou mais recursos.

O teste verifica o contrato específico do endpoint:

```csharp
result.StatusCode.Should().Be(HttpStatusCode.Created);
```

Uma assertion mais genérica, por exemplo:

```csharp
result.IsSuccessStatusCode.Should().BeTrue();
```

aceitaria também outros códigos da faixa de sucesso, como 200 OK ou 204 No Content.

Essa verificação não seria equivalente se o contrato exige exatamente 201.

| Status recebido | IsSuccessStatusCode | Assertion de 201 |
|---|---|---|
| 200 OK | true | Falha |
| 201 Created | true | Passa |
| 204 No Content | true | Falha |
| 400 Bad Request | false | Falha |

Verificar o código exato permite identificar regressões no contrato HTTP.

A aula não adiciona assertions sobre o header Location, nem verifica o conteúdo da resposta.

## 18. Implementação consolidada do primeiro teste de integração

Reconstrução da classe ao final da aula, considerando a rota original api/user:

```csharp
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

// Importar o namespace de RequestRegisterUserJsonBuilder.

public class RegisterUserTest
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string METHOD = "api/user";

    private readonly HttpClient _httpClient;

    public RegisterUserTest(
        WebApplicationFactory<Program> webApplicationFactory)
    {
        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact]
    public async Task Success()
    {
        // Arrange
        var request = RequestRegisterUserJsonBuilder.Build();

        // Act
        var result = await _httpClient
            .PostAsJsonAsync(METHOD, request);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
```

Este fragmento reproduz a intenção do código da aula, não a configuração integral de uma suíte segura.

**Atenção: não executar esse teste de escrita antes de confirmar que o host utiliza um banco dedicado ou descartável.** O professor comprova que, na configuração atual, o teste grava dados no banco de desenvolvimento.

O teste ainda não contém assertions do corpo da resposta, nem uma estratégia demonstrada de limpeza ou isolamento.

## 19. Arrange, Act e Assert no cenário HTTP

| Etapa | Implementação |
|---|---|
| Arrange | Criar o request válido utilizando o builder; a fixture e o construtor disponibilizam o cliente |
| Act | Enviar o POST com o objeto serializado como JSON |
| Assert | Verificar que a resposta possui status 201 Created |

O padrão AAA permanece válido mesmo quando a unidade observada é substituída por um fluxo integrado de aplicação.

A diferença é que o Act agora cruza a fronteira HTTP.

A preparação do HttpClient fica fora do corpo do método para ser reaproveitada por outras funções da classe.

## 20. Depuração: acompanhando a integração real

O professor coloca breakpoints no teste e no UserController, inicia a depuração e acompanha a execução.

A sequência relatada é:

1. O builder gera um request válido.
2. O HttpClient envia a requisição POST.
3. O breakpoint do UserController é atingido.
4. O controller chama Execute do caso de uso.
5. O validador verifica os dados e a existência do e-mail.
6. A validação prossegue com sucesso.
7. O mapeamento, o serviço de senha e a geração de identificador são executados.
8. O repositório recebe o usuário.
9. A unidade de trabalho confirma a persistência.
10. A resposta HTTP retorna ao teste.
11. O teste fica verde.

```text
RegisterUserTest.Success()
        |
        v
POST api/user (JSON)
        |
        v
UserController
        |
        v
RegisterUserUseCase.Execute
        |
        +-- Validate
        +-- Mapper
        +-- Hash da senha
        +-- UserIdentifier
        +-- Repository.Add
        +-- UnitOfWork.Commit
        |
        v
HTTP 201 Created
        |
        v
Assertion aprovada
```

O professor comenta que o debugger terminou a execução sem mostrar uma etapa final como esperava, mas o indicador do teste ficou verde.

Não se trata de uma medição de cobertura de código. A evidência relatada é o teste aprovado e o percurso observado durante a depuração.

## 21. O problema descoberto: o teste gravou no banco real

Apesar de o teste passar, o professor alerta para um problema na preparação do ambiente.

Ao abrir o MySQL Workbench, acessar CashFlowDB e consultar a tabela Users, identifica o usuário gerado pela execução.

A persistência não foi simulada: ocorreu efetivamente no banco de desenvolvimento.

Isso acontece porque a WebApplicationFactory inicializa a aplicação com os serviços e configurações disponíveis, salvo substituições específicas realizadas pelo ambiente de teste.

Nesta gravação, não foi configurada uma substituição do banco de dados.

Consequentemente:

```text
Teste de integração
        |
        v
API hospedada pela factory
        |
        v
Serviços de persistência registrados
        |
        v
Banco de desenvolvimento
        |
        v
Dados de teste permanecem armazenados
```

O usuário gerado pelo Bogus passa a integrar a tabela real de usuários daquele ambiente.

O teste estar verde não torna sua execução segura nem garante isolamento.

## 22. Por que a falta de isolamento é um problema?

Uma suíte automatizada deve poder ser repetida sem modificar indevidamente ambientes utilizados para outras finalidades.

Se o teste de cadastro persiste dados em um banco compartilhado, podem surgir:

- Acúmulo de registros fictícios.
- Interferência entre testes ou entre desenvolvedores.
- Falhas por duplicidade decorrentes de execuções anteriores.
- Resultados dependentes da ordem de execução.
- Risco de escrita em um ambiente incorreto quando executado em CI/CD.
- Dificuldade para reproduzir o estado inicial.

O professor utiliza a hipótese de execução em um pipeline na nuvem para ilustrar o risco de uma configuração inadequada apontar para produção.

**Precisão:** um pipeline não aponta automaticamente para o banco de produção. Isso depende das configurações, variáveis, segredos, infraestrutura e permissões adotados. A possibilidade precisa ser prevenida, não presumida como comportamento inevitável.

O banco que recebeu o registro na aula foi o de desenvolvimento; a gravação não demonstra qualquer escrita em produção.

## 23. Banco real versus banco de testes: uma correção importante

O professor afirma que bancos reais não devem ser utilizados em testes de integração e anuncia a utilização de um banco em memória.

O problema concreto observado é o uso de um banco não isolado, e não a existência de um mecanismo real de banco de dados.

**Complemento baseado na documentação oficial do EF Core:**

| Estratégia | Características |
|---|---|
| Banco de desenvolvimento compartilhado | Pode sofrer alterações indevidas e interferências |
| Banco de produção | Não deve receber dados artificiais nem operações destrutivas de uma suíte automatizada |
| MySQL dedicado e descartável para testes | Permite verificar consultas, transações e semântica do mesmo provedor |
| SQLite em memória | Banco relacional leve, com diferenças em relação ao MySQL |
| EF Core InMemory | Provedor não relacional; não reproduz fielmente SQL e transações do banco real |
| Repositórios simulados | Úteis para controlar dependências, mas não validam o comportamento real do banco |

Testes de integração com um banco real dedicado, inclusive em contêiner temporário, são uma estratégia válida e frequentemente importante para avaliar a persistência.

O EF Core desaconselha utilizar seu provedor InMemory como substituto fiel de um banco relacional em testes. SQLite em memória também não garante equivalência com MySQL.

A escolha deve considerar o comportamento que se deseja verificar, o custo de infraestrutura e a capacidade de isolar os cenários.

O professor ainda não configura nenhum desses mecanismos. A próxima aula deverá introduzir a solução em memória escolhida para o curso.

## 24. O que ainda não foi comprovado?

O primeiro teste possui uma única assertion automatizada: o status HTTP.

| Comportamento | Evidência nesta aula |
|---|---|
| Endpoint recebeu a requisição | Breakpoint observado pelo professor |
| Caso de uso foi executado | Depuração relatada |
| Resposta foi 201 Created | Assertion aprovada |
| Usuário apareceu no banco de desenvolvimento | Consulta manual no Workbench |
| Nome e token retornados estão corretos | Ainda não verificado por assertion de conteúdo |
| Usuário persistido corresponde integralmente ao request | Ainda não verificado automaticamente |
| Senha está corretamente protegida no banco | Sem assertion específica nesta aula |
| Banco está isolado entre execuções | Não; problema identificado |
| Cenários de erro HTTP foram exercitados | Pendentes |

A inspeção manual do banco fornece evidência adicional sobre uma execução, mas não substitui uma assertion automatizada que faça parte da suíte.

O fato de o cadastro retornar 201 não garante por si só a correção de todos os campos da resposta ou de todos os efeitos persistidos.

## 25. Complementos: evoluindo o teste com segurança

Os exemplos a seguir não foram implementados na gravação.

### Leitura do corpo da resposta

Após garantir que o teste utiliza um ambiente de persistência seguro, uma possível evolução é desserializar o conteúdo:

```csharp
var body = await result.Content
    .ReadFromJsonAsync<ResponseRegisteredUserJson>();

body.Should().NotBeNull();
body!.Name.Should().Be(request.Name);
body.Token.Should().NotBeNullOrWhiteSpace();
```

Esse exemplo pressupõe a referência ao DTO correto, o contrato JSON correspondente e uma resposta válida. Não verifica a assinatura ou os claims do token.

O curso ainda não demonstra essas assertions nesta aula.

### Descarte de recursos

HttpResponseMessage implementa IDisposable. Quando apropriado, pode-se limitar seu ciclo de vida:

```csharp
using var result = await _httpClient
    .PostAsJsonAsync(METHOD, request);
```

O ciclo de vida do HttpClient e da factory precisa considerar as fixtures e a infraestrutura que os criou.

### Ambiente de testes e configuração explícita

Uma suíte HTTP que grava dados precisa identificar claramente:

- Qual ambiente de execução utiliza.
- Qual string de conexão está efetivamente ativa.
- Qual banco ou provedor foi registrado.
- Como o estado será inicializado e limpo.
- Como são evitadas conexões indevidas com produção.

A próxima aula abordará a configuração em memória. Nenhuma substituição de DbContext ou implementação de WebApplicationFactory customizada foi acrescentada ao código principal deste resumo.

## 26. Exercícios de revisão

1. Qual a diferença entre chamar Execute diretamente e enviar um POST ao endpoint?
2. Para que serve HttpClient?
3. Qual a diferença entre PostAsync e PostAsJsonAsync?
4. O que representam requestUri e value?
5. Por que não fixar a porta observada no Swagger?
6. Qual é a finalidade de WebApplicationFactory.CreateClient()?
7. Como o xUnit disponibiliza a factory à classe de testes?
8. O que representa BaseAddress?
9. Qual a diferença entre api/user e /api/user quando a base possui um caminho?
10. O prefixo api pertence obrigatoriamente ao endereço base? Justifique.
11. Qual a vantagem de armazenar a rota em uma constante?
12. Qual é o tipo de retorno de PostAsJsonAsync antes e depois de await?
13. Qual a diferença entre HttpResponseMessage e o DTO retornado pelo caso de uso?
14. Por que HttpStatusCode.Created é mais adequado para a assertion do que uma constante int?
15. Qual a diferença entre verificar exatamente 201 e verificar IsSuccessStatusCode?
16. Por que o usuário gerado pelo teste foi gravado no banco de desenvolvimento?
17. Um teste verde é necessariamente um teste seguro e isolado?
18. É incorreto utilizar um banco relacional real dedicado exclusivamente a testes? Explique.
19. Quais limitações possui o provedor EF Core InMemory?
20. Quais partes da resposta ainda não são verificadas automaticamente na aula?

## 27. Resumo e mapa mental

```text
Primeiro teste de integração HTTP
  |
  +-- RegisterUserTest
  |     +-- IClassFixture<WebApplicationFactory<Program>>
  |     +-- construtor recebe factory
  |     +-- CreateClient() -> HttpClient
  |     +-- campo readonly
  |     +-- constante da rota api/user
  |
  +-- Success()
  |     +-- Arrange: RequestRegisterUserJsonBuilder
  |     +-- Act: await PostAsJsonAsync(rota, request)
  |     +-- Assert: HttpStatusCode.Created
  |
  +-- HttpClient
  |     +-- BaseAddress
  |     +-- resolução de URI relativa
  |     +-- serialização JSON
  |     +-- HttpResponseMessage
  |
  +-- Execução relatada
  |     +-- controller
  |     +-- use case
  |     +-- validator e serviços
  |     +-- repository e commit
  |     +-- HTTP 201 -> teste verde
  |
  +-- Problema
  |     +-- persistência no banco de desenvolvimento
  |     +-- ausência de isolamento demonstrado
  |
  +-- Próxima aula
        +-- configurar banco em memória
        +-- repetir o teste em ambiente adequado
```

A aula conclui a primeira implementação funcional do teste de integração HTTP de cadastro. O HttpClient fornecido pela WebApplicationFactory permite realizar a operação sem depender da porta utilizada na execução manual da API.

A assertion verifica exatamente HTTP 201 Created. Durante a depuração e a inspeção manual do MySQL, o professor confirma que a aplicação executou o fluxo de persistência.

O resultado revela uma limitação decisiva da configuração atual: a hospedagem de teste não isola automaticamente o banco de dados. Antes de ampliar a suíte, será necessário preparar a infraestrutura de persistência apropriada.

## Referências e continuidade

- [Aula 19 — Status Code](19_StatusCode.md)
- [Aula 160 — Persistência e Unit of Work](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md)
- [Aula 171 — Builders de request e Bogus](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md)
- [Aula 176 — Teste unitário de sucesso do cadastro](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md)
- [Aula 181 — Infraestrutura dos testes de integração](181_Testes_de_Integracao_WebAPI_xUnit_IClassFixture_WebApplicationFactory_Program_Partial.md)
- [Microsoft Learn — Testes de integração no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests) (verificação complementar)
- [Microsoft Learn — HttpClient.BaseAddress](https://learn.microsoft.com/pt-br/dotnet/api/system.net.http.httpclient.baseaddress) (verificação complementar)
- [Microsoft Learn — HttpClientJsonExtensions.PostAsJsonAsync](https://learn.microsoft.com/en-us/dotnet/api/system.net.http.json.httpclientjsonextensions.postasjsonasync) (verificação complementar)
- [Microsoft Learn — Escolhendo uma estratégia de testes do EF Core](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) (verificação complementar)
- [Microsoft Learn — Testes com o sistema de banco de dados real](https://learn.microsoft.com/pt-br/ef/core/testing/testing-with-the-database) (verificação complementar)
