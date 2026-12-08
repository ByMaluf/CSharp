# Aula 164 — Geração de JWT em C#: SecurityTokenDescriptor, SigningCredentials e ClaimsIdentity

> **Objetivo:** implementar um serviço que recebe uma entidade User e retorna um JWT assinado, mantendo a dependência da biblioteca de tokens na infraestrutura.
>
> **Pré-requisitos:** [Aula 162 — Estrutura do JWT](162_JWT_Header_Payload_Claims_Base64Url_HMAC_SHA256_Assinatura_Validacao.md) e [Aula 163 — Base64 e Base64URL](163_Base64_Base64Url_ASCII_Bits_Bytes_Encoding_Decoding_Padding.md).
>
> **Fonte:** transcrição de aproximadamente 16min48s, 473 linhas, conferida no arquivo TXT enviado. O professor apresenta a interface IAccessTokenGenerator, a classe JWTTokenGenerator, os parâmetros do construtor, o pacote System.IdentityModel.Tokens.Jwt, a descrição do token, a chave simétrica e duas claims. O registro na DI e o teste ficam para a próxima aula.
>
> **Fidelidade:** os nomes IAccessTokenGenerator e JWTTokenGenerator são narrados. O nome Generate do método, os namespaces, a grafia dos campos privados e o modificador de acesso da implementação são reconstruções didáticas. A narração confirma ClaimTypes.Name, ClaimTypes.Sid, SecurityAlgorithms.HmacSha256Signature, CreateToken e WriteToken. Não informa a versão do pacote, a chave real, a validade configurada nem o código final de DI. Os complementos sobre configuração, segurança e interoperabilidade são identificados separadamente. A documentação das APIs foi conferida no Microsoft Learn e no código-fonte público do IdentityModel; os fragmentos não foram compilados independentemente.

## 1. Da teoria à implementação

Nas aulas 161–163, foram estudadas as razões para utilizar tokens, a estrutura de um JWT assinado e a codificação Base64URL.

Agora é necessário transformar uma entidade User em uma credencial de acesso textual:

```text
User
  |
  v
IAccessTokenGenerator
  |
  v
JWTTokenGenerator
  |
  +-- Claims: nome e identificador
  +-- Data de expiração
  +-- Chave e algoritmo de assinatura
  |
  v
JWT representado por uma string
```

O cadastro concluído na aula 160 já gera UserIdentifier e persiste a conta. O DTO de resposta possui Token, mas a atribuição desse valor ainda não foi implementada na gravação atual.

O serviço desta aula trata exclusivamente da emissão do token. Não verifica uma senha, não cria usuários, não autentica requisições HTTP e não autoriza endpoints.

## 2. Interface no Domain e implementação em Infrastructure

O professor reaproveita a estratégia utilizada para o hashing de senhas na aula 158: abstrair a operação e manter a dependência concreta na infraestrutura.

A estrutura demonstrada pode ser representada da seguinte forma:

```text
CashFlow.Domain/
  Security/
    Cryptography/
      IPasswordEncryptor.cs
    Tokens/
      IAccessTokenGenerator.cs

CashFlow.Infrastructure/
  Security/
    Cryptography/
      BCrypt.cs
    Tokens/
      JWTTokenGenerator.cs
```

O professor move BCrypt para a pasta Cryptography e cria Tokens na infraestrutura. Os namespaces completos acima são ilustrativos; em C#, pastas e namespaces não são automaticamente equivalentes em todos os projetos.

Contrato reconstruído:

```csharp
using CashFlow.Domain.Entities;

namespace CashFlow.Domain.Security.Tokens;

public interface IAccessTokenGenerator
{
    string Generate(User user);
}
```

O método recebe a entidade e retorna uma string. O nome Generate é adotado para exemplificar a assinatura, pois não é pronunciado integralmente.

Por meio dessa interface, Application pode solicitar um token sem depender diretamente de tipos do pacote de JWT.

