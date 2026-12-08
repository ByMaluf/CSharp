# Aula 156 — Cadastro de usuários, FluentValidation, Generics e PropertyValidator

> **Objetivo:** compreender o fluxo inicial de cadastro de usuários, a validação de requests e a construção de um validador genérico reutilizável de senhas.
>
> **Pré-requisito:** [Aula 155 — Migrations automáticas no startup](155_EF_Core_MigrateAsync_Startup_CreateAsyncScope_GetRequiredService_Internal_DbContext.md).
>
> **Fonte:** transcrição de 14min35s, lida integralmente. O professor apresenta o código previamente preparado do Controller, DTOs, caso de uso, registro de DI, mapeamento e validação. Em seguida, cria a estrutura de PasswordValidator<T> e a associa à propriedade Password com SetValidator. A implementação de IsValid fica para a próxima aula.
>
> **Fidelidade:** os nomes RequestRegisterUserJson e RegisterUserValidator são identificáveis na narração; ResponseRegisteredUserJson, IRegisterUserUseCase, RegisterUserUseCase e os identificadores dos recursos de mensagens são reconstruções coerentes, não transcrições visuais. A rota e o código exato das assinaturas não são lidos integralmente. O encadeamento de validadores de e-mail é corrigido com base na documentação oficial do FluentValidation: encadear chamadas, por si só, não garante interrupção na primeira falha. Não foi demonstrada persistência, geração de GUID, hash de senha, JWT ou execução de testes nesta aula.

## 1. O objetivo do cadastro

Nas aulas anteriores, a entidade User foi criada, Expense passou a referenciar User e o esquema do banco foi preparado por migrations. Agora o professor começa a construir o fluxo pelo qual uma pessoa poderá se registrar.

O fluxo apresentado nesta aula é parcial:

```text
Requisição HTTP POST
        |
        v
UserController
        |
        v
Caso de uso de cadastro
        |
        +-- Validação do request
        |     +-- Nome
        |     +-- E-mail
        |     +-- Senha (validador ainda incompleto)
        |
        +-- AutoMapper: request -> User
        |
        v
DTO de resposta: Name e Token
        |
        v
HTTP 201 (contrato planejado)
```

Embora a finalidade anunciada seja persistir um usuário, o professor esclarece que o caso de uso ainda será complementado nas próximas aulas. O fluxo mostrado não salva o usuário no banco. Por isso, uma resposta 201 produzida por esse esqueleto não seria, isoladamente, prova de persistência.

A preparação das migrations nas aulas 154–155 garante uma etapa distinta: o esquema está disponível, mas inserir registros exige operações de persistência e confirmação das alterações.

## 2. Contratos de comunicação: Request e Response

O professor prepara uma classe de request com três propriedades:

```csharp
public class RequestRegisterUserJson
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
```

Os inicializadores são ilustrativos e seguem a prática anterior do curso.

Exemplo de JSON com valores fictícios:

```json
{
  "name": "Pessoa Exemplo",
  "email": "pessoa@example.com",
  "password": "SENHA-DE-EXEMPLO"
}
```

A resposta planejada contém apenas nome e token.

```csharp
public class ResponseRegisteredUserJson
{
    public string Name { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}
```

O nome exato dessa classe foi reconstruído devido à transcrição imprecisa. O token ainda não é gerado nem preenchido na aula.

| DTO | Direção | Responsabilidade |
|---|---|---|
| RequestRegisterUserJson | Cliente -> API | Dados fornecidos para cadastro |
| ResponseRegisteredUserJson | API -> Cliente | Dados retornados ao consumidor |
| User | Domínio e persistência | Representação interna do usuário |

Separar os contratos da entidade evita expor campos internos ou permitir que o cliente controle informações como Id, UserIdentifier e Role. A senha recebida no request não deve ser devolvida ao consumidor.

## 3. UserController e contrato HTTP

O professor mostra um Controller com apenas um endpoint POST e documenta dois resultados esperados: 400 para falhas de validação e 201 quando o cadastro for concluído.

Reconstrução didática, adotando a rota convencional api/user para uma classe UserController:

```csharp
[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ResponseRegisteredUserJson),
        StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ResponseErrorJson),
        StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(
        [FromServices] IRegisterUserUseCase useCase,
        [FromBody] RequestRegisterUserJson request)
    {
        var response = await useCase.Execute(request);
        return Created(string.Empty, response);
    }
}
```

A herança, a rota, o nome do método, a interface e o tipo ResponseErrorJson são ilustrativos. O professor demonstra a chamada Execute seguida de Created, com string vazia e objeto de resposta, além das origens do caso de uso e do request.

