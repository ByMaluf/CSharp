# Aula 158 — Segurança de senhas: BCrypt, IPasswordEncryptor, AutoMapper, aliases e DI

> **Objetivo:** compreender por que senhas nunca devem ser persistidas em texto puro e implementar uma abstração para gerar hashes de senhas, separando a regra de negócio da biblioteca utilizada.
>
> **Pré-requisito:** [Aula 157 — PasswordValidator, Regex e mensagens de validação](157_PasswordValidator_Regex_GeneratedRegex_IsValid_MessageFormatter_AppendArgument_String_Interpolation.md).
>
> **Fonte:** transcrição de aproximadamente 16min, lida integralmente do arquivo fornecido. O professor explica riscos de vazamento de senhas, apresenta uma interface no Domain, modifica o caso de uso e o AutoMapper, instala BCrypt.Net-Next em Infrastructure, utiliza um alias de tipo e registra a implementação como Scoped.
>
> **Fidelidade:** os nomes IPasswordEncryptor, Encrypt, BCrypt e o pacote BCrypt.Net-Next são identificáveis na narração. A capitalização de alguns nomes, namespaces, nome do campo privado e modificadores não são integralmente confirmados; os exemplos são reconstruções. O professor usa o termo criptografia para o hash de senha. Neste material, preservamos os nomes do código do curso, mas distinguimos tecnicamente hashing de criptografia reversível. Salt, fator de custo, verificação de hash, limites de entrada e recomendações de segurança são complementos fundamentados na documentação da biblioteca e da OWASP. A versão exata do pacote não é narrada. Nenhuma persistência, execução de login ou teste automatizado é demonstrado nesta aula.

## 1. O problema de armazenar senhas em texto puro

O cadastro recebe nome, e-mail e senha. Nas aulas anteriores, o request era validado e mapeado para User com AutoMapper.

Antes da alteração desta aula:

```text
RequestRegisterUserJson
  Name
  Email
  Password (texto puro)
          |
          v
      Validação
          |
          v
      AutoMapper
          |
          v
User.Password (texto puro)
          |
          v
Futura persistência: insegura se feita diretamente
```

O professor explica que salvar diretamente essa entidade faria com que senhas ficassem legíveis no banco. A aula não demonstra que o cadastro anterior já tenha persistido senhas; descreve o risco de implementar a persistência sem proteção.

Um exemplo fictício de armazenamento inadequado seria uma coluna Password contendo diretamente a senha informada pelo usuário. Qualquer pessoa com acesso indevido aos dados poderia lê-la sem precisar realizar outra operação.

O professor aponta três consequências principais:

- **Reputação:** perda de confiança no projeto ou na organização.
- **Responsabilidade jurídica:** problemas decorrentes da proteção inadequada de informações pessoais.
- **Privacidade:** comprometimento das contas dos usuários, inclusive em outros serviços quando reutilizam credenciais.

O professor menciona a LGPD no Brasil e a GDPR na Europa. A referência é uma motivação geral para segurança, não uma análise jurídica. As obrigações, responsabilidades e consequências de um incidente dependem do contexto e da legislação aplicável; não decorrem automaticamente de qualquer vazamento. Também não se estabelece nesta aula que essas normas prescrevam especificamente BCrypt.

A reutilização de senhas amplia o impacto potencial de um incidente. Armazenar hashes adequados reduz a exposição direta da credencial, mas não elimina o risco de comprometimento.

## 2. Hashing, criptografia e codificação

**Fundamentação complementar.**

A expressão "criptografar a senha" aparece várias vezes na aula. O algoritmo escolhido, BCrypt, é um mecanismo de hashing de senhas, não de criptografia reversível.

| Operação | Finalidade | Reversibilidade |
|---|---|---|
| Codificação | Representar dados em outro formato, como Base64 | Reversível sem segredo |
| Criptografia | Proteger conteúdo com uma chave | Recuperável com os recursos criptográficos apropriados |
| Hashing | Produzir uma representação derivada dos dados | Não possui operação inversa de recuperação da entrada |
| Hashing de senhas | Permitir verificação de credenciais com custo ajustável | Verificação por recomputação, não por descriptografia |

