const {spawn}=require('node:child_process');
const fs=require('node:fs');const path=require('node:path');const http=require('node:http');const assert=require('node:assert/strict');
const scratch=path.join(__dirname,'.tmp');fs.mkdirSync(scratch,{recursive:true});const base=fs.mkdtempSync(path.join(scratch,'server-')),root=path.join(base,'share'),outside=path.join(base,'outside');fs.mkdirSync(root,{recursive:true});fs.mkdirSync(outside,{recursive:true});fs.mkdirSync(path.join(root,'Nested folder'),{recursive:true});
const payload=Buffer.alloc(262144);for(let i=0;i<payload.length;i++)payload[i]=i%251;
fs.writeFileSync(path.join(root,'movie.mp4'),payload);fs.writeFileSync(path.join(root,'empty.txt'),'');fs.writeFileSync(path.join(root,'hello & नमस्ते.txt'),'hello world');fs.writeFileSync(path.join(root,'Nested folder','child.txt'),'nested');fs.writeFileSync(path.join(root,"quote's & file.txt"),'safe');fs.writeFileSync(path.join(outside,'secret.txt'),'SECRET');
try{fs.symlinkSync(outside,path.join(root,'external'),'junction')}catch(e){if(e.code!=='EEXIST' && e.code!=='EPERM')throw e; if(e.code==='EPERM')console.log('SKIP Junction creation not permitted by environment')}
const token='0123456789abcdef0123456789abcdef',prefix='/s/'+token+'/',port=18947;
const proc=spawn(path.resolve(__dirname,'../FolderLink-Online.exe'),['--serve',root,String(port),token],{windowsHide:true});let failures='';proc.stderr.on('data',x=>failures+=x);proc.stdout.on('data',x=>console.log('Server: '+x.toString().trim()));proc.on('error',e=>failures+=e.message);proc.on('exit',c=>console.log('Server exit: '+c));
function req(url='',options={}){return new Promise((resolve,reject)=>{const r=http.request({hostname:'127.0.0.1',port,path:options.absolute?url:prefix+url,method:options.method||'GET',headers:options.headers||{}},res=>{let chunks=[];res.on('data',x=>chunks.push(x));res.on('end',()=>resolve({status:res.statusCode,headers:res.headers,body:Buffer.concat(chunks)}))});r.on('error',reject);r.end()})}
let passed=0;function check(name,fn){fn();passed++;console.log('PASS '+name)}
(async()=>{try{
 let ready=false;for(let i=0;i<200;i++){try{await req();ready=true;break}catch(e){if(i===0)console.log('Startup: '+e.message);await new Promise(r=>setTimeout(r,100))}}assert(ready,'Server startup failed: '+failures);
 let r=await req();check('Folder listing and escaped names',()=>{assert.equal(r.status,200);assert(r.body.includes(Buffer.from('hello &amp; नमस्ते.txt')));assert(!r.body.includes(Buffer.from('secret.txt')));assert(!r.body.includes(Buffer.from('external')))});
 r=await req('?p=Nested%20folder');check('Nested browsing',()=>assert(r.body.includes(Buffer.from('child.txt'))));
 r=await req('file?p='+encodeURIComponent('hello & नमस्ते.txt')+'&download=1');check('Unicode download and attachment',()=>{assert.equal(r.body.toString(),'hello world');assert(r.headers['content-disposition'].startsWith('attachment'));assert(r.headers['content-disposition'].includes('filename*=UTF-8'))});
 r=await req('file?p=movie.mp4');check('Complete binary download',()=>assert.deepEqual(r.body,payload));
 r=await req('file?p=movie.mp4',{headers:{Range:'bytes=1000-2047'}});check('Video seeking byte range',()=>{assert.equal(r.status,206);assert.equal(r.headers['content-range'],'bytes 1000-2047/262144');assert.deepEqual(r.body,payload.subarray(1000,2048))});
 r=await req('file?p=movie.mp4',{headers:{Range:'bytes=-55'}});check('Suffix range',()=>assert.deepEqual(r.body,payload.subarray(-55)));
 r=await req('file?p=movie.mp4',{headers:{Range:'bytes=262000-'}});check('Open ended range',()=>assert.deepEqual(r.body,payload.subarray(262000)));
 for(const range of ['bytes=999999-','bytes=8-2','bytes=abc-10','bytes=0-2,5-9','bytes=-0']){r=await req('file?p=movie.mp4',{headers:{Range:range}});check('Reject invalid range '+range,()=>assert.equal(r.status,416))}
 r=await req('file?p=empty.txt');check('Empty file',()=>{assert.equal(r.status,200);assert.equal(r.body.length,0)});
 r=await req('file?p=movie.mp4',{method:'HEAD',headers:{Range:'bytes=1-5'}});check('HEAD returns full metadata with no body',()=>{assert.equal(r.status,200);assert.equal(r.headers['content-length'],String(payload.length));assert.equal(r.body.length,0)});
 r=await req('view?p=movie.mp4');check('Video player page',()=>{assert(r.body.includes(Buffer.from('<video controls playsinline')));assert.equal(r.headers['x-content-type-options'],'nosniff')});
 for(const p of ['../outside/secret.txt','..\\outside\\secret.txt','external/secret.txt','movie.mp4:secret','%2e%2e/outside/secret.txt']){r=await req('file?p='+encodeURIComponent(p));check('Folder boundary '+p,()=>assert([400,403,404].includes(r.status)))}
 r=await req('/s/wrong/',{absolute:true});check('Wrong link rejected',()=>assert.equal(r.status,404));r=await req('',{method:'POST'});check('Read only requests',()=>{assert.equal(r.status,405);assert.equal(r.headers.allow,'GET, HEAD')});
 r=await req('file?p=missing.txt');check('Missing file',()=>assert.equal(r.status,404));
 await Promise.all(Array.from({length:12},async()=>{const x=await req('file?p=movie.mp4',{headers:{Range:'bytes=0-65535'}});assert.deepEqual(x.body,payload.subarray(0,65536))}));check('Concurrent downloads',()=>{});
 console.log(passed+' checks passed.');
}finally{if(proc.exitCode===null && proc.signalCode===null){const closed=new Promise(r=>proc.once('exit',r));proc.kill();await closed;}try{await req();throw Error('Server still running')}catch(e){if(e.message==='Server still running')throw e}console.log('PASS Closing process stops sharing');}})().catch(e=>{console.error(e);process.exitCode=1});
