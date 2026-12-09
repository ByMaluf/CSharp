# Aula 168 — Autenticação JWT no ASP.NET Core: middlewares, esquemas e TokenValidationParameters

> **Objetivo:** configurar a autenticação JWT Bearer no ASP.NET Core, entender a diferença entre registro de serviços e pipeline HTTP e compreender os parâmetros que determinam a aceitação de um token.
>
> **Pré-requisitos:** [Aula 164 — Geração de JWT](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md), [Aula 165 — Configuração do gerador](165_Configuracao_JWT_ConfigurationBinder_GetValue_AddScoped_Factory_SigningKey_Expiracao.md) e [Aula 167 — Conclusão do login](167_Login_Repositorio_AsNoTracking_FirstOrDefaultAsync_Equals_Testes_Validacao_Benchmark.md).
>
> **Fonte:** transcrição de aproximadamente 12min17s, 290 linhas, conferida diretamente no TXT enviado. O professor instala Microsoft.AspNetCore.Authentication.JwtBearer na API, configura AddAuthentication e AddJwtBearer, acrescenta UseAuthentication antes de UseAuthorization, desabilita a validação de emissor e destinatário, define ClockSkew zero e fornece a chave simétrica utilizada na emissão.
>
> **Fidelidade:** os nomes das APIs foram corrigidos a partir de erros de transcrição. O código é uma reconstrução da narração, não uma cópia literal da tela. O caminho Settings:JWT:SigningKey acompanha a aula 165. O professor verifica o startup e a abertura do Swagger; não testa ainda um endpoint protegido. A seção de configuração mais rigorosa, as explicações sobre validação de algoritmos, proteção por políticas e segurança são complementos técnicos, não alterações realizadas no curso.

## 1. Por que configurar autenticação se já geramos JWT?

Até a aula 167, dois fluxos conseguiam emitir tokens:

- Cadastro: validar dados, gerar hash da senha, persistir o usuário e devolver nome e token.
- Login: localizar a conta, verificar a senha por BCrypt.Verify e devolver nome e token.

Isso significa que a aplicação consegue emitir uma credencial. Ainda não significa que a aplicação consiga reconhecer essa credencial em uma requisição posterior.

A etapa atual fornece o mecanismo de autenticação das chamadas HTTP.

```text
Emissão:
  Cadastro ou login -> IAccessTokenGenerator -> JWT

Uso posterior:
  Cliente -> requisição HTTP com JWT
          -> autenticação Bearer
          -> identidade autenticada
          -> autorização
          -> operação protegida
```

Autenticação verifica a credencial e estabelece uma identidade. Autorização determina se essa identidade pode executar uma operação. No CashFlow, ambas serão necessárias para vincular despesas aos usuários e restringir determinadas funcionalidades.

A aula menciona logout como retorno a um estado em que o cliente precisa se autenticar. Em um modelo Bearer, apagar o token no cliente não necessariamente revoga uma cópia do token que ainda esteja válida. Revogação e gerenciamento de sessões são assuntos complementares e não são implementados aqui.

## 2. Instalar o pacote JwtBearer na API

O professor abre Manage NuGet Packages no projeto CashFlow.API, seleciona Browse e instala:

```text
Microsoft.AspNetCore.Authentication.JwtBearer
```

Alternativa complementar pelo CLI, a partir do diretório source:

```sh
dotnet add CashFlow.API package Microsoft.AspNetCore.Authentication.JwtBearer
```

A versão exata não é informada. Escolher uma versão compatível com o TargetFramework da API e com as dependências IdentityModel existentes; não presumir que a versão mais recente do pacote seja compatível com qualquer projeto do curso.

É importante distinguir os pacotes utilizados:

| Pacote | Camada no curso | Finalidade |
|---|---|---|
| System.IdentityModel.Tokens.Jwt | Infrastructure | Construção e serialização do JWT |
| Microsoft.AspNetCore.Authentication.JwtBearer | API | Integração da autenticação Bearer com o pipeline HTTP |

O handler JwtBearer é especializado em receber e validar credenciais JWT nas requisições. A interface IAccessTokenGenerator permanece responsável pela emissão.

## 3. Program.cs: registro de serviços versus pipeline

O modelo de hospedagem utilizado pelo curso possui duas etapas diferentes.

