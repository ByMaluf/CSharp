# Aula 152 — Introdução ao módulo: usuários, segurança, JWT, relacionamentos e testes

> **Objetivo:** compreender a evolução proposta para o CashFlow e identificar os fundamentos que serão estudados neste novo módulo.
>
> **Fonte:** transcrição de aproximadamente 2min37s, fornecida pelo aluno. Trata-se de uma aula introdutória: o professor apresenta o planejamento do módulo, sem implementar código, configurar bibliotecas ou executar testes.
>
> **Pré-requisitos:** fundamentos de C#, ASP.NET Core, injeção de dependência, Entity Framework Core, repositórios, casos de uso, validações e testes, estudados nas aulas anteriores.
>
> **Método de estudo:** a seção 1 registra os objetivos explicitamente anunciados. As demais seções oferecem uma introdução conceitual complementar para orientar os estudos futuros; não representam implementações já demonstradas no curso.

## 1. O que o professor anuncia

O novo módulo expande o projeto CashFlow. Até a etapa anterior, o projeto permitia gerenciar despesas, gerar relatórios e apresentar sua documentação no GitHub. A evolução anunciada envolve usuários e a associação das despesas a seus respectivos responsáveis.

| Assunto anunciado | Objetivo |
|---|---|
| Cadastro de usuários | Registrar pessoas na API |
| Associação entre usuários e despesas | Permitir que cada pessoa possua várias despesas |
| Chaves estrangeiras | Representar os relacionamentos no banco de dados |
| Segurança e senhas | Estudar mecanismos de proteção das informações |
| JWT | Compreender tokens, geração e validação |
| Testes de unidade dos casos de uso | Verificar regras de negócio e comportamentos da aplicação |
| Testes de integração | Executar a API em um ambiente de teste, enviar requisições e verificar respostas |

O professor afirma que explicará esses temas progressivamente nas aulas seguintes. Não são informadas as rotas, as propriedades da entidade de usuário, as bibliotecas de autenticação, os algoritmos criptográficos ou as estratégias específicas de testes.

## 2. Evolução do modelo de domínio

**Fundamentação complementar.**

Uma aplicação que gerencia despesas sem distinguir seus responsáveis tem um conjunto diferente de requisitos em relação a uma aplicação utilizada por várias pessoas.

Com a introdução de usuários, a pergunta deixa de ser somente "qual é esta despesa?" e passa a incluir "a quem pertence esta despesa?" e "quem tem permissão para acessá-la?".

O relacionamento anunciado é de um para muitos (one-to-many, 1:N).

```text
Usuário
    |
    +-- Despesa A
    +-- Despesa B
    +-- Despesa C
```

Uma pessoa pode estar cadastrada sem possuir despesas, ou pode possuir diversas despesas. Segundo o objetivo anunciado, cada despesa registrada deve estar associada a uma pessoa.

Exemplo conceitual:

| Usuário | Despesas associadas |
|---|---|
| Usuário A | Alimentação, aluguel |
| Usuário B | Transporte |
| Usuário C | Nenhuma |

Essa separação deve permanecer coerente nas operações de cadastro, consulta, edição, exclusão e relatórios.

Não se deve presumir que um usuário pode consultar as despesas de outro somente porque possui o identificador de um registro.

## 3. Relacionamento no banco de dados

**Fundamentação complementar.**

Uma chave primária identifica um registro. Uma chave estrangeira referencia uma chave de outra tabela (ou da própria tabela), representando um relacionamento e permitindo impor integridade referencial.

Exemplo ilustrativo, sem definir o esquema que será adotado pelo curso:

```text
Users
+--------------------+
| Id (PK)            |
| ...                |
+--------------------+
          |
          | 1
          |
          | N
+--------------------+
| Expenses           |
| Id (PK)            |
| UserId (FK)        |
| ...                |
+--------------------+
```

Os nomes User, Users e UserId são exemplos convencionais. A aula não apresenta essas classes ou propriedades concretamente.

Uma chave estrangeira configurada como obrigatória pode impedir a existência de uma despesa associada a um usuário inexistente.

### Integridade referencial não é autorização

Essa distinção será importante:

- A chave estrangeira verifica se a referência é válida no banco.
- A autorização verifica se o usuário autenticado pode realizar a operação solicitada.

Uma despesa pode referenciar corretamente o usuário A e ainda assim estar sendo acessada indevidamente pelo usuário B. Portanto, modelar o relacionamento não resolve sozinho todos os requisitos de segurança.

Também será necessário definir o comportamento de dados anteriores à introdução dos usuários e a política de exclusão de registros relacionados. Esses detalhes não foram apresentados na introdução.

## 4. Cadastro, autenticação e autorização

**Fundamentação complementar.**

O cadastro cria uma identidade dentro do sistema. A autenticação comprova a identidade de quem está solicitando acesso. A autorização determina quais ações essa identidade pode realizar.

| Conceito | Pergunta respondida |
|---|---|
| Cadastro | Como criar uma conta? |
| Autenticação | Quem está acessando? |
| Autorização | O que essa pessoa pode acessar ou executar? |

