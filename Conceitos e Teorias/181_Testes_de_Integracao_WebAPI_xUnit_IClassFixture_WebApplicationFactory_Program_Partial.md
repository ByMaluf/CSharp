# Aula 181 — Introdução aos testes de integração da Web API: xUnit, IClassFixture, WebApplicationFactory e Program parcial

> **Objetivo:** compreender a diferença entre testar uma unidade isolada e testar componentes integrados da aplicação, criar o projeto WebAPI.Test e preparar a infraestrutura necessária para executar requisições HTTP contra a API hospedada em um ambiente de teste.
>
> **Pré-requisitos:** [Aula 75 — Primeiro teste unitário com xUnit](75_Primeiro_teste_unitario_xUnit_Fact_AAA_Assert_True_e_debug.md), [Aula 176 — Teste de sucesso do cadastro](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md), [Aula 178 — Teste de e-mail duplicado](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md) e [Aula 180 — Conclusão dos testes de login](180_Testes_Unitarios_DoLoginUseCase_PasswordEncryptorBuilder_Verify_Moq_Parametros_Opcionais_Cenarios.md).
>
> **Fonte:** transcrição de aproximadamente 13 minutos, 449 linhas, lida diretamente do arquivo TXT fornecido. O professor introduz testes de integração HTTP, cria um projeto xUnit chamado WebAPI.Test, instala FluentAssertions e Microsoft.AspNetCore.Mvc.Testing, adiciona referências de projeto, organiza a classe RegisterUserTest e declara public partial class Program no projeto CashFlow.API.
>
> **Fidelidade:** as expressões transcritas como IClassFeature e TFeature são normalizadas para IClassFixture<TFixture>, nomes da API do xUnit. A classe WebApplicationFactory é apresentada como um ambiente/servidor de testes pelo professor; a distinção entre fábrica, host e TestServer é esclarecida separadamente. A referência oral ao body da requisição no contexto de assertions da resposta é interpretada como corpo da resposta HTTP. Os namespaces, a grafia das pastas e fragmentos de código são reconstruções. A aula não cria o HttpClient, não envia uma requisição, não define a estratégia de banco de dados dos testes e não demonstra a aprovação de um teste de integração completo. Exemplos antecipatórios estão identificados; nenhum código foi compilado independentemente.

## 1. Transição dos testes unitários para os testes de integração

Nas aulas anteriores, o projeto CashFlow implementou testes para diferentes unidades:

- RegisterUserValidator e PasswordValidator, verificando regras de validação.
- RegisterUserUseCase, verificando o fluxo de cadastro.
- DoLoginUseCase, verificando os caminhos de autenticação.

Os testes de casos de uso utilizaram dependências simuladas por Moq para controlar a consulta ao repositório, o serviço de senha e o gerador de tokens.

O objetivo era verificar o comportamento da unidade testada sem depender da execução real de toda a aplicação.

A pergunta que motiva a nova etapa é diferente:

> Como as partes da aplicação se comportam quando trabalham juntas?

Um validador pode estar correto isoladamente, o caso de uso pode passar em todos os seus testes, e ainda assim a API pode falhar ao receber uma requisição por problemas de configuração, registro de dependências, roteamento, serialização ou integração entre serviços.

Os testes de integração procuram identificar falhas que aparecem justamente na colaboração entre componentes.

## 2. Teste unitário versus teste de integração

| Aspecto | Teste unitário | Teste de integração HTTP proposto |
|---|---|---|
| Unidade observada | Uma regra, classe ou comportamento isolado | Colaboração entre componentes da API |
| Entrada | Chamada direta a um método | Requisição HTTP |
| Execução da API | Não é necessária nos testes anteriores | Aplicação hospedada em um ambiente de teste |
| Injeção de dependência | Composição manual com mocks nos exemplos anteriores | Host da aplicação e configuração de serviços |
| Resultado | Valor retornado, exceção ou interação | Resposta HTTP, status e corpo |
| Infraestrutura | Normalmente substituída conforme o escopo | Pode ser real ou substituída de forma controlada |
| Exemplo no CashFlow | RegisterUserUseCaseTest.Success | Futuro RegisterUserTest.Success |