```csharp
var builder = WebApplication.CreateBuilder(args);

// Registrar e configurar serviços em builder.Services.

var app = builder.Build();

// Configurar os middlewares em app.

// Mapear endpoints e executar a aplicação.
app.Run();
```

AddAuthentication e AddJwtBearer configuram serviços e esquemas antes de Build. UseAuthentication e UseAuthorization inserem as operações correspondentes no pipeline da aplicação construída.

O professor já possuía UseAuthorization no Program.cs. Acrescenta UseAuthentication imediatamente antes dela.

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

### Por que a ordem importa?

A autorização geralmente precisa conhecer a identidade estabelecida pela autenticação.

```text
Requisição HTTP
    -> seleção de rota
    -> autenticação: estabelecer identidade
    -> autorização: avaliar política do endpoint
    -> execução da ação, se permitida
```

A documentação do ASP.NET Core estabelece a ordem relativa de autenticação e autorização; quando houver CORS, seu middleware deve ser posicionado adequadamente antes desses dois componentes.

O modelo WebApplication também pode inserir automaticamente determinados middlewares em situações específicas. O curso utiliza chamadas explícitas, úteis para controlar a ordem.

**Atenção:** configurar esses middlewares não significa tornar todos os endpoints protegidos automaticamente. A exigência de autenticação depende das políticas e dos metadados de autorização. A aula seguinte introduzirá a proteção de endpoints. Cadastro e login precisam continuar acessíveis a solicitações não autenticadas quando esse for o contrato da aplicação.

## 4. AddAuthentication e esquemas

O professor configura dois esquemas padrão em uma expressão lambda:

```csharp
builder.Services.AddAuthentication(config =>
{
    config.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;

    config.DefaultChallengeScheme =
        JwtBearerDefaults.AuthenticationScheme;
});
```

Namespace:

```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
```

Um esquema associa um nome a um handler de autenticação e às respectivas opções. JwtBearerDefaults.AuthenticationScheme utiliza o nome convencional Bearer.

| Propriedade | Responsabilidade |
|---|---|
| DefaultAuthenticateScheme | Esquema utilizado quando a autenticação é solicitada sem nome explícito |
| DefaultChallengeScheme | Esquema utilizado para desafiar uma solicitação que precisa de autenticação |

O challenge é uma resposta à ausência de credenciais aceitas em uma operação protegida. No esquema JWT Bearer, normalmente resulta em HTTP 401, com o desafio WWW-Authenticate adequado. O tratamento de uma identidade autenticada sem permissão normalmente resulta em HTTP 403.

O parâmetro config da lambda representa AuthenticationOptions. É um objeto de configuração, não um IConfiguration nem o IServiceProvider da factory estudada na aula 165.

Uma aplicação pode registrar diferentes esquemas, como cookies e Bearer. Os padrões evitam precisar especificar o esquema em toda operação, quando a política padrão é suficiente.

## 5. AddJwtBearer: configurar o handler

O professor encadeia AddJwtBearer ao resultado de AddAuthentication:

```csharp
builder.Services
    .AddAuthentication(config =>
    {
        config.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        config.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(config =>
    {
        config.TokenValidationParameters =
            new TokenValidationParameters
            {
                // Parâmetros de validação.
            };
    });
```

O primeiro config representa AuthenticationOptions; o segundo representa JwtBearerOptions. O nome da variável não determina seu tipo: o tipo é inferido a partir da assinatura do método.

TokenValidationParameters pertence ao namespace Microsoft.IdentityModel.Tokens.

A API passa a dispor de um handler capaz de interpretar a credencial Bearer e aplicar os critérios de validação configurados.

Exemplo complementar de requisição, com rota e token fictícios:

```http
GET /api/expenses HTTP/1.1
Host: api.example.com
Authorization: Bearer TOKEN-DE-EXEMPLO
```

O cliente não envia a senha do usuário nessa chamada. A chave secreta utilizada na emissão também não é enviada: permanece na infraestrutura confiável.

Ao receber e aceitar a credencial, o mecanismo pode estabelecer um ClaimsPrincipal acessível por HttpContext.User. Uma claim presente em um JWT meramente decodificado não deve ser tratada como identidade confiável.

## 6. TokenValidationParameters: configuração da aula

