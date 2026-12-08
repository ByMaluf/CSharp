# Aula 163 — Base64, Base64URL, ASCII, bits, bytes e padding

> **Objetivo:** compreender como dados binários são representados em texto por Base64, realizar a conversão manualmente, entender o preenchimento final e relacionar essa codificação à estrutura do JWT.
>
> **Pré-requisito:** [Aula 162 — JWT, Header, Payload, Claims e HMAC-SHA256](162_JWT_Header_Payload_Claims_Base64Url_HMAC_SHA256_Assinatura_Validacao.md).
>
> **Fonte:** transcrição de 11min43s, 425 linhas, lida integralmente. O professor apresenta o alfabeto de 64 símbolos, os índices, a variante Base64URL, a divisão em grupos de seis bits, a conversão do texto Wel, a demonstração em ferramenta online e o significado do padding.
>
> **Fidelidade:** a transcrição alterna grafias das letras do exemplo. Os valores decimais 87, 101 e 108 e o resultado V2Vs confirmam a entrada Wel (W maiúsculo, e e l minúsculos). Os exemplos de conversão foram conferidos com a biblioteca padrão base64 do Python. A correção sobre ASCII de sete bits, os detalhes de padding, a expansão de tamanho e os exemplos em C# são complementos técnicos explicitamente identificados. Não há alteração no código do CashFlow nesta aula.

## 1. Por que converter dados binários em texto?

Base64 é um esquema de codificação que representa uma sequência de bytes utilizando um alfabeto de 64 símbolos.

Computadores armazenam textos, imagens, arquivos e resultados de operações criptográficas na forma de dados binários. Entretanto, alguns protocolos e formatos exigem ou favorecem uma representação textual.

Um exemplo é transportar os bytes de um arquivo dentro de uma propriedade JSON. Outro é representar os segmentos de um JWT compacto, estudado na aula anterior.

```text
Dados originais (bytes)
        |
        v
Codificação Base64
        |
        v
Representação textual
        |
        v
Decodificação Base64
        |
        v
Dados originais (bytes)
```

A transformação preserva os dados: ao decodificar corretamente, recupera-se a sequência original de bytes.

Base64 não depende do tipo de arquivo. O algoritmo recebe bytes, não precisa interpretar o conteúdo como texto, imagem ou documento.

Quando a entrada é texto, primeiro é necessário definir uma codificação de caracteres, como UTF-8, para obter os bytes. Base64 é uma segunda transformação, aplicada a esses bytes.

## 2. O alfabeto de 64 símbolos

O professor explica que o nome Base64 indica a quantidade de símbolos disponíveis.

| Categoria | Símbolos | Quantidade | Índices |
|---|---|---:|---|
| Letras maiúsculas | A–Z | 26 | 0–25 |
| Letras minúsculas | a–z | 26 | 26–51 |
| Dígitos | 0–9 | 10 | 52–61 |
| Símbolo adicional | + | 1 | 62 |
| Símbolo adicional | / | 1 | 63 |
| Total | | 64 | 0–63 |

O alfabeto é sensível à distinção entre maiúsculas e minúsculas. A e a representam índices diferentes.

```text
ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/
```

### Tabela completa de índices

| Índice | Símbolo | Índice | Símbolo | Índice | Símbolo | Índice | Símbolo |
|---:|:---:|---:|:---:|---:|:---:|---:|:---:|
| 0 | A | 16 | Q | 32 | g | 48 | w |
| 1 | B | 17 | R | 33 | h | 49 | x |
| 2 | C | 18 | S | 34 | i | 50 | y |
| 3 | D | 19 | T | 35 | j | 51 | z |
| 4 | E | 20 | U | 36 | k | 52 | 0 |
| 5 | F | 21 | V | 37 | l | 53 | 1 |
| 6 | G | 22 | W | 38 | m | 54 | 2 |
| 7 | H | 23 | X | 39 | n | 55 | 3 |
| 8 | I | 24 | Y | 40 | o | 56 | 4 |
| 9 | J | 25 | Z | 41 | p | 57 | 5 |
| 10 | K | 26 | a | 42 | q | 58 | 6 |
| 11 | L | 27 | b | 43 | r | 59 | 7 |
| 12 | M | 28 | c | 44 | s | 60 | 8 |
| 13 | N | 29 | d | 45 | t | 61 | 9 |
| 14 | O | 30 | e | 46 | u | 62 | + |
| 15 | P | 31 | f | 47 | v | 63 | / |

