// End-to-end check of the apps through the host: sign in, change data, read data.
// Usage: node e2e.js <base domain, with the port if any> [storefront-only]
//   development:  node e2e.js dev.localhost:<port of the cloud host>
//   cloud stack:  node e2e.js cloud.localhost
const { chromium } = require('playwright');
const domain = process.argv[2];
const storefrontOnly = process.argv[3] === 'storefront-only';
const base = (app) => `https://${app}.${domain}`;
const shot = (page, name) => page.screenshot({ path: `${__dirname}/${name}.png`, fullPage: true });
const log = (...a) => console.log(...a);

async function signIn(page, url, user) {
  await page.goto(url, { waitUntil: 'domcontentloaded' });
  await page.getByTestId('sign-in').click({ timeout: 60000 });
  await page.waitForSelector('#username', { timeout: 30000 });
  await page.fill('#username', user);
  await page.fill('#password', user);
  await page.click('#kc-login');
  await page.getByTestId('user-name').waitFor({ timeout: 60000 });
  return (await page.getByTestId('user-name').textContent()).trim();
}

(async () => {
  const browser = await chromium.launch({ args: ['--no-proxy-server'] });
  const errors = [];
  const sku = `E2E-${Date.now() % 1000000}`;
  let failed = false;
  const step = async (name, fn) => { try { const r = await fn(); log(`PASS ${name}${r ? ' -> ' + r : ''}`); } catch (e) { failed = true; log(`FAIL ${name}: ${String(e.message).split('\n')[0]}`); } };

  if (storefrontOnly) {
    // The self-hosted stack ships the Storefront only. It orders a product from the demo data.
    const context = await browser.newContext({ ignoreHTTPSErrors: true, viewport: { width: 1280, height: 900 } });
    const page = await context.newPage();
    page.on('pageerror', (e) => errors.push('storefront pageerror: ' + e.message));
    await step('storefront: sign in as carol', async () => signIn(page, base('storefront'), 'carol'));
    await step('storefront: read products', async () => {
      await page.getByTestId('product-row').first().waitFor({ timeout: 30000 });
      return `${await page.getByTestId('product-row').count()} products`;
    });
    await step('storefront: place an order', async () => {
      await page.getByTestId('product-row').first().getByTestId('quantity-input').fill('1');
      await page.getByTestId('place-order').click();
      await page.getByTestId('order-placed').waitFor({ timeout: 20000 });
      return 'order placed';
    });
    await step('storefront: my orders shows the order confirmed', async () => {
      await page.getByTestId('nav-orders').click();
      await page.locator('[data-testid="order-row"][data-status="Confirmed"]').first().waitFor({ timeout: 30000 });
      return `${await page.getByTestId('order-row').count()} orders`;
    });
    await step('storefront: change the display name and read it back', async () => {
      await page.getByTestId('nav-profile').click();
      const name = `Carol ${sku}`;
      await page.getByTestId('display-name-input').fill(name);
      await page.getByTestId('save-profile').click();
      await page.waitForFunction((n) => document.querySelector('[data-testid="user-name"]')?.textContent.includes(n), name, { timeout: 20000 });
      return name;
    });
    await step('storefront: sign out', async () => {
      await page.getByTestId('sign-out').click();
      await page.getByTestId('sign-in').waitFor({ timeout: 30000 });
      return 'signed out';
    });
    log(errors.length ? 'PAGE ERRORS:\n' + errors.join('\n') : 'no page errors');
    await browser.close();
    process.exit(failed ? 1 : 0);
  }

  // ---------- Backoffice (Blazor), as ada ----------
  const bo = await browser.newContext({ ignoreHTTPSErrors: true, viewport: { width: 1280, height: 900 } });
  const b = await bo.newPage();
  b.on('pageerror', (e) => errors.push('backoffice pageerror: ' + e.message));
  await step('backoffice: sign in as ada', async () => signIn(b, base('backoffice'), 'ada'));
  await step('backoffice: read products', async () => {
    await b.getByTestId('product-row').first().waitFor({ timeout: 30000 });
    return `${await b.getByTestId('product-row').count()} products`;
  });
  await step('backoffice: create a product', async () => {
    await b.getByTestId('new-product-sku').fill(sku);
    await b.getByTestId('new-product-name').fill(`E2E tea ${sku}`);
    await b.getByTestId('new-product-price').fill('7.25');
    await b.getByTestId('create-product').click();
    await b.getByTestId('product-created').waitFor({ timeout: 20000 });
    await b.locator(`[data-testid="product-row"][data-sku="${sku}"]`).waitFor({ timeout: 20000 });
    return sku;
  });
  await step('backoffice: receive stock and read it back', async () => {
    await b.locator(`[data-testid="receive-stock-quantity"][data-sku="${sku}"]`).fill('5');
    await b.locator(`[data-testid="receive-stock"][data-sku="${sku}"]`).click();
    await b.waitForFunction((s) => document.querySelector(`[data-testid="product-on-hand"][data-sku="${s}"]`)?.textContent.trim() === '5', sku, { timeout: 20000 });
    return 'on hand 5';
  });
  await step('backoffice: server validation error is shown', async () => {
    await b.getByTestId('new-product-sku').fill(`${sku}-GBP`);
    await b.getByTestId('new-product-name').fill('Wrong currency');
    await b.getByTestId('new-product-price').fill('1');
    await b.getByTestId('new-product-currency').fill('GBP');
    await b.getByTestId('create-product').click();
    await b.getByTestId('form-error').first().waitFor({ timeout: 20000 });
    return (await b.getByTestId('form-error').first().textContent()).trim().replace(/\s+/g, ' ').slice(0, 90);
  });
  await shot(b, 'backoffice-products');

  // ---------- Storefront (React), as carol ----------
  const sf = await browser.newContext({ ignoreHTTPSErrors: true, viewport: { width: 1280, height: 900 } });
  const s = await sf.newPage();
  s.on('pageerror', (e) => errors.push('storefront pageerror: ' + e.message));
  await step('storefront: sign in as carol', async () => signIn(s, base('storefront'), 'carol'));
  await step('storefront: read products, including the new one', async () => {
    await s.locator(`[data-testid="product-row"][data-product-name="E2E tea ${sku}"]`).waitFor({ timeout: 30000 });
    return `${await s.getByTestId('product-row').count()} products`;
  });
  await step('storefront: place an order', async () => {
    const row = s.locator(`[data-testid="product-row"][data-product-name="E2E tea ${sku}"]`);
    await row.getByTestId('quantity-input').fill('2');
    await s.getByTestId('place-order').click();
    await s.getByTestId('order-placed').waitFor({ timeout: 20000 });
    return 'order placed';
  });
  await step('storefront: my orders shows the order confirmed', async () => {
    await s.getByTestId('nav-orders').click();
    await s.locator('[data-testid="order-row"][data-status="Confirmed"]').first().waitFor({ timeout: 30000 });
    return `${await s.getByTestId('order-row').count()} orders`;
  });
  await shot(s, 'storefront-orders');
  await step('storefront: change the display name and read it back', async () => {
    await s.getByTestId('nav-profile').click();
    const name = `Carol ${sku}`;
    await s.getByTestId('display-name-input').fill(name);
    await s.getByTestId('save-profile').click();
    await s.getByTestId('profile-saved').waitFor({ timeout: 20000 });
    await s.waitForFunction((n) => document.querySelector('[data-testid="user-name"]')?.textContent.includes(n), name, { timeout: 20000 });
    return name;
  });
  await shot(s, 'storefront-profile');

  // ---------- Backoffice again: the order from the storefront ----------
  await step('backoffice: read the order and ship it', async () => {
    await b.getByTestId('nav-orders').click();
    await b.locator('[data-testid="order-details-link"][data-status="Confirmed"]').first().click({ timeout: 30000 });
    await b.getByTestId('order-status').waitFor({ timeout: 20000 });
    const customer = (await b.getByTestId('order-customer').textContent()).trim();
    await b.getByTestId('ship-order').click();
    await b.waitForFunction(() => document.querySelector('[data-testid="order-status"]')?.textContent.includes('Shipped'), null, { timeout: 20000 });
    return `customer "${customer}", status Shipped`;
  });
  await shot(b, 'backoffice-order');
  await step('backoffice: read users and roles', async () => {
    await b.getByTestId('nav-users').click();
    await b.getByTestId('user-row').first().waitFor({ timeout: 20000 });
    await b.getByTestId('role-row').first().waitFor({ timeout: 20000 });
    return `${await b.getByTestId('user-row').count()} users, ${await b.getByTestId('role-row').count()} roles`;
  });
  await shot(b, 'backoffice-users');
  await step('storefront: sign out', async () => {
    await s.getByTestId('sign-out').click();
    await s.getByTestId('sign-in').waitFor({ timeout: 30000 });
    return 'signed out';
  });

  log(errors.length ? 'PAGE ERRORS:\n' + errors.join('\n') : 'no page errors');
  await browser.close();
  process.exit(failed ? 1 : 0);
})();
