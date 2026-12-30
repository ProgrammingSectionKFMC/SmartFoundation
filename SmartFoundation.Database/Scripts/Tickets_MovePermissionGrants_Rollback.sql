/*
    Undo Tickets_MovePermissionGrants.sql: old grants and permissions become active again, and the
    grants that script created are deactivated. Job permissions granted by hand are not touched.
      sqlcmd -S <server> -d <database> -E -I -f 65001 -i Tickets_MovePermissionGrants_Rollback.sql
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @tag NVARCHAR(20) = N'tkt-six-permissions';
DECLARE @mark NVARCHAR(30) = N' | ' + @tag;
DECLARE @n INT;
BEGIN TRANSACTION;

UPDATE dbo.DistributorPermissionType
SET distributorPermissionTypeActive = 1, hostName = NULLIF(REPLACE(hostName, @mark, N''), N'')
WHERE distributorPermissionTypeActive = 0 AND hostName LIKE N'%' + @mark;
SET @n = @@ROWCOUNT;
PRINT CONCAT(N'Old permissions restored: ', @n);

UPDATE dbo.Permission
SET permissionActive = 1, permissionNote = NULLIF(REPLACE(permissionNote, @mark, N''), N'')
WHERE permissionActive = 0 AND permissionNote LIKE N'%' + @mark;
SET @n = @@ROWCOUNT;
PRINT CONCAT(N'Old grants restored: ', @n);

UPDATE dbo.Permission SET permissionActive = 0
WHERE permissionActive = 1 AND entryData = @tag;
SET @n = @@ROWCOUNT;
PRINT CONCAT(N'Moved grants deactivated: ', @n);

COMMIT TRANSACTION;
