export function money(value) { return `¥${Number(value || 0).toFixed(2)}` }
export function dateText(value) { return value ? new Date(value).toLocaleDateString('zh-CN', { month: '2-digit', day: '2-digit' }) : '-' }
export function go(path) { uni.navigateTo({ url: path }) }
export function requireLogin() {
  const token = uni.getStorageSync('quanyouliao-auth')
  if (!token) { uni.navigateTo({ url: '/pages/auth/login' }); return false }
  return true
}
