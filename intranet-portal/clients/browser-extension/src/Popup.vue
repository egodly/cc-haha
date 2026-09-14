<template>
  <div class="popup">
    <h3>快速报障</h3>

    <!-- 未登录：账号登录（也可后续接入扫码） -->
    <div v-if="!loggedIn" class="login">
      <input v-model="tenantCode" placeholder="租户代码（默认 default）" />
      <input v-model="account" placeholder="工号 / 邮箱" />
      <input v-model="password" type="password" placeholder="密码" />
      <button @click="login">登录</button>
      <p class="err" v-if="err">{{ err }}</p>
    </div>

    <div v-else>
      <label>问题描述</label>
      <textarea v-model="description" rows="3" placeholder="简单描述遇到的问题"></textarea>

      <label class="chk"><input type="checkbox" v-model="includePage" /> 附带网页地址与标题</label>
      <div v-if="includePage" class="page-info">
        <div class="ellipsis">{{ pageTitle }}</div>
        <div class="ellipsis url">{{ pageUrl }}</div>
      </div>

      <label class="chk"><input type="checkbox" v-model="includeShot" @change="onShotToggle" /> 附带当前页面截图</label>
      <img v-if="includeShot && shot" :src="shot" class="shot" />

      <button :disabled="submitting" @click="submit">{{ submitting ? '提交中…' : '提交' }}</button>
      <p class="err" v-if="err">{{ err }}</p>
      <p class="ok" v-if="okCode">已提交：{{ okCode }}</p>
      <button class="link" @click="logout">退出登录</button>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { api, getToken, setToken } from './api.js'

const loggedIn = ref(false)
const tenantCode = ref('default')
const account = ref('')
const password = ref('')
const err = ref('')
const okCode = ref('')
const submitting = ref(false)

const description = ref('')
const includePage = ref(true)
const includeShot = ref(false)
const pageUrl = ref('')
const pageTitle = ref('')
const shot = ref('')

onMounted(async () => {
  loggedIn.value = !!(await getToken())
  const [tab] = await chrome.tabs.query({ active: true, currentWindow: true })
  pageUrl.value = tab?.url || ''
  pageTitle.value = tab?.title || ''
})

async function login() {
  err.value = ''
  try {
    const res = await api.login(tenantCode.value, account.value, password.value)
    await setToken(res.accessToken)
    loggedIn.value = true
  } catch (e) {
    err.value = e?.message || '登录失败'
  }
}
async function logout() { await setToken(''); loggedIn.value = false }

async function onShotToggle() {
  if (includeShot.value && !shot.value) {
    const res = await chrome.runtime.sendMessage({ type: 'CAPTURE' })
    if (res?.error) { err.value = res.error; includeShot.value = false }
    else shot.value = res.dataUrl
  }
}

async function submit() {
  if (!description.value.trim()) { err.value = '请填写描述'; return }
  submitting.value = true
  err.value = ''
  try {
    const attachmentIds = []
    if (includeShot.value && shot.value) {
      const up = await api.uploadDataUrl(shot.value)
      if (up?.id) attachmentIds.push(up.id)
    }
    const res = await api.createTicket({
      type: 1, // 网页/业务系统
      description: description.value,
      channel: 2, // 浏览器插件
      pageUrl: includePage.value ? pageUrl.value : null,
      pageTitle: includePage.value ? pageTitle.value : null,
      attachmentIds,
    })
    okCode.value = res.code
    description.value = ''
  } catch (e) {
    err.value = e?.message || '提交失败'
  } finally {
    submitting.value = false
  }
}
</script>

<style scoped>
.popup { padding: 12px; }
h3 { margin: 0 0 8px; }
input, textarea { width: 100%; box-sizing: border-box; margin: 4px 0; padding: 6px; }
button { margin-top: 8px; padding: 6px 12px; }
.chk { display: block; margin: 8px 0 4px; font-size: 13px; }
.page-info { background: #f5f5f5; padding: 6px; border-radius: 4px; font-size: 12px; }
.ellipsis { white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.url { color: #888; }
.shot { width: 100%; border: 1px solid #ddd; margin-top: 6px; }
.err { color: #d33; font-size: 12px; }
.ok { color: #2a2; font-size: 12px; }
.link { background: none; border: none; color: #888; text-decoration: underline; cursor: pointer; }
</style>
