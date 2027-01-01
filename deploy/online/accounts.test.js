import test from 'node:test'
import assert from 'node:assert/strict'
import {randomBytes} from 'node:crypto'
process.env.WARGRID_DB=':memory:'
const {profile,record,identify}=await import('./accounts.js')
test('Pix em centavos, por conta, com confirmação única',async t=>{
  const old=process.env.ASAAS_API_KEY
  process.env.ASAAS_API_KEY='mock'
  t.after(()=>{if(old===undefined)delete process.env.ASAAS_API_KEY;else process.env.ASAAS_API_KEY=old})
  const payment={id:'pay_1',checkoutSession:'session1',status:'RECEIVED',billingType:'PIX',value:9}
  t.mock.method(globalThis,'fetch',async(url,opts)=>{
    if(opts.method==='POST'){
      assert.equal(JSON.parse(opts.body).items[0].value,10)
      return Response.json({id:'session1'})
    }
    assert.ok(url.endsWith('payments?checkoutSession=session1'))
    return Response.json({data:[payment]})
  })
  const register=nick=>profile({action:'register',nick,password:randomBytes(16).toString('hex')},'pix')
  const {token}=await register('ContaPix')
  const request=(action,cents)=>profile({token,action,cents},'pix')
  await assert.rejects(request('deposit',500.1))
  assert.equal((await request('deposit',1000)).wallet.pending.cents,1000)
  await assert.rejects(request('deposit',1000))
  assert.equal((await request('pixStatus')).wallet.balance,0)
  const now=Date.now()
  t.mock.method(Date,'now',()=>now+12000)
  payment.value=10
  assert.equal((await request('pixStatus')).wallet.balance,1000)
  assert.equal((await request('pixStatus')).wallet.balance,1000)
  assert.equal((await register('OutraConta')).wallet.balance,0)
})
test('contas, amizades, convites, aparência e ranking dedicado',async()=>{
  const password=randomBytes(20).toString('hex')
  const request=(action,opts={},invite)=>profile({action,...opts},'localhost',invite)
  const first=await request('register',{nick:'Aurora',password})
  const second=await request('register',{nick:'Noite',password})
  await assert.rejects(request('register',{nick:'AURORA',password}))
  await assert.rejects(request('login',{nick:'Aurora',password:password+'x'}))
  const {token}=await request('login',{nick:'aurora',password})
  const opts={token,target:'Noite'}
  await request('friend',opts)
  await assert.rejects(request('invite',opts,()=>true))
  await request('friend',{token:second.token,target:'Aurora'})
  let delivered=false
  await request('invite',opts,(user,id)=>delivered=user.display==='Aurora'&&id===identify(second.token).id)
  assert.ok(delivered)
  assert.equal((await request('look',{token,look:33})).player.look,33)
  await assert.rejects(request('look',{token,look:15}))
  const room={public:true,players:[first,second].map((p,slot)=>({account:identify(p.token).id,slot}))}
  record(room,0,10,7)
  assert.equal((await request('read',{token})).history.length,0)
  room.worker=true
  record(room,0,10,7)
  const result=await request('read',{token})
  assert.equal(result.player.rating,1018)
  assert.equal(result.player.xp,120)
  assert.equal(result.history[0].blue,10)
  assert.equal(result.ranking[0].display,'Aurora')
  room.mode=5
  record(room,1,4,5)
  assert.equal((await request('read',{token})).player.rating,1018)
  await assert.rejects(request('look',{token,look:68}))
  for(let i=0;i<3;i++)record(room,0,5,2,0)
  const reward=await request('read',{token})
  assert.equal(reward.player.xp,610)
  assert.equal(reward.player.level,2)
  assert.equal(reward.player.next,390)
  assert.equal(reward.player.rank,'Prata')
  assert.equal((await request('look',{token,look:68})).player.look,68)
  await assert.rejects(request('look',{token,look:85}))
  await request('remove',opts)
  assert.equal((await request('read',{token})).friends.length,0)
  await request('logout',{token})
  assert.equal(identify(token),null)
})

test('equil�brio, patentes e recompensas sem alterar o anfitri�o',async()=>{
  const {balanceTeams,awards}=await import('./accounts.js')
  const roster=[300,-100,200,-200].map((power,id)=>({power,id}))
  balanceTeams(roster)
  assert.equal(roster[0].id,0)
  assert.equal(roster[0].power+roster[2].power,roster[1].power+roster[3].power)
  const ids=roster.map(p=>p.id)
  balanceTeams(roster)
  assert.deepEqual(roster.map(p=>p.id),ids)
  assert.equal(awards(0,990).rank,'Bronze')
  assert.equal(awards(499,1149).colors,4)
  assert.equal(awards(500,1150).rank,'Ouro')
  assert.equal(awards(2000,1300).colors,6)
  assert.equal(awards(4500,1500).colors,7)
})
