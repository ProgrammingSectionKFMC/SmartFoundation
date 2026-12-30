/*
    Tickets SLA activation. Safe to run more than once, single transaction.

    Run after publishing Tickets.V_TicketSLA, Tickets.TicketSLASync, Tickets.TicketSP and dbo.Masters_CRUD:
      sqlcmd -S <server> -d <database> -E -I -f 65001 -i Tickets_SLA.sql

    1. Link the MANAGESLAPOLICIES permission to the TicketAdmin page so it can be granted
       from the permissions screen. Nobody is granted it by this script.
    2. Start the SLA of tickets that are still open. Finished tickets are left as they are.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

INSERT INTO dbo.PermissionType (permissionTypeName_A, permissionTypeName_E, permissionTypeActive, RoleID_FK)
SELECT N'إدارة سياسات SLA', N'MANAGESLAPOLICIES', 1, 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.PermissionType WHERE permissionTypeName_E = N'MANAGESLAPOLICIES');

INSERT INTO dbo.DistributorPermissionType (permissionTypeID_FK, DistributorID_FK, distributorPermissionTypeStartDate, distributorPermissionTypeActive, permissionAuthLvl, entryDate)
SELECT pt.permissionTypeID, d.distributorID, GETDATE(), 1, 3, GETDATE()
FROM (SELECT TOP 1 distributorID FROM dbo.Distributor WHERE distributorCode = N'TKT-TADM' ORDER BY distributorID) d
CROSS JOIN (SELECT TOP 1 permissionTypeID FROM dbo.PermissionType WHERE permissionTypeName_E = N'MANAGESLAPOLICIES' ORDER BY permissionTypeID) pt
WHERE NOT EXISTS (SELECT 1 FROM dbo.DistributorPermissionType x WHERE x.permissionTypeID_FK = pt.permissionTypeID AND x.DistributorID_FK = d.distributorID);

DECLARE @ticketID BIGINT, @count INT = 0;
DECLARE openTickets CURSOR LOCAL STATIC FORWARD_ONLY FOR
    SELECT t.[ticketID]
    FROM [Tickets].[Ticket] t
    INNER JOIN [Tickets].[TicketStatus] s ON s.[ticketStatusID] = t.[ticketStatusID_FK]
    WHERE t.[ticketActive] = 1
      AND s.[ticketStatusCode] NOT IN (N'RESOLVED', N'CLOSED', N'REJECTED')
    ORDER BY t.[ticketID];

OPEN openTickets;
FETCH NEXT FROM openTickets INTO @ticketID;
WHILE @@FETCH_STATUS = 0
BEGIN
    EXEC [Tickets].[TicketSLASync] @ticketID = @ticketID, @entryData = N'SLA-SETUP', @hostName = N'Tickets_SLA.sql';
    SET @count += 1;
    FETCH NEXT FROM openTickets INTO @ticketID;
END
CLOSE openTickets;
DEALLOCATE openTickets;

COMMIT TRANSACTION;
PRINT CONCAT(N'Tickets SLA: ', @count, N' open tickets processed.');