Não se deve concluir que todo teste unitário precisa utilizar mocks, nem que todo teste de integração precisa obrigatoriamente utilizar um banco de produção.

A classificação depende do escopo da verificação.

O teste HTTP planejado pelo professor procura exercitar a API desde a entrada no endpoint até a colaboração com o caso de uso, o validador e o repositório.

**Complemento:** testes de integração podem abranger apenas dois componentes ou um conjunto maior de serviços. A estratégia HTTP escolhida no curso é uma forma de integração de escopo mais amplo; não é a única definição possível desse tipo de teste.

## 3. Como os componentes trabalham juntos?

A arquitetura estudada nas aulas anteriores separa responsabilidades entre a camada de apresentação, a aplicação, o domínio e a infraestrutura.

Para uma operação de cadastro, o fluxo conceitual é:

```text
Cliente HTTP de teste
        |
        v
Pipeline do ASP.NET Core
        |
        v
Controller / endpoint
        |
        v
RegisterUserUseCase
        |
        +-- Validador
        +-- Serviços de aplicação
        +-- Repositórios
        +-- Unidade de trabalho
        |
        v
Resposta do caso de uso
        |
        v
Resposta HTTP
        |
        v
Assertions do teste
```

O professor descreve esse percurso como a integração entre endpoint, controller, use case, validator e repositório.

A representação não implica que todos os serviços externos já tenham sido configurados para os testes. A escolha das dependências efetivas e do ambiente de persistência ainda será necessária.

Em um teste unitário anterior, chamávamos Execute diretamente:

```csharp
var result = await useCase.Execute(request);
```

No teste de integração HTTP, a entrada deverá ocorrer pela interface HTTP da aplicação, permitindo observar também o comportamento da camada de apresentação.

## 4. A analogia com Postman e Swagger

O professor explica que a função de teste agirá de maneira semelhante ao uso manual de Postman ou Swagger.

Ao testar manualmente uma API, o desenvolvedor normalmente:

1. Escolhe um endpoint e o método HTTP.
2. Prepara o corpo, os parâmetros e os headers necessários.
3. Envia a requisição.
4. Inspeciona a resposta e o status HTTP.
5. Compara o resultado com o comportamento esperado.

O teste de integração automatiza esse processo.

```text
Teste automatizado
    -> envia requisição HTTP
    -> API processa a operação
    -> recebe resposta HTTP
    -> executa assertions
```

A diferença é que as expectativas deixam de depender da inspeção visual manual: passam a ser expressas em código, permitindo repetir o cenário durante o desenvolvimento e em pipelines de CI.

**Precisão:** não é necessário instalar ou executar Postman ou Swagger para utilizar WebApplicationFactory. A analogia se refere ao papel do teste como cliente HTTP.

## 5. O que pode ser verificado em uma resposta HTTP?

O professor menciona a possibilidade de verificar códigos de status e as propriedades do corpo da resposta.

| Status HTTP | Significado geral |
|---|---|
| 200 OK | Requisição bem-sucedida |
| 201 Created | Recurso criado |
| 400 Bad Request | Requisição considerada inválida |
| 404 Not Found | Recurso solicitado não encontrado |

Esses códigos são exemplos citados na aula, não resultados de requisições efetivamente executadas.

A resposta esperada depende do contrato de cada endpoint.

No cadastro de usuários, as aulas anteriores estabeleceram como resultados principais uma resposta de criação bem-sucedida ou uma resposta de erro de validação.

Além do status, um teste pode verificar:

- Se o corpo contém as propriedades esperadas.
- Se os valores correspondem ao cenário preparado.
- Se uma falha de validação resulta no formato de erro contratado.
- Se a resposta pode ser desserializada para o tipo esperado.

**Distinção:** o corpo da requisição contém dados enviados à API. O corpo da resposta contém dados devolvidos pela API. Quando o professor menciona verificar as propriedades retornadas, trata-se do corpo da resposta.

## 6. Criando o projeto WebAPI.Test

O professor utiliza o mesmo template de projeto de testes xUnit adotado para os validadores e casos de uso.

No Visual Studio:

