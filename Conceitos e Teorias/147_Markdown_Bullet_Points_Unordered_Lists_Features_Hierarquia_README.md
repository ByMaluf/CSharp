# Aula 147 — Markdown: Bullet Points, listas não ordenadas, hierarquia e seção Features

> **Objetivo:** aprender a organizar informações em listas não ordenadas no Markdown e apresentar características relevantes de um projeto de software de maneira clara, hierárquica e fácil de consultar.
>
> **Pré-requisito:** [Aula 146 — Markdown: títulos, negrito, itálico e VS Code Web](146_Markdown_Headers_Negrito_Italico_VSCode_Web_Sobre_Projeto.md).
>
> **Fonte:** transcrição de aproximadamente 7min09s. O professor abre o editor web do GitHub, cria Features como subseção de Sobre o projeto, adiciona quatro bullet points, combina listas e negrito, realiza Commit and Push e confirma a atualização do README.
>
> **Fidelidade:** os quatro assuntos escolhidos pelo professor são explicitamente narrados, mas o texto integral preparado em seu bloco de notas não é reproduzido na transcrição. Os exemplos de redação são reconstruções didáticas. As explicações sobre HTML, listas ordenadas, semântica e boas práticas gerais são complementos identificados. A recomendação de três a cinco itens é editorial, não uma restrição técnica do Markdown.

## 1. Por que criar uma seção Features?

Uma documentação eficaz apresenta tanto o propósito geral de um software quanto suas principais capacidades e características.

Na aula anterior, o professor criou a seção Sobre o projeto, utilizando um texto explicativo e palavras-chave em negrito. Nesta aula, acrescenta uma subseção chamada Features.

Feature é um termo frequentemente utilizado em desenvolvimento de software para representar uma funcionalidade ou característica de um produto.

Exemplos de funcionalidades:

- Cadastrar despesas.
- Consultar registros financeiros.
- Exportar relatórios.
- Gerenciar categorias.

O leitor consegue identificar rapidamente o que um sistema oferece sem precisar ler todas as classes nem examinar todas as rotas de uma API.

### Complemento: funcionalidade versus característica técnica

O professor utiliza Features em um sentido amplo, incluindo funcionalidades, arquitetura, testes e documentação.

É importante distinguir essas categorias:

| Categoria | Exemplo | O que comunica |
|---|---|---|
| Funcionalidade | Exportar relatório PDF | Capacidade disponibilizada pelo sistema |
| Arquitetura e modelagem | Domain-Driven Design | Abordagem utilizada na construção |
| Qualidade de software | Testes de unidade | Estratégia para verificar comportamento |
| Documentação e integração | Swagger | Recursos para conhecer e consumir a API |

DDD e testes de unidade não são necessariamente funcionalidades disponíveis ao usuário final. São características técnicas do projeto.

Em um README destinado a desenvolvedores ou a um portfólio, pode ser adequado apresentar todos esses aspectos como destaques. Em documentação voltada ao usuário final, separar funcionalidades de características técnicas pode facilitar a compreensão.

## 2. Selecionar de três a cinco destaques

O professor recomenda escolher entre três e cinco características relevantes do projeto.

A intenção é evitar dois extremos: uma lista muito curta, que comunica pouco, e uma lista excessivamente longa, que exige o mesmo esforço de leitura de um texto extenso.

O CashFlow recebe quatro itens:

1. Domain-Driven Design.
2. Testes de unidade.
3. Geração de relatórios PDF e Excel.
4. API RESTful com documentação Swagger.

O professor seleciona essas características por sua relevância para a aprendizagem e para a apresentação de conhecimentos técnicos ao mercado de trabalho.

A quantidade de itens não é uma regra universal. Markdown admite listas maiores ou menores. A seleção deve considerar o público e a complexidade do projeto.

Por exemplo, uma pequena biblioteca pode ter apenas duas capacidades centrais. Um sistema empresarial pode necessitar de diversas seções para apresentar suas funcionalidades.

A qualidade da informação é mais importante do que atingir uma quantidade arbitrária de tópicos. Não se deve anunciar funcionalidades inexistentes apenas para completar uma lista.

## 3. Abrir README.md no editor web do GitHub

O professor retoma o fluxo da aula 146:

1. Abrir a página do repositório.
2. Pressionar a tecla ponto (.) para abrir o editor web github.dev.
3. Selecionar README.md.
4. Utilizar a aba Preview para conferir a renderização.
5. Acrescentar a nova seção ao conteúdo existente.

