# Como traduzir uma campanha personalizada

[English](custom_campaign_localization.md) · **Português (Brasil)** · [Início](../README.pt-BR.md)

No Claudius, você pode traduzir os textos da campanha, as mensagens das missões e os nomes das cidades no mapa do Império. Também pode escolher as vozes e a música separadamente. O jogo preserva os arquivos originais da campanha e dos cenários.

## Criar uma tradução no Windows

1. Abra **Claudius.exe**. Se o gerenciador estiver em inglês, escolha **Português (Brasil)** no canto superior direito.
2. Clique em **Adicionar campanha** e selecione o `Settings.xml` da campanha ou o arquivo `.campaign`. Se recebeu a campanha em um ZIP comum, extraia esse ZIP primeiro.
3. Selecione a campanha e clique em **Nova tradução**. Em **Idioma**, informe `pt-BR` para português do Brasil ou `fr` para francês. Se já tiver uma tradução em XML, use **Importar textos XML** e abra o `campaign.xml` da tradução.
4. Escolha uma linha. Leia o **Original** à esquerda e escreva a **Tradução** à direita. Preserve códigos de formatação como `@L`, `@H` e `@G[…]`. O jogo usa o original nos campos que você deixar em branco. Use **Só pendências** para filtrar a lista ou **Próximo pendente** para ir ao próximo campo vazio.
5. Clique em **Salvar e instalar** para testar algumas linhas no jogo. **Salvar ZIP** gera um pacote que você pode compartilhar. Inclua apenas arquivos WAV que tenha permissão para distribuir.
6. Para retomar o trabalho, selecione a mesma campanha e clique em **Continuar um ZIP**. Ao compartilhar a tradução, informe o nome e a versão da campanha. Se o autor mudar os textos de origem, um pacote anterior pode ficar incompatível.

![Editor em português com um exemplo de tradução de Reconquered para o francês](claudius-editor.pt-BR.png)

## Instalar, atualizar ou remover um pacote

Em **Instalar ou atualizar ZIP**, abra o ZIP da tradução diretamente, sem descompactar. Escolha **Texto**, **Voz** e **Música** e clique em **Aplicar idiomas**. Por exemplo, você pode ler em francês, ouvir as vozes em português e manter a música original. Essas escolhas valem só para a campanha selecionada.

Para remover um pacote, selecione o idioma em **Texto**, clique em **Remover pacote** e confirme. A remoção inclui as vozes e as músicas desse pacote.

Clique em **Abrir perfil** para ver a pasta em uso. O caminho padrão é `%LOCALAPPDATA%\Claudius\Profile`. Dentro do perfil, o gerenciador guarda as traduções ativas em `config/packs/<campaign>/localization` e as versões anteriores em `config/packs/<campaign>/history`. Substitua `<campaign>` pelo nome da campanha.

## Estrutura dos arquivos

O gerenciador gera os arquivos XML ao instalar a tradução. As seções a seguir servem para quem quer preparar ou conferir esses arquivos à mão.

O jogo aceita campanhas em pastas e em arquivos `.campaign`. Os cenários podem estar no formato editável `.mapx` ou no formato `.svx`. Para o cenário `RC01 Ostia.mapx` com a pasta de idioma `pt-br` selecionada, o jogo procura primeiro o arquivo de mensagens neste caminho.

```text
localization/pt-br/messages/RC01 Ostia.xml
```

Se a região tiver duas letras, o jogo também tenta a grafia com a região em maiúsculas, conforme o padrão BCP 47.

```text
localization/pt-BR/messages/RC01 Ostia.xml
```

O arquivo opcional [`localization/locales.xml`](examples/custom_campaign_locales.xml) permite associar nomes de pastas usados por diferentes distribuições do jogo ao mesmo idioma. Também permite definir uma variante regional quando o jogador usa o idioma padrão do jogo, sem selecionar uma pasta de idioma.

```xml
<?xml version="1.0" encoding="UTF-8"?>
<locales version="1">
    <locale id="pt-BR" aliases="pt-br|pt_BR|portuguese" default-for="pt"/>
</locales>
```

O Caesar III identifica o português como `pt`, sem distinguir a variante brasileira da europeia. No exemplo, `default-for="pt"` faz o jogo usar `pt-BR` quando detecta o português como idioma padrão. Sem esse arquivo, o jogo tenta `localization/pt/`. Uma escolha explícita como `pt-PT` tem prioridade sobre `default-for`.