O professor preenche quatro propriedades:

| Propriedade | Valor demonstrado | Finalidade |
|---|---|---|
| ValidateIssuer | false | Não comparar a claim iss com emissores esperados |
| ValidateAudience | false | Não comparar a claim aud com destinatários esperados |
| ClockSkew | new TimeSpan(0) | Remover tolerância temporal |
| IssuerSigningKey | SymmetricSecurityKey | Fornecer a chave para verificação da proteção criptográfica |

O gerador da aula 164 não configura Issuer nem Audience. Por isso, o professor desativa essas verificações para acompanhar o formato que já está emitindo.

**Atenção:** essa decisão didática não significa que validar emissor e destinatário seja desnecessário em sistemas reais. Também não significa desativar toda validação de assinatura ou validade temporal.

A narração não acrescenta explicitamente ValidateLifetime, RequireExpirationTime, RequireSignedTokens, ValidateIssuerSigningKey ou ValidAlgorithms. O comportamento das propriedades omitidas depende dos padrões da biblioteca e da versão instalada.

## 7. Issuer e Audience

O professor explica Issuer como quem emitiu o token e Audience como o software para o qual o token se destina.

### Issuer (iss)

A claim iss identifica o emissor. Quando a validação está habilitada, a API verifica se o token declara um emissor aceito conforme sua configuração de confiança.

### Audience (aud)

A claim aud identifica o destinatário ou os destinatários pretendidos. Em um token de acesso, geralmente representa a API ou o recurso protegido para o qual a credencial foi emitida.

O professor utiliza exemplos como CashFlow API e CashFlow App. É necessário distinguir a aplicação cliente que apresenta o token do recurso que deve aceitá-lo. Um aplicativo móvel ou site pode obter um token destinado à mesma API; isso não exige que aud identifique cada cliente.

A RFC de JWT permite representar aud como uma string ou uma coleção de strings.

### Por que não são apenas textos dispensáveis?

Imagine duas APIs que compartilham acidentalmente uma chave de assinatura:

```text
Token emitido para API A
     -> assinatura válida para a chave compartilhada
     -> API B deveria verificar se também é destinatária
```

Validar aud ajuda a evitar aceitar uma credencial destinada a outro recurso. Validar iss ajuda a restringir emissores aceitos no contexto das chaves confiáveis.

Essas verificações não substituem a assinatura: um atacante pode escrever qualquer texto em um payload não autenticado. A segurança depende da combinação entre validação criptográfica e regras de aceitação das claims.

A documentação oficial de autenticação JWT Bearer recomenda validar emissor, destinatário, assinatura e expiração conforme o contrato. No curso, ValidateIssuer e ValidateAudience ficam desativados; preservar essa distinção para reproduzir a aula sem confundi-la com uma configuração recomendada de produção.

## 8. ClockSkew: tolerância temporal, não sincronização de relógio

O professor configura:

```csharp
ClockSkew = new TimeSpan(0)
```

A forma equivalente e mais expressiva é:

```csharp
ClockSkew = TimeSpan.Zero
```

TimeSpan representa uma duração. Nesse construtor, zero corresponde a zero ticks e, portanto, uma duração nula.

A propriedade ClockSkew determina a margem de tolerância utilizada durante a verificação das condições temporais de um token, como exp e nbf.

A documentação de Microsoft.IdentityModel.Tokens informa que DefaultClockSkew é 300 segundos (cinco minutos).

Exemplo ilustrativo de um token cuja expiração é 12:00 UTC:

| Horário da verificação | ClockSkew zero | ClockSkew de 5 minutos |
|---|---|---|
| 11:59 | Dentro da validade temporal | Dentro da validade temporal |
| 12:01 | Expirado | Pode continuar aceito pela tolerância |
| 12:06 | Expirado | Expirado |

A tabela pressupõe as demais verificações satisfeitas e ausência de outras condições temporais impeditivas.

**Correção técnica:** definir ClockSkew zero não corrige relógios nem sincroniza servidores. Remove a margem de tolerância; divergências entre os relógios de emissão e validação podem provocar rejeições. Utilizar relógios sincronizados e definir uma tolerância coerente com a arquitetura.

