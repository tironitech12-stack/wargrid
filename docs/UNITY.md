# WARGRID | Alto da Bola

Treino local para Windows e Android em Unity 6000.7.1f1. A migração é específica para o jogo gratuito. Nenhuma integração financeira ou nuvem foi adicionada. O histórico do protótipo Godot permanece no Git. O APK chamado Wargrid.apk na pasta da versão anterior não contém esta atualização.

## Regras da partida

O menu escolhe de zero a 31 bots no total. Os lugares são preenchidos alternadamente, começando pelo adversário. Para 16 × 16 há um jogador, 15 aliados e 16 rivais. Zero é treino livre. Recruta, Tático e Veterano alteram a distância de percepção, o erro de mira e o tempo de reação.

O campo central mede 38 × 56 m. A área entre os muros tem aproximadamente 164 × 160 m. Os times começam em extremos opostos. As casas, lajes, alambrados, caixas-d'água, traves e refletores são geometria procedural. As fotos do campo da Rocinha orientaram a composição. Ruas, distâncias, largadas e objetivos são adaptações para a arena.

1. Pegue o CORE no círculo central com E ou USAR. O portador fica com a pistola. X ou SOLTAR larga o dispositivo.
2. Instale em dois terminais diferentes entre A, B, C e D. Defenda cada um por 20 segundos, dentro do anel de 7 m. A presença de um rival interrompe o avanço. Para roubar, mantenha USAR por dois segundos sem defensores na área.
3. Repita na central N1 ou N2 por 30 segundos. Ao fim de sete minutos sem domínio, há empate. Com adversários, eliminar toda a equipe rival também garante a vitória. Se as duas equipes caírem no mesmo quadro, há empate. Ao morrer, você acompanha os aliados vivos. No treino livre, a morte encerra a sessão.

O minimapa destaca em amarelo os destinos válidos e em verde os terminais já conectados. A mira abre em movimento, no ar e durante rajadas. Agachar reduz a dispersão no chão. A precisão no placar conta cada disparo que acertou um inimigo uma vez, mesmo quando vários projéteis de uma escopeta atingem o alvo. O dano inclui granadas.

## Controles

| Ação | PC | Toque |
|---|---|---|
| Placar | Segure Tab | — |
| Trocar aliado observado | Espaço ou clique esquerdo | Toque |
| Movimento e câmera | WASD e mouse | Analógico e arrasto |
| Tiro e mira | Botões esquerdo e direito | TIRO e MIRA |
| Correr, agachar, pular | Shift, C, espaço | CORRER, BAIXO, PULO |
| Recarregar, alternar, ombro | R, Q, F | REC, ARMA, ombro fixo |
| Instalar ou soltar | E, X | USAR, SOLTAR |
| Selecionar e lançar | 1–4 ou T, depois G | TIPO, depois LANÇAR |
| Pausa e menu | Esc | II |

A munição depende da escolha no arsenal. A AK-47 começa com 30 + 90, a Glock-18 com 20 + 100 e a MP7 com 30 + 120. O primeiro número no HUD é o carregador e o segundo é a reserva restante. Uma recarga parcial só transfere o que falta. Se a reserva acabar, troque de arma.

A carga inicial inclui duas fumaças de 13 segundos, uma molotov de 7 segundos, duas granadas de luz e uma de fragmentação. O efeito de fumaça usa texturas geradas em memória e planos orientados à câmera. O teste de visão dos bots cruza o segmento até o alvo com o volume da nuvem. O efeito é uma aproximação para mobile.

## Desenvolvimento

- O ponto de entrada é Unity/Assets/Wargrid/Match.cs. Morro.cs gera o cenário. Operator.cs controla o corpo e a busca de caminhos na malha de ruas. Interface.cs trata o menu, os controles e o HUD. Grenades.cs simula os lançamentos. Rules.cs contém munição e domínio.
- Execute `pwsh -File tests/UnityRules.ps1` para testar a lógica sem abrir o Editor. Esse teste usa System.Numerics para armazenar posições.
- Com o Editor fechado, execute `pwsh -File tests/BuildUnity.ps1 Configure` para criar a cena e rodar as verificações. Depois use o argumento Windows ou Android. O script aceita -Editor com o caminho de outra instalação da mesma versão.
- Execute `pwsh -File tests/UnityRuntime.ps1` após a compilação Windows. O teste verifica 32 operadores, os quatro arremessáveis, o espectador e a vitória por eliminação. Cada execução cria uma pasta QA com log e cinco imagens da câmera em D:/WargridDev/BuildUnity. As imagens mostram o cenário sem o HUD desenhado por OnGUI.

## Rede local

Para jogar sem internet, a sala LAN usa o Netcode for GameObjects já instalado com Unity Transport direto. O lobby online por código permanece separado. LanSession.cs gerencia a descoberta por broadcast IPv4, a conexão de dois participantes e o encerramento. LanCommands.cs recebe a entrada do convidado. O anfitrião simula os dois jogadores, até 30 bots, acertos, granadas e CORE. LanState.cs envia o estado até 30 vezes por segundo pelo canal confiável ordenado e deriva os efeitos no convidado. A posição é interpolada, sem previsão de movimento. O alcance previsto é uma rede local de confiança. Não há migração de anfitrião ou entrada em andamento. O servidor ENet do protótipo anterior é incompatível.