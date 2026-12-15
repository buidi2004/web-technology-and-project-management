import {createHash} from 'node:crypto';
import {readFile} from 'node:fs/promises';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';

// Documentation/evidence can change after the clean build; executable source must match.
const isSource=name=>/^(api\/|host\/|web\/|tests\/|contracts\/|scripts\/|\.github\/|Directory\.|global\.json$|docker-compose\.yml$)/.test(name);
export function sourceFingerprint(manifest) {
 const lines=manifest.trim().split(/\r?\n/).filter(line=>isSource(line.slice(66))).sort();
 return {files:lines.length,sha256:createHash('sha256').update(lines.join('\n')+'\n').digest('hex')};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href) {
 const directory=resolve(process.argv[2]??'.');
 console.log(JSON.stringify(sourceFingerprint(await readFile(resolve(directory,'HANDOVER-MANIFEST.sha256'),'utf8'))));
}