Uma pessoa pode estar autenticada e, mesmo assim, não possuir permissão para alterar uma despesa de outro usuário.

### Exemplo de fluxo conceitual

```text
Cadastro
    |
    v
Identidade registrada
    |
    v
Autenticação
    |
    v
Requisição autenticada
    |
    v
Verificação de autorização
    |
    v
Operação sobre recursos permitidos
```

O fluxo é uma explicação introdutória, não uma sequência de endpoints definida pelo professor.

Em uma API, a identidade do usuário deve ser obtida de um contexto de autenticação confiável. Um identificador enviado livremente no corpo de uma requisição não deve, por si só, ser considerado prova da identidade de quem a enviou.

## 5. Segurança de senhas

**Fundamentação complementar.**

O professor anuncia que abordará senhas e segurança. Nesta aula, não apresenta uma implementação nem escolhe um algoritmo.

Para orientar o estudo, é importante distinguir três conceitos:

| Conceito | Finalidade |
|---|---|
| Codificação | Representar dados em determinado formato |
| Criptografia reversível | Proteger dados que precisam ser recuperados mediante uma chave |
| Hash de senha | Permitir verificar uma senha sem precisar armazenar seu valor original |

Senhas não devem ser armazenadas em texto puro. Para armazenamento seguro, utilizar mecanismos próprios de derivação de senha, com salt e parâmetros adequados, por meio de bibliotecas consolidadas.

O salt é um valor utilizado para diversificar o resultado da derivação mesmo quando duas pessoas escolhem a mesma senha. Ele não substitui a necessidade de um algoritmo apropriado.

Também não se deve retornar senhas ou seus hashes em respostas da API.

A escolha do mecanismo concreto, seus parâmetros e sua integração com os casos de uso será estudada quando o curso apresentar a implementação.

## 6. Tokens e JWT

**Fundamentação complementar.**

JWT significa JSON Web Token. É um formato padronizado de representação de claims, isto é, declarações sobre uma identidade ou outro assunto.

Um token pode ser utilizado como parte de um mecanismo de autenticação e autorização. JWT, por si só, não define todo o sistema de autenticação.

Uma representação compacta de JWT assinado costuma possuir três segmentos:

```text
header.payload.signature
```

| Segmento | Responsabilidade |
|---|---|
| Header | Informa características do token, como o algoritmo |
| Payload | Contém as claims |
| Signature | Permite verificar a integridade e a autenticidade da representação assinada |

Essa descrição se refere à representação compacta assinada (JWS). JWT também pode utilizar outros mecanismos de proteção, como criptografia; a aula não define qual configuração será adotada.

### Geração e validação

Em termos conceituais, o servidor pode emitir um token depois de confirmar uma identidade. Em requisições posteriores, a API valida o token conforme sua configuração.

Um exemplo comum de envio em HTTP:

```http
Authorization: Bearer TOKEN-DE-EXEMPLO
```

A linha acima é ilustrativa. Não é um token válido nem uma configuração já demonstrada.

A validação deve considerar os requisitos de segurança do sistema, como assinatura, algoritmo permitido, expiração, emissor e audiência quando aplicáveis.

Decodificar o conteúdo de um JWT não é o mesmo que validá-lo.

O conteúdo de um JWT apenas assinado normalmente pode ser lido por quem possui o token. Assinatura não equivale a criptografia. Não incluir senhas, credenciais ou dados sensíveis desnecessários nas claims.

O professor promete explicar a finalidade do token, sua geração e sua validação em aulas posteriores. Nenhum código de JWT é implementado nesta introdução.

## 7. Testes de unidade dos casos de uso

**Fundamentação complementar.**

Nos módulos anteriores, o estudante já teve contato com testes de unidade. O novo módulo anuncia a expansão dos testes para regras de negócio e casos de uso.

Um caso de uso coordena ações necessárias para atender a um objetivo da aplicação. Testar seu comportamento permite verificar não somente a validação isolada dos campos, mas também as decisões tomadas pela regra de negócio.

Exemplos de cenários de estudo, ainda não definidos como testes concretos pelo professor:

| Cenário | Comportamento esperado |
|---|---|
| Registrar um usuário com dados válidos | Prosseguir de acordo com as regras de cadastro |
| Registrar um usuário com dados inválidos | Rejeitar a operação |
| Registrar uma despesa | Associá-la à identidade autorizada |
| Consultar despesas | Respeitar a separação entre usuários |
| Gerar um relatório | Considerar somente os dados permitidos |

Cada cenário depende dos contratos e requisitos que serão definidos nas aulas seguintes.

### Dependências e isolamento

Um caso de uso pode depender de repositórios, serviços de senha ou geradores de tokens. Interfaces e injeção de dependência permitem substituir determinadas dependências por implementações de teste.

```text
Teste de unidade
    |
    v
Caso de uso
    |
    +-- Repositório substituído para o teste
    +-- Outros serviços substituídos conforme necessário
```

O objetivo é verificar o comportamento da unidade estudada sem depender desnecessariamente de infraestrutura externa. A estratégia concreta poderá utilizar fakes, stubs ou mocks, conforme a finalidade do teste.

