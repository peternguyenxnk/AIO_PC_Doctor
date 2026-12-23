// Fixture-only renderer checks. No browser or operating system access.
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict')
const read=name=>fs.readFileSync(__dirname+'/../ui-demo/'+name+'.js','utf8')
const host=fs.readFileSync(__dirname+'/../AIO_PC_Doctor/Forms/DoctorDashboard.cs','utf8')
function harness(names){
 const elements={},events={},sent=[]
 const querySelector=k=>elements[k]??={innerHTML:'',value:'',showModal(){},focus(){},addEventListener(){},querySelector}
 const listen=(k,f)=>events[k]=f
 const ctx=vm.createContext({document:{body:{classList:{toggle(key,value){elements[key]=value}}},querySelector,querySelectorAll:()=>[],addEventListener:listen,createElement:()=>({querySelector})},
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
const data={language:'VN',version:'1.0.2',author:'Test'}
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

Object.assign(data.health,{
 CollectedLocal:'2026-01-01T12:06:00Z',MachineModel:'<model>',PhysicalCores:6,LogicalProcessors:12,
 SystemDriveTotalBytes:107374182400,SystemDriveFreeBytes:0,TemperatureC:46.5,TemperatureIsDisk:true,
 ShutdownHistoryAvailable:true,UnexpectedShutdowns30d:0,
 Deductions:[{Points:3,TitleVn:'Minor'},{Points:15,TitleVn:'<Low space>'}]
})
Object.assign(data.live,{DiskBytesPerSecond:0,MemoryUsedBytes:4294967296,MemoryTotalBytes:17179869184})
push()
for(const label of ['6 nhân · 12 luồng','4 GiB / 16 GiB','0.0 MiB/s','↓ 6.0  ↑ 2.0','0 GiB trống','100% đã dùng','46.5 °C','&lt;Low space&gt;','&lt;model&gt;'])assert.ok(live.main().includes(label),label)
assert.doesNotMatch(live.main(),/<Low space>|<model>|undefined|NaN/)
const click=(id,dataset={})=>live.events.click({target:{closest:()=>({id,dataset})}})
click('pause')
data.health.Score=85
data.health.CollectedLocal='2026-01-01T12:07:00Z'
push()
assert.equal(live.eval('model.health.Score'),0)
click('pause')
push()
assert.equal(live.eval('model.health.Score'),85)
click('',{range:'300'})
assert.equal(live.eval('range'),300)
click('refresh')
assert.equal(live.sent.at(-1),'refresh')
click('all')
live.elements['#catalogFilter'].value='phan cung'
live.elements['#catalogFilter'].oninput()
assert.match(live.elements['#matches'].innerHTML,/data-go="h8"/)
const routes=new Set([...html.matchAll(/data-go="([^"]+)"/g)].map(m=>m[1]))
for(const key of ['86','43','80','81','102','70','105','18','85','52','51','79','44','55','83','110','53','41','49','48','131','quick','profile','drift','updates','github',...Array.from({length:12},(_,i)=>'h'+i)])assert.ok(routes.has(key),key)
const workflow=fs.readFileSync(__dirname+'/../.github/workflows/build.yml','utf8')
assert.doesNotMatch(workflow,/-IncludePortable|PORTABLE_ZIP_NAME|_portable\.zip/i)
assert.match(workflow,/Test-ZipContents -ZipPath \$zip -Required \$requiredCommon/)
console.log('PASS native routes, health details, disk capacity, rates, pause/resume, search, standard packaging configuration')

assert.match(host,/language = OptionsHelper.CurrentOptions.LanguageCode/)
data.health.Deductions=[{TitleEn:'Disk full',TitleVn:'Ổ đầy',Points:12}]
data.health.NotCountedEn=['Unknown data']
for(const [lang,title,caption,hardware] of [
 ['EN','Overview','Refresh','hardware'],['CN','概览','刷新','硬件'],
 ['TW','Overview','Refresh','hardware'],['VN','Tổng quan','Làm mới','phan cung'],
 [undefined,'Overview','Refresh','hardware']
]){
 data.language=lang
 push()
 assert.ok(live.main().includes('<h1>'+title+'</h1>'))
 assert.ok(live.main().includes(caption))
 assert.ok(live.main().includes(lang==='VN'?'Ổ đầy':'Disk full'))
 assert.ok(!live.main().includes('$'+'{word('))
 click('all')
 live.elements['#catalogFilter'].value=hardware
 live.elements['#catalogFilter'].oninput()
 assert.match(live.elements['#matches'].innerHTML,/data-go="h8"/)
}
click('pause')
data.language='CN'
data.health.Score=1
push()
assert.ok(live.main().includes('继续'))
assert.equal(live.eval('model.health.Score'),85)
console.log('PASS dashboard language switch, English fallback, search and paused data')

for(const dark of [true,false,true]){
 data.dark=dark
 push()
 assert.equal(live.elements.dark,dark)
}
click('theme')
assert.equal(live.sent.at(-1),'theme')
console.log('PASS native palette synchronization and theme action')