## Mensagens do cenário

No [XML de mensagens](examples/custom_campaign_localization.xml), copie o `uid` da mensagem original. Traduza apenas os campos `title`, `subtitle` e `text`.

```xml
<?xml version="1.0" encoding="UTF-8"?>
<localization version="1" language="pt-BR">
    <message uid="Drought">
        <title>Rei solicita trigo</title>
        <subtitle>Seca no Vale do Tibre</subtitle>
        <text>Governador, as colheitas fracassaram...</text>
    </message>
</localization>
```

O atributo `language` é informativo. A pasta de idioma e o caminho do arquivo determinam qual tradução o jogo carrega. As mídias, a música de fundo, os eventos, os gatilhos e os demais dados continuam no cenário original.

| Situação | Comportamento do jogo |
| --- | --- |
| Campo ausente ou vazio | Usa o texto original só nesse campo. |
| `uid` desconhecido | Ignora a mensagem e registra a ocorrência no log. |
| XML malformado, versão incompatível, `uid` ausente ou repetido | Descarta todo o arquivo de tradução de mensagens e usa as mensagens originais. |

O jogo mantém a tradução separada na memória. Os jogos salvos e as mensagens que o editor exporta mantêm os dados originais.

## Nomes e descrições de campanhas e missões

O arquivo opcional `localization/<locale>/campaign.xml` reúne o nome e a descrição da campanha, os títulos das missões e os nomes e descrições dos cenários. Substitua `<locale>` pelo código do idioma. O jogo procura o idioma da mesma forma que nas mensagens e pode carregar este arquivo mesmo sem uma tradução das mensagens.

Este [exemplo em francês](examples/custom_campaign_metadata_localization.xml) usa a chave `Mission01` para identificar o cenário.

```xml
<?xml version="1.0" encoding="UTF-8"?>
<campaign_localization version="1" language="fr">
    <name>Campagne de démonstration</name>
    <description>Description de la campagne.</description>
    <mission first-scenario="Mission01">
        <title>Première mission</title>
    </mission>
    <scenario file="Mission01">
        <name>Premier scénario</name>
        <description>Description du scénario.</description>
    </scenario>
</campaign_localization>
```

Salve o XML em UTF-8. O jogo converte os textos para a codificação em uso. A fonte precisa conter os caracteres da tradução. Aqui também, a pasta define o idioma e o atributo `language` é informativo.

- Em `file`, use o nome original do arquivo do cenário, sem a pasta nem a última extensão. Respeite maiúsculas e minúsculas. Tanto `Mission01.mapx` quanto `Mission01.svx` usam a chave `Mission01`.
- Em `first-scenario`, indique o primeiro cenário da missão. Você pode reordenar as missões sem perder as traduções. Se renomear um cenário ou mudar o primeiro cenário de uma missão, atualize o XML.
- Campos ausentes ou vazios mantêm o texto original. O jogo ignora chaves desconhecidas e as registra no log.
- Se dois cenários tiverem a mesma chave, a associação fica ambígua. Nesse caso, ou se houver chaves ou campos repetidos, estrutura inválida ou versão incompatível, o jogo descarta a tradução de `campaign.xml`. A campanha e o arquivo de mensagens continuam disponíveis.

As telas da campanha e das missões mostram os textos traduzidos. Títulos que excedem o espaço disponível terminam em reticências. As descrições mantêm a disposição original. Nomes de arquivos, caminhos dos cenários, autores, cargos, progresso, nomes de jogos salvos e dados gravados permanecem inalterados.

Ao abrir a tela de seleção de campanhas, o jogo lê os nomes traduzidos da lista à esquerda e os guarda na memória da tela. Isso preserva a seleção e o progresso de cada campanha. A exibição da lista e das dicas dispensa novas leituras de arquivos. Se a tradução faltar ou for inválida, aparece o nome original da pasta ou do pacote. É esse nome que o jogo usa para abrir a campanha.

O jogo recarrega esses textos ao restaurar a campanha ou concluir uma troca de idioma. Ele os oculta durante a suspensão da campanha e libera a memória ao encerrá-la. O código da interface deve obter os ponteiros dos textos novamente após cada recarga. O editor mantém os dados originais.

