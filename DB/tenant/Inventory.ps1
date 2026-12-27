param([string]$Server='.\SQLEXPRESS',[string]$Database='VP_App',[string]$Output='tenant-inventory.csv')
$ErrorActionPreference='Stop'
$builder=[System.Data.SqlClient.SqlConnectionStringBuilder]::new()
$builder['Data Source']=$Server
$builder['Initial Catalog']=$Database
$builder['Integrated Security']=$true
$db=[System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
try {
 $db.Open()
 $cmd=$db.CreateCommand()
 $cmd.CommandText=@'
SELECT SCHEMA_NAME(t.schema_id) AS SchemaName,t.name AS TableName,
 (SELECT SUM(p.rows) FROM sys.partitions p WHERE p.object_id=t.object_id AND p.index_id IN(0,1)) AS ApproxRows,
 STUFF((SELECT ','+c.name FROM sys.indexes i JOIN sys.index_columns k ON k.object_id=i.object_id AND k.index_id=i.index_id
 JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id
 WHERE i.object_id=t.object_id AND i.is_primary_key=1 ORDER BY k.key_ordinal FOR XML PATH('')),1,1,'') AS PrimaryKeyColumns,
 'UNMAPPED' AS Scope,'' AS MappingRule,'' AS OwnerApproval
FROM sys.tables t ORDER BY 1,2
'@
 $table=[System.Data.DataTable]::new()
 $table.Load($cmd.ExecuteReader())
 $table | Export-Csv -Path $Output -NoClobber -NoTypeInformation -Encoding utf8
 Write-Output "$($table.Rows.Count) tables. UNMAPPED. Migration blocked."
} finally { $db.Dispose() }
