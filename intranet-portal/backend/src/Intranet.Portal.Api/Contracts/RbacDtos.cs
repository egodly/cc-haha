namespace Intranet.Portal.Api.Contracts;

// ---------- 模块 / 权限 / 角色（RBAC 地基） ----------

public record ModuleDto(string Code, string Name, bool IsSystem, int SortOrder, bool IsEnabled);
public record ToggleModuleRequest(bool IsEnabled);

public record PermissionDto(string Code, string Name, string ModuleCode);

public record RoleDto(long Id, string Code, string Name, bool IsSystem, List<string> PermissionCodes, int UserCount);
public record CreateRoleRequest(string Name, List<string> PermissionCodes);
public record UpdateRoleRequest(string Name, List<string> PermissionCodes);

/// <summary>覆盖式设置一个用户的角色分配（多选）。</summary>
public record SetUserRolesRequest(List<long> RoleIds);
public record UserRolesDto(long UserId, List<RoleDto> Roles);
