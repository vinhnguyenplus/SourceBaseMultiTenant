using System;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Microsoft.AspNetCore.Http;
using VOL.Core.Tenancy;

namespace VOL.WebApi;

public sealed partial class TenantGate
{
    private static async Task Manage(HttpContext http, SqlConnection db,TenantContext ctx,bool platform)
    {
        var req=http.Request;
        var res=http.Response;
        int tenant=ctx.TenantId;
        bool admin=ctx.Roles.Contains("ADMIN");
        var key=new {tenant,ctx.UserId};
        if (req.Path=="/api/tenant/context" && HttpMethods.IsGet(req.Method))
        {
            var choices=await db.QueryAsync(@"SELECT t.TenantId,t.Name,t.Logo,t.Origin,m.IsDefault,r.RoleName
                FROM dbo.Sys_Tenant t JOIN dbo.Sys_TenantMembership m ON t.TenantId=m.TenantId
                LEFT JOIN dbo.Sys_MembershipRole r ON r.MembershipId=m.MembershipId AND r.TenantId=t.TenantId
                WHERE m.UserId=@UserId AND t.Status='ACTIVE' AND m.Status='ACTIVE'",key);
            var tenants=platform ? await db.QueryAsync(@"SELECT t.*,
                (SELECT COUNT(*) FROM dbo.Sys_TenantMembership WHERE TenantId=t.TenantId AND Status='ACTIVE') Users,
                (SELECT COUNT(*) FROM dbo.Sys_TenantBranch WHERE TenantId=t.TenantId) Branches,
                (SELECT COUNT(*) FROM dbo.Sys_TenantModule WHERE TenantId=t.TenantId AND Enabled=1) Modules
                FROM dbo.Sys_Tenant t") : null;
            var members=admin || platform ? await db.QueryAsync(@"SELECT m.MembershipId,m.UserId,m.LocalUserId,m.Status,r.RoleName
                FROM dbo.Sys_TenantMembership m LEFT JOIN dbo.Sys_MembershipRole r ON r.MembershipId=m.MembershipId
                WHERE m.TenantId=@tenant",key) : null;
            var branches=await db.QueryAsync(@"SELECT b.BranchId,b.Name FROM dbo.Sys_TenantBranch b
                WHERE b.TenantId=@tenant AND (@admin=1 OR EXISTS(SELECT 1 FROM dbo.Sys_TenantUserBranch a
                WHERE a.TenantId=b.TenantId AND a.BranchId=b.BranchId AND a.MembershipId=@MembershipId))",
                new {tenant,admin=admin||platform,ctx.MembershipId});
            var modules=await db.QueryAsync(@"SELECT m.Entity,m.Version,m.Enabled,m.OverrideJson,t.Definition
                FROM dbo.Sys_TenantModule m JOIN dbo.Sys_ModuleTemplate t ON t.Entity=m.Entity AND t.Version=m.Version
                WHERE m.TenantId=@tenant AND (m.Enabled=1 OR @admin=1)",new {tenant,admin=admin||platform});
            var settings=await db.ExecuteScalarAsync<string>("SELECT Settings FROM dbo.Sys_Tenant WHERE TenantId=@tenant",key);
            res.StatusCode=200;
            await res.WriteAsJsonAsync(new {ctx,choices,platform,tenants,members,modules,settings,branches});
            return;
        }
        if (req.Path!="/api/tenant/manage" || !HttpMethods.IsPost(req.Method) || req.ContentLength is null or > 65536) return;
        var input=await req.ReadFromJsonAsync<Change>();
        if(input==null) return;
        var target=platform && input.Target>0 ? input.Target : tenant;
        var args=new {tenant,target,ctx.UserId,ctx.MembershipId,input.Name,input.Code,input.Origin,input.Status,input.Member,
            input.Account,input.Local,input.Role,input.Entity,input.Version,input.Enabled,input.Json,input.Branch,
            input.Description,input.Logo,input.ContactName,input.Email,input.Phone,input.Address,input.TaxCode,input.Timezone,input.Locale,input.Currency};
        using var tx=db.BeginTransaction(System.Data.IsolationLevel.Serializable);
        string sql;
        switch(input.Operation)
        {
            case "create" when platform && Uri.TryCreate(input.Origin,UriKind.Absolute,out var uri)
                && uri.Scheme=="https" && uri.GetLeftPart(UriPartial.Authority)==input.Origin && uri.UserInfo=="":
                sql=@"INSERT dbo.Sys_Tenant(Code,Name,Origin,CreatedBy) VALUES(@Code,@Name,@Origin,@UserId);
                    DECLARE @new int=SCOPE_IDENTITY();
                    INSERT dbo.Sys_TenantRole SELECT @new,r FROM (VALUES('ADMIN'),('STAFF'),('VIEWER')) v(r)";
                break;
            case "status" when platform && target!=tenant:
                sql="UPDATE dbo.Sys_Tenant SET Status=@Status,UpdatedBy=@UserId,UpdatedAt=SYSUTCDATETIME() WHERE TenantId=@target AND Status<>'ARCHIVED'";
                break;
            case "profile" when platform:
                sql=@"UPDATE dbo.Sys_Tenant SET Name=@Name,Description=@Description,Logo=@Logo,ContactName=@ContactName,
                    Email=@Email,Phone=@Phone,Address=@Address,TaxCode=@TaxCode,Timezone=@Timezone,Locale=@Locale,
                    Currency=@Currency,UpdatedBy=@UserId,UpdatedAt=SYSUTCDATETIME() WHERE TenantId=@target";
                break;
            case "invite" when platform && input.Local>0 && input.Account>0:
                sql=@"IF EXISTS(SELECT 1 FROM dbo.Sys_PlatformUser WHERE UserId=@Account AND IsAdmin=1) RETURN;
                    IF NOT EXISTS(SELECT 1 FROM dbo.Sys_PlatformUser WHERE UserId=@Account)
                    INSERT dbo.Sys_PlatformUser(UserId) VALUES(@Account);
                    INSERT dbo.Sys_TenantMembership(TenantId,UserId,LocalUserId,Status,InvitedBy)
                    VALUES(@target,@Account,@Local,'INVITED',@UserId);
                    INSERT dbo.Sys_MembershipRole VALUES(@target,SCOPE_IDENTITY(),@Role)";
                break;
            case "membership" when (admin || platform) && input.Status is "ACTIVE" or "SUSPENDED" or "REMOVED":
                sql=@"UPDATE dbo.Sys_TenantMembership SET Status=@Status,IsDefault=0 WHERE TenantId=@tenant AND MembershipId=@Member
                    AND UserId<>@UserId AND Status IN ('ACTIVE','SUSPENDED')
                    AND UserId NOT IN (SELECT UserId FROM dbo.Sys_PlatformUser WHERE IsAdmin=1)";
                break;
            case "role" when admin || platform:
                sql=@"UPDATE dbo.Sys_MembershipRole SET RoleName=@Role WHERE TenantId=@tenant AND MembershipId=@Member
                    AND MembershipId<>@MembershipId AND MembershipId IN
                    (SELECT MembershipId FROM dbo.Sys_TenantMembership WHERE TenantId=@tenant AND UserId IN
                    (SELECT UserId FROM dbo.Sys_PlatformUser WHERE IsAdmin=0))";
                break;
            case "default":
                sql=@"UPDATE dbo.Sys_TenantMembership SET IsDefault=0 WHERE UserId=@UserId;
                    UPDATE dbo.Sys_TenantMembership SET IsDefault=1 WHERE MembershipId=@MembershipId AND Status='ACTIVE'";
                break;
            case "branch" when admin || platform:
                sql="INSERT dbo.Sys_TenantBranch(TenantId,Name) VALUES(@tenant,@Name)";
                break;
            case "assignBranch" when admin || platform:
                sql=input.Enabled ? "INSERT dbo.Sys_TenantUserBranch VALUES(@tenant,@Member,@Branch)" :
                    "DELETE dbo.Sys_TenantUserBranch WHERE TenantId=@tenant AND MembershipId=@Member AND BranchId=@Branch";
                break;
            case "settings" when admin || platform:
                sql="UPDATE dbo.Sys_Tenant SET Settings=@Json,UpdatedAt=SYSUTCDATETIME(),UpdatedBy=@UserId WHERE TenantId=@tenant";
                break;
            case "publish" when platform:
                sql="INSERT dbo.Sys_ModuleTemplate VALUES(@Name,@Entity,@Version,@Json)";
                break;
            case "assign" when platform:
                sql=@"IF EXISTS(SELECT 1 FROM dbo.Sys_TenantModule WHERE TenantId=@target AND Entity=@Entity)
                    UPDATE dbo.Sys_TenantModule SET Version=@Version,Enabled=@Enabled WHERE TenantId=@target AND Entity=@Entity
                    AND (OverrideJson IS NULL OR Version=@Version)
                    ELSE INSERT dbo.Sys_TenantModule VALUES(@target,@Entity,@Version,@Enabled,NULL)";
                break;
            case "customize" when admin:
                sql=@"UPDATE dbo.Sys_TenantModule SET OverrideJson=@Json WHERE TenantId=@tenant AND Entity=@Entity
                    AND Version=@Version AND Enabled=1";
                break;
            case "grant" when platform:
                sql=input.Enabled ? "INSERT dbo.Sys_TenantGrant VALUES(@target,@Role,@Entity,@Name)" :
                    "DELETE dbo.Sys_TenantGrant WHERE TenantId=@target AND RoleName=@Role AND Entity=@Entity AND ActionName=@Name";
                break;
            default: return;
        }
        if(input.Json!=null)
        {
            using var json=System.Text.Json.JsonDocument.Parse(input.Json);
            if(json.RootElement.ValueKind!=System.Text.Json.JsonValueKind.Object) return;
        }
        if(await db.ExecuteAsync(sql,args,tx)<1) { res.StatusCode=409; return; }
        await db.ExecuteAsync(@"INSERT dbo.Sys_TenantAudit(TenantId,UserId,MembershipId,ActionName,Entity,Result,RequestId)
            VALUES(@target,@UserId,@MembershipId,@Operation,@Entity,204,@RequestId)",
            new {target,ctx.UserId,ctx.MembershipId,input.Operation,input.Entity,ctx.RequestId},tx);
        tx.Commit();
        res.StatusCode=204;
    }

    private sealed record Change(string Operation,int Target,string Name,string Code,string Origin,string Status,
        int Member,int Account,int Local,string Role,string Entity,int Version,bool Enabled,string Json,int Branch,
        string Description,string Logo,string ContactName,string Email,string Phone,string Address,string TaxCode,string Timezone,string Locale,string Currency);
}
