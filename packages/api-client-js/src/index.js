const defaultBaseUrl = import.meta.env?.VITE_API_BASE_URL || 'http://localhost:5080/api/v1'

export function createApiClient(options = {}) {
  const baseUrl = options.baseUrl || defaultBaseUrl
  const getAccessToken = options.getAccessToken || (() => '')
  const getRefreshToken = options.getRefreshToken || (() => '')
  const onTokensRefreshed = options.onTokensRefreshed || (() => {})
  const onUnauthorized = options.onUnauthorized || (() => {})
  let refreshPromise = null

  async function refreshSession() {
    const refreshToken = getRefreshToken()
    if (!refreshToken) return null
    if (!refreshPromise) {
      refreshPromise = fetch(`${baseUrl}/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken })
      }).then(async response => {
        if (!response.ok) throw new Error('登录状态已失效')
        return response.json()
      }).finally(() => { refreshPromise = null })
    }
    return refreshPromise
  }

  async function request(path, init = {}, retried = false) {
    const headers = new Headers(init.headers || {})
    const token = getAccessToken()
    if (token) headers.set('Authorization', `Bearer ${token}`)
    if (init.body && !(init.body instanceof FormData)) headers.set('Content-Type', 'application/json')

    let response
    try {
      response = await fetch(`${baseUrl}${path}`, { ...init, headers })
    } catch (error) {
      const method = (init.method || 'GET').toUpperCase()
      if (method !== 'GET' || retried) throw error
      await new Promise(resolve => setTimeout(resolve, 500))
      response = await fetch(`${baseUrl}${path}`, { ...init, headers })
    }
    if (response.status === 401) {
      if (!retried && path !== '/auth/refresh') {
        try {
          const tokens = await refreshSession()
          if (tokens) {
            onTokensRefreshed(tokens)
            return request(path, init, true)
          }
        } catch { /* the shared unauthorized handler clears the local session */ }
      }
      onUnauthorized()
      throw new Error('登录状态已失效')
    }
    if (response.status === 204) return null

    const contentType = response.headers.get('content-type') || ''
    const payload = contentType.includes('application/json') ? await response.json() : await response.text()
    if (!response.ok) {
      const message = payload?.detail || payload?.message || '请求失败，请稍后重试'
      const error = new Error(message)
      error.status = response.status
      error.payload = payload
      throw error
    }
    return payload
  }

  async function upload(path, filePath) {
    const token = getAccessToken()
    if (typeof uni !== 'undefined' && typeof uni.uploadFile === 'function') {
      return await new Promise((resolve, reject) => {
        uni.uploadFile({
          url: `${baseUrl}${path}`,
          filePath,
          name: 'file',
          header: token ? { Authorization: `Bearer ${token}` } : {},
          success: result => {
            try {
              const payload = JSON.parse(result.data)
              if (result.statusCode >= 200 && result.statusCode < 300) resolve(payload)
              else reject(new Error(payload?.message || '上传失败'))
            } catch { reject(new Error('上传响应格式不正确')) }
          },
          fail: error => reject(new Error(error?.errMsg || '上传失败'))
        })
      })
    }
    const form = new FormData()
    const blob = await (await fetch(filePath)).blob()
    form.append('file', blob, 'qr-code.png')
    return request(path, { method: 'POST', body: form })
  }

  function queryString(params) {
    const entries = Object.entries(params).filter(([, value]) => value !== undefined && value !== null && value !== '')
    return new URLSearchParams(entries).toString()
  }

  return {
    auth: {
      devLogin: (nickname, referralCode) => request('/auth/dev-login', { method: 'POST', body: JSON.stringify({ nickname, referralCode }) }),
      refresh: (refreshToken) => request('/auth/refresh', { method: 'POST', body: JSON.stringify({ refreshToken }) }),
      logout: (refreshToken) => request('/auth/logout', { method: 'POST', body: JSON.stringify({ refreshToken }) }),
      me: () => request('/me')
    },
    content: {
      categories: () => request('/content/categories'),
      articles: (params = {}) => request(`/content/articles?${queryString(params)}`),
      article: (id) => request(`/content/articles/${id}`),
      albums: () => request('/content/albums'),
      album: (id) => request(`/content/albums/${id}`),
      purchased: () => request('/content/purchased')
    },
    commerce: {
      createOrder: (data) => request('/orders', { method: 'POST', body: JSON.stringify(data) }),
      orders: () => request('/orders'),
      order: (orderNo) => request(`/orders/${orderNo}`),
      pay: (orderNo, paymentMethod) => request(`/orders/${orderNo}/pay`, {
        method: 'POST',
        body: JSON.stringify({ paymentMethod })
      })
    },
    wallet: {
      summary: () => request('/wallet'),
      transactions: () => request('/wallet/transactions'),
      topup: (data) => request('/wallet/topups', { method: 'POST', body: JSON.stringify(data) })
    },
    promotion: {
      overview: () => request('/promotion/overview'),
      invites: () => request('/promotion/invites'),
      commissions: () => request('/promotion/commissions'),
      withdrawals: () => request('/promotion/withdrawals'),
      withdrawalProfile: () => request('/promotion/withdrawal-profile'),
      uploadQrCode: (filePath) => upload('/promotion/uploads/qr-code', filePath),
      createWithdrawal: (data) => request('/promotion/withdrawals', { method: 'POST', body: JSON.stringify(data) })
    },
    operations: {
      home: () => request('/operations/home'),
      faqs: () => request('/operations/faqs'),
      customerService: () => request('/operations/customer-service')
    },
    payments: {
      devComplete: (orderNo) => request(`/payments/dev/complete/${orderNo}`)
    }
  }
}
