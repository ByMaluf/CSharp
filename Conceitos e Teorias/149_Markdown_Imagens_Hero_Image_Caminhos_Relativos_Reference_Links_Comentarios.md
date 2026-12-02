# Aula 149 — Markdown: imagens, Hero Image, caminhos relativos, comentários e Reference Links

> **Objetivo:** aprender a inserir imagens em documentos Markdown, distinguir caminhos relativos de URLs externas e organizar links por referências reutilizáveis. O conhecimento é aplicável a qualquer projeto de software.
>
> **Pré-requisito:** [Aula 148 — Getting Started, hyperlinks, listas e blocos de código](148_Markdown_Getting_Started_Hyperlinks_Listas_Ordenadas_Inline_Code_Code_Blocks.md).
>
> **Fonte:** transcrição de aproximadamente 11 minutos, lida a partir do arquivo enviado. O professor envia uma pasta images ao GitHub, adiciona a imagem principal ao README, reorganiza o link do SDK .NET e o caminho da imagem usando referências e comentários, publica as alterações e verifica o resultado.
>
> **Fidelidade:** a imagem original não foi disponibilizada para inspeção; sua composição visual não pode ser descrita com segurança. O nome hero-image.png e o alias dotnet-sdk são reconstruções coerentes com os nomes narrados; confirme a grafia efetiva dos arquivos. A URL exata do SDK não é narrada. Utilizamos a página oficial geral de download como exemplo. As correções sobre texto alternativo, espaços em identificadores de referência e disponibilidade de imagens externas são complementos técnicos, separados da implementação demonstrada.

## 1. Documentação visual e Hero Image

Um README pode comunicar informações por texto e por imagens.

Nas aulas anteriores, foram criadas as seções Sobre o projeto, Features e Getting Started. Agora, o professor deseja ilustrar o projeto com uma imagem principal, posicionada logo após a seção Sobre o projeto.

Uma Hero Image é uma imagem de destaque utilizada para apresentar visualmente um produto, sistema ou página. O termo vem de práticas de design e comunicação visual, não de uma regra do Markdown.

Exemplos de imagens úteis em documentação:

- Captura de tela de uma funcionalidade.
- Visão geral de uma aplicação.
- Diagrama de arquitetura.
- Ilustração de um fluxo de utilização.
- Exemplo de relatório gerado.

A imagem escolhida deve acrescentar informação ou ajudar a compreender o software. O professor já havia preparado uma imagem representativa do CashFlow, mas a transcrição não revela seu conteúdo visual exato.

O nome hero-image.png é uma convenção escolhida para indicar a finalidade do arquivo, não um nome obrigatório nem especial para GitHub ou Markdown.

## 2. Enviar a imagem ao GitHub

O professor utiliza o próprio navegador para enviar os arquivos:

1. Abrir a página do repositório.
2. Selecionar Add file e Upload files.
3. Arrastar uma pasta chamada images contendo a imagem previamente preparada.
4. Confirmar o commit.
5. Verificar a pasta criada e seu conteúdo na árvore do repositório.

Estrutura reconstruída:

```text
meu-projeto/
├── README.md
├── images/
│   └── hero-image.png
├── src/
└── tests/
```

O README e a pasta images estão na raiz. O arquivo PNG é armazenado no repositório junto com os demais arquivos versionados.

**Complemento:** Git rastreia arquivos e suas localizações na árvore do repositório. Uma pasta vazia, sem arquivos rastreados, normalmente não é registrada como parte do histórico. Na demonstração, a pasta contém a imagem, por isso aparece no GitHub após o commit.

Organizar imagens em um diretório próprio evita misturá-las com código-fonte e facilita manutenção. O nome images, assets ou docs/images pode ser escolhido conforme a convenção do projeto.

## 3. Caminhos relativos e absolutos

Após enviar a imagem, o professor pressiona ponto na página do GitHub para abrir github.dev e edita README.md.

Como o documento e a pasta images estão no mesmo nível, pode-se utilizar o caminho relativo:

```text
images/hero-image.png
```

Um caminho relativo é interpretado a partir de uma localização de referência. Para links e imagens de um README no GitHub, a resolução normalmente considera a posição do documento na árvore do repositório.

| Localização do Markdown | Localização da imagem | Caminho relativo |
|---|---|---|
| README.md | images/hero-image.png | images/hero-image.png |
| docs/guia.md | docs/images/hero-image.png | images/hero-image.png |
| docs/guia.md | images/hero-image.png | ../images/hero-image.png |

O segmento ../ indica subir um nível na estrutura de diretórios. O segmento ./ explicita o diretório atual, sendo frequentemente dispensável.

Não confundir caminhos de documentação com caminhos absolutos do sistema operacional.

```text
C:/Users/Usuario/Downloads/hero-image.png
```

