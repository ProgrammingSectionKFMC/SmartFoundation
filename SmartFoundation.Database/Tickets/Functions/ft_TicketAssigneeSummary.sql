
-- أسماء ومعرفات كل المسند إليهم في صف واحد للعرض. القيم NULL إذا كانت التذكرة غير مسندة.
CREATE   FUNCTION [Tickets].[ft_TicketAssigneeSummary]
(
    @ticketID BIGINT
)
RETURNS TABLE
AS
RETURN
(
    SELECT
          STRING_AGG(CAST(a.[userID_FK] AS NVARCHAR(MAX)), N',')
              WITHIN GROUP (ORDER BY a.[isFirst] DESC, a.[userID_FK]) AS [assignedUserIDs]
        , STRING_AGG(CAST(COALESCE(nm.[fullName], CAST(a.[userID_FK] AS NVARCHAR(20))) AS NVARCHAR(MAX)), N'، ')
              WITHIN GROUP (ORDER BY a.[isFirst] DESC, a.[userID_FK]) AS [assignedUserNames]
    FROM [Tickets].[V_TicketAssignee] a
    OUTER APPLY (
        SELECT TOP 1
            NULLIF(LTRIM(RTRIM(CONCAT_WS(N' '
                , CASE WHEN ud.[firstName_A] LIKE N'%[ء-ي]%' THEN ud.[firstName_A] ELSE ud.[firstName_E] END
                , CASE WHEN ud.[secondName_A] LIKE N'%[ء-ي]%' THEN ud.[secondName_A] ELSE ud.[secondName_E] END
                , CASE WHEN ud.[thirdName_A] LIKE N'%[ء-ي]%' THEN ud.[thirdName_A] ELSE ud.[thirdName_E] END
                , CASE WHEN ud.[lastName_A] LIKE N'%[ء-ي]%' THEN ud.[lastName_A] ELSE ud.[lastName_E] END
            ))), N'') AS [fullName]
        FROM dbo.[UsersDetails] ud
        WHERE ud.[usersID_FK] = a.[userID_FK]
          AND ud.[userActive] = 1
        ORDER BY ud.[entryDate] DESC, ud.[usersDetailsID] DESC
    ) nm
    WHERE a.[ticketID_FK] = @ticketID
);

GO
