# Aula 145 — README.md, documentação de projetos e introdução ao Markdown

> **Objetivo:** compreender a finalidade de um README, criar o arquivo pelo GitHub e entender Markdown como linguagem de marcação. O conteúdo é aplicável a qualquer projeto de software, independentemente da linguagem.
>
> **Pré-requisito:** [Aula 144 — Git e GitHub](144_Git_GitHub_Versionamento_Init_Gitignore_Add_Commit_Branch_Remote_Push.md).
>
> **Fonte:** aula de aproximadamente 8min09s. O professor explica o papel do README, cria README.md no GitHub, visualiza o conteúdo com Preview e registra a alteração por commit. A sintaxe detalhada de Markdown e a inclusão de imagens ficam para as próximas aulas.
>
> **Limitação da fonte:** entre aproximadamente 03:20 e 05:05, a transcrição repete anormalmente a palavra "não". Não é possível recuperar com segurança a explicação original desse intervalo. As orientações sobre organização da documentação técnica são complementos, não uma reconstrução literal dessa fala.

## 1. Por que documentar um projeto?

Disponibilizar código-fonte não é suficiente para comunicar o propósito de um sistema. Um visitante pode encontrar pastas, classes e a indicação de que o projeto utiliza C#, mas continuar sem saber:

- Qual problema o projeto resolve?
- Quais funcionalidades oferece?
- Quais tecnologias e requisitos possui?
- Como utilizá-lo, executá-lo ou contribuir?

A documentação reduz o esforço de compreensão e facilita manutenção, integração de novos desenvolvedores e colaboração. Ela também ajuda o próprio autor quando retorna ao código depois de algum tempo.

O professor demonstra esse problema no CashFlow: a página do repositório contém código, mas ainda não apresenta uma explicação inicial significativa. A indicação de linguagem, como 100% C#, não informa o propósito do sistema nem comprova qualidade ou cobertura de testes.

## 2. O que é README?

README significa literalmente "leia-me". É um nome convencional de arquivo que apresenta um projeto e fornece orientações iniciais ao leitor.

README.md é uma forma comum desse arquivo, escrita em Markdown. Plataformas como GitHub, GitLab, Bitbucket e Azure DevOps podem renderizar o README na página de apresentação de um repositório.

| Elemento | Finalidade |
|---|---|
| Código-fonte | Implementação do software |
| README | Visão geral e orientação inicial |
| Histórico de commits | Evolução do conteúdo |
| Documentação especializada | Explicações detalhadas de aspectos específicos |

Git não exige um README para funcionar. Sua importância é comunicacional, não uma obrigação do controle de versão.

A criação de um README não altera a visibilidade do repositório: um repositório privado continua sujeito às respectivas permissões.

## 3. O README como ponto de entrada

O professor recomenda apresentar a história do projeto, descrever suas funcionalidades e ilustrá-las com imagens ou capturas de tela. Por exemplo, uma aplicação web pode apresentar sua interface; uma API pode mostrar a documentação Swagger ou uma resposta representativa.

Nesta aula, nenhuma imagem é inserida. O professor apenas cria um arquivo inicial com texto de teste.

### Complemento: documentação técnica

Um README pode, sim, conter informações técnicas, como requisitos, instalação, configuração, execução e testes. O ideal é equilibrar apresentação e utilidade, evitando transformar o arquivo em um documento excessivamente extenso quando houver uma estrutura de documentação mais apropriada.

| Arquivo | Responsabilidade típica |
|---|---|
| README.md | Visão geral e início rápido |
| docs/architecture.md | Arquitetura e decisões técnicas |
| CONTRIBUTING.md | Orientações para contribuições |
| LICENSE | Termos de uso e distribuição |
| CHANGELOG.md | Histórico de mudanças relevantes |

Essa divisão é ilustrativa, não uma regra obrigatória. Projetos pequenos podem concentrar a documentação em um único README.

Um repositório publicamente acessível não é necessariamente open source. A licença é importante para definir as permissões de uso, modificação e distribuição.

## 4. O que é Markdown?

Markdown é uma linguagem de marcação leve que permite estruturar e formatar documentos por meio de texto simples.

A extensão .md é uma convenção para identificar arquivos Markdown. Esses arquivos continuam sendo documentos textuais, que podem ser abertos em editores comuns.

Markdown não é uma linguagem de programação de propósito geral: sua função é representar conteúdo estruturado, não implementar algoritmos ou regras de negócio.

| Tecnologia | Finalidade principal |
|---|---|
| C# | Implementação de lógica de software |
| Markdown | Escrita de documentos estruturados |
| HTML | Estruturação de conteúdo web |
| CSS | Apresentação visual do conteúdo web |

Markdown é especialmente conveniente para documentação versionada: os arquivos são legíveis em sua forma original e suas alterações podem ser comparadas pelo Git.

## 5. Markdown e HTML

O professor explica que o GitHub e outras plataformas interpretam Markdown e o convertem em HTML para apresentação no navegador.

```text
Arquivo README.md
        |
        v
Interpretador Markdown
        |
        v
HTML gerado
        |
        v
Conteúdo renderizado
```

### Exemplo complementar

Markdown:

```markdown
# Meu projeto

Uma aplicação para organizar tarefas.

**Funcionalidade principal:** cadastrar tarefas.
```

HTML estruturalmente equivalente:

```html
<h1>Meu projeto</h1>
<p>Uma aplicação para organizar tarefas.</p>
<p><strong>Funcionalidade principal:</strong> cadastrar tarefas.</p>
```

A saída HTML exata depende do interpretador. Markdown evita a necessidade de escrever manualmente muitas tags, facilitando a leitura e a edição do documento.

HTML oferece estruturas mais detalhadas, enquanto CSS permite configurar sua apresentação. Markdown prioriza simplicidade de escrita.