Codificar uma senha com Base64 não a protege. Criptografar com um algoritmo reversível permitiria recuperar a senha original mediante a chave apropriada, o que normalmente não é necessário para autenticação.

O servidor precisa verificar se a senha apresentada no login corresponde à credencial cadastrada, não recuperar o texto original.

**Precisão:** dizer que um hash não pode ser descriptografado não significa que seja impossível descobrir uma senha por tentativas. Senhas previsíveis podem ser adivinhadas e verificadas contra um hash obtido indevidamente.

Para senhas, não utilizar isoladamente funções rápidas de hash de propósito geral, como SHA-256. Algoritmos especializados tornam cada tentativa mais custosa e podem incluir parâmetros ajustáveis e salt.

## 3. Recebimento da senha e segurança em trânsito

O professor explica que o caso de uso recebe uma string comum. Isso é correto: a API precisa receber o valor necessário para validar a senha e derivar seu hash.

**Complemento:** receber texto no objeto C# não significa transmitir a senha sem proteção pela rede. Em uma implantação real, utilizar HTTPS/TLS para proteger o tráfego entre cliente e servidor.

```text
Cliente
  |
  | HTTPS (proteção em trânsito)
  v
API: request.Password
  |
  | Validação e hash
  v
Entidade User.Password
  |
  v
Banco: hash, não a senha original
```

HTTPS e hashing protegem etapas diferentes. Nenhum deles substitui o outro.

Evitar incluir senhas em parâmetros de URL, logs, mensagens de exceção, traces, telemetria ou DTOs de resposta. Configurações que registram automaticamente corpos de requisição também precisam ser avaliadas.

## 4. BCrypt: salt, custo e formato armazenado

O professor escolhe BCrypt e utiliza uma biblioteca pronta, em vez de implementar o algoritmo manualmente.

**Complemento:** BCrypt possui um fator de custo configurável e utiliza salt. Um salt aleatório por senha faz com que duas pessoas com a mesma senha normalmente tenham hashes diferentes.

O salt não precisa ser mantido em segredo. A representação convencional de BCrypt incorpora versão, custo, salt e resultado derivado.

```text
Formato conceitual:
  $2b$12$[salt e resultado codificados]
```

Esse texto é ilustrativo e não é um hash válido. A versão e o custo efetivos dependem da biblioteca e da configuração; não representam valores observados na gravação.

O work factor controla o trabalho necessário para calcular o hash. O custo cresce aproximadamente de forma exponencial em relação ao parâmetro. Aumentá-lo dificulta tentativas em massa, mas também exige mais recursos do servidor.

A biblioteca utilizada pelo professor oferece geração automática de salt na chamada HashPassword com os parâmetros padrão. Não é necessário criar manualmente um salt fixo nem armazená-lo separadamente quando se utiliza a representação completa retornada.

A definição do custo precisa considerar a versão do pacote, capacidade do servidor, desempenho e requisitos de segurança. O professor não configura explicitamente esse parâmetro nesta aula.

## 5. Criar a abstração no Domain

O professor cria uma interface na estrutura Security/Cryptography do projeto Domain.

Reconstrução:

```csharp
namespace CashFlow.Domain.Security.Cryptography;

public interface IPasswordEncryptor
{
    string Encrypt(string password);
}
```

O namespace é ilustrativo. O contrato recebe a senha original e devolve a string derivada.

A interface não contém referência ao BCrypt.Net-Next e não determina como a operação será implementada. Isso permite que a camada Application utilize a abstração sem importar a biblioteca concreta.

### Nomenclatura

O nome Encrypt é mantido para acompanhar o curso. Em um projeto novo, PasswordHasher e Hash seriam nomes semanticamente mais precisos para essa operação.

Não alterar os nomes do curso silenciosamente: as próximas aulas poderão utilizar IPasswordEncryptor e Encrypt.

## 6. Injetar a dependência em RegisterUserUseCase

O caso de uso já recebe IMapper. Agora também receberá IPasswordEncryptor pelo construtor.

```csharp
private readonly IMapper _mapper;
private readonly IPasswordEncryptor _passwordEncryptor;

public RegisterUserUseCase(
    IMapper mapper,
    IPasswordEncryptor passwordEncryptor)
{
    _mapper = mapper;
    _passwordEncryptor = passwordEncryptor;
}
```