O atalho de Preview apresentado anteriormente foi Ctrl + Shift + V, no ambiente Windows demonstrado.

O editor trabalha com o texto-fonte do Markdown e permite acompanhar sua aparência renderizada.

A edição pelo navegador não exige a instalação do VS Code desktop para esse procedimento. Também não significa que o ambiente seja capaz de executar toda a aplicação ou seus testes.

## 4. Hierarquia: seção e subseção

Na aula anterior, o professor criou:

```markdown
## Sobre o projeto
```

Inicialmente, experimenta escrever Features também como título de nível 2:

```markdown
## Sobre o projeto

Texto de apresentação.

## Features
```

Nesse caso, os dois títulos são seções irmãs, no mesmo nível hierárquico.

Entretanto, o professor entende que Features deve ser uma subdivisão de Sobre o projeto. Por isso, acrescenta uma terceira cerquilha:

```markdown
## Sobre o projeto

Texto de apresentação.

### Features
```

A estrutura passa a ser:

```text
Sobre o projeto (h2)
    |
    +-- Texto de apresentação
    |
    +-- Features (h3)
            |
            +-- Lista de características
```

### Por que o nível do título importa?

O nível não deve ser escolhido exclusivamente pelo tamanho visual. Ele representa a posição do assunto na estrutura do documento.

No Markdown utilizado pelo GitHub, os títulos ATX correspondem aos elementos HTML h1 até h6. O renderizador geralmente apresenta níveis mais profundos com menor destaque visual, mas a aparência depende do estilo adotado.

**Complemento:** em um README estruturado desde o início, é comum utilizar um título principal de nível 1 para o nome do projeto, títulos de nível 2 para seções e títulos de nível 3 para subdivisões.

```markdown
# Nome do projeto

## Sobre o projeto

### Features

## Instalação

### Pré-requisitos
```

O professor mantém Sobre o projeto como nível 2 e Features como nível 3. O exemplo com o título principal é uma orientação adicional, não uma alteração demonstrada nesta aula.

## 5. Bullet Points e listas não ordenadas

Bullet point é um marcador visual que identifica um item de lista. Em Markdown, o professor utiliza um hífen seguido de espaço para criar cada item.

```markdown
- Primeiro item
- Segundo item
- Terceiro item
- Quarto item
```

Resultado renderizado:

- Primeiro item
- Segundo item
- Terceiro item
- Quarto item

Essa estrutura é chamada de lista não ordenada (unordered list). Os elementos não precisam representar uma sequência de execução ou uma classificação numérica.

A ordem em que são escritos permanece na apresentação, mas os marcadores não expressam uma numeração explícita.

No exemplo simples, utiliza-se um item por linha, iniciando-o com hífen e espaço.

### Por que utilizar listas?

Listas facilitam a leitura por varredura. O leitor consegue identificar rapidamente cada tópico e localizar as informações que lhe interessam.

Elas também ajudam a separar assuntos independentes sem criar vários parágrafos extensos.

Evitar transformar cada item em um texto excessivamente longo preserva esse benefício. Uma explicação curta após cada destaque geralmente é suficiente para uma seção introdutória.

### Complemento: outros marcadores e listas ordenadas

Markdown também permite asterisco e sinal de mais como marcadores de listas não ordenadas.

```markdown
* Item A
* Item B

+ Item C
+ Item D
```

Para manter a consistência, recomenda-se adotar um único marcador dentro de uma lista. Mudar o tipo de marcador pode iniciar outra lista, dependendo da estrutura.

Listas ordenadas utilizam marcadores numéricos:

```markdown
1. Instalar as dependências.
2. Configurar a aplicação.
3. Executar o projeto.
```

| Tipo de lista | Quando utilizar |
|---|---|
| Não ordenada | Funcionalidades, características, requisitos independentes |
| Ordenada | Procedimentos, etapas e informações cuja sequência importa |

Essas variantes são complementos. O professor demonstra somente a lista não ordenada com hífen.

## 6. Relação entre Markdown e HTML

Conforme aprendido na aula 145, Markdown pode ser interpretado e convertido em HTML.

O seguinte Markdown:

```markdown
### Features

- Relatórios PDF
- Relatórios Excel
```

Pode produzir uma estrutura HTML equivalente a:

```html
<h3>Features</h3>
<ul>
  <li>Relatórios PDF</li>
  <li>Relatórios Excel</li>
</ul>
```

