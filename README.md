# WARGRID | Alto da Bola

Abra **Jogar.cmd** para jogar no Windows ou **Editar.cmd** para abrir o projeto Unity 6.7 LTS. A cena é `Unity/Assets/Wargrid/AltoDaBola.unity`. A geometria é criada ao entrar no modo Play. A instalação local usa o disco D para a engine, os caches e os builds.

## Carreira no dispositivo

Abra **Carreira** no menu inicial para ver o operador em 3D, alternar o uniforme, escolher o acabamento da arma e consultar as últimas cinco partidas. O acabamento vale no jogo local. A conta web mantém o próprio inventário e ranking.

Uma partida concluída com adversários rende 40 XP, mais 10 por abate até 20 abates e 60 pela vitória. Ao completar cinco abates no dia, o jogador recebe 150 XP extras uma vez. A missão segue a data do dispositivo. Cada 500 XP sobe um nível. Os títulos locais são Recruta, Especialista (nível 5), Veterano (10) e Elite (20).

## Casual local com bots

- **E** ou **Ajudar** reanima um aliado. Fique a menos de 2,6 m com visão livre e segure por 2,4 s. Quem cai por disparo inimigo no chão pode ser socorrido uma vez por rodada em até 12 s, se ainda houver aliado em pé. O jogador volta com 55 PV. O último combatente derrubado encerra a disputa da equipe.
- **Y** ou **Cobertura** instala uma barreira à frente por 10 s, uma vez por rodada. É preciso ter espaço livre e piso plano.
- **M**, botão central do mouse ou **Reagrupar** marca um ponto por 7 s. Aliados sem alvo tentam chegar perto dele.
- Essas três ações estão disponíveis no Casual local. A LAN e o servidor web mantêm o protocolo de combate anterior.

## Controles e desempenho no celular

Em **Gráficos e controles**, escolha 30 ou 60 FPS. O ajuste automático considera a meta escolhida. Em **Editar HUD**, escolha dois, três ou quatro dedos e arraste os botões. Ajuste o tamanho e a opacidade do botão selecionado. Vermelho indica conflito. **2 dedos** restaura as posições originais. Toque em **Concluir** e **Voltar** para salvar.

Durante a janela de compra, **Repetir** aparece ao lado da loja quando há saldo para recomprar a última arma e ela ainda não está equipada.

## Partidas competitivas

Com adversários, cada jogador começa com $800, Glock e faca. Abra a loja com **B** ou toque em **LOJA** durante a contagem e até 15 segundos depois do início, a até 12 metros do seu ponto de partida. Compre armas, colete, capacete e granadas. A loja não pausa o combate. O treino sem bots mantém o arsenal livre.

Uma eliminação paga $300 e uma assistência paga $150. O time vencedor recebe $3.250 por jogador, o outro recebe $1.400 na primeira derrota e mais $500 por derrota consecutiva, até $3.400. Em empate, ambos recebem $1.400 e ninguém pontua. O limite é $16.000. Sobreviventes mantêm armas e proteção restante. Armas voltam com munição completa, granadas não acumulam entre rounds. Ao morrer, o jogador deixa a arma principal ou a pistola. **F** coleta a arma mantendo a munição restante.

Os times trocam de base após nove rounds. Vence quem chegar a dez pontos. Use **Tab** para conferir abates, mortes, assistências, dano e precisão. As duas passarelas ligam as lajes perto das bases. Nas bordas do bairro há uma subida por rampa e outra por escadas.

## Ajustes e controles

Abra **Ajustes** na tela inicial ou durante a pausa. Os controles de sensibilidade da câmera e da mira são independentes. Com **Adaptar FPS** ativo, a qualidade selecionada é o limite máximo. O jogo reduz os detalhes quando o desempenho cai e aguarda três medições estáveis para subir um nível. A cor do uniforme só aparece para quem a escolheu.

- **Q** avança uma arma e a roda do mouse percorre o equipamento nos dois sentidos. **V** volta à última arma usada.
- **R** recarrega. A barra acima da munição mostra o progresso. A troca de arma interrompe a recarga.
- **1 a 4** selecionam o arremessável e **G** lança. **F** pega uma arma próxima ou troca o ombro da câmera quando não há arma ao alcance.
- No minimapa, a seta branca mostra a direção da câmera. O ponto branco acompanha a bola. O arco vermelho indica a direção de onde veio o dano.