O sinal de igual (=) não é um dos 64 símbolos que representam valores de seis bits. Ele possui uma função especial, explicada na seção sobre padding.

## 3. Por que utilizar grupos de seis bits?

Um bit pode representar dois estados: 0 ou 1. Para n bits, existem 2 elevado a n combinações possíveis.

| Quantidade de bits | Combinações |
|---:|---:|
| 1 | 2 |
| 2 | 4 |
| 4 | 16 |
| 6 | 64 |
| 7 | 128 |
| 8 | 256 |

Seis bits são suficientes para representar todos os índices de 0 a 63 do alfabeto Base64.

O computador, entretanto, trabalha normalmente com bytes de oito bits. Para transformar bytes em símbolos Base64, o algoritmo considera os bits na ordem original e os reagrupa de seis em seis.

O menor bloco completo que é divisível por oito e por seis tem 24 bits:

```text
3 bytes × 8 bits = 24 bits

4 grupos × 6 bits = 24 bits

3 bytes de entrada -> 4 símbolos Base64
```

O algoritmo não descarta bits. Altera apenas a forma como são agrupados e representados.

## 4. ASCII, UTF-8 e bytes

O professor utiliza a tabela ASCII para encontrar os valores numéricos dos caracteres do exemplo.

**Correção técnica:** ASCII padrão define 128 valores, de 0 a 127, representáveis em sete bits. Um byte possui oito bits e 256 combinações possíveis, mas isso não significa que o ASCII padrão possua 256 caracteres.

Existem codificações de oito bits que estendem o conjunto ASCII, mas não há um único padrão universal de ASCII estendido.

UTF-8 é uma codificação Unicode de comprimento variável. Os caracteres ASCII mantêm os mesmos valores em UTF-8, o que permite utilizar os valores do exemplo em ambas as codificações.

| Caractere | Decimal | Hexadecimal | Byte em binário |
|---|---:|---|---|
| W | 87 | 57 | 01010111 |
| e | 101 | 65 | 01100101 |
| l | 108 | 6C | 01101100 |

O texto efetivamente convertido pelo professor é Wel. Se a entrada fosse WEL, os bytes seriam diferentes, assim como o resultado Base64.

Para textos com acentos e outros caracteres Unicode, o número de bytes pode ser diferente da quantidade de caracteres.

## 5. Conversão manual de Wel para Base64

### Passo 1 — Obter os bytes

```text
W           e           l
01010111    01100101    01101100
```

### Passo 2 — Concatenar os bits

```text
010101110110010101101100
```

A sequência contém 24 bits.

### Passo 3 — Dividir em grupos de seis bits

```text
010101 | 110110 | 010101 | 101100
```

Observe que os limites dos grupos Base64 não coincidem necessariamente com os limites dos bytes originais.

### Passo 4 — Converter cada grupo em decimal

O valor de um grupo binário de seis bits é calculado utilizando os pesos 32, 16, 8, 4, 2 e 1.

| Grupo | Cálculo | Índice |
|---|---|---:|
| 010101 | 16 + 4 + 1 | 21 |
| 110110 | 32 + 16 + 4 + 2 | 54 |
| 010101 | 16 + 4 + 1 | 21 |
| 101100 | 32 + 8 + 4 | 44 |

### Passo 5 — Consultar o alfabeto

| Bits | Índice | Símbolo |
|---|---:|---|
| 010101 | 21 | V |
| 110110 | 54 | 2 |
| 010101 | 21 | V |
| 101100 | 44 | s |

Resultado:

```text
Wel -> V2Vs
```

O professor confirma esse resultado em uma ferramenta de codificação Base64. A conversão também foi verificada independentemente com Python nesta documentação.

### Visão consolidada

```text
Entrada:     W        e        l
Bytes:       01010111 01100101 01101100

Reagrupar:   010101  110110  010101  101100
Índices:         21      54      21      44
Base64:           V       2       V       s

Saída: V2Vs
```

## 6. Decodificação: recuperar os bytes

O professor destaca que a transformação é facilmente reversível.

Para decodificar V2Vs, realiza-se o caminho inverso:

1. Localizar o índice de cada símbolo no alfabeto.
2. Representar cada índice utilizando seis bits.
3. Concatenar esses grupos.
4. Dividir novamente em bytes de oito bits.
5. Interpretar os bytes conforme o formato original.