[Testes de tradução de campanhas](../tests/campaign_localization/README.md)

## O que cada arquivo traduz

Os arquivos de mensagens e de campanha tratam apenas de texto. As vozes, a música e os nomes das cidades usam arquivos próprios. A exibição dos caracteres depende das fontes do jogo. Campanhas sem traduções continuam funcionando como antes.

## Vozes e música de fundo

Use um arquivo separado para associar áudios às mensagens. Assim, versões que só aceitam tradução de texto continuam lendo as mensagens. Para `RC01 Ostia.mapx` em `pt-BR`, salve o [XML de mídia](examples/custom_campaign_media_localization.xml) neste caminho.

```text
localization/pt-BR/media/RC01 Ostia.xml
```

Guarde os arquivos de áudio referenciados pelo XML nesta pasta, tanto para campanhas em pastas quanto para arquivos `.campaign`.

```text
localization/pt-BR/audio/
```

```xml
<?xml version="1.0" encoding="UTF-8"?>
<media_localization version="1" language="pt-BR">
    <message uid="Drought">
        <speech filename="RC01_Drought_PTBR.wav"/>
    </message>
    <message uid="intro">
        <speech filename="RC01_Briefing_PTBR.wav"/>
        <background_music filename="RC_Briefing_Music.wav"/>
    </message>
</media_localization>
```

A versão 1 aceita apenas `speech` e `background_music`. Para funcionar no Windows, Linux e macOS, o atributo `filename` precisa conter um nome simples com caracteres ASCII imprimíveis. Evite espaços no início ou no fim. O jogo rejeita caminhos, letras de unidade, referências a pastas superiores e os caracteres reservados `<`, `>`, `:`, `"`, `/`, `\`, `|`, `?` e `*`.

Se faltar uma entrada ou um arquivo, o jogo usa o áudio original só para o canal afetado. Se o XML de mídia estiver malformado, o jogo o ignora e mantém a tradução de texto válida.

- **Seguir texto** usa o idioma da tradução de texto válida.
- Escolher um idioma em **Voz** ou **Música** permite usar aquele idioma mesmo com o texto original.
- **Original** mantém a voz ou a música da campanha naquele canal.

Essas preferências ficam fora dos jogos salvos e do XML original das mensagens.

## Nomes das cidades no mapa do Império

O Claudius pode exibir os nomes traduzidos das cidades no mapa do Império, nos painéis de comércio, na tela do conselheiro e nas mensagens dos comerciantes. Ao ordenar as cidades por nome, o jogo usa o nome exibido. As condições do cenário que dependem do nome continuam usando o original.

Para `RC13 Valencia.mapx` em `pt-BR`, o arquivo opcional fica neste caminho.

```text
localization/pt-BR/empire/RC13 Valencia.xml
```

Cada entrada liga o identificador do objeto no mapa ao nome original da cidade. Assim, se o autor editar ou gerar o mapa novamente, o jogo poderá conferir se a tradução ainda corresponde à cidade.

```xml
<?xml version="1.0" encoding="UTF-8"?>
<empire_localization version="1">
    <city object-id="261" source="Ruins of Carthago">
        <name>Ruínas de Cartago</name>
    </city>
</empire_localization>
```

- `object-id` é o identificador do objeto do Império nos dados do cenário. A numeração começa em zero e independe da posição na lista de cidades. Use um inteiro decimal entre `0` e `2147483647`.
- Copie o nome original em `source` e escreva a tradução em `name`. Se faltar uma entrada, o ID for desconhecido ou o nome de origem divergir, o jogo preserva o nome original da cidade.
- IDs repetidos, ausência de `source`, nomes vazios, versão inválida ou XML malformado invalidam todo o arquivo de nomes.

O jogo procura esses arquivos da mesma forma que procura as mensagens, inclusive em pacotes `.campaign`. Use o nome original do cenário sem a extensão, também para cenários `.svx`. O jogo recarrega os nomes ao abrir um cenário ou jogo salvo e ao concluir uma troca de idioma.

A tradução só aparece durante uma campanha personalizada ativa. O mapa, os jogos salvos e as exportações do editor mantêm os nomes originais. Essa função fica indisponível no editor, em campanhas suspensas ou inativas e na campanha original.

[Testes de tradução de nomes de cidades](../tests/empire_localization/README.md)
