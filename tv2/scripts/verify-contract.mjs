import Ajv2020 from '../web/node_modules/ajv/dist/2020.js';
import addFormats from '../web/node_modules/ajv-formats/dist/index.js';
import assert from 'node:assert/strict';
import {readFile,writeFile} from 'node:fs/promises';
import {resolve} from 'node:path';
const root=resolve(import.meta.dirname,'..');
const read=async p=>JSON.parse(await readFile(resolve(root,p),'utf8'));
const api=await read('contracts/v1/openapi.m2.json');assert.equal(api.openapi,'3.1.0');
const operations=[];for(const [path,item] of Object.entries(api.paths))for(const [method,op] of Object.entries(item)){if(!['get','put','post','delete','patch'].includes(method))continue;assert.ok(op.operationId);assert.ok(op.responses);assert.ok(!operations.includes(op.operationId));operations.push(op.operationId);for(const code of ['400','401','403','404','409','500'])assert.ok(op.responses[code],`${method} ${path}: missing ${code}`);}
const visit=x=>{if(!x||typeof x!=='object')return;if(x.$ref){assert.ok(x.$ref.startsWith('#/'));let target=api;for(const key of x.$ref.slice(2).split('/'))target=target?.[key];assert.ok(target,`Unresolved ${x.$ref}`);}Object.values(x).forEach(visit);};visit(api);
const ajv=new Ajv2020({allErrors:true,strict:false});addFormats(ajv);ajv.addSchema({$id:'urn:internhub:m2',components:api.components});
const checks=[['student-profile.json','ProfileDto'],['student-profile-input.json','StudentProfileInput'],['cv-ref.json','CvRef'],['owner-cv.json','OwnerCvDto'],['cv-metadata-input.json','CvMetadataInput'],['cv-usage.json','CvUsageDto'],['version-conflict.json','ErrorDto']];
for(const [file,type] of checks){const check=ajv.compile({$ref:`urn:internhub:m2#/components/schemas/${type}`});assert.ok(check(await read(`contracts/v1/fixtures/${file}`)),`${file}: ${JSON.stringify(check.errors)}`);}
const catalogs={};for(const name of ['majors','skills','provinces']){const rows=await read(`contracts/catalogs/${name}.json`);assert.ok(rows.length);assert.equal(new Set(rows.map(x=>x.code)).size,rows.length);assert.ok(rows.every(x=>/^[A-Z0-9_]+$/.test(x.code)&&x.label));catalogs[name]=rows;}
const p=await read('contracts/v1/fixtures/student-profile.json');assert.ok(catalogs.majors.some(x=>x.code===p.majorCode));assert.ok(p.skillCodes.every(c=>catalogs.skills.some(x=>x.code===c)));assert.ok(p.preferredProvinceCodes.every(c=>catalogs.provinces.some(x=>x.code===c)));
const cities=await read('contracts/catalogs/cities.json');assert.equal(catalogs.provinces.length,34);assert.equal(new Set(cities.map(x=>x.code)).size,cities.length);assert.ok(cities.every(x=>catalogs.provinces.some(p=>p.code===x.provinceCode)));assert.ok(catalogs.provinces.every(p=>cities.some(c=>c.provinceCode===p.code)));
assert.ok(p.preferredLocations.every(location=>location.cityCodes.every(code=>cities.some(city=>city.code===code&&city.provinceCode===location.provinceCode))));
assert.ok(api.paths['/students/me/cvs/{id}/restore'].post);assert.ok(api.paths['/students/me/cvs/{id}/metadata'].put);assert.ok(!api.components.schemas.CvRef.properties.privateNote);assert.ok(!api.components.schemas.CvRef.properties.displayName);
const report={checkedAt:new Date().toISOString(),result:'PASS',operations:operations.length,fixtures:checks.length,catalogs:4,provinces:34,cities:cities.length,scope:'OpenAPI internal references/response structure + JSON Schema validation of fixtures + catalog/parent integrity (not full OAS meta-schema lint)'};
await writeFile(resolve(root,'docs/evidence/contracts.json'),JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify(report));