1. Clicar com o botão direito sobre a pasta de solução destinada aos testes.
2. Selecionar a opção para adicionar um novo projeto.
3. Escolher o template xUnit Test Project.
4. Nomear o projeto WebAPI.Test.
5. Conferir a localização na estrutura de testes do CashFlow.
6. Criar o projeto.
7. Remover a classe de exemplo gerada pelo template.

A criação do projeto utiliza o framework de testes que já conhecemos.

A diferença não está no template, mas nas dependências, no modo de hospedar a aplicação e no tipo de operação que o teste executará.

**Complemento:** o projeto de testes é uma unidade de compilação separada da API. Isso permite manter bibliotecas e utilitários específicos de testes fora das dependências diretas da aplicação de produção.

A transcrição não informa a versão do .NET, do xUnit ou dos pacotes instalados nesta etapa.

## 7. Instalando FluentAssertions

O professor abre Manage NuGet Packages no projeto WebAPI.Test e instala FluentAssertions pela aba Browse.

O pacote será utilizado para escrever as assertions do teste de integração, assim como nos testes unitários.

Exemplo conceitual de uma futura verificação:

```csharp
response.StatusCode.Should().Be(HttpStatusCode.Created);
```

O trecho acima é uma antecipação didática. A aula ainda não cria a variável response nem envia a requisição HTTP.

O professor também utiliza a aba de atualizações do gerenciador de pacotes para atualizar dependências do projeto e aceita os termos de licença exibidos.

**Complemento:** em um projeto real, deve-se conferir a compatibilidade de versões, o target framework e as condições de licenciamento aplicáveis antes de atualizar pacotes. A atualização para a versão mais recente não é um requisito para escrever testes de integração.

## 8. Adicionando referências entre projetos

O professor adiciona duas referências ao projeto WebAPI.Test:

| Referência | Finalidade |
|---|---|
| CashFlow.API | Permitir identificar e hospedar a aplicação que será testada |
| CommonTestUtilities | Reutilizar builders e dados preparados para os testes |

A operação é realizada no Visual Studio por Dependencies > Add Project Reference, ou opção equivalente na interface utilizada.

A direção da dependência é importante:

```text
WebAPI.Test
    |
    +--> CashFlow.API
    |
    +--> CommonTestUtilities
```

O projeto de testes depende da aplicação. A aplicação não precisa depender do projeto de testes.

Essa separação evita que classes auxiliares e referências de testes se tornem parte desnecessária do código de produção.

### Project Reference versus pacote NuGet

São mecanismos relacionados, mas distintos.

| Mecanismo | O que referencia |
|---|---|
| ProjectReference | Outro projeto da solução ou um projeto acessível por caminho |
| PackageReference | Pacote distribuído por uma fonte NuGet |
| using | Namespace que facilita referenciar nomes de tipos no código |

Exemplo ilustrativo de referências no arquivo .csproj:

```xml
<ItemGroup>
  <ProjectReference Include="CAMINHO_PARA_API.csproj" />
  <ProjectReference Include="CAMINHO_PARA_UTILITARIOS.csproj" />
</ItemGroup>
```

Os caminhos são placeholders, pois a estrutura física completa da solução não é exibida na transcrição.

Adicionar using não substitui a instalação de um pacote nem a referência a um projeto.

## 9. Organização dos testes por funcionalidade

O professor cria a pasta Users e, dentro dela, a subpasta Register.

A classe de testes recebe o nome RegisterUserTest.

Estrutura lógica ao final da preparação:

```text
CashFlow/
  tests/
    CommonTestUtilities/
    Validators.Test/
    UseCases.Test/
    WebAPI.Test/
      Users/
        Register/
          RegisterUserTest.cs
```

Os nomes dos demais projetos e da pasta física de testes são representados de maneira ilustrativa, seguindo os materiais anteriores.

A estrutura Users/Register permite acrescentar futuramente outras operações de usuário, como atualização de dados, alteração de senha e exclusão.

Essa organização é uma convenção de projeto. O xUnit não exige que os testes estejam nessas pastas.

O professor também altera a classe criada de internal para public, remove importações não utilizadas e atualiza o namespace após mover o arquivo para a pasta Register.

## 10. Preparando a classe e o primeiro Fact

