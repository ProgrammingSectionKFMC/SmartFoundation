/*
    Tickets: add the six job permissions. Safe to run more than once, single transaction.

    Run after publishing Tickets.V_PermissionAction, Tickets.ft_UserTicketRelation,
    dbo.ft_UserPagePermissions, Tickets.TicketSP, Tickets.TicketDrawerDL and dbo.Masters_CRUD:
      sqlcmd -S <server> -d <database> -E -I -f 65001 -i Tickets_SixPermissions.sql

    The permissions become available in the permissions screen. Nobody is granted anything and
    the old permissions keep working. Move the existing grants with Tickets_MovePermissionGrants.sql.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @groups TABLE (distributorCode NVARCHAR(50), name_E NVARCHAR(200), name_A NVARCHAR(200));
INSERT INTO @groups (distributorCode, name_E, name_A) VALUES
    (N'TKT-TLIST', N'TICKETS_CREATE',    N'رفع التذاكر'),
    (N'TKT-TLIST', N'TICKETS_WORK',      N'تنفيذ العمل'),
    (N'TKT-TLIST', N'TICKETS_SUPERVISE', N'الإشراف'),
    (N'TKT-TLIST', N'TICKETS_QUALITY',   N'مراجعة الجودة'),
    (N'TKT-TADM',  N'TICKETS_ARBITRATE', N'قرار التحكيم'),
    (N'TKT-TADM',  N'TICKETS_SETTINGS',  N'إعدادات التذاكر');

IF EXISTS (SELECT 1 FROM @groups g WHERE NOT EXISTS (SELECT 1 FROM dbo.Distributor d WHERE d.distributorCode = g.distributorCode))
    THROW 50001, N'TKT-TLIST or TKT-TADM distributor is missing. Run Tickets_SeedData.sql first.', 1;

INSERT INTO dbo.PermissionType (permissionTypeName_A, permissionTypeName_E, permissionTypeActive, RoleID_FK)
SELECT g.name_A, g.name_E, 1, 1
FROM @groups g
WHERE NOT EXISTS (SELECT 1 FROM dbo.PermissionType pt WHERE pt.permissionTypeName_E = g.name_E);

INSERT INTO dbo.DistributorPermissionType
    (permissionTypeID_FK, DistributorID_FK, distributorPermissionTypeStartDate, distributorPermissionTypeActive, permissionAuthLvl, entryDate)
SELECT pt.permissionTypeID, d.distributorID, GETDATE(), 1, 3, GETDATE()
FROM @groups g
CROSS APPLY (SELECT TOP 1 distributorID FROM dbo.Distributor WHERE distributorCode = g.distributorCode ORDER BY distributorID) d
CROSS APPLY (SELECT TOP 1 permissionTypeID FROM dbo.PermissionType WHERE permissionTypeName_E = g.name_E ORDER BY permissionTypeID) pt
WHERE NOT EXISTS (SELECT 1 FROM dbo.DistributorPermissionType x
                  WHERE x.permissionTypeID_FK = pt.permissionTypeID AND x.DistributorID_FK = d.distributorID);

PRINT CONCAT(N'Six ticket permissions: ', @@ROWCOUNT, N' linked to their pages.');
COMMIT TRANSACTION;
