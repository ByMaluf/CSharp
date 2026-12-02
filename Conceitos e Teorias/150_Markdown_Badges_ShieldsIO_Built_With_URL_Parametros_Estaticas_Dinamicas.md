# Aula 150 — Markdown: Badges, Shields.io, URLs parametrizadas e seção Built With

> **Objetivo:** compreender como distintivos visuais são gerados e incorporados à documentação, distinguindo badges estáticas e dinâmicas. Aprender a personalizar URLs, utilizar referências Markdown e diagnosticar problemas de renderização.
>
> **Pré-requisito:** [Aula 149 — Imagens, caminhos relativos e Reference Links](149_Markdown_Imagens_Hero_Image_Caminhos_Relativos_Reference_Links_Comentarios.md).
>
> **Fonte:** transcrição de 10min29s, lida integralmente. O professor apresenta badges do Entity Framework, demonstra o gerador Shields.io, personaliza estilo, logotipo e cores, utiliza um catálogo de badges prontas, cria a seção Built With e publica o README.
>
> **Fidelidade:** as versões 8.0.4 e 9.0.0 preview do Entity Framework são exemplos históricos da gravação, não versões atuais verificadas. O nome do catálogo de badges prontas, as URLs completas copiadas e todos os primeiros itens da lista final não são identificados inequivocamente. Windows, Visual Studio, MySQL e Swagger são mencionados explicitamente. Os exemplos abaixo são reconstruções didáticas. A falha no Preview web é observada pelo professor, que a atribui a um bug; não há identificação da issue nem comprovação da causa ou do estado atual. A sintaxe de Shields.io foi conferida na documentação oficial; complementos são identificados.

## 1. O que é uma badge?

Badge significa distintivo ou selo. Em um README, normalmente é uma pequena imagem que comunica informação de forma compacta.

Exemplos de informações:

- Tecnologia ou linguagem utilizada.
- Versão publicada de uma biblioteca.
- Número de downloads.
- Estado da compilação e dos testes.
- Indicadores de qualidade ou licença.

Na aula, o professor abre o repositório do Entity Framework e apresenta badges de versão estável, versão preview e downloads do NuGet.

NuGet é o ecossistema de distribuição de pacotes utilizado pelo .NET. Uma biblioteca publicada pode disponibilizar metadados que serviços de badges consultam.

A indicação de 8.0.4 e 9.0.0 preview pertence ao momento da gravação. Não deve ser interpretada como recomendação de instalação atual.

Uma badge complementa a documentação, mas não substitui a descrição das funcionalidades nem comprova automaticamente a qualidade do projeto.

## 2. Como a badge funciona?

O professor explica que o Markdown recebe uma URL e utiliza a sintaxe de imagem apresentada na aula 149.

```markdown
![Descrição do indicador](URL-DA-BADGE)
```

O ponto de exclamação identifica a construção como imagem. O destino deve fornecer um recurso de imagem compatível com o renderizador.

O serviço Shields.io pode gerar a imagem a partir das informações presentes na URL. Frequentemente o resultado é SVG (Scalable Vector Graphics), um formato de imagem vetorial.

```text
README.md
    |
    v
Interpretador Markdown
    |
    v
Elemento de imagem / URL
    |
    v
Serviço gerador de badge
    |
    v
Imagem exibida no documento
```

**Complemento:** conceitualmente o renderizador produz uma referência à imagem. O navegador ou a infraestrutura da plataforma obtém esse recurso, eventualmente por meio de proxy e cache. Não é o Markdown que consulta o NuGet, mede cobertura ou desenha a badge por conta própria.

## 3. Badges estáticas e dinâmicas

| Característica | Estática | Dinâmica |
|---|---|---|
| Origem do texto | Valor definido pelo autor | Dados de uma integração ou fonte consultada |
| Exemplo | Tecnologia: .NET | Versão publicada de um pacote |
| Atualização | Alterar a configuração quando necessário | O serviço consulta ou recebe informações atualizadas |
| Dependências | Disponibilidade do gerador | Gerador e fonte de dados |