A classe inicialmente contém a estrutura de um teste assíncrono de sucesso.

Reconstrução do esqueleto:

```csharp
using Xunit;

public class RegisterUserTest
{
    [Fact]
    public async Task Success()
    {
        // Implementação da requisição e das assertions
        // será desenvolvida na próxima aula.
    }
}
```

Fact identifica um método de teste sem parametrização externa.

Task permite ao executor acompanhar a operação assíncrona, necessária quando o método realiza chamadas HTTP com await.

**Atenção:** o corpo acima é propositalmente incompleto. Um método async sem await pode gerar aviso de compilação. Se um teste vazio for executado, pode passar sem verificar comportamento algum. A presença de Fact não garante que exista um teste significativo.

O professor mantém a estratégia conhecida: começar pelo caminho feliz e posteriormente implementar os cenários de erro.

A aula encerra antes de escrever o corpo funcional de Success.

## 11. Por que é necessário hospedar a API?

Nos testes unitários dos casos de uso, CreateUseCase instanciava manualmente a unidade testada e suas dependências.

Para o novo cenário, não basta criar apenas RegisterUserUseCase. O objetivo inclui o comportamento HTTP da aplicação.

É necessário preparar um ambiente capaz de inicializar o host do ASP.NET Core, carregar as configurações, disponibilizar os serviços e executar o pipeline que processa as requisições.

Ao executar a API normalmente pelo Visual Studio, o processo da aplicação é iniciado com um host e um servidor HTTP apropriado à configuração utilizada.

Nos testes, o ASP.NET Core oferece infraestrutura específica para preparar uma aplicação hospedada sem exigir que o desenvolvedor inicie manualmente um processo separado antes de executar cada teste.

A classe apresentada pelo professor é WebApplicationFactory<TEntryPoint>.

## 12. IClassFixture<TFixture>: o que é uma fixture?

A transcrição refere-se a IClassFeature, mas o identificador utilizado no xUnit é IClassFixture<TFixture>.

Uma fixture representa um recurso ou contexto compartilhado que precisa ser preparado para os testes.

Exemplos conceituais:

- Uma fábrica de aplicação hospedada.
- Um recurso de teste com configuração inicial.
- Um contexto compartilhado cuja criação possui custo maior que a de uma variável local.

No xUnit, IClassFixture<TFixture> informa ao framework que a classe de testes utiliza uma fixture do tipo especificado.

```csharp
public class RegisterUserTest
    : IClassFixture<WebApplicationFactory<Program>>
{
    // Métodos de teste.
}
```

IClassFixture é uma interface genérica marcadora para o mecanismo de fixtures do xUnit.

**Correção importante:** não é um marcador universal de teste de integração. Ela não transforma automaticamente um teste unitário em teste de integração. Também não é uma instrução geral para o .NET iniciar uma API.

A finalidade específica é permitir que o xUnit gerencie uma instância de fixture associada à classe de testes.

Um teste pode utilizar fixtures sem realizar integração HTTP, e um teste de integração pode ser escrito sem usar IClassFixture.

## 13. Ciclo de vida da fixture

**Aprofundamento conceitual.**

O xUnit cria uma instância da fixture para a classe de testes e a disponibiliza aos métodos daquela classe, geralmente por injeção via construtor da classe de teste.

```text
Classe RegisterUserTest
    |
    +-- Fixture compartilhada
    |      WebApplicationFactory<Program>
    |
    +-- Success()
    |
    +-- Futuro teste de erro
    |
    +-- Outros testes da classe
```

A classe de teste normalmente possui uma nova instância por teste; a fixture de classe pode ser compartilhada entre essas instâncias.

Quando os testes da classe terminam, o xUnit realiza o descarte da fixture de acordo com os mecanismos de ciclo de vida suportados pela versão utilizada.

Essa distinção evita dois erros comuns:

- Imaginar que IClassFixture cria uma nova fábrica necessariamente para cada método.
- Imaginar que a classe de testes e a fixture possuem sempre o mesmo tempo de vida.

Compartilhar infraestrutura pode reduzir o custo de inicialização, mas exige cuidado com estado mutável, persistência e isolamento dos cenários.

