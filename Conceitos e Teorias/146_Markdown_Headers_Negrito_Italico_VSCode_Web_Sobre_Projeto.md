# Aula 146 — Markdown: títulos, negrito, itálico, VS Code Web e seção Sobre o projeto

> **Objetivo:** aprender a editar documentos Markdown pelo GitHub, estruturar títulos e aplicar ênfase textual para produzir documentação de software legível. Os conhecimentos são aplicáveis a qualquer repositório, não apenas ao CashFlow.
>
> **Pré-requisito:** [Aula 145 — README e introdução ao Markdown](145_README_Markdown_Documentacao_Projetos_Linguagem_Marcacao_HTML.md).
>
> **Fonte:** transcrição de 11min04s, lida integralmente. O professor abre o editor web pelo atalho ponto, utiliza Preview, cria a seção Sobre o projeto com título de nível 2, destaca tecnologias em negrito e publica a alteração com Commit and Push.
>
> **Fidelidade:** o texto integral preparado pelo professor para a seção não é narrado. Os exemplos de descrição deste documento são reconstruções didáticas, não cópias do README original. A mensagem exata de commit também não é confirmada; a expressão em inglês "adding about the project section" é narrada. A afirmação de que Markdown admite sete cerquilhas para títulos é corrigida explicitamente: a sintaxe ATX admite de uma a seis. A transcrição também associa de forma ambígua Entity Framework a regras de validação; as responsabilidades das bibliotecas são esclarecidas separadamente.

## 1. Documentação como comunicação

Na aula anterior, README.md foi criado com um texto de teste. Agora o objetivo é substituir esse conteúdo por uma apresentação estruturada.

Uma seção "Sobre o projeto" deve fornecer contexto suficiente para que um leitor entenda o problema, a finalidade e as principais características do software sem precisar examinar imediatamente suas classes.

O professor recomenda um texto de tamanho intermediário: nem curto demais a ponto de omitir contexto, nem longo demais a ponto de dificultar a leitura. Não estabelece uma quantidade obrigatória de palavras.

O conteúdo deve priorizar:

- O problema que o software resolve.
- O público ou cenário de utilização.
- As funcionalidades principais.
- As tecnologias e princípios relevantes.

Esses princípios valem para bibliotecas, aplicações web, APIs, ferramentas CLI e outros projetos.

## 2. Editar pelo VS Code Web

O professor demonstra um atalho do GitHub: na página do repositório, pressionar a tecla ponto (.) para abrir o editor web baseado no VS Code.

Esse ambiente é conhecido como github.dev.

### Procedimento demonstrado

1. Abrir a página do repositório no GitHub.
2. Pressionar ponto final no teclado.
3. Aguardar a abertura do editor web.
4. Selecionar README.md no explorador de arquivos.
5. Editar o conteúdo.

Como complemento, é possível acessar o editor substituindo github.com por github.dev no endereço de um repositório compatível.

O editor permite modificar arquivos sem instalar o VS Code desktop nem clonar previamente o projeto para a máquina.

### Distinções importantes

| Ferramenta | Finalidade |
|---|---|
| GitHub | Hospedar código e histórico |
| github.dev | Editar arquivos do repositório no navegador |
| VS Code desktop | Editar projetos e utilizar ferramentas disponíveis localmente |
| GitHub Codespaces | Ambiente de desenvolvimento remoto com recursos de execução, conforme configuração |

O github.dev não é automaticamente um ambiente de execução completo. Não se deve presumir que seja possível executar uma API .NET, acessar um banco ou utilizar um terminal de build da mesma forma que no desktop ou em Codespaces.

A aula utiliza apenas a edição textual e o controle de versão.

## 3. Preview de Markdown

Com README.md aberto, o professor pressiona Ctrl + Shift + V para abrir a visualização renderizada.

O recurso de Markdown Preview está disponível sem instalar uma extensão adicional no ambiente demonstrado.

```text
README.md (código-fonte) ---> Markdown Preview
         edição                 visualização
```

O código-fonte contém símbolos de marcação; o Preview mostra sua interpretação visual.

