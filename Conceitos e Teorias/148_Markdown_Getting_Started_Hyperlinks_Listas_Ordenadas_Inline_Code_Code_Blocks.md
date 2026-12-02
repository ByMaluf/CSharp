# Aula 148 — Markdown: Getting Started, hyperlinks, listas ordenadas e blocos de código

> **Objetivo:** aprender a documentar os requisitos e os passos de instalação de um software, utilizando links, listas ordenadas, código inline e blocos de código com identificação de linguagem.
>
> **Pré-requisito:** [Aula 147 — Markdown: Bullet Points e seção Features](147_Markdown_Bullet_Points_Unordered_Lists_Features_Hierarquia_README.md).
>
> **Fonte:** transcrição de aproximadamente 12min44s, lida integralmente. O professor cria a seção Getting Started, subdivide-a em Requisitos e Instalação, adiciona um hyperlink para o SDK .NET, demonstra listas numeradas e a formatação de código, registra a alteração no GitHub e confere o resultado.
>
> **Fidelidade:** a URL exata do SDK, o endereço do repositório demonstrado e o texto integral do README não são fornecidos na narração. Os exemplos utilizam um endereço oficial geral de download do .NET e um remoto fictício. A transcrição registra appsettings.developments.json; a convenção do ASP.NET Core para o ambiente Development é appsettings.Development.json. Essa correção é explicitada, sem afirmar que o arquivo mostrado na tela foi inspecionado. As orientações adicionais de configuração e execução são complementos. O professor testa a renderização do README, não uma instalação limpa da API.

## 1. Getting Started: documentação para começar a utilizar o software

As aulas 145–147 introduziram o README, sua seção Sobre o projeto e a apresentação das principais características em Features.

A nova seção Getting Started (Como começar) tem uma finalidade diferente: orientar alguém que deseja obter uma cópia local do projeto e utilizá-la.

Uma documentação de apresentação explica o que o software faz. Uma documentação de instalação explica o que é necessário para fazê-lo funcionar.

| Seção | Pergunta respondida |
|---|---|
| Sobre o projeto | Qual problema o software resolve? |
| Features | Quais são suas capacidades e características? |
| Getting Started | Como preparar e executar uma cópia? |
| Requisitos | O que deve estar disponível antes da instalação? |
| Instalação | Quais passos devem ser realizados e em qual ordem? |

O objetivo é reduzir a dependência do conhecimento informal do autor do projeto. Um desenvolvedor que nunca viu o código deve conseguir identificar os pré-requisitos, obter os arquivos e seguir instruções reproduzíveis.

O professor considera o contexto de um repositório público. A mesma documentação também beneficia colaboradores autorizados em repositórios privados.

## 2. Estrutura hierárquica do README

No GitHub, o professor pressiona ponto para abrir github.dev e seleciona README.md. Retoma o Preview explicado na aula 146.

Getting Started deve ser uma seção no mesmo nível de Sobre o projeto. Por isso, utiliza duas cerquilhas.

```markdown
## Sobre o projeto

Descrição do software.

### Features

- Característica A
- Característica B

## Getting Started

Para obter uma cópia local funcionando, siga estes passos simples.

### Requisitos

### Instalação
```

A estrutura semântica é:

```text
README
├── Sobre o projeto (h2)
│   └── Features (h3)
└── Getting Started (h2)
    ├── Requisitos (h3)
    └── Instalação (h3)
```

Os níveis representam relações de seção e subseção, não somente tamanho de texto. As linhas em branco ajudam a separar os blocos.

## 3. Requisitos: listas não ordenadas com asterisco

Na aula anterior, o professor demonstrou o hífen como marcador de lista. Nesta, demonstra outra possibilidade: asterisco seguido de espaço.

```markdown
* Visual Studio 2022+ ou Visual Studio Code
* Windows 10+ ou Linux/macOS com o .NET SDK instalado
* MySQL Server
```

Resultado:

* Visual Studio 2022+ ou Visual Studio Code
* Windows 10+ ou Linux/macOS com o .NET SDK instalado
* MySQL Server

Esses são os três requisitos narrados. O sinal + após uma versão significa "essa versão ou superior" na redação do professor. Não é um operador de instalação nem um recurso especial do Markdown.

### Comparação dos marcadores

```markdown
- Item de lista

* Item de lista

+ Item de lista
```

Hífen, asterisco e sinal de mais são marcadores válidos de listas não ordenadas. A gravação demonstra hífen e asterisco; o sinal de mais é um complemento. Manter o mesmo marcador dentro de uma lista evita divisões indesejadas.

O asterisco possui usos distintos conforme sua posição:

