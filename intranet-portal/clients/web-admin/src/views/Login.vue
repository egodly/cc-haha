<template>
  <div class="login-wrap">
    <el-card class="login-card">
      <h2 class="title">公司内网门户</h2>
      <el-tabs v-model="tab">
        <el-tab-pane label="账号登录" name="password">
          <el-form @submit.prevent="onPasswordLogin">
            <el-form-item>
              <el-input v-model="tenantCode" placeholder="租户代码（默认 default）" />
            </el-form-item>
            <el-form-item>
              <el-input v-model="account" placeholder="工号 / 邮箱" />
            </el-form-item>
            <el-form-item>
              <el-input v-model="password" type="password" placeholder="密码" show-password />
            </el-form-item>
            <el-button type="primary" :loading="loading" style="width: 100%" @click="onPasswordLogin">
              登录
            </el-button>
          </el-form>
        </el-tab-pane>

        <el-tab-pane label="小程序扫码" name="qr">
          <div class="qr-box">
            <img v-if="qrImage" :src="qrImage" alt="登录二维码" width="200" height="200" />
            <p class="qr-hint">{{ qrHint }}</p>
            <el-button link @click="startQr">刷新二维码</el-button>
          </div>
        </el-tab-pane>
      </el-tabs>
    </el-card>
  </div>
</template>

<script setup>
import { ref, onUnmounted, watch } from 'vue'
import { useRouter } from 'vue-router'
import QRCode from 'qrcode'
import { ElMessage } from 'element-plus'
import { auth } from '../api/client'
import { useUserStore } from '../store/user'

const router = useRouter()
const store = useUserStore()

const tab = ref('password')
const tenantCode = ref('default')
const account = ref('admin')
const password = ref('')
const loading = ref(false)

async function onPasswordLogin() {
  loading.value = true
  try {
    await store.loginWithPassword(tenantCode.value, account.value, password.value)
    router.push('/tickets')
  } catch (e) {
    ElMessage.error(e?.message || '登录失败')
  } finally {
    loading.value = false
  }
}

// ---- 扫码登录 ----
const qrImage = ref('')
const qrHint = ref('请使用小程序扫码')
let qrToken = ''
let timer = null

async function startQr() {
  clearInterval(timer)
  qrHint.value = '生成二维码…'
  const res = await auth.createQr()
  qrToken = res.token
  // 二维码内容：小程序识别该 token 并调用 scan/confirm
  qrImage.value = await QRCode.toDataURL(`portal-login:${qrToken}`)
  qrHint.value = '请使用小程序扫码并确认'
  timer = setInterval(poll, res.pollIntervalMs || 1500)
}

async function poll() {
  try {
    const { status } = await auth.qrStatus(qrToken)
    if (status === 1) qrHint.value = '已扫码，请在小程序确认'
    if (status === 2) {
      clearInterval(timer)
      const res = await auth.qrExchange(qrToken)
      await store.loginWithToken(res.accessToken, res.user)
      router.push('/tickets')
    }
    if (status === 3) { qrHint.value = '二维码已过期，请刷新'; clearInterval(timer) }
  } catch { /* 忽略轮询错误 */ }
}

watch(tab, (v) => { if (v === 'qr') startQr(); else clearInterval(timer) })
onUnmounted(() => clearInterval(timer))
</script>

<style scoped>
.login-wrap { display: flex; align-items: center; justify-content: center; height: 100vh; background: #f2f3f5; }
.login-card { width: 380px; }
.title { text-align: center; margin: 0 0 12px; }
.qr-box { text-align: center; }
.qr-hint { color: #909399; margin: 8px 0; }
</style>
