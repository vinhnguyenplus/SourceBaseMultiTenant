using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using VOL.Core.Tenancy;

namespace VOL.WebApi;

public sealed partial class TenantGate
{
    // Personal attachments. Shared record files require a separate record-level ACL.
    private async Task PrivateFile(HttpContext http,TenantContext ctx,PathString suffix)
    {
        if (fileRoot == null) return;
        var req=http.Request;
        var res=http.Response;
        var dir=Path.Combine(fileRoot,ctx.TenantId.ToString(),ctx.MembershipId.ToString());
        if (HttpMethods.IsPost(req.Method) && !suffix.HasValue)
        {
            if (req.ContentLength is null or <=0 or >10485760 || req.ContentType!="application/octet-stream") return;
            Directory.CreateDirectory(dir);
            string id=Guid.NewGuid().ToString("N");
            string file=Path.Combine(dir,id);
            await using (var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                await req.Body.CopyToAsync(output,http.RequestAborted);
            res.StatusCode=201;
            await res.WriteAsJsonAsync(new {id});
            return;
        }
        if (suffix.Value?.Length!=33 || !Guid.TryParseExact(suffix.Value.Substring(1),"N",out var key)) return;
        var path=Path.Combine(dir,key.ToString("N"));
        if (!File.Exists(path)) { res.StatusCode=404; return; }
        if (HttpMethods.IsDelete(req.Method))
        {
            File.Delete(path);
            res.StatusCode=204;
        }
        else if (HttpMethods.IsGet(req.Method))
        {
            res.StatusCode=200;
            res.ContentType="application/octet-stream";
            res.Headers.ContentDisposition="attachment";
            res.Headers.XContentTypeOptions="nosniff";
            await res.SendFileAsync(path,http.RequestAborted);
        }
    }
}