Os nomes e o uso de readonly representam a reconstrução convencional do código. O professor explica a convenção de iniciar o nome de campos privados com underscore.

É importante distinguir um campo privado de uma propriedade. O campo _passwordEncryptor guarda a referência para o serviço recebido. O modificador readonly impede sua reatribuição fora dos locais permitidos, como o construtor.

A injeção pelo construtor explicita a dependência necessária ao caso de uso.

Não instanciar a classe BCrypt diretamente em RegisterUserUseCase: isso introduziria dependência concreta da infraestrutura na regra de negócio e dificultaria substituições e testes.

## 7. AutoMapper: impedir o mapeamento da senha

Na aula 156, o perfil continha:

```csharp
CreateMap<RequestRegisterUserJson, User>();
```

Como Password possui o mesmo nome na origem e no destino, o mapeamento convencional copiaria o texto original.

O professor modifica essa configuração:

```csharp
CreateMap<RequestRegisterUserJson, User>()
    .ForMember(
        dest => dest.Password,
        config => config.Ignore());
```

ForMember permite configurar um membro específico do objeto de destino. O primeiro argumento seleciona a propriedade Password da entidade User. O segundo define como esse membro será tratado.

| Expressão | Responsabilidade |
|---|---|
| dest => dest.Password | Seleciona a propriedade de destino |
| config => config.Ignore() | Instrui o AutoMapper a não atribuir essa propriedade |

Ignore não criptografa, apaga ou modifica a senha do request. Também não garante que a propriedade de destino sempre ficará vazia: seu valor depende do estado inicial do objeto mapeado. No caso de um User novo com Password inicializado como string.Empty, permanece vazia até a atribuição explícita.

As demais propriedades compatíveis, como Name e Email, continuam sendo mapeadas pelas convenções do perfil.

## 8. Gerar o hash explicitamente no caso de uso

Após a validação e o mapeamento, o professor acrescenta:

```csharp
Validate(request);

var user = _mapper.Map<User>(request);

user.Password = _passwordEncryptor.Encrypt(request.Password);
```

Atenção ao argumento: é request.Password, e não user.Password, pois a propriedade da entidade foi ignorada no mapeamento.

```text
Request.Password
      |
      +--------------------------+
      |                          |
      v                          |
Validação                        |
      |                          |
      v                          |
Mapeamento (ignora Password)     |
      |                          |
      v                          v
User -------------------- Encrypt(request.Password)
      |                          |
      +---- User.Password <-----+
                  |
                  v
             Hash derivado
```

Esse fluxo assegura que a propriedade destinada à futura persistência seja preenchida com a saída da abstração, em vez de copiar a senha original.

O restante do caso de uso permanece conforme a etapa anterior. Ainda não foi implementada a gravação do usuário, nem a emissão do token.

A implementação segura deve garantir essa transformação em todos os caminhos que criam ou alteram credenciais, não apenas em um endpoint.

## 9. Instalar BCrypt.Net-Next em Infrastructure

O professor cria uma implementação concreta na camada Infrastructure e renomeia a classe inicialmente relacionada a criptografia para BCrypt.

Em seguida, abre Manage NuGet Packages no projeto Infrastructure, seleciona Browse, pesquisa BCrypt.Net-Next, instala o pacote e confirma a instalação.

O número de 18,6 milhões de downloads mencionado é um dado histórico da gravação, não uma medida atual de popularidade nem uma prova de segurança.

Alternativa por CLI, a partir da pasta source:

```sh
dotnet add CashFlow.Infrastructure package BCrypt.Net-Next
```

Esse comando é complementar. Para reproduzir uma solução existente, conferir a versão registrada no csproj, em vez de presumir que a versão mais recente seja a mesma do curso. Revisar compatibilidade e versões dos pacotes.

A documentação oficial da biblioteca demonstra HashPassword para gerar o hash e Verify para verificar posteriormente uma senha contra a representação armazenada.

## 10. Conflito de nomes e using alias

O professor dá à própria classe o mesmo nome da classe da biblioteca, BCrypt.