A aula não implementa ainda a injeção da factory no construtor. Esse exemplo aparecerá apenas como antecipação mais adiante.

## 14. Instalando Microsoft.AspNetCore.Mvc.Testing

WebApplicationFactory não estava disponível no projeto recém-criado.

O professor utiliza a ação de procurar e instalar o pacote sugerido pelo Visual Studio, correspondente a:

```text
Microsoft.AspNetCore.Mvc.Testing
```

Depois, verifica sua presença na aba de pacotes instalados.

O namespace necessário para utilizar a classe é:

```csharp
using Microsoft.AspNetCore.Mvc.Testing;
```

O pacote fornece infraestrutura para testes de integração de aplicações ASP.NET Core, incluindo WebApplicationFactory<TEntryPoint>.

**Complemento:** a versão do pacote deve ser compatível com o target framework e a versão do ASP.NET Core da aplicação. Como a transcrição não informa a versão instalada, este material não fixa um número de versão arbitrário.

## 15. WebApplicationFactory<TEntryPoint>: fábrica, host e servidor de teste

O professor utiliza a analogia de um servidor preparado para executar uma aplicação.

A interpretação técnica é que WebApplicationFactory<TEntryPoint> é uma fábrica que auxilia a inicialização e a hospedagem da aplicação testada e permite obter clientes HTTP para interagir com ela.

```csharp
WebApplicationFactory<Program>
```

A fábrica utiliza a aplicação identificada pelo tipo TEntryPoint e pode disponibilizar um ambiente de teste com o pipeline HTTP do ASP.NET Core.

Na configuração convencional com TestServer:

```text
WebApplicationFactory<Program>
        |
        +-- prepara o host da aplicação
        |
        +-- disponibiliza TestServer
        |
        +-- permite criar HttpClient
                       |
                       v
             Pipeline HTTP da API
```

| Componente | Responsabilidade |
|---|---|
| WebApplicationFactory | Configurar e criar a infraestrutura para hospedar a aplicação |
| Host | Gerenciar inicialização, serviços, configuração e ciclo de vida |
| TestServer | Processar requisições de teste em memória na configuração convencional |
| HttpClient | Enviar requisições e receber respostas HTTP |

**Precisão:** WebApplicationFactory não é, por si só, o servidor HTTP. É a fábrica que facilita o gerenciamento da aplicação hospedada e a criação de clientes para testes.

No uso convencional com TestServer, não é necessário abrir uma porta TCP real nem iniciar a API manualmente com F5. A comunicação pode ocorrer em memória, passando pelo pipeline HTTP da aplicação.

A inicialização do host também não precisa acontecer simplesmente ao declarar o tipo da fixture; normalmente é acionada quando se acessa a infraestrutura da factory, como ao criar um cliente.

A versão e as opções de hospedagem podem permitir estratégias diferentes. A aula não configura um servidor alternativo.

## 16. Entendendo os tipos genéricos aninhados

A declaração principal possui dois tipos genéricos:

```csharp
IClassFixture<WebApplicationFactory<Program>>
```

Podemos lê-la de dentro para fora.

1. Program identifica a aplicação.
2. WebApplicationFactory<Program> representa a fábrica para hospedar essa aplicação.
3. IClassFixture<WebApplicationFactory<Program>> declara ao xUnit qual fixture será utilizada pela classe.

```text
IClassFixture<
    WebApplicationFactory<
        Program
    >
>
```

Os parâmetros genéricos possuem responsabilidades distintas.

| Parâmetro | Finalidade |
|---|---|
| TEntryPoint | Identificar o assembly da aplicação a ser testada |
| TFixture | Identificar o tipo de fixture gerenciado pelo xUnit |

O professor explica que fornecer apenas WebApplicationFactory, sem o argumento genérico, não resolve qual aplicação deverá ser hospedada.

**Complemento:** tecnicamente, TEntryPoint é um tipo que identifica a assembly da aplicação e normalmente é a classe Program ou Startup. Não é necessário passar o caminho textual de Program.cs, uma URL da API ou uma instância criada manualmente de Program.

## 17. Program.cs e o ponto de entrada da aplicação

Na API do curso, Program.cs contém o código de inicialização da aplicação.