Isso aplica o Dependency Inversion Principle. A regra de negócio depende do contrato; Infrastructure fornece a implementação. A colocação do contrato em Domain é uma escolha arquitetural do curso, não uma exigência universal de DDD.

## 3. Parâmetros do construtor: validade e chave

O professor prepara a classe para receber dois valores no construtor:

- Um inteiro com a duração do token em minutos.
- Uma string representando a chave utilizada para assinar o token.

```csharp
private readonly int _expirationTimeMinutes;
private readonly string _signingKey;

public JWTTokenGenerator(
    int expirationTimeMinutes,
    string signingKey)
{
    _expirationTimeMinutes = expirationTimeMinutes;
    _signingKey = signingKey;
}
```

Esses campos conservam as configurações recebidas. readonly impede que sejam reatribuídos fora dos locais permitidos, como o construtor.

O uso de parâmetros permite alterar a configuração sem modificar o código responsável por gerar tokens. O professor menciona a leitura futura de appsettings.json e a possibilidade de valores diferentes entre desenvolvimento e produção.

### Por que separar os ambientes?

Tokens de desenvolvimento não devem ser aceitos inadvertidamente em produção. Chaves distintas entre ambientes reduzem esse risco. Validades diferentes podem ser convenientes, mas a duração adequada depende dos riscos e requisitos do produto.

O exemplo do professor de dez minutos não estabelece a duração definitiva do CashFlow.

**Complemento:** o contêiner de DI não sabe automaticamente quais valores int e string devem ser fornecidos. Será necessário registrar uma fábrica, usar opções tipadas ou configurar outro mecanismo de composição. Essa integração é anunciada para a próxima aula.

## 4. Instalar System.IdentityModel.Tokens.Jwt

O professor abre Manage NuGet Packages em Infrastructure, seleciona Browse e instala:

```text
System.IdentityModel.Tokens.Jwt
```

Alternativa por CLI, a partir da pasta source:

```sh
dotnet add CashFlow.Infrastructure package System.IdentityModel.Tokens.Jwt
```

O comando CLI é complementar, não executado na gravação. A versão do pacote não é informada. Ao reproduzir o projeto, conferir as versões compatíveis registradas nos arquivos csproj.

Namespaces importantes para os exemplos:

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
```

System.IdentityModel.Tokens.Jwt fornece JwtSecurityTokenHandler. Microsoft.IdentityModel.Tokens fornece tipos usados para descrever o token e suas credenciais. System.Security.Claims fornece Claim e ClaimsIdentity; System.Text fornece Encoding.

Utilizar uma biblioteca estabelecida evita implementar manualmente serialização, codificação e assinatura de tokens.

## 5. SecurityTokenDescriptor: descrever antes de gerar

O professor instancia SecurityTokenDescriptor utilizando um inicializador de objeto.

```csharp
var tokenDescriptor = new SecurityTokenDescriptor
{
    // Propriedades que descrevem o token.
};
```

O descriptor não é o JWT final. É um objeto de configuração que reúne os dados utilizados pelo handler para criar o token.

Nesta aula são preenchidas três propriedades:

| Propriedade | Função |
|---|---|
| Expires | Instante de expiração |
| SigningCredentials | Chave e algoritmo de assinatura |
| Subject | Identidade contendo as claims |

Outras propriedades, como Issuer, Audience, IssuedAt e NotBefore, existem na API, mas não são configuradas explicitamente pelo professor nesta aula.

Não confundir Subject do descriptor, cujo tipo é ClaimsIdentity, com a claim registrada sub de JWT. Preencher Subject não significa necessariamente adicionar uma claim sub.

## 6. Expiração: UTC e AddMinutes

A primeira propriedade preenchida é Expires.

```csharp
Expires = DateTime.UtcNow.AddMinutes(_expirationTimeMinutes)
```

DateTime.UtcNow devolve a data e hora atuais em UTC. UTC é uma referência temporal comum, evitando que a validade dependa diretamente do fuso local configurado no servidor.

AddMinutes recebe um número de minutos e devolve um novo DateTime. A instância original não é alterada.

O professor exemplifica uma emissão às 7h30 e uma validade de dez minutos:

| Instante | Valor ilustrativo |
|---|---|
| Emissão | 07:30 UTC |
| Duração | 10 minutos |
| Expiração | 07:40 UTC |

Exemplo complementar com instante fixo, adequado para aprender e testar sem depender do relógio atual:

```csharp
var issuedAt = new DateTime(
    2024, 6, 1, 7, 30, 0, DateTimeKind.Utc);

