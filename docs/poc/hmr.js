// Vite hot reload through the host: edit a source file and see the page change without a reload.
const { chromium } = require('playwright');
const fs = require('fs');
const [port, file, from, to] = process.argv.slice(2);
(async () => {
  const browser = await chromium.launch({ args: ['--no-proxy-server'] });
  const page = await (await browser.newContext({ ignoreHTTPSErrors: true })).newPage();
  const sockets = [];
  page.on('websocket', (ws) => sockets.push(ws.url()));
  await page.goto(`https://storefront.dev.localhost:${port}/`, { waitUntil: 'networkidle' });
  await page.getByTestId('sign-in').waitFor({ timeout: 30000 });
  await page.evaluate(() => { window.__marker = 'not reloaded'; });
  const original = fs.readFileSync(file, 'utf8');
  fs.writeFileSync(file, original.replace(from, to));
  try {
    await page.getByText(to).first().waitFor({ timeout: 15000 });
    console.log('HMR: page shows the edit; marker =', await page.evaluate(() => window.__marker));
  } catch (e) {
    console.log('HMR FAILED:', e.message.split('\n')[0]);
  } finally {
    fs.writeFileSync(file, original);
  }
  console.log('websockets:', sockets.join(' '));
  await browser.close();
})();