ul significa unordered list; li significa list item.

Para listas ordenadas, o elemento correspondente é ol (ordered list), que também contém elementos li.

Os marcadores visuais dependem da apresentação do HTML, geralmente influenciada por CSS. A linguagem de marcação expressa a estrutura da lista, não uma forma gráfica obrigatória.

Compreender essa relação ajuda a aplicar os conceitos em páginas web, documentação técnica e ferramentas que renderizam Markdown.

## 7. Combinar Bullet Points com negrito

Os recursos de Markdown podem ser utilizados em conjunto.

Na aula anterior, o professor ensinou que dois asteriscos delimitam uma expressão com ênfase forte, normalmente renderizada em negrito.

Nesta aula, combina a lista com essa formatação:

```markdown
- **Relatórios financeiros:** exportação em PDF e Excel.
- **Documentação:** utilização de Swagger.
```

Resultado:

- **Relatórios financeiros:** exportação em PDF e Excel.
- **Documentação:** utilização de Swagger.

O hífen e o espaço identificam o item da lista. Os dois pares de asteriscos delimitam a expressão destacada dentro desse item.

A estrutura HTML equivalente pode ser:

```html
<ul>
  <li><strong>Relatórios financeiros:</strong> exportação em PDF e Excel.</li>
  <li><strong>Documentação:</strong> utilização de Swagger.</li>
</ul>
```

O professor também destaca especificamente PDF e Excel no texto de um dos itens.

```markdown
- **Geração de relatórios:** exportação em **PDF** e **Excel**.
```

A lista organiza os assuntos, enquanto o negrito cria pontos de atenção dentro de cada assunto. São técnicas complementares.

A expressão "sublinhando" utilizada oralmente pelo professor significa dar destaque nesse contexto. O recurso demonstrado é negrito, não sublinhado literal.

## 8. Seção Features do CashFlow

Os quatro tópicos apresentados são:

| Destaque | Explicação técnica |
|---|---|
| Domain-Driven Design (DDD) | Abordagem que orienta a modelagem do software ao domínio do problema |
| Testes de unidade | Verificação automatizada de unidades de comportamento |
| Relatórios PDF e Excel | Geração e exportação de informações sobre despesas |
| API RESTful com Swagger | Interface HTTP apresentada com documentação de endpoints |

A denominação convencional de DDD é Domain-Driven Design, embora a transcrição registre "domain drive design".

### Reconstrução didática

```markdown
## Sobre o projeto

O CashFlow é uma API desenvolvida em **.NET** para
registrar e consultar despesas pessoais.

### Features

- **Domain-Driven Design (DDD):** aplicação de conceitos
  de modelagem orientada ao domínio.
- **Testes de unidade:** utilização de testes para
  verificar comportamentos do sistema.
- **Geração de relatórios:** exportação de despesas
  nos formatos **PDF** e **Excel**.
- **API RESTful:** documentação dos endpoints por meio
  do **Swagger**.
```

O texto foi reconstruído para exemplificar a estrutura. O professor não lê integralmente a redação original dos quatro itens.

A narração identifica testes de unidade como característica escolhida para o README, mas não comprova nesta aula que uma suíte de testes específica foi executada ou concluída.

Da mesma maneira, utilizar Swagger não garante por si só que uma API cumpra todas as restrições arquiteturais de REST. Swagger é um conjunto de ferramentas associado à descrição e documentação de APIs com OpenAPI.

O objetivo da seção é comunicar características relevantes com precisão, sem atribuir ao software capacidades ou garantias não demonstradas.

## 9. Aplicação em outros projetos

O conhecimento sobre listas não depende do CashFlow nem da linguagem C#.

Por exemplo, um sistema de tarefas fictício poderia apresentar:

```markdown
### Funcionalidades

- **Cadastro de tarefas:** registro de atividades.
- **Organização:** agrupamento por categoria.
- **Acompanhamento:** atualização do status de tarefas.
- **Pesquisa:** localização de tarefas por título.
```

Uma biblioteca fictícia poderia destacar:

```markdown
### Características técnicas

- **Validação:** regras configuráveis.
- **Integração:** interface simples de utilização.
- **Testes:** cobertura de cenários relevantes.
```

Os exemplos são ilustrativos. Em projetos reais, documentar somente funcionalidades, integrações e testes que efetivamente existem.

