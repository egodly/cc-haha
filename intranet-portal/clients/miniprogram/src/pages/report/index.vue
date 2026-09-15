<template>
  <view class="page">
    <view class="label">问题类型</view>
    <picker :range="typeLabels" @change="onType">
      <view class="picker">{{ typeLabels[typeIndex] }}</view>
    </picker>

    <view class="label">问题描述</view>
    <textarea class="ta" v-model="form.description" placeholder="请描述遇到的问题" />

    <view class="label">影响程度</view>
    <picker :range="impactLabels" @change="onImpact">
      <view class="picker">{{ impactLabels[form.impact] }}</view>
    </picker>

    <!-- Webex 通话补充字段 -->
    <block v-if="form.type === 0">
      <input class="input" v-model="extra['通话时间']" placeholder="实际通话时间" />
      <input class="input" v-model="extra['对方号码']" placeholder="对方号码" />
      <input class="input" v-model="extra['杂音方向']" placeholder="哪一方听到杂音" />
      <input class="input" v-model="extra['使用设备']" placeholder="使用设备" />
    </block>

    <view class="label">现场照片</view>
    <button class="btn" @click="choosePhoto">拍照 / 选择图片</button>
    <view class="thumbs">
      <image v-for="(a, i) in attachments" :key="i" :src="a.preview" mode="aspectFill" class="thumb" />
    </view>

    <button class="btn primary" :loading="submitting" @click="submit">提交</button>
  </view>
</template>

<script>
import { api, uploadFile } from '@/api/index.js'
import { TicketType, Impact } from '@/common/enums.js'

const typeKeys = [0, 1, 2, 99]

export default {
  data() {
    return {
      typeLabels: typeKeys.map((k) => TicketType[k]),
      impactLabels: [Impact[0], Impact[1], Impact[2]],
      typeIndex: 2,
      form: { type: 2, description: '', impact: 0, channel: 0 },
      extra: {},
      attachments: [],
      submitting: false,
    }
  },
  methods: {
    onType(e) { this.typeIndex = e.detail.value; this.form.type = typeKeys[this.typeIndex] },
    onImpact(e) { this.form.impact = Number(e.detail.value) },
    choosePhoto() {
      uni.chooseImage({
        count: 6,
        success: async (r) => {
          for (const path of r.tempFilePaths) {
            try {
              const res = await uploadFile(path)
              this.attachments.push({ id: res.id, preview: path })
            } catch {
              uni.showToast({ title: '上传失败', icon: 'none' })
            }
          }
        },
      })
    },
    async submit() {
      if (!this.form.description.trim()) return uni.showToast({ title: '请填写描述', icon: 'none' })
      this.submitting = true
      try {
        const cleanExtra = Object.fromEntries(Object.entries(this.extra).filter(([, v]) => v))
        const res = await api.createTicket({
          ...this.form,
          extraFields: cleanExtra,
          attachmentIds: this.attachments.map((a) => a.id),
        })
        uni.showToast({ title: '已提交：' + res.code, icon: 'success' })
        uni.switchTab({ url: '/pages/tickets/list' })
      } catch (e) {
        uni.showToast({ title: e?.message || '提交失败', icon: 'none' })
      } finally {
        this.submitting = false
      }
    },
  },
}
</script>

<style>
.page { padding: 30rpx; }
.label { margin: 20rpx 0 10rpx; color: #606266; }
.input, .picker, .ta { background: #fff; border-radius: 12rpx; padding: 20rpx; margin-bottom: 12rpx; }
.ta { min-height: 160rpx; }
.thumbs { display: flex; flex-wrap: wrap; }
.thumb { width: 160rpx; height: 160rpx; margin: 10rpx; border-radius: 8rpx; }
.btn { margin-top: 16rpx; }
.btn.primary { background: #409eff; color: #fff; }
</style>
