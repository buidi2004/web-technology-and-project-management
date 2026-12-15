import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: '.', testMatch: 'flow.spec.ts', timeout: 60000, workers: 1,
  outputDir: '../node_modules/.tv4-results',
  use: { baseURL: 'http://127.0.0.1:5185', browserName: 'chromium' },
  webServer: [
    {
      command: 'dotnet run --no-restore --project ../../backend/dev/TV4 -c Release --no-launch-profile -- --urls=http://127.0.0.1:5085',
      env: { ASPNETCORE_ENVIRONMENT: 'Development', TV4_DB: 'test', TV4_RESET_TEST: 'true' },
      url: 'http://127.0.0.1:5085/openapi/v1.json', timeout: 120000,
    },
    {
      command: 'npm run dev:tv4 -- --port 5185', cwd: '..', env: { TV4_E2E: '1' },
      url: 'http://127.0.0.1:5185',
    },
  ],
})