Isso gera um problema de resolução de nomes ao escrever BCrypt.HashPassword no contexto dessa implementação.

A solução demonstrada é criar um alias:

```csharp
using BC = BCrypt.Net.BCrypt;
```

BC passa a ser um nome alternativo para o tipo BCrypt.Net.BCrypt no arquivo.

Se for necessário garantir a resolução a partir do namespace global, uma forma mais explícita é:

```csharp
using BC = global::BCrypt.Net.BCrypt;
```

global:: é um complemento, não uma instrução explicitamente narrada.

O alias não cria um objeto, não renomeia a biblioteca, não modifica o tipo e não representa uma injeção de dependência. É uma ferramenta de resolução de nomes do compilador.

### Implementação consolidada

```csharp
using CashFlow.Domain.Security.Cryptography;
using BC = global::BCrypt.Net.BCrypt;

namespace CashFlow.Infrastructure.Security;

public class BCrypt : IPasswordEncryptor
{
    public string Encrypt(string password)
    {
        return BC.HashPassword(password);
    }
}
```

Os namespaces e o modificador public são ilustrativos; ajustar aos arquivos reais. A chamada de HashPassword e o uso do alias BC correspondem ao procedimento narrado.

Em outra situação, renomear a classe de infraestrutura para BCryptPasswordHasher também poderia evitar a colisão e melhorar a semântica. O professor mantém BCrypt para demonstrar o alias.

## 11. Registro na injeção de dependência

O professor retorna à extensão de DI do projeto Infrastructure e registra a implementação como Scoped.

```csharp
services.AddScoped<IPasswordEncryptor, Security.BCrypt>();
```

A qualificação Security.BCrypt pressupõe que a extensão de DI está em um namespace que permite resolver esse nome. Se necessário, utilizar o nome completo CashFlow.Infrastructure.Security.BCrypt.

Esse registro informa ao contêiner que, ao resolver IPasswordEncryptor, deve fornecer a implementação BCrypt dentro do escopo correspondente.

Scoped cria uma instância por escopo para esse registro. Isso não quer dizer que o hash seja gerado apenas uma vez por requisição: cada chamada a Encrypt executa sua própria operação.

O professor utiliza Scoped, mas a escolha de ciclo de vida de um serviço sem estado não é determinada pelo BCrypt em si. Deve respeitar suas dependências, características e a configuração da aplicação.

Se o registro estiver ausente, a resolução de RegisterUserUseCase falhará quando o contêiner tentar construir um caso de uso que requer IPasswordEncryptor.

## 12. Arquitetura e Dependency Inversion Principle

O professor justifica colocar a interface no Domain e a biblioteca na Infrastructure para que a regra de negócio não dependa do algoritmo concreto.

```text
Application
 RegisterUserUseCase
       |
       | depende de
       v
Domain
 IPasswordEncryptor
       ^
       | implementa
       |
Infrastructure
 BCrypt
       |
       v
 BCrypt.Net-Next

Composição: registro AddScoped na infraestrutura
```

Esse desenho aplica o princípio da inversão de dependência (DIP): o código de alto nível trabalha com a abstração em vez de depender diretamente de detalhes de implementação.

A posição exata de contratos de serviços de segurança pode variar entre arquiteturas. Colocá-los em Domain, conforme o professor, é uma decisão deste projeto, não uma exigência universal do DDD.

Substituir a biblioteca pode exigir menos alterações nos casos de uso, mas trocar o algoritmo de armazenamento não é automaticamente transparente para as credenciais já existentes. É necessário planejar a verificação dos formatos anteriores e uma possível migração gradual dos hashes.

OCP e DIP ajudam na extensibilidade do código, mas não eliminam a necessidade de compatibilidade de dados.

## 13. Como será possível realizar login sem descriptografar?

**Complemento conceitual, não implementação da aula.**

O professor adia a explicação do login. A biblioteca documenta a verificação de uma senha usando o hash armazenado:

```csharp
using BC = global::BCrypt.Net.BCrypt;

// Exemplo isolado com senha fictícia.
string hash = BC.HashPassword("ExemploDidatico1!");
bool correct = BC.Verify("ExemploDidatico1!", hash);
```

