"""Build the Vietnamese UI inventory from explicit WinForms source paths."""
import json,re
from pathlib import Path
base=Path(__file__).absolute().parent
root=base.parent
def read(f):
 p=root/f
 for a in reversed([p,*p.parents]):
  if a==root or root in a.parents:
   assert a.name!='02_ProjectDocuments' and not a.is_symlink()
 return p.read_text(encoding='utf-8-sig')
def path(f):
 return 'AIO_PC_Doctor/'+('Forms/' if f.startswith(('MainForm','HelpdeskQuick')) else 'Controls/' if f.endswith(('Panel','Panels','Form')) else '')+f+'.cs'
def src(f):return read(path(f))
def decode(x):
 try:return json.loads(x)
 except ValueError:return x[1:-1]
def strings(s):return [decode(x) for x in re.findall(r'"(?:\\.|[^"\\])*"',s)]
vn=json.loads(read('AIO_PC_Doctor/Resources/i18n/VN.json'))
tr={}
for line in src('I18n').splitlines():
 if 'new string[] {' in line and line.strip().startswith('{ "'):
  a=strings(line)
  if len(a)>1:tr[a[0]]=a[1]
hubs=[]
for line in src('MainForm').splitlines():
 if 'addHub("' in line:
  k,g,G,t,T=strings(line)[:5]
  hubs.append(dict(id=k,group=G,title=T,en=t,pages=[]))
assert len(hubs)==12
def entry(n,f,i,k='button',en=''):
 return dict(name=n,source=path(f),line=i,kind=k,en=en)
def add(h,f,n,lo=1,hi=99999,extra='',group='',shared=False):
 p=dict(title=n,group=group,source=path(f),line=lo,items=[],shared=shared)
 hubs[h]['pages'].append(p)
 take(p,f,lo,hi)
 for x in extra.split('|'):
  if x:p['items'].append(entry(x,f,lo,'manual'))
 return p
def take(p,f,lo=1,hi=99999):
 s=src(f)
 pattern=r'\b(?:PanelUi\.Button|MakeBtn|MakeButton|Btn|AddAdminShortcut|addMore|LinkButton|SegmentButton|SetButton)\(\s*(?:(?:bar|_toolbar|_\w+|"Yara\w+"),\s*)?(?:(?:[\w.]*Pick|L3?|I18n.T)\(\s*)?("(?:\\.|[^"\\])*")'
 for m in re.finditer(pattern,s):
  i=s.count('\n',0,m.start())+1
  if not lo<=i<=hi:continue
  a=strings(s[m.start():m.end()+180].split('\n\n')[0])
  en=json.loads(m[1])
  v=tr.get(en,en)
  if re.search(r'(?:L3?|Pick)\(\s*"|Btn\(bar,',m[0]) and len(a)>1 and re.match(r'\s*,\s*"',s[m.end():]):v=a[1]
  if f=='PdfToolsPanel' and i in [70,77,78,81,82,88,89,91,92,93,94,95]:continue
  p['items'].append(entry(v,f,i,'more' if 'addMore(' in m[0] else 'button',en))
def series(h,f,g,n,starts,end=99999):
 names=n.split('|')
 assert len(names)==len(starts)
 return [add(h,f,x,i,j-1,group=g) for x,i,j in zip(names,starts,starts[1:]+[end+1])]
def catalog(p,f,pattern,index,lo=1,hi=99999,kind='row'):
 for i,l in enumerate(src(f).splitlines(),1):
  if lo<=i<=hi and re.search(pattern,l):
   a=strings(l)
   if len(a)>index:p['items'].append(entry(a[index],f,i,kind))
def designer(p,lo,hi):
 f='MainForm.Designer'
 for i,l in enumerate(src(f).splitlines(),1):
  m=re.search(r'this\.(\w+)\.Text = "',l)
  if lo<=i<=hi and m and re.match(r'btn|button|.*B$|.*Button$|check|chk',m[1]):
   k=m[1];t=strings(l)[0]
   p['items'].append(entry(vn.get(k,tr.get(t,t)),f,i,'check' if k.startswith(('check','chk')) else 'button',t))