```text
V       2       V       s
21      54      21      44
010101  110110  010101  101100

01010111  01100101  01101100
87        101       108
W         e         l
```

O resultado da decodificação é uma sequência de bytes. Convertê-la para texto só é apropriado se os bytes representarem texto em uma codificação conhecida. Se a origem era uma imagem, o resultado são os bytes da imagem.

## 7. Padding: por que aparecem sinais de igual?

O professor explica que, quando não há bits suficientes para completar um grupo de seis, são acrescentados zeros ao final. Os sinais de igual indicam o preenchimento da representação.

**Precisão técnica:** há duas etapas distintas:

- Acrescentar bits zero ao último grupo incompleto para obter um índice de seis bits.
- Acrescentar um ou dois caracteres =, quando o formato exige padding, para completar o último bloco de quatro símbolos.

O = não representa um grupo de seis bits com valor zero. O símbolo que representa o índice zero é A.

### Caso A — Entrada de um byte: W

```text
Byte:        01010111
Grupos:      010101 | 11
Completar:   010101 | 110000
Índices:     21       48
Símbolos:    V        w
Com padding: Vw==
```

O último grupo recebeu quatro bits zero. Dois sinais de igual completam o bloco textual.

### Caso B — Entrada de dois bytes: We

```text
Bytes:       01010111 01100101
Grupos:      010101 | 110110 | 0101
Completar:   010101 | 110110 | 010100
Índices:     21       54       20
Símbolos:    V        2        U
Com padding: V2U=
```

O último grupo recebeu dois bits zero. Um sinal de igual completa o bloco textual.

### Caso C — Entrada de três bytes: Wel

```text
24 bits -> quatro grupos completos -> V2Vs
```

Não há necessidade de padding.

| Bytes restantes no último bloco | Bits zero acrescentados | Símbolos de dados | Padding |
|---:|---:|---:|---|
| 0 | 0 | 4, se houver bloco completo | Nenhum |
| 1 | 4 | 2 | == |
| 2 | 2 | 3 | = |

Os bits adicionados não pertencem aos dados originais e são descartados na decodificação apropriada.

### É possível remover o padding?

A ferramenta utilizada pelo professor aceita representações sem os sinais de igual em determinados casos. Isso não significa que todos os decodificadores aceitem o mesmo formato.

No Base64 tradicional, a regra geral é incluir padding quando necessário, salvo quando a especificação do protocolo permitir sua omissão. Alguns decodificadores são tolerantes; outros exigem uma representação completa.

Por exemplo, Convert.FromBase64String do .NET não aceita indiscriminadamente strings sem padding quando ele é necessário.

No JWT compacto, a ausência de padding é expressamente prevista. Portanto, conhecer o protocolo é mais importante que simplesmente remover os sinais de igual.

## 8. Base64URL: variante apropriada para URLs

O professor explica que os símbolos + e / podem apresentar problemas quando utilizados em determinados componentes de URLs.

A barra pode separar segmentos de caminho. O sinal de mais pode ser interpretado como espaço em codificações de formulários e parâmetros processados segundo essas convenções.

Base64URL substitui os dois últimos símbolos do alfabeto:

| Índice | Base64 | Base64URL |
|---:|---|---|
| 62 | + | - |
| 63 | / | _ |

Os outros 62 símbolos permanecem iguais.

Exemplo complementar, utilizando dois bytes arbitrários (FB FF em hexadecimal):

```text
Bytes:      11111011 11111111
Base64:     +/8=
Base64URL:  -_8=
Sem padding, quando permitido: -_8
```

O resultado foi conferido com a biblioteca padrão do Python.

Base64URL não é a mesma coisa que percent-encoding de URLs, que representa certos caracteres por sequências como %2F. É uma variante de alfabeto para codificação binária em texto.

O padding pode existir em uma representação Base64URL genérica, dependendo do protocolo. No JWS compacto utilizado pelos JWTs assinados, ele é omitido.

## 9. Tamanho da representação

O professor alerta que uma imagem codificada produzirá uma string grande.

**Aprofundamento:** Base64 tradicional com padding gera quatro caracteres para cada bloco de até três bytes.

Para n bytes de entrada, o comprimento da saída é:

```text
4 × teto(n / 3)
```

