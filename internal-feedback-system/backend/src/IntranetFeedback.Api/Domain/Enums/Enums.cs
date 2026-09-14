namespace IntranetFeedback.Api.Domain.Enums;

/// <summary>员工在系统中的角色，权限由后台统一管理。</summary>
public enum UserRole
{
    /// <summary>普通员工：默认只看自己的工单。</summary>
    Employee = 0,

    /// <summary>处理人员：查看分配给自己的工单并处理。</summary>
    Handler = 1,

    /// <summary>管理员：按授权查看和管理全部工单。</summary>
    Admin = 2,
}

/// <summary>员工身份状态。首次使用需邀请或管理员审核绑定。</summary>
public enum UserStatus
{
    /// <summary>待审核（已申请绑定，未通过）。</summary>
    Pending = 0,
    Active = 1,
    Disabled = 2,
}

/// <summary>提交入口。</summary>
public enum EntryChannel
{
    MiniProgram = 0,
    Desktop = 1,
    Extension = 2,
}

/// <summary>问题类型，决定补充字段。</summary>
public enum TicketType
{
    /// <summary>Webex 通话。</summary>
    WebexCall = 0,

    /// <summary>网页或业务系统。</summary>
    WebSystem = 1,

    /// <summary>电脑及网络。</summary>
    ComputerNetwork = 2,

    Other = 99,
}

/// <summary>影响程度。</summary>
public enum ImpactLevel
{
    /// <summary>仍可工作。</summary>
    Normal = 0,

    /// <summary>受影响但可勉强工作。</summary>
    Degraded = 1,

    /// <summary>无法工作。</summary>
    Unable = 2,
}

/// <summary>优先级，由管理员设置。</summary>
public enum TicketPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3,
}

/// <summary>
/// 工单状态机：
/// 待处理 → 处理中 → 等待员工补充／等待服务商 → 待确认 → 已关闭。
/// </summary>
public enum TicketStatus
{
    /// <summary>待处理。</summary>
    Pending = 0,

    /// <summary>处理中。</summary>
    InProgress = 1,

    /// <summary>等待员工补充。</summary>
    WaitingUser = 2,

    /// <summary>等待服务商。</summary>
    WaitingVendor = 3,

    /// <summary>待确认（处理完成，等员工确认）。</summary>
    PendingConfirm = 4,

    /// <summary>已关闭。</summary>
    Closed = 5,
}

/// <summary>工单时间线事件类型。</summary>
public enum TicketEventType
{
    /// <summary>创建工单。</summary>
    Created = 0,

    /// <summary>留言 / 回复（员工或处理人）。</summary>
    Comment = 1,

    /// <summary>员工补充信息。</summary>
    Supplement = 2,

    /// <summary>分配负责人。</summary>
    Assigned = 3,

    /// <summary>状态变更。</summary>
    StatusChanged = 4,

    /// <summary>优先级变更。</summary>
    PriorityChanged = 5,

    /// <summary>排查/处理记录（可为内部记录）。</summary>
    HandlingNote = 6,

    /// <summary>标记解决方案（含服务商工单号）。</summary>
    Resolution = 7,

    /// <summary>员工确认解决。</summary>
    Confirmed = 8,

    /// <summary>重新打开。</summary>
    Reopened = 9,

    /// <summary>关联重复问题。</summary>
    LinkedDuplicate = 10,
}

/// <summary>登录二维码会话状态。</summary>
public enum QrSessionStatus
{
    Pending = 0,
    Scanned = 1,
    Confirmed = 2,
    Expired = 3,
    Cancelled = 4,
}