- FromServices indica resolução do parâmetro pelo contêiner de DI.
- FromBody indica leitura do corpo da requisição.
- ProducesResponseType documenta o contrato da ação; não implementa automaticamente validação nem persistência.
- Created retorna uma resposta HTTP 201 com o conteúdo fornecido.

### O parâmetro de localização

Created(string.Empty, response) é a escolha do professor. O primeiro argumento permite indicar a URI do recurso criado por meio de Location.

Uma string vazia não informa uma URI útil do recurso ao cliente. Quando existir uma rota adequada de consulta, considerar CreatedAtAction ou uma URI real. Não inventar um endpoint de consulta pública de usuários apenas para preencher esse cabeçalho.

HTTP 201 significa que um recurso foi criado. Na implementação final, só retornar esse status após o cadastro ter sido concluído de acordo com as regras da aplicação.

## 4. Registrar o caso de uso na injeção de dependência

O professor lembra que o novo caso de uso precisa ser registrado na extensão de DI da camada Application.

Exemplo consistente com o padrão Scoped utilizado anteriormente:

```csharp
services.AddScoped<IRegisterUserUseCase, RegisterUserUseCase>();
```

Os nomes e o ciclo de vida exato da linha não foram lidos na gravação; o exemplo é uma reconstrução baseada no padrão do projeto.

Sem o registro, o Controller não consegue obter automaticamente o caso de uso por FromServices. O registro do serviço estabelece qual implementação deve ser utilizada quando a interface for solicitada.

Exemplo de contrato:

```csharp
public interface IRegisterUserUseCase
{
    Task<ResponseRegisteredUserJson> Execute(
        RequestRegisterUserJson request);
}
```

Não é preciso que o Controller conheça como a validação, o mapeamento ou a persistência são realizados.

## 5. AutoMapper: do request à entidade User

Nesta etapa, o único serviço recebido pelo caso de uso, segundo a narração, é IMapper.

O professor acrescenta uma configuração ao perfil de mapeamentos:

```csharp
CreateMap<RequestRegisterUserJson, User>();
```

Como Name, Email e Password possuem nomes correspondentes nos dois tipos, a configuração convencional é suficiente para esses campos.

No caso de uso:

```csharp
var user = _mapper.Map<User>(request);
```

AutoMapper transfere valores entre objetos. Não salva dados no banco, não valida o request e não transforma automaticamente uma senha em hash.

**Cuidado:** neste estágio, a senha original pode ser copiada para a propriedade Password da entidade. Isso só é aceitável como etapa intermediária de uma implementação incompleta. Antes de persistir, o fluxo final precisa aplicar um mecanismo seguro de armazenamento de senhas. Não registrar esse conteúdo em logs.

O identificador de usuário e seu papel deverão ser atribuídos por regras controladas pelo servidor. Eles não fazem parte do request de cadastro apresentado.

## 6. Estrutura inicial do caso de uso

O professor utiliza uma função Validate antes do mapeamento e constrói o DTO de resposta manualmente, pois há somente duas propriedades e a futura geração do token será uma operação específica.

Reconstrução do esqueleto, omitindo detalhes de namespace:

```csharp
public class RegisterUserUseCase : IRegisterUserUseCase
{
    private readonly IMapper _mapper;

    public RegisterUserUseCase(IMapper mapper)
    {
        _mapper = mapper;
    }

    public async Task<ResponseRegisteredUserJson> Execute(
        RequestRegisterUserJson request)
    {
        Validate(request);

        var user = _mapper.Map<User>(request);

        // Cadastro ainda incompleto: persistência e token
        // serão implementados nas próximas aulas.

        return new ResponseRegisteredUserJson
        {
            Name = user.Name
        };
    }

    private void Validate(RequestRegisterUserJson request)
    {
        var result = new RegisterUserValidator().Validate(request);

        if (!result.IsValid)
        {
            var errors = result.Errors
                .Select(error => error.ErrorMessage)
                .ToList();

            throw new ErrorOnValidationException(errors);
        }
    }
}
```

A assinatura de ErrorOnValidationException segue o padrão das aulas anteriores. A forma async Task é mantida como esqueleto para o futuro fluxo assíncrono; sem await no corpo de Execute, o compilador pode emitir CS1998. Não acrescentar Task.Delay ou await fictício somente para eliminar esse aviso.

### Por que validar antes do mapeamento?

