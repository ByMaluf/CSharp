# Aula 193 — Cadastro e atualização de despesas do usuário autenticado: ILoggedUser, UserId, autorização por recurso e HTTP 404

> **Objetivo:** concluir a associação entre despesa e usuário autenticado, corrigir a violação de chave estrangeira identificada na aula 191 e impedir a atualização de despesas pertencentes a outras contas, filtrando o acesso pelo identificador do recurso e pelo proprietário.
>
> **Pré-requisitos:** [Aula 108 — AutoMapper e cadastro](108_AutoMapper_IMapper_Map_UseCase_Swagger_ProducesResponseType_201_400.md), [Aula 111 — Consulta por ID](111_Endpoint_GET_Despesa_por_ID_FirstOrDefaultAsync_Nullable_e_AutoMapper.md), [Aula 112 — NotFoundException e HTTP 404](112_NotFoundException_Validacao_Null_Heranca_Pattern_Matching_HTTP_404.md), [Aula 117 — Atualização e AutoMapper](117_Endpoint_PUT_Despesa_Parte_2_AutoMapper_Map_Objeto_Existente_UnitOfWork.md), [Aula 191 — Identificação do usuário logado](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md) e [Aula 192 — Token da requisição](192_ITokenProvider_HttpContextTokenValue_IHttpContextAccessor_Authorization_Bearer_Range_Trim_DI.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 437 linhas lógicas (436 quebras de linha), última fala iniciada em 16min17s, conferida no arquivo. O professor injeta ILoggedUser em RegisterExpenseUseCase e UpdateExpenseUseCase, demonstra o cadastro bem-sucedido, explica duas alternativas para verificar a propriedade de uma despesa, altera a interface de atualização e sua implementação no repositório e confirma HTTP 404 ao tentar atualizar uma despesa de outro usuário.
>
> **Fidelidade:** nomes fonéticos foram normalizados conforme as aulas anteriores. Os trechos são reconstruções, não cópias do código-fonte visual. A ordem dos argumentos do novo GetById é adotada como (User user, long id) para manter consistência nos exemplos; a narração não permite confirmar sua ordem literal. O nome ResourceErrorMessages.ExpenseNotFound segue a reconstrução da aula 117. Não se reproduzem credenciais nem tokens exibidos na demonstração. A aula confirma manualmente o POST 201 e o PUT 404 entre contas distintas; não demonstra PUT bem-sucedido pelo proprietário depois da refatoração, execução de testes automatizados, SQL capturado ou correção dos demais casos de uso. Os complementos sobre BOLA/IDOR, HTTP, consultas e segurança estão separados do relato da aula. Nenhum código foi compilado ou executado independentemente.

## 1. Retomando as duas pendências anteriores

A aula 191 demonstrou que o cadastro de despesas não conseguia persistir a entidade porque Expense.UserId permanecia igual a zero.

A aula 192 completou a infraestrutura necessária para recuperar a identidade do usuário:

- ITokenProvider em Domain.
- HttpContextTokenValue em API.
- IHttpContextAccessor para acessar Authorization.
- LoggedUser em Infrastructure, responsável por consultar o usuário.
- Registros de injeção de dependência.

Nesta aula, o professor conecta essa infraestrutura à regra de negócio.

Há dois problemas diferentes:

| Operação | Problema | Correção pretendida |
|---|---|---|
| Cadastro | Despesa sem proprietário | Atribuir o ID do usuário autenticado |
| Atualização | Consulta apenas pelo ID da despesa | Restringir o acesso ao proprietário autenticado |

O primeiro problema compromete a integridade referencial. O segundo compromete a autorização sobre os recursos.

## 2. Autenticação, autorização e integridade referencial

É essencial distinguir esses três conceitos.

| Conceito | Pergunta respondida |
|---|---|
| Autenticação | Quem está fazendo a requisição? |
| Autorização | Essa identidade pode executar a operação sobre este recurso? |
| Integridade referencial | A referência armazenada no banco é válida? |

Uma foreign key válida não garante autorização. Por exemplo, uma despesa vinculada a um usuário existente pode ainda pertencer a uma pessoa diferente de quem está tentando alterá-la.

Da mesma forma, um JWT validado não concede automaticamente acesso a todas as despesas do sistema.

A aplicação precisa combinar a identidade autenticada com as regras de acesso a cada recurso.

## 3. Injetando ILoggedUser em RegisterExpenseUseCase

A interface criada na aula 191 possui o contrato:

```csharp
public interface ILoggedUser
{
    Task<User> Get();
}
```

A aula 192 registrou sua implementação:

```csharp
services.AddScoped<ILoggedUser, LoggedUser>();
```

No caso de uso de cadastro, o professor acrescenta o campo e o parâmetro de construtor:

```csharp
private readonly ILoggedUser _loggedUser;

// Acrescentar aos demais parâmetros do construtor:
// ILoggedUser loggedUser
//
// No corpo do construtor:
_loggedUser = loggedUser;
```

O caso de uso depende da interface, não do DbContext, HttpContext ou da classe concreta LoggedUser.

Isso preserva a separação arquitetural desenvolvida nas aulas anteriores.

**Precisão:** quando o professor chama _loggedUser de propriedade privada, o membro declarado sem accessors é tecnicamente um campo.

## 4. Recuperando o usuário após a validação

O professor mantém Validate(request) antes da identificação do proprietário:

```csharp
Validate(request);

var loggedUser = await _loggedUser.Get();
```

Get retorna Task<User>. O await aguarda a conclusão da operação assíncrona e disponibiliza a entidade User.

Compare:

| Expressão | Tipo |
|---|---|
| _loggedUser.Get() | Task<User> |
| await _loggedUser.Get() | User |
| loggedUser.Id | Tipo da chave primária do usuário |

A lógica do caso de uso não precisa conhecer a forma como o token é obtido e interpretado.

A ordem demonstrada evita consultar o usuário quando a validação da entrada falha. Isso não substitui a autenticação do pipeline HTTP, que ocorre antes da execução normal do endpoint protegido.

## 5. Atribuindo o proprietário depois do AutoMapper

O professor renomeia a variável entity para expense, para expressar melhor seu significado.

```csharp
var expense = _mapper.Map<Expense>(request);

expense.UserId = loggedUser.Id;
```

A primeira linha cria e preenche uma entidade Expense com os dados da requisição.

A segunda acrescenta uma informação que não deve ser determinada pelo cliente: o identificador do proprietário autenticado.

O momento da atribuição é importante. A associação é feita antes de adicionar a entidade ao repositório e confirmar as alterações.

```text
RequestExpenseJson
       |
       v
AutoMapper -> Expense (UserId ainda 0)
       |
       v
expense.UserId = loggedUser.Id
       |
       v
Add -> Commit
```

O AutoMapper não é responsável por descobrir automaticamente qual usuário está autenticado.

## 6. Por que utilizar loggedUser.Id e não UserIdentifier?

O identificador recuperado da claim do JWT é UserIdentifier, do tipo Guid.

Ele serve para localizar a entidade User.

A foreign key Expense.UserId, por sua vez, referencia a chave primária User.Id.

| Informação | Finalidade |
|---|---|
| User.UserIdentifier | Identificar a conta no contrato JWT do curso |
| User.Id | Identificar a linha na tabela Users |
| Expense.UserId | Referenciar o proprietário na tabela Users |

O fluxo correto é:

```text
JWT -> GUID -> consulta de User -> User.Id -> Expense.UserId
```

Não é necessário colocar a chave numérica do usuário no request de cadastro de despesas.

## 7. Cadastro consolidado

A seguir, o corpo reconstruído de Execute, preservando as dependências e o contrato já utilizados no projeto:

```csharp
public async Task<ResponseRegisterExpenseJson> Execute(
    RequestExpenseJson request)
{
    Validate(request);

    var loggedUser = await _loggedUser.Get();

    var expense = _mapper.Map<Expense>(request);

    expense.UserId = loggedUser.Id;

    await _repository.Add(expense);

    await _unitOfWork.Commit();

    return _mapper.Map<ResponseRegisterExpenseJson>(expense);
}
```

O nome do DTO de resposta segue a aula 108. O código acima é o corpo do método, não uma classe completa: devem ser preservados os demais campos, construtores, namespaces e validações da solução.

A mudança central não é o mapeamento ou a persistência em si, mas a determinação do proprietário pela identidade autenticada.

## 8. Depurando o cadastro: do header até a entidade User

O professor faz login no Swagger com a conta de ID 1, fornece o token na configuração de autorização e envia uma despesa válida.

Durante a depuração:

1. A validação do request retorna sucesso.
2. F11 entra em LoggedUser.Get().
3. F11 acompanha a chamada ao TokenOnRequest.
4. IHttpContextAccessor disponibiliza o header Authorization.
5. A função extrai o JWT sem o prefixo Bearer.
6. JwtSecurityTokenHandler interpreta o token.
7. A busca pela claim ClaimTypes.Sid recupera o identificador.
8. Guid.Parse converte o valor textual.
9. O repositório de usuários encontra a entidade correspondente.
10. O caso de uso recebe o usuário com Id igual a 1.

A gravação confirma que o identificador observado no JWT corresponde ao da conta consultada no banco.

Os valores completos de tokens e credenciais não são necessários para compreender esse fluxo e não são reproduzidos.

## 9. Visualizador de JWT no debugger

O professor passa o mouse sobre a variável authorization e seleciona a opção de visualização do Visual Studio.

O visualizador reconhece a representação do JWT e apresenta as partes do token, como algoritmo, tipo, payload e assinatura.

Isso facilita verificar se o identificador esperado está presente.

**Ressalva:** visualizar ou decodificar o JWT não comprova sua autenticidade. O código ReadJwtToken continua sendo apenas parsing, conforme as aulas 191 e 192. A autenticação depende da validação configurada no pipeline JWT Bearer.

Um token bearer deve ser tratado como credencial sensível. Evite copiar tokens reais para documentação pública, ferramentas externas de diagnóstico ou logs sem proteção.

## 10. Resultado observado no cadastro

O professor confirma a mudança de UserId durante a execução:

| Momento | UserId |
|---|---:|
| Imediatamente após o mapeamento | 0 |
| Depois de expense.UserId = loggedUser.Id | 1 |

Após Add e Commit, não ocorre a exceção de foreign key que havia aparecido na aula 191.

O Swagger apresenta HTTP 201 Created. A consulta à tabela de despesas no banco confirma a inserção:

| Campo | Valor relatado |
|---|---|
| Id da despesa | 11 |
| UserId | 1 |
| Título | Macbook |
| Valor | 3600 |
| Tipo de pagamento | 1 |

Data e descrição também são exibidas, mas não precisam ser reconstruídas além do que foi narrado.

O valor 3600 é um dado da demonstração, não um preço pesquisado. A moeda não é explicitada na transcrição.

Essa é uma confirmação manual, realizada pelo professor, de que a despesa criada pertence ao usuário autenticado naquele cenário.

## 11. O novo problema: atualização de uma despesa de outra conta

O professor passa ao UpdateExpenseUseCase.

Antes da correção, o código obtém a despesa apenas pelo seu identificador:

```csharp
var expense = await _repository.GetById(id);

if (expense is null)
{
    throw new NotFoundException(
        ResourceErrorMessages.ExpenseNotFound);
}

_mapper.Map(request, expense);

_repository.Update(expense);

await _unitOfWork.Commit();
```

Esse fluxo consegue distinguir uma despesa existente de uma inexistente.

Entretanto, não distingue uma despesa pertencente ao usuário autenticado de uma pertencente a outra conta.

Se uma conta autenticada de ID 2 informar o identificador 11, a consulta anterior encontraria a despesa da conta 1.

O professor identifica esse problema por inspeção do código. Ele não demonstra uma atualização indevida concluída antes da correção.

## 12. BOLA e IDOR: contextualização de segurança

**Complemento técnico fundamentado no OWASP API Security Top 10.**

BOLA (Broken Object Level Authorization) é uma falha de autorização em nível de objeto. Ela ocorre quando o sistema não verifica adequadamente se o usuário pode acessar ou modificar um recurso específico.

IDOR (Insecure Direct Object Reference) descreve uma classe de problemas relacionados ao acesso indevido por referências a objetos, como identificadores recebidos pelo endpoint.

O caso discutido na aula é um exemplo representativo desse risco:

```text
Usuário autenticado: 2
Despesa solicitada: 11
Proprietário da despesa: 1

Autenticação: válida
Autorização para alterar a despesa: negada
```

A presença de Authorize não resolve sozinha a propriedade do recurso.

Um identificador difícil de adivinhar também não substitui a verificação de autorização.

O OWASP classifica Broken Object Level Authorization como API1:2023. Essa classificação é um complemento de segurança, não um termo utilizado explicitamente pelo professor.

## 13. Injetando ILoggedUser no UpdateExpenseUseCase

Assim como no cadastro, o professor acrescenta a dependência:

```csharp
private readonly ILoggedUser _loggedUser;
```

O construtor recebe ILoggedUser e atribui o campo:

```csharp
_loggedUser = loggedUser;
```

Depois da validação:

```csharp
var loggedUser = await _loggedUser.Get();
```

Agora a aplicação possui as duas informações necessárias:

- O identificador da despesa solicitada pelo cliente.
- O identificador da conta autenticada, recuperado pelo servidor.

A diferença em relação ao cadastro é que a atualização não deve redefinir o proprietário. Deve verificar se o recurso existente pertence à conta que está realizando a operação.

## 14. Primeira alternativa: verificar a propriedade no caso de uso

O professor apresenta a condição:

```csharp
expense.UserId == loggedUser.Id
```

A igualdade verdadeira significa que a despesa está associada ao usuário recuperado.

A versão completa da proteção pode ser escrita assim:

```csharp
var expense = await _repository.GetById(id);

if (expense is null || expense.UserId != loggedUser.Id)
{
    throw new NotFoundException(
        ResourceErrorMessages.ExpenseNotFound);
}
```

A condição aceita a continuidade somente quando a despesa existe e seu proprietário corresponde à identidade.

O caso de uso continua responsável por decidir que o recurso não pode ser atualizado se a condição não for atendida.

Essa alternativa é explicada, mas o professor prefere a filtragem no repositório, apresentada a seguir.

## 15. Operador || e avaliação de curto-circuito

A ordem da condição anterior é importante:

```csharp
expense is null || expense.UserId != loggedUser.Id
```

O operador || é o OU lógico condicional de C#.

Quando o primeiro operando é verdadeiro, o segundo não precisa ser avaliado.

| expense | Primeiro operando | Segundo operando | Resultado |
|---|---|---|---|
| null | true | Não avaliado | true |
| Existe, dono diferente | false | true | true |
| Existe, mesmo dono | false | false | false |

Isso evita acessar expense.UserId quando expense é null.

Inverter a condição sem proteger a nulidade poderia provocar NullReferenceException.

A forma com |, sem o segundo caractere, não possui o mesmo comportamento de curto-circuito para operandos booleanos.

## 16. Por que responder despesa não encontrada?

O professor não quer informar a um usuário que determinado ID existe, mas pertence a outra pessoa.

Ele escolhe utilizar a mesma resposta para:

1. Uma despesa inexistente.
2. Uma despesa existente que não pertence à identidade autenticada.

Em ambos os casos, o sistema responde com a mensagem de despesa não encontrada e HTTP 404.

O objetivo é não revelar detalhes desnecessários sobre recursos privados de outras contas.

**Complemento normativo:** a RFC 9110, seção 15.5.4, permite que um servidor retorne 404 em vez de 403 quando deseja ocultar a existência de um recurso proibido.

Portanto, 404 não é a única resposta possível. É uma política legítima de segurança quando adotada de forma consistente.

## 17. HTTP 401, 403 e 404 não são sinônimos

| Status | Significado geral | Aplicação ao contexto |
|---|---|---|
| 401 Unauthorized | Credencial ausente ou não aceitável para o recurso | Requisição sem autenticação válida |
| 403 Forbidden | Solicitação compreendida, mas acesso recusado | Identidade autenticada sem autorização, quando o contrato revela a recusa |
| 404 Not Found | Recurso não encontrado ou existência não revelada | Despesa inexistente ou não acessível à conta |

O professor adota 404 para os dois últimos cenários de ausência no conjunto de despesas do usuário.

Isso não elimina a necessidade de autenticação. Uma requisição sem token aceitável deve ser tratada pelo pipeline configurado, conforme seu contrato.

**Ressalva:** usar a mesma mensagem e status reduz a exposição explícita, mas não garante que todos os canais de informação, como diferenças de tempo ou metadados, sejam indistinguíveis.

## 18. Segunda alternativa: filtrar pelo proprietário no repositório

O professor prefere que a consulta ao banco inclua as duas condições.

Antes:

```csharp
expense.Id == id
```

Depois:

```csharp
expense.Id == id && expense.UserId == user.Id
```

O operador && representa o E lógico condicional: os dois critérios precisam ser satisfeitos.

A consulta agora procura uma despesa específica dentro do conjunto de despesas pertencentes ao usuário informado.

Se a despesa existir, mas pertencer a outra pessoa, a consulta não retorna aquela entidade.

Essa é a alternativa adotada ao final da aula.

## 19. Alterando IExpensesUpdateOnlyRepository

Na aula 117, o contrato de atualização disponibilizava GetById apenas com o ID:

```csharp
Task<Expense?> GetById(long id);
```

Nesta aula, ele passa a receber a entidade User:

```csharp
public interface IExpensesUpdateOnlyRepository
{
    Task<Expense?> GetById(User user, long id);

    void Update(Expense expense);
}
```

A ordem User, id é uma escolha explícita de reconstrução; deve ser conferida com a solução real e mantida consistentemente entre interface, implementação e chamadas.

User é a entidade definida em Domain.Entities.

O retorno Expense? continua expressando que a consulta pode não localizar um recurso acessível.

**Complemento:** receber apenas o userId também seria uma possibilidade de desenho de contrato, se a consulta não necessitar da entidade inteira. O professor escolhe receber User nesta aula.

## 20. Por que a implementação deixa de satisfazer o contrato antigo?

Uma interface define os membros que a classe precisa implementar.

Ao modificar a assinatura de GetById, a implementação anterior não corresponde mais ao membro exigido.

```csharp
// Contrato anterior
Task<Expense?> GetById(long id);

// Novo contrato reconstruído
Task<Expense?> GetById(User user, long id);
```

É necessário atualizar:

- A declaração da interface.
- A implementação no repositório.
- Os consumidores desse método.
- Os mocks e builders de teste que utilizem a assinatura antiga, quando existirem.

O professor observa o erro provocado pela alteração e corrige a implementação em Infrastructure.

A aula não apresenta a atualização de mocks nem uma execução de regressão automatizada.

## 21. Implementação de GetById em ExpensesRepository

Preservando o padrão de implementação explícita apresentado na aula 117:

```csharp
async Task<Expense?> IExpensesUpdateOnlyRepository.GetById(
    User user, long id)
{
    return await _dbContext.Expenses
        .FirstOrDefaultAsync(expense =>
            expense.Id == id &&
            expense.UserId == user.Id);
}
```

A assinatura e a ordem são reconstruídas de forma coerente com a seção anterior.

FirstOrDefaultAsync retorna a primeira entidade que satisfaz o predicado ou null quando nenhuma corresponde, considerando Expense como tipo por referência.

O caso de uso de atualização continua utilizando a interface de atualização.

A gravação não modifica a interface de leitura IExpensesReadOnlyRepository nem seus outros métodos nesta etapa.

## 22. Por que manter o rastreamento na consulta de atualização?

A aula 117 separou as consultas de leitura das consultas de atualização.

A consulta que precede a alteração de uma entidade não recebe AsNoTracking na implementação reconstruída.

| Consulta | Comportamento pretendido |
|---|---|
| Leitura sem intenção de alterar | Pode usar AsNoTracking |
| Carregamento de despesa para atualização | Mantém o rastreamento padrão do contexto |

O professor reutiliza a instância encontrada pelo repositório:

```csharp
_mapper.Map(request, expense);
```

Diferentemente do cadastro, não é necessário criar outra entidade Expense a partir do request.

O método Update do repositório e o Commit permanecem conforme o padrão já existente.

**Complemento:** em fluxos com entidades rastreadas, o EF Core pode detectar alterações em propriedades e persistir com SaveChanges sem uma chamada explícita a Update. O curso mantém seu contrato de repositório e não refatora esse aspecto nesta aula.

## 23. LINQ, SQL e as duas condições do WHERE

O professor explica que o filtro composto será aplicado na consulta ao banco.

Uma representação SQL conceitual para o provedor relacional é:

```sql
SELECT e.*
FROM Expenses AS e
WHERE e.Id = @expenseId
  AND e.UserId = @userId
LIMIT 1;
```

Esse SQL é ilustrativo, não capturado no debugger. A tradução exata, os parâmetros e a projeção dependem do provedor e da versão do EF Core.

A expressão lambda sobre DbSet é traduzida pelo provedor quando compatível, evitando a necessidade de materializar uma despesa de outra conta apenas para verificar sua propriedade.

**Precisão:** o && da expressão C# representa a conjunção lógica que será traduzida; não se deve inferir uma ordem obrigatória de avaliação física dos predicados no banco relacional.

## 24. Comparando as duas alternativas

| Critério | Validação após consulta por ID | Consulta por ID e proprietário |
|---|---|---|
| Verificação de propriedade | No caso de uso | No predicado da consulta |
| Entidade alheia | Pode ser materializada antes da rejeição | Não é retornada quando não corresponde |
| Tratamento de ausência | null ou dono incorreto | null |
| Contrato do repositório | Recebe ID | Recebe usuário e ID |
| Segurança | Pode ser correta se verificação for obrigatória | Pode ser correta se filtro for obrigatório |
| Escolha do professor | Alternativa explicada | Implementação adotada |

A preferência pela segunda opção se relaciona à redução de materialização de dados desnecessários e à expressão explícita da propriedade na consulta.

Não houve benchmark. Não é possível quantificar economia de memória, tráfego ou tempo a partir da gravação.

Uma consulta filtrada pela chave primária já pode ser eficiente; o ganho depende do plano de execução, volume, índices e configuração. A presença de dois critérios não torna obrigatório um índice composto. Avaliar índices com dados e planos reais é um complemento de engenharia, não uma etapa realizada nesta aula.

## 25. UpdateExpenseUseCase consolidado

Reconstrução do caso de uso após a alteração:

```csharp
public class UpdateExpenseUseCase : IUpdateExpenseUseCase
{
    private readonly IExpensesUpdateOnlyRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILoggedUser _loggedUser;

    public UpdateExpenseUseCase(
        IExpensesUpdateOnlyRepository repository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILoggedUser loggedUser)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _loggedUser = loggedUser;
    }

    public async Task Execute(long id, RequestExpenseJson request)
    {
        Validate(request);

        var loggedUser = await _loggedUser.Get();

        var expense = await _repository.GetById(loggedUser, id);

        if (expense is null)
        {
            throw new NotFoundException(
                ResourceErrorMessages.ExpenseNotFound);
        }

        _mapper.Map(request, expense);

        _repository.Update(expense);

        await _unitOfWork.Commit();
    }

    // Preservar a implementação de Validate da solução.
}
```

O exemplo é estrutural: o método Validate e os namespaces existentes não foram repetidos. A assinatura do DTO e o nome do recurso seguem a aula 117.

Observe que não é necessário manter uma segunda comparação de UserId no caso de uso quando o contrato e a implementação da consulta garantem o escopo pretendido.

Isso pressupõe que o user recebido pela consulta seja efetivamente a identidade autenticada, não uma entidade controlada pelo cliente.

## 26. AutoMapper e preservação da propriedade

**Complemento de segurança.**

Na atualização, o objetivo é modificar os atributos permitidos da despesa, não seu proprietário.

O padrão:

```csharp
_mapper.Map(request, expense);
```

mapeia para a instância existente. Ele não garante, por si só, que UserId ou Id jamais sejam alterados.

A proteção depende do DTO de entrada e da configuração do mapa.

Se futuramente o DTO contiver um campo de proprietário, será necessário garantir que esse valor não seja aplicado indevidamente.

Exemplo de configuração complementar:

```csharp
CreateMap<RequestExpenseJson, Expense>()
    .ForMember(dest => dest.Id, opt => opt.Ignore())
    .ForMember(dest => dest.UserId, opt => opt.Ignore());
```

Essa configuração é uma ilustração de proteção explícita dos identificadores, não uma mudança demonstrada pelo professor nesta aula.

O cadastro continua atribuindo UserId no caso de uso, após o mapeamento.

## 27. Da consulta sem resultado ao HTTP 404

A lógica reutiliza o tratamento de exceções estudado na aula 112.

```text
GetById(user, id)
       |
       +-- despesa correspondente -> atualiza
       |
       +-- null -> NotFoundException
                         |
                         v
                   ExceptionFilter
                         |
                         v
                    HTTP 404
```

O repositório expressa ausência através de null.

O caso de uso interpreta o resultado e lança a exceção conhecida.

A camada HTTP converte a exceção para o status e o corpo esperados pelo projeto.

Exemplo ilustrativo de resposta:

```json
{
  "errorMessages": [
    "Despesa não encontrada"
  ]
}
```

O texto segue a descrição oral da resposta; pontuação e tradução exatas dependem dos recursos.

## 28. Depuração do cenário negativo: outra conta tenta atualizar

O professor autentica a conta de ID 2, substitui o token no Swagger e realiza uma solicitação PUT para a despesa de ID 11, pertencente à conta de ID 1.

A entrada de atualização é preparada para passar pela validação.

O caso de uso recupera a conta autenticada e executa a consulta com os critérios:

```text
Expense.Id = 11
Expense.UserId = 2
```

A despesa existente possui UserId = 1. Portanto, não satisfaz o segundo critério.

A gravação mostra:

| Etapa | Resultado |
|---|---|
| Validação da entrada | Prossegue |
| Usuário recuperado | ID 2 |
| Despesa solicitada | ID 11 |
| Consulta restrita ao proprietário | null |
| NotFoundException | Fluxo de erro |
| Resposta Swagger | 404 Not Found |
| Mensagem | Despesa não encontrada |

A execução não chega ao mapeamento e ao commit de atualização no fluxo mostrado.

Não há uma consulta posterior ao banco para comprovar independentemente que todos os campos permaneceram inalterados.

## 29. Matriz de comportamento esperado

Considerando a despesa 11 pertencente à conta 1:

| Conta autenticada | Despesa solicitada | Resultado esperado |
|---|---|---|
| 1 | 11 | Pode atualizar se todas as demais regras forem satisfeitas |
| 2 | 11 | 404, recurso não acessível |
| 1 | ID inexistente | 404 |
| 2 | ID inexistente | 404 |
| Sem autenticação válida | Qualquer ID | Rejeição pelo pipeline de autenticação/autorização |

A segunda linha é demonstrada na aula.

A primeira, as demais linhas de inexistência após a refatoração e o cenário de autenticação ausente são expectativas derivadas da implementação e das aulas anteriores, não novas execuções comprovadas.

## 30. Limites da correção e próximos casos de uso

A proteção introduzida nesta aula restringe o caminho de atualização alterado.

Ela não torna automaticamente todas as operações de despesas seguras.

Outros casos de uso precisam aplicar regras equivalentes, conforme a operação:

| Operação | Regra esperada em um sistema privado por usuário |
|---|---|
| Cadastrar | Atribuir o proprietário autenticado |
| Consultar uma despesa | Retornar apenas recursos acessíveis |
| Listar | Restringir os resultados ao usuário |
| Atualizar | Restringir o recurso antes da modificação |
| Excluir | Restringir o recurso antes da exclusão |
| Gerar relatórios | Restringir os registros considerados no relatório |

A tabela é uma orientação complementar, coerente com o anúncio de revisar os demais casos de uso na próxima aula. Nenhum desses outros fluxos foi alterado nesta gravação.

Em aplicações com compartilhamento, administradores ou delegação, a regra de proprietário pode não ser a única forma legítima de autorização. O contrato do CashFlow apresentado nesta aula exige que a despesa pertença à conta autenticada.

## 31. Complemento: como testar a autorização por recurso

A infraestrutura de integração estudada nas aulas 181 a 190 permite criar testes para a nova regra.

Um teste de autorização pode preparar duas contas distintas e uma despesa da primeira, autenticar a segunda, enviar a atualização e verificar o resultado.

Matriz de testes sugerida:

| Cenário | Verificação |
|---|---|
| Cadastro autenticado | HTTP 201 e UserId correto na entidade persistida |
| Atualização pelo proprietário | Status de sucesso previsto no contrato e alteração persistida |
| Atualização por outra conta | HTTP 404 e ausência de alteração persistida |
| Despesa inexistente | HTTP 404 |
| Requisição sem credencial válida | Status previsto pelo pipeline |
| Campo de proprietário indevido no request | Não permite transferência não autorizada |

Esses testes são propostas didáticas. O professor não cria testes automatizados nesta aula.

O EF Core InMemory pode ajudar a testar o fluxo HTTP e os predicados de autorização, mas não reproduz todas as restrições relacionais do MySQL. Testes com banco relacional isolado podem complementar a cobertura de integridade referencial.

## 32. Complemento: consistência e concorrência

Filtrar a leitura pelo proprietário é suficiente para a intenção imediata quando a propriedade da despesa é estável e as demais operações respeitam a regra.

Se um sistema permitir transferência de propriedade ou modificações concorrentes relevantes, pode haver uma diferença entre o estado observado na leitura e aquele existente na gravação.

Nessas situações, é necessário avaliar estratégias como controle de concorrência otimista, operações condicionais ou transações adequadas ao contrato.

A aula não introduz transferência de propriedade, tokens de concorrência, controle transacional adicional nem política de autorização global.

Esses conceitos não devem ser confundidos com a refatoração efetivamente demonstrada.

## 33. Situação ao final da aula

| Etapa | Situação |
|---|---|
| Injeção de ILoggedUser no cadastro | Implementada |
| Recuperação do JWT e consulta de User | Confirmada em debug |
| Atribuição de UserId | Confirmada: 0 para 1 |
| Cadastro de despesa | HTTP 201 e registro consultado no banco |
| Injeção de ILoggedUser na atualização | Implementada |
| Alteração do contrato de GetById | Implementada |
| Consulta com Id e UserId | Implementada |
| Atualização por outra conta | HTTP 404 demonstrado |
| Atualização pelo proprietário após a mudança | Não demonstrada |
| Verificação posterior dos campos no banco após o PUT negado | Não demonstrada |
| Revisão dos demais casos de uso | Próxima etapa |
| Testes automatizados e cobertura | Não demonstrados |

A correção do cadastro e a rejeição da atualização alheia foram observadas manualmente na gravação.

## 34. Exercícios de revisão

1. Por que Expense.UserId permanecia igual a zero na implementação anterior?
2. Qual a responsabilidade de ILoggedUser?
3. Por que Get precisa ser aguardado com await?
4. Qual a diferença entre UserIdentifier e User.Id?
5. Em que momento UserId deve ser atribuído durante o cadastro?
6. Qual é a diferença entre autenticação e autorização?
7. Uma foreign key válida prova que a operação está autorizada?
8. Por que um endpoint protegido com Authorize ainda pode apresentar BOLA?
9. Qual era o problema de consultar uma despesa apenas pelo seu ID?
10. Explique o comportamento de expense is null || expense.UserId != loggedUser.Id.
11. Por que a ordem dessa condição evita NullReferenceException?
12. Qual a diferença entre || e | em uma expressão booleana?
13. Por que o professor utiliza HTTP 404 para a despesa de outra conta?
14. A RFC 9110 obriga a utilização de 404 em vez de 403?
15. Como a segunda alternativa transfere a filtragem ao repositório?
16. Por que o contrato GetById precisou ser modificado?
17. O que FirstOrDefaultAsync retorna quando nenhum registro corresponde?
18. Qual a diferença entre Map<Expense>(request) e Map(request, expense)?
19. Por que não redefinir UserId durante a atualização?
20. O professor mediu a economia de memória da nova consulta?
21. Quais resultados foram efetivamente observados?
22. Quais testes adicionais seriam úteis para validar a autorização?
23. Por que corrigir o UpdateExpenseUseCase não protege automaticamente os demais casos de uso?

## 35. Mapa mental e conclusão

```text
Propriedade das despesas
  |
  +-- Cadastro
  |     +-- ILoggedUser.Get()
  |     +-- AutoMapper cria Expense
  |     +-- Expense.UserId = User.Id
  |     +-- Add / Commit
  |     +-- 201 Created (observado)
  |
  +-- Atualização
  |     +-- ILoggedUser.Get()
  |     +-- problema: consulta somente por ID
  |     +-- alternativa 1: verifica proprietário no Use Case
  |     +-- alternativa 2: filtro no repositório (adotada)
  |           +-- GetById(User, id)
  |           +-- Id == id && UserId == user.Id
  |           +-- FirstOrDefaultAsync
  |           +-- null -> NotFoundException
  |           +-- 404 para outra conta (observado)
  |
  +-- Segurança
  |     +-- autenticação != autorização
  |     +-- integridade referencial != autorização
  |     +-- autorização em nível de objeto
  |     +-- evitar revelar recurso alheio
  |
  +-- Próxima etapa
        +-- revisar os demais casos de uso
```

O cadastro passa a identificar o proprietário pelo contexto autenticado, corrigindo a falha de foreign key.

A atualização passa a consultar o recurso dentro do conjunto pertencente ao usuário atual, evitando que outra conta altere uma despesa simplesmente informando seu identificador.

O professor confirma o cadastro bem-sucedido e a rejeição da atualização alheia. A revisão dos outros fluxos permanece pendente.

## Referências e continuidade

- [Aula 108 — AutoMapper e cadastro](108_AutoMapper_IMapper_Map_UseCase_Swagger_ProducesResponseType_201_400.md)
- [Aula 112 — NotFoundException e HTTP 404](112_NotFoundException_Validacao_Null_Heranca_Pattern_Matching_HTTP_404.md)
- [Aula 117 — Atualização, mapeamento e Unit of Work](117_Endpoint_PUT_Despesa_Parte_2_AutoMapper_Map_Objeto_Existente_UnitOfWork.md)
- [Aula 190 — Testes de integração e seeding](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md)
- [Aula 191 — Identificação do usuário](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md)
- [Aula 192 — ITokenProvider e acesso HTTP](192_ITokenProvider_HttpContextTokenValue_IHttpContextAccessor_Authorization_Bearer_Range_Trim_DI.md)
- [OWASP — API1:2023 Broken Object Level Authorization](https://api-security.owasp.org/editions/2023/en/0xa1-broken-object-level-authorization/)
- [RFC 9110 — HTTP Semantics, seção 15.5.4 (403 Forbidden)](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.5.4)
- [Microsoft Learn — Consulta eficiente com EF Core](https://learn.microsoft.com/pt-br/ef/core/performance/efficient-querying)
- [Microsoft Learn — Consultando dados com EF Core](https://learn.microsoft.com/ef/core/querying/)
- [Microsoft Learn — Índices no EF Core](https://learn.microsoft.com/en-us/ef/core/modeling/indexes)

As referências externas fundamentam os complementos; as implementações e resultados narrados são provenientes da transcrição.