Esse caminho depende da máquina local e não constitui uma URL pública utilizável por outros leitores do README.

Uma URL absoluta pode apontar para um recurso externo:

```text
https://example.com/imagens/hero-image.png
```

O domínio example.com é utilizado apenas como exemplo de sintaxe. Não se afirma que essa imagem esteja hospedada nele.

**Cuidados:** utilizar barras normais (/), verificar a extensão e respeitar a grafia e capitalização efetivas do arquivo. Um erro no nome ou na localização pode impedir a exibição.

## 4. Sintaxe de imagem em Markdown

O professor começa escrevendo apenas o caminho. O Preview apresenta esse caminho como texto, pois ainda não existe marcação de imagem.

A estrutura completa é:

```markdown
![Texto alternativo](caminho-da-imagem)
```

Exemplo com a estrutura do repositório:

```markdown
![Imagem de apresentação do projeto](images/hero-image.png)
```

| Componente | Finalidade |
|---|---|
| ! | Identifica a construção como imagem |
| [ ] | Delimita o texto alternativo |
| ( ) | Delimita o destino da imagem |
| images/hero-image.png | Caminho do arquivo |

O ponto de exclamação é colocado imediatamente antes do colchete inicial.

### Diferença entre hyperlink e imagem

```markdown
[Ver imagem](images/hero-image.png)

![Imagem de apresentação](images/hero-image.png)
```

A primeira construção cria um hyperlink textual para o recurso. A segunda cria uma imagem incorporada ao documento.

Em termos de HTML, as estruturas correspondem aproximadamente a:

```html
<a href="images/hero-image.png">Ver imagem</a>

<img src="images/hero-image.png" alt="Imagem de apresentação">
```

A presença do ponto de exclamação não significa que Markdown executará ou renderizará qualquer conteúdo arbitrário de uma URL. Ela indica ao interpretador que aquele destino deve ser tratado como uma imagem.

Na gravação, o professor deixa os colchetes vazios e obtém a exibição da imagem.

```markdown
![](images/hero-image.png)
```

A sintaxe é válida, mas requer uma consideração de acessibilidade.

## 5. Texto alternativo e acessibilidade

**Complemento técnico.**

O conteúdo dos colchetes em uma imagem Markdown funciona como texto alternativo (alt text).

Esse texto é importante para pessoas que utilizam leitores de tela e para situações em que a imagem não pode ser carregada.

Se a imagem comunica informações relevantes, o texto alternativo deve descrever seu propósito ou conteúdo.

```markdown
![Exemplo de relatório financeiro com despesas agrupadas por data](images/relatorio.png)
```

Esse exemplo utiliza uma imagem fictícia. Para a Hero Image real, a descrição deve ser escolhida após observar seu conteúdo.

Uma imagem estritamente decorativa pode receber texto alternativo vazio:

```markdown
![](images/decoracao.png)
```

Portanto, a afirmação do professor de que os colchetes podem ficar vazios está correta do ponto de vista sintático. Contudo, não significa que seja adequado deixar todas as imagens sem descrição.

Se um diagrama transmite informação complexa, considerar também uma explicação textual próxima à imagem.

## 6. Imagens externas

O professor explica que o destino pode ser uma URL de imagem na internet, em vez de um arquivo do próprio repositório.

```markdown
![Descrição da imagem](https://example.com/imagens/banner.png)
```

PNG, JPEG e SVG são exemplos mencionados.

A disponibilidade da imagem depende do suporte do renderizador, das políticas de segurança, da URL, das permissões e do servidor de origem. Uma URL que aponta para uma página HTML, por exemplo, não é necessariamente um endereço utilizável como imagem.

| Imagem versionada no projeto | Imagem externa |
|---|---|
| Pode acompanhar o histórico do código | Depende da disponibilidade do servidor externo |
| Permite usar caminho relativo | Normalmente utiliza URL absoluta |
| Aumenta o conteúdo versionado | Pode reduzir os arquivos armazenados no projeto |
| Exige revisar tamanho e licença | Exige revisar disponibilidade, licença e permissões |

O professor demonstra a imagem armazenada localmente no repositório. A possibilidade de imagem externa é explicada, mas não testada na gravação.

## 7. Comentários em Markdown

Ao observar os caminhos e URLs no README, o professor deseja tornar o texto-fonte mais organizado.

Ele cria comentários para identificar grupos de referências no final do arquivo.

```markdown
<!-- Links -->

<!-- Images -->
```

Essa sintaxe vem dos comentários HTML e é reconhecida em renderizadores Markdown compatíveis, como o utilizado na demonstração.

Comentários ajudam quem edita o arquivo, mas normalmente não são exibidos na versão renderizada.

O professor esclarece que os comentários são opcionais. Eles não são responsáveis pela definição das referências e sua remoção não deve alterar o significado dos links apresentados.

### Limite de segurança

