# Paraisópolis | Treino local e sala online

Em Configurar treino, selecione Paraisópolis e 32 × 32 para jogar com 63 bots. O modo Duelo mantém sua própria lotação. Na sala web, o anfitrião pode usar o seletor de mapa para mudar de Alto da Bola para Paraisópolis 32×32. A sala aceita até 64 conexões e completa com bots as vagas livres ao iniciar. A troca de mapa exige nova confirmação dos convidados. O Duelo e a LAN continuam com suas lotações originais. O site e o servidor precisam usar a nova versão juntos.

## Desenho da partida

A área entre muros mede aproximadamente 164 × 216 m. As duas bases ficam oito metros acima do campo. Cada descida percorre 24 m na horizontal, com inclinação de 18,4°. As saídas têm muros desencontrados para impedir uma linha de tiro direta entre bases. As travessas no topo e no pé das ladeiras permitem mudar de rota.

| Referência | Função na partida |
| --- | --- |
| Casa de Pedra, oeste | O arco identifica a passagem lateral atrás de A. |
| Campo inspirado no Palmeirinha | O gol e o alambrado situam o centro B. |
| Condomínio, leste | A torre branca com piscinas identifica o flanco de C. A quadra fica além do muro. |
| Bandeiras e fachadas comerciais | Marcam as descidas centrais. As casas abertas nas extremidades permitem contornar as lojas. |

As fotos 1 e 2 orientaram o contraste com o condomínio, a 3 orientou o horizonte de tijolos, a 4 o mosaico do arco e as demais as ladeiras, pintura, fios e toldos. A posição dos marcos foi adaptada para aproximar os tempos de chegada das equipes. Consulte a [Casa de Pedra de Estevão Silva](https://saopaulosecreto.com/gaudi-brasileiro-casa-de-pedra/) e a [história do Palmeirinha no Museu do Futebol](https://acervo.museudofutebol.org.br/pessoas-e-instituicoes/palmeirinha-de-paraisopolis/).

## Verificação

Execute o jogador Windows com `-batchmode -nographics -checkParaisopolis` para validar a lotação, as posições, a navegação até A, B e C, o dano e a volta ao mapa original. Na partida gráfica, confira o tempo até o primeiro encontro em cada flanco, congestionamento nas portas, visibilidade da torre e taxa de quadros com 63 bots.

## Rotas e pontos de orientação

As duas bases mantêm saídas protegidas. No modo clássico, sete corredores distribuem os bots a cada rodada. Ao encontrar o adversário, o bot volta a priorizar o combate. Os acessos em amarelo no radar indicam 16 escadas externas, quatro escadões e seis passarelas. A faixa abaixo do radar identifica o setor atual.

Cada ladeira tem seis travessias comerciais. As portas opostas dão acesso à rua paralela sem obrigar o jogador a voltar à base ou descer até o campo. No centro, quatro pontes ligam as lajes laterais acima do asfalto. Outras duas cruzam a rua no alto das ladeiras. Os telhados de zinco e as torres no horizonte são cenário.

Para repetir o teste gráfico, use `-batchmode -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -checkParaisopolis`. O teste percorre a malha de navegação, gera capturas junto ao executável e mede pelo menos 45 segundos de partida com 63 bots. O registro inclui chegadas ao vale aos 17 segundos, disparos, eliminações e média de quadros por segundo. Essa amostra não estabelece equilíbrio entre equipes ao longo de uma série de partidas.

## Atualização das travessas

O corredor do mirante tem uma pista curva em cada quadrante e muros de contenção. As garagens perto do campo oferecem acesso à cobertura. Nas partidas de Dominação e Mata-mata em Paraisópolis, quem reaparece tem 2,5 segundos de proteção contra disparos, encerrada ao atirar. Nas opções de treino há manhã, tarde, dia, noite, chuva e ciclo.

## Teste dedicado

Em deploy/online, defina WARGRID_SERVER com o caminho absoluto do jogador Windows atualizado. Execute `node --test load.test.js` para verificar, em localhost, 64 conexões WebSocket independentes, o recebimento de estados e o envio de comandos. O teste usa clientes de protocolo e uma instância real do servidor Unity. A medição gráfica com 63 bots é um teste separado.

Se a porta 18092 já estiver em uso, defina WARGRID_LOAD_PORT com outra porta livre antes do teste.

### Última verificação local
- O servidor dedicado recebeu 64 clientes de protocolo em Dominação. Cada cliente recebeu no mínimo 118 estados.
- A rodada gráfica de 45 segundos em 1280 × 720 obteve 57,9 FPS médios. Os 63 bots saíram da base. Aos 17 segundos havia 26 azuis e 27 rubros no vale.
- Os caminhos passaram nas quatro travessas, 16 escadas, quatro escadões, seis passarelas, 12 lojas e 192 combinações entre bases e objetivos. O teste das escadas não inclui os caracóis das garagens.
