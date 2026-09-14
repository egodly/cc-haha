import axios from 'axios'

const TOKEN_KEY = 'portal_token'

export function getToken() {
  return localStorage.getItem(TOKEN_KEY) || ''
}
export function setToken(t) {
  if (t) localStorage.setItem(TOKEN_KEY, t)
  else localStorage.removeItem(TOKEN_KEY)
}

const http = axios.create({ baseURL: '/api', timeout: 15000 })

http.interceptors.request.use((config) => {
  const token = getToken()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

http.interceptors.response.use(
  (res) => res.data,
  (err) => {
    if (err.response?.status === 401) {
      setToken('')
      if (location.hash !== '#/login') location.hash = '#/login'
    }
    return Promise.reject(err.response?.data || err)
  },
)

// ---- 鉴权 ----
export const auth = {
  login: (tenantCode, account, password) => http.post('/auth/login', { tenantCode, account, password, channel: 1 }),
  me: () => http.get('/auth/me'),
  logout: () => http.post('/auth/logout'),
  // 扫码登录
  createQr: () => http.post('/auth/qr', { channel: 1 }),
  qrStatus: (token) => http.get(`/auth/qr/${token}`),
  qrExchange: (token) => http.post(`/auth/qr/${token}/exchange`),
}

// ---- 工单 ----
export const tickets = {
  list: (params) => http.get('/tickets', { params }),
  detail: (id) => http.get(`/tickets/${id}`),
  create: (body) => http.post('/tickets', body),
  addEvent: (id, body) => http.post(`/tickets/${id}/events`, body),
  assign: (id, body) => http.post(`/tickets/${id}/assign`, body),
  setStatus: (id, body) => http.post(`/tickets/${id}/status`, body),
  setPriority: (id, priority) => http.post(`/tickets/${id}/priority`, { priority }),
  confirm: (id) => http.post(`/tickets/${id}/confirm`),
  reopen: (id, reason) => http.post(`/tickets/${id}/reopen`, { reason }),
  linkDuplicate: (id, primaryTicketId) => http.post(`/tickets/${id}/link-duplicate`, { primaryTicketId }),
}

export const admin = {
  users: (status) => http.get('/admin/users', { params: { status } }),
  approve: (id) => http.post(`/admin/users/${id}/approve`),
  setRole: (id, role) => http.post(`/admin/users/${id}/role`, { role }),
  departments: () => http.get('/admin/departments'),
}

export const stats = {
  overview: () => http.get('/stats/overview'),
}

// ---- 平台（租户管理，仅平台管理员） ----
export const platform = {
  tenants: () => http.get('/platform/tenants'),
  createTenant: (body) => http.post('/platform/tenants', body),
  setTenantActive: (id, isActive) => http.post(`/platform/tenants/${id}/active`, { isActive }),
}

export const uploadUrl = '/api/attachments'
