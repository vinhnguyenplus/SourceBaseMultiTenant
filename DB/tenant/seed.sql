SET QUOTED_IDENTIFIER ON;
IF DB_NAME() NOT LIKE 'VOL[_]MTTest[_]%' THROW 51004,'Test only',1;
SET XACT_ABORT ON;
BEGIN TRAN;
INSERT dbo.Sys_PlatformUser VALUES(1,1),(2,0),(3,0),(4,0),(5,0),(6,0);
INSERT dbo.Sys_Tenant(Code,Name,Origin,Status,CreatedBy) VALUES('A','Tenant A','https://a.example.test','ACTIVE',1),('B','Tenant B','https://b.example.test','ACTIVE',1);
INSERT dbo.Sys_TenantMembership(TenantId,UserId,LocalUserId,Status,JoinedAt)
 SELECT t,u,u,'ACTIVE',SYSUTCDATETIME() FROM (VALUES(1,1),(1,2),(2,3),(1,4),(2,5),(1,6),(2,6)) m(t,u);
INSERT dbo.Sys_TenantBranch VALUES(1,'A1'),(1,'A2'),(2,'B1');
INSERT dbo.Sys_TenantUserBranch SELECT TenantId,MembershipId,TenantId*2-1 FROM dbo.Sys_TenantMembership;
INSERT dbo.Sys_TenantRole SELECT TenantId,r FROM dbo.Sys_Tenant CROSS JOIN (VALUES('ADMIN'),('STAFF'),('VIEWER')) v(r);
INSERT dbo.Sys_MembershipRole SELECT TenantId,MembershipId,CASE WHEN UserId IN (2,3) OR UserId=6 AND TenantId=1 THEN 'ADMIN' WHEN UserId=6 THEN 'VIEWER' ELSE 'STAFF' END FROM dbo.Sys_TenantMembership WHERE UserId<>1;
INSERT dbo.Sys_ModuleTemplate VALUES('Demo','MES_Customer',1,'{}');
INSERT dbo.Sys_TenantModule SELECT TenantId,'MES_Customer',1,1,NULL FROM dbo.Sys_Tenant;
INSERT dbo.Sys_TenantGrant SELECT TenantId,RoleName,'MES_Customer',a FROM dbo.Sys_TenantRole CROSS JOIN (VALUES('GetPageData'),('Add'),('Update'),('Del')) v(a) WHERE RoleName<>'VIEWER' OR a='GetPageData';
COMMIT;