A validação rejeita dados inválidos antes que o fluxo avance para operações posteriores. O resultado de FluentValidation fornece IsValid e uma coleção Errors.

O professor reaproveita a exceção personalizada de validação e o mecanismo de tratamento de erros construídos anteriormente. A conversão para HTTP 400 depende do filtro de exceções configurado na API.

A criação manual do DTO de resposta também evita mapear inadvertidamente propriedades internas da entidade. AutoMapper é uma ferramenta útil, não uma obrigação para todo mapeamento simples.

## 7. RegisterUserValidator: nome e e-mail

Um validador de objeto do FluentValidation deriva de AbstractValidator<T>, onde T é o tipo de objeto que será validado.

```csharp
public class RegisterUserValidator
    : AbstractValidator<RequestRegisterUserJson>
{
    public RegisterUserValidator()
    {
        RuleFor(user => user.Name)
            .NotEmpty()
            .WithMessage("O nome não pode estar vazio.");
    }
}
```

O professor utiliza mensagens já cadastradas em um recurso de mensagens da aplicação, e não literais espalhados pelos validadores. Os exemplos usam textos equivalentes para tornar o aprendizado independente dos identificadores de recursos, que não são integralmente narrados.

### RuleFor, expressões lambda e NotEmpty

RuleFor seleciona a propriedade a que serão associadas as regras. A lambda user => user.Name descreve esse acesso.

Para strings, NotEmpty rejeita null, string vazia e valores compostos apenas por espaços em branco, conforme as regras do FluentValidation.

Não há regra de tamanho máximo de nome anunciada nesta aula.

### E-mail: preenchimento e formato

O professor diferencia um campo vazio de um endereço com formato inválido. Primeiro verifica NotEmpty; depois, EmailAddress.

A intenção é produzir a mensagem de preenchimento quando não há valor e a de formato quando há um valor inadequado.

Reconstrução das chamadas narradas:

```csharp
RuleFor(user => user.Email)
    .NotEmpty()
    .WithMessage("O e-mail não pode estar vazio.")
    .EmailAddress()
    .WithMessage("E-mail inválido.");
```

## 8. Correção técnica: CascadeMode.Stop

O professor explica que o encadeamento anterior impediria a segunda validação de ser executada quando a primeira falhasse.

**Atenção:** o encadeamento, isoladamente, não garante esse comportamento. A documentação oficial informa que o modo padrão de cascata é Continue. Uma configuração Stop no nível da regra ou uma configuração equivalente no validador/na aplicação é necessária para interromper a cadeia após a primeira falha.

A transcrição não mostra se o projeto já possuía uma configuração global de cascata.

Uma forma explícita de garantir a intenção da aula é:

```csharp
RuleFor(user => user.Email)
    .Cascade(CascadeMode.Stop)
    .NotEmpty()
    .WithMessage("O e-mail não pode estar vazio.")
    .EmailAddress()
    .WithMessage("E-mail inválido.");
```

Com Stop, quando NotEmpty falhar, EmailAddress não será executado nessa cadeia.

| Entrada | Resultado pretendido |
|---|---|
| null | Mensagem de preenchimento |
| "" | Mensagem de preenchimento |
| "   " | Mensagem de preenchimento |
| "pessoa.com" | Mensagem de formato |
| "pessoa@example.com" | Passa na verificação básica de formato |

As entradas são exemplos ilustrativos; a narração dos endereços do professor é ambígua.

A afirmação de que null necessariamente falha em EmailAddress também não é universal: a validação de formato e a de obrigatoriedade possuem semânticas distintas. Nas implementações usuais do FluentValidation, EmailAddress pode aceitar null. Por isso NotEmpty continua importante.

Além disso, EmailAddress verifica um formato básico segundo o modo utilizado pela biblioteca. Não comprova que a caixa postal existe, que o usuário é seu titular ou que o endereço está disponível para cadastro.

### Cascata de regra e de classe

Em FluentValidation 11 e posteriores, RuleLevelCascadeMode e ClassLevelCascadeMode permitem configurar comportamentos diferentes.

Interromper uma cadeia de e-mail não significa interromper a validação de nome ou senha. Essa distinção é útil para devolver os erros relevantes de cada campo em uma única resposta.