| Entrada | Saída Base64 com padding |
|---:|---:|
| 1 byte | 4 caracteres |
| 2 bytes | 4 caracteres |
| 3 bytes | 4 caracteres |
| 6 bytes | 8 caracteres |
| 300 bytes | 400 caracteres |
| 1.024 bytes | 1.368 caracteres |

Para entradas grandes, o aumento da representação textual é aproximadamente 33,3% quando cada caractere Base64 ocupa um byte, como em ASCII ou UTF-8.

Isso não é compressão. Uma string .NET pode ocupar mais memória que essa representação serializada, pois utiliza unidades UTF-16 e possui custos adicionais de armazenamento.

Para arquivos grandes, considerar transferência binária, streams ou multipart/form-data, conforme os requisitos do sistema. Base64 é útil quando o formato de transporte precisa ser textual, não como substituto universal de arquivos binários.

## 10. Utilizando Base64 em C#

**Complemento prático:** o professor demonstra a conversão em uma ferramenta online, mas não implementa os exemplos a seguir no Visual Studio.

### Codificar e decodificar texto UTF-8

```csharp
using System;
using System.Text;

string input = "Wel";

byte[] originalBytes = Encoding.UTF8.GetBytes(input);

string encoded = Convert.ToBase64String(originalBytes);

byte[] decodedBytes = Convert.FromBase64String(encoded);

string decoded = Encoding.UTF8.GetString(decodedBytes);

Console.WriteLine(encoded); // V2Vs
Console.WriteLine(decoded); // Wel
```

Responsabilidades:

| Método | Operação |
|---|---|
| Encoding.UTF8.GetBytes | Converter texto em bytes UTF-8 |
| Convert.ToBase64String | Codificar bytes em Base64 |
| Convert.FromBase64String | Decodificar Base64 para bytes |
| Encoding.UTF8.GetString | Interpretar bytes como texto UTF-8 |

Não utilizar Encoding.ASCII para textos arbitrários contendo Unicode: caracteres fora do conjunto ASCII podem ser substituídos e causar perda de informação.

### Codificar bytes de um arquivo

```csharp
using System;
using System.IO;

byte[] fileBytes = File.ReadAllBytes("imagem.png");
string encoded = Convert.ToBase64String(fileBytes);

byte[] decoded = Convert.FromBase64String(encoded);
File.WriteAllBytes("imagem-restaurada.png", decoded);
```

Esse exemplo exige um arquivo real no diretório apropriado e permissão de leitura e escrita. Não foi executado nesta documentação.

### Base64URL sem padding

Para compreender a transformação utilizada no JWT:

```csharp
static string EncodeBase64Url(byte[] bytes)
{
    return Convert.ToBase64String(bytes)
        .TrimEnd('=')
        .Replace('+', '-')
        .Replace('/', '_');
}
```

Exemplo educacional de decodificação correspondente, considerando entradas Base64URL sem padding:

```csharp
static byte[] DecodeBase64Url(string encoded)
{
    // Validar o alfabeto do formato esperado.
    foreach (char c in encoded)
    {
        bool valid =
            (c >= 'A' && c <= 'Z') ||
            (c >= 'a' && c <= 'z') ||
            (c >= '0' && c <= '9') ||
            c == '-' || c == '_';

        if (!valid)
            throw new FormatException("Base64URL inválido.");
    }

    string standard = encoded
        .Replace('-', '+')
        .Replace('_', '/');

    standard = (standard.Length % 4) switch
    {
        0 => standard,
        2 => standard + "==",
        3 => standard + "=",
        _ => throw new FormatException("Comprimento inválido.")
    };

    return Convert.FromBase64String(standard);
}
```

Um comprimento com resto 1 na divisão por quatro não corresponde a uma sequência Base64URL sem padding válida. O exemplo não pretende impor todos os requisitos de canonicalização de um protocolo de segurança.

Em aplicações reais, utilizar as APIs de codificação e bibliotecas de tokens adequadas à versão do .NET. Os fragmentos C# são didáticos e não foram compilados independentemente.

## 11. Relação com JWT

A aula anterior apresentou Header, Payload e Signature de um JWT compacto protegido por JWS.

Agora é possível entender por que esses segmentos aparecem como strings:

```text
Header JSON -> UTF-8 -> Base64URL sem padding
Payload JSON -> UTF-8 -> Base64URL sem padding
MAC ou assinatura (bytes) -> Base64URL sem padding
```

