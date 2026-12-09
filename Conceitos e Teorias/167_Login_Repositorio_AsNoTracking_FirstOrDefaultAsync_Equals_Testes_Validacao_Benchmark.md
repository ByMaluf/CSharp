# Aula 167 — Conclusão do login: AsNoTracking, FirstOrDefaultAsync, testes e validação

> **Objetivo:** completar a consulta de usuários necessária ao login, compreender o rastreamento de entidades no EF Core, verificar o comportamento da autenticação e avaliar quando validar uma solicitação antes de consultar o banco.
>
> **Pré-requisito:** [Aula 166 — Login, BCrypt.Verify e InvalidLoginException](166_Login_BCrypt_Verify_GetUserByEmail_InvalidLoginException_HTTP401.md).
>
> **Fonte:** transcrição fornecida pelo aluno, com aproximadamente 8min46s. O professor implementa GetUserByEmail em UserRepository, utiliza AsNoTracking e FirstOrDefault, testa senhas corretas e incorretas no Swagger e discute a possibilidade de criar um validador de login. Decide não criar esse validador neste momento.
>
> **Fidelidade:** o sufixo Async de FirstOrDefaultAsync é reconstruído a partir do uso explícito de async/await; os campos, namespaces e assinaturas seguem a aula anterior. Os dados pessoais, senhas e hashes de demonstração foram substituídos por exemplos fictícios. Os resultados descritos como observados correspondem à narração do professor, não a testes executados independentemente. As correções sobre rastreamento, índices, políticas de senha e segurança são complementos técnicos, identificados separadamente. O código deste documento não foi compilado.

## 1. O que faltava na aula anterior?

Na aula 166, o caso de uso de login já realizava a busca por e-mail, verificava a senha contra o hash persistido e emitia um JWT quando as credenciais eram aceitas.

Entretanto, GetUserByEmail havia sido acrescentado apenas ao contrato IUserReadOnlyRepository. Faltava implementar sua consulta concreta na infraestrutura.

O professor explica que, se apagar o método provisório em UserRepository, o compilador informa que a classe não implementa todos os membros exigidos pela interface.

```csharp
public interface IUserReadOnlyRepository
{
    Task<bool> ExistsUserWithEmail(string email);

    Task<User?> GetUserByEmail(string email);
}
```

A classe concreta precisa implementar ambos os métodos. ExistsUserWithEmail continua atendendo ao cadastro; GetUserByEmail atende ao login.

Não confundir os dois contratos: verificar existência não exige recuperar os dados do usuário, enquanto autenticar com BCrypt exige recuperar o hash correspondente à conta.

## 2. Implementação de GetUserByEmail

O professor abre UserRepository, acrescenta async e implementa a consulta com await, DbSet Users, AsNoTracking e FirstOrDefaultAsync, utilizando Equals no predicado de e-mail.

Reconstrução do método:

```csharp
public async Task<User?> GetUserByEmail(string email)
{
    return await _dbContext.Users
        .AsNoTracking()
        .FirstOrDefaultAsync(user => user.Email.Equals(email));
}
```

Namespace necessário para as extensões do EF Core:

```csharp
using Microsoft.EntityFrameworkCore;
```

Cada elemento possui uma responsabilidade:

| Elemento | Responsabilidade |
|---|---|
| _dbContext.Users | Representar o conjunto consultável de usuários |
| AsNoTracking() | Não rastrear as entidades materializadas por esta consulta |
| FirstOrDefaultAsync(...) | Executar a consulta e obter o primeiro resultado ou o valor padrão |
| user => user.Email.Equals(email) | Definir a condição de seleção |
| await | Aguardar o resultado assíncrono |
| User? | Expressar a possibilidade de uma referência nula |

A consulta é delegada ao provider relacional. Não é necessário carregar todos os usuários em uma lista para depois procurar o e-mail.

## 3. AsNoTracking: consultas sem rastreamento

