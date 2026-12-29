# WARGRID | Alto da Bola

Abra **Jogar.cmd** para jogar no Windows ou **Editar.cmd** para abrir o projeto Unity 6.7 LTS. A cena é `Unity/Assets/Wargrid/AltoDaBola.unity`. A geometria é criada ao entrar no modo Play. A instalação local usa o disco D para a engine, os caches e os builds.

## Rede local no Windows

1. Abra a mesma versão do jogo nos dois computadores, conectados à mesma rede privada por Wi-Fi ou cabo. Em **Jogar agora**, escolha **Rede local / LAN**.
2. No primeiro computador, escolha de 0 a 30 bots e a dificuldade. Clique em **Criar sala LAN**.
3. No segundo computador, selecione a sala encontrada ou digite o IPv4 mostrado pelo anfitrião e clique em **Entrar**. A partida começa automaticamente.

Cada pessoa joga em uma equipe. Com zero bots é um duelo. Com 30 bots é 16 × 16. A partida usa armas iniciais iguais para os dois jogadores. Não precisa de internet nem de conta. A primeira pessoa a entrar ocupa a vaga. Use uma rede de confiança.

Ao final, clique em **Jogar de novo na LAN**. O outro jogador pode escolher **Aceitar revanche LAN**. A nova partida começa na mesma sala, com as mesmas equipes, bots e dificuldade, assim que ambos confirmarem.

Se a sala não aparecer, tente o IP direto. Verifique se o roteador permite a comunicação entre dispositivos e se o Wargrid pode se comunicar na rede privada. A partida usa UDP 47777 e a descoberta usa UDP 47778. Esc abre o menu sem parar a partida. Se alguém sair, a sala fecha.

## Treino

Escolha o total de bots e o nível de dificuldade. O atalho 16 × 16 cria 15 aliados e 16 oponentes. Para aprender o mapa, selecione zero bots. Capture o CORE no círculo central, conecte dois terminais diferentes e defenda N1 ou N2.

- Mova com WASD, corra com Shift, pule com Espaço e agache com C.
- Mire com o botão direito, dispare com o esquerdo e alterne o ombro com F.
- Recarregue com R e troque de arma com Q. A reserva é limitada.
- Use E para pegar, instalar ou roubar o CORE. X solta o dispositivo.
- Escolha fumaça, molotov, flash ou fragmentação com 1 a 4 e lance com G.
- Esc abre a pausa e permite voltar ao menu.

Consulte o [guia do projeto Unity](docs/UNITY.md) para comandos de toque, regras e testes. O treino é local. A pasta game, a imagem preview.png, os scripts de rede antigos e o APK Wargrid.apk são do [protótipo anterior em Godot](docs/GODOT-LEGADO.md).