Verify utiliza as informações codificadas no hash armazenado para verificar a entrada. Não recupera a senha original.

Gerar um novo hash com salt aleatório e simplesmente comparar duas strings seria inadequado: hashes da mesma senha podem ser diferentes.

O contrato do curso ainda possui somente Encrypt. Não adicionamos um método Verify à interface nesta etapa, porque sua implementação concreta será estudada no módulo de login.

## 14. Limites e recomendações para sistemas reais

**Complementos verificados na documentação de segurança.**

A OWASP atualmente prioriza Argon2id para novos sistemas e considera BCrypt uma alternativa para sistemas legados quando opções preferíveis não estão disponíveis. Para BCrypt, indica custo de pelo menos 10 e atenção ao limite usual de 72 bytes da entrada.

Esse limite é de bytes, não de string.Length. Caracteres Unicode podem ocupar múltiplos bytes em UTF-8. Consultar a versão efetiva da biblioteca e seu modo de operação; não truncar senhas silenciosamente. A política da aula 157 não define esse limite máximo.

A configuração precisa ser avaliada também em relação a:

- Custo computacional adequado ao ambiente.
- Proteção contra tentativas excessivas de autenticação.
- Exclusão de credenciais e hashes dos logs e respostas.
- Controle de acesso ao banco, backups e segredos.
- Atualização de algoritmos e parâmetros ao longo do tempo.

O uso de uma biblioteca de hashing não é uma garantia de que todo o sistema esteja seguro. A aplicação também deve proteger dados em trânsito e controlar acesso a recursos.

### Validação, hash e autenticação são etapas diferentes

| Componente | Responsabilidade |
|---|---|
| PasswordValidator | Avaliar a política de criação da senha |
| IPasswordEncryptor | Representar a operação de derivação |
| BCrypt | Implementar a derivação usando a biblioteca |
| Futura autenticação | Verificar credenciais |
| Futura persistência | Armazenar somente o hash e demais dados necessários |

## 15. Exercícios de fixação e revisão

1. Explique por que Base64 e criptografia reversível não são a solução padrão para armazenar senhas.
2. Crie uma interface para um serviço de hashing e uma implementação concreta em um projeto de estudo.
3. Explique o papel de ForMember e Ignore na configuração do AutoMapper.
4. Identifique a diferença entre request.Password e user.Password após o mapeamento.
5. Resolva um conflito de nomes de tipos utilizando using alias.
6. Gere dois hashes da mesma senha fictícia usando BCrypt.Net-Next e verifique ambos com Verify. Não use credenciais reais.
7. Explique por que hashes diferentes da mesma senha não significam falha do algoritmo.
8. Descreva como substituir a implementação sem mudar a regra de negócio e quais cuidados são necessários com hashes anteriores.

**Respostas orientadoras:** codificação não protege a credencial; o hash de senha não precisa ser revertido; Ignore impede a atribuição automática no destino; a senha do request é a entrada do serviço; alias resolve nomes em compilação; salts aleatórios produzem hashes distintos; a interface reduz acoplamento, mas a compatibilidade de hashes persistidos precisa ser planejada.

### Estado da implementação

A aula conclui a estrutura de geração de hash e a configuração de DI. Não demonstra inserção de usuário no banco, verificação de e-mail duplicado, geração do UserIdentifier, atribuição de Role, login, JWT ou testes de execução. Os fragmentos reconstruídos não foram compilados independentemente.

### Referências consultadas

- BCrypt.Net-Next (NuGet): https://www.nuget.org/packages/BCrypt.Net-Next/
- Documentação da biblioteca: https://github.com/BcryptNet/bcrypt.net
- OWASP Password Storage Cheat Sheet: https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html

**Conclusão:** a aula introduz uma etapa essencial do cadastro seguro: impedir que o AutoMapper copie a senha para a entidade e atribuir explicitamente um hash gerado por um serviço abstraído. A implementação usa BCrypt.Net-Next em Infrastructure e uma interface em Domain, resolvida por DI. O conhecimento é aplicável a outras aplicações com credenciais e demonstra como combinar segurança, abstração e separação de responsabilidades.