Em um projeto ASP.NET Core com top-level statements, é comum encontrar uma estrutura semelhante a:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Registro de serviços da aplicação.

var app = builder.Build();

// Configuração do pipeline HTTP.

app.Run();
```

Esse fragmento é ilustrativo e não representa a implementação integral de CashFlow.API.

O código de inicialização prepara o host, registra os serviços, configura o pipeline e inicia a aplicação.

O professor procura uma forma de referenciar Program a partir do projeto WebAPI.Test.

O problema é que, quando o arquivo utiliza top-level statements, não aparece necessariamente uma declaração pública explícita da classe Program.

## 18. Top-level statements: por que não vemos Main?

**Aprofundamento conceitual.**

A linguagem C# permite declarar instruções no nível superior de um arquivo, sem escrever explicitamente uma classe com o método Main.

Por exemplo:

```csharp
Console.WriteLine("Olá");
```

O compilador produz a infraestrutura necessária para o ponto de entrada do programa.

Para fins de compreensão, podemos comparar com uma forma tradicional:

```csharp
public class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Olá");
    }
}
```

A comparação é conceitual: o código exato gerado pelo compilador para top-level statements pode variar conforme as instruções utilizadas, como await ou retorno de valor.

No caso usual, o compilador sintetiza um tipo Program que pode ser complementado por uma declaração partial.

Esse tipo normalmente não é público por padrão. Portanto, outro projeto pode não conseguir utilizá-lo diretamente como argumento genérico da factory.

A referência de projeto para CashFlow.API é necessária, mas não remove as restrições de acessibilidade dos tipos.

## 19. Expondo Program com public partial class

A solução demonstrada pelo professor é adicionar a seguinte declaração ao final de Program.cs no projeto CashFlow.API:

```csharp
public partial class Program
{
}
```

Essa declaração não deve ser colocada dentro de WebAPI.Test, pois o tipo precisa identificar a aplicação que será hospedada.

Exemplo esquemático da posição da declaração:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Configuração dos serviços existentes.

var app = builder.Build();

// Configuração do pipeline existente.

app.Run();

public partial class Program
{
}
```

O fragmento não é uma solicitação para substituir o Program.cs existente. A modificação ensinada consiste apenas em acrescentar a declaração parcial ao final do arquivo da API.

### O significado de cada elemento

| Elemento | Significado |
|---|---|
| public | Permite referenciar o tipo a partir de outros assemblies, respeitadas as demais regras de acesso |
| partial | Permite que diferentes declarações componham um mesmo tipo |
| class | Declara uma classe |
| Program | Nome do tipo associado ao ponto de entrada gerado |

A declaração vazia funciona porque o objetivo não é adicionar novos métodos, mas complementar o tipo Program sintetizado pelo compilador e torná-lo acessível ao projeto de testes.

**Importante:** não se cria uma segunda aplicação nem se adiciona outro método Main. Também não é necessário mover o código de inicialização existente para dentro dessa classe.

## 20. Entendendo partial classes

**Complemento didático.**

O modificador partial permite dividir a declaração de um tipo em partes que o compilador reúne durante a compilação.

Exemplo independente:

```csharp
// Arquivo Customer.Properties.cs
public partial class Customer
{
    public string Name { get; set; } = string.Empty;
}
```

```csharp
// Arquivo Customer.Methods.cs
public partial class Customer
{
    public string Describe()
    {
        return Name;
    }
}
```

O compilador reúne essas partes em uma única classe Customer.

Não existem duas instâncias automaticamente relacionadas nem dois tipos diferentes com o mesmo nome.

As declarações precisam pertencer ao mesmo tipo, com nome, namespace e parâmetros genéricos compatíveis, dentro da compilação apropriada.

No caso do Program da API, a parte explícita:

```csharp
public partial class Program { }
```

complementa o tipo associado aos top-level statements.

A acessibilidade public permite que WebAPI.Test utilize o tipo na declaração WebApplicationFactory<Program>.

**Distinção:** partial não é herança. Não existe uma classe base e uma classe derivada nesse exemplo; são partes de uma mesma definição.

## 21. Consolidação da preparação da aula

Ao final da gravação, a classe de testes pode ser representada pelo seguinte esqueleto:

