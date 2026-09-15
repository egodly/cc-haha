# API 一览

基址：`/api`，除标注外均需 `Authorization: Bearer <token>`。枚举以数值传递（见文末）。

## 鉴权

| 方法 | 路径 | 说明 | 认证 |
| --- | --- | --- | --- |
| POST | `/auth/qr` | 生成登录二维码（电脑端/插件） | 否 |
| GET | `/auth/qr/{token}` | 轮询二维码状态 | 否 |
| POST | `/auth/qr/{token}/scan` | 小程序标记已扫码 | 是 |
| POST | `/auth/qr/{token}/confirm` | 小程序确认登录 | 是 |
| POST | `/auth/qr/{token}/exchange` | 电脑端换取令牌（一次性） | 否 |
| POST | `/auth/wechat` | 小程序登录（openId/code；openId 全局唯一，自动反查租户） | 否 |
| POST | `/auth/bind` | 申请绑定员工身份（需 `tenantCode`，待审核） | 否 |
| POST | `/auth/login` | 账号密码登录（需 `tenantCode`，管理/处理人员） | 否 |
| POST | `/auth/logout` | 注销当前会话 | 是 |
| GET | `/auth/me` | 当前用户 | 是 |

## 平台 / 租户（平台管理员）

所有业务接口的数据都按当前登录租户隔离（令牌内 `tid`）。以下为平台级管理接口：

| 方法 | 路径 | 说明 | 认证 |
| --- | --- | --- | --- |
| GET | `/platform/tenants` | 租户列表 | 平台管理员 |
| POST | `/platform/tenants` | 创建租户 + 其首位管理员 | 平台管理员 |
| POST | `/platform/tenants/{id}/active` | 启用/停用租户（`{ isActive }`） | 平台管理员 |
| GET | `/public/tenants/{code}/departments` | 按租户代码获取部门（供绑定/登录表单） | 否 |

## 工单

工单是首个业务模块，数据按租户隔离。

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| POST | `/tickets` | 创建工单（可带 `attachmentIds`、`extraFields`） |
| GET | `/tickets?status=&type=&assigneeId=&mineReported=&page=&pageSize=` | 列表（按角色范围过滤） |
| GET | `/tickets/{id}` | 详情（含时间线；员工看不到内部记录） |
| POST | `/tickets/{id}/events` | 留言/回复/补充/处理记录 |
| POST | `/tickets/{id}/assign` | 分配负责人（管理员） |
| POST | `/tickets/{id}/priority` | 设置优先级（管理员） |
| POST | `/tickets/{id}/status` | 状态流转（处理人/管理员，可带解决方案与服务商工单号） |
| POST | `/tickets/{id}/confirm` | 员工确认解决 → 已关闭 |
| POST | `/tickets/{id}/reopen` | 重新打开 |
| POST | `/tickets/{id}/link-duplicate` | 关联重复问题（处理人/管理员） |

## 附件

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| POST | `/attachments` | 上传（multipart，字段名 `file`），返回 `{ id, url, ... }` |
| GET | `/attachments/{id}` | 鉴权下载 |

## 管理

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| GET | `/admin/users?status=` | 用户列表 |
| POST | `/admin/users/invite` | 邀请预置员工 |
| POST | `/admin/users/{id}/approve` | 审核通过 |
| POST | `/admin/users/{id}/disable` | 停用 |
| POST | `/admin/users/{id}/role` | 设置角色（老的单角色枚举，驱动现有电脑端；会自动同步下面的多角色分配） |
| GET | `/admin/departments` | 部门列表（匿名可读，供绑定表单） |
| POST | `/admin/departments` | 新建部门（管理员） |

## 模块 / 权限 / 角色（RBAC 地基）

以下端点全部要求当前用户拥有 `admin:role:manage` 权限（系统预置的"管理员"角色默认拥有）。
是本次新增的、真正按权限点校验而非写死角色判断的一批接口；工单/统计/上面的用户与部门管理端点暂未迁移过来，行为不变。

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| GET | `/admin/modules` | 模块列表（含当前租户的启用状态） |
| POST | `/admin/modules/{code}/toggle` | 启停一个模块（`{ isEnabled }`；系统内置模块不可关闭） |
| GET | `/admin/permissions` | 权限点目录（按模块分组，供角色管理界面渲染勾选树） |
| GET | `/admin/roles` | 当前租户的角色列表（含各角色的权限码、关联用户数） |
| POST | `/admin/roles` | 新建自定义角色（`{ name, permissionCodes }`） |
| PUT | `/admin/roles/{id}` | 改名 / 重设权限勾选（系统角色也可以改权限，但不能改 code） |
| DELETE | `/admin/roles/{id}` | 删除自定义角色（系统角色不可删除） |
| GET | `/admin/users/{id}/roles` | 某用户当前的角色分配 |
| POST | `/admin/users/{id}/roles` | 覆盖式设置某用户的角色分配（`{ roleIds }`，一人可多角色） |
| GET | `/me/permissions` | 当前登录用户的全部权限码（角色权限并集） |

## 统计

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| GET | `/stats/overview` | 总数、未关闭、未解决、重复分组、平均处理时长、按状态/类型分布 |

## 枚举取值

- `TicketType`：0 Webex 通话，1 网页/业务系统，2 电脑及网络，99 其他
- `TicketStatus`：0 待处理，1 处理中，2 等待员工补充，3 等待服务商，4 待确认，5 已关闭
- `TicketPriority`：0 低，1 普通，2 高，3 紧急
- `ImpactLevel`：0 可工作，1 受影响，2 无法工作
- `EntryChannel`：0 小程序，1 电脑端，2 浏览器插件
- `UserRole`：0 员工，1 处理人员，2 管理员（租户内）；平台管理员是独立标记 `IsPlatformAdmin`（令牌 `pa=1`），可跨租户管理租户
- `QrSessionStatus`：0 待扫码，1 已扫码，2 已确认，3 已过期，4 已取消

## 补充字段（extraFields）约定

按问题类型附加，前端自由约定键名，后端以 JSON 原样存储：

- Webex 通话：`通话时间`、`对方号码`、`杂音方向`、`使用设备`、`诈骗标记`
- 网页/业务系统：`操作步骤`（页面地址走 `pageUrl`）
- 电脑及网络：`设备`、`位置`、`故障现象`
