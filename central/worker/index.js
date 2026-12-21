// Room directory and plain text only. No webhooks, peer addresses or URL previews.
const headers={'Cache-Control':'no-store','X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer'}
const json=(obj,status=200)=>Response.json(obj,{status,headers})
const fail=(text,status=400)=>json({error:text},status)
const uid=()=>crypto.randomUUID().replaceAll('-','')
const hash=async s=>Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(s))),n=>n.toString(16).padStart(2,'0')).join('')
const nick=s=>typeof s==='string'&&s.trim()===s&&s.length>0&&s.length<=24&&/^[\p{L}\p{N} _.'()&+:!\[\]\-]+$/u.test(s)
const valid=s=>typeof s==='string'&&/^[a-f0-9]{32}$/.test(s)
const messages=['dm','say','event','topic']
async function handle(request,env){
 const path=new URL(request.url).pathname
 const now=Date.now(),cut=now-55000
 const db=env.DB,q=(sql,...args)=>db.prepare(sql).bind(...args)
 if(request.method==='GET'&&(path==='/'||path==='/status')){
  const row=await q("SELECT count(*) AS players,count(distinct nullif(room,0)) AS rooms FROM chat_members WHERE seen>? AND crew='main'",cut).first()
  if(path==='/status')return json({service:'Revival Central',version:2,mode:'chat',...row})
  return new Response(page(row),{headers:{...headers,'Content-Type':'text/html;charset=utf-8','Content-Security-Policy':"default-src 'none'; style-src 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'"}})
 }
 if(path.startsWith('/v1/'))return fail('This client is retired. Use the public edition for chat.',410)
 if(request.method!=='POST'||!['/v2/open','/v2/sync','/v2/close'].includes(path))return fail('Unknown route',404)
 const n=Number(request.headers.get('content-length'))
 if(!Number.isInteger(n)||n<2||n>8192||!request.headers.get('content-type')?.startsWith('application/json'))return fail('Invalid request')
 const body=await request.json().catch(()=>null)
 if(!body||typeof body!=='object'||Array.isArray(body))return fail('Invalid request')
 const only=(...fields)=>Object.keys(body).every(k=>fields.includes(k))
 const fresh=[q('DELETE FROM chat_members WHERE seen<=?',cut),q('DELETE FROM chat_messages WHERE expires<=?',now)]
 if(path==='/v2/open'){
  const group=body.group||'main'
  if(!only('version','name','group')||body.version!==2||!nick(body.name)||!(group==='main'||valid(group)))return fail('Check your nickname or group')
  const sid=uid(),token=uid()+uid(),crew=group==='main'?group:await hash(group)
  const res=await db.batch([...fresh,
   q('WITH RECURSIVE numbers(i) AS (SELECT 1 UNION ALL SELECT i+1 FROM numbers WHERE i<64) INSERT OR IGNORE INTO chat_members(slot,sid,session_hash,crew,label,seen) SELECT i,?,?,?,?,? FROM numbers WHERE i NOT IN(SELECT slot FROM chat_members) LIMIT 1',sid,await hash(token),crew,body.name,now),
   q('SELECT slot FROM chat_members WHERE sid=?',sid),
   q('SELECT ifnull(max(seq),0) AS cursor FROM chat_messages'),
   q('SELECT slot FROM chat_members WHERE label=? AND crew=?',body.name,crew)])
  const me=res[3].results[0]
  if(!me)return res[5].results.length?fail('Nickname already in use',409):fail('Lobby full. Try again shortly.',503)
  return json({slot:me.slot,sid,token,cursor:res[4].results[0].cursor})
 }
 const token=request.headers.get('X-Revival-Session')
 if(!token||!/^[0-9a-f]{64}$/.test(token))return fail('Reconnect',401)
 const auth=await hash(token)
 if(path==='/v2/close'){
  if(!only())return fail('Invalid request')
  await db.batch([q('DELETE FROM chat_messages WHERE dest=(SELECT sid FROM chat_members WHERE session_hash=?)',auth),q('DELETE FROM chat_members WHERE session_hash=?',auth)])
  return json({ok:true})
 }
 if(!only('op','cursor','value','to')||!Number.isSafeInteger(body.cursor)||body.cursor<0)return fail('Invalid cursor')
 const {op,value,to}=body
 if(!['poll','nick','join','leave',...messages].includes(op)||(op!=='dm'&&to!=null))return fail('Unknown chat action')
 const me=await q('SELECT * FROM chat_members WHERE session_hash=? AND seen>?',auth,cut).first()
 if(!me)return fail('Reconnect',401)
 const period=Math.floor(now/10000),tasks=[]
 if(op!=='poll'||now-me.seen>15000){
  if(op!=='poll'&&me.period===period&&me.budget>=30)return fail('Please wait a moment',429)
  tasks.push(q('UPDATE chat_members SET seen=?,period=?,budget=CASE WHEN period=? THEN budget+1 ELSE 1 END WHERE sid=?',now,period,period,me.sid))
 }
 if(now-me.seen>15000)tasks.push(...fresh)
 if(op==='join'||op==='leave'){
  if(op==='join'&&(!Number.isInteger(value)||value<1||value>1983))return fail('Unknown room')
  tasks.push(q('UPDATE chat_members SET room=? WHERE sid=?',op==='join'?value:0,me.sid))
 }else if(op==='nick'){
  if(!nick(value))return fail('Check nickname')
  tasks.push(q('UPDATE OR IGNORE chat_members SET label=? WHERE sid=?',value,me.sid))
 }else if(messages.includes(op)){
  if(typeof value!=='string'||!value.trim()||value.length>512||/[\u0000-\u001f\u007f\u202a-\u202e\u2066-\u2069]/.test(value))return fail('Check message')
  if(op==='say'&&!me.room)return fail('Join a room first')
  if(op==='dm'&&(!valid(to)||!await q('SELECT slot FROM chat_members WHERE sid=? AND crew=? AND seen>?',to,me.crew,cut).first()))return fail('Player unavailable')
  tasks.push(q('INSERT INTO chat_messages(crew,label,slot,dest,room,kind,body,expires) VALUES(?,?,?,?,?,?,?,?)',me.crew,me.label,me.slot,op==='dm'?to:'',op==='say'?me.room:0,op,value,now+60000))
 }
 const res=await db.batch([...tasks,
  q('SELECT slot,sid,label,room FROM chat_members WHERE crew=? AND seen>? ORDER BY slot',me.crew,cut),
  q("SELECT seq,label,slot,kind,body,room FROM chat_messages WHERE crew=? AND seq>? AND expires>? AND (dest='' OR dest=?) AND (room=0 OR room=(SELECT room FROM chat_members WHERE sid=?)) ORDER BY seq LIMIT 48",me.crew,body.cursor,now,me.sid,me.sid)])
 const players=res.at(-2).results,events=res.at(-1).results
 const self=players.find(p=>p.sid===me.sid)
 if(!self)return fail('Reconnect',401)
 if(op==='nick'&&self.label!==value)return fail('Nickname already in use')
 return json({players,events,cursor:events.at(-1)?.seq??body.cursor})
}
export default {async fetch(request,env){try{return await handle(request,env)}catch{return fail('Service temporarily unavailable',503)}}}
function page({players,rooms}){
 return '<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Revival Central</title><style>body{background:#161619;color:white;font:1.06rem/1.65 system-ui,sans-serif}main{max-width:710px;margin:10vh auto;padding:24px}header{font-weight:bold;letter-spacing:.14em;color:#ff7064;border-top:4px solid #e33327;padding-top:20px}h1{font-size:clamp(2rem,7vw,3.5rem);letter-spacing:-.05em;line-height:1.04}p{color:#c6c3c4}section{display:flex;flex-wrap:wrap;gap:24px;border-block:1px solid #474747;padding:16px 0}strong{color:#7be6a2}</style><main><header>REVIVAL CENTRAL</header><h1>Game rooms and chat</h1><section><strong>Online</strong><span>'+players+' in the public lobby</span><span>'+rooms+' public rooms in use</span></section><p>Open Tunngle Revival 1.6, select Games and join a room to talk with other players. Use a private group to limit who sees your nickname, room and chat.</p><h2>Privacy</h2><p>The client connects to this directory over HTTPS. It does not connect players to one another or route game traffic. Hosting providers see connection addresses. Other players receive your nickname, selected room and messages you choose to send. Keep personal details out of chat. Messages are visible to the server and expire from the directory after 60 seconds. They can remain visible in an open client.</p><p>Earlier clients cannot connect to this edition of Central.</p></main></html>'
}
