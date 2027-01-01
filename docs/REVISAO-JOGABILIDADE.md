# Wargrid | Revisão de combate e apresentação

Escopo da análise — versão Unity, regras portáteis e capturas de QA de 31/12/2026 (campo e squad). As metas abaixo são propostas para testes. Não houve medição em aparelho, partida online ou comparação instrumental com Free Fire.

O [Contra Squad apresentado pela Garena](https://ff.garena.com/id/article/67/) é uma referência útil pelo combate rápido 4×4 com economia. A [atualização de HUD](https://ff.garena.com/pt/article/1509/) também documenta layouts prontos e botões personalizáveis. São referências de design, sem pressupor que todos os eventos ou versões usem as mesmas regras.

## 1. Resposta no celular

- Match.cs:56 fixa 30 FPS no celular. Scenery.cs:59–66 reduz qualidade abaixo de 24 FPS e considera acima de 28 suficiente para subir após três amostras. Com um seletor de 60 FPS isolado, 35 FPS ainda seriam classificados como bons. Vincular os dois limites à meta escolhida. Manter 30 como opção econômica e oferecer 60 em aparelhos capazes.
- Comparar dez minutos por perfil no mesmo percurso com bots, fumaça e combate próximo. Registrar tempo de quadro mediano e p95, travamentos e queda de desempenho entre os primeiros e últimos dois minutos. A 60 FPS há 16,7 ms por quadro, contra 33,3 ms a 30. Isso não mede por si só a latência de toque.
- Interface.cs:97–120 soma deslocamentos de câmera, tiro e mira. Dois dedos arrastando juntos podem acelerar ou anular a rotação. Reproduzir com arrastos simultâneos em sentidos iguais e opostos. Testar um dedo responsável pela câmera até ser solto, mantendo disparo e mira ativos. Verificar se a transição ocorre sem salto.
- Scenery.cs desativa o freio de mira em LAN e web. Explicar isso no ajuste para evitar que a diferença em relação ao treino pareça falha de sensibilidade.

## 2. Ritmo e decisões

- GameModes.cs:47 e Rules.cs:70–86 fazem o Casual exigir cinco vitórias e permitem 120 s por rodada. Um 5×4 pode consumir 18 minutos só de relógio, sem empates. Experimentar no Casual 4×4, quatro vitórias e 75 s por rodada. Um 4×3 teria até 8 min 45 s de relógio, sem empates. Preservar o Competitivo.
- Começar pelo campo e duas rotas laterais com cobertura. Medir primeiro contato, primeira morte, espera após morrer e empates. Alvo inicial de contato entre 8 e 15 s. Se houver tiros na base, corrigir linhas de visão antes de aumentar a velocidade. Comparar os lados invertendo as equipes.
- A loja permite compras por 15 s após o início perto da base. Testar recompra com um toque e conferir quanto tempo sobra para usar rifles após duas derrotas. Rever a troca de bases no modo curto, pois o marco de nove rodadas descrito no README chega tarde.
- Match.cs:744–760 usa deslocamento lateral senoidal em combate próximo e pausa a cada múltiplo de cinco balas restantes. Testar bots que escolham entre recuar, avançar e sair de cobertura conforme vida, recarga e posição dos colegas. Comparar mortes repetidas no mesmo corredor e tempo exposto ao recarregar.

## 3. Leitura visual

- Em campo.png a rede branca, janelas e alvenaria disputam atenção com as figuras nas laterais. Em squad.png mochilas e camisetas têm valores de luminosidade próximos aos do piso. Preservar a luz quente e a identidade do bairro. Reduzir contraste de detalhes distantes, variar o acabamento de tecido e mochila e testar luz de preenchimento suave no personagem. Evitar contornos visíveis através de paredes.
- Scenery.cs desliga sombras no Baixo. Verificar se os pés parecem flutuar e testar sombra de contato simples nesse perfil. Conferir escadas e saltos. Comparar o custo na GPU antes de habilitar.
- Capturar o mesmo enquadramento a 10, 25 e 40 m, em sol e sombra, com HUD real. Mostrar cada cena por um segundo em tela de celular e medir acertos ao localizar o rival. Separar o teste de identificação de equipes do teste de visibilidade.
- Interface.cs:27–39 oferece posições fixas, espelhamento e escala global de 80% a 105%. Criar dois layouts iniciais para dois e três dedos, ajuste individual de tamanho, posição e opacidade, restauração e validação de sobreposição na área segura. Testar correr, mirar, atirar e pular em sequência sem perder o alvo.

## Ordem de execução

Primeiro registrar uma partida de referência e reproduzir o conflito de toque. Depois comparar os perfis de FPS e testar o Casual curto com o mapa atual. Avaliar iluminação no mesmo percurso antes de investir em novos modelos. Rodar cada alteração separadamente para identificar o que trouxe ganho.

## Verificação

PowerShell 7 executou tests/UnityRules.ps1 com aprovação dos cenários de AK-47, Glock-18, MP7, rodadas e vitória por cinco pontos. O teste de execução inicialmente recusou o build Windows por ser anterior a Checks.cs. As capturas anteriores documentam composição visual e não validam o código atual.
