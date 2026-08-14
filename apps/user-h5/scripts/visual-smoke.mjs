import fs from 'node:fs/promises'
import path from 'node:path'
import { createRequire } from 'node:module'
import { fileURLToPath } from 'node:url'

const requireFromAdmin = createRequire(new URL('../../admin-web/package.json', import.meta.url))
const { chromium } = requireFromAdmin('playwright')
const workspaceRoot = fileURLToPath(new URL('../../../', import.meta.url))
const output = path.join(workspaceRoot, 'docs/qa/screenshots')

await fs.mkdir(output, { recursive: true })

const browser = await chromium.launch({ headless: true })
const page = await browser.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 1 })
const errors = []
page.on('pageerror', error => errors.push(error.message))

try {
  await page.goto('http://localhost:5173', { waitUntil: 'networkidle' })
  await page.locator('.login-button, .bottom-nav-item').first().waitFor({ timeout: 15_000 })

  if (await page.locator('.login-button').count()) {
    await page.locator('.login-button').click()
  }

  await page.locator('.article-card').first().waitFor({ timeout: 15_000 })
  const nav = await page.locator('.bottom-nav-item').evaluateAll(items => items.map(item => ({
    text: item.innerText,
    color: getComputedStyle(item).color,
    visible: item.getBoundingClientRect().height > 0,
    iconLoaded: item.querySelector('img')?.naturalWidth > 0,
  })))
  const mobileOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.screenshot({ path: path.join(output, 'h5-home-mobile-v2.png'), fullPage: true })

  await page.locator('.bottom-nav-item').nth(3).click()
  await page.locator('.profile-head').waitFor({ timeout: 15_000 })
  await page.screenshot({ path: path.join(output, 'h5-profile-mobile-v2.png'), fullPage: true })

  console.log(JSON.stringify({ nav, mobileOverflow, errors, url: page.url() }, null, 2))
} finally {
  await browser.close()
}
