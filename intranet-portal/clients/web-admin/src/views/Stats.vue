<template>
  <div v-loading="loading">
    <el-row :gutter="12">
      <el-col :span="6"><el-statistic title="工单总数" :value="d.total" /></el-col>
      <el-col :span="6"><el-statistic title="未关闭" :value="d.open" /></el-col>
      <el-col :span="6"><el-statistic title="未解决" :value="d.unresolved" /></el-col>
      <el-col :span="6"><el-statistic title="平均处理(小时)" :value="d.avgResolveHours" /></el-col>
    </el-row>

    <el-card header="按状态" style="margin-top: 16px">
      <el-table :data="d.byStatus">
        <el-table-column label="状态"><template #default="{ row }">{{ TicketStatus[row.status] }}</template></el-table-column>
        <el-table-column prop="count" label="数量" />
      </el-table>
    </el-card>

    <el-card header="按类型" style="margin-top: 16px">
      <el-table :data="d.byType">
        <el-table-column label="类型"><template #default="{ row }">{{ TicketType[row.type] }}</template></el-table-column>
        <el-table-column prop="count" label="数量" />
      </el-table>
    </el-card>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { stats } from '../api/client'
import { TicketStatus, TicketType } from '../api/enums'

const d = ref({ total: 0, open: 0, unresolved: 0, avgResolveHours: 0, byStatus: [], byType: [] })
const loading = ref(false)
onMounted(async () => {
  loading.value = true
  try { d.value = await stats.overview() } finally { loading.value = false }
})
</script>
