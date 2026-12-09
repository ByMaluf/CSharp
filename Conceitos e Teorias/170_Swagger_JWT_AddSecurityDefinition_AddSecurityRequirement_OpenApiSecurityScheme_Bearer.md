# Aula 170 — Swagger com JWT: AddSecurityDefinition, AddSecurityRequirement e Bearer Token

> **Objetivo:** compreender como documentar um esquema de segurança no OpenAPI e configurar o Swagger UI para enviar tokens JWT nas requisições a endpoints protegidos.
>
> **Pré-requisitos:** [Aula 168 — Autenticação JWT Bearer](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md) e [Aula 169 — Proteção de endpoints](169_Protecao_Endpoints_Authorize_Controller_Action_Bearer_Token_Postman_HTTP401.md).
>
> **Fonte:** transcrição de aproximadamente 8min32s fornecida pelo aluno. O professor modifica AddSwaggerGen em Program.cs, define um esquema do tipo ApiKey no cabeçalho Authorization, acrescenta um requisito global de segurança, utiliza o botão Authorize e demonstra chamadas com e sem token.
>
> **Fidelidade:** a transcrição confirma as cinco propriedades Name, Description, In, Scheme e Type, além da referência ao esquema em AddSecurityRequirement. O identificador "Bearer", o texto integral da descrição e a expressão da coleção vazia são reconstruções didáticas. A versão exata do Swashbuckle não é informada; a sintaxe principal corresponde à API clássica com Microsoft.OpenApi.Models. Os exemplos de HTTP Bearer nativo, documentação por operação e compatibilidade com Swashbuckle v10 são complementos, conferidos na especificação OpenAPI e na documentação do Swashbuckle. Os exemplos não foram compilados independentemente. Credenciais e tokens da demonstração não são reproduzidos.

## 1. O problema: endpoints protegidos sem opção de autenticação no Swagger

Na aula 169, o professor acrescentou [Authorize] ao controller de despesas. A API passou a rejeitar requisições anônimas para essas operações.

O Postman já permitia enviar um token pela aba Authorization. O Swagger UI, entretanto, ainda não possuía um mecanismo configurado para apresentar a credencial.

Isso produz dois comportamentos distintos:

- A API sabe validar JWT e exigir autenticação.
- A interface de documentação ainda não sabe como fornecer o JWT nas chamadas.

A ausência de um botão na interface não indica defeito no middleware de autenticação. A configuração que falta está na descrição da segurança do contrato da API.

O objetivo desta aula é tornar o Swagger capaz de enviar:

```http
Authorization: Bearer TOKEN-DE-EXEMPLO
```

O valor acima é um marcador fictício, não um token válido.

## 2. OpenAPI, Swagger UI e Swashbuckle

**Fundamentação complementar.**

Os termos são relacionados, mas não equivalentes.

| Componente | Responsabilidade |
|---|---|
| OpenAPI | Especificação para descrever operações, parâmetros, respostas e mecanismos de segurança de uma API HTTP |
| Swagger UI | Interface interativa que interpreta essa descrição e permite enviar requisições |
| Swashbuckle.AspNetCore | Biblioteca que gera e disponibiliza a documentação OpenAPI e pode integrar Swagger UI ao ASP.NET Core |
| JwtBearerHandler | Componente do servidor que autentica as credenciais JWT recebidas |

Quando o professor configura AddSwaggerGen, ele modifica a descrição utilizada pela ferramenta cliente. Não altera o mecanismo criptográfico que emite ou valida tokens.

```text
Program.cs / AddSwaggerGen
          |
          v
Documento OpenAPI
          |
          v
Swagger UI: botão Authorize
          |
          v
Requisição com Authorization
          |
          v
API: autenticação e autorização reais
```

Essa separação é importante: remover o botão do Swagger não desprotege a API, e exibir um cadeado na interface não protege um endpoint que esteja sem autorização no servidor.

## 3. AddSwaggerGen e a expressão lambda

O professor abre Program.cs e modifica o registro existente:

```csharp
builder.Services.AddSwaggerGen(config =>
{
    // Configurações da documentação OpenAPI.
});
```

Na API clássica do Swashbuckle, config é um objeto SwaggerGenOptions. A lambda permite ajustar as opções utilizadas pelo gerador da documentação.

O registro precisa permanecer antes de builder.Build(). Se AddSwaggerGen já contém outras configurações, preservá-las em vez de substituí-las indiscriminadamente.

Os dois métodos acrescentados na aula são:

