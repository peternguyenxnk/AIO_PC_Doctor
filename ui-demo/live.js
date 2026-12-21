const groups=[["TỔNG QUAN", "Tổng quan", 1], ["TỔNG QUAN", "Kịch bản IT", 18], ["HỆ THỐNG & PHẦN MỀM", "Tinh chỉnh Windows", 9], ["HỆ THỐNG & PHẦN MỀM", "Ứng dụng & Bản quyền", 10], ["HỆ THỐNG & PHẦN MỀM", "Khôi phục & Lịch sử", 5], ["BẢO MẬT & TUÂN THỦ", "Chuẩn CIS & Chính sách", 9], ["BẢO MẬT & TUÂN THỦ", "Quét YARA & Xóa an toàn", 5], ["CHẨN ĐOÁN MẠNG & PHẦN CỨNG", "Mạng & Kết nối", 21], ["CHẨN ĐOÁN MẠNG & PHẦN CỨNG", "Phần cứng & Ổ đĩa", 31], ["BẢO TRÌ, TIỆN ÍCH & BÁO CÁO", "Dọn dẹp & Tiện ích", 19], ["BẢO TRÌ, TIỆN ÍCH & BÁO CÁO", "Báo cáo & Kiểm toán", 17], ["CÀI ĐẶT ỨNG DỤNG", "Cài đặt", 7]]
// Runs only inside the embedded WebView2 document.
const $=s=>document.querySelector(s), D=$('dialog'), M=$('main')
const send=key=>window.chrome.webview.postMessage(String(key))
const find=k=>({h:({110:9,53:6,44:5,41:4,70:7,49:5,48:5,131:10})[k]})
const count=groups.reduce((sum,g)=>sum+g[2],0)
const nav=i=>jump('h'+i,icon(i)+groups[i][1]+'<small>'+groups[i][2]+'</small>',i?'':'active')
const dash='—', gib=n=>n>0?+(n/1073741824).toFixed(1)+' GiB':dash
let range=60, paused=false, model={}, samples=[]
window.addEventListener('error',()=>send('error'))
$('nav').innerHTML=groups.slice(0,11).map(([group],i)=>
 (groups[i-1]?.[0]===group?'':'<label>'+group+'</label>')+nav(i)).join('')
$('#menu').innerHTML=icon(12)
$('#theme').innerHTML=icon(14)
$('#search').innerHTML=icon(13)+'Tìm công cụ… <kbd>Ctrl K</kbd>'
$('#crumb').textContent='AIO_PC_Doctor  /  Tổng quan'
$('.badge').outerHTML=jump('native','WinForms · F8','badge')

