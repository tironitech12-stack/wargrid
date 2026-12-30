# WARGRID | Alto da Bola

Abra **Jogar.cmd** para jogar no Windows ou **Editar.cmd** para abrir o projeto Unity 6.7 LTS. A cena é `Unity/Assets/Wargrid/AltoDaBola.unity`. A geometria é criada ao entrar no modo Play. A instalação local usa o disco D para a engine, os caches e os builds.

## Ajustes e controles

Abra **Ajustes** na tela inicial ou durante a pausa. Os controles de sensibilidade da câmera e da mira são independentes. Com **Adaptar FPS** ativo, a qualidade selecionada é o limite máximo. O jogo reduz os detalhes quando o desempenho cai e aguarda três medições estáveis para subir um nível. A cor do uniforme só aparece para quem a escolheu.

- **Q** avança uma arma e a roda do mouse percorre o equipamento nos dois sentidos. **V** volta à última arma usada.
- **R** recarrega. A barra acima da munição mostra o progresso. A troca de arma interrompe a recarga.
- **1 a 4** selecionam o arremessável e **G** lança. **F** troca o ombro da câmera.
- No minimapa, a seta branca mostra a direção da câmera. O ponto branco acompanha a bola. O arco vermelho indica a direção de onde veio o dano.

## Multiplayer pelo navegador

Abra o [lobby online](https://wargrid.fly.dev/?online=1) ou selecione **Jogar agora → Lobby online** no menu e escolha um nick de 3 a 14 letras, números, hífens ou sublinhados. O navegador guarda o último nick usado. Cada nick é exclusivo dentro da sala e não exige cadastro.

- **Partida rápida** procura uma sala pública aberta. Se não houver vagas, abre uma nova. Você também pode escolher uma sala pública na lista, atualizada a cada seis segundos.
- **Criar sala privada** gera um código de seis caracteres. Use **Copiar convite** para compartilhar o link. O link abre o lobby com o código preenchido. Digite o nick e clique em **Entrar**.
- A ordem de entrada alterna entre Azul e Rubro, com 2 a 32 pessoas e até 16 por lado. Não há bots no modo online.
- Cada convidado confirma **Estou pronto**. O anfitrião seleciona **Iniciar partida** e mantém a aba ativa durante o jogo. No fim, use **Voltar ao lobby** para disputar outra rodada.

O servidor encaminha comandos e estados por WebSocket seguro. O navegador do anfitrião simula a partida. Se ele sair durante a rodada, os demais voltam ao lobby e o próximo jogador assume a sala. As salas ficam em memória em uma única máquina Fly e encerram quando ela reinicia. O modo é indicado para partidas casuais.

Para testar o servidor localmente, use Node 22 ou superior e execute `npm ci` e `npm test` em `deploy/online`. Para gerar o jogo com o módulo Web do Unity instalado, execute `deploy/Web.ps1` na raiz do projeto. O Dockerfile usa `deploy/web.tar.gz`, atualizado por esse script. Mantenha apenas uma máquina para esse serviço enquanto as salas estiverem em memória.

## Rede local no Windows

1. Abra a mesma versão do jogo nos dois computadores, conectados à mesma rede privada por Wi-Fi ou cabo. Em **Jogar agora**, escolha **Rede local / LAN**.
2. No primeiro computador, escolha de 0 a 30 bots e a dificuldade. Clique em **Criar sala LAN**.
3. No segundo computador, selecione a sala encontrada ou digite o IPv4 mostrado pelo anfitrião e clique em **Entrar**. A partida começa automaticamente.

Cada pessoa joga em uma equipe. Com zero bots é um duelo. Com 30 bots é 16 × 16. A partida usa armas iniciais iguais para os dois jogadores. Não precisa de internet nem de conta. A primeira pessoa a entrar ocupa a vaga. Use uma rede de confiança.

Ao final, clique em **Jogar de novo na LAN**. O outro jogador pode escolher **Aceitar revanche LAN**. A nova partida começa na mesma sala, com as mesmas equipes, bots e dificuldade, assim que ambos confirmarem.

Se a sala não aparecer, tente o IP direto. Verifique se o roteador permite a comunicação entre dispositivos e se o Wargrid pode se comunicar na rede privada. A partida usa UDP 47777 e a descoberta usa UDP 47778. Esc abre o menu sem parar a partida. Se alguém sair, a sala fecha.

## Treino

Escolha o total de bots e o nível de dificuldade. O atalho 16 × 16 cria 15 aliados e 16 oponentes. Para aprender o mapa, selecione zero bots. Com adversários, vence o primeiro time a ganhar dez rounds. Cada round tem três segundos de preparação e dois minutos para eliminar o outro time. Ao fim do tempo, vence quem tiver mais sobreviventes. Empates não pontuam.

- Mova com WASD, corra com Shift, pule com Espaço e agache com C.
- Mire com o botão direito, dispare com o esquerdo e alterne o ombro com F.
- Recarregue com R e troque de arma com Q. A reserva é limitada.
- Use E perto da bola para chutar ou conduza encostando nela. Um tiro estoura a bola, que volta após quatro segundos. Gols não alteram o placar dos rounds.
- Escolha fumaça, molotov, flash ou fragmentação com 1 a 4 e lance com G.
- Esc abre a pausa e permite voltar ao menu.

Consulte o [guia do projeto Unity](docs/UNITY.md) para comandos de toque, regras e testes. O treino é local. A pasta game, a imagem preview.png, os scripts de rede antigos e o APK Wargrid.apk são do [protótipo anterior em Godot](docs/GODOT-LEGADO.md).
