using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;

namespace VOL.Core.Tenancy;

public sealed record TenantContext(int TenantId, int UserId, int LocalUserId, int MembershipId,
    int? BranchId, IReadOnlyList<int> Branches, IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions, string RequestId, string CorrelationId)
{
    public static TenantContext Require(HttpContext http) =>
        http?.Items[typeof(TenantContext)] as TenantContext
        ?? throw new UnauthorizedAccessException("Missing tenant context");
}
