import {DatabaseSync} from 'node:sqlite'
import {randomBytes,scrypt,timingSafeEqual} from 'node:crypto'
import {promisify} from 'node:util'
import {mkdirSync} from 'node:fs'
import {dirname} from 'node:path'
const derive=promisify(scrypt)
const path=process.env.WARGRID_DB||'./data/players.sqlite'
if(path!==':memory:')mkdirSync(dirname(path),{recursive:true})
const db=new DatabaseSync(path)
db.exec(`
 PRAGMA journal_mode=WAL;
 PRAGMA busy_timeout=2000;
 CREATE TABLE IF NOT EXISTS pix(
 checkout TEXT PRIMARY KEY,player INTEGER NOT NULL,cents INTEGER NOT NULL,
 created INTEGER NOT NULL,payment TEXT UNIQUE,checked INTEGER DEFAULT 0);
 CREATE INDEX IF NOT EXISTS pix_player ON pix(player,created);
 CREATE TABLE IF NOT EXISTS players(
 id INTEGER PRIMARY KEY,nick TEXT UNIQUE,display TEXT,salt TEXT,hash TEXT,
 xp INTEGER DEFAULT 0,wins INTEGER DEFAULT 0,games INTEGER DEFAULT 0,rating INTEGER DEFAULT 1000,look INTEGER DEFAULT 0);
 CREATE TABLE IF NOT EXISTS history(
 id INTEGER PRIMARY KEY,player INTEGER,played INTEGER,mode INTEGER,blue INTEGER,red INTEGER,team INTEGER,won INTEGER,xp INTEGER,delta INTEGER);
 CREATE INDEX IF NOT EXISTS by_player ON history(player,id);
 CREATE TABLE IF NOT EXISTS contacts(a INTEGER,b INTEGER,sender INTEGER,accepted INTEGER DEFAULT 0,PRIMARY KEY(a,b));
`)
const sessions=new Map(), attempts=new Map()
const run=(sql,...args)=>db.prepare(sql).run(...args)
const one=(sql,...args)=>db.prepare(sql).get(...args)
const all=(sql,...args)=>db.prepare(sql).all(...args)
function check(condition,message){if(!condition)throw new Error(message)}
const minute=60000, creating=new Set()
async function asaas(route,body){
  try{
    const response=await fetch('https://api.asaas.com/v3/'+route,{
      method:body?'POST':'GET',body:JSON.stringify(body),redirect:'error',
      headers:{access_token:process.env.ASAAS_API_KEY,'User-Agent':'Wargrid/1.0','Content-Type':'application/json'},
      signal:AbortSignal.timeout(9000)
    })
    if(response.ok)return await response.json()
    console.warn('Asaas HTTP',response.status)
  }catch{}
  throw new Error('Asaas indisponível. Tente novamente em instantes.')
}
function pending(id){
  return one('SELECT * FROM pix WHERE player=? AND payment IS NULL AND created>? ORDER BY created DESC LIMIT 1',id,Date.now()-60*minute)
}
async function deposit(id,cents){
  check(process.env.ASAAS_API_KEY,'Pix indisponível.')
  check(Number.isSafeInteger(cents)&&cents>=500&&cents<=100000,'Informe de R$ 5,00 a R$ 1.000,00.')
  check(!creating.has(id)&&!pending(id),'Já existe uma recarga em andamento.')
  creating.add(id)
  try{
    const url=process.env.WARGRID_RETURN_URL||'https://wargrid.fly.dev/?online=1'
    const created=Date.now()
    const result=await asaas('checkouts',{billingTypes:['PIX'],chargeTypes:['DETACHED'],minutesToExpire:60,
      callback:{successUrl:url,cancelUrl:url,expiredUrl:url},
      items:[{name:'Recarga Wargrid',description:'Saldo em reais na conta Wargrid',quantity:1,value:cents/100}]})
    check(typeof result.id==='string'&&/^[\w-]+$/.test(result.id),'Checkout inválido.')
    run('INSERT INTO pix(checkout,player,cents,created) VALUES(?,?,?,?)',result.id,id,cents,created)
  }finally{creating.delete(id)}
}
async function reconcile(order){
  if(!run('UPDATE pix SET checked=? WHERE checkout=? AND payment IS NULL AND checked<?',
    Date.now(),order.checkout,Date.now()-10000).changes)return
  const result=await asaas('payments?checkoutSession='+encodeURIComponent(order.checkout))
  const paid=result.data?.find(p=>p.id&&p.checkoutSession===order.checkout&&p.billingType==='PIX'&&
    p.status==='RECEIVED'&&!p.deleted&&Number(p.value)===order.cents/100)
  // The unique payment ID and conditional update make the order itself the ledger entry.
  if(paid)run('UPDATE pix SET payment=? WHERE checkout=? AND payment IS NULL',paid.id,order.checkout)
}
if(process.env.ASAAS_API_KEY)setInterval(()=>{
  for(const order of all('SELECT * FROM pix WHERE payment IS NULL AND created>? AND checked<? ORDER BY checked LIMIT 5',
    Date.now()-1440*minute,Date.now()-minute)){
    reconcile(order).catch(()=>console.warn('Falha ao consultar Pix pendente'))
  }
},15000).unref()
function wallet(id){
  const order=pending(id)
  const {balance}=one('SELECT COALESCE(SUM(cents),0) balance FROM pix WHERE player=? AND payment IS NOT NULL',id)
  return {balance,enabled:!!process.env.ASAAS_API_KEY,
    pending:order&&{cents:order.cents,url:'https://asaas.com/checkoutSession/show?id='+order.checkout}}
}
export function identify(token){
  const entry=sessions.get(token)
  if(!entry||entry.expires<Date.now())return null
  return one('SELECT id,display,look FROM players WHERE id=?',entry.id)
}
// Preserve the host at index zero. Every swap strictly reduces the rating gap.
export function balanceTeams(a){
  if(a.length<3)return
  let gap=a.reduce((s,p,i)=>s+(i%2?-p.power:p.power),0)
  while(gap){
    let best=gap,left=-1,right=-1
    for(let i=2;i<a.length;i+=2)for(let j=1;j<a.length;j+=2){
      const next=gap+2*(a[j].power-a[i].power)
      if(Math.abs(next)<Math.abs(best)){best=next;left=i;right=j}
    }
    if(left<0)break
    const temp=a[left];a[left]=a[right];a[right]=temp;gap=best
  }
}
export function skill(id){return id?one('SELECT rating FROM players WHERE id=?',id)?.rating??1000:1000}
export function awards(xp,rating){
  const level=1+Math.floor(xp/500)
  const rank=rating>=1500?'Elite':rating>=1300?'Diamante':rating>=1150?'Ouro':rating>=1000?'Prata':'Bronze'
  const colors=level>=10?7:level>=5?6:level>=2?5:4
  return {level,rank,colors,next:500-xp%500}
}
export function reservedLook(id){return one('SELECT look FROM players WHERE id=?',id)?.look||0}
export function reserved(nick){return one('SELECT id FROM players WHERE nick=?',nick.toLowerCase())}
setInterval(()=>{
  for(const [k,v] of sessions)if(v.expires<Date.now())sessions.delete(k)
  for(const [k,v] of attempts)if(v.until<Date.now())attempts.delete(k)
},60000).unref()
let busy=0
export async function profile(m,address,invite){
  const action=m.action
  let token=m.token
  if(action==='logout'){sessions.delete(token);return {logout:true}}
  if(action==='register'||action==='login'){
    const limit=attempts.get(address)||{n:0,until:0}
    if(limit.until<Date.now()){limit.n=0;limit.until=Date.now()+60000}
    attempts.set(address,limit)
    check(++limit.n<=12&&busy<4,'Muitas tentativas. Aguarde um minuto.')
    check(typeof m.nick==='string'&&typeof m.password==='string'&&m.password.length>=10&&m.password.length<=96,'A senha deve ter de 10 a 96 caracteres.')
    const display=m.nick.trim().normalize('NFC'),nick=display.toLowerCase()
    check(/^[\p{L}\p{N}_-]{3,14}$/u.test(display),'Nick inválido.')
    const prior=one('SELECT * FROM players WHERE nick=?',nick)
    const salt=prior?.salt||randomBytes(16).toString('hex')
    let hash
    busy++
    try{hash=await derive(m.password,salt,64,{N:32768,r:8,p:2,maxmem:67108864})}finally{busy--}
    if(action==='register'){
      check(!prior&&!reserved(display),'Nick já cadastrado.')
      run('INSERT INTO players(nick,display,salt,hash) VALUES(?,?,?,?)',nick,display,salt,hash.toString('hex'))
    }else check(prior&&timingSafeEqual(hash,Buffer.from(prior.hash,'hex')),'Nick ou senha incorretos.')
    token=randomBytes(32).toString('hex')
    sessions.set(token,{id:reserved(display).id,expires:Date.now()+86400000})
  }
  const user=identify(token)
  check(user,'Entre novamente na sua conta.')
  const id=user.id
  if(action==='deposit')await deposit(id,m.cents)
  if(action==='pixStatus'&&process.env.ASAAS_API_KEY){
    const order=pending(id)
    if(order)await reconcile(order)
  }
  if(action==='look'){
    const {colors}=awards(one('SELECT xp FROM players WHERE id=?',id).xp,0)
    check(Number.isInteger(m.look)&&m.look>=0&&m.look<colors*16&&m.look%16<colors,'Visual bloqueado ou inválido.')
    run('UPDATE players SET look=? WHERE id=?',m.look,id)
  }
  if(['friend','remove','invite'].includes(action)){
    const other=typeof m.target==='string'&&reserved(m.target.trim().normalize('NFC'))
    check(other&&other.id!==id,'Conta não encontrada.')
    const a=Math.min(id,other.id),b=Math.max(id,other.id)
    const link=one('SELECT * FROM contacts WHERE a=? AND b=?',a,b)
    if(action==='remove')run('DELETE FROM contacts WHERE a=? AND b=?',a,b)
    if(action==='friend'){
      if(!link){
        check(one('SELECT COUNT(*) AS n FROM contacts WHERE a=? OR b=?',id,id).n<60,'Limite de contatos atingido.')
        run('INSERT INTO contacts(a,b,sender) VALUES(?,?,?)',a,b,id)
      }else if(link.sender!==id)run('UPDATE contacts SET accepted=1 WHERE a=? AND b=?',a,b)
    }
    if(action==='invite')check(link?.accepted&&invite(user,other.id,m.code),'Entre numa sala aberta. O amigo precisa estar online.')
  }
  const player=one('SELECT display,xp,wins,games,rating,look FROM players WHERE id=?',id)
  return {token,wallet:wallet(id),player:{...player,...awards(player.xp,player.rating)},
    history:all('SELECT played,mode,blue,red,team,won,xp,delta FROM history WHERE player=? ORDER BY id DESC LIMIT 12',id),
    friends:all('SELECT display,accepted,sender=? AS sent FROM contacts JOIN players ON players.id=CASE WHEN a=? THEN b ELSE a END WHERE a=? OR b=? ORDER BY display LIMIT 100',id,id,id,id),
    ranking:all('SELECT display,rating FROM players WHERE id IN (SELECT player FROM history WHERE delta!=0) ORDER BY rating DESC,wins DESC,display LIMIT 20')}
}
export function record(room,winner,blue,red,mvp=-1){
  if(!room.worker||![0,1].includes(winner)||!Number.isInteger(blue)||!Number.isInteger(red))return
  const players=room.players.filter(p=>p.account&&!p.grace)
  const ranked=!room.mode&&!room.fill&&players.length===room.players.length&&players.length>=2&&players.length%2===0&&room.public
  db.exec('BEGIN IMMEDIATE')
  try{
    for(const p of players){
      const win=Number(p.slot%2===winner),xp=(win?120:55)+(p.slot===mvp&&win?25:0),delta=ranked?(win?18:-14):0
      run('INSERT INTO history(player,played,mode,blue,red,team,won,xp,delta) VALUES(?,?,?,?,?,?,?,?,?)',
          p.account,Date.now(),room.mode||0,blue,red,p.slot%2,win,xp,delta)
      run('UPDATE players SET xp=xp+?,wins=wins+?,games=games+1,rating=max(0,rating+?) WHERE id=?',xp,win,delta,p.account)
    }
    db.exec('COMMIT')
  }catch(e){db.exec('ROLLBACK');throw e}
}
