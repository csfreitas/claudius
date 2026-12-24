<h1 align="center">
  <img src="res/claudius_256.png" width="94" alt="Roman coin with the profile of Emperor Claudius">
  <img src="doc/claudius-title.png" width="436" alt="Claudius">
</h1>

<p align="center">
  <strong>English</strong> · <a href="README.pt-BR.md">Português (Brasil)</a>
</p>

<p align="center">
  <strong>Play Caesar III campaigns in your language.</strong><br>
  <a href="#play-on-windows-x64">Play</a> ·
  <a href="#reconquered-pt-br-rc4">Reconquered PT-BR</a> ·
  <a href="#translate-a-campaign">Translate</a> ·
  <a href="CONTRIBUTING.md">Contribute</a> ·
  <a href="https://github.com/csfreitas/claudius/issues/new/choose">Report a problem</a>
</p>

<p align="center">
  <a href="https://github.com/csfreitas/claudius/actions/workflows/main.yml"><img src="https://github.com/csfreitas/claudius/actions/workflows/main.yml/badge.svg?branch=main" alt="Build Claudius"></a>
  <a href="https://github.com/csfreitas/claudius/actions/workflows/campaign-localization.yml"><img src="https://github.com/csfreitas/claudius/actions/workflows/campaign-localization.yml/badge.svg?branch=main" alt="Campaign tests"></a>
</p>

Claudius is an independent community project built on [Augustus](https://github.com/Keriew/augustus). We follow Augustus development and give players a way to try new features and fixes while we work on them with the community.

## How does Claudius differ from Augustus?

Augustus builds on [Julius](https://github.com/bvschaik/julius) and provides the city building, gameplay improvements and custom campaign support you know. We bring those updates into Claudius and focus our own work on a few areas.

| What you want to do | What Claudius adds |
| --- | --- |
| Play a translated campaign | Install a translation ZIP in the Windows manager. Switch or remove it without editing the campaign files. |
| Choose what you read and hear | Pick text, voices and music separately for each campaign. Missing translations fall back to the original content. |
| Make a translation | Edit mission briefings, messages and map names, test a few lines in the game and share a pack. |
| Play in Brazilian Portuguese | Use revised labels, font fixes and controls that handle longer translations. |

**Why try Claudius now?** You can use these features today and tell us what works in a real campaign. We test changes here and propose suitable improvements to Augustus. Its maintainers decide what to adopt and when. When Augustus covers the same need, we aim to use its implementation. Some tools, like the Windows manager, may stay specific to Claudius.

<p align="center">
  <img src="doc/claudius-manager.png" width="690" alt="Claudius campaign manager with French text, Brazilian Portuguese voices and original music selected"><br>
  <em>Example with sample packs for Reconquered. The launcher stays in English.</em>
</p>

## Play on Windows x64

**You need your own copy of Caesar III.** Get custom campaigns and translation packs separately.

1. Download the **Windows x64** ZIP from [Releases](https://github.com/csfreitas/claudius/releases). For development builds, sign in to GitHub and download **Claudius-Windows-x64** from a successful [Windows MSVC x64 run](https://github.com/csfreitas/claudius/actions/workflows/main.yml?query=branch%3Amain).
2. Extract the entire ZIP into a new folder and open **Claudius.exe**. Use **Locate game** to select the folder containing `c3.eng`, then click **Check installation**.
3. For the original campaign, click **Play**. For a custom campaign, click **Add campaign** and select its `Settings.xml` or `.campaign` file. Extract ordinary campaign ZIPs first.
4. Choose **Install or update ZIP** and open the matching translation ZIP directly. Pick **Text**, **Voice** and **Music**, then click **Apply languages**. Click **Play** and select the campaign in the game.

The launcher starts in English. The top-right menu also offers Brazilian Portuguese and French. Use **Translations** on the campaign selection screen to change the campaign languages later.

The launcher keeps a separate profile. Use **Open profile** to find it. Back up your saves before trying a beta or development build. If the graphics check fails, extract the complete ZIP into a fresh folder and keep your profile. Other platforms build the engine without the Windows manager. For gameplay help, see the [Augustus manual](res/manual/augustus_manual_en_4_0.pdf).

### Reconquered PT-BR RC4

**[Download the full Brazilian Portuguese pack (850 MiB)](https://github.com/csfreitas/augustus-caesar3-reconquered-ptbr/releases/download/v1.0.0-rc.4/Reconquered-PTBR-v1.0.0-rc.4-completo.zip)** · [All four RC4 options](https://github.com/csfreitas/augustus-caesar3-reconquered-ptbr/releases/tag/v1.0.0-rc.4)

The full pack includes translated text for all 20 missions, 197 voice recordings and 10 music tracks. Choose **one translation ZIP**. Installing another PT-BR pack replaces the previous one.

1. Get the [Reconquered campaign](https://caesar3.heavengames.com/downloads/showfile.php?fileid=2243) separately. In **Claudius.exe**, click **Add campaign** and select the extracted campaign’s `Settings.xml` or the `.campaign` file.
2. Select Reconquered, click **Install or update ZIP** and open the RC4 translation ZIP **without extracting it**. Confirm the installation or update of the `pt-BR` pack.
3. Check that **Text** is set to `pt-BR`. For **Voice** and **Music**, choose **Follow text** to use the pack’s audio or **Original** to keep the campaign audio.
4. Click **Apply languages**, then **Play**. Select **Campanha Reconquered** in the game.

## Translate a campaign

Want to translate a campaign into French? Select it, click **New translation** and enter `fr`. Translate a few lines and click **Save and install** to try them. Empty fields use the original text. **Save ZIP** creates a pack you can share or reopen with **Continue from ZIP**.

[See the editor](doc/claudius-editor.png) · [Read the translation guide](doc/custom_campaign_localization.md) · [Help test or contribute](CONTRIBUTING.md)

## Credits

Thanks to the Julius and Augustus contributors, campaign authors, translators and players who make this work possible. We use OpenAI Codex to help with development, testing and documentation. This does not imply sponsorship or endorsement by OpenAI.

[Code license](LICENSE.txt) · [Asset license](res/assets/LICENSE)
