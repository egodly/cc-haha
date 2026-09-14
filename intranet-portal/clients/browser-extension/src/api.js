const BASE = 'http://localhost:5080/api'

export async function getToken() {
  const { portal_token } = await chrome.storage.local.get('portal_token')
  return portal_token || ''
}
export async function setToken(t) {
  await chrome.storage.local.set({ portal_token: t || '' })
}

async function req(path, { method = 'GET', body, auth = true } = {}) {
  const headers = { 'Content-Type': 'application/json' }
  if (auth) {
    const token = await getToken()
    if (token) headers.Authorization = `Bearer ${token}`
  }
  const res = await fetch(BASE + path, { method, headers, body: body ? JSON.stringify(body) : undefined })
  const data = await res.json().catch(() => ({}))
  if (!res.ok) throw data
  return data
}

export const api = {
  login: (tenantCode, account, password) => req('/auth/login', { method: 'POST', auth: false, body: { tenantCode, account, password, channel: 2 } }),
  me: () => req('/auth/me'),
  createTicket: (body) => req('/tickets', { method: 'POST', body }),
  // 截图（dataURL）先上传为附件
  async uploadDataUrl(dataUrl, fileName = 'screenshot.png') {
    const blob = await (await fetch(dataUrl)).blob()
    const form = new FormData()
    form.append('file', blob, fileName)
    const token = await getToken()
    const res = await fetch(BASE + '/attachments', {
      method: 'POST',
      headers: token ? { Authorization: `Bearer ${token}` } : {},
      body: form,
    })
    if (!res.ok) throw await res.json().catch(() => ({}))
    return res.json()
  },
}
