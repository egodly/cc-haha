<template>
  <div>
    <el-space wrap style="margin-bottom: 12px">
      <el-select v-model="query.status" placeholder="状态" clearable style="width: 140px" @change="load">
        <el-option v-for="(l, k) in TicketStatus" :key="k" :label="l" :value="Number(k)" />
      </el-select>
      <el-select v-model="query.type" placeholder="类型" clearable style="width: 160px" @change="load">
        <el-option v-for="(l, k) in TicketType" :key="k" :label="l" :value="Number(k)" />
      </el-select>
      <el-button @click="load">刷新</el-button>
    </el-space>

    <el-table :data="rows" v-loading="loading" @row-click="open">
      <el-table-column prop="code" label="工单号" width="150" />
      <el-table-column prop="title" label="标题" min-width="200" />
      <el-table-column label="类型" width="130">
        <template #default="{ row }">{{ TicketType[row.type] }}</template>
      </el-table-column>
      <el-table-column label="状态" width="110">
        <template #default="{ row }">
          <el-tag :type="StatusTagType[row.status]">{{ TicketStatus[row.status] }}</el-tag>
        </template>
      </el-table-column>
      <el-table-column label="优先级" width="90">
        <template #default="{ row }">{{ Priority[row.priority] }}</template>
      </el-table-column>
      <el-table-column label="提交人" width="120">
        <template #default="{ row }">{{ row.reporter?.name }}</template>
      </el-table-column>
      <el-table-column label="负责人" width="120">
        <template #default="{ row }">{{ row.assignee?.name || '-' }}</template>
      </el-table-column>
      <el-table-column label="更新时间" width="180">
        <template #default="{ row }">{{ new Date(row.updatedAt).toLocaleString() }}</template>
      </el-table-column>
    </el-table>

    <el-pagination
      style="margin-top: 12px"
      layout="prev, pager, next, total"
      :total="total"
      :page-size="query.pageSize"
      :current-page="query.page"
      @current-change="(p) => { query.page = p; load() }"
    />
  </div>
</template>

<script setup>
import { reactive, ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { tickets } from '../api/client'
import { TicketType, TicketStatus, StatusTagType, Priority } from '../api/enums'

const router = useRouter()
const rows = ref([])
const total = ref(0)
const loading = ref(false)
const query = reactive({ status: null, type: null, page: 1, pageSize: 20 })

async function load() {
  loading.value = true
  try {
    const res = await tickets.list({ ...query })
    rows.value = res.items
    total.value = res.total
  } finally {
    loading.value = false
  }
}
function open(row) { router.push(`/tickets/${row.id}`) }
onMounted(load)
</script>
