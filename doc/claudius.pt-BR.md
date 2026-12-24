# Compilação e manutenção do Claudius

[English](claudius.md) · **Português (Brasil)** · [Início](../README.pt-BR.md)

Se você só quer jogar, [baixe o pacote para Windows x64](../README.pt-BR.md#jogar-no-windows-x64). As instruções abaixo são para quem quer compilar ou testar o código.

## Obter o código

Clone o repositório com os submódulos de vídeo e execute os comandos a partir da raiz do projeto.

```sh
git clone --recurse-submodules https://github.com/csfreitas/claudius.git
cd claudius
```

O clone abre a branch `main`. Para reproduzir a primeira beta pública em um clone limpo, selecione a tag e atualize os submódulos.

```sh
git switch --detach v0.1.0-beta.1
git submodule update --init --recursive
```

Para contribuir, volte à `main` com `git switch main` e crie uma branch para a mudança. Consulte o [guia de contribuição](../CONTRIBUTING.pt-BR.md).

## Testar o motor

O motor mantém o nome `augustus`. Confira no [fluxo de compilação](../.github/workflows/main.yml) quais dependências a sua plataforma usa. Cada suíte de testes tem seu próprio projeto CMake. Para testar os nomes e as descrições de campanhas, execute os comandos abaixo.

```sh
cmake -S tests/campaign_localization -B build-metadata -DCMAKE_BUILD_TYPE=Debug
cmake --build build-metadata --config Debug
ctest --test-dir build-metadata -C Debug --output-on-failure
```

O CTest deve informar que todos os testes passaram. Para testar outro componente, troque a pasta de origem e escolha uma pasta de compilação diferente para os três comandos.

| Pasta em `tests/` | O que verifica |
| --- | --- |
| `campaign_localization` | Nomes e descrições de campanhas, missões e cenários |
| `custom_messages_localization` | Mensagens personalizadas e seus arquivos de tradução |
| `empire_localization` | Nomes das cidades no mapa do Império |
| `xml_parser_depth` | Leitura de elementos XML aninhados |
| `triumphal_arch` | Disponibilidade do Arco do Triunfo |
| `scenario_event_state` | Gravação e leitura de fórmulas, textos e decisões na beta 1 |

Consulte o fluxo de testes da [branch principal](../.github/workflows/campaign-localization.yml) ou da [beta 1](https://github.com/csfreitas/claudius/blob/v0.1.0-beta.1/.github/workflows/campaign-localization.yml) para ver as suítes executadas em Debug e Release no Windows e no Linux.

## Testar o gerenciador no Windows

Abra o Developer PowerShell do Visual Studio com o compilador C# Roslyn e o .NET Framework disponíveis. Os testes abaixo usam dados de exemplo e dispensam a instalação do Caesar III.

```powershell
$testDir = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
./tools/claudius/build.ps1 -Output $testDir.FullName -Tests
& "$($testDir.FullName)/PackTests.exe"
```

## Montar o pacote para Windows x64

Use o gerador do Visual Studio para MSVC x64 e deixe o NASM disponível no terminal para o suporte a vídeo AV1. Extraia os pacotes de desenvolvimento do SDL2 e do SDL2_mixer para Visual C++ em `ext/SDL2/`. O exemplo usa as versões 2.32.10 e 2.8.2, respectivamente.

Configure uma pasta de compilação nova. **Escolha apenas um dos comandos** conforme a versão do código.

**Branch `main`**

```powershell
cmake -S . -B build -A x64 -DSDL_VERSION=2 -DAV1_VIDEO_SUPPORT=ON
```

**Tag `v0.1.0-beta.1`**

```powershell
cmake -S . -B build -A x64 -DSDL_VERSION=2 -DAV1_VIDEO_SUPPORT=ON -DCLAUDIUS_WINDOWS_PACKAGE=ON
```

Na beta, o motor incorpora os hashes dos arquivos esperados. Recompile o motor se alterar os recursos.

Em seguida, compile e gere o ZIP. O script procura `augustus.exe` em `build/Release`. Escolha um destino que ainda não exista.

```powershell
cmake --build build --config Release
./tools/claudius/package.ps1 -Build "$PWD/build/Release" -Sdl "$PWD/ext/SDL2/SDL2-2.32.10" -Mixer "$PWD/ext/SDL2/SDL2_mixer-2.8.2" -Destination "$PWD/deploy/Claudius-Windows-x64"
```

Na beta 1, rode também as verificações de imagens e do pacote com Python.

```powershell
python tests/asset_references/check.py
python tests/claudius/check_package.py deploy/Claudius-Windows-x64
```

Na beta 1, `Claudius.exe --check-installation` confere o pacote sem carregar o perfil. O código de saída é `0` quando está tudo certo, `1` quando há avisos sobre arquivos opcionais e `2` quando há um erro que impede a inicialização. O botão **Verificar instalação** também confere a pasta do Caesar III e a campanha selecionada.

Para testar uma instalação, extraia o ZIP em outra pasta e abra **Claudius.exe**. Instale uma tradução parcial, confira os trechos traduzidos e os originais, atualize o pacote e remova-o. O texto original deve voltar a aparecer.

## Manutenção dos repositórios

- O [Claudius](https://github.com/csfreitas/claudius) reúne o motor, o gerenciador, os testes de regressão e os fluxos de integração contínua.
- Para acompanhar o [Augustus](https://github.com/Keriew/augustus), crie uma branch temporária `sync/*` a partir da `main`. Integre a `master` do Augustus, valide os recursos e atualize a `main` sem reescrever o histórico publicado.
- Para propor uma melhoria ao Augustus, use uma branch nova baseada na `master` atualizada do [fork do Augustus](https://github.com/csfreitas/augustus). Leve apenas a implementação pertinente e descreva os testes executados. Preserve os testes e os fluxos próprios no Claudius.
