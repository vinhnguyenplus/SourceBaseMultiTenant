SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
IF DB_NAME() IN ('master','model','msdb','tempdb','VP_App') THROW 51000,'Use a dedicated catalog',1;
IF OBJECT_ID('dbo.Sys_Tenant') IS NOT NULL RETURN;
IF EXISTS(SELECT 1 FROM sys.tables) THROW 51001,'Expected empty catalog',1;
BEGIN TRAN;
CREATE TABLE dbo.Sys_Tenant(
 TenantId int IDENTITY PRIMARY KEY, Code varchar(48) NOT NULL UNIQUE, Name nvarchar(150) NOT NULL,
 Origin varchar(240) NOT NULL UNIQUE, Description nvarchar(500), Logo nvarchar(500), ContactName nvarchar(100),
 Email nvarchar(200), Phone varchar(32), Address nvarchar(300), TaxCode varchar(50),
 Timezone varchar(64), Locale varchar(24), Currency varchar(3), Settings nvarchar(max),
 Status varchar(12) NOT NULL DEFAULT 'PENDING' CHECK(Status IN ('PENDING','ACTIVE','SUSPENDED','INACTIVE','ARCHIVED')),
 CreatedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(),CreatedBy int NOT NULL,UpdatedAt datetime2,UpdatedBy int);
CREATE TABLE dbo.Sys_PlatformUser(UserId int PRIMARY KEY, IsAdmin bit NOT NULL DEFAULT 0);
CREATE TABLE dbo.Sys_TenantMembership(
 MembershipId int IDENTITY PRIMARY KEY,TenantId int NOT NULL REFERENCES dbo.Sys_Tenant,
 UserId int NOT NULL REFERENCES dbo.Sys_PlatformUser,LocalUserId int NOT NULL,
 Status varchar(12) NOT NULL CHECK(Status IN ('INVITED','ACTIVE','SUSPENDED','REMOVED')),
 IsDefault bit NOT NULL DEFAULT 0, JoinedAt datetime2,InvitedBy int,
 UNIQUE(TenantId,UserId), UNIQUE(TenantId,LocalUserId), UNIQUE(TenantId,MembershipId));
CREATE UNIQUE INDEX OneDefault ON dbo.Sys_TenantMembership(UserId) WHERE IsDefault=1;
CREATE TABLE dbo.Sys_TenantBranch(TenantId int NOT NULL REFERENCES dbo.Sys_Tenant,BranchId int IDENTITY,Name nvarchar(120) NOT NULL,PRIMARY KEY(TenantId,BranchId));
CREATE TABLE dbo.Sys_TenantUserBranch(TenantId int NOT NULL,MembershipId int NOT NULL,BranchId int NOT NULL,
 PRIMARY KEY(TenantId,MembershipId,BranchId),FOREIGN KEY(TenantId,MembershipId) REFERENCES dbo.Sys_TenantMembership(TenantId,MembershipId),
 FOREIGN KEY(TenantId,BranchId) REFERENCES dbo.Sys_TenantBranch);
CREATE TABLE dbo.Sys_TenantRole(TenantId int NOT NULL REFERENCES dbo.Sys_Tenant,RoleName varchar(64) NOT NULL,PRIMARY KEY(TenantId,RoleName));
CREATE TABLE dbo.Sys_MembershipRole(TenantId int NOT NULL,MembershipId int NOT NULL,RoleName varchar(64) NOT NULL,
 PRIMARY KEY(TenantId,MembershipId,RoleName),FOREIGN KEY(TenantId,MembershipId) REFERENCES dbo.Sys_TenantMembership(TenantId,MembershipId),
 FOREIGN KEY(TenantId,RoleName) REFERENCES dbo.Sys_TenantRole);
CREATE TABLE dbo.Sys_TenantGrant(TenantId int NOT NULL,RoleName varchar(64) NOT NULL,Entity varchar(100) NOT NULL,ActionName varchar(32) NOT NULL,
 PRIMARY KEY(TenantId,RoleName,Entity,ActionName),FOREIGN KEY(TenantId,RoleName) REFERENCES dbo.Sys_TenantRole);
CREATE TABLE dbo.Sys_ModuleTemplate(App varchar(80) NOT NULL,Entity varchar(100) NOT NULL,Version int NOT NULL CHECK(Version>0),
 Definition nvarchar(max) NOT NULL,PRIMARY KEY(Entity,Version));
CREATE TABLE dbo.Sys_TenantModule(TenantId int NOT NULL REFERENCES dbo.Sys_Tenant,Entity varchar(100) NOT NULL,
 Version int NOT NULL,Enabled bit NOT NULL DEFAULT 0,OverrideJson nvarchar(max),PRIMARY KEY(TenantId,Entity),
 FOREIGN KEY(Entity,Version) REFERENCES dbo.Sys_ModuleTemplate);
CREATE TABLE dbo.Sys_TenantAudit(Id bigint IDENTITY PRIMARY KEY,TenantId int NOT NULL,UserId int,MembershipId int,BranchId int,
 ActionName nvarchar(128) NOT NULL,Entity nvarchar(100),RecordId nvarchar(100),Result int NOT NULL,
 RequestId nvarchar(128) NOT NULL,OccurredAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
DENY UPDATE, DELETE ON dbo.Sys_TenantAudit TO public;
DENY DELETE ON dbo.Sys_Tenant TO public;
COMMIT;