Exemplo:

```markdown
## Sobre o projeto

Uma API desenvolvida em **C#**.
```

A visualização apresenta um título de nível 2, seguido de um parágrafo com C# em negrito.

A possibilidade de alternar entre código e Preview facilita a revisão durante a escrita. O atalho pode variar conforme sistema operacional, navegador e configuração de teclado.

**Importante:** visualizar não é publicar. O Preview não cria um commit nem envia alterações ao repositório.

## 4. Títulos em Markdown

O professor escreve "Sobre o projeto" inicialmente como texto comum e depois adiciona uma cerquilha seguida de espaço.

```markdown
# Sobre o projeto
```

O interpretador reconhece a construção como um título. Ao aumentar a quantidade de cerquilhas, altera-se o nível hierárquico.

A sintaxe demonstrada é conhecida como título ATX.

| Código | Nível | Equivalente HTML |
|---|---|---|
| # Título | 1 | h1 |
| ## Título | 2 | h2 |
| ### Título | 3 | h3 |
| #### Título | 4 | h4 |
| ##### Título | 5 | h5 |
| ###### Título | 6 | h6 |

### Correção da explicação original

O professor menciona até sete cerquilhas. A especificação CommonMark e a sintaxe GFM admitem **de uma a seis cerquilhas** para títulos ATX.

```markdown
###### Título de nível 6
####### Isto não é um título ATX válido
```

A segunda linha não cria um título de nível 7 no Markdown padrão.

Na forma utilizada nesta aula, deve haver um espaço depois do conjunto de cerquilhas para que o texto seja reconhecido como título.

### Hierarquia, não apenas tamanho

O professor compara os títulos aos estilos de título do Word e observa que o texto fica visualmente menor conforme o nível aumenta.

Essa é uma observação sobre a renderização. Tecnicamente, os níveis representam uma hierarquia estrutural. O tamanho efetivo depende dos estilos do renderizador.

Uma boa estrutura utiliza os níveis para organizar assuntos relacionados:

```markdown
# Nome do projeto

## Sobre o projeto

## Instalação

### Pré-requisitos

### Configuração

## Como executar
```

O título principal identifica o documento; os títulos de nível 2 organizam seções; os de nível 3 subdividem essas seções.

Evitar saltos arbitrários de nível ajuda na compreensão e na navegação assistiva. Não escolher o nível exclusivamente pelo tamanho visual.

Na aula, o professor opta por:

```markdown
## Sobre o projeto
```

Depois, insere uma linha em branco e acrescenta a descrição preparada.

## 5. Parágrafos e linhas em branco

Markdown utiliza linhas em branco para separar blocos textuais.

```markdown
## Sobre o projeto

Este projeto organiza despesas pessoais.

O usuário pode cadastrar e consultar seus registros.
```

Nesse exemplo, há um título e dois parágrafos.

O professor pressiona Enter duas vezes para separar o título do texto. Isso torna o documento-fonte mais legível.

Como complemento, nem toda quebra de linha simples em Markdown equivale a um novo parágrafo ou a uma quebra visual obrigatória. Para separar parágrafos, utilizar linhas em branco é a prática mais simples.

## 6. Itálico, negrito e ênfase combinada

O professor demonstra três formas de formatação com asteriscos.

```markdown
*Texto em itálico*

**Texto em negrito**

***Texto em negrito e itálico***
```

| Delimitadores | Intenção usual | Elemento HTML |
|---|---|---|
| Um asterisco de cada lado | Ênfase, normalmente itálico | em |
| Dois asteriscos de cada lado | Ênfase forte, normalmente negrito | strong |
| Três asteriscos de cada lado | Ênfase forte e comum combinadas | strong e em aninhados |

Em HTML, em e strong possuem significado semântico; não representam apenas uma instrução de tamanho ou estilo visual.

Exemplo de conversão:

```markdown
Uma API desenvolvida em **.NET**.
```

```html
<p>Uma API desenvolvida em <strong>.NET</strong>.</p>
```

