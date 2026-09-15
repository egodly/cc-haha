import { defineStore } from 'pinia'
import { auth, setToken, getToken } from '../api/client'

export const useUserStore = defineStore('user', {
  state: () => ({ user: null, token: getToken() }),
  getters: {
    isLoggedIn: (s) => !!s.token,
    isAdmin: (s) => s.user?.role === 2,
    isHandler: (s) => s.user?.role === 1 || s.user?.role === 2,
    isPlatformAdmin: (s) => !!s.user?.isPlatformAdmin,
  },
  actions: {
    async loginWithPassword(tenantCode, account, password) {
      const res = await auth.login(tenantCode, account, password)
      setToken(res.accessToken)
      this.token = res.accessToken
      this.user = res.user
    },
    async loginWithToken(accessToken, user) {
      setToken(accessToken)
      this.token = accessToken
      this.user = user
    },
    async fetchMe() {
      if (!this.token) return
      this.user = await auth.me()
    },
    async logout() {
      try { await auth.logout() } catch { /* ignore */ }
      setToken('')
      this.token = ''
      this.user = null
    },
  },
})
