<h1 align="center">
  <img src="res/claudius_256.png" width="94" alt="Moeda romana com o perfil do imperador Cláudio">
  <img src="doc/claudius-title.png" width="436" alt="Claudius">
</h1>

<p align="center">
  <a href="README.md">English</a> · <strong>Português (Brasil)</strong>
</p>

<p align="center">
  <strong>Jogue as campanhas de Caesar III no seu idioma.</strong><br>
  <a href="#jogar-no-windows-x64">Jogar</a> ·
  <a href="#reconquered-pt-br-rc4">Reconquered PT-BR</a> ·
  <a href="#traduzir-uma-campanha">Traduzir</a> ·
  <a href="CONTRIBUTING.pt-BR.md">Contribuir</a> ·
  <a href="https://github.com/csfreitas/claudius/issues/new/choose">Relatar um problema</a>
</p>

O Claudius é um projeto independente da comunidade que acompanha o desenvolvimento do [Augustus](https://github.com/Keriew/augustus), baseado no [Julius](https://github.com/bvschaik/julius). Aqui você pode experimentar correções e recursos novos em partidas reais. Quando uma melhoria também faz sentido para o Augustus, propomos a mudança aos mantenedores. Eles decidem o que incorporar e quando.

O gerenciador para Windows permite instalar traduções sem editar os arquivos da campanha, escolher os idiomas do texto e do áudio separadamente e criar pacotes para compartilhar. O jogo também traz ajustes de fonte e de interface para acomodar os textos em português.

## Jogar no Windows x64

**[Baixar a beta 1 para Windows x64](https://github.com/csfreitas/claudius/releases/download/v0.1.0-beta.1/Claudius-v0.1.0-beta.1-Windows-x64.zip)** · [Ver todas as versões](https://github.com/csfreitas/claudius/releases)

Você precisa ter o **Caesar III** instalado. O ZIP inclui o Claudius e o gerenciador de campanhas. Campanhas personalizadas e traduções são distribuídas separadamente. Faça uma cópia dos seus jogos salvos antes de testar a beta.

1. Extraia o ZIP inteiro em uma **pasta nova** e abra **Claudius.exe**.
2. No canto superior direito, troque **English** por **Português (Brasil)**. Essa opção muda o idioma do gerenciador.
3. Se o gerenciador não encontrar o Caesar III, clique em **Localizar jogo** e escolha a pasta que contém `c3.eng`. Em algumas instalações, ela se chama `C3`.
4. Clique em **Verificar instalação**. Para jogar a campanha original, clique em **Jogar**.

Se a verificação indicar gráficos ausentes ou incompatíveis, extraia novamente o ZIP completo em outra pasta. Preserve seu perfil. O botão **Abrir perfil** leva à pasta dos seus dados, normalmente `%LOCALAPPDATA%\Claudius\Profile`.

A beta para Windows não tem assinatura digital. O gerenciador usa o .NET Framework 4.8. Se o motor não iniciar, confira as [notas da beta e os requisitos do Windows](https://github.com/csfreitas/claudius/releases/tag/v0.1.0-beta.1). Use campanhas e jogos salvos de fontes confiáveis.

### Instalar uma campanha e sua tradução

| Arquivo recebido | O que fazer |
| --- | --- |
| Campanha em um ZIP comum | Extraia o ZIP. Clique em **Adicionar campanha** e selecione o `Settings.xml` da campanha. |
| Arquivo `.campaign` | Selecione o arquivo diretamente em **Adicionar campanha**. |
| ZIP de tradução do Claudius | Selecione a campanha correspondente e abra o ZIP em **Instalar ou atualizar ZIP**, sem descompactar. |

Escolha **Texto**, **Voz** e **Música** separadamente. Clique em **Aplicar idiomas**, depois em **Jogar** e selecione a campanha dentro do jogo. Para mudar os idiomas mais tarde, abra **Traduções** na tela de seleção de campanhas.

<p align="center">
  <img src="doc/claudius-manager.pt-BR.png" width="690" alt="Gerenciador em português com texto em francês, voz em português do Brasil e música original"><br>
  <em>Exemplo com pacotes de demonstração de Reconquered. Cada campanha guarda suas próprias escolhas.</em>
</p>

Se uma tradução estiver incompleta, o jogo usa o conteúdo original nos trechos que faltam. Para voltar a jogar sem a tradução, escolha **Original** nos campos desejados e clique em **Aplicar idiomas**. Para desinstalar o pacote, selecione o idioma em **Texto** e clique em **Remover pacote**.

### Reconquered PT-BR RC4

**[Baixar o pacote completo (850 MiB)](https://github.com/csfreitas/augustus-caesar3-reconquered-ptbr/releases/download/v1.0.0-rc.4/Reconquered-PTBR-v1.0.0-rc.4-completo.zip)** · [Ver as quatro opções da RC4](https://github.com/csfreitas/augustus-caesar3-reconquered-ptbr/releases/tag/v1.0.0-rc.4)

O pacote completo inclui os textos das 20 missões, 197 falas e 10 músicas. Escolha **um único ZIP de tradução**. Ao instalar outra opção em PT-BR, o gerenciador substitui o pacote anterior.

1. Baixe a [campanha Reconquered](https://caesar3.heavengames.com/downloads/showfile.php?fileid=2243) separadamente. No **Claudius.exe**, clique em **Adicionar campanha** e selecione o `Settings.xml` da campanha extraída ou o arquivo `.campaign`.
2. Selecione Reconquered, clique em **Instalar ou atualizar ZIP** e abra o ZIP da tradução RC4 **sem descompactá-lo**. Confirme a instalação ou atualização do pacote `pt-BR`.
3. Confira se **Texto** está em `pt-BR`. Em **Voz** e **Música**, escolha **Seguir texto** para usar o áudio do pacote ou **Original** para manter o áudio da campanha.
4. Clique em **Aplicar idiomas**, depois em **Jogar**. Dentro do jogo, selecione **Campanha Reconquered**.

## Traduzir uma campanha

Para traduzir Reconquered para o português, por exemplo, adicione a campanha e clique em **Nova tradução**. Informe `pt-BR`, selecione uma linha e escreva a tradução à direita. Preserve os códigos de formatação como `@L`, `@H` e `@G[…]`.

Use **Salvar e instalar** para testar algumas linhas. **Salvar ZIP** cria um pacote que você pode compartilhar ou reabrir em **Continuar um ZIP**. Ao divulgar a tradução, informe a versão da campanha usada.

[Guia de tradução com exemplos](doc/custom_campaign_localization.pt-BR.md) · [Como contribuir](CONTRIBUTING.pt-BR.md) · [Compilação e testes](doc/claudius.pt-BR.md)

## Créditos

Agradecemos aos colaboradores do Julius e do Augustus, aos autores de campanhas, aos tradutores e a quem testa o jogo. Usamos o OpenAI Codex como apoio ao desenvolvimento, aos testes e à documentação. O projeto é independente e não tem patrocínio ou endosso da OpenAI.

[Manual do Augustus em inglês](res/manual/augustus_manual_en_4_0.pdf) · [Licença do código](LICENSE.txt) · [Licença dos recursos gráficos e sonoros](res/assets/LICENSE)
