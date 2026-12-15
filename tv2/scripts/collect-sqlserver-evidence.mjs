import {readFile,writeFile,readdir,copyFile} from 'node:fs/promises';
import {resolve,relative} from 'node:path';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';

const root=resolve(import.meta.dirname,'..');const read=path=>readFile(resolve(root,path),'utf8');
const directory=resolve(root,'docs/evidence/sqlserver');const trx=await read('docs/evidence/sqlserver/m2-api.trx');
assert.ok(/<Counters[^>]*failed="0"/.test(trx),'Collect only a passing SQL Server run');
async function files(path){const entries=await readdir(path,{withFileTypes:true});return(await Promise.all(entries.map(entry=>entry.isDirectory()?files(resolve(path,entry.name)):resolve(path,entry.name)))).flat();}
const all=await files(directory);
const links=[...trx.matchAll(/<A\s+href="([^"]*coverage\.cobertura\.xml)"/g)].map(match=>decodeURIComponent(match[1]).replaceAll('\\','/'));
const source=all.find(path=>links.some(link=>path.replaceAll('\\','/').endsWith('/'+link)));
assert.ok(source,'Coverage attachment referenced by the current TRX is missing');
const xml=await readFile(source,'utf8');const tag=xml.match(/<coverage\s+[^>]+/)[0];
const attr=name=>Number(tag.match(new RegExp(name+'="([^"]+)"'))?.[1]);
const coverage={checkedAt:new Date().toISOString(),sourceRun:'sqlserver/m2-api.trx',attachment:relative(resolve(root,'docs/evidence'),source).replaceAll('\\','/'),scope:'Students.dll (M2 library); async state machines included; test/DevHost assemblies excluded',lineRate:attr('line-rate'),branchRate:attr('branch-rate'),linesCovered:attr('lines-covered'),linesValid:attr('lines-valid'),branchesCovered:attr('branches-covered'),branchesValid:attr('branches-valid')};
assert.ok(coverage.linesValid>0&&coverage.branchesValid>0,'Coverage counters missing');
await copyFile(source,resolve(directory,'coverage.cobertura.xml'));
await writeFile(resolve(root,'docs/evidence/coverage.json'),JSON.stringify(coverage,null,2)+'\n');

const nuget=JSON.parse(await read('docs/evidence/nuget-audit.json'));
assert.ok(!(nuget.problems??[]).length,'NuGet audit did not complete cleanly; do not count missing assets/network errors as zero findings');
let advisories=0;function visit(value){if(!value||typeof value!=='object')return;for(const [key,child]of Object.entries(value)){if(key==='vulnerabilities'&&Array.isArray(child))advisories+=child.length;else visit(child);}}visit(nuget);
assert.ok(nuget.projects?.length,'NuGet audit has no project data');assert.equal(advisories,0,'NuGet has advisory findings');
const auditLog=await read('docs/evidence/nuget-sqlserver-audit.log');assert.ok(!/error NU|warning NU190[0-4]/i.test(auditLog),'Restore audit has warnings');
const audit={checkedAt:new Date().toISOString(),result:'PASS',advisories,includeTransitive:true,mode:'NuGet audit all dependencies; warnings-as-errors',sdk:'10.0.405',runtime:'10.0.16',provider:'Microsoft.EntityFrameworkCore.SqlServer 10.0.16',pkcsOverride:'10.0.16'};
await writeFile(resolve(root,'docs/evidence/nuget-audit-summary.json'),JSON.stringify(audit,null,2)+'\n');

const words=['BTL_THUC_TAP_BASELINE_3_1_FINAL.docx','Phan_cong_va_ban_giao.docx'];const current=[];
for(const name of words){const bytes=await readFile(resolve(root,name));current.push({file:name,sha256:createHash('sha256').update(bytes).digest('hex')});}
const original=await read('.local/original-word-hashes.json').then(JSON.parse).catch(async()=>{
 const saved=JSON.parse(await read('docs/evidence/original-word-integrity.json'));
 return saved.files.map(word=>({Path:'/'+word.file,Hash:word.sha256}));
});
for(const word of current){const before=original.find(item=>item.Path.replaceAll('\\','/').endsWith('/'+word.file));assert.equal(word.sha256,before?.Hash.toLowerCase(),word.file+' changed');}
await writeFile(resolve(root,'docs/evidence/original-word-integrity.json'),JSON.stringify({checkedAt:new Date().toISOString(),result:'PASS',files:current},null,2)+'\n');
console.log(JSON.stringify({coverage,audit,originalWordFiles:'UNCHANGED'}));