A mesma estrutura pode ser utilizada em README, documentação de APIs, pull requests, issues, wikis e materiais de estudo.

## 10. Commit and Push e validação do resultado

O professor revisa o Preview e utiliza a área de controle de versão do editor web.

A mensagem de commit narrada é:

```text
adding features section
```

Uma alternativa mais descritiva em português seria:

```text
docs: adiciona seção de funcionalidades ao README
```

O professor seleciona Commit and Push, retorna à página do repositório e pressiona F5 para atualizar a visualização.

Confirma que Sobre o projeto e Features são exibidas, com quatro tópicos e destaques em negrito.

A ação registra e publica a mudança no histórico remoto, conforme o fluxo do editor. O Preview, isoladamente, não realiza essa publicação.

Caso exista uma cópia local do projeto, as alterações realizadas no navegador não são automaticamente incorporadas nela. A sincronização local continua sujeita ao estado do Git, como discutido nas aulas 144–146.

A gravação demonstra a validação visual do README, não a execução de testes de software ou de relatórios.

## 11. Exercícios de fixação

**Exercício 1 — Lista não ordenada:** escreva quatro funcionalidades de um projeto utilizando hífen e espaço.

**Exercício 2 — Hierarquia:** organize Sobre o projeto como seção de nível 2 e Funcionalidades como subseção de nível 3.

**Exercício 3 — Ênfase:** destaque o nome de cada funcionalidade em negrito e deixe sua explicação em texto normal.

Exemplo de solução:

```markdown
## Sobre o projeto

Aplicação para organizar atividades.

### Funcionalidades

- **Cadastro:** adicionar atividades.
- **Consulta:** listar registros.
- **Atualização:** alterar informações.
- **Exclusão:** remover registros.
```

**Exercício 4 — Semântica:** converta os dois primeiros itens do exemplo em uma lista HTML. Identifique ul, li e strong.

**Exercício 5 — Documentação crítica:** escolha um projeto e separe suas funcionalidades para usuários de suas características técnicas. Avalie se os itens realmente estão implementados.

### Perguntas de revisão

1. Qual o propósito de uma seção Features?
2. Qual a diferença entre funcionalidade e característica técnica?
3. Por que o professor recomenda selecionar entre três e cinco itens?
4. Esse intervalo é uma limitação do Markdown?
5. Por que Features recebe três cerquilhas?
6. Como criar um bullet point com hífen?
7. Qual é a diferença entre listas ordenadas e não ordenadas?
8. Quais elementos HTML representam uma lista não ordenada?
9. Como combinar negrito e listas?
10. Por que não colocar todos os textos em negrito?
11. Quais quatro características o professor escolhe para o CashFlow?
12. Qual a diferença entre visualizar e publicar um README?
13. O que o professor verifica após Commit and Push?

**Respostas centrais:** Features comunica capacidades e destaques; três a cinco é uma recomendação editorial; três cerquilhas representam nível 3; hífen e espaço criam o item; ul e li representam a lista em HTML; dois asteriscos delimitam ênfase forte; o professor seleciona DDD, testes de unidade, PDF/Excel e API RESTful com Swagger. A validação final é visual, na página atualizada do GitHub.

## 12. Resumo e mapa mental

```text
README.md
    |
    +-- ## Sobre o projeto
    |       |
    |       +-- Descrição geral
    |       +-- Palavras-chave em negrito
    |
    +-- ### Features (subseção)
            |
            +-- Bullet points
            |       +-- Hífen e espaço
            |       +-- Lista não ordenada (ul / li)
            |
            +-- Destaques em negrito
            +-- DDD
            +-- Testes de unidade
            +-- PDF e Excel
            +-- API RESTful / Swagger
            |
            +-- Preview
            +-- Commit and Push
            +-- Atualização da página do GitHub
```

### Referências para aprofundamento

- GitHub — sintaxe básica de formatação: https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax
- Especificação GFM — listas: https://github.github.com/gfm/#lists
- Especificação GFM — ênfase: https://github.github.com/gfm/#emphasis-and-strong-emphasis

Referências indicadas para estudo complementar.

**Conclusão:** a aula ensina a transformar informações de apresentação em listas claras e hierárquicas. O uso combinado de títulos, bullet points e negrito permite comunicar as características de um software de forma objetiva. O valor do aprendizado está na organização semântica e na comunicação técnica, aplicáveis a qualquer projeto, e não somente na reprodução do README do CashFlow.