### Variantes e segurança

O GitHub utiliza GitHub Flavored Markdown (GFM), que inclui extensões como tabelas e listas de tarefas. Outros ambientes podem oferecer variantes distintas.

A conversão para HTML não implica que qualquer HTML ou JavaScript inserido no documento seja executado. Plataformas podem restringir ou sanitizar o conteúdo.

Esses esclarecimentos são complementares: a aula ainda não apresenta detalhadamente a sintaxe.

## 6. Criar README.md diretamente no GitHub

O professor utiliza o repositório publicado na aula anterior:

1. Abrir a página principal do repositório.
2. Selecionar a opção de adicionar um README.
3. Escrever um texto inicial, como "Meu primeiro README".
4. Selecionar Preview para visualizar o resultado.
5. Confirmar o nome README.md na raiz do projeto.
6. Clicar em Commit changes, informar a mensagem de commit e confirmar.
7. Retornar à página principal e observar o conteúdo renderizado.

Os nomes e posições dos controles podem variar de acordo com a versão e o idioma da interface.

Estrutura ilustrativa:

```text
meu-projeto/
├── README.md
├── src/
├── tests/
└── .gitignore
```

A raiz é uma localização convencional. O GitHub também reconhece README em determinados diretórios, como docs e .github, segundo suas regras.

## 7. Preview, edição e commit

Preview permite conferir a apresentação do documento antes de registrar a alteração. Não é um commit nem garante que todos os links e informações estejam corretos.

Quando o professor confirma a criação do README no editor web, o GitHub registra a alteração no histórico remoto.

Isso se relaciona à aula 144: anteriormente, o commit foi criado localmente e enviado com git push. Agora, o commit nasce no remoto.

A edição remota não modifica automaticamente os arquivos da máquina local.

Como complemento, em um repositório local com upstream corretamente configurado, é possível verificar o estado e buscar a integração das alterações:

```bash
git status
git pull
```

Antes de executar git pull, é importante compreender o estado das alterações locais. Se houver trabalho pendente ou divergência de históricos, pode ser necessário resolver conflitos ou escolher a estratégia de integração apropriada.

O professor não demonstra git pull nesta gravação.

## 8. Exemplo de README reutilizável

O exemplo abaixo é didático e independente do CashFlow:

```markdown
# Task API

API para cadastrar, consultar e organizar tarefas.

## Funcionalidades

- Cadastro de tarefas.
- Consulta de tarefas.
- Alteração de status.

## Tecnologias

- C#
- ASP.NET Core

## Requisitos

- SDK .NET compatível com o projeto.

## Como executar

Descreva aqui os comandos, configurações e dependências
necessários para executar a aplicação.
```

Esse é um modelo de estrutura, não um guia de execução completo. Em um projeto real, substitua as instruções genéricas por procedimentos específicos, testados e atualizados.

O README deve apresentar funcionalidades realmente existentes. Não incluir credenciais, tokens, dados pessoais ou capturas de tela com informações sensíveis.

## 9. Aplicação além do curso

Markdown é utilizado em documentação de APIs, bibliotecas, projetos frontend e backend, wikis, issues, pull requests, guias internos, registros de decisões e materiais educacionais.

A mesma linguagem utilizada para criar o README pode organizar um curso inteiro em arquivos .md, como este repositório de estudos.

A documentação precisa evoluir junto com o código. Um README desatualizado pode gerar confusão, mesmo quando sua formatação é excelente.

O objetivo é permitir que outra pessoa compreenda e utilize o projeto sem depender de explicações verbais do autor.

## 10. Exercícios de fixação

1. Crie README.md em um repositório de estudo, escreva uma breve descrição, confira o Preview e registre a alteração.
2. Abra o Markdown em um editor de texto e compare sua fonte com a versão renderizada.
3. Identifique as informações necessárias para apresentar uma API, uma aplicação web e uma biblioteca.
4. Escreva um título em Markdown e seu equivalente em HTML.
5. Explique o que acontece com a cópia local quando o README é criado diretamente no GitHub.

### Perguntas de revisão

- O que é README e qual problema resolve?
- Markdown é uma linguagem de programação?
- O que representa a extensão .md?
- Por que Markdown é conveniente para Git?
- Qual a relação entre Markdown e HTML?
- Preview registra uma alteração no histórico?
- Criar um README altera a visibilidade do repositório?
- README pode conter instruções técnicas?
- Qual a diferença entre README e documentação especializada?
- Um repositório público é necessariamente open source?

**Respostas essenciais:** README apresenta e orienta; Markdown é marcação textual; um interpretador pode produzir HTML; Preview apenas visualiza; Commit changes registra a alteração; visibilidade depende das permissões; instruções técnicas são apropriadas; a licença determina as permissões jurídicas de uso.

## 11. Resumo

```text
Documentação de software
        |
        v
README — ponto de entrada
        |
        v
Markdown (.md)
        |
        v
Preview e interpretação
        |
        v
HTML e conteúdo renderizado
        |
        v
Commit — documentação versionada
```

**Resultado da aula:** o professor cria o primeiro README.md e confirma sua exibição na página do GitHub. Nas próximas aulas, começa o estudo da sintaxe Markdown para melhorar a apresentação e inserir elementos formatados.

### Referências para aprofundamento

- Documentação do GitHub sobre READMEs: https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/about-readmes
- Sintaxe de escrita e formatação: https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax
- Especificação GFM: https://github.github.com/gfm/

**Conclusão:** README e Markdown são instrumentos de comunicação e manutenção de software. O aprendizado não está restrito ao CashFlow: a mesma abordagem pode ser utilizada em qualquer projeto versionado, com documentos claros, legíveis e evolutivos.