Um comentário não é um mecanismo de confidencialidade. O conteúdo continua existindo no arquivo-fonte e no histórico Git. Quem tem acesso ao código pode consultá-lo.

Não colocar senhas, tokens ou outras informações sensíveis em comentários.

## 8. Reference Links: referências reutilizáveis

Até a aula anterior, os hyperlinks eram escritos diretamente no conteúdo:

```markdown
[.NET SDK](https://dotnet.microsoft.com/download)
```

O professor apresenta outra forma, chamada informalmente de alias. Na terminologia do Markdown, trata-se de um link por referência (reference link), associado a uma definição de referência (link reference definition).

O endereço fica separado do ponto onde o link é utilizado.

```markdown
[.NET SDK][dotnet-sdk]

<!-- Links -->
[dotnet-sdk]: https://dotnet.microsoft.com/download
```

A construção contém duas partes:

- Uso: o primeiro par de colchetes contém o texto visível e o segundo identifica a referência.
- Definição: o identificador entre colchetes, seguido de dois pontos e do destino.

O interpretador relaciona a referência dotnet-sdk à URL definida no final do documento.

Resultado: [.NET SDK](https://dotnet.microsoft.com/download).

As duas formas podem produzir o mesmo hyperlink HTML:

```html
<a href="https://dotnet.microsoft.com/download">.NET SDK</a>
```

O professor move a URL anteriormente utilizada na seção Requisitos para o grupo Links e substitui os parênteses pelo identificador da referência.

A definição não aparece como um parágrafo separado no Preview quando reconhecida corretamente.

### Por que utilizar referências?

URLs extensas podem dificultar a leitura do texto-fonte. Defini-las separadamente torna o documento mais organizado e permite reutilizar o mesmo destino.

```markdown
Instale o [.NET SDK][dotnet-sdk].

Consulte a página de [download do SDK][dotnet-sdk].

[dotnet-sdk]: https://dotnet.microsoft.com/download
```

Os dois links possuem rótulos diferentes, mas compartilham o mesmo destino. Se o endereço mudar, basta modificar a definição.

As referências são resolvidas dentro do documento Markdown. Não são variáveis de ambiente, aliases do shell nem configurações globais do GitHub.

## 9. Referências de imagens

A mesma organização pode ser aplicada a imagens.

Forma completa por referência:

```markdown
![Imagem de apresentação do projeto][hero-image]

<!-- Images -->
[hero-image]: images/hero-image.png
```

O primeiro conjunto de colchetes contém o texto alternativo. O segundo contém o identificador.

O professor demonstra uma forma mais curta:

```markdown
![hero-image]

<!-- Images -->
[hero-image]: images/hero-image.png
```

Essa é uma referência abreviada (shortcut reference), válida quando existe uma definição correspondente.

**Precisão técnica:** na forma abreviada, hero-image também funciona como descrição textual da imagem. Para uma imagem informativa, a forma completa permite fornecer um texto alternativo mais claro sem alterar o identificador reutilizável.

### Comparação

| Forma | Exemplo |
|---|---|
| Imagem inline | ![Descrição](images/hero-image.png) |
| Referência completa | ![Descrição][hero-image] |
| Referência abreviada | ![hero-image] |
| Definição | [hero-image]: images/hero-image.png |

A definição pode conter um caminho relativo ou uma URL externa compatível.

A gravação confirma a imagem no Preview depois da alteração, indicando que a referência foi reconhecida.

## 10. Regras de nomes e organização

O professor recomenda não utilizar espaços nos aliases e prefere substituí-los por hífens.

Exemplo:

```markdown
[dotnet-sdk]: https://dotnet.microsoft.com/download
[hero-image]: images/hero-image.png
```

Essa é uma boa convenção de legibilidade. Contudo, não é uma proibição da linguagem: identificadores de referência em CommonMark/GFM podem conter espaços, sujeitos às regras de sintaxe e normalização.

O espaço após os dois pontos também torna as definições legíveis e segue a forma demonstrada. Não deve ser apresentado como exigência universal para todos os casos da gramática.

Recomendações:

- Escolher identificadores descritivos e consistentes.
- Evitar reutilizar o mesmo identificador para destinos diferentes.
- Manter as definições reconhecíveis como blocos próprios.
- Conferir se cada referência utilizada possui uma definição correspondente.
- Agrupar links e imagens quando houver muitos destinos.

Se uma definição não for reconhecida ou estiver ausente, a referência pode ser exibida como texto literal. Se a definição existir, mas o arquivo estiver ausente, o resultado poderá ser um link ou imagem indisponível.

## 11. Código Markdown consolidado

Exemplo didático que preserva o fluxo da aula e acrescenta texto alternativo informativo genérico:

````markdown
## Sobre o projeto

Descrição geral do software e de suas tecnologias.

![Imagem de apresentação do projeto][hero-image]

### Features

- **Relatórios:** exportação em PDF e Excel.
- **API:** documentação com Swagger.

## Getting Started

Para obter uma cópia local funcionando, siga estes passos.

### Requisitos

* Visual Studio ou Visual Studio Code
* Sistema operacional compatível com o [.NET SDK][dotnet-sdk]
* MySQL Server

### Instalação

Consulte as instruções de configuração do projeto.

<!-- Links -->
[dotnet-sdk]: https://dotnet.microsoft.com/download

<!-- Images -->
[hero-image]: images/hero-image.png
````

O professor mantém as seções anteriores e acrescenta a imagem e as referências. O exemplo acima resume essas seções e não substitui o guia de instalação completo da aula 148. A redação e a grafia dos identificadores são reconstruídas.

### Organização final

```text
README.md
├── Conteúdo renderizado
│   ├── Sobre o projeto
│   ├── Hero Image
│   ├── Features
│   └── Getting Started
└── Definições no texto-fonte
    ├── Links
    │   └── dotnet-sdk
    └── Images
        └── hero-image
```

## 12. Publicação e teste

A aula apresenta duas etapas de publicação:

1. Upload da pasta images e commit do arquivo de imagem.
2. Edição do README, organização das referências e Commit and Push.

Durante a edição, o professor verifica a imagem no Preview e testa o hyperlink do SDK.

Ao final, atualiza a página do repositório com F5 e confirma a exibição da imagem.

A mensagem de commit não é suficientemente clara na transcrição para reproduzi-la literalmente. Uma mensagem descritiva alternativa seria:

```text
docs: adiciona hero image e organiza referencias do README
```

O resultado demonstrado é a renderização bem-sucedida do documento, não uma validação automatizada de acessibilidade, desempenho ou disponibilidade de todos os links.

## 13. Exercícios e revisão

**Exercício 1:** em um repositório de estudo, crie uma pasta images com uma imagem própria e referencie-a no README utilizando caminho relativo.

**Exercício 2:** transforme um hyperlink inline em referência e utilize-o em dois pontos do documento com textos visíveis diferentes.

**Exercício 3:** escreva uma imagem por referência completa, utilizando texto alternativo significativo.

**Exercício 4:** mova um documento para uma subpasta e determine qual caminho relativo permite alcançar a imagem que continua na raiz.

**Exercício 5:** organize as definições no final de um README utilizando comentários Links e Images. Verifique o Preview e explique por que os comentários não aparecem.

### Perguntas de revisão

1. O que significa Hero Image?
2. Qual é a diferença entre caminho relativo e URL absoluta?
3. Qual caractere diferencia a sintaxe de imagem de um hyperlink?
4. Qual a finalidade do texto alternativo?
5. Quando é adequado deixar o texto alternativo vazio?
6. Como declarar uma referência de link?
7. Qual a diferença entre referência completa e abreviada?
8. Por que centralizar URLs reutilizadas?
9. Espaços são proibidos em identificadores de referência?
10. Comentários escondem segredos de quem tem acesso ao arquivo?
11. Uma imagem externa sempre será exibida?
12. O que foi verificado pelo professor no final?

**Respostas essenciais:** Hero Image é uma imagem de apresentação; caminhos relativos dependem da localização do documento; ! indica imagem; alt text comunica seu conteúdo ou finalidade; imagens puramente decorativas podem ter alt vazio; [identificador]: destino define a referência; a forma completa separa descrição e identificador; referências centralizam destinos; hífens são convenção, não obrigação; comentários não oferecem confidencialidade; imagens externas dependem de disponibilidade e suporte; o professor verifica a renderização e o link.

## 14. Resumo e referências

```text
Imagens e organização do Markdown
    |
    +-- Upload de images/hero-image.png
    +-- Caminho relativo
    +-- Imagem: ![texto alternativo](destino)
    +-- Link por referência: [texto][id]
    +-- Imagem por referência: ![texto alternativo][id]
    +-- Definição: [id]: destino
    +-- Comentários HTML
    +-- Preview
    +-- Commit and Push
    +-- README atualizado no GitHub
```

### Referências para aprofundamento

- GitHub — sintaxe de escrita e formatação: https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax
- GFM — imagens: https://github.github.com/gfm/#images
- GFM — definições de referência: https://github.github.com/gfm/#link-reference-definitions
- W3C — acessibilidade de imagens: https://www.w3.org/WAI/tutorials/images/

**Conclusão:** a aula demonstra como incorporar uma imagem de apresentação ao README e separar os destinos de links e imagens do conteúdo principal. Os conceitos de caminhos relativos, referências, comentários e texto alternativo são úteis em toda documentação Markdown. A organização melhora a manutenção do documento, enquanto a acessibilidade e a verificação dos destinos aumentam sua qualidade para os leitores.