## Multiplayer pelo navegador

Durante a partida, o indicador mostra o tempo de ida e volta até o servidor. A variação é a diferença entre a maior e a menor das últimas oito medições disponíveis.

Abra o [lobby online](https://wargrid.fly.dev/?online=1) ou selecione **Jogar agora → Lobby online** no menu e escolha um nick de 3 a 14 letras, números, hífens ou sublinhados. O navegador guarda o último nick usado. Cada nick é exclusivo dentro da sala e não exige cadastro.

- **Partida rápida** procura uma sala pública aberta. Se não houver vagas, abre uma nova. Você também pode escolher uma sala pública na lista, atualizada a cada seis segundos.
- **Criar sala privada** gera um código de seis caracteres. Use **Copiar convite** para compartilhar o link. O link abre o lobby com o código preenchido. Digite o nick e clique em **Entrar**.
- A ordem de entrada alterna entre Azul e Rubro, com 2 a 32 pessoas e até 16 por lado. O anfitrião pode preencher as vagas com bots antes de iniciar. A sala precisa de pelo menos duas pessoas.
- Cada convidado confirma **Estou pronto**. O anfitrião seleciona **Iniciar partida** e mantém a aba ativa durante o jogo. No fim, use **Voltar ao lobby** para disputar outra rodada.

O servidor encaminha comandos e estados por WebSocket seguro. O navegador do anfitrião simula a partida. Se a conexão cair com a aba aberta, o navegador tenta retomar a vaga durante 15 segundos. A vaga fica reservada por até 60 segundos. Uma atualização na mesma aba recupera o convidado ou qualquer participante de uma sala dedicada durante essa janela. O anfitrião que executa a simulação no navegador precisa manter a página carregada. Um bot pode assumir temporariamente um convidado. Sem servidor dedicado, se o anfitrião não retornar, a partida para e os demais voltam ao lobby. As salas ficam em memória em uma única máquina Fly e encerram quando ela reinicia. O modo é indicado para partidas casuais.

Para testar o servidor localmente, use Node 22 ou superior e execute `npm ci` e `npm test` em `deploy/online`. Para gerar o jogo com o módulo Web do Unity instalado, execute `deploy/Web.ps1` na raiz do projeto. O Dockerfile usa `deploy/web.tar.gz`, atualizado por esse script. Mantenha apenas uma máquina para esse serviço enquanto as salas estiverem em memória.

## Rede local no Windows

1. Abra a mesma versão do jogo nos dois computadores, conectados à mesma rede privada por Wi-Fi ou cabo. Em **Jogar agora**, escolha **Rede local / LAN**.
2. No primeiro computador, escolha o modo, a dificuldade e de 0 a 30 bots. Duelo aceita até 2 bots. Clique em **Criar sala LAN**.
3. No segundo computador, selecione a sala encontrada ou digite o IPv4 mostrado pelo anfitrião e clique em **Entrar**. A partida começa automaticamente.

Cada pessoa joga em uma equipe. Com zero bots é um duelo. Com 30 bots é 16 × 16. A partida usa armas iniciais iguais para os dois jogadores. Não precisa de internet nem de conta. A primeira pessoa a entrar ocupa a vaga. Use uma rede de confiança.

Ao final, clique em **Jogar de novo na LAN**. O outro jogador pode escolher **Aceitar revanche LAN**. A nova partida começa na mesma sala, com as mesmas equipes, bots e dificuldade, assim que ambos confirmarem.

Se a sala não aparecer, tente o IP direto. Verifique se o roteador permite a comunicação entre dispositivos e se o Wargrid pode se comunicar na rede privada. A partida usa UDP 47777 e a descoberta usa UDP 47778. Esc abre o menu sem parar a partida. Se alguém sair, a sala fecha.

## Treino

Escolha o total de bots e o nível de dificuldade. O atalho 16 × 16 cria 15 aliados e 16 oponentes. Para aprender o mapa, selecione zero bots. No competitivo, vence o primeiro time a ganhar dez rounds. Cada round tem três segundos de preparação e dois minutos para eliminar o outro time. Ao fim do tempo, vence quem tiver mais sobreviventes. Empates não pontuam.

- Segure Z ou X para inclinar o corpo à esquerda ou à direita. No toque, use ESQ e DIR. A inclinação é limitada por paredes e interrompida ao correr ou pular.
- Mova com WASD, corra com Shift, pule com Espaço e agache com C.
- Mire com o botão direito, dispare com o esquerdo e alterne o ombro com F longe de armas caídas.
- Recarregue com R e troque de arma com Q. A reserva é limitada.
- Use E perto da bola para chutar ou conduza encostando nela. Um tiro estoura a bola, que volta após quatro segundos. Gols só pontuam no Futebol armado.
- Escolha fumaça, molotov, flash ou fragmentação com 1 a 4 e lance com G.
- Esc abre a pausa e permite voltar ao menu.

Consulte o [guia do projeto Unity](docs/UNITY.md) para comandos de toque, regras e testes. O treino é local. A pasta game, a imagem preview.png, os scripts de rede antigos e o APK Wargrid.apk são do [protótipo anterior em Godot](docs/GODOT-LEGADO.md).


## Formatos locais

Em **Configurar treino**, selecione adversários e use as setas de **Formato local**. Com zero bots, o treino livre abre o arsenal. Na LAN, escolha **Modo** antes de criar a sala. Na Web, o anfitrião usa o botão de modo antes de iniciar. A troca cancela as confirmações de prontidão. Duelo aceita 1×1 ou 2×2, com preenchimento opcional por bots. Os demais modos aceitam até 16 por equipe. O cliente Web e o serviço de salas devem ser atualizados juntos (protocolo 114).

| Formato | Objetivo |
| --- | --- |
| Competitivo | Primeiro a dez rounds, troca de lados após o nono |
| Casual | Primeiro a quatro vitórias, 75 s por rodada e troca de lados após a terceira. Ao selecionar com bots, sugere 4×4. A primeira derrota paga $1.800, com acréscimos de $500 até $3.400. |
| Duelo | Primeiro a cinco rounds, até dois por equipe, saída no campo |
| Mata-mata | Trinta abates por equipe |
| Dominação | Some um ponto por segundo por setor com maioria viva, até cem |
| Futebol armado | Cinco gols, chute com E |
| Demolição | Azul arma em A ou B e Rubro desarma. Segure E na área por 2,5 s. Depois de armar, o prazo é de 30 s. Primeiro a cinco rounds |

Mata-mata, Dominação e Futebol armado têm retorno após três segundos e tempo de cinco minutos. No empate, a partida continua até alguém assumir a liderança.

- Cada operador começa com 150 PV. **H** usa o kit para recuperar até 55 PV em 2,4 segundos. Dano interrompe o curativo. Há um kit por vida.
- Na loja, marque uma favorita na estrela ou repita a última arma selecionada. **Presentear** envia uma primária ao aliado elegível mais perto na área de compra. **J** solta a primária e **F** recolhe a arma no chão.
- No celular, escolha a mão dominante, o tamanho dos botões e a redução da sensibilidade perto de inimigos visíveis em **Ajustes**. A assistência só funciona em partidas locais.
- O histórico de vitórias é local ao dispositivo. As vitórias na sala online valem para a sessão atual e não verificam identidade.

## Servidor de partida opcional

O serviço Node funciona no modo original por padrão. Para usar autoridade no servidor, configure a variável de ambiente no processo Node com o caminho do executável Windows gerado na mesma revisão do cliente. Cada partida usa um processo Unity em segundo plano. A sala só começa quando o servidor e os clientes ficam prontos. O limite padrão é de duas partidas simultâneas.

```powershell
Set-Location deploy/online
npm ci
$env:WARGRID_SERVER='D:/WargridDev/BuildUnity/Windows/Wargrid.exe'
$env:WARGRID_MAX_MATCHES='2'
node server.js
```

O serviço escuta no endereço de loopback. O proxy do cliente Web deve encaminhar /play para a mesma porta. A imagem Linux de produção contém o serviço Node e o cliente WebGL. Ela não inclui o executável Windows. O modo dedicado exige uma máquina compatível com o executável. A retomada funciona na mesma aba e depende da sala continuar em memória.

Para testar as salas sem o processo Unity, execute `npm test` sem WARGRID_SERVER. Com WARGRID_SERVER definido, execute `node --test session.test.js` para testar o processo dedicado, a retomada e a compra.

### Replay e comunicação

- Na tela inicial, alterne o operador, ative ou desative o replay e escolha o clima do treino. No ciclo automático, os rounds alternam entre dia, chuva e noite. O treinamento livre também permite fixar o clima. Caixotes absorvem o primeiro impacto e garrafas estouram quando atingidas. Ambos voltam no round seguinte.
- A câmera registra os últimos dois segundos da sua visão em memória. Após uma eliminação, o replay termina com uma imagem do adversário, se ele ainda estiver vivo. Espaço, clique ou toque pula a reprodução. O replay não pausa a partida e não envia vídeo pela rede.
- Na LAN, Enter abre o chat e envia a mensagem. Na Web, use T para a equipe ou Y para todos. Esc fecha o campo. Na sala, use o campo abaixo das equipes.
- A voz na Web começa desligada. Cada colega precisa ativar o microfone. O áudio usa WebRTC direto entre colegas da mesma equipe. Uma rede que bloqueie a conexão direta pode impedir a voz. Não há serviço TURN integrado. Use localhost ou HTTPS.
- O servidor organiza as equipes antes de iniciar, preserva o anfitrião e troca jogadores para reduzir a diferença de pontuação. Convidados têm peso de 1000 pontos. Os nomes, abates e danos do MVP aparecem no encerramento de cada round.

### Conta, amigos e partidas

O lobby Web permite jogar como convidado ou abrir **Minha conta** e cadastrar o nick escolhido. Use HTTPS ou localhost. A sessão expira em 24 horas ou quando o serviço reinicia. Os dados de perfil, amizades e partidas usam SQLite no caminho indicado por `WARGRID_DB` (padrão local `./data/players.sqlite`). Use Node 22.13 ou superior. Configure armazenamento persistente e backups antes da publicação. O servidor atual roda em uma única máquina. O Dockerfile da raiz exige montagem persistente em `/data` para preservar o banco ao trocar a máquina.

A outra pessoa aceita uma solicitação no painel de amigos. Para convidar, abra uma sala e use **Convidar** no mesmo painel. As cores de operador e arma entram na partida seguinte. Inspecione a arma com **I** no teclado. Correr, atirar ou mirar interrompe a inspeção.

Somente o servidor dedicado contabiliza XP e histórico. Vitória vale 120 XP, derrota vale 55 XP e o MVP vencedor do último round recebe mais 25 XP. Cada 500 XP sobem um nível. O ranking usa partidas competitivas públicas com contas, equipes completas e equilibradas e sem bots. Começa em 1000 pontos e soma 18 por vitória ou desconta 14 por derrota. O painel mostra os 12 resultados mais recentes e os 20 primeiros do ranking.

As patentes são Bronze abaixo de 1000, Prata a partir de 1000, Ouro a partir de 1150, Diamante a partir de 1300 e Elite a partir de 1500. Os níveis 2, 5 e 10 liberam Dourado, Jade e Ametista para a arma e o operador na Web. As cores são cosméticas e independem do saldo da conta.

### Servidor Linux na Fly.io

O Dockerfile da raiz mantém a simulação no navegador do anfitrião. A imagem alternativa em `deploy/Dockerfile.dedicated` roda o executável Linux sem interface gráfica. O limite inicial é de duas partidas por máquina. A imagem executa um teste local de Dominação com 32 conexões simuladas durante a construção.

Use o Unity do projeto com Web Build Support e Linux Build Support (Mono). Compile o cliente e o servidor na mesma revisão. Na raiz do repositório, execute em PowerShell

```powershell
./deploy/Web.ps1
./deploy/Dedicated.ps1
```

O segundo comando monta o contexto em `Unity/Builds/Dedicated`. Para testar a imagem em uma máquina com Docker, execute `docker build -t wargrid-dedicated Unity/Builds/Dedicated` e `docker run --rm -p 8080:8080 wargrid-dedicated`. Abra `http://localhost:8080` e confira se a sala exibe **Servidor dedicado**.

A opção `./deploy/Dedicated.ps1 -Publish` recompila o servidor e publica no app configurado no fly.toml com 2048 MB de memória e um volume de 1 GB em `/data` para o banco de jogadores. Substituir a máquina encerra as salas em andamento e pode alterar o custo. Uma publicação posterior pelo Dockerfile da raiz voltará ao modo hospedado pelo navegador.
