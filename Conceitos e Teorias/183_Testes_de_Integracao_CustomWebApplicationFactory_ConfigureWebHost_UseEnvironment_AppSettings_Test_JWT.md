# Aula 183 — Ambiente de testes de integração: CustomWebApplicationFactory, ConfigureWebHost, UseEnvironment e appsettings.Test.json

> **Objetivo:** separar a configuração dos testes de integração da configuração de desenvolvimento, especializar WebApplicationFactory por herança, selecionar um ambiente de execução próprio e preparar as configurações necessárias à geração de JWT, antes de substituir o banco MySQL pelo banco em memória.
>
> **Pré-requisitos:** [Aula 28 — Função do appsettings.json](28_Funcao_do_AppSettings.json.md), [Aula 37 — Modificador protected](37_Modificador_protected.md), [Aula 102 — Connection string e configuração do DbContext](102_Connection_String_dinamica_appsettings_IConfiguration_DbContextOptions_e_UseMySql.md), [Aula 165 — Configuração do JWT](165_Configuracao_JWT_ConfigurationBinder_GetValue_AddScoped_Factory_SigningKey_Expiracao.md), [Aula 181 — Infraestrutura de testes de integração](181_Testes_de_Integracao_WebAPI_xUnit_IClassFixture_WebApplicationFactory_Program_Partial.md) e [Aula 182 — Primeiro teste HTTP e problema de persistência](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 515 linhas, com início da última fala em 13min32s. O professor cria CustomWebApplicationFactory, altera a fixture e o construtor de RegisterUserTest, sobrescreve ConfigureWebHost, seleciona um ambiente de teste, duplica o arquivo de configuração de desenvolvimento, remove a connection string e mantém as configurações JWT com uma chave fictícia de 32 caracteres e expiração de 1000 minutos.
>
> **Fidelidade:** os nomes transcritos como appstudies, AppStories e Epsonis são normalizados para appsettings; IClassFeature é normalizado para IClassFixture. A grafia Test e appsettings.Test.json é adotada como convenção consistente, pois a transcrição oral não distingue maiúsculas de minúsculas. SigningKey e ExpiresMinutes seguem a reconstrução já registrada na aula 165. Os fragmentos não foram compilados independentemente. A aula prepara o ambiente, mas não configura o provedor em memória nem demonstra uma nova execução do teste. As ressalvas sobre precedência de configuração, isolamento, segurança e assinatura JWT são complementos separados, fundamentados na documentação oficial.

## 1. Retomando o problema da aula 182

O primeiro teste de integração do cadastro foi executado com sucesso. O teste enviou uma requisição POST para o endpoint de usuários e verificou que a resposta HTTP era 201 Created.

Entretanto, durante a inspeção do MySQL Workbench, o professor identificou um problema: o usuário fictício gerado pelo Bogus foi persistido no banco de desenvolvimento.

```text
RegisterUserTest.Success()
       |
       v
HttpClient obtido pela WebApplicationFactory
       |
       v
API hospedada para o teste
       |
       v
RegisterUserUseCase
       |
       v
Repositório + Unit of Work
       |
       v
MySQL de desenvolvimento
       |
       v
Dados fictícios persistidos
```

O comportamento funcional do cadastro estava correto para aquela execução, mas o ambiente de testes não estava isolado.

A aprovação de uma assertion HTTP não demonstra, por si só, que a preparação do ambiente foi adequada.

Nesta aula, o professor inicia a solução criando uma configuração de execução própria para testes. A troca do banco será realizada somente na aula seguinte.

## 2. Por que a API utilizou o banco MySQL de desenvolvimento?

O projeto CashFlow utiliza configurações externas para determinar valores necessários à execução.

Entre essas configurações está a connection string que permite ao Entity Framework Core se conectar ao MySQL.

Segundo o professor, essa connection string estava no arquivo:

```text
appsettings.Development.json
```

Como a aplicação hospedada durante o teste utilizou o ambiente Development, ela carregou as configurações correspondentes e os serviços de infraestrutura trabalharam com o banco configurado.

A WebApplicationFactory não substitui automaticamente as dependências de persistência.

**Complemento técnico:** no uso convencional documentado de WebApplicationFactory, quando o ambiente da aplicação testada não é especificado, o ambiente padrão é Development. Isso explica o comportamento observado no curso. Não significa que toda aplicação ASP.NET Core executada de qualquer forma tenha Development como padrão: fora dessa infraestrutura de testes, o ambiente padrão do host é normalmente Production quando não há outra configuração.

## 3. A separação dos ambientes de execução

O professor planeja três ambientes para a aplicação.

| Ambiente | Finalidade no curso | Configuração específica |
|---|---|---|
| Development | Desenvolvimento local, Swagger e testes manuais de funcionalidades | appsettings.Development.json |
| Production | Aplicação publicada para consumidores reais | appsettings.Production.json |
| Test | Execução automatizada dos testes de integração | appsettings.Test.json |

Além desses arquivos, existe appsettings.json, que pode fornecer configurações comuns.

O ambiente selecionado permite que a mesma aplicação se comporte de forma apropriada ao contexto em que está sendo executada.

```text
CashFlow.API
   |
   +-- Development -> desenvolvimento local
   |
   +-- Production  -> aplicação publicada
   |
   +-- Test        -> host dos testes de integração
```

A ideia não é duplicar a aplicação nem criar três conjuntos independentes de controllers e casos de uso.

O código principal permanece o mesmo. A configuração e, quando necessário, os serviços registrados podem variar conforme o ambiente.

**Complemento:** ASP.NET Core também reconhece a convenção Staging, normalmente utilizada para homologação ou preparação de releases. A aula não implementa esse quarto ambiente, nem configura uma implantação de produção.

## 4. Environment não é sinônimo de infraestrutura isolada

É importante distinguir três conceitos.

| Conceito | O que representa |
|---|---|
| Ambiente de execução | Nome lógico que identifica o contexto da aplicação, por exemplo Test |
| Configuração do ambiente | Valores e fontes de configuração selecionados para aquele contexto |
| Isolamento de infraestrutura | Separação efetiva de bancos, serviços externos, credenciais e estado |

Selecionar o ambiente Test é um passo importante para controlar as configurações. Porém, isso não cria automaticamente um banco exclusivo, uma máquina virtual, um processo isolado ou uma rede separada.

A aplicação ainda precisa ser configurada para utilizar os recursos de teste apropriados.

Essa distinção explica por que a aula atual é preparatória: a troca efetiva do provedor de banco de dados não ocorre apenas por mudar o nome do ambiente.

## 5. Por que criar CustomWebApplicationFactory?

Na aula 181, a classe de teste utilizava diretamente:

```csharp
IClassFixture<WebApplicationFactory<Program>>
```

Na aula 182, o construtor recebia WebApplicationFactory<Program> e chamava CreateClient().

Essa fábrica já fornece os recursos necessários para hospedar a aplicação e criar um cliente HTTP.

O professor deseja manter esses recursos, mas alterar a configuração do host utilizado nos testes.

A solução escolhida é criar uma nova classe que herda de WebApplicationFactory<Program>.

```csharp
public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
}
```

Essa classe será criada dentro do projeto WebAPI.Test.

**Precisão:** o professor utiliza a expressão criar um servidor customizado. Tecnicamente, estamos especializando a fábrica que prepara o host da aplicação e a infraestrutura de testes. Não estamos implementando um servidor HTTP do zero.

A classe genérica original continua sendo utilizada como base.

## 6. Herança: reaproveitamento e especialização

A declaração abaixo utiliza herança:

```csharp
public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
}
```

Em C#, o tipo após os dois-pontos, nesse caso, é a classe base.

| Tipo | Papel |
|---|---|
| WebApplicationFactory<Program> | Classe base, disponibiliza a infraestrutura de hospedagem |
| CustomWebApplicationFactory | Classe derivada, especializada para os testes do CashFlow |

A classe derivada pode utilizar membros acessíveis da classe base, incluindo CreateClient(), e sobrescrever pontos de extensão apropriados.

```text
WebApplicationFactory<Program>
          |
          | herança
          v
CustomWebApplicationFactory
          |
          +-- mantém os recursos herdados
          +-- acrescenta a configuração específica
```

O professor comenta que, antes de adicionar as personalizações, a nova fábrica se comporta como a anterior.

**Precisão:** herança não copia o código-fonte para outro arquivo. Ela estabelece uma relação de tipos e reutiliza o comportamento da classe base, respeitando as regras de acesso e de sobrescrita.

Não é necessário reimplementar CreateClient() para alterar o ambiente do host.

## 7. Por que Program continua sendo o argumento genérico?

A classe customizada herda de WebApplicationFactory<Program> porque a aplicação testada continua sendo a CashFlow.API.

O tipo Program identifica a aplicação a ser hospedada.

Conforme estudado na aula 181, o projeto de API utiliza a declaração pública parcial:

```csharp
public partial class Program
{
}
```

Ela permite referenciar o tipo Program a partir de WebAPI.Test, no cenário de top-level statements apresentado pelo curso.

A alteração desta aula não exige trocar o ponto de entrada nem criar outro Program.

O que muda é a forma como a infraestrutura de teste configura a aplicação.

## 8. ConfigureWebHost: o ponto de extensão da fábrica

Para personalizar a configuração, o professor sobrescreve ConfigureWebHost.

Reconstrução da assinatura:

```csharp
protected override void ConfigureWebHost(
    IWebHostBuilder builder)
{
    // Configurações específicas do host de teste.
}
```

O namespace de IWebHostBuilder é Microsoft.AspNetCore.Hosting.

ConfigureWebHost é um ponto de extensão disponibilizado por WebApplicationFactory para personalizar o host da aplicação testada.

O parâmetro builder permite fornecer configurações adicionais à infraestrutura de hospedagem.

O teste não precisa chamar ConfigureWebHost manualmente. A infraestrutura da fábrica utiliza esse método em seu processo de construção e configuração do host.

Esse mecanismo será útil na próxima aula para introduzir outras configurações relacionadas à persistência.

## 9. Entendendo protected e override

A assinatura contém dois modificadores importantes.

| Modificador | Finalidade |
|---|---|
| protected | Permite acesso ao membro dentro da classe e em contextos apropriados de classes derivadas |
| override | Sobrescreve uma implementação herdada que permite sobrescrita |

O modificador override não cria uma sobrecarga.

Compare:

```csharp
// Sobrescrita de um método herdado:
protected override void ConfigureWebHost(
    IWebHostBuilder builder)
{
}
```

Uma sobrecarga, por outro lado, seria a definição de métodos com o mesmo nome e listas de parâmetros distintas.

O compilador verifica se existe um membro apropriado na hierarquia de herança que possa ser sobrescrito.

**Complemento:** métodos sobrescrevíveis normalmente são declarados como virtual, abstract ou override na hierarquia, conforme o contexto. Um método comum não pode ser sobrescrito apenas porque é public ou protected.

### E a chamada base.ConfigureWebHost(builder)?

Ao gerar automaticamente uma sobrescrita, a IDE pode inserir uma chamada à implementação da classe base:

```csharp
base.ConfigureWebHost(builder);
```

O professor remove a linha gerada e insere sua configuração.

Isso não significa que chamadas a base sejam sempre desnecessárias. Em outras hierarquias, a implementação herdada pode realizar operações indispensáveis. A decisão deve respeitar o contrato do método e da classe base.

## 10. UseEnvironment: selecionando o ambiente Test

O professor utiliza o parâmetro IWebHostBuilder para definir o ambiente de execução.

```csharp
protected override void ConfigureWebHost(
    IWebHostBuilder builder)
{
    builder.UseEnvironment("Test");
}
```

O método UseEnvironment recebe uma string que representa o nome do ambiente a ser utilizado.

Nesse exemplo, o nome escolhido é Test, no singular.

O professor afirma que poderia escolher outro nome. De fato, além dos nomes convencionais, o ASP.NET Core admite ambientes customizados.

A escolha precisa ser coerente com os arquivos e as condições de configuração utilizadas pela aplicação.

```text
CustomWebApplicationFactory
          |
          v
ConfigureWebHost(builder)
          |
          v
builder.UseEnvironment("Test")
          |
          v
Host da API com EnvironmentName = Test
```

Essa configuração se aplica ao host criado pela fábrica customizada.

Não é necessário alterar o ambiente da execução manual do projeto pelo Visual Studio apenas para executar os testes.

## 11. Implementação consolidada de CustomWebApplicationFactory

Reconstrução da classe ao final da aula:

```csharp
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

// Namespace correspondente ao projeto WebAPI.Test.

public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
    }
}
```

A implementação possui uma única personalização demonstrada: escolher o ambiente Test.

Ela não contém ainda:

- Substituição de DbContext.
- Registro de provedor em memória.
- Criação ou limpeza de dados.
- Substituição de serviços externos.
- Validação de que o banco de produção está inacessível.

Essas ausências são importantes para não interpretar a classe atual como um ambiente de testes totalmente isolado.

A configuração em memória será desenvolvida na próxima aula.

## 12. Alterando a fixture de RegisterUserTest

Antes, a classe declarava:

```csharp
public class RegisterUserTest
    : IClassFixture<WebApplicationFactory<Program>>
{
}
```

Depois da criação da fábrica customizada, passa a declarar:

```csharp
public class RegisterUserTest
    : IClassFixture<CustomWebApplicationFactory>
{
}
```

Isso informa ao xUnit que o tipo de fixture gerenciado para essa classe agora é CustomWebApplicationFactory.

A classe não precisa informar novamente Program nesse ponto, porque a fábrica customizada já herda de WebApplicationFactory<Program>.

```text
IClassFixture<CustomWebApplicationFactory>
                    |
                    v
CustomWebApplicationFactory
                    |
                    v
WebApplicationFactory<Program>
```

O mecanismo de gerenciamento da fixture continua sendo o mesmo estudado na aula 181.

## 13. Alterando o construtor e preservando CreateClient

O construtor também precisa receber o tipo de fixture correspondente.

```csharp
private readonly HttpClient _httpClient;

public RegisterUserTest(
    CustomWebApplicationFactory webApplicationFactory)
{
    _httpClient = webApplicationFactory.CreateClient();
}
```

O xUnit cria e disponibiliza a fixture declarada para a classe de testes por meio da injeção no construtor.

**Distinção técnica:** esse mecanismo de injeção da fixture é gerenciado pelo xUnit. Não se trata necessariamente de uma resolução pelo IServiceProvider da aplicação ASP.NET Core.

A aplicação hospedada continua possuindo seu próprio contêiner de serviços, com registros de casos de uso, repositórios e outras dependências.

| Mecanismo | Finalidade |
|---|---|
| Fixture do xUnit | Disponibilizar a fábrica para a classe de teste |
| Contêiner DI da API | Resolver serviços utilizados durante o processamento das requisições |

CreateClient permanece disponível porque é herdado da WebApplicationFactory.

O código do teste que envia a requisição não precisa mudar por causa dessa especialização.

## 14. Como o ASP.NET Core seleciona os arquivos appsettings?

O professor explica que a aplicação continua precisando de appsettings.json e de valores de configuração para inicializar seus serviços.

A configuração convencional carrega o arquivo base e o arquivo correspondente ao ambiente.

```text
appsettings.json
       +
appsettings.{EnvironmentName}.json
```

Se o ambiente for Development:

```text
appsettings.json
appsettings.Development.json
```

Se o ambiente for Test:

```text
appsettings.json
appsettings.Test.json
```

Os arquivos específicos complementam e, para chaves coincidentes, podem sobrescrever valores fornecidos pelo arquivo base.

O arquivo appsettings.Development.json não passa a ser carregado pela convenção padrão quando o ambiente selecionado é Test.

**Complemento:** a aplicação pode adicionar outros provedores de configuração explicitamente. Por isso, o nome do ambiente não garante que somente esses dois arquivos sejam considerados.

## 15. Precedência de configuração: uma ressalva fundamental

**Aprofundamento fundamentado na documentação oficial do ASP.NET Core.**

A configuração da aplicação é formada por diferentes provedores, não exclusivamente pelo arquivo JSON do ambiente.

Na configuração padrão moderna, uma ordem simplificada de menor para maior prioridade é:

```text
appsettings.json
       |
       v
appsettings.{EnvironmentName}.json
       |
       v
User Secrets (normalmente em Development)
       |
       v
Variáveis de ambiente
       |
       v
Argumentos de linha de comando
```

Essa representação resume as fontes usuais de configuração da aplicação, não todos os detalhes da configuração do host. A ordem pode ser alterada por código.

Em geral, quando uma mesma chave é fornecida por mais de um provedor, o valor do provedor de maior prioridade prevalece.

Exemplo conceitual:

```json
{
  "Settings": {
    "JWT": {
      "ExpiresMinutes": 60
    }
  }
}
```

Se o arquivo de Test definir ExpiresMinutes como 1000, esse valor pode prevalecer sobre o valor base de 60. Entretanto, uma variável de ambiente configurada com a mesma chave pode sobrescrever o valor dos arquivos JSON.

O nome de uma variável de ambiente correspondente à chave hierárquica seria:

```text
Settings__JWT__ExpiresMinutes
```

Os dois sublinhados são utilizados como separadores de hierarquia nas variáveis de ambiente.

### Remover uma chave do arquivo Test não garante que ela desapareça

Se ConnectionStrings estiver definida em appsettings.json ou em uma variável de ambiente, remover essa seção apenas de appsettings.Test.json não elimina necessariamente o valor efetivo da configuração.

Esse comportamento é especialmente importante em CI/CD, onde variáveis e segredos podem ser fornecidos pelo pipeline.

Por isso, separar os arquivos é necessário para organizar a configuração, mas o isolamento real também exige controlar as fontes efetivamente utilizadas.

## 16. Criando appsettings.Test.json

O professor utiliza o arquivo de desenvolvimento como ponto de partida.

Passos apresentados no Visual Studio:

1. Selecionar appsettings.Development.json no projeto CashFlow.API.
2. Copiar e colar o arquivo.
3. Renomear a cópia para appsettings.Test.json.
4. Revisar todas as chaves de configuração.
5. Remover valores que não são necessários para o ambiente de testes.
6. Substituir credenciais por valores apropriados ao ambiente de teste.

A estrutura lógica passa a incluir:

```text
CashFlow.API/
    Program.cs
    appsettings.json
    appsettings.Development.json
    appsettings.Test.json
```

O arquivo de produção é mencionado como parte da estrutura futura, mas não é criado nesta gravação.

### Atenção à correspondência do nome

Se o código selecionar:

```csharp
builder.UseEnvironment("Test");
```

o arquivo correspondente deve ser nomeado:

```text
appsettings.Test.json
```

A transcrição não diferencia a capitalização. O padrão acima é adotado de maneira consistente neste resumo.

**Complemento de portabilidade:** sistemas de arquivos do Linux frequentemente distinguem maiúsculas de minúsculas. Um arquivo appsettings.test.json pode não ser encontrado quando o ambiente informado é Test. Isso pode provocar divergências entre a máquina Windows e um agente Linux do pipeline.

## 17. Removendo a connection string do ambiente de testes

O primeiro grupo de configuração revisado pelo professor é ConnectionStrings.

Como o curso utilizará um banco em memória na próxima etapa, a connection string do MySQL de desenvolvimento não será necessária nessa configuração específica.

O professor remove essa seção da cópia recém-criada.

```text
appsettings.Development.json
    -> contém configuração do MySQL de desenvolvimento

appsettings.Test.json
    -> não contém a connection string copiada
```

O objetivo é evitar que a configuração específica de teste reutilize o endereço do banco de desenvolvimento.

Entretanto, a ausência dessa chave não registra automaticamente outro provedor de banco.

O código de Infrastructure pode ainda tentar ler a connection string e configurar UseMySql. A reação à ausência de valor depende da implementação concreta.

O host pode falhar na inicialização ou a dependência pode falhar ao ser resolvida, por exemplo. A aula não executa o teste novamente para demonstrar qual seria o resultado nessa etapa intermediária.

**Atenção:** não executar o teste de escrita da aula 182 até confirmar que a configuração efetiva de persistência foi isolada.

## 18. Por que manter as configurações de JWT?

Diferentemente da connection string, as configurações necessárias à emissão de tokens continuam sendo utilizadas pelo fluxo de cadastro e login.

Na aplicação real do curso, o serviço de geração de JWT recebe valores de configuração.

Nas aulas 164 e 165, foram estudados a chave de assinatura e o tempo de expiração.

Os testes de integração pretendem exercitar a API hospedada, incluindo a composição das dependências e a geração de tokens conforme a configuração de teste.

```text
appsettings.Test.json
       |
       v
IConfiguration
       |
       v
DependencyInjectionExtension
       |
       v
Registro do gerador de JWT
       |
       v
RegisterUserUseCase / DoLoginUseCase
       |
       v
Token na resposta
```

Diferentemente dos testes unitários anteriores, a infraestrutura atual não substitui automaticamente o gerador por um mock que sempre devolve uma string fixa.

O professor mantém a chave de assinatura e o valor de expiração para permitir que o serviço real seja inicializado e utilizado.

A aula não demonstra a emissão de um novo JWT após essa alteração.

## 19. Chave fictícia de assinatura para testes

O professor substitui a chave de assinatura copiada do ambiente de desenvolvimento por uma sequência previsível de 32 caracteres W.

A intenção é utilizar uma credencial artificial, exclusiva do ambiente de teste, sem reaproveitar o segredo de desenvolvimento.

Exemplo reconstruído, com 32 caracteres ASCII:

```json
{
  "Settings": {
    "JWT": {
      "SigningKey": "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW",
      "ExpiresMinutes": 1000
    }
  }
}
```

A hierarquia de chaves segue a aula 165. O fragmento representa as configurações relevantes narradas, não necessariamente a totalidade do arquivo.

A chave fictícia não deve ser utilizada em produção, em ambientes compartilhados acessíveis externamente ou em qualquer ambiente que aceite tokens com privilégios reais.

### Comprimento não é o mesmo que segurança

O professor recorda a recomendação de pelo menos 32 caracteres estudada anteriormente.

**Precisão técnica:** para HMAC-SHA256 (HS256), o requisito criptográfico de tamanho mínimo da chave é 256 bits. Se a chave é convertida para UTF-8, 32 caracteres ASCII correspondem a 32 bytes, isto é, 256 bits de comprimento.

Isso não significa que uma sequência de 32 caracteres repetidos possua 256 bits de entropia.

Uma chave composta apenas por W é previsível. Ela serve exclusivamente como dado fictício controlado, sujeito aos requisitos da biblioteca e à inexistência de confiança externa nesses tokens.

Outros algoritmos podem exigir tamanhos de chave diferentes.

A segurança de produção exige um segredo independente, de alta entropia, gerado adequadamente e armazenado por mecanismos de gestão de segredos.

O código de testes não deve compartilhar a chave de assinatura com produção.

## 20. ExpiresMinutes: por que manter 1000?

O professor conserva o valor de expiração em 1000 minutos.

Isso equivale a 16 horas e 40 minutos.

O valor é utilizado pelo gerador de token de acordo com o contrato configurado no projeto.

Para o cenário atual, o objetivo é permitir que o cadastro e o login gerem um token utilizável durante a execução dos testes.

Não há demonstração nesta aula de um teste de expiração ou de uma mudança na política de duração dos tokens em produção.

**Complemento:** em testes específicos de expiração, seria mais adequado controlar a duração e, quando possível, a fonte de tempo, em vez de aguardar a passagem de muitas horas. O valor 1000 é uma escolha de configuração do curso, não uma recomendação universal de segurança.

## 21. Separando os segredos por ambiente

O professor enfatiza que o ambiente de produção não deve utilizar a chave fictícia do ambiente de teste nem reutilizar a chave de desenvolvimento.

| Ambiente | Estratégia |
|---|---|
| Test | Dados fictícios exclusivos, sem acesso a recursos reais |
| Development | Configuração própria para desenvolvimento, com segredos adequadamente protegidos |
| Production | Credenciais independentes, protegidas e fornecidas pelo ambiente de implantação |

A separação reduz o risco de confundir recursos destinados a finalidades diferentes.

**Complemento:** arquivos appsettings versionados não são um local apropriado para armazenar segredos reais de produção. Variáveis de ambiente protegidas, serviços de gerenciamento de segredos e controles de acesso são alternativas usuais.

A aula não cria o segredo de produção nem configura a implantação. Essa etapa é mencionada para o futuro.

## 22. Por que o professor prefere que o teste falhe?

No encerramento, o professor apresenta um raciocínio importante.

Se uma configuração necessária estiver faltando no ambiente de teste, ele prefere que a aplicação falhe em vez de utilizar involuntariamente uma credencial de desenvolvimento ou conectar-se a um serviço de terceiros.

Um exemplo conceitual é uma integração externa que cobra por requisição.

```text
Teste com configuração inadequada
           |
           +-- conecta-se a serviço externo real
           |       -> custo ou efeito indesejado
           |
           +-- falha de configuração detectada
                   -> teste interrompido
```

A intenção é proteger o ambiente e evitar efeitos colaterais.

### Fail-fast

**Complemento conceitual:** fail-fast é uma abordagem em que condições inválidas ou configurações obrigatórias ausentes são detectadas e reportadas o mais cedo possível.

O nome do ambiente Test ajuda a separar configurações, mas não implementa automaticamente fail-fast.

Por exemplo, GetValue<int>() pode fornecer um valor padrão quando uma chave está ausente, e outros serviços podem receber null ou continuar funcionando com valores provenientes de outras fontes.

Uma garantia mais forte depende de validação explícita de configurações, registro apropriado de dependências e restrições de acesso à infraestrutura.

O professor não adiciona um mecanismo específico de validação nesta gravação.

## 23. Consolidação do teste de cadastro após a refatoração

A estrutura de RegisterUserTest pode ser representada assim, preservando o teste HTTP da aula 182:

```csharp
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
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

A rota é preservada da aula 182; deve corresponder ao controller efetivamente configurado.

A principal alteração não está na função Success. Está no tipo de fixture e na forma como a fábrica configura o host antes de fornecer o cliente.

**Atenção:** o código acima representa o estado intermediário da aula. Não é uma suíte de integração pronta para executar gravações com segurança, pois a configuração de persistência ainda está pendente.

## 24. O fluxo esperado após a personalização

```text
xUnit
   |
   v
IClassFixture<CustomWebApplicationFactory>
   |
   v
CustomWebApplicationFactory
   |
   +-- ConfigureWebHost
   |       |
   |       +-- UseEnvironment("Test")
   |
   +-- inicializa a API com a configuração correspondente
   |       |
   |       +-- appsettings.json
   |       +-- appsettings.Test.json
   |       +-- demais fontes aplicáveis
   |
   +-- CreateClient()
           |
           v
        HttpClient
           |
           v
        Pipeline HTTP e serviços da API
           |
           +-- JWT configurado para testes
           |
           +-- Persistência: configuração ainda pendente
```

O diagrama representa a intenção da configuração preparada nesta aula.

A gravação não demonstra a criação efetiva do banco em memória, o carregamento dos valores por meio de uma nova execução do teste ou a ausência de novas gravações no MySQL.

## 25. Complemento: como verificar o isolamento de maneira efetiva?

Os exemplos desta seção não foram implementados pelo professor.

Uma possibilidade de verificação é consultar o ambiente disponibilizado pelo host de testes.

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Pressupõe uma instância da factory já configurada.
var environment = factory.Services
    .GetRequiredService<IHostEnvironment>();

environment.EnvironmentName.Should().Be("Test");
```

Essa assertion verifica o nome do ambiente. Ela não comprova, sozinha, que o DbContext utiliza o provedor pretendido.

Para verificar o isolamento de persistência, seria necessário inspecionar a configuração efetiva do DbContext e garantir que a infraestrutura de teste não possui acesso indevido a recursos reais.

Exemplos de cuidados adicionais:

- Utilizar credenciais exclusivas de teste, sem permissão no banco de produção.
- Substituir ou configurar explicitamente serviços que realizam chamadas externas.
- Validar as configurações obrigatórias antes de executar operações de escrita.
- Garantir que os arquivos específicos estejam disponíveis no ambiente do pipeline.
- Separar os segredos de implantação dos utilizados pela suíte automatizada.

Não se deve depender exclusivamente de convenções de nome ou de valores ausentes em um arquivo JSON para impedir efeitos externos.

### Existe apenas uma maneira de personalizar WebApplicationFactory?

Não. A documentação também descreve outras formas de personalização, como WithWebHostBuilder e configuração adicional de serviços e provedores.

A classe derivada é a estratégia adotada no curso porque permite centralizar as personalizações reutilizadas pelos testes.

Não é necessário introduzir todas as alternativas neste estágio.

## 26. O que foi concluído e o que permanece pendente?

| Etapa | Situação ao final da aula |
|---|---|
| Identificação da origem da configuração de desenvolvimento | Explicada |
| Criação de CustomWebApplicationFactory | Concluída |
| Herança de WebApplicationFactory<Program> | Concluída |
| Sobrescrita de ConfigureWebHost | Concluída |
| Seleção do ambiente Test | Configurada |
| Alteração da fixture e do construtor | Concluída |
| Criação de appsettings.Test.json | Concluída |
| Remoção da connection string da cópia | Concluída |
| Configuração JWT fictícia | Concluída |
| Registro do banco em memória | Pendente |
| Isolamento efetivo da persistência | Ainda não demonstrado |
| Nova execução do teste de integração | Não demonstrada |
| Assertions do corpo HTTP | Pendentes |

A aula encerra a preparação do ambiente de configuração, não a solução completa do problema de persistência.

A próxima aula foi anunciada especificamente para configurar o banco em memória.

## 27. Exercícios de revisão

1. Por que o teste de integração da aula anterior gravou dados no MySQL de desenvolvimento?
2. Quais são os três ambientes planejados para o CashFlow?
3. Qual a diferença entre ambiente de execução, configuração e isolamento de infraestrutura?
4. Por que criar uma classe derivada de WebApplicationFactory?
5. O que a classe customizada continua herdando da fábrica original?
6. Qual a finalidade de ConfigureWebHost?
7. Qual a diferença entre protected e override?
8. Qual é a função de UseEnvironment("Test")?
9. Por que o tipo da fixture e o parâmetro do construtor de RegisterUserTest precisam acompanhar a nova fábrica?
10. Por que CreateClient continua disponível na classe derivada?
11. Qual é a relação entre appsettings.json e appsettings.Test.json?
12. O que pode acontecer se o arquivo for nomeado appsettings.test.json e a aplicação estiver em um sistema de arquivos sensível a maiúsculas?
13. Remover uma connection string do arquivo Test garante que ela não exista na configuração efetiva? Justifique.
14. Por que as configurações de JWT foram preservadas?
15. Uma chave com 32 caracteres repetidos é criptograficamente segura? Explique a diferença entre comprimento e entropia.
16. Por que utilizar segredos diferentes nos ambientes de desenvolvimento, testes e produção?
17. O que significa fail-fast no contexto de configuração?
18. UseEnvironment("Test") cria automaticamente um banco em memória?
19. O que ainda precisa ser feito antes de repetir o teste de escrita?

## 28. Resumo e mapa mental

```text
Ambiente de integração
  |
  +-- Problema da aula 182
  |     +-- API executada em Development
  |     +-- persistência no MySQL de desenvolvimento
  |
  +-- CustomWebApplicationFactory
  |     +-- herda WebApplicationFactory<Program>
  |     +-- protected override ConfigureWebHost
  |     +-- builder.UseEnvironment("Test")
  |
  +-- RegisterUserTest
  |     +-- IClassFixture<CustomWebApplicationFactory>
  |     +-- construtor recebe a fixture customizada
  |     +-- CreateClient() permanece herdado
  |
  +-- Configuração
  |     +-- appsettings.json
  |     +-- appsettings.Test.json
  |     |     +-- remove connection string de desenvolvimento
  |     |     +-- mantém configurações JWT
  |     |     +-- chave fictícia de teste
  |     |     +-- expiração de 1000 minutos
  |     +-- atenção à precedência de outros provedores
  |
  +-- Objetivo
  |     +-- separar configurações
  |     +-- evitar efeitos externos indesejados
  |     +-- detectar configurações inválidas
  |
  +-- Próxima aula
        +-- configurar persistência em memória
        +-- repetir o teste em ambiente apropriado
```

A principal evolução da aula consiste em utilizar a extensibilidade de WebApplicationFactory para selecionar um ambiente específico para os testes de integração.

A personalização é centralizada em CustomWebApplicationFactory, mantendo a infraestrutura herdada e a utilização de HttpClient.

O arquivo appsettings.Test.json passa a representar a configuração específica desse ambiente. A connection string copiada do desenvolvimento é removida, enquanto os valores necessários à emissão de JWT são mantidos com dados fictícios.

Selecionar o ambiente Test é uma etapa de configuração, não uma garantia completa de isolamento. A substituição da persistência e a verificação de que os testes não atingem recursos reais ainda precisam ser realizadas.

## Referências e continuidade

- [Aula 28 — Função do appsettings.json](28_Funcao_do_AppSettings.json.md)
- [Aula 37 — Modificador protected](37_Modificador_protected.md)
- [Aula 102 — Connection string dinâmica e UseMySql](102_Connection_String_dinamica_appsettings_IConfiguration_DbContextOptions_e_UseMySql.md)
- [Aula 164 — Geração de JWT](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md)
- [Aula 165 — Configuração do JWT](165_Configuracao_JWT_ConfigurationBinder_GetValue_AddScoped_Factory_SigningKey_Expiracao.md)
- [Aula 181 — IClassFixture e WebApplicationFactory](181_Testes_de_Integracao_WebAPI_xUnit_IClassFixture_WebApplicationFactory_Program_Partial.md)
- [Aula 182 — Primeiro teste HTTP e isolamento do banco](182_Testes_de_Integracao_RegisterUserTest_HttpClient_CreateClient_PostAsJsonAsync_BaseAddress_StatusCode_Banco.md)
- [Microsoft Learn — Testes de integração no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-8.0) (verificação complementar da fábrica e do ambiente padrão)
- [Microsoft Learn — Configuração no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-8.0) (verificação complementar de provedores e precedência)
- [Microsoft Learn — Ambientes de execução do ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/environments) (verificação complementar)
- [Microsoft Learn — Hospedagem do ASP.NET Core no Linux](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/linux-apache) (verificação complementar da capitalização de arquivos)
- [RFC 7518 — JSON Web Algorithms, seção 3.2](https://www.rfc-editor.org/rfc/rfc7518#section-3.2) (referência complementar sobre o tamanho de chave HMAC)
