<template>
  <view class="page" v-if="t">
    <view class="card">
      <view class="title">{{ t.code }} · {{ t.title }}</view>
      <view class="status">{{ TicketStatus[t.status] }} · {{ TicketType[t.type] }}</view>
      <view class="desc">{{ t.description }}</view>
    </view>

    <view class="card">
      <view class="section">进展</view>
      <view v-for="e in t.events" :key="e.id" class="event">
        <text class="author">{{ e.author && e.author.name }}</text>
        <text class="time">{{ formatTime(e.createdAt) }}</text>
        <view class="content">{{ e.content }}</view>
      </view>
    </view>

    <view class="card">
      <textarea class="ta" v-model="reply" placeholder="补充信息 / 回复" />
      <button class="btn primary" @click="send">发送</button>
      <button v-if="t.status === 4" class="btn ok" @click="confirm">确认已解决</button>
      <button v-if="t.status === 4 || t.status === 5" class="btn" @click="reopen">重新打开</button>
    </view>
  </view>
</template>

<script>
import { api } from '@/api/index.js'
import { TicketType, TicketStatus } from '@/common/enums.js'

export default {
  data() { return { id: null, t: null, reply: '', TicketType, TicketStatus } },
  onLoad(q) { this.id = q.id; this.load() },
  methods: {
    async load() { this.t = await api.ticketDetail(this.id) },
    async send() {
      if (!this.reply.trim()) return
      await api.addEvent(this.id, { content: this.reply })
      this.reply = ''
      this.load()
    },
    async confirm() { await api.confirm(this.id); this.load() },
    async reopen() { await api.reopen(this.id, '问题仍存在'); this.load() },
    formatTime(t) { return new Date(t).toLocaleString() },
  },
}
</script>

<style>
.page { padding: 20rpx; }
.card { background: #fff; border-radius: 12rpx; padding: 24rpx; margin-bottom: 16rpx; }
.title { font-size: 32rpx; font-weight: bold; }
.status { color: #409eff; font-size: 26rpx; margin: 8rpx 0; }
.desc { color: #333; margin-top: 12rpx; }
.section { font-weight: bold; margin-bottom: 12rpx; }
.event { border-top: 1rpx solid #f0f0f0; padding: 12rpx 0; }
.author { font-weight: bold; margin-right: 12rpx; }
.time { color: #909399; font-size: 22rpx; }
.content { margin-top: 6rpx; }
.ta { background: #f7f7f7; border-radius: 8rpx; padding: 16rpx; min-height: 120rpx; }
.btn { margin-top: 12rpx; }
.btn.primary { background: #409eff; color: #fff; }
.btn.ok { background: #67c23a; color: #fff; }
</style>