home=add(0,'OverviewPanel','Sức khỏe hệ thống',350,390)
catalog(home,'OverviewPanel','return L\\("Open',1,393,404,'link')
f='PlaybookHelper'
for func in re.findall(r'list.Add\((\w+)\(\)\)',src(f)):
 s=src(f).split('static Playbook '+func+'()')[1].split('return p;')[0]
 title=re.search('TitleVn = "([^"]+)',s)[1]
 p=add(1,'PlaybooksPanel',title,78,93,group='Playbook')
 p['source']=path(f);p['line']=src(f).split('static Playbook '+func+'()')[0].count('\n')+1
 p['steps']=[strings(m[0])[1] for m in re.finditer(r'\bStep\(\s*".*?",\s*".*?"',s,re.S)]
 p['targets']=[]
 for m in re.finditer(r'p.Steps.Add\(Step\((.*?)\)\);',s,re.S):
  a=strings(m[1])
  p['targets'].append(a[4] if len(a)>5 else '')
 if 'EvidenceStep(' in s:
  p['steps'].append('Thu thập bằng chứng')
  p['targets'].append('reports')
 assert len(p['targets'])==len(p['steps'])
series(1,'TroubleshootersForm','Khắc phục','Máy in|Windows Update|Crash dumps (BSOD)',[130,217,282])
general=add(2,'ToggleCatalog','Tinh chỉnh chung')
advanced=add(2,'MainForm.Designer','Nâng cao · /unsafe',2830)
for i,l in enumerate(src('ToggleCatalog').splitlines(),1):
 if l.strip().startswith('D("'):
  a=strings(l);general['items'].append(entry(a[2],'ToggleCatalog',i,'status' if l.endswith('true,') else 'switch',a[1]))
for i,l in enumerate(src('MainForm.Designer').splitlines(),1):
 m=re.search(r'this\.(\w+) = new AIO_PC_Doctor.ToggleCard',l)
 if m and i>=118 and m[1] not in 'hwDetailed WAB AddCMDB AddOwnerB DSB SSB STB PMB'.split():
  k=m[1]
  if k in vn and '"'+k+'"' not in src('ToggleCatalog'):(advanced if i<=121 else general)['items'].append(entry(vn[k],'MainForm.Designer',i,'switch',k))
p=add(2,'MainForm.Registry','Sửa Registry',extra='Chọn mục phát hiện');designer(p,4976,5182)
for p,a,b in zip(series(2,'MainForm.Designer','Tích hợp','Thêm hoặc sửa menu|Gỡ menu|Menu có sẵn|Lệnh Run|Biến hệ thống|Phông chữ',[5526,5871,5967,6122,6293,6426],6550),[5526,5871,5967,6122,6293,6426],[5870,5966,6121,6292,6425,6550]):designer(p,a,b)
p=add(3,'MainForm.Apps','Tải ứng dụng');designer(p,3285,3540)
add(3,'WingetPanel','Winget')
lic=series(3,'SoftwareLicensePanel','Bản quyền','Kiểm kê phần mềm|Bản quyền & kích hoạt|Lệnh bản quyền|Cài đặt hơn 180 ngày',[188,335,904,1686])
catalog(lic[2],'LicenseAdminHelper',r'^\s+(Win|Office)\(',3)
for m in re.finditer(r'^ +Fixed\([^\n]+\n(?: +"[^\n]+",\n)? +".*?", ".*?"',src('LicenseAdminHelper'),re.M):
 lic[2]['items'].append(entry(strings(m[0])[-1],'LicenseAdminHelper',src('LicenseAdminHelper')[:m.start()].count('\n')+1,'row'))
