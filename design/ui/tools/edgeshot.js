// Usage: node tools/edgeshot.js <file:///url> <out.png> <width> <height> [scale]  (headless Edge, transparent background)
const fs=require('fs'),{execFileSync}=require('child_process'),path=require('path');
const [,,url,out,w,h]=process.argv;
const EDGE=['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe','C:/Program Files/Microsoft/Edge/Application/msedge.exe'].find(p=>fs.existsSync(p));
const prof=path.join(require('os').tmpdir(),'koi-edgeprof-'+process.pid);
execFileSync(EDGE,['--headless=new','--disable-gpu','--hide-scrollbars','--force-device-scale-factor='+(process.argv[6]||1),'--default-background-color=00000000',`--user-data-dir=${prof}`,`--window-size=${w},${h}`,`--screenshot=${out}`,url],{stdio:'ignore'});
console.log(fs.existsSync(out)?'ok '+out:'fail');
