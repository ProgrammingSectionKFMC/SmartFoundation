/*
    Tickets: move existing grants from one permission per button to the six job permissions.
    Run after Tickets_SixPermissions.sql:
      sqlcmd -S <server> -d <database> -E -I -f 65001 -W -i Tickets_MovePermissionGrants.sql

    @apply = 0 (default) only prints the lists below and changes nothing.
    @apply = 1 grants and retires as described.

    Rules
      - A user gets a job permission automatically only when they already hold every action it opens,
        all with the same end date. Nobody is widened. Answering a clarification is not counted:
        any ticket permission opens it, and only the person or unit that was asked can use it.
      - Users who hold part of a permission are listed (list 2) and keep their old grants until it is
        decided. To approve one, add the user and permission to @approved, then run with @apply = 1.
      - An old grant is deactivated only when the user's job permissions cover it for as long.
      - An old permission leaves the permissions screen once no active grant uses it.
      - Nothing is deleted. Tickets_MovePermissionGrants_Rollback.sql undoes this script.
      - Grants to roles or units are not touched: the permission check reads direct user grants only.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @apply BIT = 0;

DECLARE @approved TABLE (userID BIGINT NOT NULL, groupName NVARCHAR(100) NOT NULL);
-- INSERT INTO @approved (userID, groupName) VALUES (123, N'TICKETS_WORK');

DECLARE @tag NVARCHAR(20) = N'tkt-six-permissions';
DECLARE @today DATE = CAST(GETDATE() AS DATE);
DECLARE @noEnd DATE = '9999-12-31';

IF EXISTS (SELECT 1 FROM @approved a WHERE NOT EXISTS (SELECT 1 FROM Tickets.V_PermissionAction v WHERE v.groupName = a.groupName))
    THROW 50001, N'@approved has an unknown permission name.', 1;

DECLARE @page TABLE (menuName_E NVARCHAR(100) PRIMARY KEY, distributorID BIGINT);
INSERT INTO @page
SELECT m.menuName_E, (SELECT TOP 1 d.distributorID FROM dbo.Distributor d WHERE d.distributorCode = m.code ORDER BY d.distributorID)
FROM (VALUES (N'TicketList', N'TKT-TLIST'), (N'TicketAdmin', N'TKT-TADM')) m (menuName_E, code);

-- Where each job permission is granted.
DECLARE @group TABLE (groupName NVARCHAR(100) PRIMARY KEY, menuName_E NVARCHAR(100), groupName_A NVARCHAR(500), dptID BIGINT);
INSERT INTO @group
SELECT g.groupName, g.menuName_E, pt.permissionTypeName_A, x.distributorPermissionTypeID
FROM (SELECT DISTINCT groupName, menuName_E FROM Tickets.V_PermissionAction) g
JOIN @page pg ON pg.menuName_E = g.menuName_E
JOIN dbo.DistributorPermissionType x ON x.DistributorID_FK = pg.distributorID AND x.distributorPermissionTypeActive = 1
JOIN dbo.PermissionType pt ON pt.permissionTypeID = x.permissionTypeID_FK AND pt.permissionTypeName_E = g.groupName;

IF (SELECT COUNT(*) FROM @group) <> 6
    THROW 50001, N'The six permissions are missing. Run Tickets_SixPermissions.sql first.', 1;

-- What each job permission requires to be moved automatically. isOwn = opened by this permission only.
DECLARE @need TABLE (groupName NVARCHAR(100), menuName_E NVARCHAR(100), actionName NVARCHAR(200), isOwn BIT, PRIMARY KEY (groupName, actionName));
INSERT INTO @need
SELECT v.groupName, v.menuName_E, v.actionName,
       CASE WHEN COUNT(*) OVER (PARTITION BY v.menuName_E, v.actionName) = 1 THEN 1 ELSE 0 END
FROM Tickets.V_PermissionAction v
WHERE v.actionName NOT IN (N'ACCESS', N'RESPOND_CLARIFICATION');

-- Actions that nothing in the application checks.
DECLARE @unused TABLE (menuName_E NVARCHAR(100), actionName NVARCHAR(200));
INSERT INTO @unused VALUES
    (N'TicketList', N'ACCESS'), (N'TicketList', N'INSERT'), (N'TicketList', N'UPDATE'), (N'TicketList', N'DELETE'),
    (N'TicketList', N'DELETE_ATTACHMENT'), (N'TicketAdmin', N'ACCESS');

-- Direct user grants that work today, same conditions as dbo.ft_UserPagePermissions.
DECLARE @held TABLE (permissionID BIGINT PRIMARY KEY, userID BIGINT, menuName_E NVARCHAR(100), name_E NVARCHAR(200), endDate DATE, InIdaraID INT);
INSERT INTO @held
SELECT DISTINCT v.permissionID, p.UsersID_FK, v.menuName_E, v.permissionTypeName_E, ISNULL(CAST(v.permissionEndDate AS DATE), @noEnd), p.InIdaraID
FROM dbo.V_GetListUserPermission v
JOIN dbo.Permission p ON p.permissionID = v.permissionID
JOIN @page pg ON pg.menuName_E = v.menuName_E
WHERE p.UsersID_FK IS NOT NULL
  AND CAST(v.permissionStartDate AS DATE) <= @today
  AND (v.permissionEndDate IS NULL OR CAST(v.permissionEndDate AS DATE) > @today);

DECLARE @match TABLE (userID BIGINT, groupName NVARCHAR(100), heldCount INT, ownCount INT, needCount INT,
                      firstEnd DATE, lastEnd DATE, InIdaraID INT, hasGroup BIT, PRIMARY KEY (userID, groupName));
INSERT INTO @match
SELECT u.userID, n.groupName, COUNT(b.actionName), SUM(CASE WHEN b.actionName IS NOT NULL AND n.isOwn = 1 THEN 1 ELSE 0 END), COUNT(*),
       MIN(b.endDate), MAX(b.endDate), MAX(b.InIdaraID),
       MAX(CASE WHEN hg.userID IS NOT NULL THEN 1 ELSE 0 END)
FROM (SELECT DISTINCT userID FROM @held) u
CROSS JOIN @need n
LEFT JOIN (SELECT userID, menuName_E, name_E AS actionName, MAX(endDate) AS endDate, MAX(InIdaraID) AS InIdaraID
           FROM @held GROUP BY userID, menuName_E, name_E) b
       ON b.userID = u.userID AND b.menuName_E = n.menuName_E AND b.actionName = n.actionName
LEFT JOIN (SELECT DISTINCT userID, name_E FROM @held) hg ON hg.userID = u.userID AND hg.name_E = n.groupName
GROUP BY u.userID, n.groupName;

DECLARE @names TABLE (userID BIGINT PRIMARY KEY, fullName NVARCHAR(400));
INSERT INTO @names
SELECT u.userID, nm.fullName
FROM (SELECT DISTINCT userID FROM @held) u
OUTER APPLY (SELECT TOP 1 LTRIM(RTRIM(CONCAT(ud.firstName_A, N' ', ud.secondName_A, N' ', ud.lastName_A))) AS fullName
             FROM dbo.UsersDetails ud WHERE ud.usersID_FK = u.userID AND ud.userActive = 1 ORDER BY ud.usersDetailsID DESC) nm;

PRINT N'== 1. Moved automatically (the user already holds everything the permission opens)';
SELECT m.userID, n.fullName, m.groupName, g.groupName_A, NULLIF(m.lastEnd, @noEnd) AS endDate
FROM @match m JOIN @group g ON g.groupName = m.groupName JOIN @names n ON n.userID = m.userID
WHERE m.hasGroup = 0 AND m.heldCount = m.needCount AND m.firstEnd = m.lastEnd
ORDER BY m.userID, m.groupName;

PRINT N'== 2. Needs a decision (the permission would open more than the user has today)';
SELECT m.userID, n.fullName, m.groupName, g.groupName_A
     , CONCAT(m.heldCount, N'/', m.needCount) AS holds
     , ISNULL(miss.actions, N'end dates differ') AS wouldAdd
     , CASE WHEN EXISTS (SELECT 1 FROM @approved a WHERE a.userID = m.userID AND a.groupName = m.groupName) THEN N'approved' ELSE N'' END AS decision
FROM @match m JOIN @group g ON g.groupName = m.groupName JOIN @names n ON n.userID = m.userID
OUTER APPLY (SELECT STRING_AGG(CAST(d.actionName AS NVARCHAR(MAX)), N', ') AS actions
             FROM @need d
             WHERE d.groupName = m.groupName
               AND NOT EXISTS (SELECT 1 FROM @held h WHERE h.userID = m.userID AND h.menuName_E = d.menuName_E AND h.name_E = d.actionName)) miss
WHERE m.hasGroup = 0 AND m.ownCount > 0 AND NOT (m.heldCount = m.needCount AND m.firstEnd = m.lastEnd)
ORDER BY m.userID, m.groupName;

PRINT N'== 3. Users whose old grants point to none of the six (for example read only)';
SELECT h.userID, n.fullName, h.menuName_E, STRING_AGG(CAST(h.name_E AS NVARCHAR(MAX)), N', ') AS oldPermissions
FROM (SELECT DISTINCT userID, menuName_E, name_E FROM @held) h JOIN @names n ON n.userID = h.userID
WHERE NOT EXISTS (SELECT 1 FROM @match m JOIN @group g ON g.groupName = m.groupName
                  WHERE m.userID = h.userID AND g.menuName_E = h.menuName_E AND (m.ownCount > 0 OR m.hasGroup = 1))
GROUP BY h.userID, n.fullName, h.menuName_E
ORDER BY h.userID, h.menuName_E;

PRINT N'== 4. Active grants to roles or units (not moved; the permission check ignores them today)';
SELECT v.menuName_E, v.permissionTypeName_E, COUNT(*) AS grants
FROM dbo.V_GetListUserPermission v JOIN @page pg ON pg.menuName_E = v.menuName_E
WHERE v.userID IS NULL
GROUP BY v.menuName_E, v.permissionTypeName_E
ORDER BY v.menuName_E, v.permissionTypeName_E;

PRINT N'== 5. Resolved tickets without quality review (still need the Close button)';
SELECT COUNT(*) AS tickets
FROM Tickets.Ticket t JOIN Tickets.TicketStatus s ON s.ticketStatusID = t.ticketStatusID_FK
WHERE t.ticketActive = 1 AND s.ticketStatusCode = N'RESOLVED' AND ISNULL(t.requiresQualityReview, 0) = 0;

IF @apply = 0
BEGIN
    PRINT N'Report only. Nothing was changed.';
    RETURN;
END

DECLARE @n INT;
BEGIN TRANSACTION;

-- Grant. The end date is the earliest one among the old grants, so access never lasts longer than today.
INSERT INTO dbo.Permission
    (DistributorPermissionTypeID_FK, UsersID_FK, permissionStartDate, permissionEndDate, permissionActive, permissionNote, InIdaraID, entryDate, entryData, hostName)
SELECT g.dptID, m.userID, @today, NULLIF(m.firstEnd, @noEnd), 1, N'Moved from the old ticket permissions', m.InIdaraID, GETDATE(), @tag, LEFT(HOST_NAME(), 200)
FROM @match m
JOIN @group g ON g.groupName = m.groupName
WHERE m.hasGroup = 0
  AND (   (m.heldCount = m.needCount AND m.firstEnd = m.lastEnd)
       OR (m.ownCount > 0 AND EXISTS (SELECT 1 FROM @approved a WHERE a.userID = m.userID AND a.groupName = m.groupName)));
SET @n = @@ROWCOUNT;
PRINT CONCAT(N'Granted: ', @n);

-- Retire the old grants that the job permissions now cover.
DECLARE @now TABLE (userID BIGINT, groupName NVARCHAR(100), menuName_E NVARCHAR(100), endDate DATE);
INSERT INTO @now
SELECT p.UsersID_FK, g.groupName, g.menuName_E, MAX(ISNULL(CAST(p.permissionEndDate AS DATE), @noEnd))
FROM dbo.Permission p JOIN @group g ON g.dptID = p.DistributorPermissionTypeID_FK
WHERE p.permissionActive = 1 AND p.UsersID_FK IS NOT NULL
  AND CAST(p.permissionStartDate AS DATE) <= @today
  AND (p.permissionEndDate IS NULL OR CAST(p.permissionEndDate AS DATE) > @today)
GROUP BY p.UsersID_FK, g.groupName, g.menuName_E;

UPDATE p
SET permissionActive = 0
  , permissionNote = LEFT(ISNULL(p.permissionNote, N''), 1900) + N' | ' + @tag
FROM dbo.Permission p
JOIN @held h ON h.permissionID = p.permissionID
WHERE NOT EXISTS (SELECT 1 FROM @group g WHERE g.groupName = h.name_E)
  AND EXISTS (SELECT 1 FROM @now w
              WHERE w.userID = h.userID AND w.menuName_E = h.menuName_E AND w.endDate >= h.endDate
                AND (   EXISTS (SELECT 1 FROM Tickets.V_PermissionAction v WHERE v.groupName = w.groupName AND v.actionName = h.name_E)
                     OR EXISTS (SELECT 1 FROM @unused x WHERE x.menuName_E = h.menuName_E AND x.actionName = h.name_E)));
SET @n = @@ROWCOUNT;
PRINT CONCAT(N'Old grants deactivated: ', @n);

-- Take the old permissions that no active grant uses off the permissions screen.
UPDATE x
SET distributorPermissionTypeActive = 0
  , hostName = LEFT(ISNULL(x.hostName, N''), 170) + N' | ' + @tag
FROM dbo.DistributorPermissionType x
JOIN @page pg ON pg.distributorID = x.DistributorID_FK
JOIN dbo.PermissionType pt ON pt.permissionTypeID = x.permissionTypeID_FK
WHERE x.distributorPermissionTypeActive = 1
  AND (   EXISTS (SELECT 1 FROM Tickets.V_PermissionAction v WHERE v.menuName_E = pg.menuName_E AND v.actionName = pt.permissionTypeName_E)
       OR EXISTS (SELECT 1 FROM @unused u WHERE u.menuName_E = pg.menuName_E AND u.actionName = pt.permissionTypeName_E))
  AND NOT EXISTS (SELECT 1 FROM dbo.Permission p
                  WHERE p.DistributorPermissionTypeID_FK = x.distributorPermissionTypeID AND p.permissionActive = 1
                    AND (p.permissionEndDate IS NULL OR CAST(p.permissionEndDate AS DATE) > @today));
SET @n = @@ROWCOUNT;
PRINT CONCAT(N'Old permissions removed from the screen: ', @n);

COMMIT TRANSACTION;