O token emitido na aula 165 tem duração configurada de 1.000 minutos no ambiente de desenvolvimento. A propriedade ClockSkew não altera exp no payload nem modifica essa duração de emissão: apenas influencia sua aceitação.

## 9. IssuerSigningKey: a mesma chave da emissão

O gerador da aula 164 cria uma chave simétrica a partir da string configurada:

```csharp
var key = Encoding.UTF8.GetBytes(_signingKey);
return new SymmetricSecurityKey(key);
```

Para verificar um JWT protegido com HMAC-SHA256, o servidor precisa da mesma sequência de bytes utilizada na emissão.

O professor recupera a configuração em Program.cs:

```csharp
var signingKey = builder.Configuration
    .GetValue<string>("Settings:JWT:SigningKey");
```

Depois fornece a chave ao validador:

```csharp
IssuerSigningKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(signingKey!))
```

A configuração precisa coincidir em valor e interpretação. Se a emissão utiliza os bytes UTF-8 da string, não decodificar Base64 somente na validação, por exemplo.

O operador ! apenas suprime uma advertência de nulabilidade; não garante que o segredo foi configurado. Conforme a aula 165, é preferível verificar antecipadamente sua existência e tamanho, sem imprimir o valor secreto.

HS256 é HMAC com chave compartilhada. A mesma informação secreta permite gerar e verificar o MAC. Quem possui a chave pode produzir credenciais válidas nesse modelo, portanto a chave deve ser protegida e não pode ser enviada aos clientes.

**Precisão adicional:** IssuerSigningKey fornece a chave de verificação. A propriedade ValidateIssuerSigningKey controla verificações adicionais da chave utilizada; não deve ser confundida com uma opção que simplesmente liga ou desliga toda a verificação da assinatura.

## 10. Implementação consolidada conforme a aula

O trecho abaixo reconstrói as alterações demonstradas em Program.cs. Preservar os registros e middlewares existentes do projeto.

```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Registros existentes da API e das demais camadas.

var signingKey = builder.Configuration
    .GetValue<string>("Settings:JWT:SigningKey");

builder.Services
    .AddAuthentication(config =>
    {
        config.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        config.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(config =>
    {
        config.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = new TimeSpan(0),
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(signingKey!))
            };
    });

var app = builder.Build();

// Configurações existentes do pipeline.

app.UseAuthentication();
app.UseAuthorization();

// Preservar MapControllers, migrations e demais etapas existentes.

app.Run();
```

Este é um fragmento contextual, não um Program.cs independente pronto para substituir todos os registros e configurações do CashFlow.

O professor mantém UseAuthorization, que já existia. Não demonstra uma nova chamada explícita AddAuthorization nesta gravação. Caso a aplicação não tenha os serviços de autorização registrados por sua configuração MVC ou por outro registro, eles precisam ser adicionados.

## 11. Complemento: configuração mais rigorosa

Para uma aplicação que exige emissor e destinatário específicos, alinhar os dois lados do contrato.

Na emissão, acrescentar ao SecurityTokenDescriptor:

```csharp
Issuer = "CashFlow",
Audience = "CashFlow.API",
```

Os identificadores acima são ilustrativos. Em uma implantação real, escolher valores estáveis e coerentes com o modelo de confiança, preferencialmente por configuração.

Na validação, pode-se configurar explicitamente:

```csharp
config.TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidIssuer = "CashFlow",

    ValidateAudience = true,
    ValidAudience = "CashFlow.API",

    ValidateLifetime = true,
    RequireExpirationTime = true,

    RequireSignedTokens = true,
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes(signingKey!)),

    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
    ClockSkew = TimeSpan.Zero
};
```

Esse exemplo pressupõe que a chave já foi validada, que a versão da biblioteca suporta as propriedades indicadas e que o gerador produz tokens HS256 com as claims iss e aud correspondentes. Não é a implementação executada na aula.

Não habilitar essas comparações sem ajustar também a emissão: tokens antigos do curso que não possuem essas claims poderão ser rejeitados, corretamente segundo a nova política.

Restringir algoritmos aceitos é útil para evitar aceitar mecanismos fora do contrato. Ainda é necessário proteger os segredos, validar o identificador da conta conforme o domínio e aplicar autorização por recurso. Em produção, avaliar a adoção de um provedor de identidade e protocolos padronizados de emissão, em vez de pressupor que o gerador didático cobre todos os requisitos.