- AddSecurityDefinition: declara o mecanismo de segurança disponível.
- AddSecurityRequirement: relaciona uma exigência de segurança ao mecanismo declarado.

Definir um esquema e declarar onde ele se aplica são operações diferentes.

## 4. AddSecurityDefinition: declarar o esquema

O método recebe um identificador textual e um objeto OpenApiSecurityScheme.

Reconstrução da abordagem ensinada:

```csharp
config.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
{
    Name = "Authorization",
    Description = "Informe Bearer, um espaço e o token JWT. " +
                  "Exemplo: Bearer TOKEN-DE-EXEMPLO",
    In = ParameterLocation.Header,
    Scheme = "Bearer",
    Type = SecuritySchemeType.ApiKey
});
```

O identificador Bearer é um nome da definição dentro do documento OpenAPI. Deve ser reutilizado na referência do requisito. Não é necessariamente o nome do cabeçalho nem uma instrução automática para prefixar o valor.

Na abordagem do professor, a configuração representa a credencial como um valor textual de cabeçalho utilizando o tipo ApiKey, embora a credencial efetiva da aplicação seja JWT Bearer.

O termo API key aqui é o tipo do esquema de documentação. O servidor continua utilizando a autenticação JWT Bearer configurada na aula 168.

## 5. As cinco propriedades de OpenApiSecurityScheme

| Propriedade | Valor reconstruído | Finalidade |
|---|---|---|
| Name | Authorization | Nome do cabeçalho no esquema ApiKey |
| Description | Instrução de preenchimento | Orientar o usuário na interface |
| In | ParameterLocation.Header | Indicar a localização da credencial |
| Scheme | Bearer | Valor preenchido pelo professor |
| Type | SecuritySchemeType.ApiKey | Declarar um esquema ApiKey no OpenAPI |

### Name e In

Em um esquema ApiKey, Name identifica o parâmetro que transporta a credencial. Como In indica Header, o nome Authorization corresponde ao cabeçalho HTTP.

ParameterLocation é um enum que permite expressar localizações previstas pelo modelo, como Header e Query.

O curso escolhe o cabeçalho. Para tokens Bearer, esse é o mecanismo convencional de apresentação. Não utilizar parâmetros de URL para transmitir tokens de acesso indiscriminadamente.

### Description

O texto explica que a pessoa deve digitar Bearer, um espaço e, em seguida, o token.

A descrição orienta o preenchimento; não acrescenta automaticamente o prefixo, não valida o JWT e não modifica a segurança do servidor.

### Scheme e Type

**Esclarecimento técnico:** na especificação OpenAPI 3.0, Scheme é uma propriedade destinada ao tipo http. Ao definir Type como ApiKey, não se deve esperar que Scheme transforme automaticamente o valor em uma autenticação HTTP Bearer.

O Swagger UI trata a credencial ApiKey como valor textual do cabeçalho. É por isso que, no procedimento demonstrado, a pessoa precisa inserir o prefixo Bearer manualmente.

A definição HTTP Bearer nativa é apresentada como alternativa na seção 10.

## 6. AddSecurityRequirement: utilizar a definição

Depois de declarar o esquema, o professor acrescenta uma referência a ele por AddSecurityRequirement.

Reconstrução compatível com a API clássica do Swashbuckle e Microsoft.OpenApi 1.x:

```csharp
config.AddSecurityRequirement(new OpenApiSecurityRequirement
{
    {
        new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = "Bearer"
            }
        },
        Array.Empty<string>()
    }
});
```

O identificador Id deve corresponder exatamente à definição declarada em AddSecurityDefinition.

O professor chama atenção para as chaves adicionais. Elas não são um detalhe arbitrário: OpenApiSecurityRequirement funciona como uma coleção associativa.

A entrada possui uma chave e um valor:

- Chave: referência ao esquema de segurança.
- Valor: coleção de strings associada ao requisito.

Na especificação OpenAPI 3.0, esquemas como ApiKey e HTTP Bearer utilizam uma lista vazia nesse ponto. Para OAuth 2.0 e OpenID Connect, essa lista pode identificar scopes necessários.

A lista vazia não significa que o token seja opcional, que o usuário não tenha permissões ou que a API dispense a validação.

### Inicializador de coleção versus inicializador de objeto

O código utiliza duas formas de inicialização de C#.

```csharp
new OpenApiReference
{
    Type = ReferenceType.SecurityScheme,
    Id = "Bearer"
}
```

Esse é um inicializador de objeto: atribui valores às propriedades.