O professor começa com um asterisco e observa itálico; acrescenta outro para obter negrito; demonstra três para combinar as duas formas. Ao final, mantém dois asteriscos nas palavras-chave.

Para o caso simples mostrado, os delimitadores ficam imediatamente antes e depois do trecho, sem espaços internos desnecessários.

```markdown
**Correto para o destaque pretendido**
```

A interpretação de asteriscos é governada por regras de delimitadores. Não se deve assumir que qualquer quantidade ou posição arbitrária produzirá uma ênfase válida.

## 7. Destaque de palavras-chave e legibilidade

O professor recomenda destacar tecnologias, termos e pequenas expressões importantes.

O objetivo é facilitar a leitura por varredura: um visitante consegue identificar os conceitos mais relevantes antes de decidir quais detalhes ler.

Na descrição apresentada, aparecem termos como:

- .NET, API, REST, HTTP e MySQL.
- Domain-Driven Design (DDD).
- Swagger.
- AutoMapper.
- FluentAssertions.
- FluentValidation.
- Entity Framework.

O professor recomenda evitar colocar um parágrafo inteiro em negrito. Quando tudo recebe destaque, a distinção visual perde utilidade.

### Precisão técnica sobre as tecnologias

A transcrição contém uma associação ambígua entre Entity Framework e validação. Para o estudo, distinguir as responsabilidades:

| Termo | Finalidade |
|---|---|
| .NET | Plataforma de desenvolvimento e execução |
| API | Interface de comunicação entre componentes ou sistemas |
| REST | Estilo arquitetural |
| HTTP | Protocolo de comunicação |
| MySQL | Sistema gerenciador de banco de dados relacional |
| DDD | Abordagem de modelagem orientada ao domínio |
| Swagger | Conjunto de ferramentas relacionado à especificação OpenAPI |
| AutoMapper | Mapeamento entre tipos de objetos |
| FluentAssertions | Escrita expressiva de asserções em testes |
| FluentValidation | Definição de regras de validação |
| Entity Framework Core | ORM para acesso e persistência de dados |

Entity Framework Core pode participar de mecanismos de configuração e persistência, mas não deve ser confundido com FluentValidation, cuja finalidade é expressar regras de validação.

A narração usa "Domain Drive Design"; a denominação convencional é Domain-Driven Design.

A tabela acima é uma explicação complementar, não uma transcrição literal do texto preparado pelo professor.

## 8. Exemplo de seção Sobre o projeto

A descrição completa utilizada na gravação não está disponível em texto. O exemplo seguinte demonstra os ensinamentos utilizando informações narradas:

```markdown
## Sobre o projeto

O CashFlow é uma **API** desenvolvida em **.NET** para
registrar e consultar despesas. O projeto utiliza conceitos de
**Domain-Driven Design (DDD)** e persistência em **MySQL**.

A comunicação ocorre por **HTTP**, com uma abordagem
**REST** e documentação da API por meio do **Swagger**.

O projeto utiliza **AutoMapper** para mapeamento de objetos,
**FluentValidation** para validação e **Entity Framework Core**
para persistência de dados. **FluentAssertions** contribui
para a legibilidade das verificações em testes.
```

Este texto é ilustrativo e não afirma que todos os testes ou padrões arquiteturais mencionados já estejam completamente implementados no ponto atual do curso.

A estratégia é dar contexto às tecnologias, em vez de simplesmente enumerar bibliotecas sem explicar por que elas aparecem no projeto.

### Aplicação em outro projeto

```markdown
## Sobre o projeto

O Task Manager é uma aplicação web para organizar tarefas
e acompanhar seu progresso.

O backend utiliza **ASP.NET Core** e o acesso aos dados
é realizado com **Entity Framework Core**. A aplicação
oferece cadastro, consulta e atualização de tarefas.
```

Esse exemplo é fictício. Ao documentar um projeto real, verificar se cada tecnologia e funcionalidade descrita está efetivamente presente.

## 9. Commit and Push no editor web

Depois de revisar o Preview, o professor acessa os controles de versionamento do editor, informa uma mensagem em inglês sobre a adição da seção e utiliza Commit and Push.