Referências consultadas: documentação oficial de [Cascade Mode](https://docs.fluentvalidation.net/en/latest/cascade.html) e [Built-in Validators](https://docs.fluentvalidation.net/en/latest/built-in-validators.html).

## 9. Por que extrair a validação de senha?

O professor cogita escrever regras de senha diretamente dentro de RegisterUserValidator, como obrigatoriedade, comprimento mínimo e outras verificações.

Entretanto, identifica que a mesma política deverá ser aplicada em outros fluxos:

- Cadastro de uma pessoa.
- Alteração de senha.
- Redefinição de senha esquecida.

Se cada request possuir uma implementação independente da mesma regra, uma alteração futura poderá ser aplicada em um fluxo e esquecida em outro.

Esse é um caso do princípio DRY (Don't Repeat Yourself): evitar duplicar o conhecimento que define uma mesma regra.

O professor menciona oito caracteres, letras e números como exemplos de possíveis regras, mas não finaliza a política nesta aula. Não interpretar esses exemplos como requisitos definitivos.

Além disso, a política de criação de novas senhas pode ser diferente da validação de credenciais existentes no login. O compartilhamento deve corresponder às regras efetivamente comuns, não apenas à coincidência de tipos.

## 10. Generics: entender PropertyValidator<T, TProperty>

O professor cria a classe PasswordValidator, pública, dentro da área de usuários em Application. Também sugere uma pasta separada de validadores compartilhados.

A classe deriva de PropertyValidator<T, string>.

```csharp
public class PasswordValidator<T> : PropertyValidator<T, string>
{
    // Implementação da classe abstrata.
}
```

Há dois níveis de parâmetros genéricos:

| Parâmetro | Significado |
|---|---|
| T em PasswordValidator<T> | Tipo do objeto que contém a propriedade |
| T em PropertyValidator<T, string> | Mesmo tipo de objeto, repassado à classe base |
| string | Tipo fixo da propriedade validada |

A letra T é uma convenção de nomenclatura. Não é uma palavra reservada nem significa que o compilador inferirá automaticamente qualquer tipo em qualquer contexto.

Exemplos de tipos fechados:

```csharp
PasswordValidator<RequestRegisterUserJson>

// Exemplo futuro, com DTO fictício:
PasswordValidator<RequestChangePasswordJson>
```

Ambos utilizariam a mesma lógica genérica para validar uma propriedade string, mas são tipos construídos a partir de argumentos genéricos diferentes.

Não é necessário que os dois DTOs possuam uma classe base comum. A propriedade a ser validada é selecionada por RuleFor.

## 11. Implementar a estrutura da classe abstrata

PropertyValidator<T, TProperty> exige a implementação de membros abstratos, incluindo Name e IsValid.

A estrutura correspondente ao ponto em que a aula termina é:

```csharp
using FluentValidation;
using FluentValidation.Validators;

public class PasswordValidator<T> : PropertyValidator<T, string>
{
    public override string Name => "PasswordValidator";

    public override bool IsValid(
        ValidationContext<T> context,
        string password)
    {
        // Implementação adiada para a próxima aula.
        throw new NotImplementedException();
    }
}
```

O throw acima é um marcador explícito de implementação pendente; a narração não informa se o professor manteve exatamente essa instrução gerada pelo IDE.

**Não utilizar essa versão incompleta em produção.** Se for invocada, IsValid lança uma exceção, em vez de retornar um resultado de validação.

### Membros da classe

- Name identifica o validador dentro da infraestrutura de validação.
- IsValid retorna bool, indicando aprovação ou reprovação do valor.
- ValidationContext<T> fornece o contexto da validação.
- password recebe o valor da propriedade selecionada.
- override implementa ou especializa um membro da classe base.

Retornar true aprovaria o valor; retornar false indicaria falha. A definição concreta de regras, mensagens e eventuais detalhes de ValidationContext fica para a próxima aula.

A documentação oficial do FluentValidation descreve esse mecanismo como uma forma avançada de criar validadores de propriedade personalizados. Para regras simples, predicados Must ou métodos de extensão também podem ser apropriados; são alternativas complementares, não a técnica escolhida pelo professor.

## 12. SetValidator: conectar o validador à propriedade

Na classe RegisterUserValidator, o professor escreve a regra que associa PasswordValidator ao campo de senha.

```csharp
RuleFor(user => user.Password)
    .SetValidator(
        new PasswordValidator<RequestRegisterUserJson>());
```

A primeira parte seleciona a propriedade string. A segunda fornece a instância do validador compatível com o tipo do objeto e da propriedade.

```text
RegisterUserValidator
    |
    +-- RuleFor(Name)     -> NotEmpty
    +-- RuleFor(Email)    -> NotEmpty e EmailAddress
    +-- RuleFor(Password) -> PasswordValidator<RequestRegisterUserJson>
                                     |
                                     v
                                 IsValid(context, password)
```

A vantagem é que o código de validação da senha não precisa conhecer exclusivamente o DTO de cadastro.

Exemplo futuro, apenas conceitual:

```csharp
public class ChangePasswordValidator
    : AbstractValidator<RequestChangePasswordJson>
{
    public ChangePasswordValidator()
    {
        RuleFor(request => request.NewPassword)
            .SetValidator(
                new PasswordValidator<RequestChangePasswordJson>());
    }
}
```

RequestChangePasswordJson e NewPassword são nomes fictícios. A aula não cria esse caso de uso.

A mesma política pode ser reutilizada porque a classe genérica recebe a string que foi selecionada, mesmo que o nome da propriedade varie entre os requests.

## 13. Validador de objeto versus validador de propriedade

| Aspecto | AbstractValidator<T> | PropertyValidator<T, TProperty> |
|---|---|---|
| Unidade | Objeto | Uma propriedade |
| Configuração | Conjunto de RuleFor | Lógica em IsValid |
| Exemplo | RegisterUserValidator | PasswordValidator<T> |
| Reutilização | Composição de regras do objeto | Aplicação a propriedades compatíveis |
| Integração | Validate(request) | SetValidator(...) |

Não confundir a classe de validação do request inteiro com a classe que valida uma string específica.

A mesma técnica pode ser útil em outros projetos para compartilhar regras de códigos de identificação, formatos de campos ou outras restrições comuns. Para regras que dependem de vários campos, o contexto do objeto ou um validador de objeto pode ser mais adequado.

## 14. O que foi concluído e o que permanece pendente

| Etapa | Estado na gravação |
|---|---|
| DTOs de cadastro | Apresentados |
| Controller POST e respostas 400/201 | Apresentados |
| Registro do caso de uso na DI | Apresentado |
| Mapeamento Request -> User | Apresentado |
| Validação de nome e e-mail | Apresentada, com ressalva sobre cascata |
| PasswordValidator genérico | Estrutura criada |
| IsValid de senha | Pendente |
| Verificação de e-mail já cadastrado | Não demonstrada |
| Geração de UserIdentifier e atribuição de Role | Não demonstradas |
| Hash seguro de senha | Não demonstrado |
| Persistência e commit | Não demonstrados |
| Geração de JWT | Não demonstrada |
| Testes automatizados | Não demonstrados |

A estrutura desta aula não deve ser considerada um cadastro funcional completo. Os exemplos de código não foram compilados ou executados independentemente nesta documentação.

## 15. Exercícios e revisão

1. Explique por que o request possui menos propriedades que a entidade User.
2. Identifique a origem de cada parâmetro do Controller e a função do registro na DI.
3. Explique por que mapear uma entidade não equivale a persistir seus dados.
4. Escreva uma cadeia de validação de e-mail que interrompa a execução após a primeira falha.
5. Compare o modo Continue com Stop no nível de regra.
6. Identifique o significado de T e string em PropertyValidator<T, string>.
7. Explique por que a validação de uma nova senha deve ser compartilhada entre fluxos com a mesma política.
8. Proponha dois DTOs fictícios com propriedades de senha de nomes diferentes e escreva as chamadas SetValidator correspondentes.
9. Explique por que o esqueleto de IsValid que lança NotImplementedException ainda não pode ser utilizado.

**Respostas orientadoras:** DTOs limitam o contrato; FromServices resolve serviços e FromBody lê o corpo; AutoMapper copia valores, não grava registros; CascadeMode.Stop interrompe a cadeia; T representa o tipo do objeto e string representa a propriedade; o validador compartilhado evita divergência das regras; SetValidator conecta a implementação à propriedade selecionada; um método não implementado não valida os dados.

### Referências para aprofundamento

Documentação oficial consultada para esclarecer cascata e a estrutura de validadores:

- https://docs.fluentvalidation.net/en/latest/cascade.html
- https://docs.fluentvalidation.net/en/latest/built-in-validators.html
- https://docs.fluentvalidation.net/en/latest/custom-validators.html

Leitura complementar:

- https://learn.microsoft.com/dotnet/csharp/fundamentals/types/generics
- https://docs.automapper.io/

**Conclusão:** a aula apresenta a arquitetura inicial do cadastro e prepara uma validação de senha reutilizável por meio de generics. O aprendizado central está em separar contratos, casos de uso, mapeamento e regras compartilhadas. A próxima aula continuará a implementação da lógica de IsValid; a persistência segura e a emissão de tokens ainda exigem etapas posteriores.
