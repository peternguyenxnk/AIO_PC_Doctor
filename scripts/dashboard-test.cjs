// Fixture-only renderer checks. No browser or operating system access.
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict')
const read=name=>fs.readFileSync(__dirname+'/../ui-demo/'+name+'.js','utf8')
const host=fs.readFileSync(__dirname+'/../AIO_PC_Doctor/Forms/DoctorDashboard.cs','utf8')
function harness(names){
 const elements={},events={},sent=[]
 const querySelector=k=>elements[k]??={innerHTML:'',addEventListener(){},querySelector}
 const listen=(k,f)=>events[k]=f
 const ctx=vm.createContext({document:{querySelector,querySelectorAll:()=>[],addEventListener:listen,createElement:()=>({querySelector})},
  setInterval(){},addEventListener:listen,chrome:{webview:{postMessage:x=>sent.push(x),addEventListener:listen}}})
 ctx.window=ctx
 for(const name of names)vm.runInContext(read(name),ctx,{filename:name})
 return {elements,events,sent,eval:s=>vm.runInContext(s,ctx),main:()=>querySelector('main').innerHTML}
}
const demo=harness(['dashboard','source-data','overview','app'])
assert.match(demo.main(),/LAPTOP-IT01/)
const live=harness(['dashboard','live'])
assert.deepEqual(live.sent,['ready'])
assert.deepEqual(JSON.parse(live.eval('JSON.stringify(groups)')),JSON.parse(demo.eval('JSON.stringify(H.map(h=>[h.group,h.title,count(h)]))')))
assert.equal(live.eval('count'),154)
const data={version:'1.0.2',author:'Test'}
const push=()=>live.events.message({data:structuredClone(data)})
push()
assert.doesNotMatch(live.main(),/LAPTOP-IT01|NaN|undefined|>90</)
data.health={MachineName:'<img onerror=bad>',Score:0,CollectedLocal:'2026-01-01',DriverProbeOk:true,DriverProblemCount:0}
data.live={TimestampLocal:'2026-01-01T12:00:00Z',CpuPercent:0,MemoryUsedPercent:33,NetworkReceivedPerSecond:750000,NetworkSentPerSecond:250000,AdapterSummary:'LAN'}
push()
assert.match(live.main(),/&lt;img onerror=bad&gt;/)
assert.match(live.main(),/>0%/)
assert.match(live.main(),/>8 Mb\/s/)
assert.doesNotMatch(live.main(),/<img onerror|NaN|undefined/)
const html=live.main()+live.elements.nav.innerHTML+live.elements['#settings'].innerHTML
for(const [,key] of html.matchAll(/data-go="([^"]+)"/g))if(key!=='h0')assert.ok(host.includes('case "'+key+'":'),key)
push()
assert.equal(live.eval('samples.length'),1)
data.live.TimestampLocal='2026-01-01T12:05:01Z'
push()
assert.equal(live.eval('samples.length'),1)
assert.equal(live.eval('samples[0].now'),Date.parse(data.live.TimestampLocal))
console.log('PASS shared dashboard, catalog, missing data, escaping, zero, throughput, action keys, sample retention')