O EF Core utiliza o Change Tracker para acompanhar entidades associadas a um DbContext. Em consultas rastreadas, alterações efetuadas nas propriedades podem ser detectadas e persistidas posteriormente por SaveChanges ou SaveChangesAsync.

No login, a conta é recuperada para verificar a credencial e emitir um token. A operação demonstrada não altera a entidade nem chama Commit.

Por isso, o professor utiliza AsNoTracking.

```text
Consulta rastreada:
Banco -> entidade materializada -> Change Tracker
                               -> possíveis alterações
                               -> SaveChanges

Consulta sem rastreamento:
Banco -> entidade materializada -> leitura dos dados
                               -> sem rastreamento automático
```

### Correção importante

O professor explica que o usuário retornado não poderá ser atualizado. A formulação precisa é que AsNoTracking impede o rastreamento automático pela consulta, não torna o objeto C# imutável.

Se a propriedade Name possui setter público, ainda é possível atribuir outro valor à propriedade em memória.

```csharp
var user = await _dbContext.Users
    .AsNoTracking()
    .FirstOrDefaultAsync(u => u.Email.Equals(email));

if (user is not null)
{
    user.Name = "Nome alterado em memória";
}
```

Em um contexto novo, sem outra operação que anexe ou rastreie essa entidade, SaveChangesAsync não detectará automaticamente essa alteração como uma atualização a persistir.

Ainda seria possível anexar explicitamente a entidade ou realizar uma operação de atualização apropriada. Isso requer cuidado para não marcar propriedades indevidas como modificadas. Não utilizar AsNoTracking como controle de autorização ou como proteção contra mudanças no banco.

A Microsoft recomenda consultas sem rastreamento para muitos cenários de leitura. Elas frequentemente reduzem o trabalho de acompanhamento, mas não garantem melhor desempenho em todos os casos: a resolução de identidade de consultas rastreadas também pode ser vantajosa em determinados cenários.

## 4. FirstOrDefaultAsync e o resultado nulo

FirstOrDefaultAsync executa uma consulta assíncrona e retorna o primeiro elemento correspondente ao predicado ou default quando não há correspondência.

Para User, que é um tipo de referência, default é null.

```csharp
Task<User?> GetUserByEmail(string email);
```

O ponto de interrogação é uma anotação de nullable reference types. Ele comunica que o resultado da tarefa pode ser uma referência nula; a anotação não cria por si só nenhuma verificação em runtime.

| Método | Nenhum resultado | Mais de um resultado |
|---|---|---|
| FirstAsync | Lança exceção | Retorna um resultado |
| FirstOrDefaultAsync | Retorna default | Retorna um resultado |
| SingleAsync | Lança exceção | Lança exceção |
| SingleOrDefaultAsync | Retorna default | Lança exceção |
| AnyAsync | false | true |

FirstOrDefaultAsync corresponde ao comportamento esperado da aula: uma conta encontrada ou ausência de conta.

### Complemento: unicidade de e-mail

A utilização de FirstOrDefaultAsync não garante que exista somente uma conta correspondente. Sem restrição de unicidade, o método pode ocultar uma duplicidade de dados. Sem ordenação explícita, também não se deve presumir qual registro será escolhido quando vários satisfazem a condição.

SingleOrDefaultAsync poderia detectar mais de um resultado, mas não impedir a inserção de duplicatas.

Conforme a aula 159, uma restrição única no banco é a garantia de integridade apropriada. Sua existência não foi demonstrada nesta gravação.

## 5. Entendendo o predicado Equals

A expressão utilizada é:

```csharp
user => user.Email.Equals(email)
```

user representa uma entidade do conjunto consultado. A expressão seleciona os registros cujo e-mail corresponde ao argumento email.

Uma alternativa sintática comum seria:

```csharp
user => user.Email == email
```

O EF Core recebe uma árvore de expressão e o provider tenta traduzi-la para a linguagem de consulta do banco. Não se trata simplesmente de percorrer todos os objetos C# em memória.

