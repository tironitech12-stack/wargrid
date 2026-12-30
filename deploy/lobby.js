(() => {
  const root = document.createElement('section')
  root.id='wg-lobby'
  root.lang='pt-BR'
  root.hidden=true
  root.innerHTML=`
    <main>
      <header><b>WARGRID <em>///</em> ONLINE</b><button id="back">Voltar ao jogo</button></header>
      <article id="welcome">
        <small>ALTO DA BOLA &nbsp; / &nbsp; CORE WAR</small>
        <h1>Jogue com amigos</h1>
        <label for="nick">Seu nick</label>
        <input id="nick" placeholder="Escolha um apelido" maxlength="14" autocomplete="off" spellcheck="false">
        <p>3 a 14 letras, números, _ ou -</p>
        <div class="row"><button class="primary" id="quick">Partida rápida</button><button id="create">Criar sala privada</button></div>
        <p>A partida rápida busca uma sala pública ou abre uma nova.</p>
        <div class="divider">OU ENTRE POR CÓDIGO</div>
        <div class="row"><input id="code" maxlength="6" placeholder="CÓDIGO" aria-label="Código da sala" autocomplete="off"><button id="join">Entrar</button></div>
      </article>
      <article id="room" hidden>
        <div class="row"><div><small id="kind"></small><h1 id="pin"></h1></div>
          <button id="copy">Copiar convite</button></div>
        <div id="teams"></div>
        <div class="row"><strong id="count"></strong><button class="primary" id="ready"></button></div>
        <p>Times automáticos • Até 16 por lado. O anfitrião deve manter a aba ativa.</p>
      </article>
      <output role="status"></output>
    </main>`
  document.querySelector('#unity-fullscreen-container').append(root)
  const el=id=>root.querySelector('#'+id)
  const note=s=>root.querySelector('output').textContent=s
  const queue=[]
  let socket,room,active=false
  try{el('nick').value=localStorage.getItem('wg-nick')||''}catch{}
  const invite=new URLSearchParams(location.search).get('sala')
  if(invite)el('code').value=invite.toUpperCase().slice(0,6)
  function show(data=null,message=''){
    root.hidden=false
    document.exitPointerLock?.()
    room=data
    el('room').hidden=!data
    el('welcome').hidden=!!data
    el('back').textContent=data?'Sair da sala':'Voltar ao jogo'
    note(message)
    if(!data)return
    const {players,me}=data
    el('pin').textContent=data.room
    el('kind').textContent=data.public?'SALA PÚBLICA':'SALA PRIVADA'
    el('count').textContent=players.length+' / 32 jogadores'
    el('teams').replaceChildren()
    for(let team=0;team<2;team++){
      const list=document.createElement('div')
      const group=players.filter((_,i)=>i%2===team)
      const title=document.createElement('b')
      title.textContent=(team?'RUBRO':'AZUL')+'   '+group.length+'/16'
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
  function disconnect(){
    if(socket){socket.onclose=socket.onmessage=socket.onopen=null;socket.close();socket=null}
    active=false;room=null;queue.length=0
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
    if(m.error){note(m.error);return}
    if(m.reset){
      if(active){queue.length=0;queue.push(Uint8Array.of(13))}
      active=false;return
    }
    if(m.room){
      show(m,m.message)
      try{localStorage.setItem('wg-nick',m.players[m.me].nick)}catch{}
    }else if(m.start){
      active=true;root.hidden=true
      document.querySelector('#unity-canvas').focus()
      queue.push(Uint8Array.of(10,m.id,...new TextEncoder().encode(m.start.join('\n'))))
    }else if(m.waiting){
      el('ready').disabled=true;note('Aguardando retorno ao lobby • '+m.waiting)
    }
  }
  function connect(type){
    const nick=el('nick').value.trim(),code=el('code').value.trim().toUpperCase()
    if(!/^[\p{L}\p{N}_-]{3,14}$/u.test(nick))return note('Escolha um nick válido.')
    if(type==='join'&&code.length!==6)return note('Digite os seis caracteres do código.')
    disconnect()
    note('Conectando…')
    socket=new WebSocket((location.protocol==='https:'?'wss://':'ws://')+location.host+'/play')
    socket.binaryType='arraybuffer'
    socket.onopen=()=>send(JSON.stringify({type,nick,code}))
    socket.onmessage=receive
    socket.onclose=()=>fail('Conexão encerrada. Crie ou entre em uma sala.')
  }
  el('quick').onclick=()=>connect('quick')
  el('create').onclick=()=>connect('create')
  el('join').onclick=()=>connect('join')
  el('code').onkeydown=e=>{if(e.key==='Enter')connect('join')}
  el('ready').onclick=()=>command(room.me===0?'start':'ready')
  el('copy').onclick=async()=>{
    const link=location.origin+'/?sala='+room.room
    try{await navigator.clipboard.writeText(link);note('Convite copiado. Abra Jogar agora → Lobby online para entrar.')}
    catch{note(link)}
  }
  el('back').onclick=()=>{
    const inRoom=!!room
    disconnect()
    if(inRoom)show()
    else{root.hidden=true;queue.push(Uint8Array.of(14));document.querySelector('#unity-canvas').focus()}
  }
  window.WargridNet={queue,send,action(n){
    if(n===1){show();el('nick').focus()}
    if(n===2&&active){
      active=false;queue.length=0
      show(room,'Voltando ao lobby…');el('ready').disabled=true
      command('return')
    }
    if(n===3){disconnect();root.hidden=true}
    if(n===4)fail('Não foi possível sincronizar. Entre novamente.')
    if(n===5)send(Uint8Array.of(5))
  }}
})()
