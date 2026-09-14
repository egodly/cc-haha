<template>
  <view class="page">
    <view v-for="t in items" :key="t.id" class="card" @click="open(t.id)">
      <view class="row">
        <text class="code">{{ t.code }}</text>
        <text class="status">{{ TicketStatus[t.status] }}</text>
      </view>
      <view class="title">{{ t.title }}</view>
      <view class="meta">{{ TicketType[t.type] }} · {{ formatTime(t.updatedAt) }}</view>
    </view>
    <view v-if="!items.length" class="empty">暂无工单</view>
  </view>
</template>

<script>
import { api } from '@/api/index.js'
import { TicketType, TicketStatus } from '@/common/enums.js'

export default {
  data() {
    return { items: [], TicketType, TicketStatus }
  },
  onShow() { this.load() },
  methods: {
    async load() {
      try {
        const res = await api.listTickets({ page: 1, pageSize: 30 })
        this.items = res.items || []
      } catch {
        uni.reLaunch({ url: '/pages/login/index' })
      }
    },
    open(id) { uni.navigateTo({ url: `/pages/tickets/detail?id=${id}` }) },
    formatTime(t) { return new Date(t).toLocaleString() },
  },
}
</script>

<style>
.page { padding: 20rpx; }
.card { background: #fff; border-radius: 12rpx; padding: 24rpx; margin-bottom: 16rpx; }
.row { display: flex; justify-content: space-between; }
.code { color: #909399; font-size: 24rpx; }
.status { color: #409eff; font-size: 24rpx; }
.title { font-size: 30rpx; margin: 8rpx 0; }
.meta { color: #909399; font-size: 24rpx; }
.empty { text-align: center; color: #909399; margin-top: 80rpx; }
</style>