```csharp
new Dictionary<string, int>
{
    { "A", 1 },
    { "B", 2 }
};
```

Esse é um inicializador de coleção associativa: fornece pares de chave e valor. Conceitualmente, a chave extra observada pelo professor em OpenApiSecurityRequirement segue esse padrão.

Assim, o objeto de referência é a chave e Array.Empty<string>() é o valor da entrada.

## 7. Implementação consolidada conforme a aula

Fragmento de Program.cs, preservando o estilo e as APIs clássicas utilizados pelo professor:

```csharp
using Microsoft.OpenApi.Models;

// Preservar os demais registros de builder.Services.

builder.Services.AddSwaggerGen(config =>
{
    config.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "JWT Authorization no header. " +
                      "Digite Bearer, um espaço e o token. " +
                      "Exemplo: Bearer TOKEN-DE-EXEMPLO",
        In = ParameterLocation.Header,
        Scheme = "Bearer",
        Type = SecuritySchemeType.ApiKey
    });

    config.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
```

O texto da descrição e a sintaxe da coleção vazia são reconstruídos; não se afirma que sejam idênticos aos apresentados na tela.

O fragmento pressupõe que o projeto já possui as dependências e a configuração de Swagger utilizadas nas aulas anteriores. Não substitui a configuração de autenticação, o mapeamento de controllers ou a execução de migrations.

### Representação OpenAPI equivalente

Exemplo parcial em YAML, omitindo os outros elementos do documento:

```yaml
components:
  securitySchemes:
    Bearer:
      type: apiKey
      name: Authorization
      in: header
      description: Informe Bearer seguido de um espaço e do JWT.

security:
  - Bearer: []
```

Scheme foi omitido nessa representação porque não é um campo aplicável ao esquema ApiKey na OpenAPI 3.0.

A declaração em components define o esquema. A seção security indica que o esquema é utilizado como requisito global do documento.

## 8. Teste pelo Swagger UI

O professor inicia a API e observa que aparece o botão Authorize.

O procedimento demonstrado é:

1. Executar o endpoint de login e obter um JWT.
2. Copiar o token retornado.
3. Clicar no botão Authorize.
4. Informar Bearer, um espaço e o token no campo apresentado.
5. Clicar em Authorize na janela.
6. Fechar a janela com Close.
7. Executar uma chamada a um endpoint protegido.

Exemplo de valor para o campo, exclusivamente ilustrativo:

```text
Bearer HEADER.PAYLOAD.SIGNATURE
```

O Swagger UI passa a incluir a credencial nas operações que utilizam o esquema declarado.

O cadeado fechado sinaliza que uma credencial foi fornecida à interface. Não é uma confirmação independente de que o token tenha assinatura válida, esteja dentro da validade ou satisfaça as permissões da API.

### Resultados narrados

| Cenário | Resultado observado |
|---|---|
| Login com credenciais corretas | Nome e token retornados |
| GET de despesas com token | Breakpoint da action atingido; nenhuma despesa disponível segundo o professor |
| POST com token | Breakpoint atingido; HTTP 400 observado |
| GET após remover o token | HTTP 401 |
| GET após informar o token novamente | Breakpoint atingido |

O professor inicialmente esperava HTTP 500 no POST, devido ao problema de associação UserId explicado na aula 169. Entretanto, corrige sua fala e informa que ocorreu HTTP 400 porque não havia alterado os dados do request.

Não é possível identificar a regra específica que provocou o 400 apenas pela transcrição. O teste demonstra que a solicitação chegou ao endpoint, não que uma despesa foi criada com sucesso.

Também não é lido explicitamente o status numérico do GET sem despesas. Não atribuir um código específico a esse resultado sem confirmação.

## 9. Logout do Swagger não é revogação do JWT

Na janela Authorize, o professor clica em Logout. A interface deixa de utilizar a credencial configurada e o cadeado aparece aberto.

A chamada protegida seguinte retorna 401 porque não possui o token necessário.

**Complemento:** esse Logout remove a credencial da ferramenta cliente. Não revoga o JWT no servidor por si só.

```text
Logout no Swagger UI
    -> remover credencial das chamadas futuras
    -> GET sem Authorization
    -> HTTP 401

Revogação no servidor
    -> mecanismo adicional de invalidação
    -> token anterior deixa de ser aceito segundo a política
```

O professor volta a informar o mesmo token e a chamada alcança a action novamente. Isso é consistente com a remoção local da credencial, sem demonstração de revogação no servidor.

