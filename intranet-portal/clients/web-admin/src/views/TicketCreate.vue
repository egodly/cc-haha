<template>
  <el-card header="提交问题" style="max-width: 720px">
    <el-form label-width="110px">
      <el-form-item label="问题类型">
        <el-select v-model="form.type" style="width: 240px">
          <el-option v-for="(l, k) in TicketType" :key="k" :label="l" :value="Number(k)" />
        </el-select>
      </el-form-item>
      <el-form-item label="标题">
        <el-input v-model="form.title" placeholder="可留空，自动取描述前缀" />
      </el-form-item>
      <el-form-item label="问题描述" required>
        <el-input v-model="form.description" type="textarea" :rows="4" />
      </el-form-item>
      <el-form-item label="影响程度">
        <el-radio-group v-model="form.impact">
          <el-radio v-for="(l, k) in Impact" :key="k" :value="Number(k)">{{ l }}</el-radio>
        </el-radio-group>
      </el-form-item>

      <!-- 按类型显示补充字段 -->
      <template v-if="form.type === 0">
        <el-form-item label="通话时间"><el-input v-model="extra['通话时间']" /></el-form-item>
        <el-form-item label="对方号码"><el-input v-model="extra['对方号码']" /></el-form-item>
        <el-form-item label="杂音方向"><el-input v-model="extra['杂音方向']" placeholder="哪一方听到杂音" /></el-form-item>
        <el-form-item label="使用设备"><el-input v-model="extra['使用设备']" /></el-form-item>
        <el-form-item label="诈骗标记"><el-input v-model="extra['诈骗标记']" /></el-form-item>
      </template>
      <template v-else-if="form.type === 1">
        <el-form-item label="页面地址"><el-input v-model="form.pageUrl" /></el-form-item>
        <el-form-item label="操作步骤"><el-input v-model="extra['操作步骤']" type="textarea" :rows="2" /></el-form-item>
      </template>
      <template v-else-if="form.type === 2">
        <el-form-item label="设备"><el-input v-model="extra['设备']" /></el-form-item>
        <el-form-item label="位置"><el-input v-model="extra['位置']" /></el-form-item>
        <el-form-item label="故障现象"><el-input v-model="extra['故障现象']" type="textarea" :rows="2" /></el-form-item>
      </template>

      <el-form-item label="附件">
        <el-upload
          :action="uploadUrl"
          :headers="uploadHeaders"
          :on-success="onUploaded"
          :on-remove="onRemove"
          multiple
        >
          <el-button>选择文件</el-button>
        </el-upload>
      </el-form-item>

      <el-button type="primary" :loading="loading" @click="submit">提交</el-button>
    </el-form>
  </el-card>
</template>

<script setup>
import { reactive, ref, computed } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { tickets, uploadUrl, getToken } from '../api/client'
import { TicketType, Impact } from '../api/enums'

const router = useRouter()
const form = reactive({ type: 2, title: '', description: '', impact: 0, pageUrl: '', channel: 1 })
const extra = reactive({})
const attachmentIds = ref([])
const loading = ref(false)
const uploadHeaders = computed(() => ({ Authorization: `Bearer ${getToken()}` }))

function onUploaded(res) { if (res?.id) attachmentIds.value.push(res.id) }
function onRemove(file) {
  const id = file.response?.id
  attachmentIds.value = attachmentIds.value.filter((x) => x !== id)
}

async function submit() {
  if (!form.description.trim()) return ElMessage.warning('请填写问题描述')
  loading.value = true
  try {
    const cleanExtra = Object.fromEntries(Object.entries(extra).filter(([, v]) => v))
    const res = await tickets.create({ ...form, extraFields: cleanExtra, attachmentIds: attachmentIds.value })
    ElMessage.success('已提交：' + res.code)
    router.push(`/tickets/${res.id}`)
  } catch (e) {
    ElMessage.error(e?.message || '提交失败')
  } finally {
    loading.value = false
  }
}
</script>
