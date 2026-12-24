# Claudius

[![Build Claudius](https://github.com/csfreitas/claudius/actions/workflows/main.yml/badge.svg?branch=main)](https://github.com/csfreitas/claudius/actions/workflows/main.yml)
[![Campaign tests](https://github.com/csfreitas/claudius/actions/workflows/campaign-localization.yml/badge.svg?branch=main)](https://github.com/csfreitas/claudius/actions/workflows/campaign-localization.yml)

Claudius is a community-maintained Caesar III engine based on [Augustus](https://github.com/Keriew/augustus) and [Julius](https://github.com/bvschaik/julius). Its Windows campaign manager lets you play a translated campaign, mix languages for text and audio, or make a translation to share.

**You need your own copy of Caesar III.** Get custom campaigns and translation packs separately. Claudius keeps its own profile and leaves the original campaign files intact.

## Play on Windows x64

1. Sign in to GitHub and open [Build Claudius](https://github.com/csfreitas/claudius/actions/workflows/main.yml?query=branch%3Amain). Choose a completed run with a successful **Windows MSVC x64** job. Download **Claudius-Windows-x64** under **Artifacts**.
2. Extract the whole ZIP to a writable folder and open **Claudius.exe**. If needed, use **Locate game** to select the folder containing `c3.eng`.
3. For the original campaign, click **Play**. For a custom campaign, click **Add campaign** and select its `Settings.xml` or `.campaign` file. Extract ordinary campaign ZIPs first.
4. To add a translation, choose **Install or update ZIP** and open the matching translation ZIP directly. Pick **Text**, **Voice** and **Music**, click **Play**, then select the campaign in the game.

The launcher starts in English. The menu at the top right also offers Brazilian Portuguese and French. To change a campaign's languages in the game, use **Translations** on the campaign selection screen.

These are development builds. The other platforms build the engine without the Windows launcher. For gameplay help, see the [Augustus manual](res/manual/augustus_manual_en_4_0.pdf).

## Translate a campaign

Select the campaign and click **New translation**. Enter a language code such as `fr`, translate a few lines, and click **Save and install** to try them. Empty fields use the original text. **Save ZIP** creates a project you can share or reopen with **Continue from ZIP**.

[Translation guide](doc/custom_campaign_localization.md) · [Report a problem](https://github.com/csfreitas/claudius/issues/new/choose) · [Contribute](CONTRIBUTING.md)

## About the project

Claudius is an independent community project. We use OpenAI Codex to help write code, run tests and prepare documentation. Using Codex does not imply sponsorship or endorsement by OpenAI.

Thanks to the Julius and Augustus contributors and the Caesar III community. See the [code license](LICENSE.txt) and [asset license](res/assets/LICENSE).
