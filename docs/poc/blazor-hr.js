// Blazor hot reload through the host: edit a .razor file under `dotnet watch` and see the page change without a reload.
const { chromium } = require('playwright');
const fs = require('fs');
const [url, file, from, to] = process.argv.slice(2);
(async () => {
  const browser = await chromium.launch({ args: ['--no-proxy-server'] });
  const page = await (await browser.newContext({ ignoreHTTPSErrors: true })).newPage();
  const sockets = []; const consoleLines = [];
  page.on('websocket', (ws) => sockets.push(ws.url()));
  page.on('console', (m) => { if (/hot|reload|refresh|watch/i.test(m.text())) consoleLines.push(m.text().slice(0, 160)); });
  await page.goto(url, { waitUntil: 'domcontentloaded' });
  await page.getByTestId('sign-in').waitFor({ timeout: 90000 });
  await page.waitForTimeout(3000);
  await page.evaluate(() => { window.__marker = 'not reloaded'; });
  const original = fs.readFileSync(file, 'utf8');
  fs.writeFileSync(file, original.replace(from, to));
  try {
    await page.getByText(to).first().waitFor({ timeout: 60000 });
    console.log('HOT RELOAD: page shows the edit; marker =', await page.evaluate(() => window.__marker ?? 'page was reloaded'));
  } catch (e) {
    console.log('HOT RELOAD FAILED:', e.message.split('\n')[0]);
  } finally {
    fs.writeFileSync(file, original);
  }
  console.log('websockets:', sockets.join(' ') || 'none');
  console.log('console:', consoleLines.slice(0, 8).join(' | ') || 'none');
  await browser.close();
})();
