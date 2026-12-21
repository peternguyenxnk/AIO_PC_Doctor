// Dashboard preview. No host objects or operating system permissions.
const product={verified:false,version:'1.0.2',author:'Nguyen The Phuong',repo:'peternguyenxnk/AIO_PC_Doctor'}
const github='https://github.com/'+product.repo
const external=(path,label)=>'<a target="_blank" rel="noopener noreferrer" href="'+github+path+'">'+label+' ↗</a>'
let autoCheck=false,checking=false,updateText='Kho phát hành chưa xác minh',sampleTime=new Date(),range=60
try{autoCheck=localStorage.getItem('doctor-check-release')==='on'}catch{}
function compareRelease(tag){
 const match=/^v?(\d+\.\d+\.\d+)$/i.exec(tag)
 if(!match)return 'Không xác định được phiên bản từ thẻ phát hành.'
 const numbers=match[1].split('.').map(Number),current=product.version.split('.').map(Number)
 const delta=numbers.map((x,i)=>x-current[i]).find(x=>x!==0)||0
 return (delta>0?'Có phiên bản mới':delta===0?'Cùng số phiên bản':'Bản ổn định gần nhất')+' · v'+match[1]
}
function syncUpdates(){
 for(const el of document.querySelectorAll('[data-update-status]'))el.textContent=updateText
 for(const el of document.querySelectorAll('[data-check]'))el.disabled=checking
 for(const el of document.querySelectorAll('[data-auto]'))el.checked=autoCheck
}
async function checkRelease(){
 if(!product.verified){updateText='Kho phát hành chưa xác minh';syncUpdates();return}
 if(checking)return
 checking=true;updateText='Đang kiểm tra GitHub…';syncUpdates()
 const abort=new AbortController(),timeout=setTimeout(()=>abort.abort(),9000)
 try{
  const res=await fetch('https://api.github.com/repos/'+product.repo+'/releases/latest',{credentials:'omit',referrerPolicy:'no-referrer',cache:'no-store',signal:abort.signal,headers:{Accept:'application/vnd.github+json'}})
  if(res.status===404)updateText='Chưa tìm thấy bản ổn định công khai.'
  else if(!res.ok)updateText='GitHub chưa trả về phiên bản · HTTP '+res.status
  else updateText=compareRelease((await res.json()).tag_name)
 }catch{updateText='Không kết nối được GitHub. Hãy thử lại.'}
 finally{clearTimeout(timeout);checking=false;syncUpdates()}
}
function updates(){
 return `<div class="release"><div><strong>AIO_PC_Doctor</strong> <span class="tag">v${product.version} Preview</span><p>Thiết kế bởi ${product.author} · ${external('','GitHub')} · ${external('/releases','Bản phát hành')}</p></div><div><label><input type="checkbox" disabled data-auto ${autoCheck?'checked':''}> Tự kiểm tra khi mở demo</label><p data-update-status>${esc(updateText)}</p></div><button class="secondary" data-check ${checking?'disabled':''}>Kiểm tra cập nhật</button></div>`
}
function updateDialog(){
 dialog('Cập nhật ứng dụng',updates()+'<p>Demo kiểm tra phiên bản ổn định công khai trên GitHub. Bản Preview có thể trùng số với bản ổn định. Bạn tự tải và cài từ trang phát hành.</p><p id="saveWarning"></p>')
}
document.addEventListener('change',ev=>{
 if(!ev.target.matches('[data-auto]'))return
 autoCheck=ev.target.checked
 try{localStorage.setItem('doctor-check-release',autoCheck?'on':'off')}
 catch{updateText='Trình duyệt chỉ lưu lựa chọn trong phiên này.'}
 syncUpdates()
})
function healthDetails(){
 dialog('Điểm sức khỏe mẫu',`<p>Điểm ban đầu 100 · Cách tính theo OverviewHealthHelper</p>${[[85,'Dung lượng sạc đầy còn 78% thiết kế','−6'],[105,'Một thiết bị gặp lỗi driver','−4']].map(([id,n,v])=>jump(id,n+'<small>'+v+'</small>','row')).join('')}<div class="output"><b>90 / 100</b><p>Không có dữ liệu tốc độ quạt. Mục này được loại khỏi phép tính. Cập nhật đang chờ và hạn chứng chỉ là thông tin bổ sung.</p></div>`)
}
function summary(){
 dialog('Bàn giao ca hỗ trợ',`<textarea readonly rows="9" aria-label="Tóm tắt mẫu">[DEMO] LAPTOP-IT01 · Windows 11 Pro
Sức khỏe 90/100 · Pin còn 78% dung lượng thiết kế.
Một thiết bị gặp lỗi driver. Hai bản cập nhật đang chờ.
BitLocker đang bảo vệ ổ C. TPM đã bật.
Cần kiểm tra driver, pin và hạn chứng chỉ.
Chưa thực hiện thay đổi trên máy.</textarea><div class="line"><button class="primary" id="copySummary">Sao chép tóm tắt</button>${jump(131,'Mở báo cáo')}</div>`)
}
document.addEventListener('click',async ev=>{
 const b=ev.target.closest('button');if(!b)return
 if(b.matches('[data-check]'))return checkRelease()
 if(b.id==='updates')updateDialog()
 if(b.id==='score')healthDetails()
 if(b.id==='summary')summary()
 if(b.id==='copySummary'){
 const area=D.querySelector('textarea');area.select()
 try{await navigator.clipboard.writeText(area.value);b.textContent='Đã sao chép'}catch{b.textContent='Nhấn Ctrl+C hoặc ⌘C'}
 }
 if(b.dataset.range){range=Number(b.dataset.range);render()}
})
function detailPanels(){
 const box=(title,rows)=>`<article class="card detailsBox"><h2>${title}</h2>${rows.map(([id,n,v,t])=>jump(id,`<span>${n}</span><b class="${t||''}">${v}</b>`,'row')).join('')}</article>`
 return `<div class="detailGrid">${box('Cần xử lý',[[105,'Driver thiết bị','1 lỗi','bad'],[18,'Windows Update','2 bản chờ','warn'],[85,'Sức khỏe pin','78%','warn'],[52,'Chứng chỉ gần hết hạn','14 ngày','warn']])}${box('Bảo mật & phục hồi',[[51,'BitLocker · C','Đang bảo vệ','good'],[79,'TPM','Đã bật','good'],[44,'CIS Windows 11','24 / 31'],[43,'Điểm khôi phục','2 ngày trước'],[55,'YARA','Chưa quét']])}${box('Thông tin thiết bị',[[80,'Bộ xử lý','Core i5 · 8 luồng'],[81,'Bộ nhớ','2 × 8 GiB DDR4'],[102,'Ổ hệ thống','NVMe · 129 GiB trống'],[83,'Đồ họa','Intel Iris Xe'],[70,'Kết nối','Wi-Fi · 5 GHz']])}</div>`
}