add(3,'PortableAppsPanel','Portable Apps')
p=add(3,'MainForm.UninstallSoftware','Ứng dụng đã cài');designer(p,2860,2950)
p=add(3,'MainForm.Startup','Khởi động');designer(p,2965,3270)
add(3,'SuppCPanels','Autoruns',180,330)
series(4,'DashboardPanel','Lịch sử','Hệ thống|Dòng thời gian quét',[129,174])
series(4,'RestoreUndoPanel','Khôi phục','Hoàn tác|Mặc định toàn cục|Điểm khôi phục',[117,161,203])
p=add(5,'CisBenchmarkPanel','CIS Benchmark')
catalog(p,'CisBenchmarkHelper',r'^\s+Title = "',0)
for n in ['Phần mở rộng','Trình thông dịch','LOLBins']:add(5,'ExecutionControlPanel',n,group='Kiểm soát thực thi')
series(5,'BrowserAccountSecurityPanel','Bảo mật','Trình duyệt & tiện ích|Tài khoản & đăng nhập|Hướng dẫn MFA|BitLocker|Chứng chỉ',[148,206,234,304,646])
series(6,'YaraScannerPanel','YARA','Mục tiêu quét|Quy tắc & engine|Kết quả & báo cáo|Cách ly|Gói quy tắc & lịch quét',[233,919,978,1026,1066])
series(7,'NetworkToolsPanel','Công cụ mạng','Kết nối hiện tại|Traceroute|Tra cứu DNS|Kiểm tra cổng|Sửa nhanh|IP công cộng|Đo tốc độ|Wake-on-LAN|Lịch sử quét',[148,166,183,202,222,256,299,436,589])
for n,a,b in [('Ping',4517,4671),('Đổi DNS',4219,4516),('HOSTS',4672,4975)]:
 p=add(7,'MainForm.Designer',n,a,b);designer(p,a,b)
for p in series(7,'NetworkMonitorPanel','Giám sát','Adapter|Kết nối|Cổng|Tiến trình|ARP|Bộ nhớ DNS|Wi-Fi|Quét mạng LAN',[310,335,345,355,365,375,410,438]):take(p,'NetworkMonitorPanel',246,246)
add(7,'SuppCPanels','Phân tích Wi-Fi',350,520)
for n in ['Tổng quan','CPU','RAM','Lưu trữ','Đồ họa & bo mạch','Mạng & thiết bị','Pin & nguồn']:add(8,'HardwarePanel',n,74,180,group='Kiểm kê')
for p in series(8,'DiagnosticsPanel','Chẩn đoán','Quick / Full / Stress|Tải CPU & RAM|Ổ đĩa & SMART|Mạng & pin|GPU & kết xuất 2D|Thiết bị ngoại vi',[112,137,160,190,208,231],335):take(p,'DiagnosticsPanel',83,90)
series(8,'HardwareTestPanel','Kiểm thử','Bàn phím|Màn hình|Loa|Micro|Webcam|Chuột & touchpad|Tổng kết',[310,540,635,697,902,994,1071],1108)
for n,a,b in [('Lệnh xử lý sự cố',19,253),('Danh mục lỗi',254,9999)]:
 p=add(8,'TroubleshootPanel',n);catalog(p,'TroubleshootCatalog','new TroubleshootEntry\\(',3,a,b)
