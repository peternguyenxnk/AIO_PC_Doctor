const localizedGroups=()=>[[word("HOME","TỔNG QUAN","主页"), word("Overview","Tổng quan","概览"), 1], [word("HOME","TỔNG QUAN","主页"), word("Playbooks","Kịch bản IT","操作手册"), 18], [word("SYSTEM & APPS","HỆ THỐNG & PHẦN MỀM","系统与应用"), word("System Tweaks","Tinh chỉnh Windows","系统调优"), 9], [word("SYSTEM & APPS","HỆ THỐNG & PHẦN MỀM","系统与应用"), word("Apps & Software","Ứng dụng & Bản quyền","应用与软件"), 10], [word("SYSTEM & APPS","HỆ THỐNG & PHẦN MỀM","系统与应用"), word("Recovery & History","Khôi phục & Lịch sử","恢复与历史"), 5], [word("SECURITY & COMPLIANCE","BẢO MẬT & TUÂN THỦ","安全与合规"), word("Compliance & Policy","Chuẩn CIS & Chính sách","合规与策略"), 9], [word("SECURITY & COMPLIANCE","BẢO MẬT & TUÂN THỦ","安全与合规"), word("Threat & Privacy","Quét YARA & Xóa an toàn","威胁与隐私"), 5], [word("DIAGNOSTICS","CHẨN ĐOÁN MẠNG & PHẦN CỨNG","诊断"), word("Network","Mạng & Kết nối","网络"), 21], [word("DIAGNOSTICS","CHẨN ĐOÁN MẠNG & PHẦN CỨNG","诊断"), word("Hardware & Disk","Phần cứng & Ổ đĩa","硬件与磁盘"), 31], [word("MAINTENANCE & REPORTS","BẢO TRÌ, TIỆN ÍCH & BÁO CÁO","维护与报告"), word("Maintenance & Tools","Dọn dẹp & Tiện ích","维护与工具"), 21], [word("MAINTENANCE & REPORTS","BẢO TRÌ, TIỆN ÍCH & BÁO CÁO","维护与报告"), word("Reports & Audit","Báo cáo & Kiểm toán","报告与审计"), 17], [word("APP SETTINGS","CÀI ĐẶT ỨNG DỤNG","应用设置"), word("Settings","Cài đặt","设置"), 7]]
let groups=localizedGroups()
// Runs only inside the embedded WebView2 document.
const $=s=>document.querySelector(s), D=$('dialog'), M=$('main')
const send=key=>window.chrome.webview.postMessage(String(key))
const find=k=>({h:({110:9,53:6,44:5,41:4,70:7,49:5,48:5,131:10})[k]})
const count=groups.reduce((sum,g)=>sum+g[2],0)
const nav=i=>jump('h'+i,icon(i)+groups[i][1]+'<small>'+groups[i][2]+'</small>',i?'':'active')
const dash='—', gib=n=>n>0?+(n/1073741824).toFixed(1)+' GiB':dash
let range=60, paused=false, model={}, samples=[]
window.addEventListener('error',()=>send('error'))
function translateShell(){
 groups=localizedGroups()
 if(document.documentElement)document.documentElement.lang=word('en','vi','zh-Hans')
 $('#updates').title=word('Update','Cập nhật','更新')
 $('#updates').innerHTML='↓ <span>'+$('#updates').title+'</span>'
 for(const [id,label] of [['updates',$('#updates').title],['theme',word('Theme','Đổi giao diện','切换主题')],['help',word('Shortcuts','Phím tắt','快捷键')],['menu',word('Menu','Menu','菜单')]])
  $('#'+id).setAttribute?.('aria-label',label)
 $('nav').innerHTML=groups.slice(0,11).map(([group],i)=>
 (groups[i-1]?.[0]===group?'':'<label>'+group+'</label>')+nav(i)).join('')
$('#menu').innerHTML=icon(12)
$('#theme').innerHTML=icon(14)
$('#search').innerHTML=icon(13)+word("Find a tool…","Tìm công cụ…","搜索工具…")+' <kbd>Ctrl K</kbd>'
$('#crumb').textContent='AIO_PC_Doctor  /  '+word("Overview","Tổng quan","概览")
}
translateShell()
$('.badge').outerHTML=jump('native','WinForms · F8','badge')

