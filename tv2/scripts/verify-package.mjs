import {readFile} from 'node:fs/promises';
import {inflateRawSync} from 'node:zlib';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
import {resolve} from 'node:path';
import {sourceFingerprint} from './source-fingerprint.mjs';
const file=resolve(import.meta.dirname,'../delivery/TV2-M2-handover.zip');const bytes=await readFile(file);const entries=new Map();
// Read central directory so ZIPs with streaming data descriptors are handled correctly.
let end=bytes.length-22;while(end>=Math.max(0,bytes.length-65557)&&bytes.readUInt32LE(end)!==0x06054b50)end--;assert.ok(end>=0,'ZIP end not found');
const count=bytes.readUInt16LE(end+10);let cursor=bytes.readUInt32LE(end+16);
for(let i=0;i<count;i++){assert.equal(bytes.readUInt32LE(cursor),0x02014b50);const method=bytes.readUInt16LE(cursor+10),size=bytes.readUInt32LE(cursor+20),nameLen=bytes.readUInt16LE(cursor+28),extra=bytes.readUInt16LE(cursor+30),comment=bytes.readUInt16LE(cursor+32),local=bytes.readUInt32LE(cursor+42);const name=bytes.subarray(cursor+46,cursor+46+nameLen).toString('utf8');const dataStart=local+30+bytes.readUInt16LE(local+26)+bytes.readUInt16LE(local+28);const data=bytes.subarray(dataStart,dataStart+size);entries.set(name,method===8?inflateRawSync(data):data);cursor+=46+nameLen+extra+comment;}
for(const name of entries.keys()){assert.ok(!/(^|\/)(node_modules|bin|obj|\.local|\.git|dist|test-results)\//.test(name),name);assert.ok(!/(^|\/)\.env$/.test(name),name);assert.ok(!name.endsWith('docker-compose.override.yml'));}
const manifest=entries.get('HANDOVER-MANIFEST.sha256');assert.ok(manifest);for(const line of manifest.toString().trim().split('\n')){const hash=line.slice(0,64),name=line.slice(66).trimEnd();assert.ok(entries.has(name),name);assert.equal(createHash('sha256').update(entries.get(name)).digest('hex'),hash,name);}
for(const path of ['README.md','docs/HANDOVER.md','docs/TEST-REPORT.md','api/Students.csproj','web/package-lock.json','contracts/v1/openapi.m2.json'])assert.ok(entries.has(path),path);
const fresh=JSON.parse(entries.get('docs/evidence/fresh-package.json').toString());
if(fresh.ApplicationSourceFingerprint){assert.deepEqual(sourceFingerprint(manifest.toString()),fresh.ApplicationSourceFingerprint,'Application source differs from the clean package build');}
if(entries.has('docs/evidence/original-word-integrity.json')){const integrity=JSON.parse(entries.get('docs/evidence/original-word-integrity.json').toString());for(const word of integrity.files){assert.ok(entries.has(word.file),word.file);assert.equal(createHash('sha256').update(entries.get(word.file)).digest('hex'),word.sha256,word.file+' changed');}}
console.log(`PASS: ${entries.size-1} source files, all SHA-256 hashes match; no .env or generated dependency directories.`);
