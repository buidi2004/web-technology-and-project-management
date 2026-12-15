import {defineConfig} from '@playwright/test';
export default defineConfig({
 testDir:'../tests/e2e',fullyParallel:false,workers:1,timeout:30000,
 reporter:[['list'],['json',{outputFile:'../docs/evidence/playwright.json'}]],
 use:{baseURL:'http://127.0.0.1:5173',headless:true,channel:process.env.PW_CHANNEL||'msedge',screenshot:'only-on-failure',trace:'retain-on-failure'},
 projects:[{name:'ui-1366',testMatch:'ui.spec.ts',use:{viewport:{width:1366,height:1000}}},{name:'ui-768',testMatch:'ui.spec.ts',use:{viewport:{width:768,height:1024}}},{name:'ui-360',testMatch:'ui.spec.ts',use:{viewport:{width:360,height:800}}},{name:'live-m2',testMatch:'live.spec.ts',use:{viewport:{width:1366,height:1000}}}]
});
