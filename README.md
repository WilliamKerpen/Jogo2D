# das-letzte-Ziel

Jogo desenvolvido para conclusao da materia de Game Development pala Faculdade UNIFecaf
Jogo de sobrevivência 2D em pixel art, desenvolvido em Unity.

## Historia
Noticias conspiracionista noteiam os jornais, quando em um dia normal de trabalho sirenes e gritos sao ouvidos do lado de fora do escritorio, uma mensagem no celular, venha para casa, e um janela quebrada, conduza nosso heroi até  seu apartamento para poder defender sua familia.

## Inspiracoes

Inspirado na cidade de Preetz - SH  e Laboe - SH, Alemanha
Inspirado no jogo Project Zomboid
Inspirado no filme Madrugada dos Mortos

## Mecânicas

- **Sobrevivência e inventário.** Gerencie saúde, fome e sede. Use água, comida e kits médicos e respeite o limite de **8 kg** da mochila. Quando a reserva de comida ou água chega a 10 ou menos, você perde 1 ponto de vida por segundo. O dano não dobra se as duas reservas estiverem baixas.
- **Combate e saque.** Lute com os punhos, com um pé de cabra ou com uma pistola. A pistola consome munição. Zumbis derrotados e alguns veículos podem deixar itens.
- **Missão no supermercado.** Na fase 4, recolha as **quatro caixas de suprimentos**. O HUD mostra o progresso. Se chegar à saída com caixas faltando, volte para buscá-las antes de sair.
- **Escolta da família.** Na fase 5, a esposa e a filha seguem o jogador e têm barras de vida próprias. Os zumbis podem atacá-las. Ao usar um kit médico, ele prioriza quem estiver proporcionalmente mais ferido entre o jogador e os familiares próximos. Chegue à saída no barco com as duas.
- **Salvamento e morte permanente.** Em **Pausar → Salvar jogo**, grave a partida no único espaço de salvamento local. Use **Carregar jogo** no menu inicial para recuperar a fase, a posição, os atributos, o inventário e o progresso das missões. Os zumbis ativos são gerados novamente. Se o jogador ou um familiar morrer, a partida termina, o save daquela partida é apagado e o reinício é pela fase 1.

## Controles

| Entrada | Ação |
| --- | --- |
| **WASD** ou **setas** | Mover o personagem |
| **Analógico esquerdo** do controle | Mover o personagem |
| **Mouse** | Mirar |
| **Clique esquerdo** na área de jogo | Atacar ou atirar com a arma equipada |
| **E** | Coletar o item ao alcance |
| **Tab** | Abrir ou fechar a mochila sem pausar o jogo |
| **Clique esquerdo** em um item da mochila | Usar o consumível ou equipar a arma |
| **Clique direito** em um item da mochila | Soltar o item |
| **1**, **2**, **3** | Selecionar punhos, pé de cabra ou pistola |
| **Roda do mouse** | Rolar para cima avança para a próxima arma disponível. Rolar para baixo volta à anterior. |
| **Esc** ou botão **Pausar** | Abrir a pausa. Pressione **Esc** novamente ou clique em **Retomar** para voltar |

A tela **Comandos** também está disponível no menu principal.

### Celular no navegador

Use o celular na horizontal. Na versão Web, os controles de toque aparecem em dispositivos móveis. No Windows, os comandos de teclado, mouse e controle continuam os mesmos.

| Controle | Ação |
| --- | --- |
| Direcional no canto inferior esquerdo | Arraste para andar e solte para parar. |
| Toque no cenário | Ataque ou atire na direção do toque. Você pode manter outro dedo no direcional. |
| Barra de equipamentos no alto da tela | Toque nos punhos ou em uma arma disponível para selecioná-la. |
| **Coletar** | Aproxime-se de um item e toque no aviso de coleta. |
| **Mochila** | Abra ou feche a mochila. Toque em um item para usar ou equipar. Para soltá-lo no chão, segure por cerca de meio segundo e solte sobre o mesmo item. |
| **Pausar** | Abra o menu para retomar, salvar ou voltar ao menu principal. |

## Como executar

### No Unity Editor

1. Instale o **Unity 6000.6.8f1** pelo Unity Hub. A versão do projeto está em [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt).
2. No Unity Hub, adicione a pasta raiz deste repositório, que contém `Assets`, `Packages` e `ProjectSettings`, e abra o projeto.
3. Aguarde a importação dos recursos e a instalação dos pacotes, incluindo o Input System e a Universal Render Pipeline.
4. Na janela **Project**, abra [Assets/Scenes/Menu.unity](Assets/Scenes/Menu.unity). Pressione **Play** no Editor e clique em **Jogar** para começar pela abertura ou em **Carregar jogo** para retomar um save.

### Gerar um executável

1. No Unity Hub, instale o módulo de build da plataforma desejada, se necessário.
2. No Editor, abra **File → Build Profiles** e selecione o perfil da plataforma.
3. Confira se a lista de cenas do perfil inclui as cenas registradas no projeto e se `Menu.unity` é a primeira. Clique em **Build** ou **Build And Run**.

Para gerar a versão de navegador, use o perfil **Web-Mobile - Mobile - Release** e uma pasta de saída separada da versão Windows. Sirva o conteúdo da pasta Web por HTTP ou HTTPS, mantendo o arquivo `index.html` na raiz e as subpastas geradas pelo Unity.


## Créditos

- **William Kerpen** — criação da história, direção, produção, desenvolvimento e design do jogo.
- **Codex** — auxílio ao desenvolvimento.
- **ElevenLabs** — auxílio de áudio.
