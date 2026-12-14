# Aula 194 — Exclusão e consultas de despesas por usuário: Delete, GetAll, GetById, FindAsync, AsNoTracking e Where

> **Objetivo:** completar a revisão dos casos de uso de despesas, limitar as consultas à conta autenticada e separar a verificação de existência e propriedade da preparação da exclusão, compreendendo os efeitos de tracking, FindAsync e execução diferida das consultas LINQ.
>
> **Pré-requisitos:** [Aula 109 — Listagem de despesas](109_Endpoint_GET_Todas_Despesas_ToListAsync_AutoMapper_Lista_200_204.md), [Aula 110 — AsNoTracking e ChangeTracker](110_Entity_Framework_Core_AsNoTracking_ChangeTracker_e_otimizacao_de_consultas.md), [Aula 111 — Consulta individual](111_Endpoint_GET_Despesa_por_ID_FirstOrDefaultAsync_Nullable_e_AutoMapper.md), [Aula 112 — NotFoundException](112_NotFoundException_Validacao_Null_Heranca_Pattern_Matching_HTTP_404.md), [Aula 113 — ISP e interfaces de repositórios](113_SOLID_ISP_Interface_Segregation_Principle_ReadOnly_WriteOnly_Repository.md), [Aula 115 — Exclusão](115_Endpoint_DELETE_Despesa_Repository_Remove_UnitOfWork_Documentacao_XML_HTTP_204_404.md), [Aula 116 — Implementação explícita e tracking](116_Endpoint_PUT_Despesa_Parte_1_Implementacao_Explicita_Interfaces_UpdateOnly_Tracking.md) e [Aula 193 — Cadastro e atualização por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, conferida diretamente no arquivo, 383 linhas, último marcador em 12min50s. O professor refatora DeleteExpenseUseCase, o contrato de Delete, a implementação de GetById de leitura, GetAll e GetExpenseByIdUseCase. Explica a alternativa de verificar apenas existência, escolhe FindAsync para a exclusão e demonstra no Swagger duas listagens de contas diferentes. Os relatórios ficam para a próxima aula.
>
> **Fidelidade:** os identificadores fonéticos são normalizados conforme as aulas anteriores. A assinatura GetById(User user, long id) segue a ordem adotada na aula 193; a ordem literal não é integralmente confirmada. Os nomes de campos, namespaces e DTOs são reconstruídos. O operador ! na chamada Remove é uma escolha ilustrativa de nulabilidade, pois a transcrição não confirma sua presença. A afirmação de que Remove não funciona com entidades consultadas usando AsNoTracking é corrigida explicitamente em seção própria, sem substituir a estratégia escolhida pelo professor. O cenário de corrida entre verificação e exclusão, AnyAsync, ExecuteDeleteAsync e testes adicionais são complementos, não implementações realizadas na aula. Os únicos novos testes manuais demonstrados são as duas listagens; exclusão e consulta individual são refatoradas, mas não exercitadas no Swagger nesta gravação. Nenhum código foi compilado independentemente. Credenciais e tokens da demonstração não são reproduzidos.

## 1. Contexto: completar a autorização sobre despesas

Na aula 193, o professor corrigiu dois fluxos:

- O cadastro passou a atribuir Expense.UserId a partir de ILoggedUser.Get().
- A atualização passou a consultar a despesa pelo ID e pelo proprietário.

A API já possui autenticação JWT, porém a autorização precisa ser aplicada em cada operação que lida com dados privados.

Nesta aula, o professor percorre os casos de uso restantes.

| Caso de uso | Regra necessária |
|---|---|
| Register | Associar a nova despesa ao usuário autenticado |
| Update | Buscar a despesa por ID e proprietário |
| Delete | Verificar se a despesa pertence à conta antes de remover |
| GetAll | Listar somente despesas da conta atual |
| GetById | Retornar somente a despesa acessível à conta |
| Relatórios | Filtrar os dados utilizados na geração — pendente |

As alterações são uma continuação da proteção contra acesso indevido em nível de objeto, estudada na aula 193 como BOLA/IDOR.

## 2. Identidade autenticada e isolamento lógico

A tabela Expenses pode armazenar despesas de várias contas. A propriedade UserId delimita a qual conta cada registro pertence.

Exemplo conceitual:

```text
Usuário 1 ─── despesas com UserId = 1
Usuário 2 ─── despesas com UserId = 2
Usuário 3 ─── despesas com UserId = 3
```

O fato de todos os registros estarem na mesma tabela não significa que devam estar acessíveis a todos os usuários autenticados.

O projeto utiliza isolamento lógico dos dados: os casos de uso consultam registros dentro do conjunto associado à identidade atual.

**Precisão:** isso não corresponde a criar um banco separado por usuário nem a implementar automaticamente segurança em nível de linha no banco (Row-Level Security). O filtro é aplicado pelo código da aplicação. Sua presença precisa ser garantida em todos os caminhos relevantes.

## 3. Retomando a interface ILoggedUser

O contrato em Domain permanece:

```csharp
public interface ILoggedUser
{
    Task<User> Get();
}
```

A implementação concreta e o registro de DI foram preparados nas aulas 191 e 192.

Para consumir esse serviço, os casos de uso recebem ILoggedUser no construtor e armazenam sua referência.

```csharp
private readonly ILoggedUser _loggedUser;

// Acrescentar ao construtor: ILoggedUser loggedUser
// No corpo:
_loggedUser = loggedUser;
```

No método Execute:

```csharp
var loggedUser = await _loggedUser.Get();
```

A variável loggedUser contém a entidade User, enquanto _loggedUser é uma referência ao serviço que a recupera.

O professor identifica justamente uma confusão entre essas duas variáveis ao ajustar a listagem.

## 4. Antes da refatoração: exclusão baseada somente no ID

Na aula 115, o repositório de escrita possuía uma função que retornava Task<bool>.

Reconstrução da versão anterior:

```csharp
public async Task<bool> Delete(long id)
{
    var expense = await _dbContext.Expenses
        .FirstOrDefaultAsync(expense => expense.Id == id);

    if (expense is null)
        return false;

    _dbContext.Expenses.Remove(expense);

    return true;
}
```

O caso de uso utilizava o retorno booleano:

```csharp
var result = await _repository.Delete(id);

if (result == false)
{
    throw new NotFoundException(
        ResourceErrorMessages.ExpenseNotFound);
}

await _unitOfWork.Commit();
```

O retorno expressava se uma despesa havia sido encontrada e marcada para exclusão.

Essa versão verificava a existência, mas não a propriedade do recurso.

## 5. O problema de autorizar apenas pelo ID

Considere a despesa 11 pertencente à conta 1, conforme a aula anterior.

Se a conta 2 chamar Delete(11) e a função não verificar UserId, encontrar a despesa pelo ID é insuficiente para permitir a exclusão.

A autenticação já estabeleceu a identidade da conta 2. A autorização deve impedir que ela remova o recurso de outra conta.

A correção segue a mesma política de ocultação adotada na atualização:

- Recurso inexistente: NotFoundException.
- Recurso pertencente a outra conta: NotFoundException.
- Recurso acessível: prosseguir com a remoção.

O filtro de exceções converte a exceção conhecida para HTTP 404, conforme a aula 112.

Não houve demonstração de exclusão indevida antes da refatoração.

## 6. Separando a verificação e a operação de exclusão

O professor decide transferir a verificação para o caso de uso, utilizando o repositório de leitura.

```text
DeleteExpenseUseCase
    |
    +-- ILoggedUser.Get()
    |
    +-- IExpensesReadOnlyRepository.GetById(user, id)
    |      |
    |      +-- null -> NotFoundException
    |      |
    |      +-- despesa acessível -> prosseguir
    |
    +-- IExpensesWriteOnlyRepository.Delete(id)
    |
    +-- IUnitOfWork.Commit()
```

A função Delete passa a assumir que o caso de uso já verificou a existência e a associação com o usuário.

Essa é uma precondição de uso da função, não uma garantia imposta pelo tipo long id.

A função interna de exclusão não recebe o usuário nesta implementação. A verificação da propriedade ocorre na consulta anterior.

## 7. Alterando o contrato de IExpensesWriteOnlyRepository

Antes:

```csharp
Task<bool> Delete(long id);
```

Depois:

```csharp
Task Delete(long id);
```

| Tipo | Significado |
|---|---|
| Task<bool> | Operação aguardável que produz um booleano |
| Task | Operação aguardável sem resultado de negócio retornado |

Task não equivale a void. O consumidor ainda pode utilizar await para aguardar a conclusão da operação, e exceções podem ser propagadas.

A retirada do booleano não significa que o método não possa falhar. Significa que ele não utiliza mais true/false para comunicar a existência do recurso.

Outros membros da interface de escrita, como Add, devem ser preservados.

## 8. Injeção do repositório de leitura no DeleteExpenseUseCase

O professor acrescenta IExpensesReadOnlyRepository ao construtor.

A estrutura reconstruída das dependências é:

```csharp
private readonly IExpensesWriteOnlyRepository _repository;
private readonly IExpensesReadOnlyRepository _expenseReadOnly;
private readonly IUnitOfWork _unitOfWork;
private readonly ILoggedUser _loggedUser;
```

O caso de uso passa a depender de dois contratos de repositório:

- Leitura para verificar se há uma despesa acessível.
- Escrita para preparar a exclusão.

A organização segue a segregação de interfaces estudada na aula 113.

ISP não proíbe que um consumidor utilize mais de uma interface. Ele procura evitar obrigar consumidores a depender de operações de que não precisam.

## 9. Modificando o GetById de leitura

O método da interface de leitura passa a receber a identidade do usuário:

```csharp
Task<Expense?> GetById(User user, long id);
```

O professor observa uma colisão entre o nome da entidade User e um namespace chamado User. Por isso, utiliza a qualificação Entities.User.

Exemplo de resolução de nome:

```csharp
Task<Expense?> GetById(Entities.User user, long id);
```

A forma acima pressupõe que Entities seja resolvido no namespace ou pelos imports existentes. Caso necessário, utilizar o nome totalmente qualificado ou um alias.

Exemplo complementar:

```csharp
using UserEntity = CashFlow.Domain.Entities.User;
```

```csharp
Task<Expense?> GetById(UserEntity user, long id);
```

O alias é apenas uma alternativa de organização, não uma alteração demonstrada na gravação.

## 10. Implementação do GetById de leitura

Como a aula 193 já havia modificado a consulta de atualização, o professor reaproveita o mesmo predicado no método de leitura:

```csharp
async Task<Expense?> IExpensesReadOnlyRepository.GetById(
    User user, long id)
{
    return await _dbContext.Expenses
        .AsNoTracking()
        .FirstOrDefaultAsync(expense =>
            expense.Id == id &&
            expense.UserId == user.Id);
}
```

A ordem dos parâmetros é reconstruída de acordo com a aula 193.

A consulta exige duas correspondências:

1. A despesa solicitada.
2. Seu proprietário.

Se qualquer uma delas falhar, o resultado será null.

A consulta de leitura continua utilizando AsNoTracking, enquanto a consulta de atualização mantém a finalidade de carregar a entidade para alteração.

## 11. Dois GetById com a mesma assinatura

Com a mudança, ambas as interfaces voltam a declarar a mesma assinatura:

```csharp
Task<Expense?> GetById(User user, long id);
```

A implementação explícita permite preservar comportamentos diferentes:

```csharp
async Task<Expense?> IExpensesReadOnlyRepository.GetById(
    User user, long id)
{
    return await _dbContext.Expenses
        .AsNoTracking()
        .FirstOrDefaultAsync(e =>
            e.Id == id && e.UserId == user.Id);
}

async Task<Expense?> IExpensesUpdateOnlyRepository.GetById(
    User user, long id)
{
    return await _dbContext.Expenses
        .FirstOrDefaultAsync(e =>
            e.Id == id && e.UserId == user.Id);
}
```

O método selecionado depende do contrato pelo qual o consumidor acessa o repositório.

Não se trata de sobrecarga diferenciada apenas pelo tipo de retorno. São implementações qualificadas pelas respectivas interfaces.

## 12. DeleteExpenseUseCase consolidado

Reconstrução completa da estrutura após a refatoração:

```csharp
public class DeleteExpenseUseCase : IDeleteExpenseUseCase
{
    private readonly IExpensesWriteOnlyRepository _repository;
    private readonly IExpensesReadOnlyRepository _expenseReadOnly;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILoggedUser _loggedUser;

    public DeleteExpenseUseCase(
        IExpensesWriteOnlyRepository repository,
        IExpensesReadOnlyRepository expenseReadOnly,
        IUnitOfWork unitOfWork,
        ILoggedUser loggedUser)
    {
        _repository = repository;
        _expenseReadOnly = expenseReadOnly;
        _unitOfWork = unitOfWork;
        _loggedUser = loggedUser;
    }

    public async Task Execute(long id)
    {
        var loggedUser = await _loggedUser.Get();

        var expense = await _expenseReadOnly
            .GetById(loggedUser, id);

        if (expense is null)
        {
            throw new NotFoundException(
                ResourceErrorMessages.ExpenseNotFound);
        }

        await _repository.Delete(id);

        await _unitOfWork.Commit();
    }
}
```

Os nomes de campos e a chave de recurso seguem os materiais anteriores. Importar os namespaces reais da solução.

O código não encaminha a entidade de leitura ao método Delete; continua passando seu identificador.

Se a consulta não retornar uma despesa acessível, a exceção interrompe a operação antes de Delete e Commit.

## 13. Primeira versão do novo Delete: FirstAsync

O professor inicialmente substitui FirstOrDefaultAsync por FirstAsync:

```csharp
public async Task Delete(long id)
{
    var expense = await _dbContext.Expenses
        .FirstAsync(expense => expense.Id == id);

    _dbContext.Expenses.Remove(expense);
}
```

FirstAsync representa a expectativa de que a despesa existe.

| Método | Nenhum resultado |
|---|---|
| FirstAsync | Lança InvalidOperationException |
| FirstOrDefaultAsync | Retorna default (null para Expense) |

No entanto, essa não é a versão final da aula. O professor identifica que a busca é pela chave primária e escolhe FindAsync.

## 14. FindAsync: localização pela chave primária

A versão final da busca é:

```csharp
var expense = await _dbContext.Expenses.FindAsync(id);
```

FindAsync procura uma entidade pelos valores de sua chave primária.

Seu comportamento é diferente de executar sempre uma consulta LINQ por predicado:

1. Verifica se existe uma entidade com essa chave já rastreada pelo contexto.
2. Se existir, retorna essa instância sem nova consulta ao banco.
3. Caso contrário, consulta o armazenamento.
4. Se encontrar a entidade, passa a rastreá-la.
5. Se não encontrar, retorna null.

Isso é adequado a uma busca simples pela chave primária, quando essa chave identifica o recurso pretendido.

**Importante:** FindAsync(id) não acrescenta automaticamente UserId à busca. No código do curso, a autorização depende da verificação anterior. FindAsync não deve substituir sozinho o GetById filtrado pelo proprietário.

## 15. FindAsync, FirstAsync e FirstOrDefaultAsync

| Característica | FindAsync | FirstAsync | FirstOrDefaultAsync |
|---|---|---|---|
| Busca | Chave primária | Predicado ou sequência | Predicado ou sequência |
| Pode combinar Id e UserId em um predicado explícito | Não dessa forma | Sim | Sim |
| Verifica primeiro entidade rastreada por chave | Sim | Não utiliza esse atalho de Find | Não utiliza esse atalho de Find |
| Ausência | null | Exceção | default |
| Uso na aula | Delete final | Versão intermediária | GetById de leitura |

Uma consulta LINQ com tracking pode reutilizar uma instância já rastreada durante a materialização, mas isso não é o mesmo que o atalho de busca de FindAsync.

A escolha depende do tipo de consulta e da necessidade de representar ausência.

## 16. Implementação final do Delete no repositório

Reconstrução:

```csharp
public async Task Delete(long id)
{
    var expense = await _dbContext.Expenses.FindAsync(id);

    _dbContext.Expenses.Remove(expense!);
}
```

O professor assume que o recurso existe porque o caso de uso realizou a consulta prévia.

O operador null-forgiving (!) é mostrado aqui como forma de representar essa premissa ao compilador; a transcrição não confirma se foi escrito exatamente assim.

Esse operador não protege contra null em runtime.

Se FindAsync retornar null, Remove não receberá uma entidade válida e a operação falhará. Uma implementação mais robusta pode tratar explicitamente a ausência, conforme o contrato do projeto.

O método não chama SaveChanges. A confirmação permanece sob responsabilidade da Unit of Work.

## 17. Remove, EntityState.Deleted e Commit

A exclusão no padrão tradicional do EF Core possui duas etapas distintas.

```csharp
_dbContext.Expenses.Remove(expense);
```

Remove prepara a exclusão no ChangeTracker. Para uma entidade existente, o contexto normalmente registra o estado Deleted.

```csharp
await _unitOfWork.Commit();
```

Commit chama o mecanismo de persistência configurado no projeto, que envia as alterações pendentes ao banco.

Fluxo:

```text
FindAsync -> entidade rastreada
    |
    v
Remove -> estado Deleted
    |
    v
Commit / SaveChangesAsync
    |
    v
DELETE efetivado no armazenamento
```

Há particularidades: uma entidade recém-adicionada, ainda não persistida, pode ser removida do rastreamento em vez de ser marcada Deleted.

A aula trata da exclusão de uma despesa anteriormente persistida.

## 18. Correção importante: AsNoTracking não impede Remove

O professor justifica a segunda busca dizendo que Remove só funcionaria se a entidade não fosse obtida com AsNoTracking.

Essa afirmação não é tecnicamente correta como regra geral.

AsNoTracking desabilita o rastreamento automático dos resultados daquela consulta. Entretanto, Remove pode começar a rastrear uma entidade desconectada e marcá-la para exclusão.

Exemplo complementar:

```csharp
var expense = await dbContext.Expenses
    .AsNoTracking()
    .FirstOrDefaultAsync(e =>
        e.Id == id && e.UserId == userId);

if (expense is not null)
{
    dbContext.Expenses.Remove(expense);
    await dbContext.SaveChangesAsync();
}
```

Esse fluxo pode funcionar, desde que a entidade e seu estado sejam compatíveis com o contexto.

Um possível problema real é existir outra instância da mesma chave já rastreada pelo DbContext. O EF Core pode rejeitar o rastreamento de duas instâncias diferentes com a mesma identidade.

Portanto:

| Afirmação | Precisão técnica |
|---|---|
| AsNoTracking produz entidade não rastreada | Correto |
| A entidade se torna imutável | Incorreto |
| Remove nunca aceita entidade desconectada | Incorreto |
| A operação de escrita pode optar por carregar uma entidade rastreada | Correto |

A escolha do professor de manter a recuperação da entidade de exclusão dentro do repositório de escrita é uma decisão de arquitetura válida; a justificativa não deve ser confundida com uma limitação absoluta da API do EF Core.

Essa correção também já havia sido registrada na aula 115.

## 19. A separação de leitura e escrita não é uma barreira de segurança

O professor prefere que o caso de uso não receba uma entidade rastreada da interface de leitura, pois não quer incentivar alterações indevidas nesse fluxo.

A separação das interfaces ajuda a expressar a intenção de cada operação.

Contudo, uma entidade retornada sem tracking pode ter suas propriedades alteradas em memória. Também pode ser explicitamente anexada a um contexto posteriormente.

AsNoTracking não controla permissões nem impede operações de escrita em outras interfaces.

A segurança da aplicação depende da autorização, do contrato de entrada, da implementação dos repositórios e da composição correta dos casos de uso.

## 20. Duas consultas: custos e precondições

Na implementação escolhida:

```text
Consulta 1: GetById(user, id)
    -> verifica propriedade e materializa despesa sem tracking

Consulta 2: FindAsync(id)
    -> obtém entidade para exclusão

Commit
    -> efetiva exclusão
```

A primeira consulta não deixa sua entidade rastreada por esse carregamento. Por isso, FindAsync normalmente precisará buscar novamente o registro, salvo se outra operação já o tiver colocado no ChangeTracker.

A vantagem arquitetural é concentrar o carregamento para exclusão no repositório de escrita.

A desvantagem potencial é realizar uma busca adicional.

Nenhum benchmark foi apresentado. Não é possível quantificar o custo no projeto.

## 21. Alternativa mencionada pelo professor: verificar apenas existência

O professor sugere criar uma função que devolva booleano em vez de materializar a entidade completa.

O conceito pode ser implementado com AnyAsync:

```csharp
public async Task<bool> Exists(User user, long id)
{
    return await _dbContext.Expenses.AnyAsync(expense =>
        expense.Id == id &&
        expense.UserId == user.Id);
}
```

O nome Exists e o uso concreto de AnyAsync são complementos didáticos. O professor sugere uma função de existência, mas não a escreve nesta aula.

AnyAsync informa se pelo menos uma correspondência existe.

Para uma consulta relacional simples, o provedor pode traduzir esse predicado para uma operação de existência, sem materializar uma entidade Expense inteira.

O caso de uso poderia fazer:

```csharp
if (!await _expenseReadOnly.Exists(loggedUser, id))
{
    throw new NotFoundException(
        ResourceErrorMessages.ExpenseNotFound);
}
```

A implementação final do professor permanece com GetById e não cria Exists.

## 22. Complemento: concorrência entre a verificação e a exclusão

A verificação anterior não garante que o registro ainda existirá quando FindAsync ou Commit forem executados.

Outra operação pode excluir o mesmo recurso nesse intervalo.

Se a aplicação permitir alteração de proprietário, também pode ocorrer uma mudança na associação entre a autorização inicial e a gravação.

Esse tipo de problema é conhecido como TOCTOU (Time Of Check to Time Of Use): a condição verificada em um momento pode não permanecer verdadeira no instante de uso.

O curso não apresenta transferência de propriedade nem uma falha observada desse tipo. A ressalva é arquitetural.

Estratégias possíveis incluem:

- Consultar a entidade para exclusão utilizando Id e UserId na própria operação de escrita.
- Tratar ausência e conflitos de concorrência explicitamente.
- Definir uma política de concorrência e transações adequada.
- Quando compatível com o provedor, utilizar exclusão condicional que inclua o proprietário.

A estratégia deve manter a autorização vinculada ao recurso efetivamente alterado.

## 23. Complemento: ExecuteDeleteAsync como exclusão condicional

O EF Core disponibiliza, desde a versão 7, ExecuteDeleteAsync para provedores relacionais compatíveis.

Exemplo conceitual:

```csharp
var affected = await _dbContext.Expenses
    .Where(e =>
        e.Id == id &&
        e.UserId == loggedUser.Id)
    .ExecuteDeleteAsync();

if (affected == 0)
{
    throw new NotFoundException(
        ResourceErrorMessages.ExpenseNotFound);
}
```

A condição de propriedade integra a própria instrução de exclusão. O resultado indica a quantidade de linhas afetadas.

**Diferença arquitetural essencial:** ExecuteDeleteAsync executa a operação imediatamente, sem aguardar SaveChanges e sem utilizar o fluxo tradicional do ChangeTracker. Assim, não é uma substituição direta de Delete(id) no padrão de Unit of Work do curso.

Também exige suporte apropriado do provedor; não se deve presumir funcionamento no EF Core InMemory usado nos testes anteriores. O comportamento de concorrência e a composição de transações precisam ser avaliados.

O professor não implementa esse método nesta aula.

## 24. Refatoração de GetAll: todas as despesas de quem?

Antes, GetAll não recebia a identidade do usuário.

```csharp
Task<List<Expense>> GetAll();
```

Com múltiplas contas na mesma tabela, o significado esperado precisa ser:

> Obter todas as despesas pertencentes ao usuário autenticado.

O contrato passa a receber User:

```csharp
Task<List<Expense>> GetAll(User user);
```

Assim, o contexto de propriedade passa a ser um argumento explícito da consulta.

Não é necessário receber UserId do cliente pelo endpoint de listagem.

## 25. Where antes de ToListAsync

O professor acrescenta um filtro ao repositório:

```csharp
public async Task<List<Expense>> GetAll(User user)
{
    return await _dbContext.Expenses
        .AsNoTracking()
        .Where(expense => expense.UserId == user.Id)
        .ToListAsync();
}
```

Cada método possui uma responsabilidade:

| Operação | Finalidade |
|---|---|
| AsNoTracking | Configurar a consulta para não rastrear as entidades retornadas |
| Where | Acrescentar o predicado de propriedade |
| ToListAsync | Enumerar assincronamente a consulta e materializar o resultado em lista |

O filtro é construído antes da execução da consulta.

O professor explica que ToListAsync é o ponto em que a consulta é executada nesta cadeia.

## 26. IQueryable, expressão lambda e execução diferida

DbSet<Expense> permite construir consultas LINQ que o EF Core interpreta por meio de seu provedor.

```csharp
var query = _dbContext.Expenses
    .AsNoTracking()
    .Where(expense => expense.UserId == user.Id);
```

A variável query representa uma consulta ainda não materializada.

```csharp
var expenses = await query.ToListAsync();
```

A segunda instrução consome o resultado e produz uma lista.

**Precisão:** ToListAsync não é o único operador capaz de executar consultas. FirstOrDefaultAsync, AnyAsync, CountAsync e a enumeração também podem fazê-lo.

Where não possui uma versão assíncrona padrão de EF Core porque, nesse contexto, apenas compõe a consulta.

A execução assíncrona não transforma o DbContext em thread-safe; operações concorrentes sobre a mesma instância devem ser evitadas.

## 27. Filtrar no banco versus filtrar depois da materialização

Abordagem escolhida:

```csharp
var expenses = await _dbContext.Expenses
    .Where(e => e.UserId == user.Id)
    .ToListAsync();
```

Alternativa que deve ser evitada para esse propósito:

```csharp
var allExpenses = await _dbContext.Expenses.ToListAsync();

var expenses = allExpenses
    .Where(e => e.UserId == user.Id)
    .ToList();
```

A segunda versão carrega todos os registros antes de filtrar em memória.

| Aspecto | Where antes de ToListAsync | Where depois de ToListAsync |
|---|---|---|
| Local do filtro no exemplo relacional | Banco, se traduzível | Aplicação |
| Dados de outras contas | Não são materializados pelo filtro | Podem ser carregados para memória |
| Tráfego e alocações | Tendem a ser menores | Podem aumentar com o volume |
| Intenção de isolamento | Explicitada na consulta | Depende de uma etapa posterior |

SQL conceitual para a abordagem escolhida:

```sql
SELECT e.*
FROM Expenses AS e
WHERE e.UserId = @userId;
```

O SQL é ilustrativo, não capturado na aula. A tradução concreta depende do provedor.

## 28. GetAllExpensesUseCase consolidado

O caso de uso recupera a entidade do usuário e a fornece ao repositório:

```csharp
public async Task<ResponseExpensesJson> Execute()
{
    var loggedUser = await _loggedUser.Get();

    var result = await _repository.GetAll(loggedUser);

    return new ResponseExpensesJson
    {
        Expenses = _mapper
            .Map<List<ResponseShortExpenseJson>>(result)
    };
}
```

O retorno e os DTOs seguem a reconstrução da aula 109. O caso de uso mantém suas dependências de leitura e AutoMapper e recebe ILoggedUser no construtor.

Na demonstração, o Visual Studio introduz um underline no argumento e o professor corrige a chamada.

```csharp
// Incorreto: envia o serviço, não o usuário.
_repository.GetAll(_loggedUser);

// Correto: envia a entidade recuperada.
_repository.GetAll(loggedUser);
```

O primeiro argumento é do tipo ILoggedUser, incompatível com o parâmetro User. O segundo é a entidade resultante de await Get().

A configuração anterior do endpoint para HTTP 200 ou 204 conforme a lista continua sendo referência da aula 109; a gravação atual não testa uma conta sem despesas.

## 29. GetExpenseByIdUseCase: reutilizando a consulta corrigida

Como o GetById de leitura já foi modificado durante a refatoração da exclusão, o professor precisa apenas adaptar seu consumidor no caso de uso de consulta individual.

```csharp
public async Task<ResponseExpenseJson> Execute(long id)
{
    var loggedUser = await _loggedUser.Get();

    var result = await _repository
        .GetById(loggedUser, id);

    if (result is null)
    {
        throw new NotFoundException(
            ResourceErrorMessages.ExpenseNotFound);
    }

    return _mapper.Map<ResponseExpenseJson>(result);
}
```

A injeção de ILoggedUser já havia sido preparada pelo professor antes de demonstrar a alteração.

O repositório utilizado é IExpensesReadOnlyRepository.

O resultado esperado é retornar os detalhes somente quando o recurso pertence ao usuário. Caso contrário, reutiliza-se a política de 404.

O professor não executa esse endpoint nesta gravação.

## 30. Contratos consolidados após a refatoração

Trechos relevantes das interfaces:

```csharp
public interface IExpensesReadOnlyRepository
{
    Task<List<Expense>> GetAll(User user);

    Task<Expense?> GetById(User user, long id);

    // Preservar demais membros existentes, inclusive relatórios.
}

public interface IExpensesWriteOnlyRepository
{
    // Preservar Add e demais membros existentes.

    Task Delete(long id);
}

public interface IExpensesUpdateOnlyRepository
{
    Task<Expense?> GetById(User user, long id);

    void Update(Expense expense);
}
```

Os comentários representam membros omitidos e não sugerem sua remoção da solução.

A mudança de assinatura exige atualizar consumidores e eventuais mocks, builders e implementações que dependam dos contratos anteriores.

Não há demonstração de refatoração dos testes automatizados nesta aula.

## 31. Teste manual da listagem: usuário 1

O professor prepara previamente registros de duas contas no banco.

Autentica a conta de ID 1 e envia uma requisição ao endpoint de listagem com o token correspondente.

O Swagger retorna HTTP 200 e apresenta seis despesas:

| Despesa | Proprietário relatado |
|---|---:|
| Macbook | 1 |
| Aluguel | 1 |
| Supermercado | 1 |
| Transporte | 1 |
| Restaurante | 1 |
| Academia | 1 |

O professor compara o resultado com os registros do banco e observa que as despesas pertencentes à conta 2 não aparecem.

Os títulos seguem a narração; não são reconstruídos IDs, valores ou datas individuais ausentes da transcrição.

## 32. Teste manual da listagem: usuário 2

O professor autentica a conta de ID 2 e substitui a credencial utilizada no Swagger.

Ao executar novamente a listagem, aparecem cinco despesas:

| Despesa | Proprietário relatado |
|---|---:|
| Luz | 2 |
| Água | 2 |
| Internet | 2 |
| Roupas | 2 |
| Cinema | 2 |

A narração relata o retorno dessas cinco despesas sem incluir as da conta 1. O código 200 é explicitamente mencionado na primeira listagem; na segunda, o professor descreve a resposta bem-sucedida, sem repetir numericamente o status.

A demonstração confirma o isolamento lógico da listagem nos dois cenários observados.

Uma terceira conta é mencionada na tabela de usuários, mas não é utilizada nesse teste.

## 33. O que foi efetivamente validado?

| Etapa | Situação |
|---|---|
| DeleteExpenseUseCase com identidade autenticada | Refatorado |
| Verificação prévia pelo GetById de leitura | Implementada |
| Delete retorna Task em vez de Task<bool> | Implementado |
| Delete utiliza FindAsync | Implementado |
| GetAll filtra por UserId | Implementado |
| GetById de leitura filtra por ID e UserId | Implementado |
| Listagem da conta 1 | Seis despesas; HTTP 200 observado |
| Listagem da conta 2 | Cinco despesas; retorno relatado |
| Exclusão pelo proprietário após a mudança | Não executada nesta aula |
| Exclusão por outra conta | Não executada nesta aula |
| Consulta individual após a mudança | Não executada nesta aula |
| Suíte automatizada e cobertura | Não demonstradas |
| Relatórios | Próxima aula |

O professor afirma que os casos de uso CRUD foram corrigidos e sugere que o aluno teste os demais endpoints.

A afirmação de conclusão da refatoração não equivale à demonstração de aprovação de todos os cenários.

## 34. Complemento: matriz de testes recomendada

A infraestrutura de integração das aulas anteriores pode preparar contas e despesas para verificar as novas regras.

| Operação | Cenário | Expectativa conforme o contrato |
|---|---|---|
| GET lista | Conta 1 e conta 2 possuem despesas | Somente registros da conta autenticada |
| GET lista | Conta sem despesas | Resposta prevista para lista vazia |
| GET individual | Recurso próprio | Retorno dos detalhes |
| GET individual | Recurso de outra conta | 404 |
| DELETE | Recurso próprio | 204 e ausência do registro após persistência |
| DELETE | Recurso de outra conta | 404 e registro preservado |
| DELETE | Recurso inexistente | 404 |
| PUT | Recurso de outra conta | 404, sem alteração persistida |
| Qualquer endpoint protegido | Sem autenticação válida | Rejeição pelo pipeline |

Esses cenários são sugestões de cobertura, não testes escritos ou executados pelo professor.

O teste de exclusão negada deve verificar não somente o status HTTP, mas também que a despesa permaneceu no armazenamento.

O provedor InMemory pode exercitar o predicado e o fluxo HTTP, mas não reproduz integralmente as restrições e a semântica do banco relacional de produção.

## 35. Próxima etapa: relatórios

A aula encerra a revisão dos casos de uso CRUD, após cadastro e atualização na aula 193 e exclusão, listagem e consulta individual nesta aula.

Os casos de uso de geração de relatórios ainda precisam passar pela revisão.

A geração de arquivos deve considerar somente as despesas acessíveis ao usuário autenticado; do contrário, a listagem protegida poderia coexistir com um relatório que expõe dados de outras contas.

O professor anuncia uma abordagem diferente para os relatórios na próxima aula, mas não apresenta sua implementação.

Não é possível antecipar qual refatoração concreta será escolhida a partir desta transcrição.

## 36. Exercícios de revisão

1. Qual problema existia na versão original de Delete(long id)?
2. Por que Delete deixa de retornar Task<bool>?
3. Por que Task não é equivalente a void?
4. Qual é a função do repositório de leitura na nova exclusão?
5. O que acontece quando GetById não encontra uma despesa acessível?
6. Por que User pode precisar ser qualificado como Entities.User?
7. Qual a diferença entre os dois GetById implementados explicitamente?
8. Qual é a finalidade de AsNoTracking?
9. Remove consegue rastrear uma entidade anteriormente desconectada?
10. Quando pode haver conflito de rastreamento entre instâncias com a mesma chave?
11. Como FindAsync utiliza o ChangeTracker?
12. FindAsync permite adicionar um predicado arbitrário de proprietário?
13. O que FindAsync retorna quando não encontra a chave?
14. O operador ! impede null durante a execução?
15. Qual a diferença entre Remove e Commit?
16. Por que AnyAsync poderia evitar a materialização da entidade?
17. Qual o risco de verificar a propriedade e depois excluir por ID em operações separadas?
18. Por que ExecuteDeleteAsync não é substituição direta no padrão Unit of Work?
19. Qual é a finalidade de Where antes de ToListAsync?
20. O que é execução diferida?
21. Qual a diferença entre _loggedUser e loggedUser?
22. Quantas despesas apareceram em cada listagem demonstrada?
23. Quais operações ainda não foram testadas após a alteração?
24. Qual grupo de casos de uso permanece pendente de revisão?

## 37. Resumo e mapa mental

```text
Despesas por usuário
  |
  +-- ILoggedUser.Get() -> User autenticado
  |
  +-- DeleteExpenseUseCase
  |     +-- GetById(user, id), leitura sem tracking
  |     +-- null -> NotFoundException / 404
  |     +-- Delete(id): Task
  |     |     +-- FindAsync(id)
  |     |     +-- Remove -> Deleted
  |     +-- UnitOfWork.Commit()
  |
  +-- GetAllExpensesUseCase
  |     +-- GetAll(user)
  |     +-- AsNoTracking
  |     +-- Where(e => e.UserId == user.Id)
  |     +-- ToListAsync
  |     +-- DTOs
  |
  +-- GetExpenseByIdUseCase
  |     +-- GetById(user, id)
  |     +-- Id AND UserId
  |     +-- null -> HTTP 404
  |
  +-- Testes observados
  |     +-- conta 1: seis despesas
  |     +-- conta 2: cinco despesas
  |
  +-- Próxima aula
        +-- revisão da geração de relatórios
```

A principal evolução da aula é completar a delimitação dos recursos por usuário nos casos de uso CRUD de despesas.

O Delete separa a verificação de acesso da preparação da exclusão. O GetAll e o GetById passam a filtrar a identidade do proprietário diretamente nas consultas.

O conceito técnico que exige maior atenção é que AsNoTracking não impede uma remoção explícita por Remove. FindAsync foi a estratégia selecionada pelo professor, mas sua busca por chave primária não realiza a autorização por conta própria.

Os dois testes manuais de listagem demonstram que o filtro separa corretamente os resultados das contas observadas. A exclusão e a consulta individual ainda precisam de validação após a mudança, e os relatórios serão revisados posteriormente.

## Referências e continuidade

- [Aula 109 — GetAll e ToListAsync](109_Endpoint_GET_Todas_Despesas_ToListAsync_AutoMapper_Lista_200_204.md)
- [Aula 110 — AsNoTracking e ChangeTracker](110_Entity_Framework_Core_AsNoTracking_ChangeTracker_e_otimizacao_de_consultas.md)
- [Aula 111 — GetById e FirstOrDefaultAsync](111_Endpoint_GET_Despesa_por_ID_FirstOrDefaultAsync_Nullable_e_AutoMapper.md)
- [Aula 113 — Interface Segregation Principle](113_SOLID_ISP_Interface_Segregation_Principle_ReadOnly_WriteOnly_Repository.md)
- [Aula 115 — Delete e Remove](115_Endpoint_DELETE_Despesa_Repository_Remove_UnitOfWork_Documentacao_XML_HTTP_204_404.md)
- [Aula 116 — Implementação explícita e tracking](116_Endpoint_PUT_Despesa_Parte_1_Implementacao_Explicita_Interfaces_UpdateOnly_Tracking.md)
- [Aula 193 — Autorização por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md)
- [Microsoft Learn — DbSet.Remove](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.dbset-1.remove)
- [Microsoft Learn — Acesso às entidades rastreadas e FindAsync](https://learn.microsoft.com/en-us/ef/core/change-tracking/entity-entries)
- [Microsoft Learn — Tracking e no-tracking](https://learn.microsoft.com/en-us/ef/core/querying/tracking)
- [Microsoft Learn — Consultas assíncronas](https://learn.microsoft.com/en-us/ef/core/querying/async)
- [Microsoft Learn — Consultas eficientes](https://learn.microsoft.com/pt-br/ef/core/performance/efficient-querying)
- [Microsoft Learn — ExecuteUpdate e ExecuteDelete](https://learn.microsoft.com/pt-br/ef/core/saving/execute-insert-update-delete)
- [Microsoft Learn — Conflitos de concorrência](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)
- [OWASP — API1:2023 Broken Object Level Authorization](https://api-security.owasp.org/editions/2023/en/0xa1-broken-object-level-authorization/)

As referências externas fundamentam os complementos e correções técnicas. A implementação narrada e os resultados manuais são provenientes da transcrição do aluno.