Exemplo conceitual de SQL para MySQL, não capturado durante a aula:

```sql
SELECT *
FROM Users
WHERE Email = @email
LIMIT 1;
```

O SQL efetivo pode listar colunas específicas, utilizar aliases e outros detalhes de tradução.

**Complemento:** a semântica da igualdade de strings quando traduzida para SQL depende do provider e da collation da coluna. Não presumir que Equals em uma expressão EF Core produza necessariamente a mesma comparação ordinal, sensível a maiúsculas e minúsculas, de uma chamada CLR em memória.

O projeto deve manter uma política coerente de comparação de e-mails no cadastro, login e atualização de conta.

## 6. Repositório consolidado

Os métodos de leitura e escrita desenvolvidos nas aulas anteriores permanecem disponíveis.

```csharp
internal class UserRepository
    : IUserReadOnlyRepository, IUserWriteOnlyRepository
{
    private readonly CashFlowDbContext _dbContext;

    public UserRepository(CashFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> ExistsUserWithEmail(string email)
    {
        return await _dbContext.Users
            .AnyAsync(user => user.Email == email);
    }

    public async Task<User?> GetUserByEmail(string email)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                user => user.Email.Equals(email));
    }

    public async Task Add(User user)
    {
        await _dbContext.Users.AddAsync(user);
    }
}
```

O fragmento reúne o padrão das aulas 159, 160 e 167. Os namespaces devem corresponder aos arquivos reais.

AnyAsync responde a uma pergunta de existência e não materializa a entidade; por isso, não precisa de AsNoTracking para evitar rastreamento de User nessa consulta escalar.

GetUserByEmail materializa uma entidade e utiliza AsNoTracking porque o fluxo de login atual é de leitura.

Add prepara a entidade para persistência e depende da unidade de trabalho para confirmar as alterações.

Os registros de DI de IUserReadOnlyRepository e IUserWriteOnlyRepository já haviam sido preparados. O professor não cria um novo registro de repositório nesta aula.

## 7. Caso de uso de login completo

A implementação do repositório permite executar o fluxo desenvolvido na aula 166:

```csharp
public async Task<ResponseRegisteredUserJson> Execute(
    RequestLoginJson request)
{
    var user = await _userReadOnlyRepository
        .GetUserByEmail(request.Email);

    if (user is null)
        throw new InvalidLoginException();

    var passwordMatch = _passwordEncryptor.Verify(
        request.Password,
        user.Password);

    if (!passwordMatch)
        throw new InvalidLoginException();

    return new ResponseRegisteredUserJson
    {
        Name = user.Name,
        Token = _tokenGenerator.Generate(user)
    };
}
```

A senha apresentada é recebida no request; o hash está em user.Password. O método Verify utiliza o hash armazenado para verificar a credencial. Não se gera um novo hash com salt aleatório para comparar diretamente duas strings.

As duas falhas de credenciais convergem para InvalidLoginException, que representa HTTP 401 no padrão de tratamento de exceções do curso.

```text
POST de login
     |
     v
GetUserByEmail
     |
     +-- null -> InvalidLoginException
     |
     v
BCrypt.Verify(senha, hash)
     |
     +-- false -> InvalidLoginException
     |
     v
Generate(user)
     |
     v
HTTP 200 com nome e JWT
```

O código utiliza o identificador da conta já persistida. Não há necessidade de gerar um novo UserIdentifier no login nem de persistir novamente o hash.

## 8. Testes realizados pelo professor

O professor coloca um breakpoint, inicia a API com F5 e utiliza o endpoint de login no Swagger.

### Cenário A — Primeira conta, credenciais corretas

- A consulta recupera o usuário esperado, com Id 1.
- A propriedade Password contém o hash persistido.
- O resultado de GetUserByEmail não é nulo.
- Verify devolve true.
- O caso de uso retorna o nome e o token.

