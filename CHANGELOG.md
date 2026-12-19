# Changelog

Todas as mudancas relevantes deste projeto ficam registradas aqui.

## 0.3.1 - 2026-12-19

- Cabeçalho compacto com paisagem em pixel art e logo GX ao lado do título.
- Rodapé simplificado e mais espaço para a lista de arquivos.
- Ajuste das proporções ao redimensionar a janela.

## 0.3.0 - 2026-12-19

- Nova interface WPF em laranja e grafite, com cartões de instalação e lista de revisão.
- Análise independente do GTA V e do FiveM com tamanho da seleção.
- Revisão obrigatória, confirmação de exclusão permanente e bloqueio com jogo aberto.
- A pasta citizen começa desmarcada. Itens desmarcados permanecem desmarcados em novas análises da sessão.
- Verificação de mudanças nos arquivos, proteção contra junções e testes com instalações simuladas.

## 0.2.0 - 2026-10-25

- Interface nova: tema escuro com o laranja do FiveM, logo GX e passos numerados.
- Cartões de FiveM e GTA V com a imagem de cada jogo e o que cada um apaga.
- "Simular" virou "Ver o que vai sair", com uma lista de caixinhas para desmarcar o que deve ficar.
- "Limpar agora" apaga só o que está marcado e mostra ✓ ou ⚠ em cada item.
- Busca das pastas e limpeza rodam em segundo plano, sem travar a janela.
- Opção de escolher a pasta do GTA V na mão e busca do GTA V também pelo registro da Rockstar.
- O GTA V só é limpo se a pasta tiver o `GTA5.exe`.
- A confirmação mostra quantos itens vão sair e avisa se o FiveM ou o GTA V estiver aberto.
- `build.ps1` embute as imagens, aceita acentos no código e para com erro se a compilação falhar.

## 0.1.0 - 2026-05-30

- Criado painel visual para limpeza de mods do FiveM e GTA V.
- Adicionada deteccao automatica da pasta `FiveM.app`.
- Adicionada deteccao do GTA V por configuracoes do FiveM e caminhos comuns.
- Adicionado modo de simulacao.
- Adicionada limpeza de itens comuns de ENB, ReShade, OpenIV e ASI.
- Atualizada limpeza do FiveM para remover `citizen` em vez de limpar `data\cache`.
- Adicionados `enbfeeder.asi` e `enbseries.h` na limpeza do GTA V.