var expires = issuedAt.AddMinutes(10);

Console.WriteLine(expires.ToString("O"));
// 2024-06-01T07:40:00.0000000Z
```

Os valores são exemplos, não datas de emissão observadas no CashFlow.

Quando o token for serializado, a biblioteca representará a expiração no payload pela claim exp, em segundos Unix, conforme estudado na aula 162.

**Complemento:** declarar exp não torna o token inutilizável após esse horário por si só. O validador precisa verificar a validade temporal. Configurações como ClockSkew podem permitir uma tolerância para diferenças de relógio. Em produção, a duração deve ser positiva, limitada e coerente com essa política.

## 7. SigningCredentials: chave e algoritmo

A segunda propriedade define a proteção criptográfica.

```csharp
SigningCredentials = new SigningCredentials(
    SecurityKey(),
    SecurityAlgorithms.HmacSha256Signature)
```

O construtor recebe um objeto SecurityKey e o identificador do algoritmo.

SecurityAlgorithms.HmacSha256Signature representa HMAC-SHA256. O JwtSecurityTokenHandler possui mapeamento de identificadores de algoritmo que permite representar essa escolha como HS256 no header JOSE.

O HMAC combina uma chave compartilhada e os segmentos codificados de header e payload. Produz um código de autenticação de mensagem que permite detectar alterações quando a verificação é realizada corretamente.

**Precisão:** HS256 é um MAC simétrico. Não é criptografia reversível e não torna o payload confidencial.

O professor inicialmente tenta passar a string de configuração diretamente ao construtor, mas o tipo exigido é SecurityKey. Por isso, cria um método auxiliar.

## 8. SymmetricSecurityKey e os bytes da chave

O método auxiliar é reconstruído da seguinte forma:

```csharp
private SymmetricSecurityKey SecurityKey()
{
    var key = Encoding.UTF8.GetBytes(_signingKey);

    return new SymmetricSecurityKey(key);
}
```

Encoding.UTF8.GetBytes transforma a string em uma sequência de bytes. SymmetricSecurityKey encapsula esses bytes como uma chave simétrica compatível com SigningCredentials.

```text
String recebida da configuração
    -> bytes UTF-8
    -> SymmetricSecurityKey
    -> SigningCredentials
