import { chromium } from 'playwright';
import fs from 'node:fs/promises';
import path from 'node:path';

const output = path.resolve(process.cwd(), '../../output/qa');
await fs.mkdir(output, { recursive: true });
const browser = await chromium.launch({ headless: true });
const results = [];

async function checkH5() {
  const context = await browser.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 1 });
  const page = await context.newPage();
  const errors = [];
  page.on('pageerror', (error) => errors.push(error.message));
  page.on('response', (response) => { if (response.url().includes('/users')) console.log('ADMIN API', response.status(), response.url()); });
  page.on('response', (response) => { if (response.url().includes('/content/')) console.log('H5 API', response.status(), response.url()); });
  await page.goto('http://localhost:5173', { waitUntil: 'networkidle' });
  await page.screenshot({ path: path.join(output, 'h5-login-mobile.png'), fullPage: true });
  await page.getByText('微信登录', { exact: true }).click();
  await page.getByText('热门预测').waitFor({ timeout: 15_000 });
  await page.locator('.article-card').first().waitFor({ timeout: 15_000 });
  console.log('H5 cards', await page.locator('.article-card').count(), 'loading', await page.getByText('正在加载精选内容...').count(), 'empty', await page.getByText('暂时没有匹配内容').count());
  await page.screenshot({ path: path.join(output, 'h5-home-mobile.png'), fullPage: true });
  const mobileOverflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.reload({ waitUntil: 'networkidle' });
  await page.screenshot({ path: path.join(output, 'h5-home-desktop.png'), fullPage: true });
  const desktopOverflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
  results.push({ target: 'h5', errors, mobileOverflow, desktopOverflow, title: await page.title() });
  await context.close();
}

async function checkAdmin() {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  const page = await context.newPage();
  const errors = [];
  page.on('pageerror', (error) => errors.push(error.message));
  page.on('response', (response) => { if (response.url().includes('/users')) console.log('ADMIN API', response.status(), response.url()); });
  await page.goto('http://localhost:5666', { waitUntil: 'networkidle' });
  await page.screenshot({ path: path.join(output, 'admin-login.png'), fullPage: true });
  const inputInfo = await page.locator('input').evaluateAll((inputs) => inputs.map((input) => ({ type: input.type, value: input.value, placeholder: input.placeholder })));
  const usernameIndex = inputInfo.findIndex((input) => input.type === 'text' && input.value === 'vben');
  const passwordIndex = inputInfo.findIndex((input) => input.type === 'password');
  await page.locator('input').nth(usernameIndex).fill('admin');
  await page.locator('input').nth(passwordIndex).fill('Admin@123');
  const slider = page.getByText('请按住滑块拖动').locator('..');
  const box = await slider.boundingBox();
  if (box) {
    await page.mouse.move(box.x + 20, box.y + box.height / 2);
    await page.mouse.down();
    await page.mouse.move(box.x + box.width - 20, box.y + box.height / 2, { steps: 12 });
    await page.mouse.up();
  }
  await page.getByText('登录', { exact: true }).last().click();
  await page.waitForURL(/dashboard\/overview/, { timeout: 15_000 });
  await page.getByText('运营总览').first().waitFor();
  await page.screenshot({ path: path.join(output, 'admin-dashboard.png'), fullPage: true });
  const businessMenu = page.getByText('全有料业务', { exact: true });
  if (await businessMenu.isVisible()) await businessMenu.click();
  await page.getByText('用户管理', { exact: true }).click();
  await page.waitForURL(/quanyouliao\/users/);
  await page.getByText('管理全有料用户数据').waitFor({ timeout: 15_000 });
  await page.screenshot({ path: path.join(output, 'admin-users.png'), fullPage: true });
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
  results.push({ target: 'admin', errors, overflow, title: await page.title(), url: page.url() });
  await context.close();
}

try {
  await checkH5();
  await checkAdmin();
  console.log(JSON.stringify(results, null, 2));
} finally {
  await browser.close();
}
