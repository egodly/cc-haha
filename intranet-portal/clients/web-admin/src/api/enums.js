// 与后端枚举保持一致（数值 → 中文标签）
export const TicketType = { 0: 'Webex 通话', 1: '网页/业务系统', 2: '电脑及网络', 99: '其他' }
export const TicketStatus = {
  0: '待处理', 1: '处理中', 2: '等待员工补充', 3: '等待服务商', 4: '待确认', 5: '已关闭',
}
export const StatusTagType = {
  0: 'info', 1: 'primary', 2: 'warning', 3: 'warning', 4: 'success', 5: '',
}
export const Priority = { 0: '低', 1: '普通', 2: '高', 3: '紧急' }
export const Impact = { 0: '可工作', 1: '受影响', 2: '无法工作' }
export const Channel = { 0: '小程序', 1: '电脑端', 2: '浏览器插件' }
export const Role = { 0: '员工', 1: '处理人员', 2: '管理员' }