```

A expressão SecurityKey() avalia o método e fornece seu resultado ao construtor. Tecnicamente, não está sendo passado um delegado ou uma referência para execução posterior.

A chave é simétrica porque a mesma informação secreta é necessária para gerar e verificar o HMAC. Qualquer componente com a chave deve ser considerado capaz de emitir tokens que usem esse segredo.

### Requisitos e cuidados — complemento

A RFC 7518 estabelece pelo menos 256 bits de chave para HS256. Isso corresponde a 32 bytes, não necessariamente 32 caracteres.

Exemplo para conferir a quantidade de bytes:

```csharp
int keyLength = Encoding.UTF8.GetByteCount(_signingKey);
```

Ter 32 bytes é uma exigência de tamanho, não uma garantia de entropia. Não utilizar palavras previsíveis, senhas humanas ou sequências repetidas como chave.

Em sistemas reais, gerar material aleatório por meio de um gerador criptograficamente seguro, armazená-lo como segredo e manter o mesmo procedimento de interpretação na emissão e validação.

Se o segredo for armazenado em Base64, existem dois contratos diferentes: utilizar os bytes do texto Base64 como chave ou decodificar o texto em bytes originais. A implementação da aula utiliza UTF-8 diretamente. Não trocar uma estratégia pela outra apenas em um dos lados.

Não registrar a chave em logs ou versionar um segredo de produção em appsettings.json. Configurações de desenvolvimento podem utilizar User Secrets, enquanto a implantação pode utilizar variáveis de ambiente protegidas ou um gerenciador de segredos.

O professor não escolhe a chave efetiva nesta aula.

## 9. Claims: nome e identificador do usuário

O professor cria uma lista de Claim.

Inicialmente considera nome e e-mail. Depois troca o e-mail pelo UserIdentifier, atribuindo a ele o tipo ClaimTypes.Sid.

```csharp
var claims = new List<Claim>
{
    new Claim(ClaimTypes.Name, user.Name),
    new Claim(ClaimTypes.Sid, user.UserIdentifier.ToString())
};
```

Uma Claim possui um tipo e um valor, além de possíveis metadados.

| Expressão | Responsabilidade |
|---|---|
| ClaimTypes.Name | Identificar a declaração de nome |
| user.Name | Valor dessa declaração |
| ClaimTypes.Sid | Tipo de declaração associado ao identificador de segurança |
| user.UserIdentifier.ToString() | Representação textual do Guid |

O professor utiliza ToString porque o construtor de Claim utilizado recebe o valor como string. Isso é uma transformação de representação, não uma alteração do identificador da entidade.

O nome é opcional para a finalidade apresentada: o professor comenta que pode ser removido. A identificação estável do usuário é necessária ao desenho de autenticação que o curso pretende implementar.

A lista final não contém e-mail, Password, hash de senha nem Role. A autorização por papéis continua sendo um assunto futuro.

## 10. ClaimTypes.Sid e nomes de claims no JWT

**Esclarecimento complementar importante.**

ClaimTypes é uma classe que disponibiliza constantes string para vários tipos de declarações .NET. Alguns valores são URIs. O professor escolhe Sid (Security Identifier) para armazenar o Guid do projeto.

O JwtSecurityTokenHandler pode aplicar mapeamento de claims na emissão e na leitura. Por isso, o nome da propriedade JSON observada no payload nem sempre será igual ao nome da constante C# ou ao seu valor literal.

Não presumir que ClaimTypes.Sid produzirá necessariamente uma propriedade JSON chamada sid. A versão e a configuração do handler devem ser verificadas quando a aplicação implementar a leitura do token.

Também não confundir o uso didático de ClaimTypes.Sid com um SID nativo do Windows ou com a claim sid utilizada em contextos OpenID Connect para identificar sessões.

Em um projeto que priorize interoperabilidade, uma alternativa comum é utilizar a claim registrada sub (subject) para a identidade:

```csharp
new Claim(
    JwtRegisteredClaimNames.Sub,
    user.UserIdentifier.ToString());
```

Essa é uma alternativa complementar, não a implementação do curso. As próximas aulas devem manter a compatibilidade entre o tipo utilizado na emissão e o tipo procurado na validação.

Também é possível utilizar tipos personalizados de claim, como o professor explica. Seus nomes precisam fazer parte de um contrato coerente, evitando colisões e ambiguidades.

## 11. ClaimsIdentity e Subject

A lista é utilizada para construir uma identidade:

```csharp
Subject = new ClaimsIdentity(claims)
```

ClaimsIdentity reúne declarações relacionadas a uma identidade. Quando utilizada no descriptor, fornece os dados que o handler incluirá no token.

Ela não representa automaticamente uma identidade autenticada de uma requisição HTTP. Criar uma ClaimsIdentity com dados de um objeto não prova sua origem nem sua validade. O contexto confiável de emissão precisa ser estabelecido pelo fluxo de cadastro ou autenticação.

O nome Subject representa uma propriedade do objeto SecurityTokenDescriptor. Não é uma instrução para adicionar necessariamente uma claim de nome sub.

## 12. JwtSecurityTokenHandler: CreateToken e WriteToken

Após descrever o token, o professor cria um handler:

```csharp
var tokenHandler = new JwtSecurityTokenHandler();

