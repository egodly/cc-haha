namespace Intranet.Portal.Api.Contracts;

// ---------- 通用 ----------
public record UserSummary(long Id, string Name, string? EmployeeNo, string? DepartmentName, UserRole Role, bool IsPlatformAdmin = false);

public record AttachmentDto(long Id, string FileName, string ContentType, long Size, string Url);

// ---------- 鉴权 / 扫码登录 ----------
public record QrCreateRequest(EntryChannel Channel = EntryChannel.Desktop, string? DeviceInfo = null);
public record QrCreateResponse(string Token, DateTimeOffset ExpiresAt, int PollIntervalMs = 1500);
public record QrStatusResponse(QrSessionStatus Status);
/// <summary>电脑端确认后凭 token 换取访问令牌。</summary>
public record QrExchangeResponse(string AccessToken, DateTimeOffset ExpiresAt, UserSummary User);

/// <summary>小程序凭 code 登录（换取 openId）；开发环境可直接传 openId。</summary>
public record WeChatLoginRequest(string? Code = null, string? OpenId = null);
public record WeChatLoginResponse(bool NeedBinding, string? AccessToken, DateTimeOffset? ExpiresAt, UserSummary? User);

/// <summary>员工申请绑定身份（首次使用，需指定租户，待管理员审核）。</summary>
public record BindRequest(string TenantCode, string Name, string? EmployeeNo, string? Email, string? Phone, long? DepartmentId, string? OpenId = null);

/// <summary>管理员/处理人员的账号密码登录（兜底，需指定租户）。</summary>
public record PasswordLoginRequest(string TenantCode, string Account, string Password, EntryChannel Channel = EntryChannel.Desktop);

public record TokenResponse(string AccessToken, DateTimeOffset ExpiresAt, UserSummary User);

// ---------- 平台 / 租户（平台管理员） ----------
public record TenantDto(long Id, string Code, string Name, bool IsActive, DateTimeOffset CreatedAt);
/// <summary>创建租户，同时创建其首位管理员账号。</summary>
public record CreateTenantRequest(string Code, string Name, string AdminAccount, string AdminPassword, string? AdminName = null);

// ---------- 工单 ----------
public record CreateTicketRequest(
    TicketType Type,
    string Description,
    string? Title = null,
    ImpactLevel Impact = ImpactLevel.Normal,
    EntryChannel Channel = EntryChannel.Desktop,
    string? PageUrl = null,
    string? PageTitle = null,
    Dictionary<string, string?>? ExtraFields = null,
    List<long>? AttachmentIds = null);

public record TicketListItem(
    long Id, string Code, string Title, TicketType Type, TicketStatus Status,
    TicketPriority Priority, ImpactLevel Impact, EntryChannel Channel,
    UserSummary Reporter, UserSummary? Assignee,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public record TicketEventDto(
    long Id, TicketEventType Type, UserSummary Author, string? Content,
    TicketStatus? FromStatus, TicketStatus? ToStatus, bool IsInternal,
    DateTimeOffset CreatedAt, List<AttachmentDto> Attachments);

public record TicketDetailDto(
    long Id, string Code, string Title, TicketType Type, string Description,
    TicketStatus Status, TicketPriority Priority, ImpactLevel Impact, EntryChannel Channel,
    UserSummary Reporter, UserSummary? Assignee, string? DepartmentName,
    string? VendorTicketNo, string? Resolution, string? PageUrl, string? PageTitle,
    long? DuplicateOfId, Dictionary<string, string?> ExtraFields,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    DateTimeOffset? ResolvedAt, DateTimeOffset? ClosedAt,
    List<AttachmentDto> Attachments, List<TicketEventDto> Events);

/// <summary>新增留言/回复/补充/处理记录。</summary>
public record AddEventRequest(
    string Content,
    bool IsInternal = false,
    TicketEventType Type = TicketEventType.Comment,
    List<long>? AttachmentIds = null);

public record AssignRequest(long AssigneeId, TicketPriority? Priority = null);

/// <summary>状态流转（处理人/管理员）。可附解决方案与服务商工单号。</summary>
public record ChangeStatusRequest(
    TicketStatus Status,
    string? Note = null,
    string? Resolution = null,
    string? VendorTicketNo = null);

public record ReopenRequest(string? Reason = null);
public record LinkDuplicateRequest(long PrimaryTicketId);
public record SetPriorityRequest(TicketPriority Priority);

// ---------- 管理 ----------
public record InviteUserRequest(string Name, string? EmployeeNo, string? Email, long? DepartmentId, UserRole Role = UserRole.Employee);
public record SetRoleRequest(UserRole Role);
public record UserAdminDto(long Id, string Name, string? EmployeeNo, string? Email, string? DepartmentName, UserRole Role, UserStatus Status, DateTimeOffset CreatedAt);

// ---------- 统计 ----------
public record StatusCount(TicketStatus Status, int Count);
public record TypeCount(TicketType Type, int Count);
public record StatsOverviewDto(
    int Total,
    int Open,
    int Unresolved,
    int DuplicateGroups,
    double AvgResolveHours,
    List<StatusCount> ByStatus,
    List<TypeCount> ByType);
