using System;
using System.Data.SqlClient;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.Configuration;
using VOL.Core.Configuration;
using VOL.Core.Controllers.Basic;
using VOL.Core.Tenancy;

namespace VOL.WebApi;

public sealed partial class TenantGate
{
    private readonly RequestDelegate next;
    private readonly int tenant;
    private readonly string catalog;
    private readonly bool platformHost;
    private readonly string? fileRoot;

    internal static void VerifyLegacyDatabase(IConfiguration config)
    {
        if (!string.Equals(config["Connection:DBType"],"MsSql",StringComparison.OrdinalIgnoreCase)) return;
        using var db = new SqlConnection(AppSetting.DbConnectionString);
        if (db.ExecuteScalar<int>(@"SELECT COUNT(*) FROM sys.tables WHERE name IN ('Sys_TenantBinding','Sys_TenantMembership')") != 0)
            throw new InvalidOperationException("Tenant database requires explicit tenant configuration");
    }

    public static bool Enabled(IConfiguration config) => config.GetSection("Tenancy").Exists();

    public TenantGate(RequestDelegate next, IConfiguration config)
    {
        this.next = next;
        tenant = config.GetValue<int>("Tenancy:Id");
        platformHost = config.GetValue<bool>("Tenancy:PlatformHost");
        fileRoot = config["Tenancy:PrivateFiles"];
        if (fileRoot!=null && !System.IO.Path.IsPathFullyQualified(fileRoot))
            throw new InvalidOperationException("Use an absolute private file path");
        catalog = config["Tenancy:Catalog"] ?? throw new InvalidOperationException("Missing catalog");
        if (tenant <= 0 || AppSetting.UseRedis || config["Connection:DBType"] != "MsSql"
            || Environment.GetEnvironmentVariable("Secret__JWT") != AppSetting.Secret.JWT
            || AppSetting.Secret.JWT.Length < 32
            || Environment.GetEnvironmentVariable("Connection__DbConnectionString") != AppSetting.DbConnectionString)
            throw new InvalidOperationException("Require dedicated SQL Server, local cache and instance secrets");
        using var db = new SqlConnection(AppSetting.DbConnectionString);
        if (db.QuerySingle<int>("SELECT TenantId FROM dbo.Sys_TenantBinding WHERE Slot=1") != tenant)
            throw new InvalidOperationException("Tenant database mismatch");
    }