O professor menciona que serviços podem fornecer URLs que refletem versões, downloads e métricas de qualidade. A aula, entretanto, implementa somente badges estáticas.

Uma badge estática também pode ser gerada por uma URL: estática diz respeito ao conteúdo informado manualmente, não necessariamente à existência de um arquivo PNG fixo.

### Exemplo de badge dinâmica — complemento

```markdown
![Versão do pacote](https://img.shields.io/nuget/v/NOME-DO-PACOTE)
```

NOME-DO-PACOTE é um marcador fictício que deve ser substituído por um identificador publicado. Esse exemplo não representa um pacote do CashFlow nem uma integração implementada nesta aula.

Os serviços podem utilizar cache e atualizar as informações em intervalos. Não há garantia de atualização instantânea a cada visita. Uma falha de API, limitação de requisições ou indisponibilidade pode afetar o indicador.

Uma badge de qualidade também depende de dados efetivamente produzidos por ferramentas de análise. Exibir uma imagem com a palavra "passing" não cria nem executa testes.

## 4. Criar uma badge estática com Shields.io

O professor acessa https://shields.io/, utiliza Get Started e experimenta gerar uma badge com um nome e cor preta. Abre a URL em outra aba e observa que ela devolve a imagem.

A sintaxe geral do endpoint estático aceita texto e cor, com possibilidade de acrescentar um rótulo separado.

```text
https://img.shields.io/badge/Texto-black
https://img.shields.io/badge/Tecnologia-.NET-blue
```

Esses endereços são exemplos didáticos, não transcrições das URLs copiadas pelo professor.

No segundo caso, a parte Tecnologia representa o rótulo, .NET representa a mensagem e blue representa a cor da região principal.

```markdown
![Tecnologia .NET](https://img.shields.io/badge/Tecnologia-.NET-blue)
```

Uma URL que identifica uma imagem pode ser incorporada ao README da mesma forma que as imagens da aula 149.

**Complemento:** quando há caracteres especiais, espaços ou hífens no conteúdo, é preciso seguir as regras de codificação e escape do serviço. No Shields.io, espaços podem ser representados por %20 ou um sublinhado simples; hífens literais podem ser escapados com dois hífens. Consultar o gerador evita montar endereços incorretos.

## 5. URL, path e query string

A demonstração permite compreender um conceito útil para desenvolvimento web: parâmetros de URL.

```text
https://img.shields.io/badge/MySQL-blue?style=for-the-badge&logo=mysql&logoColor=white
```

| Parte | Exemplo | Função |
|---|---|---|
| Esquema | https | Indica o protocolo utilizado |
| Host | img.shields.io | Identifica o serviço |
| Path | /badge/MySQL-blue | Seleciona a operação e seu conteúdo |
| Query string | style=for-the-badge&logo=mysql&logoColor=white | Transmite opções adicionais |

O caractere ? inicia a query string. O caractere & separa seus parâmetros, e = associa uma chave a um valor.

A URL contém instruções interpretadas pelo serviço que gera a imagem. O Markdown apenas referencia o resultado.

Essa lógica tem relação com os endpoints estudados no ASP.NET Core: por exemplo, um parâmetro month recebido por query string também transmite uma informação pela URL. A finalidade específica e o tratamento de cada parâmetro são definidos pelo servidor.

## 6. Estilos, logotipos e cores

O professor experimenta as opções de estilo oferecidas pelo gerador:

| Estilo | Característica geral |
|---|---|
| flat | Estilo padrão das badges estáticas demonstradas |
| flat-square | Aparência com cantos retos |
| plastic | Aparência com efeito de relevo |
| social | Estilo associado a indicadores sociais |
| for-the-badge | Formato maior e mais destacado, preferido pelo professor |

Exemplos:

```markdown
![Flat](https://img.shields.io/badge/Demo-blue?style=flat)
![Flat square](https://img.shields.io/badge/Demo-blue?style=flat-square)
![For the badge](https://img.shields.io/badge/Demo-blue?style=for-the-badge)
```

Alterar o parâmetro style muda a apresentação da imagem. Não altera a tecnologia utilizada no software.