const healthText=(d,key)=>(dashboardLanguage==='VN'&&d[key+'Vn'])||d[key+'En']||dash
const excluded=h=>(dashboardLanguage==='VN'&&h.NotCountedVn)||h.NotCountedEn||[]
function healthPanels(h,l){
 const number=(v,u)=>v>0?v+u:''
 const free=h.SystemDriveFreeBytes,total=h.SystemDriveTotalBytes
 const known=total>0&&free>=0&&free<=total
 const used=known?Math.round(100*(1-free/total)):null
 const reasons=h.Deductions||[]
 const line=(key,label,value,cls='')=>jump(key,`<span>${label}</span><b class="${cls}" title="${esc(value||dash)}">${esc(value||dash)}</b>`,'row')
 const panel=(i,title,body)=>`<article class="card detailsBox"><h2>${icon(i)} ${title}</h2>${body}</article>`
 const priority=reasons.slice().sort((a,b)=>b.Points-a.Points)[0]
 const alert=priority?esc(healthText(priority,"Title"))+' · −'+esc(priority.Points)+' '+word("points","điểm","分"):model.health?word("No deductions","Không có khoản trừ điểm","无扣分"):word("Collecting data","Đang thu thập dữ liệu","正在收集数据")
 const drive=known?`<div class="volume"><div><b>${esc(h.SystemDriveLetter||word("System drive","Ổ hệ thống","系统盘"))}</b> · ${used}% ${word("used","đã dùng","已用")}</div><meter min="0" max="100" value="${used}" aria-label="${word("Used space","Dung lượng đã dùng","已用空间")}"></meter><small>${free===0?'0 GiB':gib(free)} ${word("free","trống","可用")} / ${gib(total)}</small></div>`:''
 return '<div class="detailGrid">'+
 panel(0,word("Health & stability","Sức khỏe & ổn định","健康与稳定性"),
  `<button class="priority ${priority?'attention':''}" id="insights"><strong>${alert}</strong><small>${word("Score details","Chi tiết điểm","评分详情")} · ${(excluded(h)).length} ${word("excluded","mục chưa tính","项未计入")} →</small></button>`+
  line(105,word("Driver issues","Lỗi driver","驱动程序问题"),h.DriverProbeOk?String(h.DriverProblemCount):dash,h.DriverProblemCount?'bad':'')+
  line(85,word("Battery health","Sức khỏe pin","电池健康"),h.BatteryPresent&&h.BatteryHealthPercent>=0?Math.round(h.BatteryHealthPercent)+'%':dash)+
  line(79,h.TemperatureIsDisk?word("Drive temperature","Nhiệt độ ổ đĩa","磁盘温度"):word("ACPI thermal zone","Vùng nhiệt ACPI","ACPI 温区"),Number.isFinite(h.TemperatureC)?h.TemperatureC.toFixed(1)+' °C':dash)+
  line(41,word("Unexpected shutdowns · 30 days","Tắt đột ngột · 30 ngày","意外关机 · 30 天"),h.ShutdownHistoryAvailable?String(h.UnexpectedShutdowns30d):dash))+
 panel(8,word("System information","Cấu hình máy","系统信息"),
  line(79,word("Device","Thiết bị","设备"),h.MachineModel)+line(80,'CPU',h.CpuName)+
  line(81,'RAM',[gib(h.RamTotalBytes),h.RamType,number(h.RamSpeedMhz,' MHz')].filter(Boolean).join(' · '))+
  line(83,'GPU',h.GpuName)+line(70,word("Connection","Kết nối","连接"),l.AdapterSummary)+jump(102,drive||word("View system drive","Xem ổ hệ thống","查看系统盘")+' →','drive'))+
 panel(5,word("Security & recovery","Bảo mật & phục hồi","安全与恢复"),
  line(79,'TPM',h.TpmEnabled==null?dash:h.TpmEnabled?word("Enabled","Đã bật","已启用"):word("Disabled","Đã tắt","已禁用"),h.TpmEnabled?'good':'')+
  line(51,'BitLocker',word("Check status","Mở kiểm tra","检查状态")+' ↗')+line(52,word("Certificates","Chứng chỉ","证书"),word("View expiry","Xem hạn","查看有效期")+' ↗')+
  line(18,'Windows Update',word("Troubleshoot","Xử lý sự cố","故障排除")+' ↗')+line(43,word("Restore points","Điểm khôi phục","还原点"),word("Manage","Quản lý","管理")+' ↗')+
  line(55,'YARA',word("Open scanner","Mở trình quét","打开扫描器")+' ↗'))+'</div>'
}
function metricNotes(h,l){
 const speed=n=>Number.isFinite(n)&&n>=0?(n/125000).toFixed(1):dash
 return [
  [h.PhysicalCores>0?h.PhysicalCores+' '+word("cores","nhân","核"):'',h.LogicalProcessors>0?h.LogicalProcessors+' '+word("threads","luồng","线程"):''].filter(Boolean).join(' · ')||word("Processor","Bộ xử lý","处理器"),
  l.MemoryTotalBytes>0&&l.MemoryUsedBytes>=0?(l.MemoryUsedBytes===0?'0 GiB':gib(l.MemoryUsedBytes))+' / '+gib(l.MemoryTotalBytes):word("Memory in use","Bộ nhớ sử dụng","已用内存"),
  !l.WarmingUp&&l.DiskBytesPerSecond>=0?(l.DiskBytesPerSecond/1048576).toFixed(1)+' MiB/s · '+word("read + write","đọc + ghi","读写"):word("Active time","Thời gian hoạt động","活动时间"),
  !l.WarmingUp&&l.AdapterSummary?'↓ '+speed(l.NetworkReceivedPerSecond)+'  ↑ '+speed(l.NetworkSentPerSecond)+' Mb/s':word("Download + upload","Tải xuống + tải lên","下载和上传")
 ]
}

