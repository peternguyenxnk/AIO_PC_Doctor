// Generate the WinForms assets from the two polygons in the dashboard mark.
const fs=require('node:fs'),zlib=require('node:zlib')
const root=__dirname+'/../AIO_PC_Doctor/'
const mark=[[[5,23],[13,9],[18,9],[10,23]],[[15,23],[21,12],[30,27],[24,27],[21,21],[20,23]]]
function inside(x,y,path){
 let hit=false
 for(let i=0,j=path.length-1;i<path.length;j=i++){
  const [a,b]=path[i],[c,d]=path[j]
  if((b>y)!=(d>y)&&x<(c-a)*(y-b)/(d-b)+a)hit=!hit
 }
 return hit
}
function chunk(tag,bytes){
 const body=Buffer.concat([Buffer.from(tag),bytes]),head=Buffer.alloc(4),tail=Buffer.alloc(4)
 let crc=-1
 for(const b of body){crc^=b;for(let i=0;i<8;i++)crc=(crc>>>1)^((crc&1)?0xedb88320:0)}
 head.writeUInt32BE(bytes.length)
 tail.writeUInt32BE((~crc)>>>0)
 return Buffer.concat([head,body,tail])
}
function png(n){
 const header=Buffer.alloc(13),raw=Buffer.alloc(n*(4*n+1))
 header.writeUInt32BE(n);header.writeUInt32BE(n,4);header[8]=8;header[9]=6
 for(let i=0;i<n*n;i++){
  let alpha=0,white=0
  for(let k=0;k<16;k++){
   const x=(i%n+(k%4+.5)/4)*36/n,y=(Math.floor(i/n)+(Math.floor(k/4)+.5)/4)*36/n
   if(Math.hypot(Math.max(0,Math.abs(x-18)-8),Math.max(0,Math.abs(y-18)-8))>10)continue
   alpha++
   if(mark.some(p=>inside(x,y,p)))white++
  }
  if(alpha)raw.set([97,88,237].map(v=>Math.round(v+(255-v)*white/alpha)).concat(Math.round(alpha*255/16)),4*i+Math.floor(i/n)+1)
 }
 return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),chunk('IDAT',zlib.deflateSync(raw)),chunk('IEND',Buffer.alloc(0))])
}
const sizes=[16,20,24,32,40,48,64,128,256],dir=Buffer.alloc(6+16*sizes.length)
dir[2]=1;dir[4]=sizes.length
let offset=dir.length
const images=sizes.map((n,i)=>{
 const b=png(n),pos=6+16*i
 dir[pos]=dir[pos+1]=n%256;dir[pos+4]=1;dir[pos+6]=32
 dir.writeUInt32LE(b.length,pos+8);dir.writeUInt32LE(offset,pos+12)
 offset+=b.length
 return b
})
const ico=Buffer.concat([dir,...images])
fs.writeFileSync(root+'AIO_PC_Doctor.ico',ico)
fs.writeFileSync(root+'Resources/Assets/logo.png',images[7])
for(const name of ['MainForm','SplashForm','FirstRunForm']){
 const filename=root+'Forms/'+name+'.resx'
 fs.writeFileSync(filename,fs.readFileSync(filename,'utf8').replace(/(<data name="(?:\$this|launcherIcon)\.Icon"[^>]*>\s*<value>)[^<]+/g,(_,head)=>head+ico.toString('base64')))
}
