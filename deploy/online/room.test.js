import test from 'node:test'
import assert from 'node:assert/strict'
import {spawn} from 'node:child_process'
import {once} from 'node:events'
import WebSocket from 'ws'

test('sala 16x16, comandos, estado, revanche e desconexões',{timeout:60000},async t=>{
  const clients=[]
  let url=process.env.TEST_WS
  if(!url){
    const proc=spawn(process.execPath,['server.js'],{cwd:new URL('.',import.meta.url),env:{...process.env,WARGRID_DB:':memory:',PORT:'18090'}})
    t.after(()=>proc.kill())
    await once(proc.stdout,'data')
    url='ws://127.0.0.1:18090/play'
  }
  t.after(()=>clients.forEach(c=>c.terminate()))
  async function open(){
    const c=new WebSocket(url)
    c.inbox=[]
    c.on('message',(b,bin)=>c.inbox.push(bin?b:JSON.parse(b)))
    c.sendJSON=obj=>c.send(JSON.stringify({revision:114,...obj}))
    c.read=async check=>{
      const until=Date.now()+10000
      while(Date.now()<until){
        while(c.inbox.length){
          const m=c.inbox.shift()
          if(check(m))return m
        }
        await new Promise(resolve=>setTimeout(resolve,10))
      }
      throw Error('Timeout '+check)
    }
    await once(c,'open')
    return c
  }
  const host=await open()
  clients.push(host)
  host.sendJSON({type:'create',nick:'Teste',revision:108})
  await host.read(m=>m.error?.includes('Versão antiga'))
  host.sendJSON({type:'create',nick:'m'})
  await host.read(m=>m.error)
  host.sendJSON({type:'create',nick:'Capitão'})
  const code=(await host.read(m=>m.room)).room
  host.sendJSON({type:'ping'})
  assert.equal((await host.read(m=>m.pong)).pong,true)
  if(!process.env.TEST_WS){
    const a=await open(),b=await open()
    try{
      a.sendJSON({type:'quick',nick:'Rápido1'})
      const pub=await a.read(m=>m.room)
      assert.notEqual(pub.room,code)
      assert.equal(pub.public,true)
      b.sendJSON({type:'list'})
      assert.deepEqual((await b.read(m=>m.available)).available,[{code:pub.room,count:1}])
      b.sendJSON({type:'quick',nick:'Rápido2'})
      assert.equal((await b.read(m=>m.room)).room,pub.room)
      const viewer=await open()
      try{
        viewer.sendJSON({type:'list'})
        assert.deepEqual((await viewer.read(m=>m.available)).available,[{code:pub.room,count:2}])
        b.sendJSON({type:'ready'})
        await a.read(m=>m.players?.[1]?.ready)
        a.sendJSON({type:'start'})
        await b.read(m=>m.start)
        viewer.sendJSON({type:'list'})
        assert.deepEqual((await viewer.read(m=>m.available)).available,[])
      }finally{viewer.close()}
      b.close()
      await a.read(m=>m.reset)
      assert.equal((await a.read(m=>m.room)).players.length,1)
    }finally{a.close();b.close()}
  }
  host.sendJSON({type:'start'})
  await host.read(m=>m.error)
  clients.push(...await Promise.all(Array.from({length:32},open)))
  const extra=clients[32]
  extra.sendJSON({type:'join',code,nick:'CAPITÃO'})
  await extra.read(m=>m.error?.includes('Nick'))
  const players=clients.slice(0,32)
  players.slice(1).forEach((c,i)=>c.sendJSON({type:'join',code,nick:'Teste'+i}))
  await host.read(m=>m.players?.length===32)
  host.sendJSON({type:'mode',mode:2})
  await host.read(m=>m.error?.includes('quatro'))
  extra.sendJSON({type:'join',code,nick:'Excedente'})
  await extra.read(m=>m.error?.includes('cheia'))
  host.sendJSON({type:'start'})
  await host.read(m=>m.error)
  async function start(){
    players.slice(1).forEach(c=>c.sendJSON({type:'ready'}))
    await host.read(m=>m.players?.length===32&&m.players.slice(1).every(x=>x.ready))
    host.sendJSON({type:'start'})
    const slots=await Promise.all(players.map(async c=>{
      const m=await c.read(x=>x.start)
      assert.equal(new Set(m.start).size,32)
      c.send(Buffer.from([5]))
      await c.read(x=>x[0]===11)
      return m.id
    }))
    assert.equal(new Set(slots).size,32)
    assert.equal(slots.filter(x=>x%2===1).length,16)
    assert.equal(slots.filter(x=>x%2===0).length,16)
  }
  await start()
  players[1].sendJSON({type:'chat',team:true,text:'Rubro avançando'})
  assert.equal((await players[3].read(m=>m.chat)).nick,'Teste0')
  players[1].sendJSON({type:'voice',enabled:true})
  players[3].sendJSON({type:'voice',enabled:true})
  players[2].sendJSON({type:'voice',enabled:true})
  await new Promise(resolve=>setTimeout(resolve,100))
  assert.ok(!players[2].inbox.some(m=>m.chat||m.voice))
  assert.ok(players[1].inbox.some(m=>m.voice&&m.peer===3)||players[3].inbox.some(m=>m.voice&&m.peer===1))
  players[1].send(Buffer.from([15,10,1,0]))
  assert.deepEqual(await host.read(m=>m[0]===15),Buffer.from([15,1,10,1,0]))
  const state=Buffer.alloc(4700);state[0]=3
  const input=Buffer.alloc(24);input[0]=2;input[19]=9
  for(const c of players.slice(1)){c.send(input);c.send(state)}
  const seen=new Set()
  for(let i=1;i<32;i++)seen.add((await host.read(x=>x[0]===2))[1])
  assert.equal(seen.size,31)
  for(let i=1;i<=15;i++){
    state[1]=i
    host.send(state)
    await new Promise(resolve=>setTimeout(resolve,67))
  }
  for(const c of players.slice(1)){
    for(let i=1;i<=15;i++)assert.equal((await c.read(x=>x[0]===3))[1],i)
  }
  state[9]=1;host.send(state)
  for(const c of players.slice(1))await c.read(x=>x[9]===1)
  players.forEach(c=>c.sendJSON({type:'return'}))
  for(const c of players)await c.read(m=>m.reset)
  await start()
  players[1].close()
  await host.read(m=>m[0]===12)
  host.close()
  const newRoom=await players[2].read(m=>m.players?.length===30)
  assert.equal(newRoom.room,code)
})
