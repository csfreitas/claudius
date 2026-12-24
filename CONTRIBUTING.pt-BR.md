# Como contribuir com o Claudius

[English](CONTRIBUTING.md) · **Português (Brasil)** · [Início](README.pt-BR.md)

Você pode ajudar testando uma campanha, compartilhando uma tradução ou corrigindo um problema no jogo.

## Testar e sugerir melhorias

Ao [relatar um problema](https://github.com/csfreitas/claudius/issues/new/choose), informe a versão do Claudius, o sistema operacional, os passos para reproduzir a falha e o resultado esperado. Na beta 1, clique em **Sobre** para consultar a versão. Se o problema envolver uma tradução, inclua a versão da campanha e as escolhas de **Texto**, **Voz** e **Música**.

Para sugerir um recurso, conte o que tentou fazer durante a partida. Um exemplo curto ou uma captura de tela ajuda. Antes de publicar, confira se a imagem ou o registro do jogo mostra algum caminho pessoal.

## Traduzir uma campanha

Siga o [guia de tradução](doc/custom_campaign_localization.pt-BR.md). Teste no jogo pelo menos um trecho traduzido e outro em branco. O trecho em branco deve aparecer no idioma original. Compartilhe o ZIP da tradução com o nome e a versão da campanha e o idioma do pacote.

Inclua apenas conteúdo que você tenha permissão para distribuir. Mantenha seus jogos salvos, dados do Caesar III e arquivos de campanhas de terceiros fora do repositório.

## Contribuir com código

1. Crie um fork do [Claudius](https://github.com/csfreitas/claudius). No comando abaixo, substitua `SEU-USUARIO` pelo seu usuário do GitHub.

   ```sh
   git clone --recurse-submodules https://github.com/SEU-USUARIO/claudius.git
   cd claudius
   git switch -c fix/campaign-list main
   ```

2. Escolha um nome de branch que descreva a alteração. O motor em C fica em `src/` e o gerenciador para Windows em C# fica em `tools/claudius/`.
3. Siga as [instruções de compilação e testes](doc/claudius.pt-BR.md). Para corrigir uma falha, inclua um teste de regressão quando possível. Use exemplos pequenos, criados para o teste. Para mudanças na interface, confira traduções longas e inclua uma captura de tela.
4. Abra um pull request para `csfreitas/claudius:main`. Escreva em inglês o que mudou, como experimentar a alteração e quais testes você executou. Indique as plataformas que ficaram sem teste.