O contrato de sucesso é HTTP 200, definido na aula 166. Nesta gravação, o professor destaca visualmente o retorno correto de nome e token, sem ler expressamente o número do status de sucesso na narração.

### Cenário B — E-mail existente e senha incorreta

O professor modifica a senha, mantendo o mesmo e-mail.

- O repositório continua encontrando a conta.
- Verify recebe a senha modificada e o hash correspondente.
- passwordMatch é false.
- InvalidLoginException é lançada.
- O Swagger apresenta HTTP 401 e a mensagem de e-mail e/ou senha inválidos.

Esse teste evidencia a separação entre localizar uma conta e autenticar sua credencial.

### Cenário C — Segunda conta com senha incorreta e depois correta

O professor realiza uma tentativa incorreta com outra conta e, em seguida, corrige a senha.

As duas contas haviam sido cadastradas com a mesma senha, mas possuem hashes diferentes devido ao uso de salts diferentes.

Na tentativa correta, Verify retorna true mesmo que o hash da segunda conta seja diferente do hash da primeira. O Swagger retorna o nome correspondente à segunda conta e seu token.

Os valores pessoais, senhas e fragmentos dos hashes não são reproduzidos. O ponto relevante é que a validação usa o hash da conta localizada, não o hash de outro usuário.

### Cobertura efetivamente demonstrada

| Cenário | Estado na gravação |
|---|---|
| Primeira conta com credenciais válidas | Sucesso observado |
| Primeira conta com senha incorreta | HTTP 401 observado |
| Segunda conta com senha incorreta | Falha narrada |
| Segunda conta com senha correta | Sucesso observado |
| E-mail inexistente | Caminho implementado, sem teste explícito |
| Request malformado | Não testado |
| Token expirado ou adulterado | Não testado |
| Teste automatizado | Não demonstrado |

O professor conclui que o fluxo de login está funcional para os casos testados. Isso não significa que todas as condições de segurança tenham sido verificadas.

## 9. É necessário um LoginValidator?

O professor apresenta duas posições sobre a validação do request antes de consultar o banco.

### Abordagem A — Validar previamente

Se o e-mail possui formato inadequado ou a senha não atende às condições esperadas, uma validação prévia pode rejeitar a solicitação sem realizar a consulta.

Vantagens apontadas:

- Evitar I/O desnecessário.
- Reduzir processamento de entradas evidentemente inválidas.
- Economizar recursos do banco.

### Abordagem B — Consultar diretamente

Outra posição é que o próprio fluxo de autenticação rejeitará as credenciais que não correspondem a uma conta válida. Uma validação adicional de formato poderia ser dispensada nesse cenário.

O professor considera as duas estratégias possíveis. Ele associa a primeira a cenários de maior volume de usuários e decide não criar um LoginValidator no CashFlow naquele momento, deixando a implementação como exercício opcional.

O professor também recomenda medir o desempenho antes de realizar otimizações.

## 10. Validação estrutural não é política de criação de senha

**Complemento técnico.** A discussão da aula menciona verificar letras maiúsculas, minúsculas, números e símbolos antes da consulta. É importante distinguir essa ideia das regras de autenticação.

| Tipo de validação | Cadastro ou alteração de senha | Login |
|---|---|---|
| Campos obrigatórios | Aplicável | Aplicável conforme contrato |
| Limites de entrada | Aplicável | Aplicável conforme formato e algoritmo |
| Formato do e-mail | Conforme política de cadastro | Conforme identidade aceita pelo sistema |
| Política de complexidade da nova senha | Aplicável quando adotada | Não deve ser reaplicada automaticamente |
| Correspondência com credencial existente | Não é a finalidade do cadastro | Essencial |

Se o projeto modificar a política de senhas, usuários antigos podem possuir credenciais válidas que não atendem às novas regras. Reaplicar o PasswordValidator de cadastro durante o login pode bloquear essas contas indevidamente.