function healthPanels(h,l){
 const number=(v,u)=>v>0?v+u:''
 const free=h.SystemDriveFreeBytes,total=h.SystemDriveTotalBytes
 const known=total>0&&free>=0&&free<=total
 const used=known?Math.round(100*(1-free/total)):null
 const reasons=h.Deductions||[]
 const line=(key,label,value,cls='')=>jump(key,`<span>${label}</span><b class="${cls}" title="${esc(value||dash)}">${esc(value||dash)}</b>`,'row')
 const panel=(i,title,body)=>`<article class="card detailsBox"><h2>${icon(i)} ${title}</h2>${body}</article>`
 const priority=reasons.slice().sort((a,b)=>b.Points-a.Points)[0]
 const alert=priority?esc(priority.TitleVn||priority.TitleEn)+' · −'+esc(priority.Points)+' điểm':model.health?'Không có khoản trừ điểm':'Đang thu thập dữ liệu'
 const drive=known?`<div class="volume"><div><b>${esc(h.SystemDriveLetter||'Ổ hệ thống')}</b> · ${used}% đã dùng</div><meter min="0" max="100" value="${used}" aria-label="Dung lượng đã dùng"></meter><small>${free===0?'0 GiB':gib(free)} trống / ${gib(total)}</small></div>`:''
 return '<div class="detailGrid">'+
 panel(0,'Sức khỏe & ổn định',
  `<button class="priority ${priority?'attention':''}" id="insights"><strong>${alert}</strong><small>Chi tiết điểm · ${(h.NotCountedVn||[]).length} mục chưa tính →</small></button>`+
  line(105,'Lỗi driver',h.DriverProbeOk?String(h.DriverProblemCount):dash,h.DriverProblemCount?'bad':'')+
  line(85,'Sức khỏe pin',h.BatteryPresent&&h.BatteryHealthPercent>=0?Math.round(h.BatteryHealthPercent)+'%':dash)+
  line(79,h.TemperatureIsDisk?'Nhiệt độ ổ đĩa':'Vùng nhiệt ACPI',Number.isFinite(h.TemperatureC)?h.TemperatureC.toFixed(1)+' °C':dash)+
  line(41,'Tắt đột ngột · 30 ngày',h.ShutdownHistoryAvailable?String(h.UnexpectedShutdowns30d):dash))+
 panel(8,'Cấu hình máy',
  line(79,'Thiết bị',h.MachineModel)+line(80,'CPU',h.CpuName)+
  line(81,'RAM',[gib(h.RamTotalBytes),h.RamType,number(h.RamSpeedMhz,' MHz')].filter(Boolean).join(' · '))+
  line(83,'GPU',h.GpuName)+line(70,'Kết nối',l.AdapterSummary)+jump(102,drive||'Xem ổ hệ thống →','drive'))+
 panel(5,'Bảo mật & phục hồi',
  line(79,'TPM',h.TpmEnabled==null?dash:h.TpmEnabled?'Đã bật':'Đã tắt',h.TpmEnabled?'good':'')+
  line(51,'BitLocker','Mở kiểm tra ↗')+line(52,'Chứng chỉ','Xem hạn ↗')+
  line(18,'Windows Update','Xử lý sự cố ↗')+line(43,'Điểm khôi phục','Quản lý ↗')+
  line(55,'YARA','Mở trình quét ↗'))+'</div>'
}
function metricNotes(h,l){
 const speed=n=>Number.isFinite(n)&&n>=0?(n/125000).toFixed(1):dash
 return [
  [h.PhysicalCores>0?h.PhysicalCores+' nhân':'',h.LogicalProcessors>0?h.LogicalProcessors+' luồng':''].filter(Boolean).join(' · ')||'Bộ xử lý',
  l.MemoryTotalBytes>0&&l.MemoryUsedBytes>=0?(l.MemoryUsedBytes===0?'0 GiB':gib(l.MemoryUsedBytes))+' / '+gib(l.MemoryTotalBytes):'Bộ nhớ sử dụng',
  !l.WarmingUp&&l.DiskBytesPerSecond>=0?(l.DiskBytesPerSecond/1048576).toFixed(1)+' MiB/s · đọc + ghi':'Thời gian hoạt động',
  !l.WarmingUp&&l.AdapterSummary?'↓ '+speed(l.NetworkReceivedPerSecond)+'  ↑ '+speed(l.NetworkSentPerSecond)+' Mb/s':'Tải xuống + tải lên'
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
 const metrics=[['CPU',8,80,'#6056df'],['RAM',8,81,'#0b988d'],['Ổ đĩa',8,102,'#db8526'],['Mạng',7,70,'#3884dc']]
  .map(([n,i,k,c],j)=>[n,i,k,Number.isFinite(values[j])?+values[j].toFixed(j===3?1:0):dash,j===3?' Mb/s':'%',c])
 const body=dashboardView({score:h.Score??dash,role:!model.health?dash:h.IsAdministrator?'QUẢN TRỊ VIÊN':'NGƯỜI DÙNG',
  name:h.MachineName||'Đang đọc hệ thống…',description:[h.OsCaption,gib(h.RamTotalBytes)+' RAM',gib(h.SystemDriveTotalBytes)].filter(Boolean).join('　·　'),
  stamp:Number.isFinite(now)?new Date(now).toLocaleTimeString('vi-VN'):dash,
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
 $('#settings').innerHTML=nav(11)+`<div class="credits">Thiết kế · ${esc(author)}<br>v${esc(version)} Preview　${link}</div>`
 M.innerHTML=`<div class="head"><div><h1>Tổng quan</h1><p>${paused?'Đã tạm dừng':'Phiên hỗ trợ tại máy'} · ${h.CollectedLocal?'Đánh giá lúc '+new Date(h.CollectedLocal).toLocaleTimeString('vi-VN'):'Đang đọc cấu hình…'}</p></div><div class="line"><button class="secondary" id="pause">${paused?'Tiếp tục':'Tạm dừng'}</button><button class="primary" id="refresh">Làm mới</button><button class="secondary" id="all">${icon(0)} Kiểm kê · ${count}</button></div></div>`+
 body+`<div class="tabs">${jump('h0','Sức khỏe hệ thống','on')}${jump('quick','Công cụ IT nhanh')}${jump('profile','Hồ sơ máy')}${jump('drift','So sánh baseline')}</div>
 <div class="release"><div><strong>AIO_PC_Doctor</strong> <span class="tag">v${esc(version)} Preview</span><p>Thiết kế bởi ${esc(author)} · ${link}</p></div><p>Kho phát hành chưa xác minh</p>${jump('updates','Kiểm tra cập nhật','secondary')}</div>`
}
function dialog(title,body){
 D.innerHTML='<div class="head"><h2>'+title+'</h2><button id="close" aria-label="Đóng">✕</button></div>'+body
 D.showModal()
}
document.addEventListener('click',e=>{
 const b=e.target.closest('button')
 if(!b)return
 const key=b.dataset.go||b.id,h=model.health||{}
 if(b.dataset.go&&window.matchMedia('(max-width:900px)').matches)document.body.classList.remove('fold')
 const reasons=(h.Deductions||[]).map(d=>'-'+d.Points+' · '+d.TitleVn+' '+(d.DetailVn||'')).join('\n')
 if(b.dataset.range){range=Number(b.dataset.range);draw();return}
 switch(key){
 case 'close':return D.close()
 case 'h0':if(D.open)D.close();M.scrollIntoView({block:'start'});return
 case 'menu':return document.body.classList.toggle('fold')
 case 'theme':return document.body.classList.toggle('dark')
 case 'pause':paused=!paused;return draw()
 case 'refresh':paused=false;send(key);return draw()
 case 'insights': case 'score':return dialog('Điểm sức khỏe · '+(h.Score??dash),'<p style="white-space:pre-wrap">'+esc(reasons||(!model.health?'Đang thu thập dữ liệu':'Không có khoản trừ điểm'))+'\n'+esc((h.NotCountedVn||[]).join('\n'))+'</p>')
 case 'summary':return dialog('Bàn giao ca hỗ trợ','<textarea readonly rows="9">'+esc([h.MachineName,h.OsCaption,h.CollectedLocal,'Điểm '+(h.Score??dash)+'/100',reasons,...(h.NotCountedVn||[])].join('\n'))+'</textarea><button id="copy" class="primary">Sao chép tóm tắt</button>'+jump(131,'Mở báo cáo'))
 case 'copy':D.querySelector('textarea').select();b.textContent=document.execCommand('copy')?'Đã sao chép':'Nhấn Ctrl+C';return
 case 'all':{
  dialog('12 nhóm · '+count+' mục','<input type="search" id="catalogFilter" placeholder="Tìm nhóm, ví dụ: phan cung" aria-label="Tìm nhóm"><div id="matches"></div>')
  const input=$('#catalogFilter')
  const fold=t=>t.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'').replaceAll('đ','d')
  input.oninput=()=>$('#matches').innerHTML=groups.map(([g,n,c],i)=>fold(g+' '+n).includes(fold(input.value.trim()))?jump('h'+i,icon(i)+n+'<small>'+c+' mục →</small>','row'):'').join('')||'<p>Không tìm thấy nhóm phù hợp.</p>'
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
 if(paused)return
 const full=!model.version||model.health?.CollectedLocal!==data.health?.CollectedLocal
 model=data
 draw(full)
})
send('ready')