| Sintaxe | Significado |
|---|---|
| `* Item` | Marcador de lista |
| `*texto*` | Ênfase, normalmente itálico |
| `**texto**` | Ênfase forte, normalmente negrito |

### Precisão sobre os requisitos

Os requisitos narrados são os escolhidos no contexto do curso. Não são requisitos universais de todos os projetos .NET.

- Visual Studio ou VS Code são ferramentas de edição. Um projeto compatível pode ser compilado e executado pelo CLI do .NET sem esses IDEs.
- O SDK compatível é necessário também no Windows para compilar o projeto pelo CLI. O Visual Studio pode instalar os componentes necessários.
- A versão apropriada do SDK deve ser verificada nos arquivos do projeto, especialmente TargetFramework e, se existir, global.json. As aulas anteriores do CashFlow utilizam .NET 8.
- Compatibilidade do sistema operacional e das ferramentas depende da versão efetiva utilizada.
- MySQL Server é uma dependência do projeto demonstrado, não de toda aplicação .NET.

Esses esclarecimentos são complementares. A aula não instala nenhuma dessas ferramentas nem testa a compatibilidade de cada plataforma.

## 4. Hyperlinks em Markdown

O professor deseja facilitar o download do SDK .NET. Inicialmente, cola a URL diretamente no README e observa que ela aparece como link clicável no Preview.

No GitHub, o reconhecimento de URLs simples é uma conveniência de renderização, associada às extensões de autolink. Nem todo interpretador Markdown apresenta o mesmo comportamento.

A forma mais organizada é transformar um texto descritivo em hyperlink.

Sintaxe:

```markdown
[Texto visível](URL de destino)
```

Exemplo:

```markdown
[.NET SDK](https://dotnet.microsoft.com/download)
```

