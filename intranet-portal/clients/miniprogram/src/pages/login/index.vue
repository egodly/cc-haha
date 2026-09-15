<template>
  <view class="page">
    <view class="title">公司内网门户</view>

    <block v-if="!needBinding">
      <!-- 开发环境：直接用 openId 登录；生产环境改为 uni.login 取 code -->
      <input class="input" v-model="openId" placeholder="openId（开发用）" />
      <button class="btn primary" @click="login">微信登录</button>
    </block>

    <block v-else>
      <view class="hint">首次使用，请填写员工信息，提交后等待管理员审核</view>
      <input class="input" v-model="bindForm.tenantCode" placeholder="租户代码（默认 default）" />
      <input class="input" v-model="bindForm.name" placeholder="姓名" />
      <input class="input" v-model="bindForm.employeeNo" placeholder="工号" />
      <input class="input" v-model="bindForm.email" placeholder="邮箱（可选）" />
      <button class="btn primary" @click="submitBind">提交绑定</button>
    </block>

    <button class="btn" @click="scanLogin">扫码登录电脑端</button>
  </view>
</template>

<script>
import { api, setToken } from '@/api/index.js'

export default {
  data() {
    return { openId: '', needBinding: false, bindForm: { tenantCode: 'default', name: '', employeeNo: '', email: '' } }
  },
  methods: {
    async login() {
      try {
        const res = await api.wechatLogin(this.openId)
        if (res.needBinding) { this.needBinding = true; return }
        setToken(res.accessToken)
        uni.reLaunch({ url: '/pages/tickets/list' })
      } catch (e) {
        uni.showToast({ title: e?.message || '登录失败', icon: 'none' })
      }
    },
    async submitBind() {
      try {
        await api.bind({ ...this.bindForm, openId: this.openId })
        uni.showToast({ title: '已提交，等待审核', icon: 'none' })
        this.needBinding = false
      } catch (e) {
        uni.showToast({ title: e?.message || '提交失败', icon: 'none' })
      }
    },
    scanLogin() {
      uni.scanCode({
        success: async (r) => {
          // 二维码内容形如 portal-login:<token>
          const m = /^portal-login:(.+)$/.exec(r.result || '')
          if (!m) return uni.showToast({ title: '无效二维码', icon: 'none' })
          const token = m[1]
          try {
            await api.qrScan(token)
            const ok = await new Promise((res) =>
              uni.showModal({ title: '确认在电脑端登录？', success: (m2) => res(m2.confirm) }))
            if (ok) { await api.qrConfirm(token); uni.showToast({ title: '已确认', icon: 'success' }) }
          } catch (e) {
            uni.showToast({ title: e?.message || '二维码已失效', icon: 'none' })
          }
        },
      })
    },
  },
}
</script>

<style>
.page { padding: 40rpx; }
.title { font-size: 40rpx; font-weight: bold; text-align: center; margin: 60rpx 0; }
.hint { color: #909399; font-size: 26rpx; margin-bottom: 16rpx; }
.input { background: #fff; padding: 24rpx; border-radius: 12rpx; margin-bottom: 20rpx; }
.btn { margin-top: 16rpx; }
.btn.primary { background: #409eff; color: #fff; }
</style>