Os três segmentos são unidos por pontos.

Base64URL facilita a representação textual dos bytes, mas não protege os dados contra leitura ou adulteração.

A integridade e a autenticidade são verificadas pela operação criptográfica do JWS, como HMAC-SHA256 quando o algoritmo escolhido é HS256.

A decodificação de um token não comprova sua autenticidade, validade temporal ou autorização. Não confundir leitura do payload com autenticação.

## 12. Base64 não é criptografia

O professor enfatiza esse ponto duas vezes durante a aula.

| Técnica | Finalidade | Recuperação dos dados |
|---|---|---|
| Base64 | Representação textual de bytes | Decodificação sem chave secreta |
| Criptografia reversível | Confidencialidade | Descriptografia com os recursos criptográficos necessários |
| Hashing | Derivação de digest | Não possui operação inversa de recuperação |
| BCrypt | Hash de senhas com salt e custo | Verificação da senha, não recuperação |
| HMAC | Autenticação de mensagens com chave | Verificação de integridade e autenticidade |

Uma senha convertida para Base64 permanece recuperável por qualquer pessoa que tenha a representação. Não utilizar Base64 para armazenamento seguro de senhas ou proteção de segredos.

O professor utiliza os sites base64encode.org e base64decode.org para exemplificar a transformação. Para estudos, utilizar dados fictícios; evitar enviar credenciais, tokens reais e arquivos privados a ferramentas de terceiros.

## 13. Exercícios de fixação

1. Explique por que seis bits representam exatamente 64 combinações.
2. Reproduza a conversão de Wel em V2Vs sem utilizar uma biblioteca.
3. Faça a decodificação de V2Vs manualmente.
4. Explique a diferença entre um índice Base64 e um valor ASCII.
5. Calcule o resultado de codificar W e We, incluindo padding.
6. Explique por que o sinal = não faz parte do alfabeto de 64 valores.
7. Compare Base64 e Base64URL, indicando o papel do padding no JWT.
8. Calcule o comprimento Base64 com padding de uma entrada de 1.000 bytes.
9. Implemente a ida e volta de um texto Unicode em C# utilizando UTF-8.
10. Explique por que uma aplicação não deve salvar senhas codificadas em Base64.

### Respostas orientadoras

- Seis bits oferecem 2 elevado a 6 combinações, de 0 a 63.
- Wel produz os grupos 010101, 110110, 010101 e 101100, mapeados para V2Vs.
- W produz Vw==; We produz V2U=.
- ASCII representa caracteres por números; o alfabeto Base64 representa grupos de seis bits por símbolos.
- O sinal de igual indica preenchimento do último bloco textual; não possui índice de dados.
- Base64URL troca + por - e / por _. O JWS compacto omite padding.
- 1.000 bytes produzem 1.336 caracteres com padding.
- Base64 não oferece confidencialidade nem proteção criptográfica.

## 14. Resultado da aula e referências

A aula conclui a fundamentação necessária para entender a codificação empregada nos tokens. Não implementa autenticação, geração de JWT ou alterações no CashFlow.

Os exemplos Wel, W, We, WEL e os bytes FB FF foram conferidos com a biblioteca base64 do Python. O código complementar C# não foi executado.

Referências oficiais sugeridas para aprofundamento:

- [RFC 4648 — Base-N Encodings](https://www.rfc-editor.org/rfc/rfc4648), seções 3, 4 e 5: padding, Base64 e Base64URL.
- [RFC 7515 — JSON Web Signature](https://www.rfc-editor.org/rfc/rfc7515), seção 2 e apêndice C: Base64URL sem padding em JWS.
- [Convert.ToBase64String — Microsoft Learn](https://learn.microsoft.com/dotnet/api/system.convert.tobase64string).
- [Convert.FromBase64String — Microsoft Learn](https://learn.microsoft.com/dotnet/api/system.convert.frombase64string).
- [Encoding.UTF8 — Microsoft Learn](https://learn.microsoft.com/dotnet/api/system.text.encoding.utf8).

**Conclusão:** Base64 transforma bytes em texto mediante o reagrupamento de bits em unidades de seis e a consulta a um alfabeto de 64 símbolos. A operação é reversível, aumenta o tamanho da representação e não protege informações secretas. Base64URL adapta o alfabeto para contextos de URLs e, no JWT compacto, utiliza representação sem padding.
