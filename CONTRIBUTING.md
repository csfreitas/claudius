# Contributing to Claudius

**English** · [Português (Brasil)](CONTRIBUTING.pt-BR.md)

You can help by trying a campaign, sharing a translation, or fixing a bug. You don't need to know C to get started.

## Players and translators

- [Report a bug](https://github.com/csfreitas/claudius/issues/new/choose) with your build, operating system, steps, and what you expected to happen. For a translation problem, include the campaign version and language settings.
- [Start a translation](doc/custom_campaign_localization.md) in the Windows manager. Try it in the game and share the ZIP with the campaign name, version and language. Only share material you have permission to distribute.
- For a new feature, describe what you want to do in the game. A small example or screenshot helps.

## Code changes

1. Fork this repository and clone your fork with `git clone --recurse-submodules https://github.com/YOUR-USERNAME/claudius.git`. Start a short branch such as `fix/campaign-list` or `feature/translation-search` from `main`.
2. Keep each change focused. The engine is in `src/` (C) and the Windows manager is in `tools/claudius/` (C#). See the [build and test notes](doc/claudius.md).
3. Run the relevant tests. Include a regression test for a bug when possible. For interface changes, check long translations and include a screenshot.
4. Open a pull request against `csfreitas/claudius:main`. In English, explain what changed, how to try it and what you tested. Mention any untested platforms.

Keep personal paths, game data, private saves and third-party campaign files out of the repository. Use small, original examples for tests.