Resultado: [.NET SDK](https://dotnet.microsoft.com/download).

O conteúdo dos colchetes é o rótulo visível. O conteúdo dos parênteses é o destino. Na sintaxe simples, os parênteses começam imediatamente após o colchete de fechamento.

O professor demonstra que escrever apenas .NET SDK seguido de uma URL entre parênteses não transforma automaticamente o texto em hyperlink. Acrescentar os colchetes ao texto completa a sintaxe.

### Equivalente HTML

```html
<a href="https://dotnet.microsoft.com/download">.NET SDK</a>
```

O elemento a (anchor) cria o hyperlink e href indica seu destino. Clicar no link permite navegar para o endereço indicado. Abrir em nova aba ou na mesma depende do ambiente e das preferências do navegador; Markdown não garante uma nova aba.

### Aplicações além de downloads

```markdown
[Documentação oficial do .NET](https://learn.microsoft.com/dotnet/)

[Guia de configuração](docs/configuracao.md)
```

O segundo exemplo é um link relativo, útil para conectar documentos de um mesmo repositório. O arquivo de destino é fictício.

Links descritivos ajudam na leitura e na acessibilidade. Preferir um texto como "Documentação do SDK .NET" a uma expressão genérica como "clique aqui". Conferir o destino e evitar links desatualizados.

## 5. Instalação: listas ordenadas

Após os requisitos, o professor cria a subseção Instalação, também de nível 3.

Diferentemente da lista de requisitos, os passos de instalação possuem uma sequência lógica.

```markdown
### Instalação

1. Clone o repositório.
2. Preencha as informações no arquivo de configuração.
3. Execute a API.
```

Resultado:

1. Clone o repositório.
2. Preencha as informações no arquivo de configuração.
3. Execute a API.

Uma lista ordenada (ordered list) é apropriada quando a sequência dos itens importa.

Em Markdown, um marcador numérico seguido de ponto e espaço inicia um item. A gravação demonstra 1., 2. e 3.

### Relação com HTML

```html
<ol>
  <li>Clone o repositório.</li>
  <li>Configure a aplicação.</li>
  <li>Execute a API.</li>
</ol>
```

ol significa ordered list; li significa list item.

Como complemento, os renderizadores CommonMark normalmente utilizam o valor inicial da lista e numeram os itens seguintes sequencialmente. Assim, repetir 1. em cada item pode resultar em 1, 2, 3. A numeração explícita utilizada pelo professor continua válida e clara para o leitor do arquivo-fonte.

## 6. Código inline: backticks

O professor deseja destacar o nome do arquivo de configuração no meio de uma frase. Para isso, utiliza um caractere de abertura e outro de fechamento, chamado backtick ou acento grave.

```markdown
Preencha as informações no arquivo `appsettings.Development.json`.
```

Resultado: Preencha as informações no arquivo `appsettings.Development.json`.

Não confundir backtick com aspas simples, aspas duplas ou acento agudo. O caractere Markdown usado nesse exemplo é `.

A marcação é denominada código inline ou code span. Normalmente, o renderizador utiliza fonte monoespaçada e um fundo diferente para representar o trecho.

Equivalente HTML:

```html
<code>appsettings.Development.json</code>
```

Código inline é apropriado para nomes de arquivos, métodos, classes, propriedades, comandos curtos e identificadores técnicos.

Exemplos:

- Execute `git status` para verificar o estado do repositório.
- O método `Execute` retorna `Task<byte[]>`.
- O arquivo `appsettings.json` armazena configurações da aplicação.

### Código inline versus negrito

Negrito representa ênfase forte. Código inline representa conteúdo técnico literal. A escolha deve considerar o significado do trecho, não somente seu efeito visual.

### Correção do nome do arquivo de configuração

A transcrição registra appsettings.developments.json, no plural. No ASP.NET Core, o arquivo convencional para o ambiente Development é `appsettings.Development.json`, seguindo o padrão appsettings.{Environment}.json.

O nome deve corresponder ao ambiente e aos arquivos reais do projeto. Em sistemas com distinção de maiúsculas e minúsculas, a capitalização também importa. Não foi possível confirmar visualmente o nome que apareceu na tela.

## 7. Blocos de código delimitados (fenced code blocks)

Para apresentar um comando em uma região própria, o professor utiliza três backticks na abertura e três no fechamento.

A sintaxe é:

````markdown
```sh
git clone https://github.com/SEU-USUARIO/SEU-REPOSITORIO.git
```
````

Resultado:

```sh
git clone https://github.com/SEU-USUARIO/SEU-REPOSITORIO.git
```

A linha de abertura delimita o início do bloco. A linha de fechamento termina o bloco. Entre elas está o conteúdo literal do código.

O endereço utilizado é ilustrativo; substitua-o pela URL efetiva do repositório.

### Identificação da linguagem

O professor escreve sh após os três backticks de abertura. Esse identificador informa ao renderizador a linguagem do conteúdo, permitindo realce de sintaxe (syntax highlighting) quando suportado.

| Identificador | Conteúdo |
|---|---|
| sh | Comandos ou scripts de shell |
| bash | Bash |
| csharp ou cs | C# |
| xml | XML |
| json | JSON |
| text | Texto simples |

O identificador é opcional. A escolha da linguagem não executa o código, não instala dependências e não valida automaticamente sua sintaxe. É uma informação para apresentação.

Git clone é um comando do Git, que pode ser executado em diferentes shells compatíveis; usar sh no README não restringe a execução ao shell sh.

### Exemplo C#

O professor demonstra uma classe simples para explicar a mudança de linguagem.

````markdown
```csharp
public class Test
{
}
```
````

Resultado:

```csharp
public class Test
{
}
```

A classe é ilustrativa. Alterar o identificador de sh para csharp permite ao renderizador aplicar regras de realce adequadas ao C#.

Em HTML, blocos de código geralmente correspondem a uma combinação dos elementos pre e code. O realce pode adicionar marcações e classes CSS específicas.

## 8. Aninhar um bloco de código em uma lista ordenada

O professor indenta o bloco do git clone para associá-lo ao passo 1 da instalação.

Uma forma consistente, usando três espaços de recuo para o conteúdo pertencente ao item iniciado por 1. seguido de espaço, é:

````markdown
### Instalação

1. Clone o repositório:

   ```sh
   git clone https://github.com/SEU-USUARIO/SEU-REPOSITORIO.git
   ```

2. Preencha as informações no arquivo `appsettings.Development.json`.
3. Execute a API.
````

A indentação faz com que o bloco permaneça associado ao primeiro item, em vez de interromper a lista.

A quantidade necessária de espaços depende do marcador e do recuo da lista. Utilizar espaços explicitamente ajuda a evitar ambiguidades causadas por configurações de tabulação do editor.

O professor utiliza Tab para ajustar o recuo; a transcrição não permite determinar exatamente quantos espaços o editor inseriu.

## 9. Getting Started consolidado

A seguinte reconstrução reúne todos os recursos apresentados:

````markdown
## Getting Started

Para obter uma cópia local funcionando, siga estes passos simples.

### Requisitos

* Visual Studio 2022+ ou Visual Studio Code
* Windows 10+ ou Linux/macOS com o [.NET SDK](https://dotnet.microsoft.com/download) instalado
* MySQL Server

### Instalação

1. Clone o repositório:

   ```sh
   git clone https://github.com/SEU-USUARIO/SEU-REPOSITORIO.git
   ```

2. Preencha as informações no arquivo `appsettings.Development.json`.
3. Execute a API e aproveite o seu teste.
````

A redação segue a narração, com o nome convencional do arquivo corrigido e a URL de clone fictícia. A aula não apresenta valores de configuração completos.

## 10. Complemento: tornar um guia realmente reproduzível

O README demonstrado é uma introdução ao formato. Para um projeto real, a instrução "preencha as informações" pode ser insuficiente se o leitor não souber quais propriedades são necessárias.

Uma documentação mais completa deve especificar:

- Versão compatível do SDK e das dependências.
- Como configurar a conexão com o banco sem expor credenciais.
- Como preparar o esquema ou aplicar migrations, se esse mecanismo estiver implementado.
- Diretório e projeto corretos para executar os comandos.
- Como verificar se a aplicação iniciou corretamente.

Exemplos genéricos de comandos .NET:

```sh
dotnet restore
dotnet build
dotnet run --project caminho/Projeto.Api.csproj
```

São comandos complementares, não demonstrados nesta gravação. O caminho é ilustrativo e deve ser substituído por um projeto executável real. dotnet build e dotnet run normalmente efetuam restore implícito quando necessário; a sequência explicita as etapas para fins didáticos.

Git clone obtém uma cópia do repositório e de seu histórico conforme as opções utilizadas. Não instala automaticamente o SDK, cria um banco MySQL ou configura segredos.

Não publicar credenciais reais no README nem em arquivos versionados. Documentar exemplos de configuração com valores fictícios e explicar como fornecer os valores localmente, por exemplo, com Secret Manager do .NET ou variáveis de ambiente.

O ideal é testar o guia em uma cópia limpa, sem depender de configurações já presentes na máquina do autor. O professor não realiza esse teste nesta aula.

## 11. Publicação e verificação

Após conferir o Preview, o professor abre Source Control e registra a mudança com uma mensagem narrada como:

```text
adding getting started section
```

Utiliza Commit and Push, retorna ao GitHub e atualiza a página com F5.

Confirma que Getting Started, Requisitos, Instalação, o hyperlink e o bloco de código estão apresentados conforme o resultado esperado.

Esse teste comprova a publicação e a renderização da documentação. Não comprova que uma pessoa realizou todas as etapas de instalação em outra máquina.

## 12. Exercícios e revisão

1. Crie uma seção Getting Started de um projeto fictício com duas subseções de nível 3.
2. Escreva três requisitos em uma lista com asteriscos.
3. Transforme o texto "Documentação do .NET" em um hyperlink.
4. Organize três passos de instalação em uma lista numerada.
5. Destaque o nome de um arquivo e um comando curto utilizando código inline.
6. Crie um bloco de código identificado como csharp e outro como sh.
7. Indente um bloco de terminal dentro do primeiro item de uma lista ordenada.
8. Revise o guia de um projeto e identifique informações que seriam necessárias para uma instalação limpa.

**Perguntas de revisão:** qual é a diferença entre requisitos e instalação? Por que os passos são numerados? Qual a sintaxe de hyperlink? O que representam colchetes e parênteses? Qual a diferença entre código inline e bloco de código? O identificador de linguagem executa comandos? Por que a indentação de blocos dentro de listas importa? O que foi efetivamente testado na aula?

**Respostas centrais:** requisitos descrevem dependências prévias; instalação descreve ações sequenciais; links utilizam texto entre colchetes e destino entre parênteses; código inline utiliza um backtick de cada lado, e blocos delimitados usam cercas de três backticks; a identificação da linguagem auxilia o realce, não a execução; a indentação preserva a associação do bloco ao item; foi testada a apresentação do README publicado.

## 13. Mapa mental e referências

```text
Getting Started (h2)
    ├── Requisitos (h3)
    │   ├── Lista não ordenada (*)
    │   └── Hyperlink para SDK
    └── Instalação (h3)
        ├── Lista ordenada (1., 2., 3.)
        ├── Git clone
        │   └── Fenced code block (sh)
        ├── Configuração
        │   └── Código inline
        └── Executar a aplicação
                  |
          Preview + Commit and Push
```

Referências para aprofundamento:

- https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax
- https://github.github.com/gfm/
- https://learn.microsoft.com/aspnet/core/fundamentals/configuration/
- https://learn.microsoft.com/dotnet/core/tools/

**Conclusão:** a aula ensina a criar um guia de início rápido, combinando estrutura hierárquica, links, listas e exemplos de código. O conhecimento é transferível para documentação de qualquer software. Um guia bem formatado é o primeiro passo; sua qualidade técnica depende também da precisão dos requisitos, da segurança das configurações e da possibilidade de reproduzir os procedimentos descritos.