function draw(full=true){
 const {version,author}=model,h=model.health||{},l=model.live||{}
 const values=[l.CpuPercent,l.MemoryUsedPercent,l.DiskBusyPercent,
  l.WarmingUp||!l.AdapterSummary?null:(l.NetworkReceivedPerSecond+l.NetworkSentPerSecond)/125000]
 const now=Date.parse(l.TimestampLocal)
 if(Number.isFinite(now)&&samples[samples.length-1]?.now!==now){
  samples=samples.filter(p=>p.now>=now-300000&&p.now<now)
  samples.push({now,values})
 }
 function points(j){
  const valid=samples.filter(p=>p.now>=now-range*1000&&Number.isFinite(p.values[j]))
  const peak=j===3?Math.max(1,...valid.map(p=>p.values[j])):100
  return valid.map(p=>[195*(1-(now-p.now)/(range*1000)),43-42*Math.min(1,p.values[j]/peak)].join(',')).join(' ')
 }
 const metrics=[['CPU',8,80,'#6056df'],['RAM',8,81,'#0b988d'],[word("Disk","Ổ đĩa","磁盘"),8,102,'#db8526'],[word("Network","Mạng","网络"),7,70,'#3884dc']]
  .map(([n,i,k,c],j)=>[n,i,k,Number.isFinite(values[j])?+values[j].toFixed(j===3?1:0):dash,j===3?' Mb/s':'%',c])
 const body=dashboardView({score:h.Score??dash,role:!model.health?dash:h.IsAdministrator?word("ADMINISTRATOR","QUẢN TRỊ VIÊN","管理员"):word("USER","NGƯỜI DÙNG","用户"),
  name:h.MachineName||word("Reading system…","Đang đọc hệ thống…","正在读取系统…"),description:[h.OsCaption,gib(h.RamTotalBytes)+' RAM',gib(h.SystemDriveTotalBytes)].filter(Boolean).join('　·　'),
  stamp:Number.isFinite(now)?new Date(now).toLocaleTimeString(word('en-US','vi-VN','zh-CN')):dash,
  notes:metricNotes(h,l),panels:healthPanels(h,l),metrics,points})
 if(!full){
  const temp=document.createElement('div')
  temp.innerHTML=body
  $('.range small').textContent=temp.querySelector('.range small').textContent
  const network=$('.detailsBox [data-go="70"]')
  if(network)network.innerHTML=temp.querySelector('.detailsBox [data-go="70"]').innerHTML
  // Preserve button focus and pointer targets across sampler ticks.
  document.querySelectorAll('.metrics button').forEach((button,i)=>{
   const next=temp.querySelectorAll('.metrics button')[i]
   if(next)button.innerHTML=next.innerHTML
  })
  return
 }
 $('.logo small').textContent='v'+version
 const link='<button data-go="github">GitHub ↗</button>'
 $('#settings').innerHTML=nav(11)+`<div class="credits">${word("Design","Thiết kế","设计")} · ${esc(author)}<br>v${esc(version)} Preview　${link}</div>`
 M.innerHTML=`<div class="head"><div><h1>${word("Overview","Tổng quan","概览")}</h1><p>${paused?word("Paused","Đã tạm dừng","已暂停"):word("Local support session","Phiên hỗ trợ tại máy","本地支持会话")} · ${h.CollectedLocal?word("Assessed at","Đánh giá lúc","评估时间")+' '+new Date(h.CollectedLocal).toLocaleTimeString(word('en-US','vi-VN','zh-CN')):word("Reading configuration…","Đang đọc cấu hình…","正在读取配置…")}</p></div><div class="line"><button class="secondary" id="pause">${paused?word("Resume","Tiếp tục","继续"):word("Pause","Tạm dừng","暂停")}</button><button class="primary" id="refresh">${word("Refresh","Làm mới","刷新")}</button><button class="secondary" id="all">${icon(0)} ${word("Inventory","Kiểm kê","清单")} · ${count}</button></div></div>`+
 body+`<div class="tabs">${jump('h0',word("System health","Sức khỏe hệ thống","系统健康"),'on')}${jump('quick',word("Quick IT tools","Công cụ IT nhanh","快捷工具"))}${jump('profile',word("Device profile","Hồ sơ máy","设备配置"))}${jump('drift',word("Compare baseline","So sánh baseline","比较基线"))}</div>
 <div class="release"><div><strong>AIO_PC_Doctor</strong> <span class="tag">v${esc(version)} Preview</span><p>${word("Designed by","Thiết kế bởi","设计者")} ${esc(author)} · ${link}</p></div><p>${word("Release source unverified","Kho phát hành chưa xác minh","发布来源未经验证")}</p>${jump('updates',word("Check for updates","Kiểm tra cập nhật","检查更新"),'secondary')}</div>`
}
function dialog(title,body){
 D.innerHTML='<div class="head"><h2>'+title+'</h2><button id="close" aria-label="'+word("Close","Đóng","关闭")+'">✕</button></div>'+body
 D.showModal()
}
document.addEventListener('click',e=>{
 const b=e.target.closest('button')
 if(!b)return
 const key=b.dataset.go||b.id,h=model.health||{}
 if(b.dataset.go&&window.matchMedia('(max-width:900px)').matches)document.body.classList.remove('fold')
 const reasons=(h.Deductions||[]).map(d=>'-'+d.Points+' · '+healthText(d,'Title')+' '+healthText(d,'Detail')).join('\n')
 if(b.dataset.range){range=Number(b.dataset.range);draw();return}
 switch(key){
 case 'close':return D.close()
 case 'h0':if(D.open)D.close();M.scrollIntoView({block:'start'});return
 case 'menu':return document.body.classList.toggle('fold')
 case 'theme':return send('theme')
 case 'pause':paused=!paused;return draw()
 case 'refresh':paused=false;send(key);return draw()
 case 'insights': case 'score':return dialog(word("Health score","Điểm sức khỏe","健康评分")+' · '+(h.Score??dash),'<p style="white-space:pre-wrap">'+esc(reasons||(!model.health?word("Collecting data","Đang thu thập dữ liệu","正在收集数据"):word("No deductions","Không có khoản trừ điểm","无扣分")))+'\n'+esc((excluded(h)).join('\n'))+'</p>')
 case 'summary':return dialog(word("Support handoff","Bàn giao ca hỗ trợ","支持交接"),'<textarea readonly rows="9">'+esc([h.MachineName,h.OsCaption,h.CollectedLocal,word("Score","Điểm","评分")+' '+(h.Score??dash)+'/100',reasons,...(excluded(h))].join('\n'))+'</textarea><button id="copy" class="primary">'+word("Copy summary","Sao chép tóm tắt","复制摘要")+'</button>'+jump(131,word("Open report","Mở báo cáo","打开报告")))
 case 'copy':D.querySelector('textarea').select();b.textContent=document.execCommand('copy')?word("Copied","Đã sao chép","已复制"):word("Press Ctrl+C","Nhấn Ctrl+C","按 Ctrl+C");return
 case 'all':{
  dialog(word("12 groups","12 nhóm","12 个分组")+' · '+count+' '+word("entries","mục","项"),'<input type="search" id="catalogFilter" placeholder="'+word("Find a group, e.g. hardware","Tìm nhóm, ví dụ: phan cung","搜索分组，例如硬件")+'" aria-label="'+word("Find a group","Tìm nhóm","搜索分组")+'"><div id="matches"></div>')
  const input=$('#catalogFilter')
  const fold=t=>t.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'').replaceAll('đ','d')
  input.oninput=()=>$('#matches').innerHTML=groups.map(([g,n,c],i)=>fold(g+' '+n).includes(fold(input.value.trim()))?jump('h'+i,icon(i)+n+'<small>'+c+' '+word("entries","mục","项")+' →</small>','row'):'').join('')||'<p>'+word("No matching groups","Không tìm thấy nhóm phù hợp","无匹配分组")+'.</p>'
  input.oninput()
  input.focus()
  return
 }
 default:if(D.open)D.close();send(key)
 }
})
document.addEventListener('keydown',e=>{
 if(D.open)return
 if(e.key==='F8'||(e.ctrlKey&&e.key.toLowerCase()==='k')){e.preventDefault();send(e.key==='F8'?'native':'search')}
})
window.chrome.webview.addEventListener('message',({data})=>{
 if(typeof data.dark==='boolean')document.body.classList.toggle('dark',data.dark)
 const next=data.language==='VN'||data.language==='CN'?data.language:'EN'
 const changed=dashboardLanguage!==next
 if(changed){
  dashboardLanguage=next
  if(D.open)D.close()
  translateShell()
 }
 if(paused){if(changed)draw();return}
 const full=changed||!model.version||model.health?.CollectedLocal!==data.health?.CollectedLocal
 model=data
 draw(full)
})
send('ready')