Exemplo de mensagem descritiva:

```text
docs: adiciona seção sobre o projeto
```

Essa mensagem é sugerida neste material, não a reprodução literal da mensagem do professor.

A ação registra a alteração no histórico e envia o conteúdo ao repositório remoto, conforme o fluxo do editor demonstrado.

O professor volta ao GitHub, pressiona F5 para atualizar a página e confirma a exibição da nova seção com as palavras-chave em negrito.

### Relação com a aula 144

Editar no navegador não elimina os fundamentos do Git: as mudanças continuam precisando ser registradas no histórico.

Caso haja uma cópia local do projeto, ela não é atualizada automaticamente pela edição remota. A sincronização posterior deve considerar o estado do repositório local e possíveis divergências.

O professor não demonstra a sincronização local nesta aula.

## 10. Exercícios de fixação

### Exercício 1 — Hierarquia

Crie um documento com um título principal, duas seções de nível 2 e uma subseção de nível 3.

Resposta ilustrativa:

```markdown
# Minha API

## Sobre

## Instalação

### Requisitos
```

### Exercício 2 — Ênfase

Escreva três versões da expressão "C# e .NET": itálico, negrito e ambas as formas.

```markdown
*C# e .NET*

**C# e .NET**

***C# e .NET***
```

### Exercício 3 — Comunicação técnica

Escreva a seção Sobre o projeto de um software que você conhece. Explique sua finalidade e destaque apenas as tecnologias mais relevantes. Confira se a descrição é compreensível para alguém que nunca leu seu código.

### Exercício 4 — Editor web

Em um repositório de estudo, abra github.dev, edite README.md e confira o Preview. Revise as alterações antes de registrá-las em um commit.

### Perguntas de revisão

1. Qual tecla abre o editor web a partir da página do GitHub?
2. Qual atalho de Preview foi demonstrado?
3. Qual é a diferença entre Preview e commit?
4. Quantos níveis de título ATX existem?
5. Por que os níveis de título representam hierarquia?
6. Como escrever um título de nível 2?
7. Como escrever itálico, negrito e ênfase combinada?
8. Por que evitar destacar parágrafos inteiros em negrito?
9. O que deve constar em uma seção Sobre o projeto?
10. Qual a diferença entre FluentValidation e FluentAssertions?
11. Qual a responsabilidade do Entity Framework Core?
12. A edição remota atualiza automaticamente uma cópia local?

**Respostas centrais:** ponto; Ctrl + Shift + V no ambiente demonstrado; Preview visualiza, commit registra; seis níveis; dois asteriscos para negrito, um para itálico, três para a combinação; FluentValidation define validações, FluentAssertions expressa asserções em testes, EF Core é um ORM; alterações remotas precisam ser sincronizadas com a cópia local.

## 11. Resumo e mapa mental

```text
README.md
   |
   +-- github.dev (atalho ponto)
   |
   +-- Preview (Ctrl + Shift + V)
   |
   +-- Estrutura: # até ######
   |
   +-- Ênfase: * / ** / ***
   |
   +-- Sobre o projeto
   |     +-- Propósito
   |     +-- Contexto
   |     +-- Tecnologias
   |     +-- Destaques seletivos
   |
   +-- Commit and Push
         |
         GitHub: alteração publicada
```

### Referências para aprofundamento

- GitHub — editor web: https://docs.github.com/en/codespaces/the-githubdev-web-based-editor
- GitHub — sintaxe básica de escrita e formatação: https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax
- Especificação GFM: https://github.github.com/gfm/#atx-headings
- VS Code — Markdown: https://code.visualstudio.com/docs/languages/markdown

Os links são referências de estudo complementar.

**Conclusão:** a aula introduz a edição de Markdown no navegador e a organização de uma seção de apresentação. Títulos criam uma hierarquia de informações, a ênfase destaca conceitos relevantes e o Preview permite conferir a renderização. O conhecimento é transferível para documentação de qualquer projeto, enquanto o fluxo de commit preserva o histórico das alterações.
