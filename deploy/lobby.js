(() => {
  const root = document.createElement('section')
  root.id='wg-lobby'
  root.lang='pt-BR'
  root.hidden=true
  root.innerHTML=`
    <main>
      <header><b>WARGRID <em>///</em> ONLINE</b><button id="back">Voltar ao jogo</button></header>
      <details id="account"><summary>Minha conta · Pix · Amigos · Ranking</summary>
        <div id="signin"><p>Use o nick do lobby e uma senha de 10 a 96 caracteres.</p>
        <div class="row"><input id="password" type="password" autocomplete="current-password" maxlength="96" placeholder="Senha">
        <button id="login">Entrar</button><button id="register">Cadastrar</button></div></div>
        <div id="dashboard" hidden><div class="row"><strong id="stats"></strong><button id="logout">Sair da conta</button></div>
        <div class="wg-rank"><span id="rankBadge" aria-hidden="true">★</span><div><strong id="rankInfo"></strong><progress id="levelTrack" max="500"></progress></div></div>
        <p id="unlock"></p>
        <strong id="balance" aria-live="polite"></strong>
        <div id="depositForm"><div class="row">
        <input id="amount" inputmode="decimal" maxlength="7" aria-label="Valor da recarga em reais" placeholder="R$ 5,00 a R$ 1.000,00">
        <button id="deposit">Recarregar via Pix</button></div></div>
        <div id="pixPending" hidden><p>Aguardando pagamento · <a id="pixLink" style="color:#5ed5ed" target="_blank" rel="noopener noreferrer"></a></p>
        <button id="refreshPix">Verificar pagamento</button></div>
        <div class="row"><button id="armor"></button><button id="paint"></button></div>
        <div class="row"><input id="contact" maxlength="14" placeholder="Nick do amigo"><button id="add">Adicionar</button></div>
        <div id="friends"></div><div class="row"><section><small>HISTÓRICO</small><div id="history"></div></section>
        <section><small>RANKING COMPETITIVO</small><div id="ranking"></div></section></div>
        <p>XP em partidas dedicadas. Ranking em competitivo público com equipes iguais, contas cadastradas e sem bots.</p></div>
        <p id="notice" role="status"></p>
      </details>
      <article id="welcome">
        <small>ALTO DA BOLA E PARAISÓPOLIS • ATÉ 32×32</small>
        <h1>Jogue com amigos</h1>
        <label for="nick">Seu nick</label>
        <input id="nick" placeholder="Escolha um apelido" maxlength="14" autocomplete="off" spellcheck="false">
        <p>3 a 14 letras, números, _ ou -</p>
        <div class="row"><button class="primary" id="quick">Partida rápida</button><button id="create">Criar sala privada</button></div>
        <p>A partida rápida busca uma sala pública ou abre uma nova.</p>
        <div class="divider">OU ENTRE POR CÓDIGO</div>
        <div class="row"><input id="code" maxlength="6" placeholder="CÓDIGO" aria-label="Código da sala" autocomplete="off"><button id="join">Entrar</button></div>
        <div class="divider">SALAS PÚBLICAS ABERTAS</div>
        <div id="available"></div>
      </article>
      <article id="room" hidden>
        <div class="row"><div><small id="kind"></small><h1 id="pin"></h1></div>
          <button id="copy">Copiar convite</button></div>
        <div id="teams"></div>
        <div class="row"><strong id="count"></strong><button class="primary" id="ready"></button></div>
        <div class="row"><button id="mode">Competitivo</button><button id="district">Alto da Bola</button><button id="fill">Sem bots</button><span id="sessionInfo"></span></div>
        <p id="results"></p>
        <div id="roomLog" role="log"></div>
        <form id="roomTalk" class="row"><input id="roomText" maxlength="140" autocomplete="off" placeholder="Mensagem para a sala"><button>Enviar</button></form>
      </article>
      <output role="status"></output>
    </main>`
  document.querySelector('#unity-fullscreen-container').append(root)
  const el=id=>root.querySelector('#'+id)
  const note=s=>root.querySelector('output').textContent=s
  // Keep nick and room input out of Unity's canvas keyboard handlers.
  for(const event of ['keydown','keypress','keyup']){
    root.addEventListener(event,e=>e.stopPropagation())
  }
  const queue=[]
  let socket,room,active=false
  let profileSocket,authToken,profileData
  try{authToken=sessionStorage.getItem('wg-session')}catch{}
  try{el('nick').value=localStorage.getItem('wg-nick')||''}catch{}
  function remember(value){
    ticket=value
    try{
      if(value)sessionStorage.setItem('wg-return',value)
      else sessionStorage.removeItem('wg-return')
    }catch{}
  }
  let restore
  try{restore=sessionStorage.getItem('wg-return')}catch{}
  const invite=new URLSearchParams(location.search).get('sala')
  if(restore||(invite&&/^[A-Z2-9]{6}$/i.test(invite))||new URLSearchParams(location.search).get('online')==='1'){
    el('code').value=(invite||'').toUpperCase()
    // Wait for Unity before handing the keyboard to the lobby.
    const release=Uint8Array.of(13)
    queue.push(release)
    const loaded=setInterval(()=>{
      if(queue.includes(release))return
      clearInterval(loaded)
      if(restore&&(!invite||performance.getEntriesByType('navigation')[0]?.type==='reload')){
        ticket=restore;active=true;fresh=true;lost();return
      }
      show(null,invite?'Convite para '+el('code').value+' • Escolha seu nick e clique em Entrar.':'Escolha seu nick para jogar online.')
      el('nick').focus()
    },200)
  }
  let refresh,timeout
  function browse(){
    el('available').textContent='Buscando salas…'
    connect('list')
  }
  function renderRooms(rooms){
    const list=el('available')
    list.replaceChildren()
    if(!rooms.length)list.textContent='Nenhuma sala aberta. Use Partida rápida para abrir uma.'
    for(const {code,count,mode=0,sp=false} of rooms){
      const button=document.createElement('button')
      button.textContent=code+(sp?' · Paraisópolis':'')+' · '+modes[mode]+' · '+count+'/'+(mode===2?4:sp?64:32)+' · Entrar'
      button.onclick=()=>{el('code').value=code;connect('join')}
      list.append(button)
    }
  }
  function show(data=null,message=''){
    root.hidden=false
    document.exitPointerLock?.()
    room=data
    el('room').hidden=!data
    el('welcome').hidden=!!data
    el('back').textContent=data?'Sair da sala':'Voltar ao jogo'
    note(message)
    if(!data){if(!socket&&!active)browse();return}
    const {players,me}=data
    el('pin').textContent=data.room
    el('kind').textContent=(data.public?'SALA PÚBLICA':'SALA PRIVADA')+' · EQUIPES AUTOMÁTICAS'
    el('mode').disabled=me!==0
    el('mode').textContent=modes[data.mode||0]+(me===0?' »':'')
    const sp=data.fill===64
    const limit=data.mode===2?4:sp?64:32
    el('district').disabled=me!==0||data.mode===2||players.length>32
    el('district').textContent=(sp?'Paraisópolis 32×32':'Alto da Bola')+(me===0&&data.mode!==2?' »':'')
    el('fill').disabled=me!==0||sp
    el('fill').textContent=sp?(64-players.length)+' bots':data.fill?'Bots até '+data.fill/2+'×'+data.fill/2:'Sem bots'
    el('sessionInfo').textContent=data.dedicated?'Servidor dedicado':'Anfitrião mantém a aba ativa'
    const winners=players.filter(p=>p.wins>0).sort((a,b)=>b.wins-a.wins).slice(0,3)
    el('results').textContent=winners.length?'Vitórias nesta sala • '+winners.map(p=>p.nick+' ('+p.wins+')').join('   /   '):briefs[data.mode||0]
    el('count').textContent=players.length+' / '+limit+' jogadores'
    el('teams').replaceChildren()
    for(let team=0;team<2;team++){
      const list=document.createElement('div')
      const group=players.filter((_,i)=>i%2===team)
      const title=document.createElement('b')
      title.textContent=(team?'RUBRO':'AZUL')+'   '+group.length+'/'+(limit/2)
      list.append(title)
      group.forEach(({nick,ready},i)=>{
        const li=document.createElement('div'), badge=document.createElement('span')
        const id=i*2+team
        li.textContent=nick+(id===me?' (você)':'')
        badge.textContent=!id?'Anfitrião':ready?'Pronto':'Aguardando'
        if(ready||!id)badge.className='ok'
        li.append(badge);list.append(li)
      })
      el('teams').append(list)
    }
    el('ready').textContent=me===0?'Iniciar partida':players[me].ready?'Cancelar pronto':'Estou pronto'
    el('ready').disabled=me===0&&(players.length<2||!players.slice(1).every(x=>x.ready))
    if(!message&&me===0&&el('ready').disabled)note('Aguardando os convidados confirmarem.')
  }
  let fresh=false,ticket=null,retry=0,until=0,sent=0
  const samples=[]
  function resetLatency(){
    sent=0
    samples.length=0
    status.style.color='#fff'
  }
  const status=document.createElement('span')
  status.style.cssText='position:fixed;right:12px;bottom:8px;color:#fff;background:#14202dcc;font:12px sans-serif;padding:4px 8px;z-index:12;pointer-events:none'
  status.hidden=true;document.body.append(status)
  setInterval(()=>{
    status.hidden=!active
    if(!active){resetLatency();return}
    if(socket?.readyState!==1)return
    if(sent){
      status.textContent='Aguardando resposta…'
      status.style.color='#ffae63'
      return
    }
    sent=performance.now()
    command('ping')
  },2500)
  function lost(){
    resetLatency()
    stopVoice();closeTalk()
    if(!ticket||!active)return fail('Conexão encerrada.')
    if(!until)until=performance.now()+14500
    if(performance.now()>=until)return fail('Tempo de reconexão esgotado.')
    status.hidden=false;status.textContent='Reconectando…'
    clearTimeout(retry)
    retry=setTimeout(()=>{
      socket=new WebSocket((location.protocol==='https:'?'wss://':'ws://')+location.host+'/play')
      socket.binaryType='arraybuffer'
      socket.onopen=()=>send(JSON.stringify({type:'resume',ticket,fresh}))
      socket.onmessage=receive;socket.onclose=lost
    },650)
  }
  function disconnect(){
    closeTalk();stopVoice();overlay.hidden=true;log.replaceChildren();el("roomLog").replaceChildren()
    remember(null);fresh=false;until=0;clearTimeout(retry);status.hidden=true
    clearInterval(refresh);clearTimeout(timeout)
    if(socket){socket.onclose=socket.onmessage=socket.onopen=null;socket.close();socket=null}
    if(active)queue.length=0
    active=false;room=null
  }
  function send(data){
    if(socket?.readyState===1)socket.send(data)
  }
  const command=type=>send(JSON.stringify({type}))
  function fail(reason){
    disconnect()
    queue.push(Uint8Array.of(13))
    show(null,reason)
  }
  function receive({data}){
    if(typeof data!=='string'){
      if(!active)return
      const b=new Uint8Array(data)
      if(b[0]===3&&queue.at(-1)?.[0]===3)queue.pop()
      if(queue.length>4096)return fail('Conexão sobrecarregada. Entre de novo.')
      queue.push(b)
      return
    }
    const m=JSON.parse(data)
    clearTimeout(timeout)
    if(m.chat){line(m);return}
    if(m.voice){voiceSignal(m).catch(()=>dropPeer(m.peer));return}
    if(m.pong){
      if(!sent)return
      const ms=Math.round(performance.now()-sent)
      sent=0
      samples.push(ms)
      if(samples.length>8)samples.shift()
      const variation=Math.max(...samples)-Math.min(...samples)
      status.style.color=ms>160||variation>90?'#ffae63':ms>90?'#ffe099':'#8bf1ca'
      status.textContent=ms+' ms'+(samples.length>2?'  ·  variação '+variation+' ms':'')
      return
    }
    if(m.resumed){remember(m.ticket);until=0;fresh=false;status.textContent='Reconectado';if(!m.start)return}
    if(m.error&&until)return fail(m.error)
    if(m.available){renderRooms(m.available);return}
    if(m.error){if(!room)browse();note(m.error);return}
    if(m.reset){
      closeTalk();stopVoice();overlay.hidden=true;log.replaceChildren()
      remember(null)
      if(active){queue.length=0;queue.push(Uint8Array.of(13))}
      active=false;return
    }
    if(m.room){
      show(m,m.message)
      try{localStorage.setItem('wg-nick',m.players[m.me].nick)}catch{}
    }else if(m.start){
      overlay.hidden=false;el("roomLog").replaceChildren();
      remember(m.id===0?null:m.ticket);ticket=m.ticket;active=true;root.hidden=true
      document.querySelector('#unity-canvas').focus()
      queue.push(Uint8Array.of(17,...(m.looks||[])))
      queue.push(Uint8Array.of(10,m.id,m.mode||0,...new TextEncoder().encode(m.start.join('\n'))))
    }else if(m.waiting){
      el('ready').disabled=true;note('Aguardando retorno ao lobby • '+m.waiting)
    }
  }
  function connect(type){
    const nick=el('nick').value.trim(),code=el('code').value.trim().toUpperCase()
    if(type!=='list'&&!/^[\p{L}\p{N}_-]{3,14}$/u.test(nick))return note('Escolha um nick válido.')
    if(type==='join'&&code.length!==6)return note('Digite os seis caracteres do código.')
    disconnect()
    const listing=type==='list'
    if(!listing)note('Conectando…')
    timeout=setTimeout(()=>{
      if(listing){disconnect();el('available').textContent='Lista indisponível. Use o código ou Partida rápida.'}
      else fail('Conexão demorou demais. Tente novamente.')
    },20000)
    socket=new WebSocket((location.protocol==='https:'?'wss://':'ws://')+location.host+'/play')
    socket.binaryType='arraybuffer'
    socket.onopen=()=>{
      if(listing){command('list');refresh=setInterval(()=>command('list'),6000)}
      else send(JSON.stringify({type,nick,code,revision:114,reconnect:true,token:authToken}))
    }
    socket.onmessage=receive
    socket.onclose=()=>{
      if(listing){disconnect();el('available').textContent='Lista indisponível. Tente entrar novamente.'}
      else lost()
    }
  }
  el('quick').onclick=()=>connect('quick')
  el('create').onclick=()=>connect('create')
  el('join').onclick=()=>connect('join')
  el('code').onkeydown=e=>{if(e.key==='Enter')connect('join')}
  const modes=['Competitivo','Casual','Duelo','Mata-mata','Dominação','Futebol armado','Demolição']
  const briefs=['Vença 10 rounds.','Vença 4 rounds de 75 s.','1×1 ou 2×2 no campo. Vença 5 rounds.','30 abates por equipe. Retorno em 3 s.','Ocupe A, B e C até 100 pontos.','Marque 5 gols. E para chutar.','Azul arma em A ou B. Rubro desarma. Segure E por 2,5 s.']
  el('mode').onclick=()=>send(JSON.stringify({type:'mode',mode:((room.mode||0)+1)%modes.length}))
  el('district').onclick=()=>send(JSON.stringify({type:'fill',count:room.fill===64?0:64}))
  el('fill').onclick=()=>{
    const sizes=room.mode===2?[0,4]:[0,4,8,16,32]
    send(JSON.stringify({type:'fill',count:sizes[(sizes.indexOf(room.fill)+1)%sizes.length]}))
  }
  el('ready').onclick=()=>command(room.me===0?'start':'ready')
  el('copy').onclick=async()=>{
    const link=location.origin+'/?sala='+room.room
    try{await navigator.clipboard.writeText(link);note('Convite copiado. Envie o link aos seus amigos.')}
    catch{note(link)}
  }
  el('back').onclick=()=>{
    const inRoom=!!room
    disconnect()
    if(inRoom)show()
    else{root.hidden=true;queue.push(Uint8Array.of(14));document.querySelector('#unity-canvas').focus()}
  }
  const notice=text=>el('notice').textContent=text
  function rememberSession(value){
    authToken=value
    try{
      if(value)sessionStorage.setItem('wg-session',value)
      else sessionStorage.removeItem('wg-session')
    }catch{}
  }
  function profileAction(action,params={}){
    if(!window.isSecureContext)return notice('Abra o jogo em HTTPS para entrar.')
    const payload=JSON.stringify({type:'profile',action,...params,token:authToken})
    if(profileSocket?.readyState===1){profileSocket.send(payload);return}
    if(profileSocket?.readyState===0)return notice('Conectando…')
    profileSocket=new WebSocket((location.protocol==='https:'?'wss://':'ws://')+location.host+'/play')
    profileSocket.onopen=()=>profileSocket.send(payload)
    profileSocket.onclose=()=>notice('Conexão com o perfil encerrada. Abra a conta novamente.')
    profileSocket.onmessage=event=>{
      const m=JSON.parse(event.data)
      if(m.invite){
        el('account').open=true
        notice(m.from+' convidou você para a sala '+m.invite+' ')
        addButton(el('notice'),'Entrar na sala',()=>{
          if(room||active)return notice('Saia da partida atual antes de entrar.')
          el('code').value=m.invite;el('account').open=false;connect('join')
        })
        return
      }
      if(m.profileError){
        if(m.profileError.includes('novamente'))renderProfile({})
        return notice(m.profileError)
      }
      if(m.profile){renderProfile(m.profile);notice(m.profile.logout?'Sessão encerrada.':'')}
    }
  }
  function addButton(parent,label,fn){
    const b=document.createElement('button');b.textContent=label;b.onclick=fn;parent.append(b)
  }
  const reais=cents=>(cents/100).toLocaleString('pt-BR',{style:'currency',currency:'BRL'})
  el('deposit').onclick=()=>{
    const value=el('amount').value.trim()
    if(!/^\d{1,4}([.,]\d{1,2})?$/.test(value))return notice('Informe um valor em reais, como 10,00.')
    notice('Preparando Pix…')
    profileAction('deposit',{cents:Math.round(Number(value.replace(',','.'))*100)})
  }
  el('refreshPix').onclick=()=>profileAction('pixStatus')
  let pixTimer
  function renderProfile(data){
    clearTimeout(pixTimer)
    profileData=data
    rememberSession(data.token)
    const p=data.player
    el('signin').hidden=!!p;el('dashboard').hidden=!p;el('nick').readOnly=!!p
    if(!p)return
    const wallet=data.wallet
    el('balance').textContent=wallet?'Saldo · '+reais(wallet.balance):''
    el('depositForm').hidden=!wallet?.enabled||!!wallet.pending
    el('pixPending').hidden=!wallet?.pending
    if(wallet?.pending){
      el('pixLink').href=wallet.pending.url
      el('pixLink').textContent='Pagar '+reais(wallet.pending.cents)+' no Asaas ↗'
      if(el('account').open)pixTimer=setTimeout(()=>profileAction('pixStatus'),12000)
    }
    el('nick').value=p.display
    el('stats').textContent=p.display+' · Nível '+p.level+' · '+p.xp+' XP · '+p.wins+'/'+p.games+' vitórias · '+p.rating+' pts'
    el('rankBadge').dataset.rank=p.rank
    el('rankInfo').textContent='Patente · '+p.rank+'   /   '+p.next+' XP para o próximo nível'
    el('levelTrack').value=p.xp%500
    el('unlock').textContent='MVP do round final +25 XP · '+(p.level<2?'Dourado no nível 2':p.level<5?'Jade no nível 5':p.level<10?'Ametista no nível 10':'Todas as cores liberadas')
    const colors=['Original','Oliva','Gelo','Cobre','Dourado','Jade','Ametista']
    el('armor').textContent='Operador · '+colors[p.look>>4]
    el('paint').textContent='Arma · '+colors[p.look&15]
    el('history').textContent=data.history.map(h=>new Date(h.played).toLocaleDateString('pt-BR')+' · '+modes[h.mode]+' · '+(h.won?'V':'D')+' '+h.blue+'×'+h.red+' · +'+h.xp+' XP').join('\n')||'Sem partidas'
    el('ranking').textContent=data.ranking.map((r,i)=>(i+1)+' · '+r.display+' · '+r.rating).join('\n')||'Sem classificação'
    el('friends').replaceChildren()
    for(const f of data.friends){
      const row=document.createElement('div');row.className='row'
      const target=f.display
      row.textContent=target+(f.accepted?'':f.sent?' · Pendente':' · Solicitação')
      if(f.accepted)addButton(row,'Convidar',()=>profileAction('invite',{target,code:room?.room}))
      else if(!f.sent)addButton(row,'Aceitar',()=>profileAction('friend',{target}))
      addButton(row,'Remover',()=>profileAction('remove',{target}))
      el('friends').append(row)
    }
  }
  for(const action of ['login','register'])el(action).onclick=()=>{
    if(room)return notice('Entre na conta antes de abrir uma sala.')
    profileAction(action,{nick:el('nick').value,password:el('password').value});el('password').value=''
  }
  el('logout').onclick=()=>room?notice('Saia da sala primeiro.'):profileAction('logout')
  el('add').onclick=()=>profileAction('friend',{target:el('contact').value})
  el('armor').onclick=()=>profileAction('look',{look:(((profileData.player.look>>4)+1)%profileData.player.colors)*16+(profileData.player.look&15)})
  el('paint').onclick=()=>profileAction('look',{look:(profileData.player.look&240)|(((profileData.player.look&15)+1)%profileData.player.colors)})
  el('account').ontoggle=()=>{if(el('account').open&&authToken)profileAction('read')}
  if(authToken)profileAction('read')
  const overlay=document.createElement('aside')
  overlay.id='wg-talk';overlay.hidden=true
  overlay.innerHTML=`<div role="log"></div><div class="bar"><button id="talkBtn">T · Equipe</button><button id="micBtn">Voz desligada</button></div>
    <form hidden><button type="button">Equipe</button><input aria-label="Mensagem" maxlength="140" autocomplete="off"><button>Enviar</button><button type="button" aria-label="Fechar">×</button></form>`
  root.parentNode.append(overlay)
  const log=overlay.querySelector('[role=log]'),form=overlay.querySelector('form'),field=form.querySelector('input')
  const mic=overlay.querySelector('#micBtn'),channel=form.firstElementChild
  let teamChannel=true,stream=null,requestId=0
  const peers=new Map()
  function line(m){
    const target=active?log:el('roomLog')
    const row=document.createElement('div')
    row.textContent=(m.team?'[Equipe] ':'')+m.nick+' · '+m.chat
    if(m.team)row.style.color='#79e6ff'
    target.append(row)
    while(target.childElementCount>(active?4:12))target.firstChild.remove()
    target.scrollTop=target.scrollHeight
    if(active)setTimeout(()=>row.remove(),8000)
  }
  function say(text,team){
    text=text.trim()
    if(text)send(JSON.stringify({type:'chat',text,team}))
  }
  el('roomTalk').onsubmit=e=>{e.preventDefault();say(el('roomText').value,false);el('roomText').value=''}
  function openTalk(team){
    if(!active||!form.hidden)return
    teamChannel=team;channel.textContent=team?'Equipe':'Todos'
    form.hidden=false;document.exitPointerLock?.()
    queue.push(Uint8Array.of(18,1));field.focus()
  }
  function closeTalk(){
    if(form.hidden)return
    form.hidden=true;field.value=''
    if(active){queue.push(Uint8Array.of(18,0));document.querySelector('#unity-canvas')?.focus()}
  }
  overlay.querySelector('#talkBtn').onclick=()=>openTalk(true)
  form.lastElementChild.onclick=closeTalk
  form.onsubmit=e=>{e.preventDefault();say(field.value,teamChannel);closeTalk()}
  channel.onclick=()=>{teamChannel=!teamChannel;channel.textContent=teamChannel?'Equipe':'Todos';field.focus()}
  window.addEventListener('keydown',e=>{
    if(!active||e.ctrlKey||e.altKey||e.metaKey)return
    if(!form.hidden){
      e.stopImmediatePropagation()
      if(e.key==='Escape'){e.preventDefault();closeTalk()}
      return
    }
    if(!e.repeat&&(e.code==='KeyT'||e.code==='KeyY')){
      e.preventDefault();e.stopImmediatePropagation();openTalk(e.code==='KeyT')
    }
  },true)
  for(const type of ['keyup','keypress','mousedown','mouseup','touchstart','touchend'])overlay.addEventListener(type,e=>e.stopPropagation())
  function signal(data){send(JSON.stringify({type:'voice',...data}))}
  function dropPeer(id){
    const item=peers.get(id)
    if(!item)return
    peers.delete(id);item.pc.close();item.audio.remove()
  }
  function stopVoice(){
    requestId++
    if(stream&&active)signal({enabled:false})
    for(const id of peers.keys())dropPeer(id)
    stream?.getTracks().forEach(t=>t.stop());stream=null
    mic.textContent='Voz desligada';mic.classList.remove('on')
  }
  mic.onclick=async()=>{
    if(stream){stopVoice();return}
    const id=++requestId
    try{
      const capture=await navigator.mediaDevices.getUserMedia({audio:{echoCancellation:true,noiseSuppression:true},video:false})
      if(!active||id!==requestId){capture.getTracks().forEach(t=>t.stop());return}
      stream=capture
      capture.getAudioTracks()[0].onended=stopVoice
      mic.textContent='Microfone ligado';mic.classList.add('on');signal({enabled:true})
    }catch{line({nick:'Voz',chat:'Microfone indisponível. Verifique a permissão e o HTTPS.'})}
  }
  async function voiceSignal(m){
    if(!active||!stream)return
    if(m.joined===false){dropPeer(m.peer);return}
    if(m.kind==='answer'){
      const item=peers.get(m.peer)
      if(item)await item.pc.setRemoteDescription({type:'answer',sdp:m.sdp})
      return
    }
    dropPeer(m.peer)
    const pc=new RTCPeerConnection({iceServers:[]})
    const audio=document.createElement('audio')
    audio.autoplay=true;overlay.append(audio);peers.set(m.peer,{pc,audio})
    pc.ontrack=e=>{audio.srcObject=e.streams[0];audio.play().catch(()=>line({nick:'Voz',chat:'Clique no jogo para liberar o áudio.'}))}
    pc.onconnectionstatechange=()=>{
      if(pc.connectionState==='failed'&&peers.get(m.peer)?.pc===pc){
        dropPeer(m.peer);line({nick:'Voz',chat:'Não foi possível estabelecer uma conexão direta com um colega.'})
      }
    }
    for(const track of stream.getTracks())pc.addTrack(track,stream)
    if(m.kind==='offer')await pc.setRemoteDescription({type:'offer',sdp:m.sdp})
    await pc.setLocalDescription(m.kind==='offer'?await pc.createAnswer():await pc.createOffer())
    if(pc.iceGatheringState!=='complete')await new Promise(resolve=>{
      const timer=setTimeout(resolve,3500)
      pc.onicegatheringstatechange=()=>{if(pc.iceGatheringState==='complete'){clearTimeout(timer);resolve()}}
    })
    if(peers.get(m.peer)?.pc===pc)signal({peer:m.peer,kind:pc.localDescription.type,sdp:pc.localDescription.sdp})
  }
  window.addEventListener('pagehide',stopVoice)
  window.WargridNet={queue,send,action(n){
    if(n===1){show();el('nick').focus()}
    if(n===2&&active){
      closeTalk();stopVoice();overlay.hidden=true;log.replaceChildren()
      remember(null);active=false;queue.length=0
      if(room)show(room,'Voltando ao lobby…');else root.hidden=false;el('ready').disabled=true
      command('return')
    }
    if(n===3){disconnect();root.hidden=true}
    if(n===4)fail('Não foi possível sincronizar. Entre novamente.')
    if(n===5)send(Uint8Array.of(5))
  }}
})()