O professor experimenta logotipos do LinkedIn, Instagram e Twitter, modifica a cor do logotipo para branco e comenta a personalização de tamanho.

| Parâmetro | Finalidade |
|---|---|
| style | Escolher o formato visual |
| logo | Identificar um logotipo suportado |
| logoColor | Personalizar a cor do logotipo |
| logoSize | Ajustar o comportamento de tamanho em opções suportadas |
| color | Definir ou sobrescrever a cor da parte principal |
| labelColor | Personalizar a cor da região de rótulo |

O suporte varia conforme o tipo de badge e o logotipo. A documentação de Shields.io indica identificadores de ícones do catálogo Simple Icons e possibilidades de logotipos personalizados. Não se deve presumir que qualquer nome de marca será reconhecido indefinidamente.

As cores podem ser especificadas por nomes, valores hexadecimais e formatos compatíveis, conforme documentado pelo serviço.

Exemplo de cor hexadecimal sem cerquilha:

```markdown
![.NET](https://img.shields.io/badge/.NET-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
```

As URLs dos exemplos seguem a sintaxe documentada, mas não foram renderizadas ou testadas individualmente nesta produção do material.

## 7. Utilizar badges prontas

O professor apresenta outro site com um catálogo pesquisável de badges, incluindo opções para Windows e Ubuntu. Demonstra selecionar um estilo, copiar a marcação Markdown e colá-la no README.

O nome desse catálogo não aparece na transcrição, portanto não é possível identificá-lo com segurança.

A vantagem dos catálogos é aproveitar configurações de cores, nomes e logotipos já preparadas.

Mesmo utilizando um exemplo pronto, verificar:

- Se a tecnologia realmente faz parte do projeto.
- Se o endereço e o formato são válidos.
- Se o texto alternativo comunica a informação.
- Se a versão exibida permanece correta.
- Se o conjunto de estilos está consistente.

O professor modifica o estilo da badge copiada para for-the-badge, demonstrando que a URL pode ser ajustada manualmente.

## 8. Seção Built With e referências reutilizáveis

Built With significa "Construído com". O professor cria essa seção para mostrar as tecnologias utilizadas no projeto.

A aula anterior ensinou a centralizar URLs por referências Markdown. O professor reaproveita esse conhecimento para organizar as badges.

```markdown
## Built With

![Windows][windows-badge]
![Visual Studio][visual-studio-badge]
![MySQL][mysql-badge]
![Swagger][swagger-badge]

<!-- Badges -->
[windows-badge]: https://img.shields.io/badge/Windows-0078D6?style=for-the-badge
[visual-studio-badge]: https://img.shields.io/badge/Visual%20Studio-5C2D91?style=for-the-badge
[mysql-badge]: https://img.shields.io/badge/MySQL-4479A1?style=for-the-badge&logo=mysql&logoColor=white
[swagger-badge]: https://img.shields.io/badge/Swagger-85EA2D?style=for-the-badge&logo=swagger&logoColor=black
```

O exemplo representa os quatro nomes confirmados na narração. Não reproduz necessariamente toda a lista final nem suas cores e logotipos originais.

O professor utiliza referências abreviadas para imagens, como:

```markdown
![mysql-badge]

[mysql-badge]: https://img.shields.io/badge/MySQL-blue?style=for-the-badge
```

Na forma abreviada, o identificador também serve como descrição da imagem. A forma completa permite separar a descrição legível do identificador técnico.

### Complemento: badge clicável

Uma imagem pode ser colocada dentro de um hyperlink:

```markdown
[![MySQL][mysql-badge]](https://www.mysql.com/)

[mysql-badge]: https://img.shields.io/badge/MySQL-blue
```

Assim, clicar na imagem conduz à página definida no link externo. Isso não foi implementado na gravação.

## 9. Problema no Preview do VS Code Web

Ao inserir a badge copiada, o professor observa que a imagem não carrega no Preview de github.dev. O texto entre colchetes aparece no lugar da imagem.

Para comparar, copia o conteúdo para o VS Code instalado na máquina e abre o Preview com Ctrl + Shift + V. Nesse ambiente, a badge aparece.

