import test from 'node:test'
import assert from 'node:assert/strict'
import {spawn} from 'node:child_process'
import {once} from 'node:events'
import WebSocket from 'ws'

for(const format of process.env.WARGRID_SERVER?[0,1,2,3,4,5,6]:[2])
test('reserva, retomada e autoridade de simulação no modo '+format,{timeout:60000},async t=>{
  const clients=[]
  let url=process.env.TEST_WS
  if(!url){
    const proc=spawn(process.execPath,['server.js'],{cwd:new URL('.',import.meta.url),env:{...process.env,WARGRID_DB:':memory:',PORT:'18091'}})
    t.after(()=>proc.kill())
    await once(proc.stdout,'data')
    url='ws://127.0.0.1:18091/play'
  }
  t.after(()=>clients.forEach(c=>c.terminate()))
  async function open(){
    const c=new WebSocket(url)
    c.inbox=[]
    c.on('message',(b,bin)=>c.inbox.push(bin?b:JSON.parse(b)))
    c.sendJSON=obj=>c.send(JSON.stringify({revision:114,...obj}))
    c.read=async check=>{
      const until=Date.now()+42000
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
  const host=await open(),guest=await open()
  clients.push(host,guest)
  host.sendJSON({type:'create',nick:'Alfa',reconnect:true})
  const code=(await host.read(m=>m.room)).room
  guest.sendJSON({type:'join',nick:'Bravo',code,reconnect:true})
  await guest.read(m=>m.room)
  for(const mode of format===2?[1,3,4,5,6,0,2]:[format]){
    host.sendJSON({type:'mode',mode})
    await guest.read(m=>m.mode===mode)
  }
  if(format===2){
    host.sendJSON({type:'fill',count:32})
    assert.match((await host.read(m=>m.error)).error,/limite/)
  }
  host.sendJSON({type:'fill',count:4})
  await host.read(m=>m.fill===4)
  guest.sendJSON({type:'ready'})
  await host.read(m=>m.players?.[1]?.ready)
  host.sendJSON({type:'start'})
  const config=await guest.read(m=>m.start)
  assert.equal(config.mode,format)
  assert.deepEqual(config.start,['Alfa','Bravo','BOT 3','BOT 4'])
  assert.equal(config.id,process.env.WARGRID_SERVER?129:1)
  await host.read(m=>m.start)
  host.send(Buffer.from([5]));guest.send(Buffer.from([5]))
  await host.read(b=>b[0]===11);await guest.read(b=>b[0]===11)
  if(!process.env.WARGRID_SERVER){
    assert.deepEqual(await host.read(b=>b[0]===16),Buffer.from([16,2,1]))
    assert.deepEqual(await host.read(b=>b[0]===16),Buffer.from([16,3,1]))
  }
  guest.terminate()
  await new Promise(resolve=>setTimeout(resolve,250))
  const back=await open()
  clients.push(back)
  back.sendJSON({type:'resume',ticket:config.ticket})
  const resumed=await back.read(m=>m.resumed)
  assert.notEqual(resumed.ticket,config.ticket)
  const extra=await open()
  clients.push(extra)
  extra.sendJSON({type:'resume',ticket:config.ticket})
  assert.match((await extra.read(m=>m.error)).error,/Reserva/)
  if(!process.env.WARGRID_SERVER){
    assert.deepEqual(await host.read(b=>b[0]===16),Buffer.from([16,1,1]))
    assert.deepEqual(await host.read(b=>b[0]===16),Buffer.from([16,1,0]))
  }
  if(!process.env.WARGRID_SERVER){
    const state=Buffer.alloc(160);state[0]=3;host.send(state)
    assert.deepEqual(await back.read(m=>m[0]===3),state)
  }else{
    back.send(Buffer.from([15,64,1,0]))
    await back.read(b=>{
      if(b[0]!==3)return false
      let i=59
      for(let j=0;j<16;j++)if(b[i++])i+=6
      return b.readUInt16LE(i+11)===150&&b[i+13]===100
    })
    await host.read(b=>b[0]===3&&b.readFloatLE(1)>0)
  }
  const replacement=await open()
  clients.push(replacement)
  const closed=new Promise(resolve=>back.once('close',resolve))
  replacement.sendJSON({type:'resume',ticket:resumed.ticket,fresh:true})
  const restored=await replacement.read(m=>m.resumed)
  assert.notEqual(restored.ticket,resumed.ticket)
  assert.deepEqual(restored.start,config.start)
  assert.equal(restored.mode,format)
  await replacement.read(m=>m[0]===11)
  await closed
  replacement.sendJSON({type:'leave'})
  await host.read(m=>m.reset)
})