add(8,'RecoveryDiskPanels','Hướng dẫn kiểm tra RAM',750)
add(8,'DiskHealthPanel','Sức khỏe ổ đĩa')
series(8,'RecoveryDiskPanels','Ổ đĩa','Đo hiệu năng|Phân vùng',[480,640],749)
series(8,'DeviceDriverPanel','Thiết bị','Thiết bị PnP|Sao lưu & cài driver|Hồ sơ Wi-Fi|Sức khỏe & quản trị',[114,145,216,265])
add(8,'MainForm.DiskActivity','Hoạt động thư mục',extra='Chọn thư mục|Toàn ổ đĩa|Bắt đầu|Dừng|Thêm|Xóa|Xóa tất cả|Xuất…|Mở vị trí|Sao chép đường dẫn|Loại trừ thư mục')
p=add(9,'MainForm.Cleaner','Dọn dẹp');designer(p,3541,4172)
add(9,'MainForm.FileHandles','Tệp đang bị khóa',extra='Chọn tệp|Tìm|Chọn tất cả|Dừng')
series(9,'SecureErasePanel','Xóa an toàn','Chọn phương pháp|Tệp & thư mục|Vùng trống|Purge / Destroy|Biên bản',[169,255,486,659,1317])
series(9,'RecoveryDiskPanels','Phục hồi','Thùng rác|Shadow Copy',[102,142],470)
add(9,'SuppCPanels','Tìm tệp nhanh',530)
add(9,'PdfToolsPanel','Công cụ PDF')
add(9,'PdfVisualForm','Trình sửa PDF')
add(9,'ScreenshotPanel','Chụp màn hình')
add(9,'FileCompressorPanel','Nén tệp, ảnh & PDF')
series(9,'FileHashPanel','Kiểm tra tệp','Mã băm|Tệp trùng',[60,125])
add(9,'UsbHistoryPanel','Lịch sử USB')
series(9,'CopyQueuePanel','Sao chép','Hàng chờ|Lịch sao chép',[220,600],800)
add(9,'IsoToolsPanel','Gắn & ghi ISO')
add(9,'HexViewerPanel','Xem Hex')
add(10,'ApplicationConfigPanel','Xuất & gửi báo cáo',300,350)
series(10,'ApplicationConfigPanel','Kênh gửi','Teams|Slack|Discord|Telegram|Email SMTP|Nhật ký gửi & thử lại|Quyền riêng tư & bí mật',[355,382,415,445,475,535,582],659)
series(10,'AssetSchedulePanel','Tài sản','Kiểm kê|So sánh thay đổi|Lịch tuần',[106,184,218])
series(10,'NotificationAuditPanel','Cảnh báo','Trung tâm thông báo|Ngưỡng cảnh báo|Nhật ký kiểm toán',[121,261,443],578)
series(10,'DiagnosticSnapshotPanel','Bằng chứng','Gói chẩn đoán|Snapshot trước & sau',[98,231])
add(10,'CloudReadinessPanel','Cloud Readiness · cục bộ')
for n,controls in [('Hành vi','Truy cập nhanh|Khởi động cùng Windows|Nhận biết DPI'),('Giao diện','Sáng / tối|Màu nhấn'),('Ngôn ngữ','Tiếng Việt|English|简体中文'),('Cập nhật','Cập nhật khi khởi động|Kiểm tra cập nhật|Mở GitHub Releases'),('Sao lưu cài đặt','Xuất cài đặt|Nhập cài đặt'),('Khắc phục sự cố','Mở thư mục logs|Sao chép chẩn đoán|Xem lỗi|Mở thư mục cấu hình|Sửa chữa|Củng cố chính sách'),('Giới thiệu','')]:add(11,'MainForm.Options',n,extra=controls)
for n,a,b,x in [('Công cụ IT nhanh',96,140,'Xuất ZIP|Sửa kẹt máy in|Làm mới DNS|Kiểm tra Domain & GPO|Dọn cache Teams'),('Hồ sơ máy',150,185,''),('So sánh baseline',190,220,'')]:add(0,'HelpdeskQuickToolsForm',n,a,b,x,shared=True)

def page(n):return next(p for h in hubs for p in h['pages'] if p['title']==n)
catalog(page('Menu có sẵn'),'MainForm.Designer','LabelText =',0,5970,6110,'switch')
for p in hubs[8]['pages']:
 if p['group']=='Kiểm thử' and p['title']!='Tổng kết':take(p,'HardwareTestPanel',265,284)
p=page('Lệnh xử lý sự cố')
p['items']=[x for x in p['items'] if x['en']!='Related commands']
for i,l in enumerate(src('MainForm.Cleaner').splitlines(),1):
 if l.strip().startswith('AddCleanCategory('):
  for key in l.split('(')[1].split(')')[0].split(', ')[2:]:
   p=page('Dọn dẹp')
   if not any(x['name']==vn.get(key,key) for x in p['items']):p['items'].append(entry(vn.get(key,key),'MainForm.Cleaner',i,'check'))
for name,fn,field in [('Tải ứng dụng','feed.json','Title')]:
 for m in re.finditer('"'+field+r'"\s*:\s*"([^"]+)"',read(fn)):
  x=entry(m[1],'MainForm',read(fn)[:m.start()].count('\\n')+1,'row')
  x['source']=fn
  page(name)['items'].append(x)
catalog(page('Portable Apps'),'PortableAppsCatalog','Id = .*Name = ',1)
for p in hubs[11]['pages']:
 for i,l in enumerate(src('MainForm.Options').splitlines(),1):
  if 'AddOptionsSection(' in l and strings(l) and strings(l)[0]==['Behavior','Appearance','Language','Updates','Settings backup','Troubleshooting','About'][hubs[11]['pages'].index(p)]:p['line']=i
