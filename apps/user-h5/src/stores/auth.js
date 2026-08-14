import { defineStore } from 'pinia'
import { createApiClient } from '@quanyouliao/api-client'

const storageKey = 'quanyouliao-auth'

export const useAuthStore = defineStore('auth', {
  state: () => ({ user: null, accessToken: '', refreshToken: '', hydrated: false }),
  getters: { isLoggedIn: (state) => Boolean(state.accessToken && state.user) },
  actions: {
    client() {
      return createApiClient({
        getAccessToken: () => this.accessToken,
        onUnauthorized: () => this.clear()
      })
    },
    hydrate() {
      try {
        const saved = uni.getStorageSync(storageKey)
        if (saved) Object.assign(this, JSON.parse(saved))
      } catch { /* empty storage is expected on first launch */ }
      this.hydrated = true
    },
    persist() {
      uni.setStorageSync(storageKey, JSON.stringify({ user: this.user, accessToken: this.accessToken, refreshToken: this.refreshToken }))
    },
    async devLogin(nickname = '好运用户') {
      const result = await createApiClient().auth.devLogin(nickname)
      this.user = result.user
      this.accessToken = result.accessToken
      this.refreshToken = result.refreshToken
      this.persist()
      return result
    },
    async loadMe() {
      if (!this.accessToken) return null
      this.user = await this.client().auth.me()
      this.persist()
      return this.user
    },
    async logout() {
      if (this.refreshToken) await this.client().auth.logout(this.refreshToken).catch(() => {})
      this.clear()
    },
    clear() {
      this.user = null
      this.accessToken = ''
      this.refreshToken = ''
      uni.removeStorageSync(storageKey)
    }
  }
})