O curso não implementa blacklist, revogação, refresh token ou encerramento de sessões nesta aula.

## 10. Alternativa complementar: esquema HTTP Bearer nativo

OpenAPI 3.0 oferece um tipo http com scheme bearer. Essa representação descreve diretamente o mecanismo de autenticação que a API utiliza.

Em vez de ApiKey, pode-se declarar:

```csharp
config.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
{
    Type = SecuritySchemeType.Http,
    Scheme = "bearer",
    BearerFormat = "JWT",
    Description = "Informe somente o token JWT, sem o prefixo Bearer."
});
```

Manter o requisito que referencia o identificador Bearer, utilizando a sintaxe correspondente à versão instalada.

BearerFormat é uma indicação informativa do formato esperado do token. Não ativa validação de JWT nem determina o algoritmo criptográfico.

Com o esquema HTTP Bearer, o Swagger UI normalmente acrescenta o prefixo Bearer ao cabeçalho. Portanto, o usuário informa apenas o JWT no campo da interface.

| Aspecto | Abordagem do professor | Alternativa HTTP Bearer |
|---|---|---|
| Type | ApiKey | Http |
| Identificação do mecanismo | Valor textual de cabeçalho | Esquema HTTP bearer |
| Valor inserido na interface | Bearer TOKEN | TOKEN |
| Prefixo Bearer | Fornecido manualmente | Acrescentado pela interface |
| Validação no servidor | JwtBearerHandler | Mesmo JwtBearerHandler |

A segunda representação é mais fiel ao mecanismo de autenticação utilizado. Ela é um complemento técnico, não uma substituição silenciosa do código da aula.

Em ambos os casos, o cabeçalho esperado pela API é Authorization: Bearer TOKEN.

## 11. Compatibilidade de versões: Swashbuckle clássico e v10

**Complemento verificado na documentação oficial.**

O código ensinado utiliza o modelo clássico de OpenApiReference e Microsoft.OpenApi.Models. A versão instalada pelo professor não é informada.

O Swashbuckle.AspNetCore v10 introduziu alterações importantes ao adotar Microsoft.OpenApi 2.x. Entre elas, a mudança de namespace e a forma de referenciar esquemas em AddSecurityRequirement.

Para a API do Swashbuckle v10, uma configuração equivalente com HTTP Bearer utiliza o seguinte padrão:

```csharp
using Microsoft.OpenApi;

builder.Services.AddSwaggerGen(config =>
{
    const string schemeId = "Bearer";

    config.AddSecurityDefinition(schemeId, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Informe somente o token JWT."
    });

    config.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(schemeId, document)]
                = new List<string>()
        });
});
```

Não combinar os dois exemplos no mesmo registro. Selecionar a sintaxe correspondente às dependências reais e conferir a documentação da versão instalada, especialmente se utilizar versões posteriores.

Para investigar erros de compilação, consultar o arquivo csproj e as dependências transitivas. Exemplos de comandos complementares:

```sh
dotnet list CashFlow.API package --include-transitive
```

Não atualizar pacotes indiscriminadamente apenas para reproduzir uma aula antiga. Preservar compatibilidade com o TargetFramework e o restante da solução.

Nenhum desses ajustes de versão foi realizado pelo professor nesta gravação.

## 12. Requisito global versus segurança de cada operação

A chamada AddSecurityRequirement utilizada na aula declara um requisito de segurança global na documentação.

Isso pode fazer com que a interface apresente a exigência de credenciais também em operações públicas, como login e cadastro.

A API real não passa a exigir autenticação nesses endpoints apenas por causa do OpenAPI.

Para representar com maior precisão a proteção de cada operação, uma abordagem complementar consiste em configurar requisitos por operação, por exemplo, com um IOperationFilter que considere os metadados de autorização das actions, controllers e políticas efetivas.

Também é possível declarar uma exceção ao requisito global no documento OpenAPI, utilizando uma lista security vazia em uma operação pública:

```yaml
paths:
  /api/login:
    post:
      security: []
```

O fragmento é parcial e ilustrativo. Não define toda a operação e não modifica o servidor.

A documentação deve acompanhar a política real de segurança, inclusive AllowAnonymous e eventuais políticas globais. O professor não implementa um filtro por operação nesta aula.

## 13. Diagnóstico de problemas