for h in hubs:
 for p in h['pages']:
  for x in p['items']:
   if x['kind']=='manual':x['line']=p['line']
for p in hubs[7]['pages'][1:8]:take(p,'NetworkToolsPanel',138,138)
for x in page('Hành vi')['items']+[page('Cập nhật')['items'][0]]:x['kind']='check'
for p in hubs[1]['pages'][:15]:assert p['steps']
for p,a,b in zip(hubs[5]['pages'][1:4],[65,84,96],[79,91,102]):catalog(p,'ExecutionControlPanel',r'^\s+\{ "',0,a,b,'check')
for h in hubs:
 for p in h['pages']:
  f=p['source']
  if not f.startswith('AIO_PC_Doctor/Controls/'):continue
  for i,l in enumerate(read(f).splitlines(),1):
   if not re.search(r'new CheckBox\b',l):continue
   block='\n'.join(read(f).splitlines()[i-1:i+5]).split('}')[0]
   m=re.search(r'\bText\s*=\s*(?:[\w.]+\(\s*)?"([^"]+)"',block)
   if not m:continue
   candidates=[q for q in h['pages'] if q['source']==f and q['line']<=i]
   if not candidates or max(candidates,key=lambda q:q['line']) is not p:continue
   if f.endswith(('TroubleshootPanel.cs','HardwarePanel.cs','SuppCPanels.cs','RecoveryDiskPanels.cs')):continue
   p['items'].append(entry(tr.get(m[1],m[1]),f.split('/')[-1][:-3],i,'check',m[1]))
for x in page('Dọn dẹp')['items']:
 m=re.fullmatch('(chrome|edge|firefox|brave|IE)(Cache|Cookies|History|Session|Pws|Passwords)',x['name'])
 if m:x['name']=m[1].title().replace('Ie','Internet Explorer')+' · '+dict(Cache='Bộ nhớ đệm',Cookies='Cookies',History='Lịch sử',Session='Phiên',Pws='Mật khẩu',Passwords='Mật khẩu')[m[2]]
page('Portable Apps')['items'].insert(4,entry('Copy không cần mạng','PortableAppsPanel',392,'button','Copy Offline'))
out=['# Kiểm kê giao diện AIO_PC_Doctor','','Mỗi dòng tính một màn hình nghiệp vụ hoặc một kịch bản có quy trình riêng. Các nút, tiêu chí CIS, lệnh, mã lỗi và tùy chọn trong màn hình được liệt kê bên dưới. Các lối tắt dùng chung được ghi riêng. Tên rút gọn trong demo có thể khác nhãn gốc. Phạm vi là mã nguồn, chưa kiểm tra runtime Windows.']
num=0
for h in hubs:
 print(h['title'],len(h['pages']))
 out+=['','## '+h['title']+' · '+str(sum(not p['shared'] for p in h['pages']))]
 for p in h['pages']:
  if not p['shared']:num+=1
  p['id']=str(num).zfill(3) if not p['shared'] else 'Ctrl+K'
  items=p['items']
  assert all(x['name'] for x in items)
  out+=['','### '+p['id']+' · '+p['group']+' '+p['title'],'','['+p['source']+'](../'+p['source']+'#L'+str(p['line'])+')','']
  out+=['- '+x for x in p.get('steps',[])]
  out+=['- '+x['name']+(' (dịch / gom thủ công)' if x['kind']=='manual' else ' · ['+str(x['line'])+'](../'+x['source']+'#L'+str(x['line'])+')') for x in items]
print('Total',num)
out.insert(2,f'**{num} mục nghiệp vụ trong 12 mục điều hướng** · gồm Nâng cao và phần chuẩn bị Cloud cục bộ. Ba trang Ctrl+K được ghi riêng.\n')
(base/'inventory.md').write_text('\n'.join(out)+'\n')
(base/'source-data.js').write_text('window.SOURCE_DATA='+json.dumps(hubs,ensure_ascii=False)+';\n')
