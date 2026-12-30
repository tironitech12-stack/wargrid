import {randomInt} from 'node:crypto'
import {WebSocketServer,WebSocket} from 'ws'

const rooms=new Map()
const server=new WebSocketServer({host:'127.0.0.1',port:Number(process.env.PORT||8090),path:'/play',maxPayload:16384,perMessageDeflate:false})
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
  const players=room.players.map(p=>({nick:p.nick,ready:p.ready}))
  room.players.forEach((p,i)=>send(p,{room:room.code,public:room.public,players,me:i,message}))
}
function reset(room,message){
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
  p.room=null
  room.players.splice(room.players.indexOf(p),1)
  if(!room.players.length){rooms.delete(room.code);return}
  if(room.phase==='lobby')roster(room)
  else if(room.phase==='result'){
    if(room.players.every(x=>x.returned))reset(room,'Nova rodada disponível.')
    else for(const x of room.players)if(x.returned)send(x,{waiting:room.players.filter(y=>!y.returned).length})
  }else if(room.phase==='loading'||p.slot===0||!room.players.some(x=>x.slot%2===1))reset(room,'Partida interrompida. A sala continua aberta.')
  else send(room.players[0],Buffer.from([12,p.slot]))
}
function command(p,m){
  const room=p.room
  if(!room){
    if(m.type==='list'){
      const available=Array.from(rooms.values())
        .filter(r=>r.public&&r.phase==='lobby'&&r.players.length<32)
        .map(r=>({code:r.code,count:r.players.length}))
        .sort((a,b)=>b.count-a.count)
      return send(p,{available})
    }
    if(!['create','join','quick'].includes(m.type))return
    const nick=typeof m.nick==='string'?m.nick.normalize('NFC').trim():''
    if(!/^[\p{L}\p{N}_-]{3,14}$/u.test(nick))return error(p,'Use 3 a 14 letras, números, _ ou - no nick.')
    let r
    if(m.type==='quick'){
      for(const candidate of rooms.values()){
        if(!candidate.public||candidate.phase!=='lobby'||candidate.players.length>=32)continue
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
    if(r.players.length>=32)return error(p,'Sala cheia. Limite de 32 jogadores.')
    if(r.players.some(x=>x.nick.toLowerCase()===nick.toLowerCase()))return error(p,'Nick em uso nesta sala.')
    p.nick=nick;p.ready=false;p.room=r
    r.players.push(p);roster(r)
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
  if(m.type==='ready'){p.ready=!p.ready;roster(room);return}
  if(m.type!=='start'||p!==room.players[0])return
  if(room.players.length<2||room.players.some((x,i)=>i&&!x.ready))return error(p,'Aguarde pelo menos um adversário e todos os convidados prontos.')
  room.phase='loading';room.deadline=Date.now()+60000
  const names=room.players.map(x=>x.nick)
  room.players.forEach((x,i)=>{
    x.slot=i;x.loaded=x.returned=false
    send(x,{start:names,id:i})
  })
}
function frame(p,b){
  const r=p.room
  if(!r)return
  if(r.phase==='loading'&&b.length===1&&b[0]===5){
    p.loaded=true
    if(r.players.every(x=>x.loaded)){
      r.phase='playing';r.deadline=Date.now()+30000
      for(const x of r.players)send(x,Buffer.from([11]))
    }
    return
  }
  if(r.phase!=='playing')return
  if(p.slot===0){
    if(b[0]!==3||b.length<90||b[9]>1||(++p.states>30&&!b[9]))return
    r.deadline=Date.now()+30000
    for(const x of r.players)if(x!==p&&(b[9]||x.bufferedAmount<65536))send(x,b)
    if(b[9]){r.phase='result';r.deadline=Date.now()+60000}
  }else if(b.length===20&&b[0]===2&&b[19]<4){
    for(const offset of [1,5,9,13])if(!(Math.abs(b.readFloatLE(offset))<=100000))return
    if(r.players[0].bufferedAmount<131072)send(r.players[0],Buffer.concat([Buffer.from([2,p.slot]),b.subarray(1)]))
  }
}
server.on('connection',(p,req)=>{
  const {origin,host}=req.headers
  const local=/^(127\.0\.0\.1|localhost)(:\d+)?$/.test(host)&&origin==='http://'+host
  if(server.clients.size>512||origin&&!local&&origin!=='https://'+host){p.close(1008);return}
  p.alive=true;p.states=p.messages=p.commands=0
  p.on('pong',()=>p.alive=true)
  p.on('close',()=>leave(p))
  p.on('error',()=>p.terminate())
  p.on('message',(data,binary)=>{
    if(++p.messages>200){p.close(1008);return}
    if(binary)return frame(p,data)
    if(data.length>512||++p.commands>12)return
    let m
    try{m=JSON.parse(data.toString())}catch{return}
    if(m&&typeof m==='object')command(p,m)
  })
})
setInterval(()=>{
  for(const p of server.clients)p.states=p.messages=p.commands=0
  for(const r of rooms.values())if(r.phase!=='lobby'&&Date.now()>r.deadline)reset(r,'Tempo de espera encerrado.')
},1000).unref()
setInterval(()=>{
  for(const p of server.clients){
    if(!p.alive){p.terminate();continue}
    p.alive=false;p.ping()
  }
},20000).unref()
server.on('listening',()=>console.log('Wargrid ready'))