```csharp
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

// Namespace correspondente ao projeto e à pasta Users/Register.

public class RegisterUserTest
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Success()
    {
        // O conteúdo do teste será implementado
        // na próxima aula.
    }
}
```

E no projeto CashFlow.API, ao final de Program.cs:

```csharp
public partial class Program
{
}
```

O professor confirma que consegue navegar da referência Program no projeto de testes até a declaração no projeto da API.

Isso indica que a referência ao tipo foi resolvida no ambiente demonstrado.

Contudo, não há demonstração de criação de cliente HTTP, inicialização efetiva do host para uma requisição ou verificação de uma resposta.

## 22. O que precisará acontecer na próxima etapa?

A próxima aula começará a escrever o teste de sucesso.

**Antecipação didática, não implementada na gravação:** uma forma usual de acessar a fixture gerenciada pelo xUnit é recebê-la no construtor da classe de teste.

```csharp
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public class RegisterUserTest
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public RegisterUserTest(
        WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }
}
```

Nesse exemplo:

- O xUnit fornece a fixture ao construtor.
- CreateClient obtém um cliente HTTP conectado à infraestrutura hospedada.
- O teste poderá utilizar o cliente para enviar requisições.

A aula atual ainda não apresenta esse código. Ele serve apenas para explicar a finalidade prática das classes que acabaram de ser configuradas.

A forma definitiva de construção do cliente, os endpoints, a configuração de headers e o conteúdo das assertions deverão ser acompanhados nas próximas aulas.

## 23. Banco de dados e isolamento dos testes de integração

**Complemento importante de arquitetura de testes.**

A aplicação hospedada pode utilizar os serviços e as configurações definidos no projeto de produção, salvo substituições ou configurações específicas de teste.

WebApplicationFactory não cria automaticamente um banco separado, não transforma todos os repositórios em mocks e não garante que operações de persistência sejam revertidas ao final de cada teste.

Antes de executar requisições que criem, alterem ou removam dados, é necessário conhecer o ambiente de persistência efetivamente utilizado.

Estratégias possíveis, conforme os objetivos dos testes:

| Estratégia | Consideração |
|---|---|
| Banco relacional dedicado aos testes | Aproxima a integração do comportamento real do banco, mas exige isolamento e limpeza |
| Banco temporário ou descartável | Ajuda a evitar interferência entre execuções |
| Substituição controlada do provedor | Simplifica alguns cenários, mas pode não reproduzir as semânticas do banco de produção |
| Repositórios simulados | Permite testar o pipeline HTTP e a composição com dependências controladas, sem validar SQL real |

Não se deve executar testes de escrita contra um banco de produção ou um ambiente compartilhado sem uma estratégia segura e explícita.

O curso ainda não apresenta sua escolha de banco, configuração de ambiente, dados iniciais ou limpeza de estado. Portanto, este resumo não atribui nenhuma dessas estratégias ao professor.

Também é importante distinguir um teste de integração HTTP hospedado em memória de um teste end-to-end que percorre uma implantação real, com rede e infraestrutura externas. O escopo varia conforme os componentes efetivamente envolvidos.

## 24. O que foi concluído e o que está pendente?

| Etapa | Situação na aula |
|---|---|
| Introdução ao conceito de testes de integração | Concluída |
| Criação do projeto xUnit WebAPI.Test | Concluída |
| Instalação de FluentAssertions | Concluída |
| Referências a CashFlow.API e CommonTestUtilities | Concluídas |
| Organização Users/Register/RegisterUserTest | Concluída |
| Esqueleto do Fact Success | Preparado |
| Instalação de Microsoft.AspNetCore.Mvc.Testing | Concluída |
| Declaração IClassFixture<WebApplicationFactory<Program>> | Preparada |
| Exposição de Program por public partial class | Concluída |
| Criação do cliente HTTP | Pendente |
| Estratégia de persistência e isolamento | Não apresentada |
| Envio da primeira requisição HTTP | Pendente |
| Assertions de status e corpo da resposta | Pendentes |
| Execução aprovada de um teste funcional de integração | Não demonstrada |

A gravação estabelece a base estrutural da próxima etapa. Não equivale à conclusão do primeiro teste de integração.

