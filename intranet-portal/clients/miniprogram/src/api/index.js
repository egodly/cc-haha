// 后端地址：小程序需在微信后台配置为合法域名（https）。开发可用本机 IP。
const BASE = 'http://localhost:5080/api'
const TOKEN_KEY = 'portal_token'

export function getToken() {
  return uni.getStorageSync(TOKEN_KEY) || ''
}
export function setToken(t) {
  if (t) uni.setStorageSync(TOKEN_KEY, t)
  else uni.removeStorageSync(TOKEN_KEY)
}

export function request(path, { method = 'GET', data, auth = true } = {}) {
  return new Promise((resolve, reject) => {
    const header = { 'Content-Type': 'application/json' }
    if (auth && getToken()) header.Authorization = `Bearer ${getToken()}`
    uni.request({
      url: BASE + path,
      method,
      data,
      header,
      success: (res) => {
        if (res.statusCode >= 200 && res.statusCode < 300) resolve(res.data)
        else if (res.statusCode === 401) { setToken(''); reject(res.data) }
        else reject(res.data || { message: '请求失败' })
      },
      fail: reject,
    })
  })
}

// ---- 鉴权 ----
export const api = {
  // 微信登录：开发环境直接传 openId（后端需开启 AllowDevWeChatOpenId）
  wechatLogin: (openId, code) => request('/auth/wechat', { method: 'POST', data: { openId, code }, auth: false }),
  bind: (body) => request('/auth/bind', { method: 'POST', data: body, auth: false }),
  me: () => request('/auth/me'),

  // 扫码登录电脑端
  qrScan: (token) => request(`/auth/qr/${token}/scan`, { method: 'POST' }),
  qrConfirm: (token) => request(`/auth/qr/${token}/confirm`, { method: 'POST' }),

  // 工单
  listTickets: (params) => request('/tickets?' + toQuery(params)),
  ticketDetail: (id) => request(`/tickets/${id}`),
  createTicket: (body) => request('/tickets', { method: 'POST', data: body }),
  addEvent: (id, body) => request(`/tickets/${id}/events`, { method: 'POST', data: body }),
  confirm: (id) => request(`/tickets/${id}/confirm`, { method: 'POST' }),
  reopen: (id, reason) => request(`/tickets/${id}/reopen`, { method: 'POST', data: { reason } }),
}

function toQuery(obj = {}) {
  return Object.entries(obj)
    .filter(([, v]) => v !== undefined && v !== null && v !== '')
    .map(([k, v]) => `${k}=${encodeURIComponent(v)}`)
    .join('&')
}

// 上传附件：返回 { id, url, ... }
export function uploadFile(filePath) {
  return new Promise((resolve, reject) => {
    uni.uploadFile({
      url: BASE + '/attachments',
      filePath,
      name: 'file',
      header: { Authorization: `Bearer ${getToken()}` },
      success: (res) => {
        try { resolve(JSON.parse(res.data)) } catch { reject(res) }
      },
      fail: reject,
    })
  })
}