var securityToken = tokenHandler.CreateToken(tokenDescriptor);

return tokenHandler.WriteToken(securityToken);
```

CreateToken recebe o descriptor e devolve um SecurityToken. WriteToken serializa esse objeto no formato textual correspondente.

| Elemento | Tipo / responsabilidade |
|---|---|
| tokenDescriptor | Configuração da emissão |
| tokenHandler | Componente que cria e escreve tokens |
| securityToken | Objeto representando o token |
| WriteToken(...) | String serializada para transporte |

A biblioteca realiza as etapas de representação e proteção do token estudadas anteriormente. O caso de uso não precisa montar manualmente header.payload.signature.

CriarToken e WriteToken não verificam se o usuário pode acessar determinada despesa. A operação de geração depende de um chamador autorizado a emitir credenciais.

## 13. Implementação consolidada da aula

O código abaixo reúne os fragmentos narrados. Ajustar os namespaces e o nome do método de acordo com os arquivos reais do projeto.

```csharp
using CashFlow.Domain.Entities;
using CashFlow.Domain.Security.Tokens;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace CashFlow.Infrastructure.Security.Tokens;

public class JWTTokenGenerator : IAccessTokenGenerator
{
    private readonly int _expirationTimeMinutes;
    private readonly string _signingKey;

    public JWTTokenGenerator(
        int expirationTimeMinutes,
        string signingKey)
    {
        _expirationTimeMinutes = expirationTimeMinutes;
        _signingKey = signingKey;
    }

    public string Generate(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(
                ClaimTypes.Sid,
                user.UserIdentifier.ToString())
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Expires = DateTime.UtcNow
                .AddMinutes(_expirationTimeMinutes),

            SigningCredentials = new SigningCredentials(
                SecurityKey(),
                SecurityAlgorithms.HmacSha256Signature),

            Subject = new ClaimsIdentity(claims)
        };

        var tokenHandler = new JwtSecurityTokenHandler();

        var securityToken = tokenHandler
            .CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(securityToken);
    }

    private SymmetricSecurityKey SecurityKey()
    {
        var key = Encoding.UTF8.GetBytes(_signingKey);

        return new SymmetricSecurityKey(key);
    }
}
```

A reconstrução preserva a abordagem do professor. Não inclui código antecipado de DI, emissão no cadastro, validação de token ou autenticação HTTP.

### Fluxo consolidado

```text
Generate(User)
    |
    +--> Claim Name
    +--> Claim Sid (Guid como string)
    |
    v
ClaimsIdentity
    |
    v
SecurityTokenDescriptor
    +-- Subject
    +-- Expires
    +-- SigningCredentials
          +-- SymmetricSecurityKey
          +-- HMAC-SHA256
    |
    v
JwtSecurityTokenHandler.CreateToken
    |
    v
SecurityToken
    |
    v
JwtSecurityTokenHandler.WriteToken
    |
    v
