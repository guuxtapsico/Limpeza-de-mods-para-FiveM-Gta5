# GX Limpeza - FiveM / GTA V

![Windows](https://img.shields.io/badge/Windows-10%2F11-F57F00?style=for-the-badge&logo=windows&logoColor=white&labelColor=111111)
![CSharp](https://img.shields.io/badge/C%23-WPF-F57F00?style=for-the-badge&logo=csharp&logoColor=white&labelColor=111111)
![Status](https://img.shields.io/badge/versao-0.3.1-F57F00?style=for-the-badge&labelColor=111111)

Use o **GX Limpeza** para localizar mods, scripts e efeitos gráficos do FiveM e do GTA V no Windows. Cada jogo pode ser analisado separadamente.

**[Baixar GX Limpeza 0.3.1 para Windows (.exe)](https://github.com/guuxtapsico/Limpeza-de-mods-para-FiveM-Gta5/releases/download/v0.3.1/GX-Limpeza.exe)** · [Notas da versão e SHA-256](https://github.com/guuxtapsico/Limpeza-de-mods-para-FiveM-Gta5/releases/tag/v0.3.1)

![GX Limpeza com arquivos de exemplo](docs/preview.png)

## Como usar

1. Baixe e abra **`GX-Limpeza.exe`** no Windows 10 ou 11 com .NET Framework 4.8. As imagens e a interface estão embutidas no programa.
2. Confira as pastas detectadas. Para escolher outra, clique no caminho ou em **Selecionar pasta**. Se a instalação mudou, use **Buscar jogos**.
3. Ative os jogos que pretende analisar. Clique em **Analisar arquivos**.
4. Confira os itens e o tamanho da seleção. Desmarque o que quiser manter. Passe o mouse sobre um item para ver o caminho completo. A caixa de cada grupo altera a seleção do jogo inteiro.
5. Feche os jogos, clique em **Limpar seleção** e confira o resumo. Para prosseguir, clique em **Excluir itens**.

**A exclusão é permanente.** Uma pasta selecionada inclui todo o conteúdo. Faça uma cópia do que quiser guardar. O tamanho exibido soma os tamanhos dos arquivos e pode diferir do espaço liberado no disco.

## O que ele limpa

### FiveM (pasta `FiveM.app`)

- Conteúdo das pastas `mods` e `plugins`
- `reshade-shaders`, `ReShade` e `ShaderCache`
- `CitizenFX\cache\priv`
- `citizen` (desmarcada por padrão, exige novo download ao abrir o FiveM)

### GTA V (pasta do jogo)

Pastas `mods`, `scripts`, `plugins`, `reshade-shaders`, `enbseries` e arquivos de ReShade, ENB, ScriptHook, OpenIV e menus `.asi`.

<details>
<summary>Ver a lista completa do GTA V</summary>

- Pastas: `mods`, `scripts`, `plugins`, `reshade-shaders`, `enbseries`, `shaderinput`, `menyooStuff`, `QuantV`, `NVE`, `NaturalVision Evolved`
- DLL e ASI: `d3d11.dll`, `d3d12.dll`, `dxgi.dll`, `dinput8.dll`, `ScriptHookV.dll`, `ScriptHookVDotNet.asi`, `ScriptHookVDotNet2.dll`, `ScriptHookVDotNet3.dll`, `NativeTrainer.asi`, `Menyoo.asi`, `OpenIV.asi`, `openCameraV.asi`, `HeapAdjuster.asi`, `PackfileLimitAdjuster.asi`, `enbfeeder.asi`
- Configurações: `Gameconfig.xml`, `ReShade.ini`, `ReShadePreset.ini`, `enblocal.ini`, `enbseries.ini`, `enbfeeder.ini`, `enbseries.h`
- Efeitos ENB: `enbadaptation.fx`, `enbbloom.fx`, `enbeffect.fx`, `enbeffectpostpass.fx`, `enbeffectprepass.fx`, `enblens.fx`, `enblightsprite.fx`
- Logs: `ReShade.log`, `OpenIV.log`, `openCameraV.log`

</details>

## Verificações

- O FiveM precisa de `CitizenFX.ini` e o GTA V precisa de `GTA5.exe`, `GTA5_Enhanced.exe` ou `PlayGTAV.exe`.
- Selecione pastas locais. Links simbólicos e junções são ignorados. Confira os avisos na lista.
- A análise não remove nada. Apenas itens marcados entram na confirmação. A troca de pasta ou de jogo exige nova análise.
- A limpeza é bloqueada se o programa detectar FiveM ou GTA V em execução.
- O programa confere caminhos, tipos, tamanhos e datas de alteração antes de remover cada item. Falhas de acesso durante a exclusão podem deixar uma pasta parcialmente limpa. Veja o resultado por item e analise de novo.

## Compilação e testes

Requisitos do projeto: Windows 10 ou 11 com .NET Framework 4.8 e PowerShell. A compilação usa o compilador C# do Windows.

```powershell
.\build.ps1
.\tests\run.ps1
```

A compilação grava `dist\GX Limpeza.exe`. Os testes criam instalações fictícias numa pasta temporária. O GitHub Actions compila e testa o projeto na branch `main` e publica o executável como artefato.

## Estrutura

- `src\Main.xaml` contém o tema e a interface.
- `src\Skyline.cs` desenha a paisagem em pixel art do cabeçalho.
- `src\GXCleanerGui.cs` controla a janela, as seleções e as confirmações.
- `src\Cleaner.cs` localiza os jogos, analisa e remove itens.
- `tests\` contém os testes do mecanismo de limpeza.
- `assets\` contém o ícone, o logo e as imagens dos jogos.
- `docs\preview.png` mostra a análise de uma instalação fictícia.

## Observação sobre o Windows

Executáveis sem assinatura digital podem ser marcados pelo Windows SmartScreen ou por antivírus. A versão 0.3.1 não possui assinatura digital. Compare o SHA-256 do arquivo com o valor publicado na página da versão.

## Aviso

Este projeto não é afiliado à Rockstar Games, Cfx.re, FiveM, Steam, Epic Games ou qualquer distribuidora oficial. FiveM e Grand Theft Auto V são marcas dos seus donos; as imagens dos jogos são usadas só para identificá-los na interface. Use por sua conta e risco.