Exemplo: uma conta cadastrada sob política anterior permite uma senha de oito caracteres. Uma política futura exige doze caracteres. O login deve continuar verificando a credencial existente ou seguir um fluxo explícito de atualização de credencial, e não simplesmente rejeitá-la como se fosse uma nova senha.

A autenticação precisa respeitar exatamente a senha cadastrada. Evitar Trim, alteração de maiúsculas/minúsculas ou truncamento silencioso da senha.

## 11. Exemplo opcional de validação estrutural

O código a seguir é uma proposta de estudo, não a implementação escolhida pelo professor.

```csharp
public class LoginValidator
    : AbstractValidator<RequestLoginJson>
{
    public LoginValidator()
    {
        RuleFor(request => request.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .EmailAddress();

        RuleFor(request => request.Password)
            .NotEmpty();
    }
}
```

Esse exemplo pressupõe a política de e-mails e senhas não vazias adotada pelo CashFlow. Em aplicações que admitem outras formas de identidade ou credenciais antigas, ajustar a validação ao contrato efetivamente aceito.

Não reutiliza a política de complexidade da aula 157.

Além disso, em um sistema real é necessário estabelecer limites apropriados para o tamanho das entradas, considerando o formato das credenciais, o algoritmo de hashing e a proteção contra consumo excessivo de recursos. Não truncar senhas para satisfazer limites.

Se a aplicação utilizar esse validador no caso de uso, pode decidir tratar a falha como uma solicitação malformada (por exemplo, HTTP 400) ou como falha de autenticação genérica, conforme o contrato e a política de segurança. Não revelar se uma conta existe nem alterar a resposta com base em informações privadas da conta.

Não há necessidade de adicionar essa classe para acompanhar o código final da aula 167: o professor opta por continuar sem ela.

## 12. Desempenho: volume de registros, índices e benchmark

**Complemento técnico.** O professor argumenta que, em um banco grande, uma busca desnecessária pode representar desperdício de recursos. A preocupação é válida, mas a conclusão de que a consulta necessariamente verifica todos os registros precisa de ressalva.

O mecanismo de banco pode utilizar um índice para localizar o e-mail sem examinar cada linha da tabela. O plano de execução depende dos índices, estatísticas, collation, tipos e expressão efetivamente traduzida.

Exemplo de configuração EF Core para avaliar unicidade e busca:

```csharp
modelBuilder.Entity<User>()
    .HasIndex(user => user.Email)
    .IsUnique();
```

A restrição precisa ser aplicada ao esquema real por uma migration revisada. Antes de criá-la, tratar duplicidades existentes e confirmar o comportamento esperado de comparação de strings. Não é uma alteração realizada nesta aula.

Uma busca indexada ainda possui custo: comunicação, disponibilidade da conexão, execução SQL e materialização do resultado. A verificação BCrypt também possui custo computacional deliberado.

Assim, o volume de registros não é o único critério para decidir sobre um validador prévio. Considere distribuição de entradas inválidas, custo do hash, latência de banco e objetivos de segurança.

### Como avaliar com medições

Benchmark é uma medição controlada de desempenho para comparar alternativas.

Um plano de estudo poderia comparar o login com e sem validação estrutural, mantendo o mesmo banco, dados e condições de execução:

| Métrica | O que investigar |
|---|---|
| Consultas ao banco | Quantas são evitadas por entradas inválidas? |
| Latência | Qual o tempo de resposta, incluindo percentis? |
| CPU | Qual o custo da validação e do BCrypt? |
| Throughput | Quantas solicitações são processadas em um intervalo? |
| Plano de execução | O banco utiliza o índice pretendido? |

Executar medições com entradas válidas e inválidas, diferentes tamanhos de base e carga concorrente controlada. Utilizar dados sintéticos e evitar registrar senhas ou tokens.

O professor recomenda benchmark, mas não executa uma medição nesta gravação. Nenhum valor de latência, economia ou ganho percentual foi demonstrado.

## 13. Segurança e testes adicionais

**Complementos, não implementações da aula.**

