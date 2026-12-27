-- Pilot only. Use an isolated staging catalog with dbo.MES_Customer, a reviewed
-- #CustomerMap(CustomerID uniqueidentifier PRIMARY KEY,TenantId int NOT NULL)
-- and #Targets(TenantId int PRIMARY KEY,DbName sysname UNIQUE NOT NULL).
-- No source deletes, no token or account transfer. One SQL Server instance.
SET XACT_ABORT ON;
IF DB_NAME() NOT LIKE 'VOL[_]MTStage[_]%' AND DB_NAME() NOT LIKE 'VOL[_]MTTest[_]%'
 THROW 51100,'Use a restored staging copy only',1;
IF @@TRANCOUNT<>0 THROW 51101,'Run in a separate connection',1;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN TRY
 BEGIN TRAN;
 IF EXISTS(SELECT 1 FROM dbo.MES_Customer c FULL JOIN #CustomerMap m ON m.CustomerID=c.CustomerID
  LEFT JOIN #Targets t ON t.TenantId=m.TenantId WHERE c.CustomerID IS NULL OR t.DbName IS NULL)
  THROW 51102,'Missing or orphan mapping',1;
 IF EXISTS(SELECT 1 FROM #Targets WHERE DbName=DB_NAME() OR DbName IN('VP_App','master','msdb','model','tempdb')
  OR DB_ID(DbName) IS NULL OR TenantId<=0) THROW 51103,'Invalid target',1;
 DECLARE @id int,@db sysname,@sql nvarchar(max),@count bigint=0,@actual bigint;
 DECLARE targets CURSOR LOCAL FAST_FORWARD FOR SELECT TenantId,DbName FROM #Targets ORDER BY TenantId;
 OPEN targets;
 FETCH NEXT FROM targets INTO @id,@db;
 WHILE @@FETCH_STATUS=0
 BEGIN
  SET @sql=N'
   IF NOT EXISTS(SELECT 1 FROM '+QUOTENAME(@db)+N'.dbo.Sys_TenantBinding WHERE Slot=1 AND TenantId=@id)
    THROW 51104,''Wrong tenant database'',1;
   INSERT '+QUOTENAME(@db)+N'.dbo.MES_Customer
    (CustomerID,CustomerName,ContactPerson,ContactPhone,Email,Address,CustomerType,CreditRating,BusinessScope,Remarks,CreateID,Creator,CreateDate,ModifyID,Modifier,ModifyDate)
    SELECT c.CustomerID,c.CustomerName,c.ContactPerson,c.ContactPhone,c.Email,c.Address,c.CustomerType,c.CreditRating,c.BusinessScope,c.Remarks,c.CreateID,c.Creator,c.CreateDate,c.ModifyID,c.Modifier,c.ModifyDate
    FROM dbo.MES_Customer c JOIN #CustomerMap m ON m.CustomerID=c.CustomerID AND m.TenantId=@id
    WHERE NOT EXISTS(SELECT 1 FROM '+QUOTENAME(@db)+N'.dbo.MES_Customer d WHERE d.CustomerID=c.CustomerID);
   SELECT @n=COUNT_BIG(*) FROM '+QUOTENAME(@db)+N'.dbo.MES_Customer;
   IF @n<>(SELECT COUNT_BIG(*) FROM #CustomerMap WHERE TenantId=@id) OR EXISTS(
     SELECT c.* FROM dbo.MES_Customer c JOIN #CustomerMap m ON m.CustomerID=c.CustomerID WHERE m.TenantId=@id
     EXCEPT SELECT * FROM '+QUOTENAME(@db)+N'.dbo.MES_Customer)
    THROW 51105,''Reconciliation failed'',1;';
  EXEC sys.sp_executesql @sql,N'@id int,@n bigint OUTPUT',@id,@actual OUTPUT;
  SET @count+=@actual;
  FETCH NEXT FROM targets INTO @id,@db;
 END;
 CLOSE targets;
 DEALLOCATE targets;
 IF @count<>(SELECT COUNT_BIG(*) FROM dbo.MES_Customer) THROW 51106,'Count mismatch',1;
 COMMIT;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