Não se deve presumir qual framework ou biblioteca de substituição será utilizado neste módulo.

## 8. Testes de integração da API

O professor anuncia que os testes de integração executarão a API e realizarão chamadas semelhantes às feitas pelo Swagger ou Postman, verificando suas respostas.

**Complemento:** isso significa que o teste atravessa múltiplos componentes integrados da aplicação, em vez de chamar apenas um método isoladamente.

```text
Teste automatizado
      |
      | Requisição HTTP
      v
API em ambiente de teste
      |
      +-- Pipeline HTTP e roteamento
      +-- Controllers
      +-- Serviços e casos de uso
      +-- Dependências configuradas
      |
      v
Resposta HTTP
      |
      v
Verificação automatizada
```

A configuração concreta determina quais partes reais da infraestrutura participam do teste. Uma API em teste pode ser hospedada em processo, sem utilizar uma porta pública ou um servidor de produção.

| Teste de unidade | Teste de integração |
|---|---|
| Foco em uma unidade de comportamento | Foco na colaboração entre componentes |
| Dependências podem ser substituídas | Vários componentes reais são exercitados |
| Verifica regras e decisões isoladas | Pode verificar rotas, autenticação, respostas e persistência |
| Geralmente mais rápido | Pode exigir preparação adicional |

Swagger e Postman ajudam na exploração manual de endpoints. Testes automatizados permitem repetir verificações de forma programática e detectar regressões.

A introdução não especifica o servidor de teste, o banco de dados, a ferramenta de execução nem os cenários HTTP.

## 9. Como os assuntos se relacionam

```text
Usuários
   |
   +-- Cadastro e credenciais
   |
   +-- Autenticação e tokens JWT
   |        |
   |        +-- Validação da identidade
   |
   +-- Relacionamento 1:N com despesas
   |        |
   |        +-- Chaves estrangeiras
   |        +-- Autorização de acesso
   |
   +-- Regras de negócio e casos de uso
            |
            +-- Testes de unidade
            +-- Testes de integração da API
```

Esses assuntos se complementam, mas possuem responsabilidades distintas. O relacionamento garante a estrutura dos dados; a autenticação identifica quem solicita a operação; a autorização limita o acesso; os testes verificam o comportamento definido pelos requisitos.

O mesmo raciocínio se aplica a sistemas de tarefas, lojas virtuais, plataformas de agendamento e outras aplicações com usuários e recursos associados.

## 10. Preparação para as próximas aulas

Antes de avançar, revisar:

- Entidades, propriedades e relacionamentos no banco de dados.
- Interfaces, repositórios e injeção de dependência.
- DTOs, casos de uso e validação de dados.
- Tratamento de exceções e códigos de status HTTP.
- Diferença entre testes de unidade e integração.

Esses fundamentos ajudam a compreender a evolução do projeto sem tratar a implementação como uma sequência de comandos a memorizar.

### Exercícios conceituais

1. Modele, em papel ou texto, a associação de um usuário a várias tarefas.
2. Explique por que uma chave estrangeira não impede, sozinha, acesso indevido a recursos de outra pessoa.
3. Diferencie cadastro, autenticação e autorização.
4. Explique por que uma senha não deve ser armazenada em texto puro.
5. Diferencie decodificação e validação de um JWT.
6. Proponha um teste de unidade para uma regra de negócio e um teste de integração para um endpoint.

### Respostas orientadoras

Um usuário pode possuir zero ou muitas tarefas; cada tarefa pode referenciar um responsável, conforme o modelo. A chave estrangeira protege a integridade da referência, não determina permissões. Cadastro cria uma identidade; autenticação confirma quem acessa; autorização decide o que pode fazer. Senhas precisam de armazenamento seguro para reduzir exposição em caso de comprometimento dos dados. Ler claims de um token não comprova que ele é autêntico. Um teste de unidade examina uma regra específica; um teste de integração verifica a colaboração entre componentes.

## 11. Limites e resultado desta aula

A aula apresenta a direção do novo módulo. Nenhum cadastro de usuário, relacionamento de banco, serviço de senha, token JWT ou teste novo foi demonstrado em código neste vídeo.

Os conceitos complementares deste documento servem como introdução para o estudo das implementações seguintes. As decisões concretas serão registradas à medida que aparecerem no curso.

Referências opcionais para aprofundamento:

- Relacionamentos no EF Core: https://learn.microsoft.com/ef/core/modeling/relationships/
- JWT (RFC 7519): https://www.rfc-editor.org/rfc/rfc7519
- OWASP — Password Storage Cheat Sheet: https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html
- Testes de integração no ASP.NET Core: https://learn.microsoft.com/aspnet/core/test/integration-tests

**Conclusão:** o módulo anunciado transforma o CashFlow em uma aplicação com usuários e despesas associadas a suas identidades, introduzindo segurança, tokens, relacionamentos e testes mais abrangentes. A finalidade do aprendizado é compreender esses mecanismos de forma transferível para outros sistemas de software, não somente reproduzir a implementação do projeto do curso.