    public async Task InvokeAsync(HttpContext http)
    {
        var req = http.Request;
        var res = http.Response;
        res.Headers.CacheControl = "no-store";
        res.StatusCode = 403;
        if (req.Headers.ContainsKey("X-Tenant-Id") || req.Query.ContainsKey("tenantId")) return;
        using var db = new SqlConnection(catalog);
        await db.OpenAsync(http.RequestAborted);
        if (!await db.ExecuteScalarAsync<bool>("SELECT 1 FROM dbo.Sys_Tenant WHERE TenantId=@tenant AND Status='ACTIVE'", new { tenant })) return;
        var action = http.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        var path = req.Path.Value;
        if (path is "/api/user/login" or "/api/User/login" or "/api/User/getVierificationCode" && action != null)
        {
            if (action.ActionName=="Login" && !HttpMethods.IsPost(req.Method)) return;
            http.Items[typeof(TenantContext)] = null;
            try
            {
                res.StatusCode = 200;
                await next(http);
            }
            finally
            {
                http.Items.Remove(typeof(TenantContext));
                await db.ExecuteAsync(@"INSERT dbo.Sys_TenantAudit(TenantId,ActionName,Result,RequestId)
                    VALUES(@tenant,@operation,@result,@requestId)",
                    new { tenant,operation=action.ActionName,result=res.StatusCode,requestId=http.TraceIdentifier });
            }
            return;
        }
        if (http.User.Identity?.IsAuthenticated != true ||
            !int.TryParse(http.User.FindFirst("jti")?.Value, out int local))
        {
            res.StatusCode = 401;
            return;
        }
        using var data = new SqlConnection(AppSetting.DbConnectionString);
        var token = await data.QuerySingleOrDefaultAsync<string>(
            "SELECT Token FROM dbo.Sys_User WHERE User_Id=@local AND Enable=1", new { local });
        if (string.IsNullOrEmpty(token) || req.Headers.Authorization.ToString() != "Bearer " + token) return;
        var member = await db.QuerySingleOrDefaultAsync<Member>(@"SELECT m.MembershipId,m.UserId,m.Status,u.IsAdmin
            FROM dbo.Sys_TenantMembership m JOIN dbo.Sys_PlatformUser u ON u.UserId=m.UserId
            WHERE m.TenantId=@tenant AND m.LocalUserId=@local", new { tenant, local });
        if (member == null) return;
        var id = member.MembershipId;
        var key = new { tenant, id };
        if (member.Status == "INVITED" && path == "/api/tenant/accept" && HttpMethods.IsPost(req.Method))
        {
            if (await db.ExecuteAsync(@"UPDATE dbo.Sys_TenantMembership SET Status='ACTIVE',JoinedAt=SYSUTCDATETIME()
                WHERE TenantId=@tenant AND MembershipId=@id AND Status='INVITED'",key)==1) res.StatusCode=204;
            return;
        }
        if (member.Status != "ACTIVE") return;
        using var sets = await db.QueryMultipleAsync(@"
            SELECT BranchId FROM dbo.Sys_TenantUserBranch WHERE TenantId=@tenant AND MembershipId=@id;
            SELECT RoleName FROM dbo.Sys_MembershipRole WHERE TenantId=@tenant AND MembershipId=@id;
            SELECT DISTINCT g.Entity+'.'+g.ActionName FROM dbo.Sys_MembershipRole r
            JOIN dbo.Sys_TenantGrant g ON g.TenantId=r.TenantId AND g.RoleName=r.RoleName
            JOIN dbo.Sys_TenantModule m ON m.TenantId=g.TenantId AND m.Entity=g.Entity AND m.Enabled=1
            WHERE r.TenantId=@tenant AND r.MembershipId=@id;", key);
        var branches = (await sets.ReadAsync<int>()).ToArray();
        var roles = (await sets.ReadAsync<string>()).ToArray();
        var grants = (await sets.ReadAsync<string>()).ToArray();
        int? branch = null;
        if (req.Headers.TryGetValue("X-Branch-Id",out var header))
        {
            if (!int.TryParse(header,out var selected) || !branches.Contains(selected)) return;
            branch = selected;
        }
        var ctx = new TenantContext(tenant,member.UserId,local,id,branch,branches,roles,grants,
            http.TraceIdentifier,System.Diagnostics.Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier);
        http.Items[typeof(TenantContext)] = ctx;
        try
        {
            if (req.Path.StartsWithSegments("/api/tenant/files",out var suffix))
                await PrivateFile(http,ctx,suffix);
            else if (req.Path.StartsWithSegments("/api/tenant"))
                await Manage(http,db,ctx,member.IsAdmin && platformHost);
            else if (Allowed(action,ctx) && await SafeBody(req))
            {
                res.StatusCode = 200;
                await next(http);
            }
        }
        catch
        {
            if (!res.HasStarted) res.StatusCode=500;
            throw;
        }
        finally
        {
            http.Items.Remove(typeof(TenantContext));
            await db.ExecuteAsync(@"INSERT dbo.Sys_TenantAudit(TenantId,UserId,MembershipId,BranchId,ActionName,Entity,Result,RequestId)
                VALUES(@tenant,@UserId,@id,@BranchId,@operation,@entity,@result,@RequestId)",
                new { tenant,ctx.UserId,id,ctx.BranchId,operation=action?.ActionName ?? "Management",
                    entity=action?.ControllerName ?? "Tenant",result=res.StatusCode,ctx.RequestId });
        }
    }
    private sealed class Member
    {
        public int MembershipId {get;set;}
        public int UserId {get;set;}
        public bool IsAdmin {get;set;}
        public string Status {get;set;}
    }

    private static async Task<bool> SafeBody(HttpRequest request)
    {
        if (!request.HasJsonContentType() || request.ContentLength is null or > 1048576) return false;
        request.EnableBuffering();
        try
        {
            using var body = await JsonDocument.ParseAsync(request.Body);
            return Safe(body.RootElement);
        }
        catch (JsonException) { return false; }
        finally { request.Body.Position=0; }

        static bool Safe(JsonElement value) => value.ValueKind switch
        {
            JsonValueKind.Array => value.EnumerateArray().All(Safe),
            JsonValueKind.Object => value.EnumerateObject().All(p =>
                p.Name.Replace("_","").ToLowerInvariant() is not ("tenantid" or "branchid")
                && (!p.Name.Equals("export",StringComparison.OrdinalIgnoreCase) || p.Value.ValueKind==JsonValueKind.False)
                && Safe(p.Value)),
            _ => true
        };
    }

    private static bool Allowed(ControllerActionDescriptor action,TenantContext ctx)
    {
        var type = action?.MethodInfo.DeclaringType;
        if (type == null || !type.IsGenericType || type.GetGenericTypeDefinition()!=typeof(ApiBaseController<>)) return false;
        if (action.ActionName is not ("GetPageData" or "GetDetailPage" or "Add" or "Update" or "Del")) return false;
        if (action.ControllerName.StartsWith("Sys_",StringComparison.OrdinalIgnoreCase)) return false;
        return ctx.Permissions.Contains(action.ControllerName+"."+action.ActionName);
    }
}