O fluxo conclui a emissão de JWT após verificar uma senha. Ainda é necessário proteger a autenticação contra tentativas excessivas, tratar erros de infraestrutura e configurar a validação dos tokens nos endpoints protegidos.

Reutilizar a mensagem genérica de credenciais inválidas reduz a divulgação de quais contas existem. Contudo, o retorno antecipado quando não existe usuário pode produzir diferenças temporais em relação ao caminho que executa BCrypt. A OWASP recomenda avaliar essas diferenças juntamente com limitação de tentativas e mecanismos apropriados de autenticação.

AsNoTracking não impede acesso indevido a dados. A consulta deve permanecer restrita à operação de autenticação, e seu resultado interno não deve ser serializado diretamente ao cliente, pois inclui o hash da senha.

Não registrar credenciais, hashes ou tokens em logs de depuração. Utilizar HTTPS nas requisições de login.

### Testes de unidade propostos

| Cenário | Comportamento a verificar |
|---|---|
| GetUserByEmail retorna null | Lança InvalidLoginException; não gera token |
| Usuário existe, Verify retorna false | Lança a mesma exceção; não gera token |
| Usuário existe, Verify retorna true | Devolve nome e token da conta |
| Falha na consulta | Não retorna sucesso indevido |
| Falha na geração do token | Não retorna resposta normal de login |

Utilizar doubles dos três contratos do caso de uso. Os testes de integração podem verificar o repositório real, as respostas HTTP e a correspondência entre e-mail e credencial armazenada.

A verificação criptográfica do JWT exige testes próprios. Decodificar ou retornar uma string JWT não comprova que a API rejeita tokens adulterados ou expirados.

## 14. Exercícios e revisão

1. Implemente uma consulta de cliente por e-mail em um repositório utilizando FirstOrDefaultAsync.
2. Explique por que AsNoTracking é apropriado para o login atual.
3. Diferencie ausência de resultado, resultado duplicado e falha de infraestrutura.
4. Compare AnyAsync, FirstOrDefaultAsync e SingleOrDefaultAsync.
5. Explique por que uma entidade consultada sem rastreamento ainda pode ser alterada em memória.
6. Descreva os caminhos de sucesso e falha do caso de uso de login.
7. Explique por que a mesma senha pode autenticar duas contas que possuem hashes distintos, desde que cada conta tenha sido cadastrada com essa senha.
8. Proponha regras estruturais para um request de login que não bloqueiem credenciais antigas apenas por mudanças na política de complexidade.
9. Explique como um índice pode modificar o custo da busca por e-mail.
10. Planeje um benchmark para comparar consultas com e sem validação prévia.

**Respostas orientadoras:** FirstOrDefaultAsync retorna null para User quando não encontra resultado; AsNoTracking evita o acompanhamento automático da entidade; SingleOrDefaultAsync detecta multiplicidade; Verify utiliza os parâmetros da credencial persistida; validação estrutural e política de criação de senha são diferentes; índices podem reduzir a necessidade de examinar registros; otimizações devem ser avaliadas por medições representativas.

### Referências para aprofundamento

Documentação consultada para os complementos sobre rastreamento, consultas eficientes e segurança:

- [EF Core — Tracking versus No-Tracking Queries](https://learn.microsoft.com/ef/core/querying/tracking)
- [EF Core — Efficient Querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying)
- [EF Core — Change Tracking](https://learn.microsoft.com/en-gb/ef/core/change-tracking/)
- [OWASP — Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html)

**Conclusão:** nesta aula, o professor completa a consulta por e-mail e demonstra o login funcional com emissão de JWT e rejeição de senha incorreta. A decisão de não implementar LoginValidator é específica do estágio atual do projeto. Os conhecimentos são aplicáveis a outros sistemas com autenticação, consultas de leitura e validação de entrada. A autenticação de endpoints protegidos, autorização por papéis e testes automatizados continuam fora do escopo desta gravação.
