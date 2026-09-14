<template>
  <div v-loading="loading" v-if="t">
    <el-page-header :content="`${t.code} · ${t.title}`" @back="$router.back()" />

    <el-descriptions :column="2" border style="margin-top: 12px">
      <el-descriptions-item label="类型">{{ TicketType[t.type] }}</el-descriptions-item>
      <el-descriptions-item label="状态">
        <el-tag :type="StatusTagType[t.status]">{{ TicketStatus[t.status] }}</el-tag>
      </el-descriptions-item>
      <el-descriptions-item label="优先级">{{ Priority[t.priority] }}</el-descriptions-item>
      <el-descriptions-item label="影响">{{ Impact[t.impact] }}</el-descriptions-item>
      <el-descriptions-item label="提交人">{{ t.reporter?.name }}（{{ t.departmentName || '-' }}）</el-descriptions-item>
      <el-descriptions-item label="负责人">{{ t.assignee?.name || '未分配' }}</el-descriptions-item>
      <el-descriptions-item label="来源">{{ Channel[t.channel] }}</el-descriptions-item>
      <el-descriptions-item label="服务商工单号">{{ t.vendorTicketNo || '-' }}</el-descriptions-item>
      <el-descriptions-item v-if="t.pageUrl" label="页面地址" :span="2">{{ t.pageUrl }}</el-descriptions-item>
      <el-descriptions-item label="描述" :span="2">{{ t.description }}</el-descriptions-item>
    </el-descriptions>

    <el-card v-if="Object.keys(t.extraFields || {}).length" header="补充信息" style="margin-top: 12px">
      <el-descriptions :column="2" border>
        <el-descriptions-item v-for="(v, k) in t.extraFields" :key="k" :label="k">{{ v }}</el-descriptions-item>
      </el-descriptions>
    </el-card>

    <!-- 处理人/管理员操作 -->
    <el-card v-if="store.isHandler" header="处理" style="margin-top: 12px">
      <el-space wrap>
        <el-select v-model="newStatus" placeholder="变更状态" style="width: 160px">
          <el-option v-for="(l, k) in TicketStatus" :key="k" :label="l" :value="Number(k)" />
        </el-select>
        <el-input v-model="statusNote" placeholder="处理说明 / 解决方案" style="width: 260px" />
        <el-input v-model="vendorNo" placeholder="服务商工单号" style="width: 180px" />
        <el-button type="primary" @click="changeStatus">提交流转</el-button>
      </el-space>
      <div v-if="store.isAdmin" style="margin-top: 12px">
        <el-space wrap>
          <el-select v-model="assigneeId" placeholder="分配负责人" style="width: 200px">
            <el-option v-for="u in handlers" :key="u.id" :label="u.name" :value="u.id" />
          </el-select>
          <el-button @click="assign">分配</el-button>
        </el-space>
      </div>
    </el-card>

    <!-- 员工确认 / 重新打开 -->
    <el-card v-else header="操作" style="margin-top: 12px">
      <el-button v-if="t.status === 4" type="success" @click="confirm">确认已解决</el-button>
      <el-button v-if="t.status === 4 || t.status === 5" @click="reopen">问题仍存在，重新打开</el-button>
    </el-card>

    <!-- 时间线 -->
    <el-card header="进展与回复" style="margin-top: 12px">
      <el-timeline>
        <el-timeline-item v-for="e in t.events" :key="e.id" :timestamp="new Date(e.createdAt).toLocaleString()">
          <b>{{ e.author?.name }}</b>
          <el-tag v-if="e.isInternal" size="small" type="info" style="margin-left: 6px">内部</el-tag>
          <span v-if="e.fromStatus != null"> · {{ TicketStatus[e.fromStatus] }} → {{ TicketStatus[e.toStatus] }}</span>
          <div>{{ e.content }}</div>
          <div v-for="a in e.attachments" :key="a.id">
            <el-link :href="a.url" target="_blank">{{ a.fileName }}</el-link>
          </div>
        </el-timeline-item>
      </el-timeline>

      <el-input v-model="reply" type="textarea" :rows="3" placeholder="补充信息 / 回复" />
      <el-space style="margin-top: 8px">
        <el-checkbox v-if="store.isHandler" v-model="internal">仅内部可见</el-checkbox>
        <el-button type="primary" @click="addReply">发送</el-button>
      </el-space>
    </el-card>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { ElMessage } from 'element-plus'
import { tickets, admin } from '../api/client'
import { useUserStore } from '../store/user'
import { TicketType, TicketStatus, StatusTagType, Priority, Impact, Channel } from '../api/enums'

const route = useRoute()
const store = useUserStore()
const id = route.params.id
const t = ref(null)
const loading = ref(false)

const reply = ref('')
const internal = ref(false)
const newStatus = ref(null)
const statusNote = ref('')
const vendorNo = ref('')
const assigneeId = ref(null)
const handlers = ref([])

async function load() {
  loading.value = true
  try { t.value = await tickets.detail(id) } finally { loading.value = false }
}
async function addReply() {
  if (!reply.value.trim()) return
  await tickets.addEvent(id, { content: reply.value, isInternal: internal.value })
  reply.value = ''
  await load()
}
async function changeStatus() {
  if (newStatus.value == null) return
  await tickets.setStatus(id, { status: newStatus.value, note: statusNote.value, resolution: statusNote.value, vendorTicketNo: vendorNo.value })
  ElMessage.success('已更新')
  await load()
}
async function assign() {
  await tickets.assign(id, { assigneeId: assigneeId.value })
  await load()
}
async function confirm() { await tickets.confirm(id); await load() }
async function reopen() { await tickets.reopen(id, '问题仍存在'); await load() }

onMounted(async () => {
  await load()
  if (store.isAdmin) {
    try { handlers.value = (await admin.users()).filter((u) => u.role >= 1) } catch { /* ignore */ }
  }
})
</script>
