import assert from 'node:assert/strict'
import {DatabaseSync} from 'node:sqlite'
import {readFileSync} from 'node:fs'
import worker from '../worker/index.js'
const db=new DatabaseSync(':memory:')
db.exec(readFileSync('drizzle/0004_chat.sql','utf8'))
const DB={prepare(sql){const stmt=db.prepare(sql);return {bind(...params){return {first:()=>stmt.get(...params),run:()=>({results:stmt.all(...params)})}}}},batch(q){return q.map(c=>c.run())}}
const env={DB}
globalThis.fetch=async()=>{throw Error('No outbound requests allowed')}
async function post(cmd,data={},token='',status=200){
 const body=JSON.stringify(data)
 const request=new Request('https://localhost/'+cmd,{method:'POST',headers:{'Content-Type':'application/json','Content-Length':String(Buffer.byteLength(body)),'X-Revival-Session':token,'CF-Connecting-IP':'192.0.2.44'},body})
 const resp=await worker.fetch(request,env)
 assert.equal(resp.status,status,cmd+' '+data.op)
 const r=await resp.json()
 assert.ok(!JSON.stringify(r).includes('192.0.2.44'))
 return r
}
for(const api of ['ice','sync','open','close'])await post('v1/'+api,{},'',410)
await post('v2/ice',{},'',404)
await post('v2/open',{version:2,name:'Test',pub:'unsupported'},'',400)
const login=(name,group)=>post('v2/open',{version:2,name,group})
const a=await login('Blue'),b=await login('Red'),c=await login('Blue','ba'.repeat(16))
const sync=(user,op='poll',value,to,status)=>post('v2/sync',{cursor:0,op,value,to},user.token,status)
await sync(a,'join',11);await sync(b,'join',11);await sync(c,'join',11)
for(const op of ['signal','ice','ready','help','share','follow','game-open','game-data','invite','host','connect','upload'])await sync(a,op,true,null,400)
const state=await sync(a)
assert.equal(state.players.length,2)
for(const p of state.players)assert.deepEqual(Object.keys(p).sort(),['label','room','sid','slot'])
console.log('PASS  Previous routes retired, peer actions rejected, no address fields in roster')
await sync(a,'say','Room message')
assert.equal((await sync(b)).events.at(-1).body,'Room message')
assert.equal((await sync(c)).events.length,0)
await sync(b,'dm','Hi',a.sid)
assert.equal((await sync(a)).events.at(-1).body,'Hi')
await sync(a,'dm','Invalid',c.sid,400)
await sync(a,'say','a'.repeat(513),null,400)
await sync(a,'join',0,null,400)
await sync(b,'leave')
assert.equal((await sync(b)).events.length,0)
console.log('PASS  Room chat, direct messages, group isolation, input limits and leaving')
await post('v2/close',{},a.token)
await sync(a,'poll',null,null,401)
db.exec('UPDATE chat_messages SET expires=0')
assert.equal((await sync(b)).events.length,0)
assert.equal((await (await worker.fetch(new Request('https://localhost/status'),env)).json()).mode,'chat')
console.log('PASS  Sign-out, expiry and chat-only service status')
db.close()
