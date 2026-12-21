const H=window.SOURCE_DATA,$=s=>document.querySelector(s),D=$('dialog'),M=$('main')
const norm=s=>s.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'').replaceAll('đ','d')
const P=H.flatMap((h,i)=>h.pages.map(p=>Object.assign(p,{h:i,key:p.shared?'q'+h.pages.indexOf(p):String(+p.id)})))
const find=k=>P.find(p=>p.key==k),count=h=>h.pages.filter(p=>!p.shared).length
let profile=0,p=P[0],memory={},chosen=new Set,step={},timer,paused=false,run=0
const hit=(x,i)=>`<button data-item="${i}" title="${esc(x.en||x.name)}">${esc(x.name)}</button>`
const nav=i=>jump(memory[i]||H[i].pages[0].key,icon(i)+esc(H[i].title)+`<small>${count(H[i])}</small>`,p.h===i?'active':'')
$('#menu').innerHTML=icon(12);$('#theme').innerHTML=icon(14);$('#search').innerHTML=icon(13)+'Tìm công cụ… <kbd>Ctrl K</kbd>'
function dashboard(){
 const metrics=[['CPU',8,80,28,'%','#6056df'],['RAM',8,81,62,'%','#0b988d'],['Ổ đĩa C',8,102,73,'%','#db8526'],['Mạng',7,70,18,' Mb/s','#3884dc']].map(([n,i,k,v,u,c],j)=>[n,i,k,j===2?v:v+(run+j)%4-j,u,c])
 return dashboardView({notes:['4 nhân · 8 luồng','16 GiB tổng cộng','Mức sử dụng ổ C','Wi-Fi · 5 GHz'],score:90,role:'QUẢN TRỊ VIÊN',name:'LAPTOP-IT01',description:'Windows 11 Pro　·　16 GiB RAM　·　512 GB SSD',
 stamp:sampleTime.toLocaleTimeString('vi-VN'),metrics,panels:detailPanels(),points:j=>Array.from({length:40},(_,a)=>a*5+','+(23+Math.sin(a*.54*range/60+j)*6+Math.cos(a*2.1+j*8)*4+Math.sin(a*17+j+run)*5)).join(' ')})
}
const notes={34:'Danh sách chỉ dựa trên ngày cài đặt. Windows chưa cung cấp thời điểm dùng gần nhất.',49:'Tài khoản cục bộ • Nhóm quản trị viên • Chính sách mật khẩu và khóa tài khoản',50:'Kiểm tra MFA trong tài khoản của nhà cung cấp. Trạng thái MFA trên cloud chưa thể xác minh tại máy.',94:'Phát âm trái, phải và cả hai kênh tại Thiết bị ngoại vi, sau đó đánh dấu kết quả tại đây.',147:'Lưu và kiểm tra cấu hình cục bộ. Máy chủ quản lý tập trung chưa được triển khai.',154:'AIO_PC_Doctor · 1.0.2 Preview · GPL-3.0',115:'Purge là quy trình có hướng dẫn trong chế độ /unsafe. Destroy cần xử lý vật lý.'}
function render(){
 const h=H[p.h];let last=''
 $('nav').innerHTML=H.slice(0,11).map((a,i)=>{let t=a.group===last?'':'<label>'+esc(a.group)+'</label>';last=a.group;return t+nav(i)}).join('')
 $('#settings').innerHTML=nav(11)+`<div class="credits">Thiết kế · ${product.author}<br>v${product.version} Preview　${external('','GitHub')}</div>`
 $('#crumb').textContent='AIO_PC_Doctor  /  '+h.title
 const pages=h.pages.filter(x=>!x.shared),groups=[...new Set(pages.map(x=>x.group))]
 const head=`<div class="head"><div><h1>${esc(h.title)}</h1><p>${p.h?count(h)+' mục trong danh mục':'Dữ liệu mô phỏng · '+(paused?'Đã tạm dừng':'Phiên hỗ trợ tại máy')}</p></div><div class="line">${!p.h?'<button class="secondary" id="pause">'+(paused?'Tiếp tục':'Tạm dừng')+'</button><button class="primary" id="refresh">Làm mới</button>':''}<button class="secondary" id="all">${icon(0)} Kiểm kê · ${P.filter(x=>!x.shared).length}</button></div></div>`
 const tabs=`<div class="tabs">${groups.length>1?groups.map(g=>jump(pages.find(x=>x.group===g).key,g||'Công cụ khác',p.group===g?'on':'')).join(''):''}</div><div class="tabs">${pages.filter(x=>x.group===p.group).map(x=>jump(x.key,esc(x.title),p===x?'on':'')).join('')}</div>`
 const extras=!p.h?`<div class="tabs">${h.pages.map(x=>jump(x.key,x.title,p===x?'on':'')).join('')}</div>`:p.h===6?jump(112,'Xóa an toàn ↗','secondary'):p.key==94?jump(91,'Mở thiết bị ngoại vi ↗','secondary'):''
 M.innerHTML=head+(p.key==1?dashboard()+extras+updates():(!p.h?'':tabs)+extras+([151,154].includes(+p.key)?updates():'')+workspace())
 if($('#filter')){
 const filter=()=>document.querySelectorAll('#rows button').forEach(b=>b.hidden=!norm(b.textContent).includes(norm($('#filter').value))||p.key==44&&profile===1&&/copilot/i.test(b.textContent))
 $('#filter').oninput=filter
 if($('#profile')){
 $('#profile').selectedIndex=profile
 $('#profile').onchange=()=>{profile=$('#profile').selectedIndex;filter();$('#out').textContent=(profile?30:31)+' tiêu chí trong hồ sơ';$('#filter').placeholder='Lọc '+(profile?30:31)+' tiêu chí…'}
 }
 filter()
}
}
function workspace(){
 let controls='',rows='',more='',ref='',n=0
 p.items.forEach((x,i)=>{
 ref+=`<p>${esc(x.name)} · ${esc(x.source)} ${x.kind==='manual'?'(nhóm, nhãn rút gọn)':'L'+x.line}</p>`
 if(p.key==151)return
 if(['switch','status','check','row'].includes(x.kind)){
 const mark=chosen.has(p.key+'-'+i)
 rows+=`<button class="row ${mark?'checked':''}" data-item="${i}" aria-pressed="${mark}"><small style="margin:0">${String(++n).padStart(2,'0')}</small>${esc(x.name)}<span class="end"></span>${x.kind==='status'?'<small>Chỉ đọc</small>':x.kind==='switch'?'<span class="switch"></span>':mark?'✓':'○'}</button>`
 }else if(x.kind==='more')more+=hit(x,i)
 else if(x.line!==161||!x.source.endsWith('PdfToolsPanel.cs'))controls+=hit(x,i)
 })
 const idx=step[p.id]||0
 const steps=p.steps?`<progress value="${idx}" max="${p.steps.length}"></progress>${p.steps.map((s,i)=>`<div class="row"><span class="tag">${i<idx?'✓':i+1}</span>${esc(s)}${idx===i?'<small>Đang chọn</small>':''}</div>`).join('')}`:''
 const input=({53:'Tệp hoặc thư mục mẫu',59:'Tên máy hoặc IP',60:'Tên miền',61:'Máy và cổng',65:'Địa chỉ MAC',67:'IP hoặc tên miền',69:'Tên miền',119:'Tên tệp',30:'Tên gói Winget',147:'Địa chỉ HTTPS'})[p.key]
 return `<section class="card"><div class="head"><h2>${esc(p.title)}</h2><span class="tag">${p.id}</span></div>${notes[p.key]?'<p>'+notes[p.key]+'</p>':''}${input?'<input id="target" placeholder="'+input+'" aria-label="'+input+'">':''}${p.key==44?'<select aria-label="Hồ sơ" id="profile"><option>Windows 11</option><option>Windows 10</option></select>':''}<div class="tools">${controls}${more?'<button id="more">Thêm công cụ ▾</button>':''}</div>${more?'<div id="extra" hidden><div class="tools">'+more+'</div></div>':''}${steps}<div class="output" id="out" role="status">${chosenForPage()||'Bản xem thử · Chưa thực hiện thao tác nào trên máy.'}</div>${rows?'<div class="pin"><input id="filter" placeholder="Lọc '+n+' mục…" aria-label="Lọc danh sách"></div><div id="rows">'+rows+'</div>':''}<details><summary>Đối chiếu mã nguồn · ${p.source}</summary>${ref||p.source+' · L'+p.line}</details></section>`
}
function chosenForPage(){return p.items.filter((_,i)=>chosen.has(p.key+'-'+i)).map(x=>esc(x.name)).join(' · ')}
function go(k){
 const next=find(k);if(!next)return
 p=next;memory[p.h]=p.key;D.close();if(matchMedia('(max-width:900px)').matches)document.body.classList.remove('fold')
 render();window.scrollTo(0,0)
}
function dialog(title,body){
 D.innerHTML=`<div class="head"><h2>${esc(title)}</h2><button id="close" aria-label="Đóng">✕</button></div>${body}`
 if(!D.open)D.showModal()
}
function search(all=false){
 dialog(all?'Kiểm kê theo mục điều hướng':'Tìm công cụ',`<input type="search" placeholder="Nhập tên, mã số hoặc thao tác…" aria-label="Tìm kiếm"><div class="results"></div>`)
 const input=$('dialog input')
 function show(){
 let q=norm(input.value.trim()),html=''
 for(const h of H){
 let section=''
 for(const x of h.pages){
 const match=x.items.find(y=>norm(y.name+' '+y.en).includes(q))
 if(!q||norm([x.title,x.group,h.title,h.en,x.id].join(' ')).includes(q)||match)
 section+=jump(x.key,`<span class="tag">${x.id}</span><span>${esc(x.title)}${q&&match?'<br><small>'+esc(match.name)+'</small>':''}</span><small>${esc(x.group)}</small>`,'row')
 }
 if(section)html+='<h3>'+esc(h.title)+' · '+count(h)+'</h3>'+section
 }
 $('.results').innerHTML=html||'<p>Không tìm thấy mục phù hợp.</p>'
 }
 input.oninput=show;show();input.focus()
 D.onkeydown=ev=>{let a=[...D.querySelectorAll('.results button')],i=a.indexOf(document.activeElement);if(ev.key==='Enter'&&i<0){ev.preventDefault();a[0]?.click()}if(ev.key==='ArrowDown'||ev.key==='ArrowUp'){ev.preventDefault();(a[i+(ev.key==='ArrowDown'?1:-1)]||input).focus()}}
}
function item(i,b){
 const x=p.items[i],k=p.key+'-'+i
 if(['row','switch','check'].includes(x.kind)&&!(p.key==110&&x.name==='Chọn tất cả')){
 if(x.kind==='row'&&p.key!=44&&p.key!=29&&p.key!=35&&!chosen.has(k))for(const a of chosen)if(a.startsWith(p.key+'-'))chosen.delete(a)
 if(chosen.has(k))chosen.delete(k);else chosen.add(k)
 const q=$('#filter').value;render();$('#filter').value=q;$('#filter').oninput();document.querySelector('[data-item="'+i+'"]')?.focus({preventScroll:true});return
 }
 if(p.key==149&&!i){document.body.classList.toggle('dark');return}
 if(p.key==110&&x.name==='Chọn tất cả'){
 const ids=p.items.map((a,j)=>a.kind==='check'&&j!==i?p.key+'-'+j:null).filter(Boolean)
 const clear=ids.every(id=>chosen.has(id))
 for(const id of ids)if(clear)chosen.delete(id);else chosen.add(id)
 render();return
 }
 if(p.key==58&&i>0&&i<=3)return go([0,77,76,71][i])
 if(p.steps){
 if(i===1){
 const k=p.targets[step[p.id]||0],dest={network:70,networkToolbox:58,reports:131,drivers:105,startup:37,diagnostics:86,overview:1,cleaner:110,software:31,alerts:142,yara:53,hardware:79,cis:44}[k]
 if(dest)return go(dest)
 $('#out').textContent=k?'Mã hiện tại chưa ánh xạ đích '+k:'Bước thực hiện thủ công';return
 }
 if(i===7)return go(131)
 if(i===0||i===2||i===3){step[p.id]=i===0?0:Math.min((step[p.id]||0)+1,p.steps.length);render();$('#out').textContent=['Đã bắt đầu','', 'Đã đánh dấu bước','Đã bỏ qua bước'][i]+' · demo';return}
 }
 if(p.key==120&&x.line===72)return go(121)
 if(p.key==53&&[350,356,361].includes(x.line))$('#target').value=x.name
 const target=$('#target')?.value||$('#profile')?.value||''
 dialog(x.name,`<p>${esc(H[p.h].title)} / ${esc(p.title)}</p><div class="output">${esc(target)||chosenForPage()||esc(p.steps?.[step[p.id]||0]||x.en||x.name)}</div><p style="margin:16px 0">Chế độ mô phỏng chỉ ghi thao tác vào phiên demo. Dữ liệu trên máy không thay đổi.</p><div class="line"><button class="secondary" id="back">Quay lại</button><button class="primary" id="run">Thử thao tác</button></div>`)
 $('#run').onclick=()=>{D.close();$('#out').innerHTML='<b>'+esc(x.name)+'</b> · Đã mô phỏng '+esc(target)+'<p>'+esc(x.source)+' · '+(x.kind==='manual'?'nhãn rút gọn':'L'+x.line)+'</p>';$('#out').scrollIntoView({block:'nearest'})}
}
document.addEventListener('click',ev=>{
 const b=ev.target.closest('button');if(!b)return
 if(b.dataset.go)return go(b.dataset.go)
 if(b.dataset.item)return item(+b.dataset.item,b)
 switch(b.id){
 case 'menu':document.body.classList.toggle('fold');break
 case 'theme':document.body.classList.toggle('dark');break
 case 'search':search();break
 case 'all':search(true);break
 case 'pause':paused=!paused;render();break
 case 'refresh':run++;sampleTime=new Date();render();break
 case 'more':$('#extra').hidden=!$('#extra').hidden;break
 case 'back':case 'close':D.close();break
 case 'help':help()
 }
})
function help(){dialog('Phím tắt','<p>Ctrl + K　Tìm công cụ</p><p>Ctrl + /　Xem phím tắt</p><p>Esc　Đóng cửa sổ</p>')}
D.addEventListener('close',()=>D.onkeydown=null)
document.addEventListener('keydown',e=>{
 if((e.metaKey||e.ctrlKey)&&['k','/'].includes(e.key.toLowerCase())){e.preventDefault();e.key==='/'?help():search()}
 if(e.key==='Escape')document.body.classList.remove('fold')
})
render()

if(autoCheck)checkRelease()
setInterval(()=>{
 if(p.key!=1||paused||document.hidden||D.open)return
 run++;sampleTime=new Date()
 const temp=document.createElement('div');temp.innerHTML=dashboard()
 const current=$('.metrics'),next=temp.querySelector('.metrics')
 if(current&&next)for(let i=0;i<4;i++)current.children[i].innerHTML=next.children[i].innerHTML
 if($('.range small'))$('.range small').textContent='Mẫu lúc '+sampleTime.toLocaleTimeString('vi-VN')
},5000)