## 12. Autenticação não protege automaticamente cada endpoint

Exemplo complementar de como os conceitos se relacionam com um controller:

```csharp
using Microsoft.AspNetCore.Authorization;

[Authorize]
[HttpGet]
public IActionResult GetExpenses()
{
    // Executar o caso de uso autorizado.
    return Ok();
}
```

A anotação acima representa um exemplo futuro, não uma alteração da gravação.

Sem uma credencial aceita, uma operação que exige autenticação normalmente retorna 401. Com uma identidade autenticada que não atende à política, normalmente retorna 403.

Uma operação com acesso anônimo não exige uma credencial válida apenas porque UseAuthentication está no pipeline. É preciso configurar metadados de autorização ou uma política de fallback quando se deseja proteção global.

O JWT atual possui nome e identificador conforme a aula 164. Não há evidência de claim de role nem de autorização por papéis implementada nesta aula.

## 13. Teste realizado pelo professor

O professor executa a API com F5 e observa:

1. A leitura bem-sucedida da signing key.
2. A passagem por builder.Build().
3. A continuação da inicialização.
4. A abertura do Swagger.

A conclusão narrada é que a configuração foi acrescentada sem impedir a inicialização da aplicação.

Não há demonstração de envio de token válido, adulterado ou expirado a um endpoint protegido. A abertura do Swagger não comprova a efetividade da política de autenticação.

Testes sugeridos para a próxima etapa:

| Cenário | Resultado esperado para endpoint protegido |
|---|---|
| Sem token | 401 |
| Token com assinatura inválida | 401 |
| Token expirado além da tolerância | 401 |
| Token válido, autorização satisfeita | Execução da operação |
| Token válido, autorização insuficiente | 403 |
| Token de outro emissor ou destinatário | Rejeição quando as respectivas verificações estiverem habilitadas |

Esses casos são propostas de teste, não resultados observados nesta aula.

## 14. Exercícios e revisão

1. Diferencie AddAuthentication, AddJwtBearer, UseAuthentication e UseAuthorization.
2. Explique por que a autenticação deve preceder a autorização.
3. Diferencie DefaultAuthenticateScheme e DefaultChallengeScheme.
4. Explique por que a chave precisa possuir a mesma representação em bytes na emissão e validação.
5. Identifique a diferença entre iss e aud.
6. Explique por que ClockSkew zero não sincroniza relógios.
7. Descreva o comportamento de um endpoint público e de um endpoint com Authorize.
8. Proponha testes que rejeitem tokens expirados, adulterados e emitidos para outro recurso.
9. Explique por que abrir o Swagger não é suficiente para confirmar a segurança da configuração.

**Respostas orientadoras:** os métodos Add registram serviços e opções; os métodos Use integram componentes ao pipeline; a autorização utiliza a identidade autenticada; a chave simétrica precisa coincidir em bytes; iss identifica o emissor e aud os destinatários; ClockSkew controla tolerância; a proteção depende de políticas; testes precisam enviar credenciais com diferentes condições de validade.

### Referências consultadas para os esclarecimentos

- [Configurar autenticação JWT Bearer — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0)
- [Middleware ASP.NET Core — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/?view=aspnetcore-10.0)
- [Visão geral de autenticação — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/security/authentication)
- [TokenValidationParameters — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/microsoft.identitymodel.tokens.tokenvalidationparameters)
- [DefaultClockSkew — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/microsoft.identitymodel.tokens.tokenvalidationparameters.defaultclockskew)
- [ValidateIssuerSigningKey — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/microsoft.identitymodel.tokens.tokenvalidationparameters.validateissuersigningkey)

Leituras normativas complementares: [RFC 7519](https://www.rfc-editor.org/rfc/rfc7519) e [RFC 8725](https://www.rfc-editor.org/rfc/rfc8725).

**Conclusão:** a aula estabelece o mecanismo de autenticação JWT Bearer na API, separando a emissão de credenciais da aceitação de credenciais recebidas. O professor configura esquemas padrão, chave simétrica, tolerância temporal e verificações compatíveis com o token atual. O startup foi demonstrado, mas a proteção e os testes de endpoints ficam para a próxima aula. Os fragmentos reconstruídos não foram compilados independentemente.
