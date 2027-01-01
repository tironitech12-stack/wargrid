import {spawn} from 'node:child_process'
import {randomBytes,randomInt} from 'node:crypto'
import {WebSocketServer,WebSocket} from 'ws'

import {identify,profile,reserved,record,reservedLook,skill,balanceTeams} from './accounts.js'
const capacity=r=>r.mode===2?4:r.fill===64?64:32
const rooms=new Map()
const workers=new Map()
const seats=new Map()
const key=()=>randomBytes(24).toString('hex')
const authority=r=>r.worker||r.players[0]
function teamNames(r){
  const names=r.players.map(p=>p.nick)
  while(names.length<(r.fill||0))names.push("BOT "+(names.length+1))
  return names
}
function stopWorker(r){
  if(r.secret)workers.delete(r.secret)
  r.secret=null
  if(r.worker){r.worker.room=null;r.worker.close();r.worker=null}
  if(r.child){r.child.kill();r.child=null}
}
function dedicated(r){
  r.secret=key()
  workers.set(r.secret,r)
  const child=spawn(process.env.WARGRID_SERVER,['-batchmode','-nographics','-logFile','-','-wargridServer'],{
    windowsHide:true,stdio:'ignore',
    env:{...process.env,ASAAS_API_KEY:undefined,WARGRID_ROOM_KEY:r.secret,WARGRID_PORT:String(server.address().port)}
  })
  r.child=child
  const failed=()=>{if(r.child===child&&r.phase!=='result')reset(r,'Simulação encerrada. Tente outra partida.')}
  child.once('error',failed);child.once('exit',failed)
}
function suspend(p){
  const r=p.room
  if(r?.worker===p){if(r.phase!=='result')reset(r,'Servidor de partida desconectado.');return}
  if(!r||!p.ticket||r.phase!=='playing')return leave(p)
  if(p.mic)command(p,{type:'voice',enabled:false})
  seats.set(p.ticket,p)
  if(p!==authority(r))send(authority(r),Buffer.from([16,p.slot,1]))
  p.grace=setTimeout(()=>{seats.delete(p.ticket);leave(p)},60000)
}
function resume(p,token,fresh){
  if(typeof token!=='string'||token.length!==48)return error(p,'Reserva encerrada.')
  // The browser may reconnect before the relay detects the old socket closing.
  let old=seats.get(token)
  if(!old)for(const room of rooms.values()){
    old=room.players.find(x=>x.ticket===token)
    if(old)break
  }
  if(!old||!old.room||!['playing','result'].includes(old.room.phase))return error(p,'Reserva encerrada.')
  const r=old.room
  if(fresh&&!r.child&&old.slot===0)return error(p,'O navegador anfitrião encerrou a simulação.')
  const index=r.players.indexOf(old)
  if(index<0)return error(p,'Reserva encerrada.')
  clearTimeout(old.grace);seats.delete(token)
  for(const field of ['room','slot','nick','ready','loaded','returned','wins','canResume','account','appearance'])p[field]=old[field]
  old.room=null;r.players[index]=p;p.ticket=key()
  if(old.readyState===WebSocket.OPEN)old.terminate()
  if(p!==authority(r))send(authority(r),Buffer.from([16,p.slot,0]))
  send(p,{resumed:true,ticket:p.ticket,...(fresh?{start:r.names,id:p.slot+(r.child?128:0),mode:r.mode||0,looks:r.looks}:{})})
  if(fresh)send(p,Buffer.from([11]))
  if(r.finalState)send(p,r.finalState)
}
const server=new WebSocketServer({host:'127.0.0.1',port:Number(process.env.PORT||8090),path:'/play',maxPayload:32768,perMessageDeflate:false})
const send=(p,msg)=>{
  if(p.readyState===WebSocket.OPEN)p.send(Buffer.isBuffer(msg)?msg:JSON.stringify(msg))
}
const error=(p,message)=>send(p,{error:message})
const alphabet='ABCDEFGHJKLMNPQRSTUVWXYZ23456789'
function code(){
  let id
  do{id=Array.from({length:6},()=>alphabet[randomInt(alphabet.length)]).join('')}while(rooms.has(id))
  return id
}
function roster(room,message=''){
  if(room.phase==='lobby'){
    for(const p of room.players)p.power=skill(p.account)-1000
    balanceTeams(room.players)
  }
  const players=room.players.map(p=>({nick:p.nick,ready:p.ready,wins:p.wins||0}))
  room.players.forEach((p,i)=>send(p,{room:room.code,public:room.public,players,me:i,message,mode:room.mode||0,fill:room.fill||0,dedicated:!!process.env.WARGRID_SERVER}))
}
function reset(room,message){
  stopWorker(room);room.finalState=null
  room.players=room.players.filter(x=>{
    if(!x.grace)return true
    clearTimeout(x.grace);seats.delete(x.ticket);x.room=null;return false
  })
  if(!room.players.length){rooms.delete(room.code);return}
  room.phase='lobby'
  for(const p of room.players){
    p.ready=false
    send(p,{reset:true})
  }
  roster(room,message)
}
function leave(p){
  const room=p.room
  if(!room)return
  if(p.mic)command(p,{type:'voice',enabled:false})
  p.room=null
  room.players.splice(room.players.indexOf(p),1)
  if(!room.players.length){stopWorker(room);rooms.delete(room.code);return}
  if(room.phase==='lobby')roster(room)
  else if(room.phase==='result'){
    if(room.players.every(x=>x.returned))reset(room,'Nova rodada disponível.')
    else for(const x of room.players)if(x.returned)send(x,{waiting:room.players.filter(y=>!y.returned).length})
  }else if(room.phase==='loading'||(!room.worker&&p.slot===0)||[0,1].some(t=>!room.players.some(x=>x.slot%2===t)))reset(room,'Partida interrompida. A sala continua aberta.')
  else send(authority(room),Buffer.from([12,p.slot]))
}
function command(p,m){
  const room=p.room
  if(m.type==='ping'){send(p,{pong:true});return}
  if(m.type==='profile'&&!room){
    if(p.pending)return
    p.pending=true
    profile(m,p.address,(user,id,code)=>{
      const lobby=rooms.get(code)
      if(lobby?.phase!=='lobby'||!lobby.players.some(x=>x.account===user.id))return false
      let found=false
      for(const peer of server.clients)if(peer.profileId===id&&identify(peer.profileToken)?.id===id){
        send(peer,{invite:code,from:user.display});found=true
      }
      return found
    }).then(data=>{
      p.profileToken=data.token;p.profileId=identify(data.token)?.id
      send(p,{profile:data})
    }).catch(e=>send(p,{profileError:e.code?'Não foi possível salvar o perfil.':e.message})).finally(()=>{p.pending=false})
    return
  }
  if(!room){
    if(m.type==='worker'){
      const r=workers.get(m.secret)
      if(!r||r.worker||r.phase!=='loading')return p.close()
      workers.delete(m.secret);p.room=r;r.worker=p
      send(p,Buffer.concat([Buffer.from([10,128,r.mode||0]),Buffer.from(teamNames(r).join('\n'))]))
      return
    }
    if(m.type==='resume')return resume(p,m.ticket,m.fresh===true)
    if(m.type==='list'){
      const available=Array.from(rooms.values())
        .filter(r=>r.public&&r.phase==='lobby'&&r.players.length<capacity(r))
        .map(r=>({code:r.code,count:r.players.length,...(r.fill===64?{sp:true}:{}),...(r.mode?{mode:r.mode}:{})}))
        .sort((a,b)=>b.count-a.count)
      return send(p,{available})
    }
    if(!['create','join','quick'].includes(m.type))return
    if(m.revision!==114)return error(p,'Versão antiga do jogo. Atualize a página antes de entrar.')
    const user=identify(m.token)
    if(m.token&&!user)return error(p,'Sessão expirada. Entre novamente.')
    if(user&&[...rooms.values()].some(r=>r.players.some(q=>q.account===user.id)))return error(p,'A conta já está em uma sala.')
    const nick=user?user.display:typeof m.nick==='string'?m.nick.normalize('NFC').trim():''
    if(!/^[\p{L}\p{N}_-]{3,14}$/u.test(nick))return error(p,'Use 3 a 14 letras, números, _ ou - no nick.')
    if(!user&&reserved(nick))return error(p,'Nick cadastrado. Entre na sua conta.')
    p.account=user?.id;p.appearance=user?.look||0
    let r
    if(m.type==='quick'){
      for(const candidate of rooms.values()){
        if(!candidate.public||candidate.phase!=='lobby'||candidate.players.length>=capacity(candidate))continue
        if(candidate.players.some(x=>x.nick.toLowerCase()===nick.toLowerCase()))continue
        if(!r||candidate.players.length>r.players.length)r=candidate
      }
    }
    if(m.type==='join')r=rooms.get(m.code)
    else if(!r){
      if(rooms.size>=128)return error(p,'Servidor cheio. Tente novamente mais tarde.')
      r={code:code(),public:m.type==='quick',players:[],phase:'lobby'}
      rooms.set(r.code,r)
    }
    if(!r)return error(p,'Sala não encontrada. Confira o código.')
    if(r.phase!=='lobby')return error(p,'A partida já começou.')
    if(r.players.length>=capacity(r))return error(p,'Sala cheia. Limite de '+capacity(r)+' jogadores.')
    if(r.players.some(x=>x.nick.toLowerCase()===nick.toLowerCase()))return error(p,'Nick em uso nesta sala.')
    p.canResume=m.reconnect===true;p.nick=nick;p.ready=false;p.room=r
    r.players.push(p);roster(r)
    return
  }
  if(m.type==='chat'){
    if(!room.players.includes(p)||!['lobby','playing'].includes(room.phase)||typeof m.text!=='string')return
    const text=m.text.normalize('NFC').replace(/[\p{Cc}\p{Cf}]/gu,' ').trim()
    if(!text||text.length>140||Date.now()<(p.chatAt||0))return
    p.chatAt=Date.now()+650
    const team=room.phase==='playing'&&m.team!==false
    for(const x of room.players)if(!team||x.slot%2===p.slot%2)
      send(x,{chat:text,nick:p.nick,team})
    return
  }
  if(m.type==='voice'){
    if(room.phase!=='playing'||!room.players.includes(p))return
    const peers=room.players.filter(x=>x!==p&&x.slot%2===p.slot%2&&x.mic&&!x.grace)
    if(typeof m.enabled==='boolean'){
      if(!!p.mic===m.enabled)return
      p.mic=m.enabled
      for(const x of peers)send(x,{voice:true,peer:p.slot,joined:p.mic})
    }else if(p.mic&&typeof m.sdp==='string'&&m.sdp.length<=11500&&['offer','answer'].includes(m.kind)){
      const dest=peers.find(x=>x.slot===m.peer)
      if(dest)send(dest,{voice:true,peer:p.slot,kind:m.kind,sdp:m.sdp})
    }
    return
  }
  if(m.type==='leave'){leave(p);send(p,{left:true});return}
  if(m.type==='return'&&room.phase==='result'){
    p.returned=true
    const waiting=room.players.filter(x=>!x.returned).length
    if(!waiting)reset(room,'Nova rodada disponível.')
    else for(const x of room.players)if(x.returned)send(x,{waiting})
    return
  }
  if(room.phase!=='lobby')return
  if(m.type==='mode'&&p===room.players[0]){
    if(!Number.isInteger(m.mode)||m.mode<0||m.mode>6)return error(p,'Modo inválido.')
    if(m.mode===2&&room.players.length>4)return error(p,'Duelo aceita até quatro jogadores.')
    room.mode=m.mode
    room.fill=Math.min(room.fill||0,capacity(room))
    for(const player of room.players)player.ready=false
    roster(room);return
  }
  if(m.type==='fill'&&p===room.players[0]&&[0,4,8,16,32,64].includes(m.count)){
    if(m.count!==64&&room.players.length>32)return error(p,"Sala acima de 32 pessoas.")
    if(room.mode===2&&m.count>4)return error(p,'Bots acima do limite deste modo.')
    if((room.fill===64)!==(m.count===64))for(const member of room.players)member.ready=false
    room.fill=m.count;roster(room);return
  }
  if(m.type==='ready'){p.ready=!p.ready;roster(room);return}
  if(m.type!=='start'||p!==room.players[0])return
  if(room.players.length<2||room.players.some((x,i)=>i&&!x.ready))return error(p,'Aguarde pelo menos um adversário e todos os convidados prontos.')
  if(room.mode===2&&room.players.length===3&&!room.fill)return error(p,'Duelo exige 1×1 ou 2×2. Complete com um bot.')
  if(process.env.WARGRID_SERVER){
    if([...rooms.values()].filter(r=>r.child).length>=Number(process.env.WARGRID_MAX_MATCHES||2))
      return error(p,'Servidores ocupados. Aguarde uma vaga.')
    dedicated(room)
  }
  room.phase='loading';room.deadline=Date.now()+60000
  room.looks=room.players.map(x=>x.account?reservedLook(x.account):0)
  const names=room.names=teamNames(room)
  room.players.forEach((x,i)=>{
    x.mic=false;x.slot=i;x.loaded=x.returned=false
    x.ticket=x.canResume?key():null
    send(x,{start:names,looks:room.looks,mode:room.mode||0,id:i+(room.child?128:0),ticket:x.ticket})
  })
}
function frame(p,b){
  const r=p.room
  if(!r)return
  if(r.phase==='loading'&&b.length===1&&b[0]===5){
    p.loaded=true
    if(r.players.every(x=>x.loaded)&&(!r.child||r.worker?.loaded)){
      if(r.worker)send(r.worker,Buffer.from([11]))
      r.phase='playing';r.deadline=Date.now()+30000
      for(const x of r.players)send(x,Buffer.from([11]))
      for(let i=r.players.length;i<(r.fill||0);i++)send(authority(r),Buffer.from([16,i,1]))
    }
    return
  }
  if(r.phase!=='playing')return
  if(p===authority(r)){
    if(b[0]!==3||b.length<90||b[9]>1||(++p.states>30&&!b[9]))return
    r.time=b.readFloatLE(1)
    r.deadline=Date.now()+30000
    for(const x of r.players)if(x!==p&&(b[9]||x.bufferedAmount<65536))send(x,b)
    if(b[9]){
      r.finalState=b;r.phase='result';r.deadline=Date.now()+60000
      const winner=b.readInt32LE(14)
      if(r.worker)try{record(r,winner,b.readInt32LE(26),b.readInt32LE(30),b.readInt8(b.length-1))}
      catch{console.error('Falha ao registrar resultado da sala',r.code)}
      for(const x of r.players)if(x.slot%2===winner)x.wins=(x.wins||0)+1
    }
  }else if(b.length===4&&b[0]===15){
    if(++p.commands<=12)send(authority(r),Buffer.concat([Buffer.from([15,p.slot]),b.subarray(1)]))
  }else if(b.length===24&&Number.isFinite(b.readFloatLE(20))&&Math.abs(b.readFloatLE(20))<100000&&b[0]===2&&b[19]<12){
    for(const offset of [1,5,9,13])if(!(Math.abs(b.readFloatLE(offset))<=100000))return
    if(Math.abs(b.readFloatLE(1))>1.01||Math.abs(b.readFloatLE(5))>1.01||
       Math.abs(b.readFloatLE(13))>90||b.readFloatLE(9)<0||b.readFloatLE(9)>360)return
    if(Number.isFinite(r.time))b.writeFloatLE(Math.max(0,r.time-.16,Math.min(r.time,b.readFloatLE(20))),20)
    if(authority(r).bufferedAmount<131072)send(authority(r),Buffer.concat([Buffer.from([2,p.slot]),b.subarray(1)]))
  }
}
server.on('connection',(p,req)=>{
  const {origin,host}=req.headers
  const local=/^(127\.0\.0\.1|localhost)(:\d+)?$/.test(host)&&origin==='http://'+host
  if(server.clients.size>512||origin&&!local&&origin!=='https://'+host){p.close(1008);return}
  p.address=req.headers['x-real-ip']||req.socket.remoteAddress
  p.alive=true;p.signals=p.states=p.messages=p.commands=0
  p.on('pong',()=>p.alive=true)
  p.on('close',()=>suspend(p))
  p.on('error',()=>p.terminate())
  p.on('message',(data,binary)=>{
    if(++p.messages>200){p.close(1008);return}
    if(binary)return frame(p,data)
    if(data.length> (p.room?.fill===64?32768:14000))return
    let m
    try{m=JSON.parse(data.toString())}catch{return}
    if(!m||typeof m!=='object')return
    if(m.type==='voice'){if(++p.signals>36)return}
    else if(data.length>1024||++p.commands>12)return
    command(p,m)
  })
})
setInterval(()=>{
  for(const p of server.clients)p.signals=p.states=p.messages=p.commands=0
  for(const r of rooms.values())if(r.phase!=='lobby'&&Date.now()>r.deadline)reset(r,'Tempo de espera encerrado.')
},1000).unref()
setInterval(()=>{
  for(const p of server.clients){
    if(!p.alive){p.terminate();continue}
    p.alive=false;p.ping()
  }
},20000).unref()
server.on('listening',()=>console.log('Wargrid ready'))
