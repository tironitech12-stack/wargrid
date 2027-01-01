import {test} from 'node:test'
import assert from 'node:assert/strict'
import {spawn} from 'node:child_process'
import {once} from 'node:events'
import {setTimeout as delay} from 'node:timers/promises'
import WebSocket from 'ws'

test('Dominação dedicada com 64 conexões simultâneas',{skip:!process.env.WARGRID_SERVER,timeout:100000},async t=>{
  const port=process.env.WARGRID_LOAD_PORT||'18092'
  const proc=spawn(process.execPath,['server.js'],{
    cwd:new URL('.',import.meta.url),env:{...process.env,WARGRID_DB:':memory:',PORT:port}
  })
  const clients=[]
  let timer
  t.after(async()=>{
    clearInterval(timer)
    for(const c of clients)c.terminate()
    await delay(300)
    proc.kill()
  })
  await Promise.race([once(proc.stdout,'data'),once(proc,'exit').then(([code])=>{throw Error('Servidor encerrou na porta '+port+' com código '+code)})])
  async function wait(check){
    for(let i=0;i<1200;i++){
      if(clients.some(c=>c.failure))throw Error(clients.find(c=>c.failure).failure)
      if(check())return
      await delay(30)
    }
    throw Error('Timeout '+check)
  }
  async function connect(i){
    const c=new WebSocket('ws://127.0.0.1:'+port+'/play')
    clients.push(c)
    c.frames=0
    c.command=m=>c.send(JSON.stringify({revision:114,...m}))
    c.on('message',(b,binary)=>{
      if(binary){
        if(b[0]===3){
          c.frames++
          c.time=b.readFloatLE(1)
          c.remaining=b.readFloatLE(5)
        }
        return
      }
      const m=JSON.parse(b)
      if(m.error||m.reset)c.failure=m.error||'Partida interrompida'
      if(m.room){
        c.room=m
        if(i&&!m.players[m.me].ready&&!c.confirmed){
          c.confirmed=true
          c.command({type:'ready'})
        }
      }
      if(m.start){c.start=m;c.send(Buffer.from([5]))}
    })
    await once(c,'open')
    c.command({type:i?'join':'create',nick:'Carga'+i,code:clients[0].room?.room})
    return c
  }
  const host=await connect(0)
  await wait(()=>host.room)
  host.command({type:'mode',mode:4})
  await wait(()=>host.room.mode===4)
  host.command({type:'fill',count:64})
  await wait(()=>host.room.fill===64)
  await Promise.all(Array.from({length:63},(_,i)=>connect(i+1)))
  await wait(()=>host.room.players.length===64&&host.room.players.slice(1).every(p=>p.ready))
  host.command({type:'start'})
  await wait(()=>clients.every(c=>c.frames>0))
  assert.equal(new Set(clients.map(c=>c.start.id)).size,64)
  for(const c of clients){
    assert.equal(c.start.mode,4)
    assert.ok(c.start.id>=128&&c.start.id<192)
    assert.ok(c.remaining>290)
    c.frames=0
  }
  timer=setInterval(()=>{
    for(const c of clients){
      const packet=Buffer.alloc(24)
      packet[0]=2
      packet.writeFloatLE(1,5)
      packet.writeFloatLE(c.start.id%2?180:0,9)
      packet.writeUInt16LE(8,17)
      packet.writeFloatLE(c.time,20)
      c.send(packet)
    }
  },50)
  await wait(()=>clients.every(c=>c.time>=5&&c.frames>=30))
  t.diagnostic('Mínimo de estados recebidos por jogador: '+Math.min(...clients.map(c=>c.frames)))
  if(process.env.WARGRID_TEST_PARALLEL==='1'){
    const before=host.frames
    const second=[]
    for(let n=0;n<2;n++){
      const c=new WebSocket('ws://127.0.0.1:'+port+'/play')
      second.push(c)
      t.after(()=>c.terminate())
      c.on('message',(data,binary)=>{
        if(binary){
          if(data[0]===3)c.remaining=data.readFloatLE(5)
          return
        }
        const m=JSON.parse(data)
        if(m.room)c.room=m
        if(m.start)c.send(Buffer.from([5]))
        if(m.error)host.failure=m.error
      })
      await once(c,'open')
      c.send(JSON.stringify({type:n?'join':'create',nick:'SalaB'+n,revision:114,code:second[0].room?.room}))
      await wait(()=>c.room)
    }
    assert.notEqual(second[0].room.room,host.room.room)
    second[1].send('{"type":"ready"}')
    await wait(()=>second[0].room.players[1]?.ready)
    second[0].send('{"type":"start"}')
    await wait(()=>second.every(c=>c.remaining>0)&&host.frames>before+3)
    assert.ok(second[1].remaining<200&&host.remaining>200)
    t.diagnostic('Duas salas dedicadas simultâneas com cronômetros independentes')
  }
})
