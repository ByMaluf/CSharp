# Aula 165 — Configuração do JWT, ConfigurationBinder, GetValue<T> e injeção de dependência com Factory

> **Objetivo:** integrar o gerador de JWT ao cadastro, recuperar configurações tipadas, registrar serviços cujo construtor precisa de valores específicos e compreender os cuidados na geração e no armazenamento de chaves simétricas.
>
> **Pré-requisito:** [Aula 164 — Geração de JWT em C#](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md).
>
> **Fonte:** transcrição de aproximadamente 12min02s, 461 linhas, conferida no TXT fornecido. O professor injeta IAccessTokenGenerator, preenche Token na resposta de cadastro, instala Microsoft.Extensions.Configuration.Binder, configura Settings/JWT, registra uma factory Scoped e testa a emissão pelo Swagger, comparando o identificador decodificado com o registro no MySQL.
>
> **Fidelidade:** as chaves de configuração e os identificadores de campos são reconstruídos conforme a narração. Settings e JWT são os nomes anunciados; SigningKey e ExpiresMinutes são grafias inferidas das referências orais. A fala sobre inteiro sem sinal indica a utilização de uint no gerador e a adaptação da leitura ou conversão da expiração, mas a linha final não é integralmente lida. Os exemplos usam uint de forma consistente. A chave real, o token e os dados pessoais da demonstração não são reproduzidos. As correções sobre UTF-8, HMAC, validação de configuração e armazenamento de segredos são complementos técnicos. Os fragmentos C# não foram compilados independentemente.

## 1. O que faltava para retornar o JWT?

Na aula 164, a implementação JWTTokenGenerator já sabia criar um token com base em uma entidade User, uma chave de assinatura e uma duração.

Ainda faltava:

- Definir os valores de configuração utilizados pelo gerador.
- Ensinar o contêiner de DI a instanciar o serviço com esses valores.
- Injetar a abstração no caso de uso de cadastro.
- Preencher a propriedade Token do DTO de resposta.

O professor conclui essas etapas nesta aula.

```text
Configurações da aplicação
       |
       v
Factory de DI
       |
       v
JWTTokenGenerator (IAccessTokenGenerator)
       |
       v
RegisterUserUseCase
       |
       v
ResponseRegisteredUserJson: Name + Token
```

A geração do token após cadastro não equivale à configuração de autenticação dos endpoints. A API ainda precisa aprender a validar as credenciais recebidas nas requisições futuras.

## 2. Injetar IAccessTokenGenerator no cadastro

O professor acrescenta a interface criada na aula anterior ao construtor de RegisterUserUseCase.

Fragmento reconstruído:

```csharp
private readonly IAccessTokenGenerator _tokenGenerator;

// Adicionar ao construtor existente:
public RegisterUserUseCase(
    IMapper mapper,
    IPasswordEncryptor passwordEncryptor,
    IUserReadOnlyRepository userReadOnlyRepository,
    IUserWriteOnlyRepository userWriteOnlyRepository,
    IUnitOfWork unitOfWork,
    IAccessTokenGenerator tokenGenerator)
{
    _mapper = mapper;
    _passwordEncryptor = passwordEncryptor;
    _userReadOnlyRepository = userReadOnlyRepository;
    _userWriteOnlyRepository = userWriteOnlyRepository;
    _unitOfWork = unitOfWork;
    _tokenGenerator = tokenGenerator;
}
```

A ordem dos parâmetros é ilustrativa. O contrato Generate(User user) é confirmado pela narração desta aula.

O caso de uso não depende diretamente de JWTTokenGenerator nem de JwtSecurityTokenHandler. A infraestrutura resolve a implementação através da injeção de dependência.

## 3. Preencher o token na resposta

O professor modifica a criação do DTO de resposta:

```csharp
return new ResponseRegisteredUserJson
{
    Name = user.Name,
    Token = _tokenGenerator.Generate(user)
};
```

A entidade já foi persistida quando essa linha é executada.

Implementação consolidada com os conhecimentos das aulas anteriores:

```csharp
public async Task<ResponseRegisteredUserJson> Execute(
    RequestRegisterUserJson request)
{
    await Validate(request);

    var user = _mapper.Map<User>(request);

    user.Password = _passwordEncryptor.Encrypt(request.Password);

    user.UserIdentifier = Guid.NewGuid();

    await _userWriteOnlyRepository.Add(user);
    await _unitOfWork.Commit();

    return new ResponseRegisteredUserJson
    {
        Name = user.Name,
        Token = _tokenGenerator.Generate(user)
    };
}
```

A entidade mantém o papel inicial de membro do time definido na aula 160. A senha é protegida por BCrypt, e o token recebe Name e UserIdentifier segundo a implementação da aula 164.

O método Generate é síncrono no contrato atual; não exige await.

**Complemento:** caso Commit seja bem-sucedido, mas a geração do token falhe, o usuário pode permanecer cadastrado mesmo que a resposta HTTP apresente erro. O caso de uso não implementa atomicidade entre uma operação de banco e a entrega de uma resposta HTTP. Validar antecipadamente a configuração do gerador reduz a possibilidade de falhas tardias de configuração.

## 4. Configuração hierárquica em appsettings

O professor acrescenta uma seção Settings na raiz do arquivo de configuração, no mesmo nível de ConnectionStrings. Dentro dela, cria JWT, que reúne chave de assinatura e duração.

Exemplo reconstruído e deliberadamente sem segredo real:

```json
{
  "Settings": {
    "JWT": {
      "ExpiresMinutes": 1000,
      "SigningKey": ""
    }
  }
}
```

A string vazia é um marcador de configuração ausente: não permite gerar um token válido. A chave deve ser fornecida por uma fonte segura antes da execução.

O professor configura 1.000 minutos no ambiente de desenvolvimento.

```text
1.000 minutos = 16 horas e 40 minutos
```

Não interpretar esse valor como recomendação para produção.

A transcrição não lê explicitamente o nome completo do arquivo nessa etapa; o contexto é a configuração de desenvolvimento. appsettings.Development.json é uma localização coerente com a organização anterior do projeto.

### Caminho das chaves

A estrutura hierárquica pode ser representada por chaves separadas por dois-pontos:

```text
Settings:JWT:ExpiresMinutes
Settings:JWT:SigningKey
```

Cada segmento identifica uma seção ou valor. Esse caminho não é sintaxe JSON; é a representação hierárquica utilizada pelas APIs de configuração do .NET.

Não colocar Settings dentro de ConnectionStrings. Isso mudaria o caminho esperado pelo código.

## 5. IConfiguration e provedores de configuração

O professor utiliza a variável configuration, que já era recebida pela extensão de DI da infraestrutura.

IConfiguration representa a visão agregada das configurações disponíveis. Não é simplesmente um leitor exclusivo de appsettings.json.

Em uma aplicação ASP.NET Core com configuração padrão, os valores podem vir de arquivos JSON, User Secrets em desenvolvimento, variáveis de ambiente e argumentos de linha de comando, entre outras fontes.

Em caso de sobreposição de chaves, o provedor com maior precedência prevalece, de acordo com a ordem configurada.

Isso permite manter as mesmas chaves lógicas em ambientes diferentes sem incluir os valores secretos no código-fonte.

**Complemento:** a variável de ambiente que representa Settings:JWT:SigningKey utiliza normalmente dois underscores:

```text
Settings__JWT__SigningKey
```

O provedor de variáveis de ambiente converte essa convenção em separadores hierárquicos. O valor pode ser fornecido por um gerenciador de segredos ou pela configuração protegida do ambiente de implantação.

## 6. Instalar Microsoft.Extensions.Configuration.Binder

O professor instala o pacote no projeto Infrastructure por meio de Manage NuGet Packages, na aba Browse.

```text
Microsoft.Extensions.Configuration.Binder
```

Alternativa por CLI, a partir do diretório source:

```sh
dotnet add CashFlow.Infrastructure package Microsoft.Extensions.Configuration.Binder
```

A versão do pacote não é informada. Verificar a compatibilidade com as demais dependências e com a versão do .NET do projeto.

O pacote fornece extensões de IConfiguration, incluindo GetValue<T>. Em alguns projetos essas APIs já estão disponíveis por referências existentes; o professor instala explicitamente a dependência na infraestrutura.

Namespace:

```csharp
using Microsoft.Extensions.Configuration;
```

GetConnectionString, utilizado anteriormente para configurar o DbContext, é uma conveniência específica para a seção ConnectionStrings. Para valores arbitrários, GetValue é uma opção adequada.

## 7. GetValue<T>: leitura e conversão tipada

O professor cria duas variáveis, uma para a duração e outra para a chave.

Reconstrução consistente com o parâmetro uint utilizado ao final da gravação:

```csharp
var expirationTimeMinutes = configuration
    .GetValue<uint>("Settings:JWT:ExpiresMinutes");

var signingKey = configuration
    .GetValue<string>("Settings:JWT:SigningKey");
```

GetValue<T> extrai o valor identificado pela chave e tenta convertê-lo para T.

Embora as variáveis sejam declaradas com var, o tipo é conhecido estaticamente pelo compilador a partir do tipo de retorno do método.

| Expressão | Tipo esperado |
|---|---|
| GetValue<uint>(...) | uint |
| GetValue<string>(...) | string, possivelmente nula |

O tipo genérico não garante que a configuração exista ou seja válida. Se o valor estiver ausente, a sobrecarga sem valor padrão pode retornar default(T): zero para uint e null para string. Um valor incompatível com o tipo pode provocar erro de conversão.

### int e uint

A narração inicialmente utiliza a leitura como int e depois menciona o inteiro sem sinal. Em C#:

| Tipo | Intervalo |
|---|---|
| int | -2.147.483.648 a 2.147.483.647 |
| uint | 0 a 4.294.967.295 |

uint não aceita valores negativos, mas aceita zero. Portanto, não é correto afirmar que ele aceita exclusivamente números positivos.

A aula 164 utilizava int na reconstrução do construtor. Para acompanhar a indicação atual de inteiro sem sinal, pode-se utilizar:

```csharp
private readonly uint _expirationTimeMinutes;

public JWTTokenGenerator(uint expirationTimeMinutes, string signingKey)
{
    _expirationTimeMinutes = expirationTimeMinutes;
    _signingKey = signingKey;
}
```

DateTime.AddMinutes recebe double e permite conversão implícita de uint. A validade deve continuar sendo limitada por uma política explícita; valores grandes demais podem provocar estouro de DateTime.

Não converter um int negativo em uint indiscriminadamente. É preferível utilizar uma configuração tipada coerente e rejeitar valores inválidos.

## 8. Chave de assinatura: corrigindo a contagem de bytes

O professor consulta a documentação de HMACSHA256 da Microsoft, que recomenda uma chave de 64 bytes. Em seguida, pesquisa quantos bytes um caractere C# ocupa e conclui que 32 caracteres correspondem a 64 bytes.

Essa conclusão precisa de correção porque a implementação da aula 164 utiliza:

```csharp
byte[] key = Encoding.UTF8.GetBytes(_signingKey);
```

O algoritmo recebe os bytes resultantes da codificação UTF-8, não a representação UTF-16 da string em memória.

Em C#, char corresponde a uma unidade de código UTF-16 de 16 bits. Na conversão para UTF-8, a quantidade de bytes varia:

| Texto ilustrativo | string.Length | Bytes UTF-8 |
|---|---:|---:|
| A | 1 | 1 |
| é | 1 | 2 |
| € | 1 | 3 |
| 😀 | 2 | 4 |
| 32 símbolos ASCII | 32 | 32 |

Logo, 32 caracteres ASCII produzem 32 bytes, não 64.

Para conferir o tamanho efetivo:

```csharp
int sizeInBytes = Encoding.UTF8.GetByteCount(signingKey);
```

### 32 bytes ou 64 bytes?

É necessário distinguir a recomendação de tamanho da chave da especificação do algoritmo de token.

- A documentação de HMACSHA256 da Microsoft recomenda 64 bytes.
- A RFC 7518, seção 3.2, exige pelo menos 256 bits (32 bytes) para HS256.
- HMAC-SHA256 produz 256 bits de saída e possui bloco interno de 64 bytes. São grandezas distintas.

Uma chave com 32 bytes ASCII atende ao comprimento mínimo de HS256, mas seu tamanho não demonstra que possua 256 bits de entropia. Uma sequência previsível de 32 caracteres não é uma chave segura.

O professor usa um gerador online para obter 32 caracteres. Não há informação suficiente para verificar a qualidade da aleatoriedade do gerador utilizado.

## 9. Gerar e armazenar segredos adequadamente

**Complemento de segurança, não implementação da gravação.**

Em vez de gerar um segredo real em um site desconhecido, utilizar um gerador de números aleatórios criptograficamente seguro, como RandomNumberGenerator do .NET.

Exemplo local, compatível com o contrato textual da aula:

```csharp
using System;
using System.Security.Cryptography;

string signingKey = Convert.ToBase64String(
    RandomNumberGenerator.GetBytes(48));
```

Os 48 bytes aleatórios produzem 64 caracteres Base64. Com Encoding.UTF8.GetBytes, a implementação atual utilizará os 64 bytes ASCII da representação textual como chave. A aleatoriedade vem dos 48 bytes originais, não da codificação Base64.

Outra opção é armazenar bytes aleatórios em Base64 e decodificá-los ao construir SymmetricSecurityKey. Nesse caso, emissão e validação devem utilizar exatamente a mesma convenção. Não modificar apenas um lado.

Não exibir o valor real em logs. Não copiar segredos para ferramentas de terceiros, chats públicos ou repositórios Git.

Em desenvolvimento, pode-se configurar User Secrets no projeto de inicialização:

```sh
dotnet user-secrets init --project CashFlow.API
dotnet user-secrets set "Settings:JWT:SigningKey" "<SEGREDO-LOCAL-GERADO>" --project CashFlow.API
```

O marcador entre aspas deve ser substituído localmente, jamais utilizado literalmente como segredo. User Secrets destina-se ao desenvolvimento; não é um cofre criptografado de produção.

Em produção, utilizar uma fonte de segredos adequada, com controle de acesso e rotação. Chaves de ambientes diferentes não devem ser reutilizadas.

### Aspas e JSON

O professor sugere evitar aspas simples e duplas para não gerar problemas de formatação.

Uma aspa dupla dentro de uma string JSON precisa ser escapada; barras invertidas e determinados caracteres de controle também exigem tratamento adequado. A aspa simples, por si só, não invalida uma string JSON delimitada por aspas duplas.

Exemplo exclusivamente de sintaxe, não de chave:

```json
{
  "Example": "texto com 'aspas simples' e \"aspas duplas\""
}
```

A alternativa mais robusta é utilizar ferramentas que serializem a configuração corretamente e armazenar o segredo fora dos arquivos versionados.

## 10. O problema do registro convencional na DI

Até este ponto, o curso utilizou registros semelhantes a:

```csharp
services.AddScoped<IPasswordEncryptor, Security.Cryptography.BCrypt>();
```

Esse padrão funciona quando o contêiner consegue construir a classe, inclusive resolvendo suas dependências de construtor.

Tentar registrar o gerador somente com:

```csharp
services.AddScoped<IAccessTokenGenerator, JWTTokenGenerator>();
```

não fornece os valores específicos exigidos pelo construtor:

```csharp
public JWTTokenGenerator(
    uint expirationTimeMinutes,
    string signingKey)
```

O contêiner não consegue inferir que um número deve vir de Settings:JWT:ExpiresMinutes e uma string de Settings:JWT:SigningKey. Registrar tipos primitivos globalmente também não é uma solução adequada: outros serviços podem precisar de valores diferentes.

É necessário definir explicitamente como a implementação será criada.

## 11. Factory Delegate com AddScoped

O professor cria um método auxiliar AddToken na extensão de injeção de dependência da infraestrutura. Ele recebe IServiceCollection e IConfiguration.

Reconstrução da estratégia:

```csharp
private static void AddToken(
    IServiceCollection services,
    IConfiguration configuration)
{
    var expirationTimeMinutes = configuration
        .GetValue<uint>("Settings:JWT:ExpiresMinutes");

    var signingKey = configuration
        .GetValue<string>("Settings:JWT:SigningKey");

    services.AddScoped<IAccessTokenGenerator>(
        config => new JWTTokenGenerator(
            expirationTimeMinutes,
            signingKey!));
}
```

A sobrecarga utilizada recebe uma factory, isto é, um delegate capaz de construir o serviço.

Conceitualmente:

```csharp
Func<IServiceProvider, IAccessTokenGenerator>
```

O parâmetro config escolhido pelo professor é, tecnicamente, um IServiceProvider, não um IConfiguration. A lambda não precisa utilizá-lo porque os valores necessários foram lidos antes do registro.

Uma forma equivalente e mais explícita quanto ao parâmetro não utilizado:

```csharp
services.AddScoped<IAccessTokenGenerator>(
    _ => new JWTTokenGenerator(
        expirationTimeMinutes,
        signingKey!));
```

A lambda captura as variáveis locais expirationTimeMinutes e signingKey. A criação do objeto ocorre quando o contêiner resolve o serviço dentro de um escopo, não imediatamente na linha AddScoped.

A leitura das configurações, porém, ocorre antes do registro da lambda, durante AddToken. Esses valores capturados não são automaticamente atualizados caso o arquivo de configuração seja modificado após a inicialização.

### Ciclo de vida Scoped

Scoped indica que a instância do gerador é reutilizada dentro do escopo correspondente. Em uma API ASP.NET Core, normalmente há um escopo por requisição.

Isso não significa que apenas um token possa ser criado por requisição. Cada chamada a Generate realiza uma operação de emissão.

O professor adota Scoped. Outros ciclos de vida podem ser viáveis conforme o estado interno e as dependências do serviço, mas não são a escolha demonstrada.

O método AddToken precisa ser chamado pela rotina existente de configuração de infraestrutura. A narração não fornece a assinatura integral dessa rotina; preservar os demais registros do projeto.

## 12. Null-forgiving operator: signingKey!

O professor utiliza o operador ! após signingKey para suprimir a advertência de que o valor pode ser nulo.

```csharp
signingKey!
```

Esse operador influencia a análise de nulabilidade do compilador. Ele não valida o conteúdo, não transforma null em uma string e não lança automaticamente uma exceção naquele ponto.

Se a configuração estiver ausente, o valor ainda poderá ser nulo em tempo de execução.

Portanto, a confiança do professor de que o arquivo contém a chave não constitui uma garantia da configuração real em outros ambientes.

### Versão complementar: falhar cedo com configuração inválida

Uma forma de tornar o registro mais robusto é verificar os valores antes de cadastrar o serviço:

```csharp
private static void AddToken(
    IServiceCollection services,
    IConfiguration configuration)
{
    var expirationTimeMinutes = configuration
        .GetValue<uint>("Settings:JWT:ExpiresMinutes");

    var signingKey = configuration
        .GetValue<string>("Settings:JWT:SigningKey");

    if (expirationTimeMinutes == 0)
    {
        throw new InvalidOperationException(
            "Configure uma duração positiva para o JWT.");
    }

    if (string.IsNullOrWhiteSpace(signingKey) ||
        Encoding.UTF8.GetByteCount(signingKey) < 32)
    {
        throw new InvalidOperationException(
            "A chave JWT precisa ter pelo menos 32 bytes.");
    }

    services.AddScoped<IAccessTokenGenerator>(
        _ => new JWTTokenGenerator(
            expirationTimeMinutes,
            signingKey));
}
```

O exemplo utiliza o mínimo normativo de HS256, não verifica entropia e não estabelece um limite máximo de validade. Em produção, validar também os limites específicos do projeto e assegurar que a chave foi gerada com aleatoriedade adequada.

A versão com verificações não é o código executado pelo professor. É um complemento para evitar que configurações ausentes ou inválidas sejam descobertas somente após o cadastro.

Para sistemas maiores, Options Pattern com validação na inicialização também é uma alternativa. Não é necessário introduzir esse padrão para acompanhar a aula.

## 13. Teste realizado pelo professor

O professor executa a API com breakpoints.

Primeiro verifica o startup: a leitura da expiração e da chave ocorre antes da abertura do Swagger.

Depois realiza um cadastro de demonstração:

1. Preenche os campos de nome, e-mail e senha no Swagger.
2. Acompanha a validação e o mapeamento.
3. Observa a geração do hash de senha e do GUID.
4. Executa Add e Commit.
5. Entra em Generate com F11.
6. Acompanha a criação das claims e do descriptor.
7. Observa CreateToken e WriteToken.
8. Confirma a presença de uma string JWT na resposta.
9. Decodifica o JWT na ferramenta jwt.io.
10. Compara o UserIdentifier exibido no payload com o identificador do usuário no banco e confirma a correspondência narrada.

O professor conclui que o token foi gerado e devolvido corretamente nesse cenário.

Resposta conceitual, com valores fictícios:

```json
{
  "name": "Pessoa Exemplo",
  "token": "HEADER.PAYLOAD.SIGNATURE"
}
```

O valor acima é um marcador, não um JWT válido.

O teste demonstra emissão e associação do identificador. Não demonstra validação da assinatura pelo servidor, rejeição de um token expirado, autenticação de um endpoint protegido ou autorização por role.

**Cuidado:** a decodificação em jwt.io não comprova autenticidade. Não compartilhar tokens reais ou chaves de assinatura com ferramentas externas. Para exercícios, utilizar apenas credenciais de teste descartáveis ou ferramentas locais.

## 14. Fluxo completo e aplicação em outros projetos

```text
Startup
  -> IConfiguration
  -> GetValue<uint> e GetValue<string>
  -> AddScoped com factory

Cadastro
  -> Validação do request
  -> Consulta de e-mail
  -> Mapeamento
  -> Hash de senha e GUID
  -> Add
  -> Commit
  -> IAccessTokenGenerator.Generate(user)
  -> Resposta com nome e token
```

O padrão de factory é reutilizável para serviços que dependem de parâmetros de configuração: um cliente de API com URL base, um serviço de armazenamento com diretório configurável ou um gerador de relatórios com opções de layout.

A abstração permite substituir a implementação sem fazer com que os casos de uso dependam dos detalhes de criação.

A decisão sobre quando ler configurações, validar opções e recriar serviços deve levar em conta o ciclo de vida e a necessidade de atualização dinâmica.

## 15. Exercícios e revisão

1. Escreva uma configuração JSON com uma seção Services e uma subseção Reports, contendo um tempo limite.
2. Leia esse tempo limite com GetValue<int> e explique o caminho separado por dois-pontos.
3. Crie uma interface e uma implementação cujo construtor recebe uma URL e um número de tentativas; registre-a com uma factory Scoped.
4. Explique o tipo do parâmetro da lambda passada a AddScoped.
5. Compare int e uint e explique por que uint não garante duração positiva.
6. Calcule a duração de 1.000 minutos em horas e minutos.
7. Compare os bytes UTF-8 de uma string ASCII com seu comprimento em C#.
8. Explique a diferença entre o tamanho mínimo de chave de HS256 e a recomendação de 64 bytes da Microsoft.
9. Explique por que o operador ! não valida uma configuração.
10. Proponha testes que comprovem a emissão do token e, separadamente, sua aceitação e rejeição pelo servidor.

**Respostas orientadoras:** GetValue converte valores tipados; a factory fornece explicitamente os argumentos do construtor; o parâmetro é IServiceProvider; uint inclui zero; 1.000 minutos equivalem a 16h40min; bytes dependem da codificação; HS256 requer no mínimo 32 bytes de chave; ! apenas modifica a análise de nulabilidade; emissão não substitui validação e autorização.

### Referências oficiais

Documentação consultada para os esclarecimentos sobre configuração, factories e HMAC:

- [Configuração no ASP.NET Core — Microsoft Learn](https://learn.microsoft.com/pt-br/aspnet/core/fundamentals/configuration/index).
- [ConfigurationBinder.GetValue — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.configuration.configurationbinder.getvalue).
- [AddScoped e implementationFactory — Microsoft Learn](https://learn.microsoft.com/pt-br/dotnet/api/microsoft.extensions.dependencyinjection.servicecollectionserviceextensions.addscoped).
- [HMACSHA256: construtores e tamanho recomendado de chave — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.hmacsha256.-ctor?view=net-10.0).
- [RFC 7518, seção 3.2 — HMAC e tamanho mínimo de chave](https://www.rfc-editor.org/rfc/rfc7518.html#section-3.2).

Leitura complementar: [armazenamento de segredos em desenvolvimento no ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/app-secrets).

**Conclusão:** a aula conclui a emissão de JWT no cadastro utilizando configurações tipadas e uma factory na injeção de dependência. O professor confirma a presença do token e do identificador correspondente ao registro persistido. O aprendizado arquitetural é aplicável a qualquer serviço que precise de valores de configuração no construtor. A validação de tokens, a autenticação das requisições e a autorização de endpoints ainda não são demonstradas.
