-- Read only. Execute in the source database. Row counts are exact for each query.
SET NOCOUNT ON;
DECLARE @sql nvarchar(max)=N'';
SELECT @sql=@sql+N'SELECT N'''+REPLACE(QUOTENAME(SCHEMA_NAME(schema_id))+'.'+QUOTENAME(name),'''','''''')+
 N''' AS SourceTable,COUNT_BIG(*) AS ExactRows FROM '+QUOTENAME(SCHEMA_NAME(schema_id))+'.'+QUOTENAME(name)+N';'
FROM sys.tables;
EXEC sys.sp_executesql @sql;
SELECT name AS MissingPrimaryKey FROM sys.tables t WHERE NOT EXISTS
 (SELECT 1 FROM sys.indexes i WHERE i.object_id=t.object_id AND is_primary_key=1);
SELECT COUNT(*) AS MetadataRows FROM dbo.Sys_TableInfo;
SELECT COUNT(*) AS UnresolvedUsers FROM dbo.Sys_User;
SELECT 'BLOCKED: customer mapping, file ownership and relationship review required' AS Decision;
