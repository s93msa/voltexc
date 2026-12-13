SET NOCOUNT ON;
-- Samma kolumner som RESTORE FILELISTONLY returnerar i SQL Server 2016 och senare
DECLARE @f TABLE (
    LogicalName nvarchar(128), PhysicalName nvarchar(260), [Type] char(1), FileGroupName nvarchar(128),
    Size numeric(20,0), MaxSize numeric(20,0), FileId bigint, CreateLSN numeric(25,0), DropLSN numeric(25,0),
    UniqueId uniqueidentifier, ReadOnlyLSN numeric(25,0), ReadWriteLSN numeric(25,0), BackupSizeInBytes bigint,
    SourceBlockSize int, FileGroupId int, LogGroupGUID uniqueidentifier, DifferentialBaseLSN numeric(25,0),
    DifferentialBaseGUID uniqueidentifier, IsReadOnly bit, IsPresent bit, TDEThumbprint varbinary(32),
    SnapshotUrl nvarchar(360)
);
INSERT @f EXEC (N'RESTORE FILELISTONLY FROM DISK = N''$(BackupFile)'' WITH FILE = $(Position)');
SELECT LogicalName, [Type] FROM @f ORDER BY FileId;