## 25. Exercícios de revisão

1. Qual a diferença de escopo entre teste unitário e teste de integração?
2. Por que testes unitários aprovados não garantem que a API inteira funcione?
3. Qual é a semelhança entre um teste de integração HTTP e uma requisição manual pelo Postman?
4. Quais aspectos da resposta HTTP podem ser verificados?
5. Por que criar um projeto WebAPI.Test separado?
6. Qual a finalidade das referências a CashFlow.API e CommonTestUtilities?
7. Qual é a diferença entre ProjectReference, PackageReference e using?
8. Para que serve o atributo Fact?
9. Por que o método de teste HTTP normalmente retorna Task?
10. O que é uma fixture no xUnit?
11. IClassFixture indica obrigatoriamente que um teste é de integração? Justifique.
12. Qual é a responsabilidade de WebApplicationFactory?
13. Diferencie factory, host, TestServer e HttpClient.
14. Qual é a finalidade do argumento Program em WebApplicationFactory<Program>?
15. Por que Program pode não estar acessível externamente quando a API utiliza top-level statements?
16. Qual a finalidade de public partial class Program?
17. Partial class cria um novo tipo ou complementa uma declaração existente?
18. WebApplicationFactory cria automaticamente um banco de testes isolado?
19. Qual é o próximo passo após a preparação da infraestrutura?

## 26. Resumo e mapa mental

```text
Testes de integração da Web API
  |
  +-- Objetivo
  |     +-- testar colaboração entre componentes
  |     +-- entrada por HTTP
  |     +-- assertions de status e resposta
  |
  +-- WebAPI.Test
  |     +-- projeto xUnit
  |     +-- FluentAssertions
  |     +-- Microsoft.AspNetCore.Mvc.Testing
  |     +-- referências
  |     |     +-- CashFlow.API
  |     |     +-- CommonTestUtilities
  |     |
  |     +-- Users/Register/RegisterUserTest
  |           +-- [Fact] Success()
  |           +-- IClassFixture<...>
  |
  +-- Infraestrutura
  |     +-- WebApplicationFactory<Program>
  |     +-- Program identifica a aplicação
  |     +-- public partial class Program { }
  |
  +-- Próximas etapas
        +-- obter HttpClient
        +-- configurar ambiente de teste
        +-- enviar requisições
        +-- verificar status e corpo
```

A principal mudança de perspectiva é deixar de observar apenas uma unidade isolada e passar a verificar a colaboração dos componentes da aplicação por meio de sua interface HTTP.

O professor prepara um novo projeto de testes e utiliza IClassFixture para integrar a fábrica ao ciclo de vida do xUnit. WebApplicationFactory oferece a infraestrutura de hospedagem necessária e recebe Program como tipo identificador da API.

A declaração pública e parcial de Program resolve a acessibilidade do tipo criado em um projeto com top-level statements.

A próxima aula começará a implementação do primeiro cenário de sucesso. Nesta gravação, a infraestrutura foi preparada, mas nenhuma requisição HTTP de teste foi demonstrada.

## Referências e continuidade

- [Aula 75 — xUnit, Fact e padrão AAA](75_Primeiro_teste_unitario_xUnit_Fact_AAA_Assert_True_e_debug.md)
- [Aula 176 — Teste unitário do cadastro](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md)
- [Aula 178 — Teste de e-mail duplicado](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md)
- [Aula 180 — Conclusão dos testes de login](180_Testes_Unitarios_DoLoginUseCase_PasswordEncryptorBuilder_Verify_Moq_Parametros_Opcionais_Cenarios.md)
- [Microsoft Learn — Testes de integração no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests) (leitura complementar)
- [Microsoft Learn — Top-level statements](https://learn.microsoft.com/pt-br/dotnet/csharp/fundamentals/program-structure/top-level-statements) (leitura complementar)
- [Microsoft Learn — Classes e métodos parciais](https://learn.microsoft.com/pt-br/dotnet/csharp/programming-guide/classes-and-structs/partial-classes-and-methods) (leitura complementar)
- [xUnit — Shared Context](https://xunit.net/docs/shared-context) (leitura complementar)