Após ajustar os estilos e referências, copia o README de volta para o editor web, realiza Commit and Push e confirma que as badges aparecem na página do GitHub.

| Ambiente | Resultado observado na aula |
|---|---|
| Preview de github.dev | Badge não exibida |
| Preview do VS Code desktop | Badge exibida |
| README publicado no GitHub | Badge exibida |

O professor atribui a diferença a um bug da versão web no momento da gravação. A transcrição não comprova a causa técnica, não informa a versão exata nem permite concluir que o problema ainda exista.

### Diagnóstico geral — complemento

Se uma imagem não aparece em Markdown, verificar:

1. A sintaxe de imagem e as definições de referência.
2. A URL diretamente em um navegador.
3. A disponibilidade e o formato do recurso.
4. O comportamento em outro renderizador.
5. Eventuais restrições de rede, proxy, cache ou políticas de segurança.

Se a imagem aparece em um ambiente mas não em outro, isso é evidência de diferença entre ambientes. Não identifica sozinho a causa exata.

O texto alternativo visível quando a imagem falha ajuda a compreender qual informação deveria estar ali.

## 10. Aplicação além do CashFlow

Badges podem ser úteis em READMEs, páginas de documentação, bibliotecas e portfólios.

Uma boa seção Built With utiliza distintivos para sintetizar a stack tecnológica, sem substituir descrições técnicas mais completas.

Para um projeto real, pode ser mais apropriado separar:

- Tecnologias utilizadas.
- Estado de CI e testes.
- Versões publicadas.
- Licença.

Não confundir indicação de tecnologia com indicador medido. Uma badge estática de cobertura de testes, por exemplo, não demonstra cobertura real. Um indicador dinâmico também precisa corresponder ao repositório, branch e fonte corretos.

Evitar incluir segredos em URLs de badges. Endereços incorporados à documentação podem ser vistos no arquivo-fonte e solicitados por serviços externos.

## 11. Exercícios de fixação

1. Crie uma badge estática com texto próprio e altere a cor.
2. Mude o estilo de flat para for-the-badge e identifique qual parâmetro foi alterado.
3. Acrescente um logotipo suportado e customize sua cor.
4. Transforme uma imagem inline em referência e centralize a definição no final do documento.
5. Compare uma badge estática de versão com uma integração dinâmica de versão. Explique a origem do dado.
6. Escolha três tecnologias realmente utilizadas em um projeto e organize uma seção Built With.

**Perguntas de revisão:** o que é uma badge? Qual a função do ! na sintaxe Markdown? Qual a diferença entre path e query string? O que distingue badge estática de dinâmica? Alterar style muda o software? O que foi observado no Preview web? Uma badge estática comprova qualidade de código?

**Respostas centrais:** uma badge é uma imagem informativa compacta; ! identifica uma imagem; path identifica o recurso ou operação, query string transmite opções; conteúdo estático é configurado pelo autor, conteúdo dinâmico depende de uma fonte de dados; style altera a apresentação; a falha de Preview web não impediu a publicação; uma imagem não comprova testes nem qualidade.

## 12. Resumo e referências

```text
Badges no README
    ├── Estáticas: informações definidas
    ├── Dinâmicas: integração com dados
    ├── Shields.io
    │   ├── Texto e cor no path
    │   └── Query string: style, logo, logoColor
    ├── Markdown: ![descrição][referência]
    ├── Built With
    └── Preview + Commit and Push
```

**Referências oficiais consultadas para conferir a sintaxe do serviço:**

- Shields.io — Static Badges: https://shields.io/docs/static-badges
- Shields.io — parâmetros do gerador: https://shields.io/badges/
- Shields.io — Logos: https://shields.io/docs/logos

**Conclusão:** a aula demonstra como criar e incorporar distintivos visuais ao README usando imagens geradas por URLs parametrizadas. Além da apresentação de projetos, o conteúdo ajuda a compreender o funcionamento de serviços web, parâmetros HTTP, referências de imagens e a diferença entre informações estáticas e dinâmicas. O professor valida o README publicado; as integrações dinâmicas são apresentadas conceitualmente, não implementadas nesta gravação.
