-- Run only on a new, single-customer database. SQLCMD variable TenantId.
SET XACT_ABORT ON;
DECLARE @id int=$(TenantId);
IF @id<=0 OR DB_NAME() IN ('master','model','msdb','tempdb','VP_App') OR OBJECT_ID('dbo.Sys_Tenant') IS NOT NULL THROW 51002,'Invalid target',1;
IF OBJECT_ID('dbo.Sys_TenantBinding') IS NULL
BEGIN
 CREATE TABLE dbo.Sys_TenantBinding(Slot int PRIMARY KEY CHECK(Slot=1),TenantId int NOT NULL CHECK(TenantId>0));
 INSERT dbo.Sys_TenantBinding VALUES(1,@id);
 DENY INSERT,UPDATE,DELETE ON dbo.Sys_TenantBinding TO public;
END;
IF NOT EXISTS(SELECT 1 FROM dbo.Sys_TenantBinding WHERE Slot=1 AND TenantId=@id) THROW 51003,'Wrong binding',1;