string JWT
```

## 14. Integração futura e limites de segurança

A implementação da aula ainda precisa ser conectada ao contêiner de DI e ao fluxo que emite tokens. O professor anuncia essa etapa para a próxima aula.

**Complemento:** antes de emitir um token real, garantir que a identidade utilizada venha de um cadastro concluído ou de uma autenticação bem-sucedida. Não gerar credenciais com base em uma entidade User construída arbitrariamente pelo cliente.

Antes de aceitar requisições protegidas, configurar e testar, conforme o modelo de segurança:

- Algoritmos aceitos e chaves confiáveis.
- Validade temporal, incluindo a tolerância de relógio.
- Emissor e destinatário (Issuer/Audience), quando exigidos pelo contrato.
- Claims necessárias e seu mapeamento.
- Associação da identidade ao usuário existente e autorização dos recursos.

A aula não configura Issuer nem Audience. A ausência desses parâmetros no gerador precisa ser tratada de maneira coerente na futura configuração de emissão e validação; não desabilitar verificações indiscriminadamente para fazer um token passar.

O professor reforça que JWT assinado não torna o nome ou o identificador ilegíveis. Limitar o payload ao necessário e evitar dados pessoais desnecessários. Não inserir senhas, hashes de senha ou segredos no token.

Um token real também deve ser tratado como credencial. Não colá-lo em ferramentas públicas de decodificação. Para estudo, usar exemplos fictícios e ferramentas locais.

## 15. Exercícios de fixação e aplicação em outros projetos

1. Crie uma interface que recebe uma identidade e devolve um token textual em um projeto fictício.
2. Explique por que a chave e a validade são parâmetros configuráveis do construtor.
3. Calcule a expiração de um token emitido às 14h55 UTC com duração de vinte minutos.
4. Explique por que Encoding.UTF8.GetBytes é necessário neste exemplo.
5. Diferencie SecurityTokenDescriptor de SecurityToken e da string final.
6. Explique por que ClaimTypes.Sid não equivale necessariamente ao nome JSON sid.
7. Diferencie uma ClaimsIdentity construída para emissão de uma identidade autenticada pelo middleware.
8. Proponha um conjunto mínimo de claims para um sistema de tarefas.
9. Descreva como testar a emissão com uma chave exclusivamente de teste, incluindo expiração e integridade, sem expor tokens reais.

**Respostas orientadoras:** interfaces reduzem acoplamento; configurações podem variar por ambiente; 14h55 mais vinte minutos resulta em 15h15 UTC; UTF-8 converte a chave textual em bytes; descriptor descreve a emissão, SecurityToken representa o objeto e WriteToken produz a string; mapeamentos podem transformar nomes de claims; criar uma identidade não equivale a autenticar uma requisição; o payload deve conter apenas as informações necessárias.

## 16. Resultado e referências

Ao final da gravação, o professor conclui a função de geração de JWT com expiração configurável, chave simétrica, HMAC-SHA256, nome e identificador do usuário. Reorganiza a pasta de segurança da infraestrutura. Ainda não registra o gerador na DI, não configura a chave ou a duração efetiva, não integra a resposta de cadastro e não demonstra a geração de um token em execução.

Referências consultadas para os esclarecimentos técnicos:

- [SecurityTokenDescriptor — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/microsoft.identitymodel.tokens.securitytokendescriptor).
- [JwtSecurityTokenHandler.CreateToken — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/system.identitymodel.tokens.jwt.jwtsecuritytokenhandler.createtoken).
- [JwtSecurityTokenHandler.WriteToken — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/system.identitymodel.tokens.jwt.jwtsecuritytokenhandler.writetoken).
- [ClaimTypes — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/system.security.claims.claimtypes).
- [Código-fonte do JwtSecurityTokenHandler — IdentityModel](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/blob/dev/src/System.IdentityModel.Tokens.Jwt/JwtSecurityTokenHandler.cs), incluindo os mapeamentos de algoritmo e claims.
- [CryptoProviderFactory — IdentityModel](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/blob/dev/src/Microsoft.IdentityModel.Tokens/CryptoProviderFactory.cs), incluindo requisitos de tamanho de chave HMAC.

Leituras normativas complementares: [RFC 7518, seção 3.2](https://www.rfc-editor.org/rfc/rfc7518#section-3.2), [RFC 7519](https://www.rfc-editor.org/rfc/rfc7519) e [RFC 8725](https://www.rfc-editor.org/rfc/rfc8725).

**Conclusão:** a aula transforma o conhecimento conceitual de JWT em uma operação concreta de emissão, utilizando um contrato independente da biblioteca e uma implementação especializada na infraestrutura. O gerador descreve o conteúdo, a expiração e a proteção criptográfica e delega a criação e serialização ao IdentityModel. A configuração de DI, a integração e os testes serão tratados posteriormente.
