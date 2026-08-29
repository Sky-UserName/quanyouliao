import fs from 'node:fs/promises'
import path from 'node:path'
import { createRequire } from 'node:module'
import { fileURLToPath } from 'node:url'

const requireFromAdmin = createRequire(new URL('../../admin-web/package.json', import.meta.url))
const { chromium } = requireFromAdmin('playwright')
const workspaceRoot = fileURLToPath(new URL('../../../', import.meta.url))
const output = path.join(workspaceRoot, 'docs/qa/screenshots')
const baseUrl = process.env.H5_BASE_URL || 'http://localhost:5173'

await fs.mkdir(output, { recursive: true })

const browser = await chromium.launch({ headless: true })
const page = await browser.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 1 })
const errors = []
page.on('pageerror', error => errors.push(error.message))

try {
  await page.goto(baseUrl, { waitUntil: 'networkidle' })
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
  await page.screenshot({ path: path.join(output, 'h5-home-mobile-v4.png'), fullPage: true })

  await page.locator('.article-card').first().click()
  await page.locator('.article-hero').waitFor({ timeout: 15_000 })
  const articleLockedPanelCount = await page.locator('.lock-panel').count()
  await page.screenshot({ path: path.join(output, 'h5-article-detail-mobile-v4.png'), fullPage: true })
  let purchaseNoticeCountdown = false
  if (articleLockedPanelCount) {
    await page.locator('.lock-panel .btn').click()
    await page.locator('.notice-modal').waitFor({ timeout: 15_000 })
    await page.screenshot({ path: path.join(output, 'h5-purchase-notice-mobile-v4.png') })
    purchaseNoticeCountdown = await page.locator('.acknowledge').evaluate(el => el.disabled || el.hasAttribute('disabled'))
    await page.locator('.acknowledge').dispatchEvent('click')
    if (await page.locator('.pay-modal').count()) throw new Error('倒计时期间不应进入支付流程')
    await page.waitForTimeout(2_100)
    if (await page.locator('.acknowledge').isDisabled()) throw new Error('购买须知倒计时未结束')
    await page.locator('.acknowledge').click()
    await page.locator('.pay-modal').waitFor({ timeout: 15_000 })
    await page.locator('.pay-modal .modal-close').click()
    if (await page.locator('.pay-modal').count()) throw new Error('支付方式弹窗关闭按钮未生效')
  }

  await page.goto(`${baseUrl}/#/pages/content/index?type=album`, { waitUntil: 'networkidle' })
  await page.locator('.album-card').first().waitFor({ timeout: 15_000 })
  const albumListOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.screenshot({ path: path.join(output, 'h5-album-list-mobile-v3.png'), fullPage: true })

  await page.locator('.album-card').first().click()
  await page.locator('.album-hero').waitFor({ timeout: 15_000 })
  const albumDetailOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.screenshot({ path: path.join(output, 'h5-album-detail-mobile-v3.png'), fullPage: true })

  if (await page.locator('.purchase').count()) {
    await page.getByText('立即开通', { exact: true }).click()
    await page.locator('.modal-close').click()
    if (await page.locator('.modal-mask').count()) throw new Error('支付弹窗关闭按钮未生效')
    await page.getByText('立即开通', { exact: true }).click()
    await page.locator('.modal-mask').click({ position: { x: 3, y: 3 } })
    if (await page.locator('.modal-mask').count()) throw new Error('点击遮罩未关闭支付弹窗')
    await page.getByText('立即开通', { exact: true }).click()
    await page.getByText('微信支付', { exact: true }).click()
    await page.getByText('确认支付', { exact: true }).click()
    await page.locator('.entitlement').waitFor({ timeout: 15_000 })
    await page.waitForTimeout(1_800)
  }

  await page.locator('.article-row').first().click()
  await page.locator('.article-hero').waitFor({ timeout: 15_000 })
  const albumArticleUnlocked = await page.locator('.lock-panel').count() === 0

  await page.goto(`${baseUrl}/#/pages/orders/index`, { waitUntil: 'networkidle' })
  await page.locator('.order-card').first().waitFor({ timeout: 15_000 })
  await page.locator('.order-card').first().click()
  await page.locator('.status-card').waitFor({ timeout: 15_000 })
  const orderDetailOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.screenshot({ path: path.join(output, 'h5-order-detail-mobile-v3.png'), fullPage: true })

  await page.goto(`${baseUrl}/#/pages/wallet/transactions`, { waitUntil: 'networkidle' })
  await page.locator('.balance-card').waitFor({ timeout: 15_000 })
  const walletOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)

  await page.goto(`${baseUrl}/#/pages/promotion/records`, { waitUntil: 'networkidle' })
  await page.locator('.tabs').waitFor({ timeout: 15_000 })
  const promotionOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)

  await page.goto(`${baseUrl}/#/pages/promotion/index`, { waitUntil: 'networkidle' })
  await page.locator('.account-card').waitFor({ timeout: 15_000 })
  const promotionHomeOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.screenshot({ path: path.join(output, 'h5-promotion-mobile-v4.png'), fullPage: true })
  await page.locator('.withdraw-button').click()
  await page.locator('.withdraw-balance').waitFor({ timeout: 15_000 })
  await page.locator('.method').nth(1).click()
  const alipayAccountVisible = await page.locator('.account-label').count() > 0
  const withdrawalOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.screenshot({ path: path.join(output, 'h5-withdraw-mobile-v4.png'), fullPage: true })
  await page.goto(`${baseUrl}/#/pages/promotion/poster`, { waitUntil: 'networkidle' })
  await page.locator('.poster-card').waitFor({ timeout: 15_000 })
  const posterOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)
  await page.goto(`${baseUrl}/#/pages/promotion/team`, { waitUntil: 'networkidle' })
  await page.locator('.team-summary').waitFor({ timeout: 15_000 })
  const teamOverflow = await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)

  await page.goto(`${baseUrl}/#/pages/profile/index`, { waitUntil: 'networkidle' })
  await page.locator('.profile-head').waitFor({ timeout: 15_000 })
  await page.screenshot({ path: path.join(output, 'h5-profile-mobile-v4.png'), fullPage: true })

  console.log(JSON.stringify({
    nav,
    overflow: { home: mobileOverflow, albumList: albumListOverflow, albumDetail: albumDetailOverflow, orderDetail: orderDetailOverflow, wallet: walletOverflow, promotion: promotionOverflow, promotionHome: promotionHomeOverflow, withdrawal: withdrawalOverflow, poster: posterOverflow, team: teamOverflow },
    alipayAccountVisible,
    purchaseNoticeCountdown,
    articleLockedPanelCount,
    albumArticleUnlocked,
    errors,
    url: page.url(),
  }, null, 2))
} finally {
  await browser.close()
}