| Sintoma | Pontos a verificar |
|---|---|
| Botão Authorize não aparece | Registro do esquema, documento OpenAPI carregado e configuração do Swagger UI |
| Cabeçalho Authorization não é enviado | Referência ao esquema e requisito da operação |
| Token enviado sem Bearer | Preenchimento manual exigido no esquema ApiKey |
| Cabeçalho contém Bearer Bearer | Prefixo duplicado no esquema HTTP nativo |
| HTTP 401 | Credencial ausente, inválida ou rejeitada pelas regras de autenticação |
| HTTP 403 | Identidade sem autorização suficiente |
| HTTP 400 | Requisição ou validação da operação, conforme o contrato |
| HTTP 500 | Falha inesperada no processamento |
| Código antigo não compila | Compatibilidade das versões do Swashbuckle e Microsoft.OpenApi |

Utilizar os detalhes da requisição e do documento OpenAPI, sem expor credenciais em capturas de tela, logs ou tickets.

Não concluir que todo erro 401 decorre de expiração ou que todo 500 decorre do banco. O diagnóstico depende da etapa e das evidências disponíveis.

## 14. Segurança e aplicação em outros projetos

O Swagger UI é uma ferramenta de documentação e testes. Seu acesso deve ser planejado de acordo com o ambiente e a sensibilidade da API.

- Utilizar HTTPS.
- Não inserir chaves secretas de assinatura no Swagger UI.
- Usar tokens de teste com privilégios e validade apropriados.
- Não compartilhar valores de tokens nem persistir credenciais desnecessariamente no navegador.
- Avaliar se a interface deve estar disponível em produção e quais controles de acesso são adequados.

O padrão aprendido aplica-se a APIs de tarefas, agendamentos e sistemas financeiros. Basta descrever o mecanismo de autenticação utilizado e manter a documentação coerente com a proteção real dos endpoints.

A segurança do servidor continua dependendo da validação da credencial, autorização por operação e verificação da propriedade dos recursos. O Swagger apenas facilita a apresentação do token.

## 15. Exercícios de fixação

1. Diferencie OpenAPI, Swagger UI, Swashbuckle e JwtBearerHandler.
2. Explique a função de AddSecurityDefinition e AddSecurityRequirement.
3. Descreva a relação entre o identificador da definição e OpenApiReference.Id.
4. Explique as chaves adicionais do inicializador de OpenApiSecurityRequirement.
5. Identifique qual valor deve ser digitado no esquema ApiKey e qual deve ser digitado no esquema HTTP Bearer.
6. Explique por que um cadeado fechado não comprova a validade do JWT.
7. Descreva a diferença entre remover o token do Swagger e revogar sua validade no servidor.
8. Explique por que uma documentação global de segurança pode não representar corretamente um endpoint público.
9. Identifique como investigar uma incompatibilidade entre o código da aula e uma versão recente do Swashbuckle.
10. Proponha testes de um endpoint protegido com credencial ausente, credencial aceita e credencial inválida.

**Respostas orientadoras:** OpenAPI descreve a API, Swagger UI apresenta e envia requisições, Swashbuckle gera a documentação e JwtBearerHandler autentica; definição declara o mecanismo e requisito o associa às operações; o identificador da referência precisa coincidir; o inicializador associa esquema e coleção; ApiKey exige o valor completo do header no exemplo, enquanto HTTP Bearer normalmente acrescenta o prefixo; remover a credencial local não revoga o token; requisitos globais podem precisar de exceções; conferir versões dos pacotes e o guia de migração.

### Referências consultadas

- [OpenAPI 3.0.4 — Security Scheme e Security Requirement](https://spec.openapis.org/oas/v3.0)
- [OpenAPI Initiative — Describing API Security](https://learn.openapis.org/specification/security.html)
- [Swashbuckle — Configure and customize SwaggerGen](https://github.com/domaindrivendev/Swashbuckle.AspNetCore/blob/master/docs/configure-and-customize-swaggergen.md)
- [Swashbuckle — Migrating to v10](https://github.com/domaindrivendev/Swashbuckle.AspNetCore/blob/master/docs/migrating-to-v10.md)

**Conclusão:** a aula configura o Swagger para transportar JWT nas requisições, utilizando uma definição de segurança ApiKey no cabeçalho Authorization e um requisito global que a referencia. Os testes demonstram que o GET protegido alcança a action quando a credencial é aceita e retorna 401 após a remoção do token. O POST chega à action, mas retorna 400, sem comprovação de persistência. A associação das despesas ao usuário e as demais políticas de autorização continuam pendentes. Os exemplos complementares não foram compilados nem executados independentemente.
